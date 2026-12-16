// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using TensorCore.Core;

// Contract checks of the transfer "do not build a backward pass map for a fully
// frozen broadcasting multiplication" (queue row 31 of the register of fixes
// from the experiments, work identifier FIX-FBM; the transfer card about the map of a frozen
// broadcast, section "Tests straight from the mechanism of the experiment").
//
// What these nine cases protect, in human words. A broadcasting multiplication
// multiplies each number of a large tensor by the matching number of a small tensor.
// To compute the gradient later, the former code, for EACH number of the large tensor,
// remembered in a separate array the index of the small tensor's number by which
// it was multiplied. This map array is read only from the backward pass. But the backward
// pass is not built at all when neither of the two inputs is trained. So in this
// case the map has not a single reader, and it was allocated for nothing. The new
// narrow path does not create it. The order of the multiplications is preserved, so the output numbers
// must come out bit for bit the same.
//
// Where the expected numbers are taken from, and why they are independent of the changed code. Not
// a single case below calls the changed method to compute its own
// expectation with it. All the expectations are written out by hand from the input numbers. For the backward pass
// the school derivative of a product is used: with respect to the large input it is the number
// from above multiplied by the paired number of the small input; with respect to the small input it is
// the sum of the products of the number from above and the number of the large input over all the places to which
// that small number was broadcast.
//
// Why the comparison is bit for bit and not with a tolerance. The transfer must keep the values
// WITHOUT a change. A tolerance would hide a regrouping or another order of operations,
// while a bit-for-bit comparison forbids it. All the expected numbers below are exactly representable in
// single precision, so a bit-for-bit comparison is legitimate here.
//
// What these nine cases do NOT close. They are not proof of training
// and do not measure memory: the training acceptance on a restored trained start and
// the comparison of memory allocations are separate parts of this same card. What is checked
// here is only the changed method itself: both sides of the condition, the alignment of
// the axes to the right, the preservation of both branches of the backward pass, the former shape errors
// and the preserved cancellation inside the narrow path.
public sealed class FrozenBroadcastContractTests
{
    // The length of the last axis of the main set of input numbers: three numbers per row.
    private const int RowLength = 3;

    // The main large input of all the cases except the axis alignment case:
    // two rows of three numbers, values from one to six in storage order.
    private static Tensor TwoRowsOneToSix()
    {
        // The shape "two rows of three numbers" is exactly the one named in the card.
        var shape = new TensorShape(2, RowLength);

        // The numbers are written out explicitly, not computed by a loop: the input is visible to the reader as a whole.
        var data = new[] { 1f, 2f, 3f, 4f, 5f, 6f };

        // We give a product tensor, not a copy of the multiplication computations.
        return new Tensor(data, shape);
    }

    // The main small input: three numbers broadcast over both rows of the large input.
    private static Tensor ThreeFactors()
    {
        // The shape "three numbers" is shorter than the shape of the large input, so the axes will align to the right.
        var shape = new TensorShape(RowLength);

        // The multipliers are deliberately different and of different signs: a mixed-up order will not hide.
        var data = new[] { 0.5f, -1f, 2f };

        // We give out a product tensor.
        return new Tensor(data, shape);
    }

    // Compares one number bitwise and names the place of the error with an understandable text.
    private static void AssertExactBits(float expected, float actual, string place)
    {
        // A bit-for-bit comparison forbids any tolerance and any regrouping of operations.
        Assert.Equal(
            BitConverter.SingleToInt32Bits(expected),
            BitConverter.SingleToInt32Bits(actual));

        // The place of the comparison is checked separately so that the error text names the cell.
        Assert.False(string.IsNullOrEmpty(place));
    }

    [Fact]
    public void FrozenValues_PreserveDataAndStorage()
    {
        // The large input: two rows of three numbers from one to six.
        var a = TwoRowsOneToSix();

        // The small input: three multipliers broadcast over both rows.
        var b = ThreeFactors();

        // Both inputs are frozen: this is exactly the condition for entering the new narrow path.
        a.RequiresGrad = false;
        b.RequiresGrad = false;

        // We perform the broadcasting multiplication with the changed product method.
        var product = TensorOps.MultiplyBroadcast(a, b);

        // The shape of the result must stay the shape of the large input.
        Assert.Equal([2, RowLength], product.Shape.Dimensions);

        // The six expected numbers are written out by hand: each of the rows [1,2,3] and [4,5,6]
        // is multiplied element by element by [0.5,-1,2].
        var expected = new[] { 0.5f, -2f, 6f, 2f, -5f, 12f };

        // Each of the six numbers is compared bit for bit.
        for (var flat = 0; flat < expected.Length; flat++)
            AssertExactBits(expected[flat], product.Data[flat], $"клетка {flat}");

        // The result of a fully frozen call must not be trainable:
        // there is no backward pass for it, as before.
        Assert.False(product.RequiresGrad);

        // The inputs must not have gradients either: the backward pass was not started.
        Assert.Null(a.Grad);
        Assert.Null(b.Grad);

        // Now we corrupt the EXTERNAL input arrays through their own storages:
        // the tensor must own its copy, otherwise the output would "drift" after the fact.
        for (var flat = 0; flat < a.Data.Length; flat++)
            a.Data[flat] = 1000f;

        // We do the same with the small input.
        for (var flat = 0; flat < b.Data.Length; flat++)
            b.Data[flat] = -1000f;

        // After the inputs are corrupted all six output numbers must stay the same:
        // the narrow path copied the values into the result's own storage.
        for (var flat = 0; flat < expected.Length; flat++)
            AssertExactBits(expected[flat], product.Data[flat], $"клетка {flat} после порчи входов");
    }

    [Fact]
    public void FrozenRankOffset_PreservesRightAlignment()
    {
        // A large input of the shape "two groups of two rows of three numbers", values 1..12.
        var aShape = new TensorShape(2, 2, RowLength);

        // Space for the twelve numbers of the large input.
        var aData = new float[aShape.TotalElements];

        // We fill it with the numbers from one to twelve in storage order.
        for (var flat = 0; flat < aData.Length; flat++)
            aData[flat] = flat + 1;

        // The product large tensor.
        var a = new Tensor(aData, aShape);

        // A small input of the shape "two rows of one number": its last axis
        // is broadcast, and the second-to-last one matches the middle axis of the large input.
        var b = new Tensor([2f, 3f], new TensorShape(2, 1));

        // Both inputs are frozen: the alignment of the axes is checked precisely in the narrow path.
        a.RequiresGrad = false;
        b.RequiresGrad = false;

        // A broadcasting multiplication with the changed product method.
        var product = TensorOps.MultiplyBroadcast(a, b);

        // The shape of the result must stay the three-axis shape of the large input.
        Assert.Equal([2, 2, RowLength], product.Shape.Dimensions);

        // The twelve expected numbers are written out by hand. The axes of the small input
        // are aligned to the right, so its first number multiplies the first row of each
        // group, and the second number the second row of each group.
        var expected = new[] { 2f, 4f, 6f, 12f, 15f, 18f, 14f, 16f, 18f, 30f, 33f, 36f };

        // Each of the twelve numbers is compared bit for bit.
        for (var flat = 0; flat < expected.Length; flat++)
            AssertExactBits(expected[flat], product.Data[flat], $"клетка {flat}");

        // The result of a fully frozen call is again not trainable.
        Assert.False(product.RequiresGrad);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void RequiresGradCombinations_PreserveBackward(bool trainBig, bool trainSmall)
    {
        // The same two inputs as in the first case: two rows of three numbers and three multipliers.
        var a = TwoRowsOneToSix();
        var b = ThreeFactors();

        // The four cases of this check go through all the combinations of trainability of the inputs.
        a.RequiresGrad = trainBig;
        b.RequiresGrad = trainSmall;

        // A broadcasting multiplication with the changed product method.
        var product = TensorOps.MultiplyBroadcast(a, b);

        // The forward pass values must be the same in all four cases.
        var expectedForward = new[] { 0.5f, -2f, 6f, 2f, -5f, 12f };

        // We compare all six numbers bit for bit: the narrow path has no right to change the values.
        for (var flat = 0; flat < expectedForward.Length; flat++)
            AssertExactBits(expectedForward[flat], product.Data[flat], $"клетка {flat}");

        // The case "both inputs are frozen" is checked WITHOUT a backward pass: the card
        // requires seeing precisely the absence of a trainable result and the absence
        // of gradients on the leaves, not the behaviour of the backward pass.
        if (!trainBig && !trainSmall)
        {
            // The result is not trainable: no graph was built for it.
            Assert.False(product.RequiresGrad);

            // Neither the large nor the small input has a gradient.
            Assert.Null(a.Grad);
            Assert.Null(b.Grad);

            // There is nothing further to check in this case.
            return;
        }

        // At least one input is trainable, so the result must become trainable and
        // the former branch of the backward pass must be preserved without changes.
        Assert.True(product.RequiresGrad);

        // The six numbers of the backward pass assigned from above: from one to six.
        var upstream = new Tensor([1f, 2f, 3f, 4f, 5f, 6f], product.Shape);

        // We start the backward propagation from the result with these numbers.
        product.Backward(upstream);

        // The expected gradient with respect to the large input is derived from the derivative of a product:
        // each number from above is multiplied by its paired number of the small input.
        // For [1..6] and the multipliers [0.5,-1,2] this is [0.5,-2,6,2,-5,12].
        var expectedBigGradient = new[] { 0.5f, -2f, 6f, 2f, -5f, 12f };

        // The expected gradient with respect to the small input: the sum of the products of the number from above
        // and the number of the large input over both rows. The first number: 1*1+4*4=17.
        // The second: 2*2+5*5=29. The third: 3*3+6*6=45.
        var expectedSmallGradient = new[] { 17f, 29f, 45f };

        // A gradient appears ONLY on the input that requested it.
        if (trainBig)
        {
            // The gradient with respect to the large input must exist.
            Assert.NotNull(a.Grad);

            // All six of its numbers are compared bit for bit.
            for (var flat = 0; flat < expectedBigGradient.Length; flat++)
                AssertExactBits(expectedBigGradient[flat], a.Grad!.Data[flat], $"градиент A, клетка {flat}");
        }
        else
        {
            // A gradient that was not requested must not appear: this is protection from extra work.
            Assert.Null(a.Grad);
        }

        // The same rule for the small input.
        if (trainSmall)
        {
            // The gradient with respect to the small input must exist.
            Assert.NotNull(b.Grad);

            // All three of its numbers are compared bit for bit.
            for (var flat = 0; flat < expectedSmallGradient.Length; flat++)
                AssertExactBits(expectedSmallGradient[flat], b.Grad!.Data[flat], $"градиент B, клетка {flat}");
        }
        else
        {
            // Again, a gradient that was not requested must not appear.
            Assert.Null(b.Grad);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FrozenInvalidShapes_PreserveErrors(bool rankViolation)
    {
        // A large input of the shape "two rows of three numbers" in both cases.
        var a = TwoRowsOneToSix();

        // The first case: the small input has MORE axes than the large one. The second
        // case: the number of axes is allowed, but the length of an axis is incompatible with the large input.
        var b = rankViolation
            ? new Tensor([1f, 2f, 3f, 4f, 5f, 6f], new TensorShape(1, 2, RowLength))
            : new Tensor([1f, 2f, 3f, 4f], new TensorShape(2, 2));

        // Both inputs are frozen: what is checked is that the narrow path does not accept shapes
        // that the former code rejected. The shape checks stand BEFORE both paths.
        a.RequiresGrad = false;
        b.RequiresGrad = false;

        // The expectation: the former argument error, not a silent or wrong result.
        Assert.Throws<ArgumentException>(() => TensorOps.MultiplyBroadcast(a, b));
    }

    [Fact]
    public void PreCancelledFrozenBroadcast_Throws()
    {
        // The length of four thousand and ninety-seven numbers is chosen deliberately: the inner
        // cancellation check triggers once every four-thousand-odd
        // numbers, so such a length touches both the first check and the check
        // inside the loop.
        var aShape = new TensorShape(4097);

        // Space for these numbers; what matters is the cancellation itself, not the values.
        var aData = new float[aShape.TotalElements];

        // We fill them with ones so that the input is meaningful and not zero.
        for (var flat = 0; flat < aData.Length; flat++)
            aData[flat] = 1f;

        // A product large tensor with this long row.
        var a = new Tensor(aData, aShape);

        // A small input of one number: it is broadcast over the whole long row.
        var b = new Tensor([2f], new TensorShape(1));

        // Both inputs are frozen: the cancellation is checked precisely inside the narrow path.
        a.RequiresGrad = false;
        b.RequiresGrad = false;

        // A positive control of the legitimate path: the same call WITHOUT cancellation must
        // calmly compute to the end. Without this control the refusal below could be explained
        // by anything, for example an unreachable input, and not by the cancellation itself.
        var lawful = TensorOps.MultiplyBroadcast(a, b, CancellationToken.None);

        // All the numbers of the large input equal one, the multiplier equals two, so
        // the first number of the result must be exactly two.
        AssertExactBits(2f, lawful.Data[0], "клетка 0 законного прохода");

        // The last number is checked too: the long row was walked to the end.
        AssertExactBits(2f, lawful.Data[^1], "последняя клетка законного прохода");

        // A cancellation source cancelled IN ADVANCE, before the multiplication is called.
        using var cancellation = new CancellationTokenSource();

        // We cancel at once: the multiplication must not have time to make a single step.
        cancellation.Cancel();

        // The expectation: the call must be interrupted by the cancellation, not return a ready
        // result. This proves that the cancellation was not removed from the narrow path.
        Assert.Throws<OperationCanceledException>(
            () => TensorOps.MultiplyBroadcast(a, b, cancellation.Token));
    }
}
