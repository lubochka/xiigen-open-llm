// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment P05-PRIMARY-01: THE ONLY place where arms A and B diverge.
//
// This is a narrow experimental copy of the two changed native methods:
//   C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs
//     ComputeTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets), lines 1116..1149;
//     BackwardLogProbs(PolicyLogProbGraph graph, float upstream), lines 1152..1201.
// The product file is not changed by a single byte; the copy lives only inside
// the isolated host of the experiment.
//
// What these two methods compute, in human words. When the model learns
// a preference, it needs one "score of the answer": how plausible the whole answer is
// for it. The score is made up of the scores of the separate tokens of the answer.
//
//   Arm A (the present behaviour of the trainer, "the sum"):
//       the score of the answer = the sum of the scores of all the scored tokens.
//       The longer the answer, the more summands, and each summand
//       is negative; so a long answer automatically gets a worse
//       score simply for its length.
//
//   Arm B (the change under check, "the weighted mean"):
//       the score of the answer = the sum of the scores divided by the total weight of the very same
//       scored positions. The set of scored positions is the very same; only
//       the denominator changes.
//
// The consistency is mandatory: the denominator of the derivative must match
// the denominator of the score. Therefore in arm B the derivative is also divided by the same
// total weight. If the score is divided and the derivative is not, the training
// will go along a different surface from the one we measure, and the experiment will be unfit.
//
// The native correspondence line by line: the native method already knows both reductions,
// it chooses between them by the flag sumTargets, which is hard-coded by the equality of
// MaterialVersion to the exact material. Arm A repeats the branch sumTargets=true,
// arm B the branch sumTargets=false applied to the same answer mask.

namespace ContinuousLearning;

using TensorCore.Core; // The logits tensor and its shape are taken from here.

/// <summary>The way of reducing the scores of the answer's tokens to one score of the answer.</summary>
public enum P05Q01Reduction
{
    /// <summary>Arm A: the sum over the scored positions, the present behaviour of the trainer.</summary>
    ResponseSum = 0,

    /// <summary>Arm B: the weighted mean over the same scored positions.</summary>
    ResponseWeightedMean = 1
}

/// <summary>The outcome of one reduction: the score itself and what it is made of.</summary>
/// <param name="Value">The score of the answer after the chosen reduction.</param>
/// <param name="RawSum">The raw sum of the token scores: it is the same in both arms.</param>
/// <param name="MaskWeight">The total weight of the scored positions, the denominator of the mean.</param>
/// <param name="ScoredPositions">How many positions really took part in the score.</param>
public readonly record struct P05Q01ReductionOutcome(
    float Value,
    float RawSum,
    float MaskWeight,
    int ScoredPositions);

/// <summary>
/// A narrow experimental copy of the reduction of the answer's score and of its derivative.
/// Exactly the denominator differs between arms A and B; everything else matches.
/// </summary>
public static class P05Q01ResponseReduction
{
    /// <summary>
    /// The score of the answer over the scored positions of the mask. It repeats the native
    /// ComputeTargetLogProbs character for character, but the denominator is chosen by the arm.
    /// </summary>
    /// <param name="logits">The model's output: [1, sequence length, vocabulary size].</param>
    /// <param name="ids">The token numbers of the sequence: [1, sequence length].</param>
    /// <param name="mask">The mask of the scored positions: the weight of each position of the answer.</param>
    /// <param name="reduction">Which exact reduction is applied in this arm.</param>
    public static P05Q01ReductionOutcome Reduce(Tensor logits, Tensor ids, Tensor mask, P05Q01Reduction reduction)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no score.
        ArgumentNullException.ThrowIfNull(ids); // Without the token numbers there is no target.
        ArgumentNullException.ThrowIfNull(mask); // Without the mask it is unknown what to score.

        int t = logits.Shape.Dimensions[1]; // The sequence length.
        int v = logits.Shape.Dimensions[2]; // The width of the distribution equals the vocabulary size.

        float sum = 0f; // The accumulated sum of the token scores.
        float cnt = 0f; // The accumulated weight of the scored positions: this is the denominator of the mean.
        var scored = 0; // How many positions really took part: only for the report.

        // The shift by one: from the context up to position i the token at position i+1 is predicted.
        for (int i = 0; i < t - 1; i++)
        {
            float maskVal = mask.Data[i + 1]; // The weight of this position of the answer.
            if (maskVal == 0f) continue; // Unscored positions are skipped, as in the native method.

            int targetId = (int)ids.Data[i + 1]; // The number of the token that the model had to predict.

            // The log-softmax of row i, stable against large values.
            float maxVal = float.NegativeInfinity; // The largest value of the row.
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal)
                    maxVal = logits.Data[i * v + j]; // The search for the largest value of the row.

            float logSumExp = 0f; // The sum of exponentials with a shift by the largest value.
            for (int j = 0; j < v; j++)
                logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal); // Accumulating the sum of the exponentials.
            logSumExp = MathF.Log(logSumExp); // The logarithm of this sum.

            float logP = logits.Data[i * v + targetId] - maxVal - logSumExp; // The log-probability of the needed token.
            sum += logP * maskVal; // The contribution of the position to the sum with its weight.
            cnt += maskVal; // The contribution of the position to the denominator.
            scored++; // One more position actually scored.
        }

        // THE ONLY difference between the arms: what the sum is divided by.
        //   A: it is not divided at all; this is the present behaviour of the trainer.
        //   B: it is divided by the total weight of the same positions, the weighted mean.
        float value = reduction == P05Q01Reduction.ResponseSum
            ? sum // Arm A: the sum as it is.
            : cnt > 0f ? sum / cnt : 0f; // Arm B: the weighted mean over the same set of positions.

        return new P05Q01ReductionOutcome(value, sum, cnt, scored); // The score and everything it is made of.
    }

    /// <summary>
    /// The very same reduction, but computed in double precision. It is needed ONLY
    /// by the harness control: the central difference with the step 1e-3 subtracts two almost
    /// equal numbers, and with a sum over many tokens (a quantity of the order of several
    /// tens) single precision does not resolve such a difference: its own
    /// granularity of about 2.6e-6 is comparable with the difference itself. This is a property of the measuring
    /// instrument and not of the formula under check, so the instrument computes in double
    /// precision, and the tolerance of the passport stays the former one.
    /// The formula is character for character the same as in <see cref="Reduce"/>; only the type of the numbers changes.
    /// </summary>
    /// <param name="logitsData">The values of the model's output in double precision.</param>
    /// <param name="ids">The token numbers of the sequence.</param>
    /// <param name="mask">The mask of the scored positions: THE SAME as in the ordinary reduction.</param>
    /// <param name="sequenceLength">The sequence length.</param>
    /// <param name="vocabWidth">The vocabulary size.</param>
    /// <param name="reduction">Which reduction is applied.</param>
    public static double ReduceDouble(
        double[] logitsData, Tensor ids, Tensor mask, int sequenceLength, int vocabWidth, P05Q01Reduction reduction)
    {
        ArgumentNullException.ThrowIfNull(logitsData); // Without the output values there is no score.
        ArgumentNullException.ThrowIfNull(ids); // Without the token numbers there is no target.
        ArgumentNullException.ThrowIfNull(mask); // Without the mask it is unknown what to score.

        double sum = 0d; // The accumulated sum of the token scores.
        double cnt = 0d; // The accumulated weight of the scored positions: the same denominator as in the ordinary reduction.

        for (int i = 0; i < sequenceLength - 1; i++)
        {
            double maskVal = mask.Data[i + 1]; // The weight of this position of the answer from THE SAME mask.
            if (maskVal == 0d) continue; // Unscored positions are skipped.

            int targetId = (int)ids.Data[i + 1]; // The number of the needed token.

            double maxVal = double.NegativeInfinity; // The largest value of the row.
            for (int j = 0; j < vocabWidth; j++)
                if (logitsData[i * vocabWidth + j] > maxVal) maxVal = logitsData[i * vocabWidth + j]; // The search for the largest value.

            double logSumExp = 0d; // The sum of exponentials with a shift.
            for (int j = 0; j < vocabWidth; j++)
                logSumExp += Math.Exp(logitsData[i * vocabWidth + j] - maxVal); // Accumulating the sum of the exponentials.
            logSumExp = Math.Log(logSumExp); // The logarithm of this sum.

            double logP = logitsData[i * vocabWidth + targetId] - maxVal - logSumExp; // The log-probability of the needed token.
            sum += logP * maskVal; // The contribution of the position to the sum.
            cnt += maskVal; // The contribution of the position to the denominator.
        }

        // The same choice of the denominator as in single precision.
        return reduction == P05Q01Reduction.ResponseSum ? sum : cnt > 0d ? sum / cnt : 0d;
    }

    /// <summary>
    /// The total weight of the scored positions without a model pass: the denominator of the mean.
    /// </summary>
    public static float MaskWeight(Tensor mask, int sequenceLength)
    {
        ArgumentNullException.ThrowIfNull(mask); // Without the mask there is no denominator.
        float cnt = 0f; // The accumulator of the weight.
        for (int i = 0; i < sequenceLength - 1; i++) cnt += mask.Data[i + 1]; // The same positions as in the score.
        return cnt; // The ready denominator.
    }

    /// <summary>
    /// The derivative of the answer's score with respect to the values of the model's output, WITHOUT launching
    /// the backward pass over the graph. The harness control needs it: it is compared with
    /// the central difference. It repeats the native BackwardLogProbs up to the line
    /// where that one calls logits.Backward.
    /// </summary>
    /// <param name="logits">The model's output with respect to which the derivative is taken.</param>
    /// <param name="ids">The token numbers of the sequence.</param>
    /// <param name="mask">The mask of the scored positions.</param>
    /// <param name="upstream">The multiplier from above: the derivative of the loss with respect to the answer's score.</param>
    /// <param name="reduction">Which reduction is applied in this arm.</param>
    public static float[] LogitGradient(Tensor logits, Tensor ids, Tensor mask, float upstream, P05Q01Reduction reduction)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no derivative.
        ArgumentNullException.ThrowIfNull(ids); // Without the token numbers there is no target.
        ArgumentNullException.ThrowIfNull(mask); // Without the mask it is unknown over what to differentiate.

        int t = logits.Shape.Dimensions[1]; // The sequence length.
        int v = logits.Shape.Dimensions[2]; // Vocabulary size.
        var gradient = new float[logits.Data.Length]; // The place for the derivative of the same shape as the output.

        float cnt = 0f; // The denominator: the total weight of the scored positions.
        for (int i = 0; i < t - 1; i++) cnt += mask.Data[i + 1]; // The same set of positions as in the score.
        if (cnt <= 0f) return gradient; // Without scored positions the derivative is zero.

        // THE ONLY difference between the arms in the derivative: the denominator must match
        // the denominator of the score. Otherwise the training will go along the wrong surface.
        float scale = reduction == P05Q01Reduction.ResponseSum
            ? upstream // Arm A: the multiplier as it is.
            : upstream / cnt; // Arm B: the same denominator as in the weighted mean.

        for (int i = 0; i < t - 1; i++)
        {
            if (mask.Data[i + 1] == 0f) continue; // Unscored positions give no contribution.
            float targetScale = scale * mask.Data[i + 1]; // The multiplier of this position with its weight.

            int targetId = (int)ids.Data[i + 1]; // The number of the needed token.

            float maxVal = float.NegativeInfinity; // The largest value of the row.
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal) maxVal = logits.Data[i * v + j]; // The search for the largest value.

            float expSum = 0f; // The sum of the exponentials of the row.
            var expVals = new float[v]; // The exponentials of the row themselves.
            for (int j = 0; j < v; j++)
            {
                expVals[j] = MathF.Exp(logits.Data[i * v + j] - maxVal); // The exponential with a shift.
                expSum += expVals[j]; // Accumulating the sum.
            }

            // The derivative of the log-softmax with respect to value j equals
            // "one where the target is" minus the softmax; the multiplier comes from above.
            for (int j = 0; j < v; j++)
            {
                float sm = expVals[j] / expSum; // The softmax for value j.
                float oh = j == targetId ? 1f : 0f; // One only at the needed token.
                gradient[i * v + j] += (oh - sm) * targetScale; // Accumulating the derivative.
            }
        }

        return gradient; // The ready derivative with respect to the values of the model's output.
    }

    /// <summary>
    /// Accumulates the derivative into the graph itself and launches the backward pass.
    /// This is the full native path of BackwardLogProbs with the same only difference.
    /// </summary>
    /// <param name="logits">The model's output with a live computation graph.</param>
    /// <param name="ids">The token numbers of the sequence.</param>
    /// <param name="mask">The mask of the scored positions.</param>
    /// <param name="upstream">The multiplier from above: the derivative of the loss with respect to the answer's score.</param>
    /// <param name="reduction">Which reduction is applied in this arm.</param>
    public static void Backward(Tensor logits, Tensor ids, Tensor mask, float upstream, P05Q01Reduction reduction)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no backward pass.

        var contribution = LogitGradient(logits, ids, mask, upstream, reduction); // The same derivative that the control checks.
        if (contribution.Length == 0) return; // An empty contribution does not launch the backward pass.

        logits.Grad ??= TensorOps.ZerosLike(logits); // The place for the accumulated derivative is created at the first contribution.
        for (var index = 0; index < contribution.Length; index++)
            logits.Grad.Data[index] += contribution[index]; // The contribution is accumulated as in the native method.

        logits.Backward(logits.Grad); // The backward pass over the graph: from here the derivative reaches the weights.
    }
}
