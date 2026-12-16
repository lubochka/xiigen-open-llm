// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of writing the first contribution of a gradient for the work "Writing
// a gradient does not make an extra copy" (work identifier FIX-AGC, card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 41-grad-accum-copy.md, experiment AGC1).
//
// What is checked here, in human terms. The tensor library computes gradients
// and accumulates them: when several contributions of the backward pass come into one and the same
// trainable parameter, they are added. The very first contribution is special:
// there is nothing to add it to, so it is simply written. The question is simple:
// is it written correctly by value, are the next contributions added to it, and
// does the written memory belong to the gradient itself, or does the gradient go on
// looking into the array that stayed in the hands of the calling side.
//
// What is changed in the product. In the branch of the first contribution (TensorOps.AccumulateGrad)
// there stood an external ToArray call: it made a copy of the numbers and gave it to the
// tensor constructor, which copies the input array itself. There were
// two copyings of one and the same numbers per first contribution instead of one. Precisely the external
// call is removed; the tensor's storage still copies, so the ownership and the isolation
// of the gradient did not change.
//
// How this is proved. Everything goes through ordinary callers: native multiplication and
// addition with a backward pass, without reaching internal members by roundabout
// ways. The expected numbers are written out independently from the rules of the derivative, not taken
// from the answer itself: the derivative of a product with respect to a parameter equals the second
// factor, the derivative of a sum with respect to each summand equals one, the initial
// gradient of the output equals one.
//
// Two cases of not sharing memory, and the second is the main one. The first: the calling
// side corrupts its source array after the write. The second, that very
// dangerous one: native addition gives the accumulation the LIVE gradient of its output,
// which the consumer node goes on owning, and gives it at once to both
// summands. If the first contribution became a reference, the output and both summands
// would end up with one array, and a write into one gradient would silently corrupt another.
//
// The budget of this check. Four tiny tensors of three numbers each right in
// main memory, three backward passes. Not a single model, not a single optimizer
// step, not a single preference pair, not a single disk access.
//
// What this coverage does NOT prove. It neither measures nor re-measures the cost
// of memory: the number recorded in the register for the heap right after a step was accepted
// by the owner on 22 November 2026 and is not a gate; here it is not checked
// at all. It does not prove a speed-up of garbage collection and does not replace the training
// Fact about preserving the trained state and the three contract Facts
// assigned by the card: this slice did not create those files.

using TensorCore.Core;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class GradientAccumulationFirstContributionCopyTests
{
    // Three numbers per tensor: enough to detect addition being replaced by writing,
    // and few enough for the check to stay instantaneous.
    private const int ThreeValues = 3;

    // THE ONLY CASE. The first contribution is written correctly by value, the next
    // contribution is added to it, and in neither of the two cases is the written memory
    // shared with the array of the calling side.
    [Fact]
    public void FirstGradientContribution_IsOwnedCopy_AndNextContributionAdds()
    {
        // A trainable parameter. Its own values do not affect the gradient
        // here: the derivative of a product with respect to a parameter equals the second factor.
        var parameter = new Tensor(
            new float[] { 10f, 20f, 30f },
            new TensorShape(ThreeValues),
            requiresGrad: true);

        // The array of the CALLING side for the first contribution. It stays in the hands of
        // the check, and below the check deliberately corrupts it.
        var callerFirstArray = new float[] { 1f, -2f, 3f };
        var frozenFirstFactor = new Tensor(callerFirstArray, new TensorShape(ThreeValues));

        // THE FIRST CONTRIBUTION through an ordinary caller: native multiplication and a backward
        // pass. The expectation is independent: d(p*f)/dp = f with an output gradient of 1,
        // so exactly [1, -2, 3] comes into the parameter.
        var firstProduct = TensorOps.Multiply(parameter, frozenFirstFactor);
        firstProduct.Backward();

        Assert.NotNull(parameter.Grad);
        Assert.Equal(1f, parameter.Grad!.Data[0], precision: 5);
        Assert.Equal(-2f, parameter.Grad!.Data[1], precision: 5);
        Assert.Equal(3f, parameter.Grad!.Data[2], precision: 5);

        // NOT SHARING MEMORY, the first case: the calling side corrupts its
        // source array after the write. The accumulated gradient must stay
        // the same, and the arrays must be different objects.
        callerFirstArray[0] = 99f;
        callerFirstArray[1] = 99f;
        Assert.NotSame(callerFirstArray, parameter.Grad!.Data);
        Assert.Equal(1f, parameter.Grad!.Data[0], precision: 5);
        Assert.Equal(-2f, parameter.Grad!.Data[1], precision: 5);

        // THE NEXT CONTRIBUTION: a second path into the same parameter. The expectation is independent,
        // the addition of two contributions: [1, -2, 3] + [4, 5, -6] = [5, 3, -3].
        var frozenSecondFactor = new Tensor(
            new float[] { 4f, 5f, -6f },
            new TensorShape(ThreeValues));
        var secondProduct = TensorOps.Multiply(parameter, frozenSecondFactor);
        secondProduct.Backward();

        Assert.Equal(5f, parameter.Grad!.Data[0], precision: 5);
        Assert.Equal(3f, parameter.Grad!.Data[1], precision: 5);
        Assert.Equal(-3f, parameter.Grad!.Data[2], precision: 5);

        // NOT SHARING MEMORY, the second and main case: native addition gives the
        // accumulation the live gradient of its output for both summands at once. Both
        // summands receive their first contribution from one and the same foreign array.
        var left = new Tensor(
            new float[] { 7f, 8f, 9f },
            new TensorShape(ThreeValues),
            requiresGrad: true);
        var right = new Tensor(
            new float[] { 1f, 1f, 1f },
            new TensorShape(ThreeValues),
            requiresGrad: true);
        var sum = TensorOps.Add(left, right);
        sum.Backward();

        // The expectation is independent: d(l+r)/dl = d(l+r)/dr = 1 with an output gradient of 1.
        Assert.Equal(1f, left.Grad!.Data[0], precision: 5);
        Assert.Equal(1f, right.Grad!.Data[0], precision: 5);

        // Three different arrays: the output has its own, and each summand has its own.
        Assert.NotSame(sum.Grad!.Data, left.Grad!.Data);
        Assert.NotSame(sum.Grad!.Data, right.Grad!.Data);
        Assert.NotSame(left.Grad!.Data, right.Grad!.Data);

        // The consumer node corrupts its live gradient after the write:
        // what the summands accumulated does not change.
        sum.Grad!.Data[0] = 99f;
        Assert.Equal(1f, left.Grad!.Data[0], precision: 5);
        Assert.Equal(1f, right.Grad!.Data[0], precision: 5);
    }
}
