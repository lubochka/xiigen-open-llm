// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using TensorCore.Core;

// Contract checks of the transfer "locality of computing the right gradient
// of matrix multiplication" (work identifier FIX-GB, transfer card number 29
// in the folder of fixes from the experiments, the file 29-matmul-right-gradient-locality.md,
// section "Existing tests, the new contract and the repair of failures"). The card
// assigns exactly three cases to this class, sets their inputs and expected numbers;
// the names of the cases and the numbers are taken from it word for word.
//
// WHAT THESE THREE CASES PROTECT, IN HUMAN WORDS. Matrix multiplication
// in the backward pass computes two gradients: with respect to the left factor and to the right one.
// The transfer changes only the ORDER of walking the nested loops in the branch of the right
// gradient, so that one number of the left matrix is read once for a whole row
// of work instead of being read anew for each cell. The set of summands of each cell
// of the right gradient and the order of adding them must stay the same meanwhile.
// So the numbers too must come out bit for bit as before.
//
// WHY THESE CASES ARE NEEDED IN ADDITION. The existing check of the backward
// pass of multiplication (the class TensorCoreTests, the case
// Backward_MatMul_GradMatchesPyTorchReference) holds only the LEFT gradient:
// the right factor in it is not trainable, so the branch of the right gradient
// is not executed there at all. The card names this hole directly: "in the current test B is
// not trainable, so it alone does not cover gradB". The three cases below close
// exactly it.
//
// WHERE THE EXPECTED NUMBERS ARE TAKEN FROM AND WHY THEY ARE INDEPENDENT OF THE CODE BEING CHECKED.
// No case calls the method being checked to compute its own
// expectation with it. All the expectations are written out by hand from the school formulas of the derivative
// of a matrix product: for the product of the left matrix by the right one, the gradient
// with respect to the right equals the product of the transposed left matrix and the gradient
// from above, and the gradient with respect to the left equals the product of the gradient from above and
// the transposed right matrix. The very same numbers are printed word for word in
// the table of the card, so the expectation is independent both of the code and of my
// own calculation: two independent sources matched.
//
// WHY THE COMPARISON IS BIT FOR BIT AND NOT WITH A TOLERANCE. The transfer must keep
// the values WITHOUT a change; a tolerance would hide a regrouping of the sum or another
// order of accumulation, while a bit-for-bit comparison forbids it. All the expected numbers
// below are small integers exactly representable in single precision, so
// a bit-for-bit comparison is legitimate here and not nitpicking.
//
// WHAT THESE THREE CASES DO NOT CLOSE. They do not train a model, do not make a single
// optimizer update and are not proof of training or of admission into
// the product. The training acceptance on a restored trained start and the comparison
// of the expense of time and memory are separate parts of the same card. The forward pass and
// the checks of incompatible sizes are not duplicated here either: they are the responsibility of
// already existing cases, which the card orders to be kept without changes.
public sealed class GradBLocalityContractTests
{
    // Compares one number bit for bit and names the exact place in the error text.
    private static void AssertExactBits(float expected, float actual, string place)
    {
        // We take the integer representation of the expected number: a tolerance is impossible.
        var expectedBits = BitConverter.SingleToInt32Bits(expected);

        // The same representation for the obtained number.
        var actualBits = BitConverter.SingleToInt32Bits(actual);

        // We compare the representations and, in case of a mismatch, name the cell and both numbers.
        Assert.True(
            expectedBits == actualBits,
            $"{place}: ожидалось {expected}, получено {actual} " +
            $"(побитово {expectedBits} против {actualBits})");
    }

    // Compares the whole gradient: the length and each number in storage order.
    private static void AssertExactGradient(
        float[] expected,
        Tensor? actual,
        int[] expectedDimensions,
        string name)
    {
        // The gradient must exist: the absence of a gradient is also a defect of the branch.
        Assert.NotNull(actual);

        // The shape of the gradient must match the shape of the tensor itself.
        Assert.Equal(expectedDimensions, actual!.Shape.Dimensions);

        // The count of numbers must match, otherwise there is nothing further to compare.
        Assert.Equal(expected.Length, actual.Data.Length);

        // Each number is compared bit for bit with the hand-made expectation.
        for (var flat = 0; flat < expected.Length; flat++)
            AssertExactBits(expected[flat], actual.Data[flat], $"{name}, клетка {flat}");
    }

    // The left matrix of the first two cases: two rows of three numbers, values 1..6.
    private static Tensor LeftTwoByThree(bool requiresGrad)
    {
        // The shape "two rows of three numbers" is exactly the one named in the card.
        var shape = new TensorShape(2, 3);

        // The numbers are written out explicitly, not computed by a loop: the input is visible to the reader as a whole.
        var data = new[] { 1f, 2f, 3f, 4f, 5f, 6f };

        // The trainability is set by the case: in the first the left matrix is frozen.
        return new Tensor(data, shape, requiresGrad);
    }

    // The right matrix of the first two cases: three rows of two numbers, different signs.
    private static Tensor RightThreeByTwo(bool requiresGrad)
    {
        // The shape "three rows of two numbers": its last axis will become the column axis.
        var shape = new TensorShape(3, 2);

        // Zeros and negative numbers are inside deliberately: a mixed-up order will not hide.
        var data = new[] { 2f, -1f, 0f, 3f, -2f, 4f };

        // The right matrix is trainable in all three cases: this is the branch being checked.
        return new Tensor(data, shape, requiresGrad);
    }

    // The gradient from above of the first two cases: four DIFFERENT numbers, not ones.
    private static Tensor UpstreamTwoByTwo()
    {
        // The shape matches the shape of the multiplication result: two rows of two numbers.
        var shape = new TensorShape(2, 2);

        // Non-uniformity is essential here: on ones an indexing error
        // of the right gradient could stay unnoticed.
        var data = new[] { 1f, 2f, 3f, 4f };

        // The gradient from above is not trained itself: it is an external condition of the task.
        return new Tensor(data, shape);
    }

    // The expected right gradient of the first two cases in storage order.
    // By hand: the transposed left matrix [[1,4],[2,5],[3,6]] is multiplied by
    // the gradient from above [[1,2],[3,4]]; the rows give (13,18), (17,24), (21,30).
    private static float[] ExpectedRightGradient()
        => new[] { 13f, 18f, 17f, 24f, 21f, 30f };

    // The expected left gradient of the second case in storage order.
    // By hand: the gradient from above [[1,2],[3,4]] is multiplied by the transposed right
    // matrix [[2,0,-2],[-1,3,4]]; the rows give (0,6,6) and (2,12,10).
    private static float[] ExpectedLeftGradient()
        => new[] { 0f, 6f, 6f, 2f, 12f, 10f };

    [Fact]
    public void RightGradient_NonUniformUpstreamMatchesAnalyticalResult()
    {
        // The left matrix is NOT trained: this is how exactly the branch of the right gradient is checked.
        var left = LeftTwoByThree(requiresGrad: false);

        // The right matrix is trained: it is its gradient that the branch being checked computes.
        var right = RightThreeByTwo(requiresGrad: true);

        // We call the product code's matrix multiplication, the very one whose backward pass changes.
        var product = TensorOps.MatMul(left, right);

        // The shape of the multiplication result must be "two rows of two numbers".
        Assert.Equal(new[] { 2, 2 }, product.Shape.Dimensions);

        // The multiplication result must be trainable: otherwise no backward pass is built.
        Assert.True(product.RequiresGrad);

        // We start the backward pass with a NON-UNIFORM gradient from above.
        product.Backward(UpstreamTwoByTwo());

        // The right gradient must match the analytic answer bit for bit.
        AssertExactGradient(
            ExpectedRightGradient(),
            right.Grad,
            new[] { 3, 2 },
            "правый градиент");

        // The frozen left matrix must not have a gradient at all:
        // this is a negative control that the needed branch was checked.
        Assert.Null(left.Grad);
    }

    [Fact]
    public void BothGradients_PreserveAccumulation()
    {
        // Now BOTH sides are trained: both branches of the backward pass are checked.
        var left = LeftTwoByThree(requiresGrad: true);

        // The right matrix is the same as in the first case.
        var right = RightThreeByTwo(requiresGrad: true);

        // The first fresh multiplication of the same two matrices.
        var firstProduct = TensorOps.MatMul(left, right);

        // The first backward pass with the same non-uniform gradient from above.
        firstProduct.Backward(UpstreamTwoByTwo());

        // The left gradient after the first pass is the analytic answer.
        AssertExactGradient(
            ExpectedLeftGradient(),
            left.Grad,
            new[] { 2, 3 },
            "левый градиент после первого обратного прохода");

        // The right gradient after the first pass is the same as in the first case.
        AssertExactGradient(
            ExpectedRightGradient(),
            right.Grad,
            new[] { 3, 2 },
            "правый градиент после первого обратного прохода");

        // The second FRESH multiplication of the very same leaf matrices.
        var secondProduct = TensorOps.MatMul(left, right);

        // This really is a new graph node, not a repeated pass over the old one.
        Assert.NotSame(firstProduct, secondProduct);

        // There is deliberately NO zeroing of gradients between the passes: what is checked is
        // precisely the accumulation, that is, adding to the already accumulated gradient.
        secondProduct.Backward(UpstreamTwoByTwo());

        // The expectation of the left gradient after the second pass: exactly a doubling,
        // written out by hand from the first answer (0,6,6,2,12,10).
        var leftDoubled = new[] { 0f, 12f, 12f, 4f, 24f, 20f };

        // The expectation of the right gradient after the second pass: also exactly a doubling
        // of the first answer (13,18,17,24,21,30).
        var rightDoubled = new[] { 26f, 36f, 34f, 48f, 42f, 60f };

        // The left gradient must double exactly, without a tolerance.
        AssertExactGradient(
            leftDoubled,
            left.Grad,
            new[] { 2, 3 },
            "левый градиент после второго обратного прохода");

        // The right gradient must double exactly: the accumulation of the branch is preserved.
        AssertExactGradient(
            rightDoubled,
            right.Grad,
            new[] { 3, 2 },
            "правый градиент после второго обратного прохода");
    }

    [Fact]
    public void BatchedRightGradient_PreservesBatchMapping()
    {
        // The left input: two batches of two rows of three numbers, values 1..12.
        var leftShape = new TensorShape(2, 2, 3);

        // The first batch is the numbers 1..6, the second the numbers 7..12, written out explicitly.
        var leftData = new[] { 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f };

        // The left matrix is trainable: the card requires both sides to be trainable.
        var left = new Tensor(leftData, leftShape, requiresGrad: true);

        // The right input: two batches of three rows of two numbers.
        var rightShape = new TensorShape(2, 3, 2);

        // The first batch repeats the right matrix of the first cases, the second is different.
        var rightData = new[] { 2f, -1f, 0f, 3f, -2f, 4f, 1f, 2f, -1f, 0f, 3f, -2f };

        // The right matrix is trainable: this is the branch being checked.
        var right = new Tensor(rightData, rightShape, requiresGrad: true);

        // We call the product code's matrix multiplication on batches.
        var product = TensorOps.MatMul(left, right);

        // The shape of the multiplication result must be "two batches of two rows of two numbers".
        Assert.Equal(new[] { 2, 2, 2 }, product.Shape.Dimensions);

        // The gradient from above: two batches of four numbers, with different signs in the second batch,
        // so that a mixed-up binding of batches cannot match by accident.
        var upstreamData = new[] { 1f, 2f, 3f, 4f, -1f, 1f, 2f, -2f };

        // The shape of the gradient from above matches the shape of the multiplication result.
        var upstream = new Tensor(upstreamData, new TensorShape(2, 2, 2));

        // The backward pass on batches.
        product.Backward(upstream);

        // The expected right gradient. The first batch is the former answer (13,18,17,24,21,30).
        // The second batch by hand: the transposed left [[7,10],[8,11],[9,12]]
        // is multiplied by [[-1,1],[2,-2]]; the rows give (13,-13), (14,-14), (15,-15).
        var expectedRight = new[]
        {
            13f, 18f, 17f, 24f, 21f, 30f,
            13f, -13f, 14f, -14f, 15f, -15f
        };

        // The expected left gradient. The first batch is the former answer (0,6,6,2,12,10).
        // The second batch by hand: [[-1,1],[2,-2]] is multiplied by the transposed
        // right [[1,-1,3],[2,0,-2]]; the rows give (1,1,-5) and (-2,-2,10).
        var expectedLeft = new[]
        {
            0f, 6f, 6f, 2f, 12f, 10f,
            1f, 1f, -5f, -2f, -2f, 10f
        };

        // The right gradient must match bit for bit in both batches: this is exactly
        // the preservation of the binding of a batch to its own cell of the right gradient.
        AssertExactGradient(
            expectedRight,
            right.Grad,
            new[] { 2, 3, 2 },
            "правый градиент на партиях");

        // The left gradient must match bit for bit in both batches.
        AssertExactGradient(
            expectedLeft,
            left.Grad,
            new[] { 2, 2, 3 },
            "левый градиент на партиях");
    }
}
