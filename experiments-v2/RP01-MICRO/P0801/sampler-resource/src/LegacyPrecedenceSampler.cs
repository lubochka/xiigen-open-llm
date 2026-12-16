// Arm A of the resource measurement R28-S1: the FORMER rule of the token choice
// ("one rule instead of the other"), reproduced by a local copy inside
// the measuring host.
//
// WHERE THE COPY IS TAKEN FROM. This is the verbatim body of the product file
// C:/Projects/llm_mvp_core/09.Inference/Sampler.cs in its state BEFORE the change
// "both limits work together": commit 563e9b7f96d, its parent,
// the content fingerprint of the former file
// 64f5968eb6d3ee2b225d1d4e19dbd967238d3d441b02033f271c28c1319b7c21.
// The former rule chose ONE branch: with the number of candidates set, the cut-off
// by the probability sum was silently not performed.
//
// WHY A COPY AND NOT A ROLLBACK OF THE PRODUCT. The product file must not be changed even
// temporarily. Both arms must work on one and the same numbers in one run,
// so the former rule lives here, next to the measurement, and nowhere else.
//
// THE SAME CHOICE BOUNDARY. The strict boundary of the accumulated probability "r < acc"
// already stood in the former file (it was corrected earlier, by commit 9a199e5bd60), and
// the same one stands in the product today. So the comparison stays a comparison
// of one factor: the order of the cut-offs and not the choice boundary.
//
// The product code, the product tests, the original host of experiment P0801, the host of the
// completion check consumer-completion and the former results are not changed.

using TensorCore.Core; // The tensor and the operations on it are taken from here.

namespace P0801SamplerResource;

/// <summary>Arm A: the former rule "either the number of candidates or the probability sum".</summary>
internal static class LegacyPrecedenceSampler
{
    /// <summary>The choice of the next token by the former rule on the same logits and the same random generator.</summary>
    internal static int Sample(Tensor logits, Random random, float temperature, int topK, float topP)
    {
        ArgumentNullException.ThrowIfNull(random); // Without an explicit random generator the choice is not reproducible.
        // Temperature ≤ 0 → the greedy choice: this branch in the former rule is the same as now.
        if (temperature <= 0f)
            return TensorOps.Argmax(logits);

        // We apply the temperature: we divide the logits by the temperature.
        var scaled = TensorOps.Scale(logits, 1f / temperature);

        Tensor probs; // The probability distribution of the candidates for the random choice.
        if (topK > 0)
            // THIS IS THE FORMER BEHAVIOUR: the number of candidates is set, so the cut-off by the probability
            // sum is not performed at all, even if it is set too.
            probs = TopKFilter(scaled, topK);
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP); // Only the probability sum is set.
        else
            probs = TensorOps.Softmax(scaled, dim: -1); // There are no limits.

        return MultinomialSample(probs, random); // The random choice by the distribution.
    }

    /// <summary>The former selection by the number of candidates together with the concluding renormalisation.</summary>
    private static Tensor TopKFilter(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements; // Total number of candidates in the vocabulary.
        k = Math.Min(k, n); // Cannot retain more candidates than the vocabulary contains.

        // We find the k-th largest element through a partial sort.
        var sorted = logits.Data.OrderByDescending(v => v).Take(k).ToArray(); // The k largest values.
        float threshold = sorted[^1]; // The smallest of the k best is the cut-off threshold.

        var filtered = new float[n]; // Logits after candidate-count filtering.
        for (int i = 0; i < n; i++)
            // The comparison is not strict: with equal values at the boundary more than k candidates remain.
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1); // The ready probabilities.
    }

    /// <summary>
    /// The former selection by the probability sum. In the settings of this measurement
    /// (the number of candidates is set) this branch is NOT reached by the former rule and
    /// is kept only for the sake of a verbatim copy.
    /// </summary>
    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements; // How many candidates there are in the vocabulary in all.

        // Sort in descending order.
        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits);

        // Softmax of the sorted ones → the accumulated sum.
        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1);
        var cumProbs = TensorOps.CumSum(sortedProbs, dim: 0);

        // We mask the candidates outside the nucleus; the mask is shifted to the right so that
        // the first candidate that exceeded the threshold still belongs to the nucleus.
        var filtered = new float[n]; // The logits after the cut-off by the probability sum.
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

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1); // The ready probabilities.
    }

    /// <summary>
    /// The random choice by the accumulated probability with the strict boundary "r &lt; acc",
    /// exactly the same that stands in the product today. The boundary is the same in both arms,
    /// so only the order of the cut-offs is measured.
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
