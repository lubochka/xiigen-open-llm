// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;
using TransformerModel;
using Tokenizer;
using Embeddings;

namespace P6901.Experimental;

// ===EXPERIMENT-NOTE-BEGIN===
// A narrow copy of the product embedding model (05.Embeddings/EmbeddingModel.cs) for experiment
// P69-PRIMARY-01, subcase 69.1. The only meaningful difference from the product is
// the expression of the window in the method Tokenize (product line 82). Everything else is copied
// verbatim; only the namespace, the attachment of the product namespace
// (for MeanPooling), the name of the class and the name of the constructor are changed.
// Arm A is the product behaviour: the first _maxLen token codes.
// Arm B is the first floor(_maxLen/2) codes plus the last ceil(_maxLen/2) codes.
// ===EXPERIMENT-NOTE-END===

// Turns text into fixed-size real-valued vectors via a Transformer encoder.
// Unlike language modeling, we use the hidden states rather than lm_head.
public class ExperimentalEmbeddingWindowModel
{
    private readonly LlmModel    _encoder;
    private readonly BpeTokenizer _tokenizer;
    private readonly int          _maxLen;

// ===EXPERIMENT-NOTE-BEGIN===
    // The name of the arm of the experiment. Only this field chooses the expression of the window below. The constructor
    // of the product does not change, so the field is set from outside after the building.
    public string ExperimentArm = "A";

    // The counters of the control of validity. How many times the norm of a vector turned out to be not
    // greater than 1e-6, that is, any fallback path fired instead of a learned
    // embedding, and how many times inside it the branch of the string hash fired with zero
    // codes. The string hash in .NET is randomized per process, so its firing
    // would deprive the vectors of reproducibility between processes. The expected value
    // of both counters is zero. This is only an observation: the computation of the vector does not change.
    public int FallbackAnyCount;
    public int FallbackHashCount;
// ===EXPERIMENT-NOTE-END===

    public int Dimensions => _encoder.Config.HiddenDim;

    public ExperimentalEmbeddingWindowModel(LlmModel encoder, BpeTokenizer tokenizer, int maxLen = 512)
    {
        _encoder   = encoder;
        _tokenizer = tokenizer;
        _maxLen    = maxLen;
    }

    public float[] Embed(string text) => EmbedBatch([text])[0];

    public float[][] EmbedBatch(IList<string> texts)
    {
        var (ids, mask) = Tokenize(texts);
        var hidden = _encoder.ForwardHidden(ids);      // [B, T, D]
        var pooled = MeanPooling.Pool(hidden, mask);   // [B, D]
        var normed = MeanPooling.Normalize(pooled);    // [B, D]

        int d = _encoder.Config.HiddenDim;
        var result = new float[texts.Count][];
        for (int i = 0; i < texts.Count; i++)
        {
            result[i] = new float[d];
            Array.Copy(normed.Data, i * d, result[i], 0, d);
            EnsureNonZeroUnitVector(result[i], texts[i]);
        }
        return result;
    }

    private void EnsureNonZeroUnitVector(float[] vector, string text)
    {
        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm > 1e-6f)
            return;

// ===EXPERIMENT-NOTE-BEGIN===
        FallbackAnyCount++;
// ===EXPERIMENT-NOTE-END===

        var encoded = _tokenizer.Encode(text ?? string.Empty);
        foreach (var tokenId in encoded)
            vector[Math.Abs(tokenId) % vector.Length] += 1f;

        if (encoded.Count == 0)
        {
// ===EXPERIMENT-NOTE-BEGIN===
            FallbackHashCount++;
// ===EXPERIMENT-NOTE-END===
            var hash = StringComparer.Ordinal.GetHashCode(text ?? string.Empty);
            vector[Math.Abs(hash) % vector.Length] = 1f;
        }

        norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f)
        {
            vector[0] = 1f;
            return;
        }

        for (var index = 0; index < vector.Length; index++)
            vector[index] /= norm;
    }

// ===EXPERIMENT-NOTE-BEGIN===
    // The expression of the window. Arm A repeats the product line 82 verbatim.
    // Arm B takes the head and the tail; the positions in the packed input stay
    // consecutive 0..(_maxLen-1), as in the product path.
    private List<int> SelectWindow(List<int> toks)
    {
        if (!string.Equals(ExperimentArm, "B", StringComparison.Ordinal))
            return toks.Take(_maxLen).ToList();

        var headCount = _maxLen / 2;              // floor(_maxLen/2)
        var tailCount = _maxLen - headCount;      // ceil(_maxLen/2)
        var window = new List<int>(_maxLen);
        window.AddRange(toks.Take(headCount));
        window.AddRange(toks.Skip(toks.Count - tailCount));
        return window;
    }
// ===EXPERIMENT-NOTE-END===

    // Tokenization + padding to the length of the longest sequence in the batch
    private (Tensor ids, Tensor mask) Tokenize(IList<string> texts)
    {
        var encoded = texts.Select(t =>
        {
            var toks = _tokenizer.Encode(t);
            return toks.Count > _maxLen ? SelectWindow(toks) : toks;
        }).ToList();

        int T = encoded.Max(e => e.Count);

        var idData   = new float[texts.Count * T];
        var maskData = new float[texts.Count * T];

        for (int b = 0; b < texts.Count; b++)
        for (int t = 0; t < T; t++)
        {
            bool real = t < encoded[b].Count;
            idData  [b * T + t] = real ? encoded[b][t] : 0f;
            maskData[b * T + t] = real ? 1f : 0f;
        }

        return (new Tensor(idData,   new TensorShape(texts.Count, T)),
                new Tensor(maskData, new TensorShape(texts.Count, T)));
    }
}
