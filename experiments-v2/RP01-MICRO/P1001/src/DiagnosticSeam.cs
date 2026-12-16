// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The mechanical diagnostic seam of experiment P10-PRIMARY-01.
//
// What this is in simple words. To check the derivative by brute force, one has to
// be able to compute exactly the same loss value that the product preference
// trainer computes, but on slightly changed weights and without training. The product
// trainer itself does not give this value out in parts. Therefore
// what lies here is a verbatim transfer of exactly three product formulas from the file
// C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs:
//
//   1) the sum of the log-probabilities of the answer (ComputeTargetLogProbs,
//      lines 1116-1149 of the product file), with sumTargets = true;
//   2) the exact loss function of preference training (ExactObjective,
//      lines 1215-1231) together with the auxiliary LogOnePlusPositive;
//   3) the contribution strength of the training vector (VectorSignal, lines 1240-1247).
//
// Not one of the formulas is changed: only the namespace names are rewritten and
// human comments are added. The seam trains nothing, does not call
// the optimizer, does not touch the executed graph of the real step and writes nothing
// into the product state. Both arms need it equally: arm B uses it to compute
// the loss value on the perturbed copies, and arm A checks with the same seam
// that its loss value matched the one that the real step returned.

using TensorCore.Core;

namespace P1001Experiment;

/// <summary>The product loss formulas carried over verbatim without a single change.</summary>
internal static class DiagnosticSeam
{
    /// <summary>The exact address of the source of the formulas: it is printed into the evidence.</summary>
    public const string Source = "C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs";

    /// <summary>The coefficient of the strength of the divergence from the reference; in the product this is the private field Beta = 0.1f.</summary>
    public const float Beta = 0.1f;

    // ── 1. The sum of the log-probabilities of the answer ──────────────────────────
    // A verbatim transfer of ComputeTargetLogProbs(logits, ids, mask, sumTargets)
    // from the product file, lines 1116-1149. The logic of the shift by one position,
    // the order of the summation and the way of the stable computation are kept in full.

    /// <summary>The same sum of the log-probabilities over the labelled positions of the answer.</summary>
    public static float ComputeTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets)
    {
        int t = logits.Shape.Dimensions[1]; // How many positions there are in the input.
        int v = logits.Shape.Dimensions[2]; // How many tokens there are in the vocabulary.

        float sum = 0f; // The accumulated sum of the log-probabilities.
        float cnt = 0f; // The accumulated weight of the labelled positions.

        // Shift by 1: predict ids[t+1] from the context up to t
        for (int i = 0; i < t - 1; i++)
        {
            float maskVal = mask.Data[i + 1]; // Whether the next position belongs to the answer.
            if (maskVal == 0f) continue; // The positions of the prompt are not part of the loss value.

            int targetId = (int)ids.Data[i + 1]; // Which token had to be predicted.

            // LogSoftmax of row i
            float maxVal = float.NegativeInfinity; // The largest number of the row, for stability.
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal)
                    maxVal = logits.Data[i * v + j];

            float logSumExp = 0f; // The sum of the shifted exponentials.
            for (int j = 0; j < v; j++)
                logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
            logSumExp = MathF.Log(logSumExp); // The logarithm of the normalising sum.

            float logP = logits.Data[i * v + targetId] - maxVal - logSumExp; // The log-probability of the needed token.
            sum += logP * maskVal; // The contribution of this position of the answer.
            cnt += maskVal; // The accumulated weight.
        }

        return sumTargets ? sum : cnt > 0f ? sum / cnt : 0f; // The exact material uses the sum.
    }

    // ── 2. The exact loss function of preference training ──────────────────────────
    // A verbatim transfer of ExactObjective(margin) and LogOnePlusPositive(z)
    // from the product file, lines 1215-1231.

    /// <summary>The same exact loss value and its derivative with respect to the preference margin.</summary>
    public static (float Loss, float Derivative) ExactObjective(float margin)
    {
        var tail = MathF.Exp(-MathF.Abs(margin)); // The tail of the exponential function.
        var loss = MathF.Max(0f, -margin) + LogOnePlusPositive(tail); // The stable form of the softplus.
        // Avoid subtracting one from a sigmoid rounded to one at positive margins.
        var derivative = margin >= 0f ? -tail / (1f + tail) : -1f / (1f + tail); // The derivative of the loss with respect to the margin.
        return (loss, derivative); // The loss value and its derivative together.
    }

    // z lies in [0,1]. Compensate rounding in 1+z using double arithmetic;
    // when even double loses z, log1p(z) rounds to z in float. This keeps
    // representable tails (including margin +100) instead of rounding to zero.

    /// <summary>The same stable logarithm of one with a small addition.</summary>
    public static float LogOnePlusPositive(float z)
    {
        var sum = 1d + z; // The sum in double precision so as not to lose the small addend.
        return sum == 1d ? z : (float)(Math.Log(sum) * (z / (sum - 1d))); // The compensation of the rounding.
    }

    // ── 3. The contribution strength of the training vector ────────────────────────
    // A verbatim transfer of VectorSignal(vector) from the product file, lines 1240-1247.
    // It is needed to compare honestly the analytic derivative with the finite
    // difference: the product trainer multiplies the derivative by exactly this strength.

    /// <summary>The same contribution strength of the training vector to one preference step.</summary>
    public static float VectorSignal(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0)
            return 1f; // An empty vector strengthens nothing.

        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f); // How many cells are really filled.
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f); // A strengthening from 1 to 2.
    }
}
