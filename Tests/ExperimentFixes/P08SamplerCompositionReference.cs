// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// An independent reference of successive cut-offs when choosing the next token (R28-S1).
//
// Why it is needed. The checks of experiment eight must compare the product choice not
// with itself but with a separately computed expectation. So there is not a single
// reference here to the product sampler and not a single product type: neither Sampler,
// nor Tensor, nor TensorOps. The whole computation goes on plain arrays of double-precision
// numbers by the description of the rules, not by someone else's code.
//
// What it computes. For given logits, a temperature, a number of candidates and a probability
// sum it returns the COMPOSITION of candidates: which token numbers remained and with
// which probability. Separately it is able to choose a token by the accumulated probability with
// the same strict boundary as in the product.
//
// What it does NOT do. It does not access a model, does not train, does not read files and
// does not measure anything about resources.

namespace LlmFromScratch.Tests.ExperimentFixes;

/// <summary>An independent computation of the candidate composition: first the number of candidates, then the probability sum.</summary>
internal static class P08SamplerCompositionReference
{
    /// <summary>The candidate composition: the numbers of the remaining tokens and their probabilities in the same order.</summary>
    internal sealed record Composition(IReadOnlyList<int> TokenIds, IReadOnlyList<double> Probabilities);

    /// <summary>
    /// Computes the candidate composition by the description of the rules: division by the temperature, a mask by the number
    /// of candidates, a cut-off by the probability sum on what is already masked, softmax.
    /// </summary>
    internal static Composition Compose(IReadOnlyList<float> logits, float temperature, int topK, float topP)
    {
        // Without numbers there is nothing to compute: an empty input is an error of the check's own call.
        ArgumentNullException.ThrowIfNull(logits);
        if (logits.Count == 0) throw new ArgumentException("P08_REFERENCE_EMPTY_LOGITS");
        // A zero or negative temperature is the greedy branch, it has no candidate composition.
        if (temperature <= 0f) throw new ArgumentException("P08_REFERENCE_GREEDY_HAS_NO_COMPOSITION");

        // We divide the logits by the temperature exactly as the product does: by multiplying by
        // the inverse value and rounding to single precision at each step.
        float inverseTemperature = 1f / temperature;
        var scaled = new float[logits.Count];
        for (int index = 0; index < scaled.Length; index++)
            scaled[index] = logits[index] * inverseTemperature;

        // The first rule: keep only the k best candidates and set the others
        // to minus infinity. With topK = 0 the rule is off and does not change anything.
        var masked = topK > 0 ? MaskByCandidateCount(scaled, topK) : (float[])scaled.Clone();

        // The second rule: the cut-off by the probability sum. It works on the already
        // masked numbers, so the sum is gathered over the short list.
        var kept = topP < 1.0f ? MaskByProbabilitySum(masked, topP) : masked;

        // Softmax turns the remaining logits into probabilities.
        var probabilities = SoftMaximum(kept);

        // Only tokens with a non-zero probability get into the composition, in ascending order of number:
        // it is exactly in this order that the product goes over the candidates in a random choice.
        var tokenIds = new List<int>();
        var keptProbabilities = new List<double>();
        for (int index = 0; index < probabilities.Length; index++)
        {
            if (probabilities[index] <= 0d) continue;
            tokenIds.Add(index);
            keptProbabilities.Add(probabilities[index]);
        }

        return new Composition(tokenIds, keptProbabilities);
    }

    /// <summary>The greedy choice: the number of the largest logit, with equality the smallest number.</summary>
    internal static int SelectGreedily(IReadOnlyList<float> logits)
    {
        ArgumentNullException.ThrowIfNull(logits);
        if (logits.Count == 0) throw new ArgumentException("P08_REFERENCE_EMPTY_LOGITS");

        int bestIndex = 0; // The number of the largest value found.
        for (int index = 1; index < logits.Count; index++)
            if (logits[index] > logits[bestIndex]) bestIndex = index; // A strict comparison keeps the first of equals.

        return bestIndex;
    }

    /// <summary>
    /// Choosing a token by the accumulated probability with the same strict boundary as in the product:
    /// the right edge of the interval does not belong to the candidate, so a zero mass is not chosen.
    /// </summary>
    internal static int Select(Composition composition, double draw)
    {
        ArgumentNullException.ThrowIfNull(composition);

        double accumulated = 0d; // The accumulated probability of the candidates passed.
        for (int position = 0; position < composition.TokenIds.Count; position++)
        {
            accumulated += composition.Probabilities[position]; // We add the weight of the next candidate.
            if (draw < accumulated) return composition.TokenIds[position]; // A strict boundary, as in the product.
        }

        // The remainder case of the accumulation: the last candidate of the composition.
        return composition.TokenIds[^1];
    }

    /// <summary>The boundaries of the accumulated probability of the composition: one for each candidate.</summary>
    internal static double[] CumulativeBoundaries(Composition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);

        var boundaries = new double[composition.Probabilities.Count]; // The right edge of each candidate's interval.
        double accumulated = 0d; // The accumulated probability of the candidates passed.
        for (int position = 0; position < boundaries.Length; position++)
        {
            accumulated += composition.Probabilities[position]; // We add the weight of the next candidate.
            boundaries[position] = accumulated; // We remember the right edge of its interval.
        }

        return boundaries;
    }

    /// <summary>The mask by the number of candidates: outside the k best it is minus infinity, the others are without changes.</summary>
    private static float[] MaskByCandidateCount(float[] scaled, int topK)
    {
        int candidateCount = Math.Min(topK, scaled.Length); // More candidates than there are cannot be kept.

        // The threshold is the k-th value in descending order; the comparison with it is not strict, so with equal
        // values at the boundary more than k candidates remain. This repeats the product's rule.
        var descending = (float[])scaled.Clone();
        Array.Sort(descending, static (left, right) => right.CompareTo(left)); // The descending order of the values.
        float threshold = descending[candidateCount - 1]; // The smallest of the k largest values.

        var masked = new float[scaled.Length]; // The numbers after the cut-off by the number of candidates.
        for (int index = 0; index < masked.Length; index++)
            masked[index] = scaled[index] >= threshold ? scaled[index] : float.NegativeInfinity;

        return masked;
    }

    /// <summary>
    /// The mask by the probability sum: the candidates are gone over in descending order, and the one before
    /// which the accumulated sum has not yet reached the threshold remains. At least one candidate always remains.
    /// </summary>
    private static float[] MaskByProbabilitySum(float[] masked, float topP)
    {
        var order = DescendingOrder(masked); // The numbers of the candidates in descending order of value.
        var orderedValues = new float[order.Length]; // The values in the same descending order.
        for (int position = 0; position < order.Length; position++)
            orderedValues[position] = masked[order[position]];

        var orderedProbabilities = SoftMaximum(orderedValues); // The renormalisation of what remains.

        var kept = new float[masked.Length]; // The numbers after the cut-off by the probability sum.
        Array.Fill(kept, float.NegativeInfinity); // By default a candidate is excluded.
        double accumulatedBefore = 0d; // The sum of the probabilities of the candidates that stand before the current one.
        for (int position = 0; position < order.Length; position++)
        {
            // A candidate remains if the sum before it has not yet reached the threshold; the first one remains
            // with any positive threshold, because the sum before it equals zero.
            if (accumulatedBefore < topP) kept[order[position]] = masked[order[position]];
            accumulatedBefore += orderedProbabilities[position]; // We shift the accumulated sum.
        }

        // The rule "at least one candidate remains": with a zero threshold the most probable
        // candidate is returned back, otherwise the composition would turn out empty.
        if (float.IsNegativeInfinity(kept[order[0]])) kept[order[0]] = masked[order[0]];

        return kept;
    }

    /// <summary>A stable descending order of numbers: with equal values the smaller number goes first.</summary>
    private static int[] DescendingOrder(float[] values)
    {
        var order = new int[values.Length]; // The numbers of the candidates in the original order.
        for (int index = 0; index < order.Length; index++) order[index] = index;

        // The sorting is stable by construction: the comparison key includes the number itself,
        // so equal values keep the ascending order of numbers, as in the product.
        Array.Sort(order, (left, right) =>
        {
            int byValue = values[right].CompareTo(values[left]); // First the larger value.
            return byValue != 0 ? byValue : left.CompareTo(right); // With equality, the smaller number.
        });

        return order;
    }

    /// <summary>Softmax: subtracting the largest, the exponential function, normalisation.</summary>
    private static double[] SoftMaximum(float[] values)
    {
        double maximum = double.NegativeInfinity; // The largest value of the set.
        foreach (var value in values)
            if (value > maximum) maximum = value;

        var exponentials = new double[values.Length]; // The unnormalised weights of the candidates.
        double sum = 0d; // The sum of the weights for the normalisation.
        for (int index = 0; index < values.Length; index++)
        {
            // An excluded candidate has minus infinity, and its weight equals zero.
            exponentials[index] = float.IsNegativeInfinity(values[index]) ? 0d : Math.Exp(values[index] - maximum);
            sum += exponentials[index];
        }

        var probabilities = new double[values.Length]; // The finished probabilities of the candidates.
        for (int index = 0; index < probabilities.Length; index++)
            probabilities[index] = exponentials[index] / sum;

        return probabilities;
    }
}
