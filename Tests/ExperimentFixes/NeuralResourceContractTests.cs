// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Reflection;
using TensorCore.Core;
using TransformerModel.Config;
using TransformerModel.Layers;

namespace LlmFromScratch.Tests;

// Contract checks for the measured neural-resource transfers. One Fact per plan id,
// each walking that id's finite subcases in order. These checks drive a single layer
// and the tensor graph only: no Model.Forward, no training loop, no optimizer update.
public sealed class NeuralResourceContractTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public NeuralResourceContractTests(Xunit.Abstractions.ITestOutputHelper output)
    {
        _output = output;
    }

    // Topology of the measured H64 fixture: hidden 64 over 4 query heads gives a
    // head dimension of 16, so a rotary table is [window length, 8].
    private static ModelConfig RpeConfig => new()
    {
        VocabSize = 256,
        ContextLen = 64,
        HiddenDim = 64,
        NumLayers = 1,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 176,
        RopeTheta = 10_000f,
        RmsNormEps = 1e-5f
    };

    private const int RpeDim = 16;
    private const float RpeTheta = 10_000f;

    // FIX-RPE, plan 41-neural-learning-resource-deltas.md, work row Q33.
    //
    // The nine subcases in order: windows of 1, 21 and 64 positions; 21 then 22 then 21
    // with a backward pass over the older graph; 65; a position offset of 1; an invalid
    // length; a pre-cancelled token; and two deterministically alternating consumers.
    //
    // The oracle is written out here from the rotary formula itself, in the same order of
    // float operations the product uses, so an expected number never comes from the code
    // under test. Attention equivalence is taken through the ordinary caller: the
    // inference branch of the very same layer still builds a fresh table on every call,
    // so it is the untouched reference for the reusing training branch.
    [Fact]
    [Trait("PlanId", "FIX-RPE")]
    [Trait("Case", "Contract")]
    public void RpeContracts()
    {
        // Subcases 1 to 3: a short, a middle and a boundary window length, run in a row.
        // One shared embedding sees all three lengths in turn, so a table kept from the
        // previous length would be compared against the formula for the current one and
        // disagree on the numbers themselves.
        var sharedRope = new RotaryEmbedding(RpeDim, RpeTheta);
        foreach (var length in new[] { 1, 21, 64 })
            AssertAttentionUnchangedForLength(sharedRope, length);

        AssertOldGraphKeepsItsOwnTable();
        AssertAboveBandLengthLeavesTheEntryAlone();
        AssertPositionOffsetPathIsSeparate();
        AssertInvalidLengthStillRefuses();
        AssertPreCancelledTokenRefuses();
        AssertAlternatingConsumersStayIndependent();
        AssertReusingAccessorIsNotPublic();
    }

    // Subcases 1 to 3. The training branch must return exactly the numbers the untouched
    // inference branch returns, both on the first call at this length and on a repeat
    // call that is served from the stored entry.
    private void AssertAttentionUnchangedForLength(RotaryEmbedding sharedRope, int length)
    {
        var attention = new CausalSelfAttention(RpeConfig);
        var input = BuildInput(length, RpeConfig.HiddenDim, salt: length, requiresGrad: false);

        // First training call at this length: the entry is empty, so a table is built.
        var firstTraining = attention.Forward(input, training: true, CancellationToken.None);

        // Repeat training call: the stored entry now matches, so no table is built.
        var repeatTraining = attention.Forward(input, training: true, CancellationToken.None);

        // Reference: the inference branch was not touched by this transfer and still
        // builds its table from scratch on every call.
        var inference = attention.Forward(input, training: false, CancellationToken.None);

        Assert.Equal(inference.Data, firstTraining.Data);
        Assert.Equal(inference.Data, repeatTraining.Data);

        // The tables themselves are checked against the formula, which pins the four
        // values the contents depend on rather than only the shape. The shared embedding
        // still holds the table of the previous length at this point, so this call also
        // exercises the key switching from one length to the next.
        var (cos, sin) = sharedRope.GetTrainingFrequencies(length, CancellationToken.None);
        AssertMatchesFormula(length, positionOffset: 0, cos, sin);

        _output.WriteLine(
            $"subcase length={length}: attention output identical to the fresh-table path "
            + $"on first and repeat call; table matches the formula ({cos.Data.Length} values)");
    }

    // Subcase 4: 21, then 22, then 21, with the backward pass over the first graph run
    // after the stored entry was already replaced by the 22 window. Replacing the entry
    // must not touch the tensors the first graph captured, so the gradient must match
    // the gradient of a run with nothing interleaved.
    private void AssertOldGraphKeepsItsOwnTable()
    {
        var attention = new CausalSelfAttention(RpeConfig);
        var shortInput = BuildInput(21, RpeConfig.HiddenDim, salt: 21, requiresGrad: true);
        var longInput = BuildInput(22, RpeConfig.HiddenDim, salt: 22, requiresGrad: true);

        // Reference run: build a graph at 21 and differentiate it straight away.
        var cleanOutput = attention.Forward(shortInput, training: true, CancellationToken.None);
        shortInput.Grad = null;
        cleanOutput.Backward();
        var cleanGradient = (float[])shortInput.Grad!.Data.Clone();

        // Measured run: build the same graph at 21, then force a 22 window through the
        // layer, which replaces the stored entry, and only then differentiate the older
        // graph. A table edited in place would make this gradient disagree.
        var pendingOutput = attention.Forward(shortInput, training: true, CancellationToken.None);
        _ = attention.Forward(longInput, training: true, CancellationToken.None);
        shortInput.Grad = null;
        pendingOutput.Backward();
        var interleavedGradient = shortInput.Grad!.Data;

        Assert.Equal(cleanGradient, interleavedGradient);

        // Coming back to 21 must rebuild for 21 and agree with the fresh-table path.
        var backAtShort = attention.Forward(shortInput, training: true, CancellationToken.None);
        var shortReference = attention.Forward(shortInput, training: false, CancellationToken.None);
        Assert.Equal(shortReference.Data, backAtShort.Data);

        _output.WriteLine(
            "subcase 21->22->21: gradient of the 21 graph is identical whether or not the 22 "
            + $"window replaced the stored entry first ({cleanGradient.Length} values); "
            + "returning to 21 again matches the fresh-table path");
    }

    // Subcase 5: a window above the band is served by the unchanged public path and must
    // neither read nor disturb the stored entry.
    private void AssertAboveBandLengthLeavesTheEntryAlone()
    {
        var rope = new RotaryEmbedding(RpeDim, RpeTheta);

        var stored = rope.GetTrainingFrequencies(21, CancellationToken.None);
        var reused = rope.GetTrainingFrequencies(21, CancellationToken.None);

        // Reuse is real: the second call hands back the very tensors the first stored.
        Assert.Same(stored.cos, reused.cos);
        Assert.Same(stored.sin, reused.sin);

        var aboveBand = rope.GetTrainingFrequencies(65, CancellationToken.None);
        AssertMatchesFormula(65, positionOffset: 0, aboveBand.cos, aboveBand.sin);
        Assert.NotSame(stored.cos, aboveBand.cos);

        var afterAboveBand = rope.GetTrainingFrequencies(21, CancellationToken.None);
        Assert.Same(stored.cos, afterAboveBand.cos);
        Assert.Same(stored.sin, afterAboveBand.sin);
        AssertMatchesFormula(21, positionOffset: 0, afterAboveBand.cos, afterAboveBand.sin);

        _output.WriteLine(
            "subcase 65: the above-band window is built on the unchanged path and matches the "
            + "formula, and the stored 21 entry is still the same object afterwards");
    }

    // Subcase 6: the offset path stays separate. An offset table must carry the shifted
    // absolute positions, must not be the stored object, and must leave the entry alone.
    private void AssertPositionOffsetPathIsSeparate()
    {
        var rope = new RotaryEmbedding(RpeDim, RpeTheta);
        var stored = rope.GetTrainingFrequencies(21, CancellationToken.None);

        var offsetOne = rope.GetFrequencies(21, positionOffset: 1, CancellationToken.None);
        AssertMatchesFormula(21, positionOffset: 1, offsetOne.cos, offsetOne.sin);
        Assert.NotSame(stored.cos, offsetOne.cos);

        // The two tables have the same shape but different numbers, which is exactly the
        // silent failure a shape check alone would miss.
        Assert.Equal(stored.cos.Data.Length, offsetOne.cos.Data.Length);
        Assert.NotEqual(stored.cos.Data[0], offsetOne.cos.Data[0]);

        var afterOffset = rope.GetTrainingFrequencies(21, CancellationToken.None);
        Assert.Same(stored.cos, afterOffset.cos);
        AssertMatchesFormula(21, positionOffset: 0, afterOffset.cos, afterOffset.sin);

        _output.WriteLine(
            "subcase offset 1: the offset table carries shifted positions, is a different "
            + "object of the same shape, and the offset-zero entry survives it");
    }

    // Subcase 7: a non-positive length still refuses through the unchanged public check,
    // and the refusal leaves the stored entry untouched.
    private void AssertInvalidLengthStillRefuses()
    {
        var rope = new RotaryEmbedding(RpeDim, RpeTheta);
        var stored = rope.GetTrainingFrequencies(21, CancellationToken.None);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => rope.GetTrainingFrequencies(0, CancellationToken.None));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => rope.GetTrainingFrequencies(-5, CancellationToken.None));

        var afterRefusal = rope.GetTrainingFrequencies(21, CancellationToken.None);
        Assert.Same(stored.cos, afterRefusal.cos);

        _output.WriteLine(
            "subcase invalid length: 0 and -5 still raise ArgumentOutOfRangeException and the "
            + "stored entry is unchanged");
    }

    // Subcase 8: a token cancelled before the call refuses before any table is read or
    // built, inside the band and above it alike.
    private void AssertPreCancelledTokenRefuses()
    {
        var rope = new RotaryEmbedding(RpeDim, RpeTheta);
        var stored = rope.GetTrainingFrequencies(21, CancellationToken.None);

        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => rope.GetTrainingFrequencies(21, source.Token));
        Assert.ThrowsAny<OperationCanceledException>(
            () => rope.GetTrainingFrequencies(65, source.Token));

        var afterCancel = rope.GetTrainingFrequencies(21, CancellationToken.None);
        Assert.Same(stored.cos, afterCancel.cos);
        AssertMatchesFormula(21, positionOffset: 0, afterCancel.cos, afterCancel.sin);

        _output.WriteLine(
            "subcase pre-cancel: a cancelled token refuses both inside and above the band and "
            + "the stored entry keeps its own correct numbers");
    }

    // Subcase 9: two consumers taking turns. Each instance owns its own entry, so one
    // consumer cannot hand its table to the other, and alternating lengths on a single
    // instance must still produce the right numbers every time.
    private void AssertAlternatingConsumersStayIndependent()
    {
        var first = new RotaryEmbedding(RpeDim, RpeTheta);
        var second = new RotaryEmbedding(RpeDim, RpeTheta);

        var firstA = first.GetTrainingFrequencies(4, CancellationToken.None);
        var secondA = second.GetTrainingFrequencies(4, CancellationToken.None);
        var firstB = first.GetTrainingFrequencies(4, CancellationToken.None);
        var secondB = second.GetTrainingFrequencies(4, CancellationToken.None);

        // Each consumer reuses only its own stored pair.
        Assert.Same(firstA.cos, firstB.cos);
        Assert.Same(secondA.cos, secondB.cos);
        Assert.NotSame(firstA.cos, secondA.cos);

        // Equal parameters still mean equal numbers in both consumers.
        Assert.Equal(firstA.cos.Data, secondA.cos.Data);
        Assert.Equal(firstA.sin.Data, secondA.sin.Data);

        // Alternating lengths on one consumer: every call is checked against the formula
        // for the length actually asked for.
        foreach (var length in new[] { 4, 6, 4, 6 })
        {
            var alternating = first.GetTrainingFrequencies(length, CancellationToken.None);
            AssertMatchesFormula(length, positionOffset: 0, alternating.cos, alternating.sin);
        }

        _output.WriteLine(
            "subcase alternating consumers: two instances keep separate entries with equal "
            + "numbers, and lengths 4/6/4/6 in turn each match the formula");
    }

    // The reusing accessor is internal on purpose, so the stored tensors are never handed
    // out through the public surface of the layer.
    private void AssertReusingAccessorIsNotPublic()
    {
        var publicAccessor = typeof(RotaryEmbedding).GetMethod(
            "GetTrainingFrequencies",
            BindingFlags.Instance | BindingFlags.Public);

        Assert.Null(publicAccessor);

        _output.WriteLine(
            "ownership: GetTrainingFrequencies is absent from the public surface of "
            + "RotaryEmbedding, so only this assembly can reach the stored tables");
    }

    // Independent oracle. The rotary table holds cos and sin of position times frequency,
    // where the frequency of pair i is 1/theta^(2i/dim) and the position of row t is
    // offset + t. The two multiplications and the two library calls are written in the
    // same order the product uses, so the comparison below can be exact.
    private static void AssertMatchesFormula(
        int seqLen,
        int positionOffset,
        Tensor cos,
        Tensor sin)
    {
        int half = RpeDim / 2;
        var expectedCos = new float[seqLen * half];
        var expectedSin = new float[seqLen * half];

        for (int row = 0; row < seqLen; row++)
        for (int pair = 0; pair < half; pair++)
        {
            float frequency = 1f / MathF.Pow(RpeTheta, 2f * pair / RpeDim);
            float position = positionOffset + row;
            float angle = position * frequency;
            expectedCos[(row * half) + pair] = MathF.Cos(angle);
            expectedSin[(row * half) + pair] = MathF.Sin(angle);
        }

        // The numbers are compared before the shape on purpose: a table handed over for
        // the wrong parameters must be reported as disagreeing values, not as a shape.
        Assert.Equal(expectedCos, cos.Data);
        Assert.Equal(expectedSin, sin.Data);
        Assert.Equal(new[] { seqLen, half }, cos.Shape.Dimensions);
        Assert.Equal(new[] { seqLen, half }, sin.Shape.Dimensions);
    }

    // Deterministic layer input of shape [1, window length, hidden], so repeated runs in
    // one process compare like with like.
    private static Tensor BuildInput(int seqLen, int hidden, int salt, bool requiresGrad)
    {
        var data = new float[seqLen * hidden];
        for (int index = 0; index < data.Length; index++)
            data[index] = MathF.Sin((index + salt) * 0.013f) * 0.5f;

        return new Tensor(data, new TensorShape(1, seqLen, hidden), requiresGrad);
    }
}
