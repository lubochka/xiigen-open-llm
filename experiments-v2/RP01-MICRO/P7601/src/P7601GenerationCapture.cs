// The harness common to the two arms: a repetition of the product generation loop
// that ADDITIONALLY gives out the numbers of the tokens given out.
//
// Why it is needed. The product generator (09.Inference/TextGenerator.cs,
// the method GenerateDetailed) returns only a ready string: it does not give out the numbers of the output
// tokens. And this experiment needs exactly the BYTES of the output, because
// both decoding arms must receive one and the same frozen set
// of bytes. The output must not be generated twice: the budget of the experiment is exactly eight
// generations.
//
// THIS IS NOT THE FACTOR OF THE EXPERIMENT. The loop here literally repeats the product
// GenerateCore: the same text tokenizer, the same check of the length of the request and
// of the window budget, the same forward pass with the key-value cache, the same
// product sampler (09.Inference/Sampler.cs), the same check of the token
// number, the same stop condition and the same final call of the product
// decoder. The only addition is the list of the numbers of the output tokens in
// the returned value. The factor of the experiment lives in another file
// (P7601IncompleteUtf8TailTrim.cs) and is applied AFTER the generation.
//
// The "detailed" mode of the product generator is reproduced on purpose:
// in it the end marker of the answer is taken from the passed verified value and not
// from the property of the text tokenizer. With a byte vocabulary of 256 values
// the property BpeTokenizer.EosToken equals 255, that is, the byte 0xFF would silently break off
// the output. The passport of the common start declares the end marker of the answer absent
// ("eos": null), so exactly the absence of the marker is passed here, and the output
// goes on to the length limit.

using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using Inference;

namespace P7601Experiment.NarrowCopy;

// The outcome of one generation: the numbers of the output tokens, the string of the product
// decoder, the number of forward passes and the reason of the stop.
internal sealed record CapturedGeneration(
    int[] PromptTokenIds,
    int[] GeneratedTokenIds,
    string ProductDecodedText,
    int PrefillForwardCalls,
    int DecodeForwardCalls,
    int SamplerCalls,
    string StopReason);

internal static class P7601GenerationCapture
{
    // A repetition of the product generation loop with a record of the numbers of the output tokens.
    // The values temperature/topK/topP are passed into the product sampler without
    // changes; with temperature 0 it takes the largest logit, that is, the choice
    // is fully determined and no random value is drawn.
    internal static CapturedGeneration Generate(
        LlmModel model,
        BpeTokenizer tokenizer,
        string prompt,
        int maxNewTokens,
        float temperature,
        int topK,
        float topP,
        int? verifiedEosToken,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(tokenizer);
        ArgumentNullException.ThrowIfNull(prompt);
        if (maxNewTokens < 1)
            throw new ArgumentException("P7601_MAX_NEW_TOKENS_MUST_BE_POSITIVE");

        // The same check of the vocabulary that the product makes in the "detailed" mode:
        // the artifact of the text tokenizer is read again through the canonical
        // check and is not taken on trust.
        BpeTokenizer verified;
        using (var artifact = new MemoryStream())
        {
            tokenizer.Save(artifact);
            verified = BpeTokenizer.ValidateAndLoadCanonicalArtifact(
                artifact, model.Config.VocabSize, cancellationToken);
        }

        var inputIds = verified.Encode(prompt);
        if (inputIds.Count == 0)
            throw new ArgumentException("P7601_PROMPT_EMPTY");
        if (inputIds.Count > model.Config.ContextLen)
            throw new ArgumentException("P7601_PROMPT_CONTEXT_LENGTH_EXCEEDED");
        foreach (var id in inputIds)
        {
            if (id < 0 || id >= model.Config.VocabSize || id >= verified.VocabSize)
                throw new ArgumentException("P7601_PROMPT_TOKEN_ID_INVALID");
        }

        // The same budget of the attention window that the product checks.
        long requiredContextLength = (long)inputIds.Count + maxNewTokens - 1;
        if (requiredContextLength > model.Config.ContextLen)
            throw new ArgumentException("P7601_CONTEXT_BUDGET_EXCEEDED");

        int prefillCalls = 0;
        int decodeCalls = 0;
        int samplerCalls = 0;

        using var cache = new KvCache(model.Config.NumLayers);
        var logits = model.ForwardWithCache(IdsToTensor(inputIds), cache, cancellationToken);
        prefillCalls++;

        var generated = new List<int>(maxNewTokens);
        int? eosToken = verifiedEosToken;   // the "detailed" mode: only the verified value

        while (generated.Count < maxNewTokens)
        {
            var lastLogits = ExtractLastLogits(logits);
            int nextToken = Sampler.Sample(lastLogits, temperature, topK, topP);
            samplerCalls++;
            if (nextToken < 0 || nextToken >= model.Config.VocabSize || nextToken >= verified.VocabSize)
                throw new ArgumentException("P7601_GENERATED_TOKEN_ID_INVALID");
            generated.Add(nextToken);

            if (nextToken == eosToken || generated.Count == maxNewTokens)
                break;

            logits = model.ForwardWithCache(IdsToTensor([nextToken]), cache, cancellationToken);
            decodeCalls++;
        }

        // Arm A in its pure form: that very product decoder
        // (01.Tokenizer/BpeTokenizer.cs, the method Decode) that the product
        // calls at the end of its loop.
        string productText = verified.Decode(generated);

        string stopReason = eosToken.HasValue && generated[^1] == eosToken.Value ? "EOS" : "LENGTH_LIMIT";

        return new CapturedGeneration(
            inputIds.ToArray(), generated.ToArray(), productText,
            prefillCalls, decodeCalls, samplerCalls, stopReason);
    }

    // The same two extracts as in the product: the numbers of the tokens into a tensor [1, length]
    // and the slice of the logits of the last position.
    private static Tensor IdsToTensor(IEnumerable<int> ids)
    {
        var values = ids.Select(id => (float)id).ToArray();
        return new Tensor(values, new TensorShape(1, values.Length));
    }

    private static Tensor ExtractLastLogits(Tensor logits)
    {
        ArgumentNullException.ThrowIfNull(logits);
        if (logits.Shape.Rank != 3)
            throw new ArgumentException("P7601_LOGITS_RANK_INVALID");

        var dimensions = logits.Shape.Dimensions;
        if (dimensions[0] != 1)
            throw new ArgumentException("P7601_LOGITS_BATCH_INVALID");

        int queryLength = dimensions[1];
        int vocabSize = dimensions[2];
        if (queryLength < 1 || vocabSize < 1)
            throw new ArgumentException("P7601_LOGITS_SHAPE_INVALID");

        int offset = (queryLength - 1) * vocabSize;
        var data = new float[vocabSize];
        Array.Copy(logits.Data, offset, data, 0, vocabSize);
        return new Tensor(data, new TensorShape(vocabSize));
    }
}
