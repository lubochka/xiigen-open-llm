// Experiment one hundred: the copies of the measured call sequence.
// The measured product code itself is connected by a REFERENCE to the projects 00/01/03/04/09/10.
// Only the call sequence is copied here, and each copy names its
// source: the file and the lines. The product files are not changed by this experiment.

using System.Text;
using Inference;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;

namespace P10001Experiment;

// The result of one selection of candidates: the mask of the logits, the probabilities and the composition of the support.
public sealed record Admission(float[] MaskedLogits, float[] Probabilities, int[] SupportIds)
{
    public int Support => SupportIds.Length;
}

public static class StrictTopK
{
    // ARM A is a verbatim copy of the product mask by the number of candidates.
    // The source: 09.Inference/Sampler.cs, lines 59-75 (the method TopKMask).
    // The deciding line of the source is 72: the comparison is not strict (>= threshold),
    // so with equal weights at the boundary more than K candidates remain.
    public static float[] CopiedThresholdMask(float[] logits, int k)
    {
        int n = logits.Length;                  // source: line 61
        k = Math.Min(k, n);                     // source: line 62
        var sorted = logits.OrderByDescending(v => v).Take(k).ToArray(); // source: line 65
        float threshold = sorted[^1];           // source: line 66
        var filtered = new float[n];            // source: line 68
        for (int i = 0; i < n; i++)             // source: line 69
            filtered[i] = logits[i] >= threshold ? logits[i] : float.NegativeInfinity; // source: line 72
        return filtered;                        // source: line 74
    }

    // ARM B is the change under check: exactly K candidates.
    // The sorting goes in descending order of the weight, with equal weights in ascending order of the token number;
    // the first K are taken, the others are set to minus infinity.
    // The named basis of determinism: a sorting with an explicit resolution of a tie
    // by the token number (no hashes of the environment and no random order).
    public static float[] StrictMask(float[] logits, int k)
    {
        int n = logits.Length;                  // as many candidates as there are in the vocabulary
        k = Math.Min(k, n);                     // more than there are cannot be kept
        var kept = Enumerable.Range(0, n)       // the numbers of all the candidates
            .OrderByDescending(i => logits[i])  // first in descending order of the weight
            .ThenBy(i => i)                     // with equal weights the smaller token number is in front
            .Take(k)                            // exactly K candidates, no more
            .ToHashSet();                       // a quick lookup of membership
        var filtered = new float[n];            // the logits after the selection
        for (int i = 0; i < n; i++)             // a pass over all the candidates
            filtered[i] = kept.Contains(i) ? logits[i] : float.NegativeInfinity; // outside the selection it is minus infinity
        return filtered;                        // the logits are returned, as in the product
    }

    // THE ARM "REPAIR" is exactly K candidates without a bias by the token number.
    // The candidates strictly above the boundary always get in; the missing places among the equal ones
    // at the boundary are drawn by lot with a separate seed and are not given to the smaller numbers.
    public static float[] FairStrictMask(float[] logits, int k, Random tieRandom, out int tieGroupSize, out int tieSeatsTaken)
    {
        int n = logits.Length;                                  // candidates in all
        k = Math.Min(k, n);                                     // the limit of the vocabulary
        var ordered = logits.OrderByDescending(v => v).Take(k).ToArray(); // the k largest values
        float threshold = ordered[^1];                          // the same boundary as in the product
        var above = Enumerable.Range(0, n).Where(i => logits[i] > threshold).ToArray(); // strictly above the boundary
        var onBorder = Enumerable.Range(0, n).Where(i => logits[i] == threshold).ToArray(); // exactly at the boundary
        tieGroupSize = onBorder.Length;                         // how many candidates compete for the remaining places
        tieSeatsTaken = k - above.Length;                       // how many places are left at the boundary
        var shuffled = onBorder.OrderBy(_ => tieRandom.Next()).ToArray(); // a fair draw among the equal ones
        var kept = above.Concat(shuffled.Take(Math.Max(0, tieSeatsTaken))).ToHashSet(); // the final composition is exactly K
        var filtered = new float[n];                            // the logits after the selection
        for (int i = 0; i < n; i++)                             // a pass over all the candidates
            filtered[i] = kept.Contains(i) ? logits[i] : float.NegativeInfinity; // outside the selection it is minus infinity
        return filtered;                                        // the logits are returned
    }

    // The common tail of the product selection: the softmax of the product tensor core.
    // The source: 09.Inference/Sampler.cs, lines 55-56 (TopKFilter = Softmax(TopKMask)).
    public static Admission Finish(float[] maskedLogits)
    {
        var probs = TensorOps.Softmax(new Tensor(maskedLogits, new TensorShape(maskedLogits.Length)), dim: -1);
        var support = Enumerable.Range(0, maskedLogits.Length).Where(i => !float.IsNegativeInfinity(maskedLogits[i])).ToArray();
        return new Admission(maskedLogits, probs.Data.ToArray(), support);
    }

    // Applying the temperature before the selection. The source: 09.Inference/Sampler.cs, line 28.
    public static float[] CopiedScale(float[] logits, float temperature)
        => TensorOps.Scale(new Tensor(logits, new TensorShape(logits.Length)), 1f / temperature).Data.ToArray();

    // A verbatim copy of the product's random choice by probabilities.
    // The source: 09.Inference/Sampler.cs, lines 110-148. Exactly one call of the random number
    // generator, stretched to the actual total mass (line 133).
    public static int CopiedMultinomialSample(float[] probs, Random random)
    {
        int n = probs.Length;                                   // source: line 112
        double mass = 0d;                                       // source: line 113
        int lastPositiveIndex = -1;                             // source: line 114
        for (int i = 0; i < n; i++)                             // source: line 115
        {
            float value = probs[i];                             // source: line 117
            if (!float.IsFinite(value) || value < 0f)            // source: line 120
                throw new InvalidOperationException("SAMPLER_INVALID_PROBABILITY_MASS"); // source: line 121
            if (value > 0f) lastPositiveIndex = i;               // source: line 122
            mass += value;                                       // source: line 123
        }
        if (!double.IsFinite(mass) || mass <= 0d || lastPositiveIndex < 0) // source: line 128
            throw new InvalidOperationException("SAMPLER_INVALID_PROBABILITY_MASS"); // source: line 129
        double r = random.NextDouble() * mass;                   // source: line 133
        double acc = 0d;                                         // source: line 134
        for (int i = 0; i < n; i++)                              // source: line 135
        {
            acc += probs[i];                                     // source: line 137
            if (r < acc) return i;                               // source: line 142
        }
        return lastPositiveIndex;                                // source: line 147
    }

    // A verbatim copy of cutting out the logits of the last position.
    // The source: 09.Inference/TextGenerator.cs, lines 261-283.
    public static float[] CopiedExtractLastLogits(Tensor logits)
    {
        if (logits.Shape.Rank != 3) throw new ArgumentException("TEXT_GENERATOR_LOGITS_RANK_INVALID"); // source: lines 264-265
        var dimensions = logits.Shape.Dimensions;                 // source: line 267
        if (dimensions[0] != 1) throw new ArgumentException("TEXT_GENERATOR_LOGITS_BATCH_INVALID");    // source: lines 268-269
        int queryLength = dimensions[1];                          // source: line 271
        int vocabSize = dimensions[2];                            // source: line 275
        int offset = (queryLength - 1) * vocabSize;               // source: line 279
        var data = new float[vocabSize];                          // source: line 280
        Array.Copy(logits.Data, offset, data, 0, vocabSize);      // source: line 281
        return data;                                              // source: line 282
    }

    // What exactly the consumer decided in one step: the token number, its text and the support.
    public sealed record Decision(int TokenId, string Text, int Support, int[] SupportIds, float[] Probabilities, float[] Logits, int ForwardCalls);

    // A verbatim copy of the real generator's call sequence for one new token.
    // The source: 09.Inference/TextGenerator.cs, lines 173-250. It is needed only because
    // the substitution of the sampler in the real generator is declared internal (lines 58-62 of the source),
    // and only the test assembly is named there as a friend assembly (line 11 of the source).
    // The sequence is kept: the check of the vocabulary -> the parsing of the prompt -> the checks ->
    // the forward pass with the cache -> the logits of the last position -> the sampling -> the assembly of the text.
    public static Decision CopiedFirstDecision(
        LlmModel model,
        BpeTokenizer sourceTokenizer,
        string prompt,
        float temperature,
        int topK,
        float topP,
        int seed,
        Func<float[], Random, Admission> admit,
        Action onForward)
    {
        using var artifact = new MemoryStream();                                   // source: line 176
        sourceTokenizer.Save(artifact);                                            // source: line 177
        var tokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(             // source: lines 178-179
            artifact, model.Config.VocabSize, CancellationToken.None);
        var inputIds = tokenizer.Encode(prompt);                                   // source: line 182
        if (inputIds.Count == 0) throw new ArgumentException("TEXT_GENERATOR_PROMPT_EMPTY"); // source: lines 184-185
        if (inputIds.Count > model.Config.ContextLen) throw new ArgumentException("TEXT_GENERATOR_PROMPT_CONTEXT_LENGTH_EXCEEDED"); // source: lines 186-187
        if (inputIds.Any(id => id < 0 || id >= model.Config.VocabSize || id >= tokenizer.VocabSize)) // source: lines 188-190
            throw new ArgumentException("TEXT_GENERATOR_TOKEN_ID_INVALID");
        var random = new Random(seed);                                             // source: line 198
        using var cache = new KvCache(model.Config.NumLayers);                     // source: lines 199-200
        var ids = new float[inputIds.Count];                                       // source: lines 254-257
        for (int i = 0; i < inputIds.Count; i++) ids[i] = inputIds[i];
        var logits = model.ForwardWithCache(new Tensor(ids, new TensorShape(1, ids.Length)), cache, CancellationToken.None); // source: lines 203-206
        onForward();                                                               // the experiment's count of the forward pass
        var lastLogits = CopiedExtractLastLogits(logits);                          // source: line 217
        if (lastLogits.Any(value => !float.IsFinite(value)))                       // source: lines 222-223
            throw new InvalidDataException("TEXT_GENERATOR_FIRST_LOGITS_NONFINITE");
        var scaled = temperature <= 0f ? lastLogits : CopiedScale(lastLogits, temperature); // source: lines 24-28 of the sampler
        var admission = topK > 0 && topP >= 1f ? admit(scaled, random)             // source: lines 41-42 of the sampler
            : throw new InvalidOperationException("P10001_ONLY_TOPK_BRANCH_IS_MEASURED");
        int nextToken = CopiedMultinomialSample(admission.Probabilities, random);   // source: line 48 of the sampler
        if (nextToken < 0 || nextToken >= model.Config.VocabSize || nextToken >= tokenizer.VocabSize) // source: lines 230-231
            throw new ArgumentException("TEXT_GENERATOR_TOKEN_ID_INVALID");
        var text = tokenizer.Decode([nextToken]);                                  // source: line 246
        return new Decision(nextToken, text, admission.Support, admission.SupportIds, admission.Probabilities, lastLogits, 1);
    }

    // The check of the answer's rightness: the comparison of the WHOLE only token with the reference.
    // Deliberately not a search for a substring: a search by a piece of text would take "++" for "+".
    public static bool ExactAnswer(string actual, string gold) => string.Equals(actual, gold, StringComparison.Ordinal);

    // A knowingly wrong measuring tool, kept only to show the trap in the raw data.
    public static bool SubstringAnswer(string actual, string gold) => actual.Contains(gold, StringComparison.Ordinal);

    public static string ShaText(string text)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
