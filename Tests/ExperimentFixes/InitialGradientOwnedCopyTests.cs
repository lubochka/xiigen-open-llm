// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of starting the backward pass with a given initial gradient
// for the work "Remove the extra copy of the initial gradient" (work identifier
// FIX-IGC, card docs/plans/replanning-possible-diffs/fixes-based-on-
// experiments/61-initial-gradient-owned-copy.md, experiment LFG01).
//
// What is checked here, in human terms. The tensor library can start
// the backward pass not from one but from an initial gradient given from outside:
// this is the standard path of preference training. The question is simple: does this
// initial gradient reach the trainable input with the right numbers, and does
// what is written belong to the tensor itself, or does the tensor go on looking into the array that
// stayed in the hands of the calling side.
//
// What is changed in the product. In the method Tensor.Backward(Tensor initialGradient)
// there stood an external ToArray call: it made a copy of the numbers and gave it to the
// tensor constructor, which copies the input array itself. There were two copyings
// of one and the same numbers per start of the backward pass instead of one. Precisely
// the external call is removed; the tensor's storage still copies unconditionally
// (TensorStorage.cs, the constructor from an array), so the ownership and the isolation
// of the written gradient did not change.
//
// How this is proved, and why the case is exactly this one. The form of an ORDINARY
// caller is taken: standard preference training fills the gradient of the tensor itself
// and then passes that same gradient back, logits.Backward(logits.Grad) in
// 11.DPO/DpoTrainer.cs and 04.TrainingLoop/Trainer.cs. This is the most dangerous case
// of ownership: the seed gradient and the former gradient are one and the same object, and the array
// of the seed stays in the hands of the calling side after the return. The expected
// numbers are written out independently from the rule of the derivative, not taken from the answer
// itself: the derivative of multiplying by a constant factor equals this factor,
// so the initial gradient multiplied by three comes into the trainable input.
//
// The budget of this check. Two tiny tensors of two numbers each right in main
// memory, one backward pass. Not a single model, not a single optimizer step,
// not a single preference pair, not a single disk access.
//
// What this coverage does NOT prove. It neither measures nor re-measures the cost:
// the memory peak and the time recorded in the register were accepted by the owner on 22 November 2026 and
// are not gates; here they are not checked at all. It does not prove
// a memory saving and does not replace the training Fact about preserving the
// trained state and the other contract Facts assigned by the card: this slice did not
// create those files.

using TensorCore.Core;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class InitialGradientOwnedCopyTests
{
    // Two numbers per tensor: enough to distinguish the right initial gradient
    // from a substituted value of one and to notice a lost sign, and few enough for the check
    // to stay instantaneous.
    private const int TwoValues = 2;

    // The constant factor of the graph. The derivative with respect to the input equals it, so
    // the expected gradient of the input is computed independently, without consulting the answer.
    private const float GraphFactor = 3f;

    // THE ONLY CASE. The given initial gradient reaches the trainable
    // input with the right numbers, and the written memory is not shared with the array
    // that stayed in the hands of the calling side.
    [Fact]
    public void SeededBackward_KeepsDerivative_AndOwnsItsGradientMemory()
    {
        // A trainable input. Its own values do not affect the gradient here:
        // the derivative of multiplying by a constant factor equals the factor.
        var trainableInput = new Tensor(
            new float[] { 2f, -4f },
            new TensorShape(TwoValues),
            requiresGrad: true);

        // The graph node from which the backward pass starts. Exactly this way preference
        // training starts from the logits.
        var root = TensorOps.Scale(trainableInput, GraphFactor);

        // The form of an ORDINARY caller: first the calling side fills
        // the gradient of the node itself, then passes that same gradient into the backward pass.
        var callerSeed = new Tensor(
            new float[] { 5f, -2f },
            new TensorShape(TwoValues));
        root.Grad = callerSeed;

        root.Backward(root.Grad!);

        // VALUES. The initial gradient is written into the root as it is.
        Assert.NotNull(root.Grad);
        Assert.Equal(5f, root.Grad!.Data[0], precision: 5);
        Assert.Equal(-2f, root.Grad!.Data[1], precision: 5);

        // VALUES. The expectation is independent: the gradient of the input equals the initial
        // gradient multiplied by the factor of the graph, that is, [15, -6].
        Assert.NotNull(trainableInput.Grad);
        Assert.Equal(15f, trainableInput.Grad!.Data[0], precision: 5);
        Assert.Equal(-6f, trainableInput.Grad!.Data[1], precision: 5);

        // NOT SHARING MEMORY. The written gradient is a new tensor with its own
        // array, not the seed itself and not its array.
        Assert.NotSame(callerSeed, root.Grad);
        Assert.NotSame(callerSeed.Data, root.Grad!.Data);

        // NOT SHARING MEMORY, the main check. The calling side corrupts
        // the source array of the seed after the start, just as preference
        // training writes into logits.Grad.Data before the next step.
        // The computed gradient must keep its values.
        callerSeed.Data[0] = 999f;
        callerSeed.Data[1] = 999f;
        Assert.Equal(5f, root.Grad!.Data[0], precision: 5);
        Assert.Equal(-2f, root.Grad!.Data[1], precision: 5);
        Assert.Equal(15f, trainableInput.Grad!.Data[0], precision: 5);
        Assert.Equal(-6f, trainableInput.Grad!.Data[1], precision: 5);
    }
}
