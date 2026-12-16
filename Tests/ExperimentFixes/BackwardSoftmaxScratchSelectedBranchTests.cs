// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the backward pass of the log probabilities over the SELECTED
// rows for the work "The working array of preference training is reused
// in the selected rows branch as well" (work identifier Q58 / FIX-BWS,
// card docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 60-backward-softmax-scratch.md, section "Audit addendum of 22 November 2026",
// experiment BWS01).
//
// What is checked here, in human terms. Preference training (DPO, Direct
// Preference Optimization, training on direct preferences), after computing
// the score of an answer, goes back over the rows: for every scored position it
// computes a derivative over the whole vocabulary, and for this a working array with the length
// of the vocabulary size is needed. This check has one question: do the gradients match
// an independently written out formula when there are several scored rows, that is,
// does the remainder of the previous row leak into the computation of the next one.
//
// Why a SEPARATE check was needed. The neighbouring file
// BackwardSoftmaxScratchContractTests covers the same task in the branch of the full
// projection and directly requires that the graph have NO map of selected rows
// (Assert.Null). Therefore it covers only the former path. The exact material of a pair
// leads the computation into another branch, by the map of selected rows, and before this work
// the working array there was created anew for every scored row. This was
// a planning omission at the junction of two transfers: the work "reduced output
// projection" (card 36) introduced the branch of selected rows, while the work "one working
// array per call" (card 60) moved the array out only in the former branch. There was no error
// in the gradient formula there.
//
// What is changed in the product. In the private method DpoTrainer.BackwardSelectedLogProbs
// the declaration of the only local working array is moved out of the loop over
// the selected rows, to right after the exit on a zero mask and the computation
// of the scale. The sum of exponentials stayed inside the loop: it is computed anew for
// every row, next to its own largest value. The indexing, the map
// of rows, the arithmetic of the gradient, the order of accumulation, the skipping of rows
// closed by the mask and the final handover of the gradient deeper into the graph did not change. An array pool,
// a shared buffer between the sides of a pair or between calls, a static cache and a saved
// probability table were NOT introduced: the array stays local to one call.
//
// Why there can be no remainder, and why this is checked by a corruption. The set
// of cells that a row reads equals the set of cells that this same row
// writes, and equals the whole array: first the write loop goes over all the columns
// of the vocabulary, and only then does the read loop take the same ones. The vocabulary length is taken once
// before the loop from the same single set of projection numbers and does not change between
// rows, so one array fits all the rows. Therefore no clearing is needed.
// But "not needed" must be proven: a sensitivity control is shown to the parent
// separately, where the overwriting of a part of the cells is removed in the product, and this
// check turns red, and on the rows AFTER the first at that, because the remainder
// appears only from the second row on.
//
// The case is chosen so that one row is not enough: there are two scored
// rows, and it is asserted separately that their probability distributions differ
// noticeably. On one row the remainder of a past row would not show at all, and on
// two similar ones it would show more weakly than any tolerance. The largest divergence
// is reported separately for each row, so that the output shows that the first
// row stays right and it is precisely the second that breaks.
//
// The boundaries of this check. It measures NEITHER memory NOR time and does NOT claim
// the absence of any memory allocations: "one array creation per call" is
// a fact of the edit itself, it is visible in the review of the changes and is confirmed by the sensitivity
// control, not by a measurement from this file. The price numbers recorded in the card
// were accepted by the project owner on 22 November 2026, are not a gate and are not
// remeasured here.
namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

public sealed class BackwardSoftmaxScratchSelectedBranchTests(ITestOutputHelper output) : IDisposable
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
        Path.GetTempPath(), $"backward-softmax-scratch-selected-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void SelectedRowsKeepTheirOwnSoftmaxGradientWithoutLeftoverFromThePreviousRow()
    {
        // The same tiny example of an exact pair as in the check of the reduced output
        // projection: byte-by-byte parsing of characters, one letter is one token. The prompt "ab"
        // of 2 tokens and the chosen answer of 4 tokens give exactly two
        // scored rows, that is, the remainder of a past row can show.
        var tokenizer = Tokenizer();
        var batch = Pair(tokenizer, "ab", "cd", "efg");
        var material = batch.ExactMaterial!;
        Assert.Equal(2, material.PromptLength);
        Assert.Equal(4, material.ChosenLength);
        // The material is precisely exact: only it carries the answer mask by which
        // the map of rows is built, and only it leads the computation into the changed branch.
        Assert.Equal(DpoExactPairMaterial.Version, batch.MaterialVersion);

        var fixture = Fixture();
        // An ordinary caller: the same kind of training object as on the working path, and its
        // own pass of one side of the pair.
        var trainer = Trainer(fixture, Path.Combine(_root, "selected-branch"), batch);
        var graph = PolicyGraph(trainer, fixture.Policy, batch, chosen: true);

        // An independent expected set of rows, computed here and not taken from the
        // product: row i predicts token i+1, so the answer targets with numbers
        // from the prompt length to the side length give rows one earlier.
        var expectedRows = Enumerable
            .Range(material.PromptLength, material.ChosenLength - material.PromptLength)
            .Select(position => position - 1)
            .ToArray();
        Assert.Equal<int[]>([1, 2], expectedRows);
        Assert.True(expectedRows.Length >= 2,
            "оцениваемых строк должно быть не меньше двух, иначе остаток прошлой строки не проявится");

        // This is really the changed branch: the graph has a map of selected rows, and it is
        // non-empty. The neighbouring check requires exactly the opposite and therefore does not
        // reach here.
        var rowMap = GraphOutputRowIndices(graph);
        Assert.NotNull(rowMap);
        Assert.NotEmpty(rowMap!);
        Assert.Equal<int[]>(expectedRows, rowMap!);

        // The set of projection numbers is reduced to the scored rows: compact row j
        // holds what the full projection held in row rowMap[j].
        var logits = GraphLogits(graph);
        var vocab = Config.VocabSize;
        Assert.Equal<int[]>([1, expectedRows.Length, vocab], logits.Shape.Dimensions);
        // Exact material sums the log probabilities of the targets and does not average them,
        // so the scale below is not divided by the number of scored positions. This is
        // pinned by an assertion, not assumed.
        Assert.True(GraphSumTargets(graph));

        // The vocabulary length is the same for all the rows: otherwise one array would not fit them all.
        // It is checked by the set of numbers itself, not by the model configuration.
        Assert.Equal(vocab, logits.Shape.Dimensions[2]);

        var ids = batch.ChosenIds;
        var mask = batch.ChosenResponseMask!;
        // The map leaves only the rows with a non-zero target mask, so in the loop
        // of the backward pass not a single selected row is skipped: the array
        // is written one after another on every iteration, and a remainder would be visible at once.
        Assert.All(expectedRows, row => Assert.NotEqual(0f, mask.Data[row + 1]));

        // The distributions of the two scored rows must diverge noticeably: then
        // a foreign remainder in any cell is visible and does not hide in the tolerance.
        var firstRowProbabilities = Softmax(logits, 0, vocab);
        var secondRowProbabilities = Softmax(logits, 1, vocab);
        var rowDistance = firstRowProbabilities
            .Select((value, column) => Math.Abs(value - secondRowProbabilities[column])).Max();
        Assert.True(rowDistance > 100 * Tolerance,
            $"строки слишком похожи ({rowDistance:R}), подмена значений прошлой строки осталась бы незаметной");
        // And the targets of the two rows are different: otherwise an identical one-hot target vector would hide
        // a part of the divergence.
        Assert.NotEqual((int)ids.Data[expectedRows[0] + 1], (int)ids.Data[expectedRows[1] + 1]);

        // ---- The backward pass of the product ----
        fixture.Policy.ZeroGrad();
        BackwardLogProbs(graph, Upstream);
        var actual = logits.Grad!.Data.ToArray();

        // ---- The independent expectation ----
        // For a row with target y the derivative equals upstream multiplied by the
        // mask value and by the difference between the one-hot target vector and the probability distribution
        // of the row; when the targets are summed there is no division by their number. The mask and the target
        // are taken from the original row rowMap[j], and the result is written into the compact
        // row j. Below this is written out directly, in double precision, with its own code.
        var expected = new double[actual.Length];
        var scale = (double)Upstream;
        for (var j = 0; j < expectedRows.Length; j++)
        {
            var sourceRow = expectedRows[j];
            var maskValue = mask.Data[sourceRow + 1];
            if (maskValue == 0f) continue;
            var targetScale = scale * maskValue;
            var targetId = (int)ids.Data[sourceRow + 1];
            var probabilities = Softmax(logits, j, vocab);
            for (var column = 0; column < vocab; column++)
                expected[j * vocab + column] =
                    ((column == targetId ? 1d : 0d) - probabilities[column]) * targetScale;
        }

        // The largest divergence is computed separately for each row: this way the output
        // shows that the first row is right and the remainder of a past row breaks the second.
        var worstPerRow = new double[expectedRows.Length];
        var worstCellPerRow = new int[expectedRows.Length];
        for (var j = 0; j < expectedRows.Length; j++)
        {
            worstCellPerRow[j] = -1;
            for (var column = 0; column < vocab; column++)
            {
                var cell = j * vocab + column;
                var deviation = Math.Abs(actual[cell] - expected[cell]);
                if (deviation <= worstPerRow[j]) continue;
                worstPerRow[j] = deviation;
                worstCellPerRow[j] = cell;
            }
        }

        for (var j = 0; j < expectedRows.Length; j++)
            Assert.True(worstPerRow[j] <= Tolerance,
                $"выбранная строка {j} (исходная {expectedRows[j]}), клетка {worstCellPerRow[j]}: " +
                $"продукт дал {(worstCellPerRow[j] < 0 ? 0f : actual[worstCellPerRow[j]]):R}, " +
                $"независимое ожидание {(worstCellPerRow[j] < 0 ? 0d : expected[worstCellPerRow[j]]):R}, " +
                $"расхождение {worstPerRow[j]:R} при допуске {Tolerance:R}");

        // The comparison was not a comparison of zeros with zeros: both selected rows have
        // noticeably non-zero numbers.
        for (var j = 0; j < expectedRows.Length; j++)
        {
            var largest = Enumerable.Range(0, vocab).Select(column => Math.Abs(actual[j * vocab + column])).Max();
            Assert.True(largest > 100 * Tolerance,
                $"градиент выбранной строки {j} почти нулевой ({largest:R}), сравнение было бы пустым");
        }

        // And the gradient reached deep into the graph: the row selection operation spread the compact
        // result over the original rows, so the trainable parameters of the model
        // received it.
        Assert.Contains(
            fixture.Policy.Parameters().Select(parameter => parameter.Grad?.Data.ToArray()),
            gradient => gradient is not null && gradient.Any(value => value != 0f));

        output.WriteLine(
            $"пара: запрос {material.PromptLength}, выбранная сторона {material.ChosenLength}; " +
            $"карта выбранных строк {string.Join(",", rowMap!)} (длина {rowMap!.Length}); " +
            $"строк в наборе чисел проекции {logits.Shape.Dimensions[1]}, словарь {vocab}.");
        output.WriteLine(
            $"суммирование целей {GraphSumTargets(graph)}, множитель обратного прохода {Upstream:R}; " +
            $"цели строк {(int)ids.Data[expectedRows[0] + 1]} и {(int)ids.Data[expectedRows[1] + 1]}.");
        output.WriteLine(
            $"расхождение двух оцениваемых строк по вероятностям {rowDistance:R} " +
            $"(порог {100 * Tolerance:R}): остаток прошлой строки был бы виден.");
        for (var j = 0; j < expectedRows.Length; j++)
            output.WriteLine(
                $"выбранная строка {j} (исходная {expectedRows[j]}): наибольшее расхождение с независимым " +
                $"ожиданием {worstPerRow[j]:R} в клетке {worstCellPerRow[j]} при допуске {Tolerance:R}.");
        output.WriteLine(
            "границы: память и время здесь не измерялись, отсутствие выделений не утверждается; " +
            "числа цены в карточке приняты владельцем 22 ноября 2026 и не перемеривались.");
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
        ?? throw new MissingMethodException("BACKWARD_SOFTMAX_SCRATCH_SELECTED_FORWARD_MISSING");

    private static readonly MethodInfo ProductBackwardLogProbs =
        typeof(DpoTrainer).GetMethod("BackwardLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("BACKWARD_SOFTMAX_SCRATCH_SELECTED_BACKWARD_MISSING");

    private static readonly Type GraphType =
        typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)
        ?? throw new MissingMethodException("BACKWARD_SOFTMAX_SCRATCH_SELECTED_GRAPH_MISSING");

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

    private static DpoBatch Pair(BpeTokenizer tokenizer, string prompt, string chosen, string rejected)
        => DpoExactPairMaterial.CreateBatch(tokenizer, prompt, chosen, rejected,
            DpoTrainerPairCustoms.CreateAdmitted(prompt, chosen, rejected,
                DpoPairSideAuthorKind.DeterministicGenerator,
                DpoPairSideAuthorKind.DeterministicGenerator,
                "backward-softmax-scratch-selected").Admission);

    private static BpeTokenizer Tokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return tokenizer;
    }

    private static LlmModel PlainModel()
    {
        var model = new LlmModel(Config);
        var random = new Random(73);
        foreach (var parameter in model.Parameters())
            for (var i = 0; i < parameter.Value.Data.Length; i++)
                parameter.Value.Data[i] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }

    private static (LlmModel Policy, LlmModel Reference, LoraConfig Lora, LoraPairRandomSeedAuthority Seeds,
        IReadOnlyList<LoraLinear> Adapters) Fixture()
    {
        var policy = PlainModel();
        var reference = PlainModel();
        // Dropout is zero: the changed place is the backward pass of the output
        // projection, and it does not consume random numbers.
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy, reference, lora,
            seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain,
            seeds.ReferenceDropoutStreamDomain);
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        return (policy, reference, lora, seeds, applied.FirstModelAdapters);
    }

    private static DpoTrainer Trainer(
        (LlmModel Policy, LlmModel Reference, LoraConfig Lora, LoraPairRandomSeedAuthority Seeds,
            IReadOnlyList<LoraLinear> Adapters) fixture,
        string path,
        DpoBatch batch)
    {
        var recipient = DpoProjectLoraRecipient.Capture(fixture.Policy, fixture.Reference, fixture.Adapters, fixture.Lora);
        var topology = LoraRandomStateIdentity.ComputeTopologySha256(Config, fixture.Lora, fixture.Seeds);
        var identity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(fixture.Lora, fixture.Seeds);
        return DpoTrainer.CreateForProjectLora(
            fixture.Policy,
            fixture.Reference,
            path,
            DpoMutationAdmissionCapability.Issue(new TestLease()),
            recipient,
            DpoExecutionProfile.Capture(batch, recipient.Bindings, DpoExecutionProfile.ShiftedPrefixInputVersion),
            null,
            null,
            step => fixture.Policy.CaptureRandomState(topology, identity, step),
            state => fixture.Policy.RestoreRandomState(state, new(topology, identity)),
            DpoTrainer.DefaultReferenceScoreCacheCapacity,
            DpoExecutionProfile.ShiftedPrefixInputVersion);
    }

    private sealed class TestLease : IDpoMutationAdmissionIssuer
    {
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();
        public void Dispose() { }
    }
}
