// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the backward pass of the log probabilities for the work
// "The working array of preference training is reused" (work identifier
// Q58 / FIX-BWS, card docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments/60-backward-softmax-scratch.md, experiment BWS01).
//
// What is checked here, in human terms. Preference training (DPO, Direct
// Preference Optimization, training on direct preferences), after computing
// the score of an answer, goes back over the rows: for every scored position it
// computes a derivative over the whole vocabulary. For this a working array with the length of
// the vocabulary size is needed. This check has one question: do the gradients match
// an independently written out formula when there are several scored rows, that is, does
// the remainder of the previous row leak into the computation of the next one.
//
// What is changed in the product. In the method DpoTrainer.BackwardLogProbs the working array
// was created inside the row loop, that is, for every scored position
// a new array of the vocabulary size was allocated. Now it is created once per
// call, right after the exit on a zero mask and the computation of the scale. The mathematics
// of the derivative, the order of accumulation, the skipping of rows closed by the mask, the division by
// the number of scored positions with the mean, and the final handover of the gradient deeper into
// the graph did not change.
//
// Why there can be no remainder, and why this is checked by a corruption. The set
// of cells that a row reads equals the set of cells that this same row
// writes, and equals the whole array: first the write loop goes over all the columns
// of the vocabulary, and only then does the read loop take the same ones. Therefore no clearing is needed. But
// "not needed" must be proven: a sensitivity control is shown to the parent
// separately, where the overwriting of a part of the cells is removed in the product, and this
// check turns red.
//
// The case is chosen so that one row is not enough: there are two scored
// rows, and it is asserted separately that their probability distributions differ
// noticeably. On one row the remainder of a past row would not show at all, and on
// two similar ones it would show more weakly than any tolerance.
//
// This is NOT a measurement of the price. The memory peak number +15.91% recorded in the card
// was accepted by the project owner on 22 November 2026 and is not a gate; the historical
// number is not remeasured here, and memory and time are not measured.
namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

public sealed class BackwardSoftmaxScratchContractTests(ITestOutputHelper output) : IDisposable
{
    // The same tiny size as in the adjacent checks of the backward pass. The vocabulary
    // of 256 matters separately: it is precisely its length that the working array in question has.
    private static readonly ModelConfig Config = new()
    {
        VocabSize = 256,
        ContextLen = 16,
        HiddenDim = 8,
        NumLayers = 1,
        NumHeads = 2,
        NumKvHeads = 1,
        FfnHiddenDim = 16
    };

    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"backward-softmax-scratch-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ScoredRowsKeepTheirOwnSoftmaxGradientWithoutLeftoverFromThePreviousRow()
    {
        // A pair of ordinary, not exact, material: precisely it leads into the changed
        // branch of the backward pass. The mask closes the last position, so
        // there are two scored rows, and one row must stay zero.
        var chosenIds = new Tensor([1f, 7f, 3f, 9f], new TensorShape(1, 4));
        var chosenMask = new Tensor([1f, 1f, 1f, 0f], new TensorShape(1, 4));
        var batch = new DpoBatch
        {
            ChosenIds = chosenIds,
            ChosenMask = chosenMask,
            RejectedIds = new Tensor([1f, 5f, 2f, 4f], new TensorShape(1, 4)),
            RejectedMask = new Tensor([1f, 1f, 1f, 0f], new TensorShape(1, 4))
        };
        // Ordinary material is precisely ordinary material, not exact: otherwise
        // the caller would lead the computation into the branch of selected rows.
        Assert.Equal(DpoExactPairMaterial.LegacyVersion, batch.MaterialVersion);

        var policy = PlainModel(seed: 73);
        var reference = PlainModel(seed: 91);
        // An ordinary caller: the same kind of training object as on the working path, and
        // its own pass of one side of the pair.
        var trainer = new DpoTrainer(policy, reference, Path.Combine(_root, "backward-softmax-scratch"));
        var graph = PolicyGraph(trainer, policy, batch, chosen: true);

        // This is really the changed branch: the graph has no map of selected rows.
        Assert.Null(GraphOutputRowIndices(graph));
        var logits = GraphLogits(graph);
        Assert.Equal<int[]>([1, 4, Config.VocabSize], logits.Shape.Dimensions);
        // The mean over the scored positions, that is, the scale is divided by their number.
        Assert.False(GraphSumTargets(graph));

        // An independent analysis of the task, computed here and not taken from the product.
        // Row i predicts position i+1, there is one prediction row fewer
        // than the number of positions, and a row with a closed target mask is not scored.
        var vocab = Config.VocabSize;
        var rows = chosenIds.Shape.Dimensions[1] - 1;
        Assert.Equal(3, rows);
        var scoredRows = Enumerable.Range(0, rows).Where(i => chosenMask.Data[i + 1] != 0f).ToArray();
        Assert.Equal<int[]>([0, 1], scoredRows);
        Assert.True(scoredRows.Length >= 2,
            "оцениваемых строк должно быть не меньше двух, иначе остаток прошлой строки не проявится");
        double scoredWeight = 0;
        for (var i = 0; i < rows; i++) scoredWeight += chosenMask.Data[i + 1];
        Assert.Equal(2d, scoredWeight);

        // The distributions of the two scored rows must diverge noticeably: then
        // a foreign remainder in any cell is visible and does not hide in the tolerance.
        var firstRowProbabilities = Softmax(logits, scoredRows[0], vocab);
        var secondRowProbabilities = Softmax(logits, scoredRows[1], vocab);
        var rowDistance = firstRowProbabilities
            .Select((value, column) => Math.Abs(value - secondRowProbabilities[column])).Max();
        Assert.True(rowDistance > 100 * Tolerance,
            $"строки слишком похожи ({rowDistance:R}), подмена значений прошлой строки осталась бы незаметной");

        // ---- The backward pass of the product ----
        BackwardLogProbs(graph, Upstream);
        var actual = logits.Grad!.Data.ToArray();

        // ---- The independent expectation ----
        // For a row with target y the derivative equals upstream multiplied by
        // the mask value and by the difference between the one-hot target vector and the probability
        // distribution of the row, and divided by the number of scored positions with the
        // mean. Below this is written out directly, in double precision.
        var expected = new double[actual.Length];
        var scale = Upstream / scoredWeight;
        for (var i = 0; i < rows; i++)
        {
            var maskValue = chosenMask.Data[i + 1];
            if (maskValue == 0f) continue;
            var targetScale = scale * maskValue;
            var targetId = (int)chosenIds.Data[i + 1];
            var probabilities = Softmax(logits, i, vocab);
            for (var column = 0; column < vocab; column++)
                expected[i * vocab + column] =
                    ((column == targetId ? 1d : 0d) - probabilities[column]) * targetScale;
        }

        var worstDeviation = 0d;
        var worstCell = -1;
        for (var cell = 0; cell < actual.Length; cell++)
        {
            var deviation = Math.Abs(actual[cell] - expected[cell]);
            if (deviation <= worstDeviation) continue;
            worstDeviation = deviation;
            worstCell = cell;
        }

        Assert.True(worstDeviation <= Tolerance,
            $"клетка {worstCell}: продукт дал {(worstCell < 0 ? 0f : actual[worstCell]):R}, " +
            $"независимое ожидание {(worstCell < 0 ? 0d : expected[worstCell]):R}, расхождение {worstDeviation:R}");

        // A row with a closed mask and a row beyond the boundary of the scored ones get
        // nothing: otherwise the loop would have gone over the wrong rows.
        for (var column = 0; column < vocab; column++)
        {
            Assert.Equal(0f, actual[2 * vocab + column]);
            Assert.Equal(0f, actual[3 * vocab + column]);
        }

        // The comparison was not a comparison of zeros with zeros: the scored rows have
        // noticeably non-zero numbers, and they reached the trainable parameters of the model.
        var largestGradient = scoredRows
            .SelectMany(row => Enumerable.Range(0, vocab).Select(column => Math.Abs(actual[row * vocab + column])))
            .Max();
        Assert.True(largestGradient > 100 * Tolerance,
            $"градиент оцениваемых строк почти нулевой ({largestGradient:R}), сравнение было бы пустым");
        Assert.Contains(
            policy.Parameters().Select(parameter => parameter.Grad?.Data.ToArray()),
            gradient => gradient is not null && gradient.Any(value => value != 0f));

        output.WriteLine(
            $"позиций входа {logits.Shape.Dimensions[1]}, строк предсказаний {rows}, " +
            $"оцениваемых строк {scoredRows.Length} ({string.Join(",", scoredRows)}), " +
            $"вес оцениваемых позиций {scoredWeight:R}, словарь {vocab}.");
        output.WriteLine(
            $"расхождение двух оцениваемых строк по вероятностям {rowDistance:R} " +
            $"(порог {100 * Tolerance:R}): остаток прошлой строки был бы виден.");
        output.WriteLine(
            $"наибольшее расхождение с независимым ожиданием {worstDeviation:R} в клетке {worstCell} " +
            $"при допуске {Tolerance:R}; наибольший градиент оцениваемых строк {largestGradient:R}.");
        output.WriteLine(
            "цена: записанное в карточке число пика памяти +15,91% принято владельцем " +
            "22 ноября 2026 и воротами не является; здесь не перемеривалось.");
    }

    // The incoming multiplier of the backward pass. Any non-zero value will do:
    // the gradients of the product are compared with those computed independently under the same one.
    private const float Upstream = -0.37f;

    // The tolerance for comparing the product, which computes in single precision, with the independent
    // expectation, computed in double.
    private const double Tolerance = 1e-6;

    // An independent probability distribution of a row: the same stable device with the
    // subtraction of the largest value, but in double precision and with its own code.
    private static double[] Softmax(Tensor logits, int row, int vocab)
    {
        var maximum = double.NegativeInfinity;
        for (var column = 0; column < vocab; column++)
            maximum = Math.Max(maximum, logits.Data[row * vocab + column]);
        var exponentials = new double[vocab];
        double denominator = 0;
        for (var column = 0; column < vocab; column++)
        {
            exponentials[column] = Math.Exp(logits.Data[row * vocab + column] - maximum);
            denominator += exponentials[column];
        }

        for (var column = 0; column < vocab; column++) exponentials[column] /= denominator;
        return exponentials;
    }

    private static readonly MethodInfo ProductForwardPolicyBatchLogProbs =
        typeof(DpoTrainer).GetMethod("ForwardPolicyBatchLogProbs", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException("BACKWARD_SOFTMAX_SCRATCH_FORWARD_MISSING");

    private static readonly MethodInfo ProductBackwardLogProbs =
        typeof(DpoTrainer).GetMethod("BackwardLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("BACKWARD_SOFTMAX_SCRATCH_BACKWARD_MISSING");

    private static readonly Type GraphType =
        typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)
        ?? throw new MissingMethodException("BACKWARD_SOFTMAX_SCRATCH_GRAPH_MISSING");

    private static object PolicyGraph(DpoTrainer trainer, LlmModel model, DpoBatch batch, bool chosen)
        => Unwrap<object>(() => ProductForwardPolicyBatchLogProbs.Invoke(trainer, [model, batch, chosen]))!;

    private static void BackwardLogProbs(object graph, float upstream)
        => Unwrap<object?>(() => ProductBackwardLogProbs.Invoke(null, [graph, upstream]));

    private static Tensor GraphLogits(object graph) => (Tensor)GraphType.GetProperty("Logits")!.GetValue(graph)!;

    private static bool GraphSumTargets(object graph) => (bool)GraphType.GetProperty("SumTargets")!.GetValue(graph)!;

    private static int[]? GraphOutputRowIndices(object graph)
        => (int[]?)GraphType.GetProperty("OutputRowIndices")!.GetValue(graph);

    private static T Unwrap<T>(Func<object?> call)
    {
        try { return (T)call()!; }
        catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
        {
            throw wrapped.InnerException;
        }
    }

    private static LlmModel PlainModel(int seed)
    {
        var model = new LlmModel(Config);
        var random = new Random(seed);
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }
}
