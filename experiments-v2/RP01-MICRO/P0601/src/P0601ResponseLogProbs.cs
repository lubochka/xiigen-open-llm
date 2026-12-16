// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment P06-PRIMARY-01: a narrow experimental copy of the answer's score and of its
// derivative. Copied character for character from the native path:
//   C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs
//     ComputeTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets), lines 1116..1149;
//     BackwardLogProbs(PolicyLogProbGraph graph, float upstream), lines 1152..1201.
//
// IMPORTANT for this experiment. There is NO switch between the arms here. The exact pair
// material always goes along the native branch sumTargets = true (the sum of the scores of the answer's
// tokens), and both branches of the experiment, A and B, go exactly through it. The arms can be
// told apart only by the file src/B/P0601TeachingVectorFactor.cs, that is, by the values
// of the training vector themselves. This file is the same for both arms and exists only
// because the native methods are closed (private) and are not called from outside.
//
// The product file is not changed by a single byte.

namespace ContinuousLearning;

using TensorCore.Core; // The tensor of the model's output and its shape are taken from here.

/// <summary>The outcome of scoring one side of a pair: the score itself and what it is made of.</summary>
/// <param name="Value">The score of the answer: the sum of the scores of the scored tokens (the native branch of the exact material).</param>
/// <param name="MaskWeight">The total weight of the scored positions; with one answer token it equals one.</param>
/// <param name="ScoredPositions">How many positions really took part in the score.</param>
public readonly record struct P0601LogProbOutcome(
    float Value,
    float MaskWeight,
    int ScoredPositions);

/// <summary>A narrow experimental copy of the native score of the answer and of its derivative.</summary>
public static class P0601ResponseLogProbs
{
    /// <summary>
    /// The score of the answer over the scored positions of the mask. It repeats the native
    /// ComputeTargetLogProbs with sumTargets = true, that is, the branch of the exact material.
    /// </summary>
    /// <param name="logits">The model's output: [1, sequence length, vocabulary size].</param>
    /// <param name="ids">The token numbers of the sequence: [1, sequence length].</param>
    /// <param name="mask">The mask of the scored positions: the weight of each position of the answer.</param>
    public static P0601LogProbOutcome Reduce(Tensor logits, Tensor ids, Tensor mask)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no score.
        ArgumentNullException.ThrowIfNull(ids); // Without the token numbers there is no target.
        ArgumentNullException.ThrowIfNull(mask); // Without the mask it is unknown what to score.

        int t = logits.Shape.Dimensions[1]; // The sequence length.
        int v = logits.Shape.Dimensions[2]; // The width of the distribution equals the vocabulary size.

        float sum = 0f; // The accumulated sum of the token scores.
        float cnt = 0f; // The accumulated weight of the scored positions.
        var scored = 0; // How many positions really took part: only for the report.

        // The shift by one: from the context up to position i the token at position i+1 is predicted.
        for (int i = 0; i < t - 1; i++)
        {
            float maskVal = mask.Data[i + 1]; // The weight of this position of the answer.
            if (maskVal == 0f) continue; // Unscored positions are skipped, as in the native method.

            int targetId = (int)ids.Data[i + 1]; // The number of the token that the model had to predict.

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

        return new P0601LogProbOutcome(sum, cnt, scored); // The native branch of the exact material: the sum as it is.
    }

    /// <summary>
    /// The same score in double precision. It is needed ONLY by the control of the instrument: the central
    /// difference subtracts two almost equal numbers, and single precision may not
    /// resolve such a difference. This is a property of the measuring instrument and not of the formula
    /// under check; the tolerances of the passport do not change.
    /// </summary>
    public static double ReduceDouble(
        double[] logitsData, Tensor ids, Tensor mask, int sequenceLength, int vocabWidth)
    {
        ArgumentNullException.ThrowIfNull(logitsData); // Without the output values there is no score.
        ArgumentNullException.ThrowIfNull(ids); // Without the token numbers there is no target.
        ArgumentNullException.ThrowIfNull(mask); // Without the mask it is unknown what to score.

        double sum = 0d; // The accumulated sum of the token scores.

        for (int i = 0; i < sequenceLength - 1; i++)
        {
            double maskVal = mask.Data[i + 1]; // The weight of this position of the answer from THE SAME mask.
            if (maskVal == 0d) continue; // Unscored positions are skipped.

            int targetId = (int)ids.Data[i + 1]; // The number of the needed token.

            double maxVal = double.NegativeInfinity; // The largest value of the row.
            for (int j = 0; j < vocabWidth; j++)
                if (logitsData[i * vocabWidth + j] > maxVal) maxVal = logitsData[i * vocabWidth + j]; // The search for the largest.

            double logSumExp = 0d; // The sum of exponentials with a shift.
            for (int j = 0; j < vocabWidth; j++)
                logSumExp += Math.Exp(logitsData[i * vocabWidth + j] - maxVal); // Accumulating the sum of the exponentials.
            logSumExp = Math.Log(logSumExp); // The logarithm of this sum.

            double logP = logitsData[i * vocabWidth + targetId] - maxVal - logSumExp; // The log-probability of the token.
            sum += logP * maskVal; // The contribution of the position to the sum.
        }

        return sum; // The same branch of the sum as in single precision.
    }

    /// <summary>
    /// The log-probabilities of ALL the tokens of the vocabulary on one output row.
    /// The readout of the panel needs it: one row shows both logP(+) and logP(-) at once,
    /// so exactly one conditional forward pass falls on one prompt.
    /// </summary>
    /// <param name="logits">The model's output.</param>
    /// <param name="row">The number of the output row: it predicts the token at position row+1.</param>
    public static float[] RowLogSoftmax(Tensor logits, int row)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no distribution.
        int v = logits.Shape.Dimensions[2]; // The width of the distribution.
        var result = new float[v]; // The place for the log-probabilities of all the tokens.

        float maxVal = float.NegativeInfinity; // The largest value of the row.
        for (int j = 0; j < v; j++)
            if (logits.Data[row * v + j] > maxVal) maxVal = logits.Data[row * v + j]; // The search for the largest.

        float logSumExp = 0f; // The sum of exponentials with a shift.
        for (int j = 0; j < v; j++) logSumExp += MathF.Exp(logits.Data[row * v + j] - maxVal); // Accumulation.
        logSumExp = MathF.Log(logSumExp); // The logarithm of the sum.

        for (int j = 0; j < v; j++)
            result[j] = logits.Data[row * v + j] - maxVal - logSumExp; // The log-probability of token j.
        return result; // The ready distribution in logarithms.
    }

    /// <summary>
    /// The derivative of the answer's score with respect to the values of the model's output WITHOUT launching the backward
    /// pass. The control of the instrument needs it: it is compared with the central difference.
    /// It repeats the native BackwardLogProbs up to the line where that one calls logits.Backward.
    /// </summary>
    public static float[] LogitGradient(Tensor logits, Tensor ids, Tensor mask, float upstream)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no derivative.
        ArgumentNullException.ThrowIfNull(ids); // Without the token numbers there is no target.
        ArgumentNullException.ThrowIfNull(mask); // Without the mask it is unknown over what to differentiate.

        int t = logits.Shape.Dimensions[1]; // The sequence length.
        int v = logits.Shape.Dimensions[2]; // Vocabulary size.
        var gradient = new float[logits.Data.Length]; // The place for the derivative of the same shape as the output.

        float cnt = 0f; // The total weight of the scored positions.
        for (int i = 0; i < t - 1; i++) cnt += mask.Data[i + 1]; // The same set of positions as in the score.
        if (cnt <= 0f) return gradient; // Without scored positions the derivative is zero.

        float scale = upstream; // The native branch of the exact material: the multiplier goes as it is, without a division.

        for (int i = 0; i < t - 1; i++)
        {
            if (mask.Data[i + 1] == 0f) continue; // Unscored positions give no contribution.
            float targetScale = scale * mask.Data[i + 1]; // The multiplier of this position with its weight.

            int targetId = (int)ids.Data[i + 1]; // The number of the needed token.

            float maxVal = float.NegativeInfinity; // The largest value of the row.
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal) maxVal = logits.Data[i * v + j]; // The search for the largest.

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
    /// Accumulates the derivative into the graph itself and launches the backward pass: the full
    /// native path of BackwardLogProbs for the branch of the exact material.
    /// </summary>
    public static void Backward(Tensor logits, Tensor ids, Tensor mask, float upstream)
    {
        ArgumentNullException.ThrowIfNull(logits); // Without the model's output there is no backward pass.

        var contribution = LogitGradient(logits, ids, mask, upstream); // The same derivative that the control checks.
        if (contribution.Length == 0) return; // An empty contribution does not launch the backward pass.

        logits.Grad ??= TensorOps.ZerosLike(logits); // The place for the accumulated derivative at the first contribution.
        for (var index = 0; index < contribution.Length; index++)
            logits.Grad.Data[index] += contribution[index]; // The contribution is accumulated as in the native method.

        logits.Backward(logits.Grad); // The backward pass over the graph: from here the derivative reaches the weights.
    }
}
