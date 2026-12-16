// The diagnostics of experiment P08-PRIMARY-01: the restoration of the list of the kept candidates
// and of their probabilities ONLY for the sake of writing them into the raw evidence.
//
// Why it is needed. The product filters TopKFilter and TopPFilter are declared private
// inside 09.Inference/Sampler.cs, so the list itself of the kept candidates and their
// probabilities are not given out. The actual choice of the token in arm A is made by
// THE REAL product function through the bridge; this file only repeats its
// arithmetic so that the report can show what exactly was left after the cut-off.
//
// The honest boundary. This is a repetition and not the product code itself. Therefore the experiment
// necessarily compares: the token predicted by the restored distribution and
// by the random number that actually came out must match the token that
// the real sampling function returned. A divergence is a refusal of the experiment and not a remark.

using TensorCore.Core;

namespace P0801Experiment;

/// <summary>The restoration of the candidate distribution of both arms for the raw evidence.</summary>
internal static class P0801FilterDiagnostics
{
    /// <summary>The distribution of arm A: a repetition of the product order "K, else p".</summary>
    internal static Tensor DistributionArmA(Tensor logits, float temperature, int topK, float topP)
    {
        // We apply the temperature: we divide the logits by the temperature.
        var scaled = TensorOps.Scale(logits, 1f / temperature);

        Tensor probs;
        if (topK > 0)
            probs = TopKFilter(scaled, topK);
        else if (topP < 1.0f)
            probs = TopPFilter(scaled, topP);
        else
            probs = TensorOps.Softmax(scaled, dim: -1);

        return probs;
    }

    /// <summary>The distribution of arm B is taken directly from its own function.</summary>
    internal static Tensor DistributionArmB(Tensor logits, float temperature, int topK, float topP)
        => P0801SequentialTopKTopPSampler.Distribution(logits, temperature, topK, topP);

    /// <summary>Which token the cumulative sampling will choose with an already known random number.</summary>
    internal static int PredictFromDraw(Tensor probs, double draw)
    {
        double acc = 0;
        for (int i = 0; i < probs.Shape.TotalElements; i++)
        {
            acc += probs.Data[i];
            if (draw <= acc) return i;
        }
        return probs.Shape.TotalElements - 1;
    }

    /// <summary>The numbers of the candidates that received a nonzero probability.</summary>
    internal static int[] Support(Tensor probs)
        => Enumerable.Range(0, probs.Shape.TotalElements)
            .Where(i => probs.Data[i] > 0f)
            .ToArray();

    // Below is a one-to-one repetition of two private product filters.

    private static Tensor TopKFilter(Tensor logits, int k)
    {
        int n = logits.Shape.TotalElements;
        k = Math.Min(k, n);

        var sorted = logits.Data.OrderByDescending(v => v).Take(k).ToArray();
        float threshold = sorted[^1];

        var filtered = new float[n];
        for (int i = 0; i < n; i++)
            filtered[i] = logits.Data[i] >= threshold ? logits.Data[i] : float.NegativeInfinity;

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
    }

    private static Tensor TopPFilter(Tensor logits, float p)
    {
        int n = logits.Shape.TotalElements;

        var (sortedVals, sortedIdx) = TensorOps.SortDescending(logits);
        var sortedProbs = TensorOps.Softmax(sortedVals, dim: -1);
        var cumProbs = TensorOps.CumSum(sortedProbs, dim: 0);

        var filtered = new float[n];
        for (int i = 0; i < n; i++)
        {
            float cumPrev = i == 0 ? 0f : cumProbs.Data[i - 1];
            int origIdx = (int)sortedIdx.Data[i];
            filtered[origIdx] = cumPrev < p ? logits.Data[origIdx] : float.NegativeInfinity;
        }

        int topIdx = (int)sortedIdx.Data[0];
        if (float.IsNegativeInfinity(filtered[topIdx]))
            filtered[topIdx] = logits.Data[topIdx];

        return TensorOps.Softmax(new Tensor(filtered, logits.Shape), dim: -1);
    }
}
