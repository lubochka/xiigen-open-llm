// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using TensorCore.Core;

// Contract checks of the transfer "sum the last axis of the normalisation without
// coordinate arrays" (queue row 217 of the register of fixes from the experiments;
// the transfer card about reducing a norm row, section "Contract tests and
// the current tests that are preserved").
//
// What these six checks protect, in human words. The normalisation of a vector's
// length adds numbers along the last axis. For EACH addend the former code
// assembled a coordinate array and converted it back into a flat index. When
// the last axis is kept, the needed numbers already lie in memory in a row: the row
// of an output cell begins at its number multiplied by the row length. The new
// narrow path reads the row directly. The order of addition is the former one, so the sum
// must come out the same bit for bit; only the address computations are removed.
//
// Where the expected numbers are taken from, and why they are independent. Not one check below
// calls the new inner loop in order to compute its own expectation with it. The means
// are written out by hand from the input numbers; the derivative of the mean with respect to one addend
// equals one divided by the length of the axis and is derived mathematically, so the
// expected gradient is the number given from above multiplied by this constant
// share and not a result of the changed method.
//
// What these six checks do NOT cover. They are not a proof of
// training: real training updates on a restored trained start are
// the separate training acceptance of this same card. The backward pass
// is checked only where the last axis is kept, and for the unchanged
// middle axis; the boundary without keeping the axis is checked only by the forward pass,
// because the card separately names a known risk of the backward pass with
// a reduced number of axes and forbids repairing it by this transfer.
public sealed class RmsRowReductionContractTests
{
    // The length of the last axis in the main set of input numbers: three addends in a row.
    private const int RowLength = 3;

    // The length of the middle axis in the main set of input numbers: two addends in a column.
    private const int MiddleLength = 2;

    // Prepares an input tensor of shape [2,2,3] with the numbers from one to twelve in
    // the order of their location in memory; this is the common input of the first four checks.
    private static Tensor OneToTwelve()
    {
        // The shape "two groups of two rows of three numbers" is the same as in the card.
        var shape = new TensorShape(2, 2, RowLength);

        // The place for the twelve input numbers.
        var data = new float[shape.TotalElements];

        // We fill it with the numbers 1..12 in storage order: the rows go one after another.
        for (var i = 0; i < data.Length; i++)
            data[i] = i + 1;

        // We return a product tensor and not a copy of the normalisation computations.
        return new Tensor(data, shape);
    }

    [Fact]
    public void LastAxisNegativeIndex_PreservesValuesAndGradients()
    {
        // The input is those very numbers from one to twelve, of shape [2,2,3].
        var x = OneToTwelve();

        // We ask for the gradient with respect to the input: otherwise the backward pass will not be built.
        x.RequiresGrad = true;

        // We take the mean along the last axis, named by a negative number, and
        // keep this axis with length one: this is exactly the input on which the
        // new narrow path switches on.
        var mean = TensorOps.Mean(x, axis: -1, keepDims: true);

        // The shape must stay three-axis, with a one on the last axis.
        Assert.Equal([2, 2, 1], mean.Shape.Dimensions);

        // The four expected means are written out by hand: (1+2+3)/3, (4+5+6)/3,
        // (7+8+9)/3 and (10+11+12)/3. All four are integers, so we compare exactly.
        Assert.Equal(2f, mean.Data[0]);
        Assert.Equal(5f, mean.Data[1]);
        Assert.Equal(8f, mean.Data[2]);
        Assert.Equal(11f, mean.Data[3]);

        // The numbers of the backward pass assigned from above: one for each of the
        // four rows. They are deliberately different, so that a mixed-up or
        // lost row does not hide behind identical ones.
        var upstreamValues = new[] { 1f, 2f, 3f, 4f };

        // We pack them into a tensor of the output shape: the backward pass requires a match.
        var upstream = new Tensor(upstreamValues.ToArray(), mean.Shape);

        // We start the backward propagation from the result with these numbers.
        mean.Backward(upstream);

        // The gradient with respect to the input must appear.
        Assert.NotNull(x.Grad);

        // We check each of the twelve numbers of the gradient.
        for (var row = 0; row < upstreamValues.Length; row++)
        for (var k = 0; k < RowLength; k++)
        {
            // The mathematical derivation: the derivative of the mean with respect to one addend
            // equals one divided by the length of the axis. So each of the three numbers of the
            // row receives the number assigned from above divided by three. This is
            // a constant share derived in advance and not a call of the changed method.
            var expected = upstreamValues[row] / RowLength;

            // The place of this number in the memory of the input: row row, addend k.
            var actual = x.Grad!.Data[(row * RowLength) + k];

            // One third is not exactly representable as a binary fraction, so
            // we compare to the sixth decimal place, without weakening the reference itself.
            Assert.Equal(expected, actual, precision: 6);
        }
    }

    [Fact]
    public void LastAxisWithoutKeepDims_PreservesForwardFallback()
    {
        // The same numbers from one to twelve, of shape [2,2,3].
        var x = OneToTwelve();

        // We do not request a gradient here: the card directly does not assign the backward
        // pass of this unchanged branch and forbids repairing it by this transfer.
        x.RequiresGrad = false;

        // The last axis is named by the direct number two, but the axis is NOT kept.
        // The number of axes of the result is smaller than the number of axes of the input, so the condition for
        // entering the narrow path is not fulfilled and the former general branch works. This is
        // a check of the boundary: the former behaviour must be preserved.
        var mean = TensorOps.Mean(x, axis: 2, keepDims: false);

        // The shape must become two-axis, without an axis of length one.
        Assert.Equal([2, 2], mean.Shape.Dimensions);

        // The means are the same four integers, written out by hand from the input.
        Assert.Equal(2f, mean.Data[0]);
        Assert.Equal(5f, mean.Data[1]);
        Assert.Equal(8f, mean.Data[2]);
        Assert.Equal(11f, mean.Data[3]);

        // The backward pass of this branch is not assigned, so no graph was built.
        Assert.False(mean.RequiresGrad);
    }

    [Fact]
    public void MiddleAxisKeepDims_PreservesValuesAndGradients()
    {
        // The same numbers from one to twelve, of shape [2,2,3].
        var x = OneToTwelve();

        // We ask for the gradient: the middle axis is an unchanged branch, and the card checks
        // its backward pass with the axis kept.
        x.RequiresGrad = true;

        // The mean along the middle axis, keeping this axis with length one. The last
        // axis is NOT summed here, so the narrow path does not switch on.
        var mean = TensorOps.Mean(x, axis: 1, keepDims: true);

        // The shape must stay three-axis, with a one on the middle axis.
        Assert.Equal([2, 1, RowLength], mean.Shape.Dimensions);

        // The six expected means are written out by hand. The first group adds
        // the rows [1,2,3] and [4,5,6] elementwise and divides by two, the second one adds the rows
        // [7,8,9] and [10,11,12]. Halves are exactly representable, we compare exactly.
        Assert.Equal(2.5f, mean.Data[0]);
        Assert.Equal(3.5f, mean.Data[1]);
        Assert.Equal(4.5f, mean.Data[2]);
        Assert.Equal(8.5f, mean.Data[3]);
        Assert.Equal(9.5f, mean.Data[4]);
        Assert.Equal(10.5f, mean.Data[5]);

        // The six numbers of the backward pass assigned from above, all different.
        var upstreamValues = new[] { 1f, 2f, 3f, 4f, 5f, 6f };

        // We pack them into a tensor of the output shape [2,1,3].
        var upstream = new Tensor(upstreamValues.ToArray(), mean.Shape);

        // We start the backward propagation from the result with these numbers.
        mean.Backward(upstream);

        // The gradient with respect to the input must appear.
        Assert.NotNull(x.Grad);

        // We check all twelve numbers of the gradient.
        for (var group = 0; group < 2; group++)
        for (var middle = 0; middle < MiddleLength; middle++)
        for (var k = 0; k < RowLength; k++)
        {
            // The same mathematics: the derivative of the mean with respect to one addend equals
            // one divided by the length of the axis, that is, by two. Both source
            // rows of a group receive one and the same vector of the numbers assigned from
            // above, divided by two.
            var expected = upstreamValues[(group * RowLength) + k] / MiddleLength;

            // The place of this number in the memory of the input: group group, row middle.
            var actual = x.Grad!.Data[(((group * MiddleLength) + middle) * RowLength) + k];

            // Halves are exactly representable, but we keep the same precision of comparison
            // as in the first check, so that the rule of the reference is one.
            Assert.Equal(expected, actual, precision: 6);
        }
    }

    [Fact]
    public void FirstAxisWithoutKeepDims_PreservesForwardFallback()
    {
        // The same numbers from one to twelve, of shape [2,2,3].
        var x = OneToTwelve();

        // We do not request a gradient: this is a check of the forward pass at the boundary.
        x.RequiresGrad = false;

        // The mean along the first axis without keeping this axis. Neither the last axis nor
        // the preserved number of axes is fulfilled here, so the former
        // general branch works: this is the second half of the check of the narrow path's boundary.
        var mean = TensorOps.Mean(x, axis: 0, keepDims: false);

        // The shape must become two-axis.
        Assert.Equal([MiddleLength, RowLength], mean.Shape.Dimensions);

        // The six expected means are written out by hand: the elementwise half-sum
        // of the first group [1..6] and of the second group [7..12]. All six are integers.
        Assert.Equal(4f, mean.Data[0]);
        Assert.Equal(5f, mean.Data[1]);
        Assert.Equal(6f, mean.Data[2]);
        Assert.Equal(7f, mean.Data[3]);
        Assert.Equal(8f, mean.Data[4]);
        Assert.Equal(9f, mean.Data[5]);
    }

    [Fact]
    public void LeftToRightRounding_IsPreserved()
    {
        // The shape "one group, one row, four numbers": everything lies in a row.
        var shape = new TensorShape(1, 1, 4);

        // Four deliberately picked numbers. The big number is two to the power of
        // twenty-four: the integer next to it is no longer representable in this type.
        var data = new[] { 16777216f, 1f, -16777216f, 1f };

        // A product tensor with these numbers.
        var x = new Tensor(data, shape);

        // We ask for the gradient in order to check the backward pass at the same time.
        x.RequiresGrad = true;

        // The mean along the last axis, keeping the axis: this is the narrow path.
        var mean = TensorOps.Mean(x, axis: -1, keepDims: true);

        // Why the expectation is exactly this. When adding strictly from left to right, the big
        // number absorbs the one added to it: the result stays the same
        // big number. Then subtracting the big number gives zero, and the last
        // one gives a sum of one. The mean is one quarter, and it is exactly
        // representable as a binary fraction.
        var expectedMean = 0.25f;

        // We compare BIT BY BIT and not with a tolerance: a regrouping of the addends
        // (pairwise or vector addition) would give another sum, and a tolerance could
        // hide it. Bitwise equality forbids such a regrouping.
        Assert.Equal(
            BitConverter.SingleToInt32Bits(expectedMean),
            BitConverter.SingleToInt32Bits(mean.Data[0]));

        // One number of the backward pass assigned from above.
        var upstream = new Tensor([8f], mean.Shape);

        // We start the backpropagation from the result.
        mean.Backward(upstream);

        // The gradient with respect to the input must appear.
        Assert.NotNull(x.Grad);

        // The derivative of the mean with respect to one addend is one quarter, so
        // each of the four input numbers receives eight divided by four.
        var expectedGradient = 8f / 4f;

        // All four numbers of the gradient must be exactly two; two
        // is exactly representable, so we compare exactly.
        for (var k = 0; k < data.Length; k++)
            Assert.Equal(expectedGradient, x.Grad!.Data[k]);
    }

    [Fact]
    public void PreCancelledLastAxis_Throws()
    {
        // The row length of four thousand and ninety-seven numbers is chosen deliberately:
        // the inner cancellation check fires once in every four thousand odd
        // addends, so such a length touches both the check at the beginning
        // of the row and the check inside its loop.
        var shape = new TensorShape(1, 1, 4097);

        // The place for these numbers; the values do not matter here, what matters is the cancellation itself.
        var data = new float[shape.TotalElements];

        // We fill them with ones so that the input is meaningful and not zero.
        for (var i = 0; i < data.Length; i++)
            data[i] = 1f;

        // A product tensor with this long row.
        var x = new Tensor(data, shape);

        // The positive control of the legitimate path: the same long row and the same
        // call, but WITHOUT a cancellation, must calmly compute to the end. Without this control
        // the refusal below could be explained by anything, for example by an unreachable
        // entry, and not by the cancellation itself.
        var lawful = TensorOps.Mean(x, axis: -1, keepDims: true, cancellationToken: CancellationToken.None);

        // All the addends equal one, so the mean must be one.
        Assert.Equal(1f, lawful.Data[0]);

        // A cancellation source cancelled IN ADVANCE, before the normalisation is called.
        using var cancellation = new CancellationTokenSource();

        // We cancel at once: the reduction must not have time to finish.
        cancellation.Cancel();

        // The expectation: the call must be interrupted by the cancellation and not return a ready
        // result. This is a check of the cancellation precisely inside the narrow path, because
        // the last axis is named by a negative number and kept.
        Assert.Throws<OperationCanceledException>(
            () => TensorOps.Mean(x, axis: -1, keepDims: true, cancellationToken: cancellation.Token));
    }
}
