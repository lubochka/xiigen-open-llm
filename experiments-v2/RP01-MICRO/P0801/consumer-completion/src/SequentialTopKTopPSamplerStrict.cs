// Arm B of the completion check R28-S1: the successive cut-offs "first K, then p".
//
// HOW THIS DIFFERS FROM THE HISTORICAL COPY. The historical copy of arm B
// C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/src/B/P0801SequentialTopKTopPSampler.cs
// (line 128) contains the former NON-STRICT boundary of the accumulated probability
// "r <= acc". The product boundary has since been corrected to the STRICT "r < acc"
// (09.Inference/Sampler.cs, line 100): with a zero random value the old
// condition could choose a token with a zero probability.
//
// It is PRECISELY the corrected strict boundary that is used here, the same as in
// the product. In this way both arms of the completion check have the same choice boundary, and
// the comparison stays a comparison of one factor: the order of the cut-offs.
// The historical copy is not changed and is not declared a product candidate.
//
// Everything else is copied verbatim from the product: the order of applying
// the temperature, the thresholds, the handling of equal values, the protection "at least one
// candidate remains" and the way itself of the random choice by the accumulated probability.
//
// The product code is not copied into the assembly as a whole and is not changed.

using TensorCore.Core; // The tensor and the operations on it are taken from here.

namespace P0801ConsumerCompletion;

/// <summary>Arm B: the successive cut-offs "first by K, then by p", the strict boundary.</summary>
internal static class SequentialTopKTopPSamplerStrict
{
    /// <summary>The probability distribution of the candidates after both cut-offs of arm B.</summary>
    internal static Tensor Distribution(Tensor logits, float temperature, int topK, float topP)
    {
        // We apply the temperature: we divide the logits by the temperature, as in the product.
        var scaled = TensorOps.Scale(logits, 1f / temperature);

        Tensor probs; // The final probability distribution over the whole vocabulary.
        if (topK > 0)
        {
            // First we keep the k most probable candidates, but we do NOT turn them
            // into final probabilities at once, we leave them as logits.
            var kept = TopKMask(scaled, topK);
            // Then we renormalise what remains and apply the cut-off by the total
            // probability p already to it. In the product this step is skipped completely.
            probs = topP < 1.0f
                ? TopPFilter(kept, topP)
                : TensorOps.Softmax(kept, dim: -1);
        }
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP); // Only the second rule, as in the product.
        else
            probs = TensorOps.Softmax(scaled, dim: -1); // Without cut-offs, as in the product.

        return probs; // The distribution from which the random choice is made.
    }

    /// <summary>The sampling of the next token by arm B on the same logits and the same random generator.</summary>
    internal static int Sample(Tensor logits, Random random, float temperature, int topK, float topP)
    {
        ArgumentNullException.ThrowIfNull(random); // Without an explicit random generator the choice is not reproducible.
        // Temperature ≤ 0 → the greedy choice: this behaviour of the product does not change.
        if (temperature <= 0f)
            return TensorOps.Argmax(logits);

        return MultinomialSample(Distribution(logits, temperature, topK, topP), random); // The random choice by the distribution.
    }

    /// <summary>
    /// The cut-off by K without the concluding renormalisation: the same body as in the product's
    /// TopKFilter but without the last Softmax, because the renormalisation is performed
    /// by the next step inside the cut-off by p.
    /// </summary>
    private static Tensor TopKMask(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements; // How many candidates there are in the vocabulary in all.
        k = Math.Min(k, n); // More candidates than there are cannot be kept.

        // We find the k-th largest element through a partial sort.
        var sorted = logits.Data.OrderByDescending(v => v).Take(k).ToArray();
        float threshold = sorted[^1]; // the smallest of the top-k

        var filtered = new float[n]; // Logits after candidate-count filtering.
        for (int i = 0; i < n; i++)
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return new Tensor(filtered, logits.Shape); // Logits remain and not probabilities.
    }

    /// <summary>A verbatim copy of the product's cut-off by the total probability p.</summary>
    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements; // How many candidates there are in the vocabulary in all.

        // Sort in descending order.
        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits);

        // Softmax of the sorted ones → the accumulated sum. This is exactly the renormalisation
        // of what is left after the cut-off by K.
        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1);
        var cumProbs = TensorOps.CumSum(sortedProbs, dim: 0);

        // We mask the candidates outside the nucleus.
        var filtered = new float[n]; // The logits after the cut-off by the total probability.
        for (int i = 0; i < n; i++)
        {
            float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1]; // The accumulated sum before this candidate.
            int origIdx = (int)sortedIdx.Data[i]; // Its original number in the vocabulary.
            filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
        }

        // At least one candidate must remain (the first is the most probable one).
        int topIdx = (int)sortedIdx.Data[0];
        if (float.IsNegativeInfinity(filtered[topIdx]))
            filtered[topIdx] = logits.Data[topIdx];

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1); // The final probabilities.
    }

    /// <summary>
    /// The random choice by the accumulated probability with the CORRECTED strict boundary.
    /// The candidate's interval extends from the former accumulated sum to the new one,
    /// and the right edge does not belong to it: only a strict comparison does not let
    /// a zero random value hit a candidate with a zero probability.
    /// This is the same boundary as now in the product (Sampler.cs, line 100), and it
    /// differs from the historical copy of arm B, where "r &lt;= acc" stood.
    /// </summary>
    private static int MultinomialSample(Tensor probs, Random random)
    {
        double r = random.NextDouble(); // The only random value of this choice.
        double acc = 0; // The accumulated probability of the candidates passed.
        for (int i = 0; i < probs.Shape.TotalElements; i++)
        {
            acc += probs.Data[i]; // The probability of the candidate is added to the accumulated sum.
            if (r < acc) return i; // The strict boundary: a zero mass is never chosen.
        }
        return probs.Shape.TotalElements - 1; // The remainder case: the last candidate of the vocabulary.
    }
}
