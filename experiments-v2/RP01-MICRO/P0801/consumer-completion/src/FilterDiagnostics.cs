// The restoration of the candidate composition and of the choice boundary, only for the sake of raw evidence.
//
// WHAT THIS IS AND WHAT THIS IS NOT. The real token in each row is chosen by the product
// text generator with its sampling function. This file chooses nothing in
// its place: it repeats the arithmetic of the cut-offs so as to write into the receipt the composition
// of the kept candidates, their probabilities and the answer to the question "would the choice diverge
// with the old non-strict and the new strict boundary on the same numbers". The result
// of the restoration is compared with the actual token of the generator; a divergence is
// a refusal of the completion check and not a reason to touch up the numbers.
//
// Arm A here repeats the product order "K, ELSE p"
// (09.Inference/Sampler.cs, lines 30..37), arm B the successive order
// from the neighbouring file of the completion check. The product code is not changed.

using TensorCore.Core; // The tensor and the operations on it are taken from here.

namespace P0801ConsumerCompletion;

/// <summary>Repeating the arithmetic of the cut-offs for the raw evidence of the completion check.</summary>
internal static class FilterDiagnostics
{
    /// <summary>The distribution of arm A: the product order "K, else p".</summary>
    internal static Tensor DistributionArmA(Tensor logits, float temperature, int topK, float topP)
    {
        var scaled = TensorOps.Scale(logits, 1f / temperature); // The temperature is applied first, as in the product.

        Tensor probs; // The final probability distribution over the whole vocabulary.
        if (topK > 0)
            probs = TopKFilter(scaled, topK); // K is set: the p rule is not applied in the product at all.
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP); // K is not set: only the p rule works.
        else
            probs = TensorOps.Softmax(scaled, dim: -1); // There are no cut-offs at all.

        return probs; // The very distribution from which the product makes the choice.
    }

    /// <summary>The distribution of arm B: the successive cut-offs of the same completion check.</summary>
    internal static Tensor DistributionArmB(Tensor logits, float temperature, int topK, float topP)
        => SequentialTopKTopPSamplerStrict.Distribution(logits, temperature, topK, topP);

    /// <summary>The numbers of the candidates whose probability stayed nonzero after the cut-off.</summary>
    internal static int[] Support(Tensor probs)
        => Enumerable.Range(0, probs.Shape.TotalElements).Where(i => probs.Data[i] > 0f).ToArray();

    /// <summary>
    /// The choice by the NEW strict boundary "r &lt; acc": the one that now stands in the product.
    /// The random number generator is not touched here: the number is passed ready-made.
    /// </summary>
    internal static int SelectStrict(Tensor probs, double r)
    {
        double acc = 0; // The accumulated probability of the candidates passed.
        for (int i = 0; i < probs.Shape.TotalElements; i++)
        {
            acc += probs.Data[i]; // The probability of the candidate is added to the accumulated sum.
            if (r < acc) return i; // The right edge of the interval does not belong to it.
        }
        return probs.Shape.TotalElements - 1; // The remainder case: the last candidate of the vocabulary.
    }

    /// <summary>
    /// The choice by the OLD non-strict boundary "r &lt;= acc": the one that remained in the historical
    /// copy of arm B. It is needed only to answer the question whether the boundaries diverge
    /// on these very numbers. It does not take part in the output of the token.
    /// </summary>
    internal static int SelectLegacy(Tensor probs, double r)
    {
        double acc = 0; // The accumulated probability of the candidates passed.
        for (int i = 0; i < probs.Shape.TotalElements; i++)
        {
            acc += probs.Data[i]; // The probability of the candidate is added to the accumulated sum.
            if (r <= acc) return i; // The right edge of the interval belongs to it: the former behaviour.
        }
        return probs.Shape.TotalElements - 1; // The remainder case: the last candidate of the vocabulary.
    }

    /// <summary>A verbatim copy of the product's cut-off by the number of candidates (with the renormalisation).</summary>
    private static Tensor TopKFilter(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements; // How many candidates there are in the vocabulary in all.
        k = Math.Min(k, n); // More candidates than there are cannot be kept.

        var sorted = logits.Data.OrderByDescending(v => v).Take(k).ToArray(); // The first k in descending order.
        float threshold = sorted[^1]; // the smallest of the top-k

        var filtered = new float[n]; // Logits after candidate-count filtering.
        for (int i = 0; i < n; i++)
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1); // The product renormalises right here.
    }

    /// <summary>A verbatim copy of the product's cut-off by the total probability p.</summary>
    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements; // How many candidates there are in the vocabulary in all.

        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits); // The descending order.

        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1); // The renormalisation of the sorted ones.
        var cumProbs = TensorOps.CumSum(sortedProbs, dim: 0); // The accumulated sum of the probabilities.

        var filtered = new float[n]; // The logits after the cut-off by the total probability.
        for (int i = 0; i < n; i++)
        {
            float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1]; // The accumulated sum before this candidate.
            int origIdx = (int)sortedIdx.Data[i]; // Its original number in the vocabulary.
            filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
        }

        int topIdx = (int)sortedIdx.Data[0]; // The most probable candidate.
        if (float.IsNegativeInfinity(filtered[topIdx]))
            filtered[topIdx] = logits.Data[topIdx]; // At least one candidate must remain.

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1); // The final probabilities.
    }
}
