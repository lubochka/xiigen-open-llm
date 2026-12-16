// Arm B of experiment P08-PRIMARY-01: a narrow experimental copy of the product token
// sampling from C:/Projects/llm_mvp_core/09.Inference/Sampler.cs (lines 20..99).
//
// THE ONLY FACTOR of the experiment is written here and nowhere else. In the product the two rules
// of cutting off the candidates are joined by an "else": if "keep the K most
// probable ones" is set, the rule "keep the most probable ones until their total probability
// reaches p" is not applied at all. In this copy they are applied
// one after another: first the cut-off by K, then the renormalisation of the remaining
// probabilities, then the cut-off by p already on what is left.
//
// Everything else is copied verbatim: the order of applying the temperature, the thresholds,
// the handling of equal values, the protection "at least one candidate remains" and the way
// itself of the random choice by the accumulated probability.
//
// An inessential difference of form that is not a factor: the branching is moved into
// a separate method Distribution so that the experiment can save the list itself of the kept
// candidates and their probabilities into the raw evidence. The numbers do not change because of this.
//
// The product code is not copied into the assembly as a whole and is not changed: what lives here is
// only the sampling function, and only for the sake of comparing two orders of filtering.

using TensorCore.Core;

namespace P0801Experiment;

/// <summary>Arm B: the successive cut-offs "first by K, then by p".</summary>
internal static class P0801SequentialTopKTopPSampler
{
    // The mark of the beginning of the changed block: the text of the difference between A and B is checked by it.
    // `МАРКЕР-ФАКТОР-НАЧАЛО` (the mark "beginning of the factor": the host looks for exactly this string)
    /// <summary>The probability distribution of the candidates after both cut-offs of arm B.</summary>
    internal static Tensor Distribution(Tensor logits, float temperature, int topK, float topP)
    {
        // We apply the temperature: we divide the logits by the temperature, as in the product.
        var scaled = TensorOps.Scale(logits, 1f / temperature);

        Tensor probs;
        if (topK > 0)
        {
            // First we keep the k most probable candidates, but we do NOT turn them into
            // final probabilities at once, we leave them as logits.
            var kept = TopKMask(scaled, topK);
            // Then we renormalise what remains and apply the cut-off by the total
            // probability p already to it. In the product this step is skipped completely.
            probs = topP < 1.0f
                ? TopPFilter(kept, topP)
                : TensorOps.Softmax(kept, dim: -1);
        }
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP);
        else
            probs = TensorOps.Softmax(scaled, dim: -1);

        return probs;
    }
    // `МАРКЕР-ФАКТОР-КОНЕЦ` (the mark "end of the factor": the host looks for exactly this string)

    /// <summary>The sampling of the next token by arm B on the same logits and the same random generator.</summary>
    internal static int Sample(Tensor logits, Random random, float temperature, int topK, float topP)
    {
        ArgumentNullException.ThrowIfNull(random);
        // Temperature ≤ 0 → greedy (argmax): this behaviour of the product does not change.
        if (temperature <= 0f)
            return TensorOps.Argmax(logits);

        return MultinomialSample(Distribution(logits, temperature, topK, topP), random);
    }

    /// <summary>
    /// The cut-off by K without the concluding renormalisation: the same body as in the product's
    /// TopKFilter but without the last Softmax, because the renormalisation is performed
    /// by the next step inside the cut-off by p.
    /// </summary>
    private static Tensor TopKMask(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements;
        k = Math.Min(k, n);

        // We find the k-th largest element through a partial sort.
        var sorted = logits.Data.OrderByDescending(v => v).Take(k).ToArray();
        float threshold = sorted[^1]; // the smallest of the top-k

        var filtered = new float[n];
        for (int i = 0; i < n; i++)
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return new Tensor(filtered, logits.Shape);
    }

    /// <summary>A verbatim copy of the product's Top-P (nucleus) filter.</summary>
    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements;

        // Sort in descending order.
        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits);

        // Softmax of the sorted ones → cumulative sum. This is exactly the renormalisation
        // of what is left after the cut-off by K.
        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1);
        var cumProbs = TensorOps.CumSum(sortedProbs, dim: 0);

        // We mask the tokens outside the nucleus.
        var filtered = new float[n];
        for (int i = 0; i < n; i++)
        {
            float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1];
            int origIdx = (int)sortedIdx.Data[i];
            filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
        }

        // At least one token must remain (the first is the most probable one).
        int topIdx = (int)sortedIdx.Data[0];
        if (float.IsNegativeInfinity(filtered[topIdx]))
            filtered[topIdx] = logits.Data[topIdx];

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
    }

    /// <summary>A verbatim copy of the product's multinomial sampling.</summary>
    private static int MultinomialSample(Tensor probs, Random random)
    {
        double r = random.NextDouble();
        double acc = 0;
        for (int i = 0; i < probs.Shape.TotalElements; i++)
        {
            acc += probs.Data[i];
            if (r <= acc) return i;
        }
        return probs.Shape.TotalElements - 1;
    }
}
