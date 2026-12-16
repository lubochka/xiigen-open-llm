// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;

namespace Inference;

// Next-token sampling strategies: greedy, temperature, top-k, top-p.
// DNA rule 1: all settings are named, no magic numbers.
public static class Sampler
{
    // logits: [vocabSize] float tensor
    public static int Sample(Tensor logits, float temperature = 1.0f, int topK = 0, float topP = 1.0f)
    {
        return Sample(logits, Random.Shared, temperature, topK, topP);
    }

    internal static int Sample(Tensor logits, Random random, float temperature, int topK, float topP)
    {
        ArgumentNullException.ThrowIfNull(random);
        // Temperature ≤ 0 → greedy (argmax)
        if (temperature <= 0f)
            return TensorOps.Argmax(logits);

        // Apply temperature: divide the logits by the temperature
        var scaled = TensorOps.Scale(logits, 1f / temperature);

        Tensor probs; // Candidate probability distribution from which the random choice is made.
        if (topK > 0 && topP < 1.0f)
        {
            // Both constraints are set. First retain only the k best candidates,
            // keeping them as logits rather than ready-made probabilities: the second rule
            // must compute cumulative probability over this shortened list.
            var keptByCandidateCount = TopKMask(scaled, topK);
            // Probability-sum filtering now operates on masked logits and
            // performs renormalization itself. Previously, this rule was silently lost when k was set.
            probs = TopPFilter(keptByCandidateCount, topP);
        }
        else if (topK > 0)
            probs = TopKFilter(scaled, topK); // Only the candidate count is set: behavior is unchanged.
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP); // Only cumulative probability is set: behavior is unchanged.
        else
            probs = TensorOps.Softmax(scaled, dim: -1); // No constraints: behavior is unchanged.

        return MultinomialSample(probs, random);
    }

    // Top-K filter: keep only the k most probable tokens
    // This is the same candidate-count mask followed by softmax. The mask is separate
    // so it can be passed to probability-sum filtering without intermediate
    // renormalization; behavior for "k only" and "p only" is unchanged.
    private static Tensor TopKFilter(Tensor logits, int k)
        => TensorOps.Softmax(TopKMask(logits, k), dim: -1);

    // Candidate-count mask: set values outside the best k to negative infinity and return logits.
    private static Tensor TopKMask(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements; // Total number of candidates in the vocabulary.
        k = Math.Min(k, n); // Cannot retain more candidates than the vocabulary contains.

        // Find the k-th largest element via a partial sort
        var sorted    = logits.Data.OrderByDescending(v => v).Take(k).ToArray(); // The k largest values in descending order.
        float threshold = sorted[^1]; // smallest of the top-k

        var filtered = new float[n]; // Logits after candidate-count filtering.
        for (int i = 0; i < n; i++)
            // The comparison is non-strict: ties at the boundary retain more than k candidates,
            // and this previous selection behavior is preserved unchanged.
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return new Tensor(filtered, logits.Shape); // Returns logits specifically, not probabilities.
    }

    // Top-P (nucleus) filter: take tokens while the cumulative probability < p
    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements;

        // Sort in descending order
        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits);

        // Softmax of the sorted values → cumulative sum
        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1);
        var cumProbs    = TensorOps.CumSum(sortedProbs, dim: 0);

        // Mask the tokens outside the nucleus
        // Shift the mask right to include the first token that exceeded p
        var filtered = new float[n];
        for (int i = 0; i < n; i++)
        {
            float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1];
            int   origIdx = (int)sortedIdx.Data[i];
            filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
        }

        // At least one token must remain (the first is the most probable)
        int topIdx = (int)sortedIdx.Data[0];
        if (float.IsNegativeInfinity(filtered[topIdx]))
            filtered[topIdx] = logits.Data[topIdx];

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
    }

    // Multinomial sampling: pick a token proportionally to the probabilities
    // The internal entry point is exposed to checks so an invalid total mass can be
    // supplied directly; no public entry point is added for this purpose.
    internal static int MultinomialSample(Tensor probs, Random random)
    {
        int n = probs.Shape.TotalElements; // Number of candidates in the distribution.
        double mass = 0d; // Total probability mass, computed once in double precision.
        int lastPositiveIndex = -1; // Last candidate with positive probability.
        for (int i = 0; i < n; i++)
        {
            float value = probs.Data[i]; // Probability of one candidate.
            // A negative or nonnumeric value is a corrupt distribution,
            // not a rare edge case: sampling from it is forbidden, and the random generator has not yet been used.
            if (!float.IsFinite(value) || value < 0f)
                throw new InvalidOperationException("SAMPLER_INVALID_PROBABILITY_MASS");
            if (value > 0f) lastPositiveIndex = i; // Remember the last nonempty interval.
            mass += value; // Total mass is accumulated in double precision.
        }

        // A nonpositive or nonnumeric total mass is also rejected before using the random generator:
        // otherwise, the random value would be divided across a nonexistent distribution.
        if (!double.IsFinite(mass) || mass <= 0d || lastPositiveIndex < 0)
            throw new InvalidOperationException("SAMPLER_INVALID_PROBABILITY_MASS");

        // Exactly one random-generator call, scaled to the actual total mass: when the sum
        // is slightly below one, there is no longer a gap between the final interval and one.
        double r = random.NextDouble() * mass;
        double acc = 0d; // Cumulative probability sum.
        for (int i = 0; i < n; i++)
        {
            acc += probs.Data[i]; // Right boundary of this candidate's interval.
            // This token's interval extends from the previous cumulative sum to the new one,
            // excluding the right endpoint: only a strict comparison prevents
            // a zero random value from selecting a zero-probability token whose
            // cumulative sum has not advanced yet.
            if (r < acc) return i;
        }

        // Defensive return only for loss of precision during addition: it returns
        // the last candidate with positive probability, not the final vocabulary ID.
        return lastPositiveIndex;
    }
}
