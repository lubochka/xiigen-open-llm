// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using TensorCore.Core;

// Contract checks of the transfer "normalization does not allocate an index array for
// every element" (work item Q38 of the registry of fixes by experiments, work
// FIX-RMS; card 30-broadcast-coordinate-allocation.md, section 5 assigns
// one Theory with six named cases).
//
// What is checked here, in human words. Broadcasting multiplication multiplies
// every number of the large tensor by a suitable number of the small tensor. To
// understand which number of the small tensor suits a given place of the large one,
// the former code created a short coordinate array for EVERY place and read from
// it the last few numbers. The new code gets the same address by arithmetic:
// it divides the flat index by the axis lengths of the large tensor and composes the address inside
// the small one. The coordinate array is no longer created.
//
// Why precisely a numeric proof. This is index arithmetic. An error in the step
// of the division, in the order of the axes or in which axis is broadcast breaks nothing
// visibly: the call calmly finishes and returns NUMBERS FROM OTHER ELEMENTS. In this case training
// quietly learns the wrong thing. Therefore the only real proof
// of the transfer is the match of the values and the gradients on all the assigned shapes.
//
// Where the expectations are taken from and why they are independent of the changed code. The reference
// below does NOT repeat the product arithmetic: it does not divide the flat index at all. It
// keeps an odometer counter of the coordinates of the large tensor (increases the last
// coordinate and carries the digit to the left) and composes the address inside the small
// tensor by the definition of row-major storage. The expectations of the forward pass are written out
// from the rule of multiplication, the expectations of the gradients from the derivative of a product: for
// the large input it is the number from above multiplied by the paired number of the small input; for
// the small input it is the sum of such products over all the places to which this
// small number was broadcast. On top of the reference, for two cases there are also numbers
// written out that were computed by hand: they check the reference itself.
//
// Why the comparison is bitwise. The transfer must preserve the values WITHOUT change, while
// a tolerance would hide the reading of a neighbouring element. All the input numbers are given by the card
// as fractions of powers of two (quarters, halves, eighths), and their products and sums
// here are exact multiples of one thirty-second with a small magnitude, so
// single precision represents them exactly and a bitwise comparison is lawful.
//
// What these six cases do NOT close. They are not a training experiment and
// measure nothing: the training acceptance on a restored trained start and
// the comparison of memory allocations are separate parts of the same card, and here there are zero
// optimizer steps. The measured time recorded in the card (+16.46%) was accepted by the
// project owner on 22 November 2026 and is not remeasured here.
public sealed class BroadcastCoordinateContractTests
{
    // The numbers of the large input by the card: a[i] = (i - 5) * 0.25 in storage order.
    private static Tensor BigInput(params int[] dimensions)
    {
        // The shape of the large input is given by the test case.
        var shape = new TensorShape(dimensions);

        // The place for all its numbers.
        var data = new float[shape.TotalElements];

        // Values of different signs and with a zero inside: a mixed-up address cannot hide.
        for (var flat = 0; flat < data.Length; flat++)
            data[flat] = (flat - 5) * 0.25f;

        // We give out a product tensor.
        return new Tensor(data, shape);
    }

    // The numbers of the small input by the card: b[j] = (j + 1) * 0.5 in storage order.
    private static Tensor SmallInput(params int[] dimensions)
    {
        // The shape of the small input is given by the test case.
        var shape = new TensorShape(dimensions);

        // The place for its numbers.
        var data = new float[shape.TotalElements];

        // All the multipliers are different and none equals zero: a substitution of the address is visible.
        for (var flat = 0; flat < data.Length; flat++)
            data[flat] = (flat + 1) * 0.5f;

        // We give out a product tensor.
        return new Tensor(data, shape);
    }

    // The numbers "from above" for the backward pass by the card: upstream[i] = ((i % 7) - 3) * 0.125.
    private static Tensor UpstreamFor(TensorShape shape)
    {
        // The place for as many numbers as there are in the multiplication result.
        var data = new float[shape.TotalElements];

        // The period of seven is not divisible by the axis lengths, so identical numbers from above do not
        // line up along one axis and do not mask a mixed-up order of the axes.
        for (var flat = 0; flat < data.Length; flat++)
            data[flat] = ((flat % 7) - 3) * 0.125f;

        // We give out a tensor of the numbers from above of exactly the shape of the result.
        return new Tensor(data, shape);
    }

    // The independent slow reference: for every place of the large tensor it gives
    // the index of the number of the small tensor paired with it. The flat index is NOT divided
    // here even once: the coordinates are kept by an odometer counter.
    private static int[] ReferencePairedIndices(int[] aDims, int[] bDims)
    {
        // How many numbers the large tensor has in total: the product of the lengths of its axes.
        var aTotal = 1;
        foreach (var length in aDims)
            aTotal *= length;

        // The number of axes of the small tensor and the shift with which its axes are aligned to the right.
        var bRank = bDims.Length;
        var rankOffset = aDims.Length - bRank;

        // The address strides inside the small tensor by the definition of row-major storage:
        // the stride of the last axis equals one number, the stride of every next axis to the left equals
        // the stride of its right neighbour multiplied by the length of that right neighbour.
        var bStrides = new int[bRank];
        for (var axis = bRank - 1; axis >= 0; axis--)
            bStrides[axis] = axis == bRank - 1 ? 1 : bStrides[axis + 1] * bDims[axis + 1];

        // The current coordinates of the large tensor; we start from the very first place.
        var coordinate = new int[aDims.Length];

        // The answer of the reference: one index for every place of the large tensor.
        var paired = new int[aTotal];

        // We walk over all the places of the large tensor in storage order.
        for (var flat = 0; flat < aTotal; flat++)
        {
            // We compose the address inside the small tensor from its own strides.
            var pairedIndex = 0;
            for (var axis = 0; axis < bRank; axis++)
            {
                // An axis of length one is broadcast: along it the single number is always taken.
                var alongAxis = bDims[axis] == 1 ? 0 : coordinate[rankOffset + axis];

                // The contribution of this axis to the address is the coordinate multiplied by its stride.
                pairedIndex += alongAxis * bStrides[axis];
            }

            // We remember the pair for this place of the large tensor.
            paired[flat] = pairedIndex;

            // We move to the next place by the odometer: we increase the last
            // coordinate, and on overflow we reset it to zero and carry the digit to the left.
            for (var axis = aDims.Length - 1; axis >= 0; axis--)
            {
                // A step forward along this axis.
                coordinate[axis]++;

                // If the axis has not ended, no carry is needed and the move is complete.
                if (coordinate[axis] < aDims[axis])
                    break;

                // The axis ended: we return it to the start and carry the digit to the left.
                coordinate[axis] = 0;
            }
        }

        // We give out the full map of pairs, computed without a single division of the flat index.
        return paired;
    }

    // Compares one number bitwise and names the place of the error with an understandable text.
    private static void AssertExactBits(float expected, float actual, string place)
    {
        // The bits of both numbers: a bitwise comparison forbids any tolerance and any
        // regrouping of operations, and so also the reading of a neighbouring element.
        var expectedBits = BitConverter.SingleToInt32Bits(expected);
        var actualBits = BitConverter.SingleToInt32Bits(actual);

        // The error text names the place, the expectation and the fact, so that a failure can be read without
        // a debugger: when the address is substituted, it is visible which number exactly was taken.
        Assert.True(
            expectedBits == actualBits,
            $"{place}: ожидание {expected}, факт {actual} (биты {expectedBits} против {actualBits})");
    }

    // Checks one permissible pair of shapes: the values of the forward pass and both gradients
    // against the independent reference computed by the odometer.
    private static void AssertPositiveCase(int[] aDims, int[] bDims, string caseId)
    {
        // The large and the small inputs with the numbers assigned by the card.
        var a = BigInput(aDims);
        var b = SmallInput(bDims);

        // Both inputs are trainable: the card requires checking BOTH gradients.
        a.RequiresGrad = true;
        b.RequiresGrad = true;

        // We call the product method, the very one whose address computation was changed.
        var product = TensorOps.MultiplyBroadcast(a, b);

        // The shape of the result must stay the shape of the large input.
        Assert.Equal(aDims, product.Shape.Dimensions);

        // The map of pairs from the independent reference.
        var paired = ReferencePairedIndices(aDims, bDims);

        // The expectation of the forward pass by the rule of multiplication: the number of the large input
        // multiplied by the paired number of the small input.
        for (var flat = 0; flat < paired.Length; flat++)
            AssertExactBits(
                a.Data[flat] * b.Data[paired[flat]],
                product.Data[flat],
                $"{caseId}: значение в клетке {flat}");

        // The numbers from above for the backward pass, of exactly the shape of the result.
        var upstream = UpstreamFor(product.Shape);

        // We start the backpropagation from the result.
        product.Backward(upstream);

        // The derivative of the product with respect to the large input: the number from above multiplied by
        // the paired number of the small input.
        Assert.NotNull(a.Grad);
        for (var flat = 0; flat < paired.Length; flat++)
            AssertExactBits(
                upstream.Data[flat] * b.Data[paired[flat]],
                a.Grad!.Data[flat],
                $"{caseId}: градиент большого входа в клетке {flat}");

        // The derivative with respect to the small input: the sum of the products of the number from above and the number
        // of the large input over ALL the places to which this small number was broadcast.
        var expectedSmall = new float[b.Shape.TotalElements];
        for (var flat = 0; flat < paired.Length; flat++)
            expectedSmall[paired[flat]] += upstream.Data[flat] * a.Data[flat];

        // We compare all the numbers of the small input's gradient bitwise.
        Assert.NotNull(b.Grad);
        for (var flat = 0; flat < expectedSmall.Length; flat++)
            AssertExactBits(
                expectedSmall[flat],
                b.Grad!.Data[flat],
                $"{caseId}: градиент маленького входа в клетке {flat}");
    }

    [Theory]
    [InlineData("rank-offset")]
    [InlineData("singleton")]
    [InlineData("same-shape")]
    [InlineData("rank-reject")]
    [InlineData("dimension-reject")]
    [InlineData("cancel-pre")]
    public void CoordinatesAndGradients_MatchIndependentReference(string caseId)
    {
        // The six cases are named by the card; each checks its own side of the addressing.
        switch (caseId)
        {
            // The main case of the transfer: the small input has fewer axes, and its axes
            // are aligned to the right. One axis matches in length, two are broadcast. It is precisely
            // here that a mixed-up order of axes or a wrong stride gives different numbers.
            case "rank-offset":
                AssertRankOffsetByHand();
                AssertPositiveCase([2, 3, 4, 5], [1, 4, 1], caseId);
                return;

            // A small input of one number with three axes of the large one: all the places
            // of the large input must take the single number of the small one, and its whole
            // gradient must gather into one cell.
            case "singleton":
                AssertPositiveCase([2, 3, 4], [1], caseId);
                return;

            // Identical shapes: there is no broadcasting at all, the address must match
            // the index of the place. For this case the numbers are also written out by hand below.
            case "same-shape":
                AssertSameShapeByHand();
                AssertPositiveCase([2, 3], [2, 3], caseId);
                return;

            // The small input has MORE axes than the large one: the former argument
            // error must be preserved and not turn into a silent result.
            case "rank-reject":
                AssertRejectedCase([2, 3], [1, 2, 3]);
                return;

            // The number of axes is permissible, but the axis length is incompatible with the large input:
            // again the former argument error.
            case "dimension-reject":
                AssertRejectedCase([2, 3], [2, 2]);
                return;

            // A token cancelled in advance: the cancellation inside the loop is preserved and fires
            // before the first element. Responsiveness in the middle of the loop is not claimed here.
            case "cancel-pre":
                AssertPreCancelledCase();
                return;

            // An unknown case name means that the set of cases has diverged from
            // the card; this is an error of the check, not of the product.
            default:
                Assert.Fail($"Случай {caseId} не назначен карточкой.");
                return;
        }
    }

    // A check of the reference itself on the main case of the transfer, where the axes of the small
    // input are aligned to the right. Five places are computed by hand, without a loop over coordinates,
    // and each is named: precisely they prove which axis meets which and
    // which two axes are broadcast. Without this manual anchoring the reference could share
    // one and the same alignment error with the product.
    private static void AssertRankOffsetByHand()
    {
        // The large input of shape 2x3x4x5, the numbers (i-5)*0.25.
        var a = BigInput(2, 3, 4, 5);

        // The small input of shape 1x4x1, the numbers 0.5, 1, 1.5, 2.
        var b = SmallInput(1, 4, 1);

        // Both are frozen: only the addressing of the forward pass is checked here.
        a.RequiresGrad = false;
        b.RequiresGrad = false;

        // The product call.
        var product = TensorOps.MultiplyBroadcast(a, b);

        // The analysis by hand. The axes of the small input are aligned to the right, so its axis 0
        // (length 1) meets axis 1 of the large input and is broadcast, axis 1 (length 4)
        // meets axis 2 of the large input and matches, axis 2 (length 1) meets
        // axis 3 of the large input and is broadcast. So the index of the paired number equals
        // the coordinate of the large input along its AXIS 2 and nothing else.
        //
        // Place 0 is the coordinates (0,0,0,0): axis 2 equals zero, b[0]=0.5 is taken,
        // a[0]=-1.25, the product is -0.625.
        AssertExactBits(-0.625f, product.Data[0], "ручное место 0 (ось 2 = 0)");

        // Place 4 is the coordinates (0,0,0,4): the last axis went to its end, but it
        // is broadcast, so the multiplier stayed b[0]=0.5; a[4]=-0.25, the result is -0.125.
        AssertExactBits(-0.125f, product.Data[4], "ручное место 4 (последняя ось растянута)");

        // Place 15 is the coordinates (0,0,3,0): axis 2 equals three, b[3]=2 is taken,
        // a[15]=2.5, the product is 5.
        AssertExactBits(5f, product.Data[15], "ручное место 15 (ось 2 = 3)");

        // Place 20 is the coordinates (0,1,0,0): axis 1 shifted, but it is broadcast,
        // so the multiplier is again b[0]=0.5; a[20]=3.75, the result is 1.875.
        AssertExactBits(1.875f, product.Data[20], "ручное место 20 (ось 1 растянута)");

        // Place 119 is the last one, the coordinates (1,2,3,4): axis 2 equals three,
        // b[3]=2 is taken, a[119]=28.5, the product is 57.
        AssertExactBits(57f, product.Data[119], "ручное место 119 (последнее)");
    }

    // A check of the reference itself: for identical shapes all eighteen numbers
    // (six values and six numbers of each gradient) are written out by hand from
    // the formulas of the card, without any loop over coordinates.
    private static void AssertSameShapeByHand()
    {
        // The large input: two rows of three numbers, the values (i-5)*0.25.
        var a = BigInput(2, 3);

        // The small input of the same shape, the values (j+1)*0.5.
        var b = SmallInput(2, 3);

        // Both inputs are trainable: we check both the values and the two gradients.
        a.RequiresGrad = true;
        b.RequiresGrad = true;

        // The product call.
        var product = TensorOps.MultiplyBroadcast(a, b);

        // By hand: the inputs -1.25,-1,-0.75,-0.5,-0.25,0 and the multipliers 0.5,1,1.5,2,2.5,3.
        var expectedValues = new[] { -0.625f, -1f, -1.125f, -1f, -0.625f, 0f };

        // We compare six values bitwise.
        for (var flat = 0; flat < expectedValues.Length; flat++)
            AssertExactBits(expectedValues[flat], product.Data[flat], $"ручное значение {flat}");

        // The numbers from above: -0.375,-0.25,-0.125,0,0.125,0.25.
        var upstream = UpstreamFor(product.Shape);

        // The backward pass.
        product.Backward(upstream);

        // By hand by the derivative of a product: the number from above times the multiplier.
        var expectedBig = new[] { -0.1875f, -0.25f, -0.1875f, 0f, 0.3125f, 0.75f };

        // We compare six numbers of the large input's gradient.
        for (var flat = 0; flat < expectedBig.Length; flat++)
            AssertExactBits(expectedBig[flat], a.Grad!.Data[flat], $"ручной градиент A {flat}");

        // By hand: with identical shapes every small number takes part once,
        // so its gradient equals the number from above multiplied by the number of the large input.
        var expectedSmall = new[] { 0.46875f, 0.25f, 0.09375f, 0f, -0.03125f, 0f };

        // We compare six numbers of the small input's gradient.
        for (var flat = 0; flat < expectedSmall.Length; flat++)
            AssertExactBits(expectedSmall[flat], b.Grad!.Data[flat], $"ручной градиент B {flat}");
    }

    // A check of an impermissible pair of shapes: the former argument error and not a single
    // computed gradient.
    private static void AssertRejectedCase(int[] aDims, int[] bDims)
    {
        // Inputs with the same numbers as in the permissible cases.
        var a = BigInput(aDims);
        var b = SmallInput(bDims);

        // Both are trainable: the check of the shapes must stand BEFORE any work with the graph.
        a.RequiresGrad = true;
        b.RequiresGrad = true;

        // The expectation: the former argument error, not a silent or wrong result.
        Assert.Throws<ArgumentException>(() => TensorOps.MultiplyBroadcast(a, b));

        // The refusal must be complete: no gradient appeared on either of the inputs.
        Assert.Null(a.Grad);
        Assert.Null(b.Grad);
    }

    // A check of a token cancelled in advance on the length assigned by the card.
    private static void AssertPreCancelledCase()
    {
        // The length 4097 is assigned by the card: the internal cancellation check fires on
        // every 4096th index, so such a length touches both the check on the zeroth
        // element and the check inside the loop.
        var a = BigInput(4097);

        // A small input of one number is broadcast over the whole long row.
        var b = SmallInput(1);

        // One trainable input: what is checked is the path on which the map of pairs is built.
        a.RequiresGrad = true;
        b.RequiresGrad = false;

        // A positive control of the lawful path: the same call WITHOUT cancellation must
        // calmly finish. Without it the refusal below could be explained by anything.
        var lawful = TensorOps.MultiplyBroadcast(a, b, CancellationToken.None);

        // The map of pairs from the independent reference for this shape.
        var paired = ReferencePairedIndices([4097], [1]);

        // All the numbers of the lawful pass are compared with the rule of multiplication: the long row
        // is walked to the end, and every place took the single number of the small input.
        for (var flat = 0; flat < paired.Length; flat++)
            AssertExactBits(
                a.Data[flat] * b.Data[paired[flat]],
                lawful.Data[flat],
                $"cancel-pre: значение законного прохода в клетке {flat}");

        // A cancellation source cancelled IN ADVANCE, before the multiplication is called.
        using var cancellation = new CancellationTokenSource();

        // We cancel at once: the multiplication must not have time to make a single step.
        cancellation.Cancel();

        // The expectation: the call is interrupted by the cancellation and does not return a finished result.
        Assert.Throws<OperationCanceledException>(
            () => TensorOps.MultiplyBroadcast(a, b, cancellation.Token));
    }
}
