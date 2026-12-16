// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// EXPERIMENT 86. One factor: whether the backward pass is multiplied by the weight of the token.
//
// This is a VERBATIM copy of two private functions of the product module of preference
// training (the file 11.DPO/DpoTrainer.cs, the content fingerprint
// a597ca52916fce736005f30bf55150c417e197ffeefa5c31e74f6e87976eed20):
//   * the forward pass: ComputeTargetLogProbs, lines 1133-1166;
//   * the backward pass: BackwardLogProbs, lines 1169-1218.
// Both functions are private (private static), they cannot be called from the experiment, so
// they are copied. Both arms use ONE copy and differ by exactly
// one logical flag multiplyByMask, which switches on or off
// the only line of the factor (line 1190 of the original).
//
// The faithfulness of the copy of the forward pass is proven by a comparison with the product
// public entry point DpoTrainer.EvaluateMany, which computes the same old
// weighted mean score and makes not a single update.
// The reference of the derivative is deliberately written separately, directly from the formula, in double
// precision: it does not copy the structure of the backward pass.
using TensorCore.Core;

namespace P8601Experiment;

/// <summary>The old weighted mean: the forward pass, the backward pass and an independent reference.</summary>
internal static class P8601LegacyMaskSeam
{
    /// <summary>The outcome of the backward pass: was it performed or silently skipped.</summary>
    internal sealed record BackwardOutcome(bool Performed, float WeightSum, float Scale, float[] LogitGrad);

    // A VERBATIM copy of ComputeTargetLogProbs (11.DPO/DpoTrainer.cs:1133-1166).
    internal static float Forward(Tensor logits, Tensor ids, Tensor mask, bool sumTargets)
    {
        int t      = logits.Shape.Dimensions[1];
        int v      = logits.Shape.Dimensions[2];

        float sum  = 0f;
        float cnt  = 0f;

        // Shift by 1: predict ids[t+1] from the context up to t
        for (int i = 0; i < t - 1; i++)
        {
            float maskVal = mask.Data[i + 1];
            if (maskVal == 0f) continue;

            int targetId = (int)ids.Data[i + 1];

            // LogSoftmax of row i
            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal)
                    maxVal = logits.Data[i * v + j];

            float logSumExp = 0f;
            for (int j = 0; j < v; j++)
                logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
            logSumExp = MathF.Log(logSumExp);

            float logP = logits.Data[i * v + targetId] - maxVal - logSumExp;
            sum += logP * maskVal;
            cnt += maskVal;
        }

        return sumTargets ? sum : cnt > 0f ? sum / cnt : 0f;
    }

    // A VERBATIM copy of BackwardLogProbs (11.DPO/DpoTrainer.cs:1169-1218).
    // The only difference from the original is the flag multiplyByMask in the line of the factor.
    //   multiplyByMask = true: arm B, the present product code (line 1190 as it is);
    //   multiplyByMask = false: arm A, the historical ablation, the same share
    //                            for all positive weights.
    internal static BackwardOutcome Backward(
        Tensor logits, Tensor ids, Tensor mask, bool sumTargets,
        float upstream, bool multiplyByMask, bool applyToGraph)
    {
        int t      = logits.Shape.Dimensions[1];
        int v      = logits.Shape.Dimensions[2];

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits);

        float cnt = 0f;
        for (int i = 0; i < t - 1; i++)
            cnt += mask.Data[i + 1];
        // A degenerate input: the original makes a SILENT exit without an exception.
        if (cnt <= 0f) return new BackwardOutcome(false, cnt, 0f, (float[])logits.Grad.Data.Clone());

        float scale = sumTargets ? upstream : upstream / cnt;

        for (int i = 0; i < t - 1; i++)
        {
            if (mask.Data[i + 1] == 0f) continue;
            // ↓↓↓ THE ONLY LINE OF THE FACTOR (the original: line 1190) ↓↓↓
            float targetScale = multiplyByMask ? scale * mask.Data[i + 1] : scale;
            // ↑↑↑ THE ONLY LINE OF THE FACTOR ↑↑↑

            int targetId = (int)ids.Data[i + 1];

            // Softmax of row i
            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal) maxVal = logits.Data[i * v + j];

            float expSum = 0f;
            var expVals  = new float[v];
            for (int j = 0; j < v; j++)
            {
                expVals[j] = MathF.Exp(logits.Data[i * v + j] - maxVal);
                expSum    += expVals[j];
            }

            for (int j = 0; j < v; j++)
            {
                float sm = expVals[j] / expSum;
                float oh = j == targetId ? 1f : 0f;
                logits.Grad.Data[i * v + j] += (oh - sm) * targetScale;
            }
        }

        var snapshot = (float[])logits.Grad.Data.Clone();
        // The original passes the accumulated gradient into the graph (line 1217).
        if (applyToGraph) logits.Backward(logits.Grad);
        return new BackwardOutcome(true, cnt, scale, snapshot);
    }

    /// <summary>The multiplier of a position: what the original calls targetScale. For the table of the report.</summary>
    internal static double PositionScale(Tensor mask, int targetIndex, double upstream,
        bool sumTargets, bool multiplyByMask)
    {
        double weightSum = 0;
        for (int i = 0; i < mask.Data.Length - 1; i++) weightSum += mask.Data[i + 1];
        if (weightSum <= 0) return 0;
        var scale = sumTargets ? upstream : upstream / weightSum;
        return multiplyByMask ? scale * mask.Data[targetIndex] : scale;
    }

    // An INDEPENDENT reference: the analytical derivative of the weighted mean
    // written directly from the formula S = sum(weight*logprob)/sum(weight),
    // dS/dz[i][j] = (weight[i+1]/sum(weight)) * (one_on_target - softmax[i][j]),
    // in double precision. The structure of the backward pass is not copied here.
    internal static double[] GradOracle(double[] logits, Tensor ids, Tensor mask, int t, int v,
        bool sumTargets, double upstream)
    {
        double weightSum = 0;
        for (int i = 0; i < t - 1; i++) weightSum += mask.Data[i + 1];
        var grad = new double[logits.Length];
        if (weightSum <= 0) return grad;
        var outer = sumTargets ? upstream : upstream / weightSum;
        for (int i = 0; i < t - 1; i++)
        {
            double weight = mask.Data[i + 1];
            if (weight == 0) continue;
            var target = (int)ids.Data[i + 1];
            var max = double.NegativeInfinity;
            for (int j = 0; j < v; j++) if (logits[i * v + j] > max) max = logits[i * v + j];
            double expSum = 0;
            for (int j = 0; j < v; j++) expSum += Math.Exp(logits[i * v + j] - max);
            for (int j = 0; j < v; j++)
            {
                var softmax = Math.Exp(logits[i * v + j] - max) / expSum;
                grad[i * v + j] = outer * weight * ((j == target ? 1d : 0d) - softmax);
            }
        }
        return grad;
    }

    // An INDEPENDENT forward pass in double precision for the finite differences:
    // the same formula written anew, without turning to the copy above.
    internal static double ForwardOracle(double[] logits, Tensor ids, Tensor mask, int t, int v,
        bool sumTargets)
    {
        double sum = 0, weightSum = 0;
        for (int i = 0; i < t - 1; i++)
        {
            double weight = mask.Data[i + 1];
            if (weight == 0) continue;
            var target = (int)ids.Data[i + 1];
            var max = double.NegativeInfinity;
            for (int j = 0; j < v; j++) if (logits[i * v + j] > max) max = logits[i * v + j];
            double expSum = 0;
            for (int j = 0; j < v; j++) expSum += Math.Exp(logits[i * v + j] - max);
            sum += weight * (logits[i * v + target] - max - Math.Log(expSum));
            weightSum += weight;
        }
        return sumTargets ? sum : weightSum > 0 ? sum / weightSum : 0d;
    }
}
