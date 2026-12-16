// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// A mechanical seam for an independent control by a finite difference.
//
// Exactly two product formulas of a supervised training step
// (04.TrainingLoop/Trainer.cs) are repeated here verbatim: the value of the loss and the initial gradient
// of the logits. There is no training here: the optimizer is not called, the weights do not change.
// The seam is needed only so that the "head-on" control computes THE SAME scalar that
// a real training step computes, and so that the analytic gradient of the table
// is taken in the same way as inside the step.

using TensorCore.Core; // The tensor, the shape and the operations are taken from here.
using TensorCore.Layers; // The trained array of numbers is taken from here.
using TransformerModel; // The composite model is taken from here.

namespace P1101Experiment;

/// <summary>Two product formulas of the loss carried over without a single change.</summary>
internal static class ProductLossSeam
{
    /// <summary>The token numbers in the form of a tensor, as in Trainer.ToTensor.</summary>
    public static Tensor ToTensor(int[] ids, int batch, int sequenceLength)
    {
        var data = ids.Select(id => (float)id).ToArray(); // The token numbers are kept as floating-point numbers.
        return new Tensor(data, new TensorShape(batch, sequenceLength)); // The shape [batch, length].
    }

    /// <summary>The value of the loss of a lesson, as in Trainer.CrossEntropyLoss with the weight 1.</summary>
    public static float Loss(LlmModel model, int[] inputs, int[] targets)
    {
        var logits = model.Forward(ToTensor(inputs, 1, inputs.Length), training: true); // A real product forward pass.
        return CrossEntropyLoss(logits, targets); // The same average cross-entropy as in the training step.
    }

    /// <summary>The analytic gradient of the embedding table, in the same way as inside the training step.</summary>
    public static float[] AnalyticTableGradient(LlmModel model, Parameter table, int[] inputs, int[] targets)
    {
        table.ZeroGrad(); // The former accumulations must not get into the control.
        var logits = model.Forward(ToTensor(inputs, 1, inputs.Length), training: true); // A real product forward pass.
        BackwardLoss(logits, targets, 1f / inputs.Length); // The same initial derivative of the logits as in the training step.
        return table.Grad is null ? new float[table.Value.Data.Length] : table.Grad.Data.ToArray(); // A snapshot of the gradient of the table.
    }

    /// <summary>A verbatim copy of Trainer.CrossEntropyLoss.</summary>
    private static float CrossEntropyLoss(Tensor logits, int[] targets)
    {
        int batch = logits.Shape.Dimensions[0]; // The size of the batch.
        int sequence = logits.Shape.Dimensions[1]; // The length of the sequence.
        int vocabulary = logits.Shape.Dimensions[2]; // The size of the vocabulary.

        var flatLogits = TensorOps.Reshape(
            logits,
            batch * sequence,
            vocabulary); // Two axes instead of three, as in the product.
        return TensorOps.CrossEntropy(flatLogits, targets); // The product cross-entropy.
    }

    /// <summary>A verbatim copy of Trainer.BackwardLoss.</summary>
    private static void BackwardLoss(Tensor logits, int[] targets, float scale)
    {
        int batch = logits.Shape.Dimensions[0]; // The size of the batch.
        int sequence = logits.Shape.Dimensions[1]; // The length of the sequence.
        int vocabulary = logits.Shape.Dimensions[2]; // The size of the vocabulary.

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits); // The initial gradient of the logits is zeros.

        for (int position = 0; position < batch * sequence; position++)
        {
            float maxValue = float.NegativeInfinity; // The largest logit of the position for stability.
            for (int token = 0; token < vocabulary; token++)
            {
                float value = logits.Data[position * vocabulary + token]; // The logit of a token.
                if (value > maxValue)
                    maxValue = value; // We remember the largest one.
            }

            float exponentialSum = 0f; // The sum of the shifted exponentials.
            for (int token = 0; token < vocabulary; token++)
            {
                exponentialSum += MathF.Exp(
                    logits.Data[position * vocabulary + token] - maxValue); // The accumulation of the sum.
            }

            for (int token = 0; token < vocabulary; token++)
            {
                float softmax = MathF.Exp(
                    logits.Data[position * vocabulary + token] - maxValue)
                    / exponentialSum; // The probability of the token at this position.
                float oneHot = token == targets[position] ? 1f : 0f; // One on the right token.
                logits.Grad.Data[position * vocabulary + token] +=
                    (softmax - oneHot) * scale; // The same derivative as in the product.
            }
        }

        logits.Backward(logits.Grad); // A real product backward pass over the built graph.
    }
}
