// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Runtime.CompilerServices;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;

[assembly: InternalsVisibleTo("LlmFromScratch.Tests")]

namespace P05Q01Experiment.CopiedInference;
using global::Inference;

public sealed record TextGenerationReceipt(string Text, int PromptTokenCount,
    int GeneratedTokenCount, string StopReason, double ElapsedMilliseconds);

// The diagnostics hold copies of the numbers and not a Tensor or a mutable state of the generator.
public sealed class FirstTokenDecision
{
    internal FirstTokenDecision(float[] logits, int[] promptTokenIds, int selectedTokenId)
    {
        Logits = Array.AsReadOnly((float[])logits.Clone());
        PromptTokenIds = Array.AsReadOnly((int[])promptTokenIds.Clone());
        SelectedTokenId = selectedTokenId;
    }
    public IReadOnlyList<float> Logits { get; }
    public IReadOnlyList<int> PromptTokenIds { get; }
    public int SelectedTokenId { get; }
}

public sealed record FirstTokenGenerationResult(TextGenerationReceipt Receipt, FirstTokenDecision Decision,
    int PrefillForwardCalls, int DecodeForwardCalls, double PrefillElapsedMilliseconds);

// Autoregressive text generation.
// Prefill: all prompt tokens in a single pass.
// Decode: one token at a time, stopping at EOS or maxNewTokens.
public class P05Q01TextGenerator
{
    public Action<string>? Observed { get; init; }
    public int[] LastGeneratedTokenIds { get; private set; } = [];
    private readonly LlmModel _model;
    private readonly BpeTokenizer _tokenizer;
    private readonly Func<int, KvCache> _cacheFactory;
    private readonly Func<Tensor, Random, float, int, float, int> _sampler;

    public P05Q01TextGenerator(LlmModel model, BpeTokenizer tokenizer)
        : this(model, tokenizer, layers => new KvCache(layers))
    {
    }

    internal P05Q01TextGenerator(
        LlmModel model,
        BpeTokenizer tokenizer,
        Func<int, KvCache> cacheFactory)
        : this(model, tokenizer, cacheFactory, Sampler.Sample)
    {
    }

    internal P05Q01TextGenerator(
        LlmModel model,
        BpeTokenizer tokenizer,
        Func<int, KvCache> cacheFactory,
        Func<Tensor, Random, float, int, float, int> sampler)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(tokenizer);
        ArgumentNullException.ThrowIfNull(cacheFactory);
        ArgumentNullException.ThrowIfNull(sampler);

        _model = model;
        _tokenizer = tokenizer;
        _cacheFactory = cacheFactory;
        _sampler = sampler;
    }

    public string Generate(
        string prompt,
        int maxNewTokens = 200,
        float temperature = 0.8f,
        int topK = 50,
        float topP = 0.95f)
    {
        return GenerateCore(
            prompt,
            maxNewTokens,
            temperature,
            topK,
            topP,
            seed: null,
            CancellationToken.None).Text;
    }

    public string Generate(
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        CancellationToken cancellationToken)
    {
        return GenerateCore(
            prompt,
            maxNewTokens,
            temperature,
            topK,
            topP,
            seed: null,
            cancellationToken: cancellationToken).Text;
    }

    public string Generate(
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        int seed,
        CancellationToken cancellationToken)
    {
        return GenerateCore(
            prompt,
            maxNewTokens,
            temperature,
            topK,
            topP,
            seed,
            cancellationToken).Text;
    }

    public TextGenerationReceipt GenerateDetailed(string prompt, int maxNewTokens,
        float temperature, int topK, float topP, int seed, int? verifiedEosToken,
        CancellationToken cancellationToken)
        => GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, detailed: true, verifiedEosToken);

    // The opt-in uses the same forward and sampler; the ordinary receipt stays the same.
    public FirstTokenGenerationResult GenerateWithFirstDecision(string prompt, int maxNewTokens,
        float temperature, int topK, float topP, int seed, int? verifiedEosToken,
        CancellationToken cancellationToken)
    {
        if (maxNewTokens < 1) throw new ArgumentException("TEXT_GENERATOR_FIRST_DECISION_REQUIRES_TOKEN");
        var capture = new FirstDecisionCapture();
        var receipt = GenerateCore(prompt, maxNewTokens, temperature, topK, topP, seed,
            cancellationToken, detailed: true, verifiedEosToken, capture);
        return new(receipt, capture.Decision ?? throw new InvalidOperationException("TEXT_GENERATOR_FIRST_DECISION_MISSING"),
            capture.PrefillCalls, capture.DecodeCalls, capture.PrefillMilliseconds);
    }

    private sealed class FirstDecisionCapture
    {
        internal FirstTokenDecision? Decision;
        internal int PrefillCalls, DecodeCalls;
        internal double PrefillMilliseconds;
    }

    private TextGenerationReceipt GenerateCore(
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        int? seed,
        CancellationToken cancellationToken,
        bool detailed = false,
        int? verifiedEosToken = null,
        FirstDecisionCapture? firstDecision = null)
    {
        LastGeneratedTokenIds = [];
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(prompt);
        if (maxNewTokens < 0)
            throw new ArgumentException("TEXT_GENERATOR_MAX_NEW_TOKENS_NEGATIVE");

        var tokenizer = _tokenizer;
        if (detailed)
        {
            using var tokenizerArtifact = new MemoryStream();
            _tokenizer.Save(tokenizerArtifact);
            tokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(
                tokenizerArtifact, _model.Config.VocabSize, cancellationToken);
        }

        var inputIds = tokenizer.Encode(prompt);
        cancellationToken.ThrowIfCancellationRequested();
        if (inputIds.Count == 0)
            throw new ArgumentException("TEXT_GENERATOR_PROMPT_EMPTY");
        if (inputIds.Count > _model.Config.ContextLen)
            throw new ArgumentException("TEXT_GENERATOR_PROMPT_CONTEXT_LENGTH_EXCEEDED");
        if (detailed && (inputIds.Any(id => id < 0 || id >= _model.Config.VocabSize || id >= tokenizer.VocabSize) ||
            verifiedEosToken is { } eos && (eos < 0 || eos >= _model.Config.VocabSize || eos >= tokenizer.VocabSize)))
            throw new ArgumentException("TEXT_GENERATOR_TOKEN_ID_INVALID");
        if (maxNewTokens == 0)
            return new(string.Empty, inputIds.Count, 0, "LENGTH_LIMIT", elapsed.Elapsed.TotalMilliseconds);

        long requiredContextLength = (long)inputIds.Count + maxNewTokens - 1;
        if (requiredContextLength > _model.Config.ContextLen)
            throw new ArgumentException("TEXT_GENERATOR_CONTEXT_BUDGET_EXCEEDED");

        Random random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        using var cache = _cacheFactory(_model.Config.NumLayers)
            ?? throw new InvalidOperationException("TEXT_GENERATOR_CACHE_FACTORY_RETURNED_NULL");
        cancellationToken.ThrowIfCancellationRequested();
        long prefillStarted = firstDecision is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        Observed?.Invoke("forward_started");
        var logits = _model.ForwardWithCache(
            IdsToTensor(inputIds),
            cache,
            cancellationToken);
        Observed?.Invoke("forward_completed");
        if (firstDecision is not null)
        {
            firstDecision.PrefillCalls++;
            firstDecision.PrefillMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(prefillStarted).TotalMilliseconds;
        }
        var generated = new List<int>(maxNewTokens);
        int? eosToken = detailed ? verifiedEosToken : tokenizer.EosToken;

        while (generated.Count < maxNewTokens)
        {
            var lastLogits = ExtractLastLogits(logits);
            float[]? firstLogits = null;
            if (firstDecision is not null && generated.Count == 0)
            {
                firstLogits = (float[])lastLogits.Data.Clone();
                if (firstLogits.Any(value => !float.IsFinite(value)))
                    throw new InvalidDataException("TEXT_GENERATOR_FIRST_LOGITS_NONFINITE");
            }
            cancellationToken.ThrowIfCancellationRequested();
            Observed?.Invoke("sample_started");
            int nextToken = _sampler(lastLogits, random, temperature, topK, topP);
            Observed?.Invoke("sample_completed");
            if (firstLogits is not null)
                firstDecision!.Decision = new(firstLogits, inputIds.ToArray(), nextToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (detailed && (nextToken < 0 || nextToken >= _model.Config.VocabSize || nextToken >= tokenizer.VocabSize))
                throw new ArgumentException("TEXT_GENERATOR_TOKEN_ID_INVALID");
            generated.Add(nextToken);
            LastGeneratedTokenIds = generated.ToArray();

            if (nextToken == eosToken || generated.Count == maxNewTokens)
                break;

            cancellationToken.ThrowIfCancellationRequested();
            Observed?.Invoke("forward_started");
            logits = _model.ForwardWithCache(
                IdsToTensor([nextToken]),
                cache,
                cancellationToken);
            Observed?.Invoke("forward_completed");
            if (firstDecision is not null) firstDecision.DecodeCalls++;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var generatedText = tokenizer.Decode(generated);
        cancellationToken.ThrowIfCancellationRequested();
        return new(generatedText, inputIds.Count, generated.Count,
            eosToken.HasValue && generated[^1] == eosToken.Value ? "EOS" : "LENGTH_LIMIT",
            elapsed.Elapsed.TotalMilliseconds);
    }

    // Convert a list of tokens into a Tensor [1, seqLen]
    private static Tensor IdsToTensor(IEnumerable<int> ids)
    {
        var arr = ids.Select(i => (float)i).ToArray();
        return new Tensor(arr, new TensorShape(1, arr.Length));
    }

    // Extract the logits of the last position: [1, T, vocab] → [vocab]
    private static Tensor ExtractLastLogits(Tensor logits)
    {
        ArgumentNullException.ThrowIfNull(logits);
        if (logits.Shape.Rank != 3)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_RANK_INVALID");

        var dimensions = logits.Shape.Dimensions;
        if (dimensions[0] != 1)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_BATCH_INVALID");

        int queryLength = dimensions[1];
        if (queryLength < 1)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_QUERY_LENGTH_INVALID");

        int vocabSize = dimensions[2];
        if (vocabSize < 1)
            throw new ArgumentException("TEXT_GENERATOR_LOGITS_VOCAB_SIZE_INVALID");

        int offset = (queryLength - 1) * vocabSize;
        var data = new float[vocabSize];
        Array.Copy(logits.Data, offset, data, 0, vocabSize);
        return new Tensor(data, new TensorShape(vocabSize));
    }
}
