// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

// Q37 / FIX-NH, card 36-dpo-scored-row-head.md.
//
// Preference training scores only those positions that enter the score
// of the answer. Formerly the output projection translated ALL the positions of the window into the vocabulary, and
// most of the result was discarded at once. After the transfer the projection computes
// only the scored rows.
//
// Exactly two things are checked here, both on a minimal pair:
// 1) the preference score and the gradients are the same as on the former full path;
// 2) the projection really is computed only over the scored rows, and not
//    computed in full and then trimmed.
//
// This is NOT a measurement of the cost. The training time number recorded in the card was accepted
// by the owner on 22 November 2026 and is not a gate; the historical number is not
// re-measured here, time and memory are not measured.
public sealed class DpoScoredRowHeadTests(ITestOutputHelper output) : IDisposable
{
    // The same tiny size as in the neighbouring checks of the shortened pass.
    // The vocabulary of 256 matters separately: the kernel observer reports work every 64
    // columns, so the work of the output projection is visible here, while all the other
    // products in this model are narrower than 64 columns and do not report themselves at all.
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
        Path.GetTempPath(), $"dpo-scored-row-head-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ExactPair_KeepsScoreAndGradientsWhileProjectingOnlyScoredRows()
    {
        // Byte-level splitting into tokens: one letter is one token, so the lengths below
        // are lengths in tokens. The prompt "ab" is 2 tokens, so there are
        // certainly fewer scored rows than input positions: this is exactly what has to be seen.
        var tokenizer = Tokenizer();
        var batch = Pair(tokenizer, "ab", "cd", "efg");
        var material = batch.ExactMaterial!;
        Assert.Equal(2, material.PromptLength);
        Assert.Equal(4, material.ChosenLength);
        Assert.Equal(5, material.RejectedLength);

        var fixture = Fixture();
        var trainer = Trainer(fixture, Path.Combine(_root, "scored-row-head"), batch);

        // The independent expected set of rows: row i predicts token i+1, so
        // the answer targets with numbers from the prompt length to the side length give rows
        // one earlier. This set is computed here, not taken from the product.
        var expectedChosenRows = Enumerable
            .Range(material.PromptLength, material.ChosenLength - material.PromptLength)
            .Select(position => position - 1)
            .ToArray();
        Assert.Equal<int[]>([1, 2], expectedChosenRows);
        Assert.Equal<int[]>(expectedChosenRows, ScoredRowMap(batch.ChosenResponseMask!, material.ChosenLength));

        // ---- Arm "as it is now": the shortened projection through an ordinary caller ----
        fixture.Policy.ZeroGrad();
        var headWork = new List<long>();
        object selectedGraph;
        using (TensorKernelProgress.Observe(progress =>
        {
            // The kernel name is precisely the row-wise matrix product. The causal attention
            // kernel reports itself under another name and does not get in here.
            if (progress.KernelName == "SimdOps.MatVecRow")
                headWork.Add(progress.CompletedWork);
        }))
        {
            selectedGraph = PolicyGraph(trainer, fixture.Policy, batch, chosen: true);
        }

        // There are 3 input positions: the side's own length of 4 minus one token of the shifted profile.
        var forwardRows = GraphForwardRowCount(selectedGraph);
        Assert.Equal(material.ChosenLength - 1, forwardRows);

        // There are 2 prediction rows, exactly the scored rows, and this is strictly fewer
        // than the number of input positions, that is, the saving is not zero.
        var selectedLogits = GraphLogits(selectedGraph);
        Assert.Equal(expectedChosenRows.Length, selectedLogits.Shape.Dimensions[1]);
        Assert.True(expectedChosenRows.Length < forwardRows,
            "оцениваемых строк должно быть строго меньше, иначе сравнение пустое");
        // The row map travelled together with the graph: the backward pass reads the same rows.
        Assert.Equal<int[]>(expectedChosenRows, GraphOutputRowIndices(selectedGraph)!);

        // The proof of narrowness by the actual work of the kernel. The row-wise matrix
        // product reports the number of computed cells; no report can
        // exceed the work of the narrow projection, and the largest one equals it exactly. This is what
        // distinguishes "the rows were chosen BEFORE the head" from "everything was computed and trimmed".
        var narrowWork = (long)expectedChosenRows.Length * Config.VocabSize;
        var wideWork = (long)forwardRows * Config.VocabSize;
        Assert.NotEmpty(headWork);
        Assert.All(headWork, work => Assert.True(work <= narrowWork,
            $"ядро сообщило о работе {work}, что больше узкой проекции {narrowWork}"));
        Assert.Equal(narrowWork, headWork.Max());
        Assert.True(narrowWork < wideWork, "узкая работа должна быть меньше полной");

        BackwardLogProbs(selectedGraph, Upstream);
        var selectedGradients = Gradients(fixture.Policy);
        // The backward pass really brought something: otherwise a comparison of zeros with
        // zeros would pass with any error.
        Assert.Contains(selectedGradients, gradient => gradient is not null && gradient.Any(value => value != 0f));

        // ---- Arm "as it was": the full projection by the same preserved code ----
        // The graph is assembled from the former five positional values, without a row map,
        // so the backward pass goes by the former, unchanged branch.
        fixture.Policy.ZeroGrad();
        var prefix = Prefix(batch.ChosenIds, forwardRows);
        var fullLogits = fixture.Policy.Forward(prefix, training: true);
        Assert.Equal(forwardRows, fullLogits.Shape.Dimensions[1]);
        var fullScore = SideScore(fullLogits, batch.ChosenIds, batch.ChosenResponseMask!,
            sumTargets: true, shiftedInput: true, usefulLength: material.ChosenLength);
        var fullGraph = FullGraph(fullLogits, batch.ChosenIds, batch.ChosenResponseMask!,
            fullScore, material.ChosenLength);
        BackwardLogProbs(fullGraph, Upstream);
        var fullGradients = Gradients(fixture.Policy);

        // ---- Comparison ----
        // The numbers of the rows are independent, and the accumulation order inside a row does not depend on how
        // many there are, so an exact match is expected, not a match within a tolerance.
        var selectedScore = GraphLogProbability(selectedGraph);
        Assert.Equal(fullScore, selectedScore);
        Assert.Equal(fullGradients.Count, selectedGradients.Count);
        for (var index = 0; index < fullGradients.Count; index++)
            Assert.Equal(fullGradients[index], selectedGradients[index]);

        // And an independent reference: the sum of the log probabilities over the answer targets,
        // computed here in double precision from the full rows of the projection. The tolerance
        // of the card is 0.0002.
        var independent = IndependentResponseSum(fullLogits, batch.ChosenIds, material);
        Assert.Equal(independent, selectedScore, Tolerance);
        // And a negative control of the reference: losing the last target would give a number
        // that diverges noticeably more than the tolerance.
        var withoutLastTarget = IndependentResponseSum(fullLogits, batch.ChosenIds, material, dropLastTarget: true);
        Assert.True(Math.Abs(withoutLastTarget - selectedScore) > 100 * Tolerance,
            "эталон без последней цели обязан расходиться сильнее допуска");

        output.WriteLine(
            $"пара: запрос {material.PromptLength}, выбранная сторона {material.ChosenLength}, " +
            $"отклонённая {material.RejectedLength}; позиций входа {forwardRows}; " +
            $"оцениваемых строк {expectedChosenRows.Length} ({string.Join(",", expectedChosenRows)}).");
        output.WriteLine(
            $"работа выходной проекции: узкая {narrowWork}, полная была бы {wideWork}, " +
            $"наибольшее сообщение ядра {headWork.Max()}, сообщений {headWork.Count}.");
        output.WriteLine(
            $"оценка: сокращённая {selectedScore:R}, прежний полный путь {fullScore:R}, " +
            $"независимый эталон {independent:R}, эталон без последней цели {withoutLastTarget:R}.");
        output.WriteLine(
            $"градиенты: сверено {fullGradients.Count} параметров, " +
            $"ненулевых у сокращённого пути {selectedGradients.Count(g => g is not null && g.Any(v => v != 0f))}.");
        output.WriteLine(
            "цена: записанное в карточке время обучения +12,83% принято владельцем " +
            "22 ноября 2026 и воротами не является; здесь не перемеривалось.");
    }

    [Fact]
    public void SelectedProjection_MatchesFullValuesAndBothGradientsOnIndependentNumbers()
    {
        // The numbers are set by the card (§6) and checked by a separate derivation: choosing rows
        // before the linear layer changes neither the value nor either of the two gradients.
        var x = new Tensor(new float[] { 1, 2, 3, 4, 5, 6, 7, 8 }, new TensorShape(1, 4, 2), requiresGrad: true);
        var head = new Linear(2, 3, useBias: false);
        // The matrix is stored as [output, input]: rows [1,0], [0,1], [1,-1].
        Array.Copy(new float[] { 1, 0, 0, 1, 1, -1 }, head.Weight.Value.Data, 6);
        int[] rows = [1, 3];
        float[] upstream = [1, 2, 3, -1, 4, 2];

        // Arm "as it was": the full projection, the gradient comes only into the chosen
        // rows, the way the score used to write it; the other rows received zeros.
        var fullOutput = head.Forward(x);
        var fullSeed = new float[fullOutput.Shape.TotalElements];
        for (var position = 0; position < rows.Length; position++)
            Array.Copy(upstream, position * 3, fullSeed, rows[position] * 3, 3);
        fullOutput.Backward(new Tensor(fullSeed, fullOutput.Shape));
        var inputGradientFull = x.Grad!.Data.ToArray();
        var weightGradientFull = head.Weight.Grad!.Data.ToArray();

        // Arm "as it is now": first the choice of rows, then the same linear layer.
        x.ZeroGrad();
        head.Weight.ZeroGrad();
        var selected = TensorOps.SelectTimeRowsForHead(x, rows);
        Assert.Equal<int[]>([1, 2, 2], selected.Shape.Dimensions);
        var selectedOutput = head.Forward(selected);
        Assert.Equal<int[]>([1, 2, 3], selectedOutput.Shape.Dimensions);
        // Independent expected values: [[3,4,-1],[7,8,-1]].
        Assert.Equal<float[]>([3, 4, -1, 7, 8, -1], selectedOutput.Data);
        selectedOutput.Backward(new Tensor(upstream, selectedOutput.Shape));

        // The independent expected gradient with respect to the input: [[4,-1],[1,2]] for the chosen rows,
        // zeros for the rest.
        Assert.Equal<float[]>([0, 0, 4, -1, 0, 0, 1, 2], x.Grad!.Data);
        // The independent expected gradient with respect to the matrix: [[-4,-4],[34,40],[23,28]].
        Assert.Equal<float[]>([-4, -4, 34, 40, 23, 28], head.Weight.Grad!.Data);
        // And the same as the former full path gave.
        Assert.Equal(inputGradientFull, x.Grad!.Data);
        Assert.Equal(weightGradientFull, head.Weight.Grad!.Data);
        // The values of the chosen rows match the rows of the full projection.
        for (var position = 0; position < rows.Length; position++)
            for (var column = 0; column < 3; column++)
                Assert.Equal(fullOutput.Data[rows[position] * 3 + column],
                    selectedOutput.Data[position * 3 + column]);

        // A second backward pass without zeroing accumulates, as with all
        // the other operations of this file.
        var again = TensorOps.SelectTimeRowsForHead(x, rows);
        again.Backward(new Tensor(new float[] { 1, 1, 1, 1 }, again.Shape));
        Assert.Equal<float[]>([0, 0, 5, 0, 0, 0, 2, 3], x.Grad!.Data);

        output.WriteLine(
            "значения и оба градиента совпали с независимо заданными числами карточки " +
            "и с прежним полным путём; неоцениваемые строки получили ноль.");
    }

    // An independent reference: the sum of the log probabilities of the answer targets, in double
    // precision, from the ready full rows of the projection. The row of the target with number p is p−1.
    private static float IndependentResponseSum(Tensor logits, Tensor ids, DpoExactPairMaterial material,
        bool dropLastTarget = false)
    {
        var vocab = logits.Shape.Dimensions[2];
        var last = dropLastTarget ? material.ChosenLength - 1 : material.ChosenLength;
        double sum = 0;
        for (var position = material.PromptLength; position < last; position++)
        {
            var row = position - 1;
            var maximum = double.NegativeInfinity;
            for (var column = 0; column < vocab; column++)
                maximum = Math.Max(maximum, logits.Data[row * vocab + column]);
            double denominator = 0;
            for (var column = 0; column < vocab; column++)
                denominator += Math.Exp(logits.Data[row * vocab + column] - maximum);
            sum += logits.Data[row * vocab + (int)ids.Data[position]] - maximum - Math.Log(denominator);
        }

        return (float)sum;
    }

    // The upstream multiplier of the backward pass. Any non-zero value will do: both
    // arms receive one and the same value, and it is their gradients that are compared.
    private const float Upstream = -0.37f;

    // The card's tolerance for the comparison with the independent reference.
    private const double Tolerance = 0.0002;

    private static List<float[]?> Gradients(LlmModel model)
        => model.Parameters().Select(parameter => parameter.Grad?.Data.ToArray()).ToList();

    private static Tensor Prefix(Tensor ids, int length)
    {
        var tokens = new float[length];
        Array.Copy(ids.Data, tokens, length);
        return new Tensor(tokens, new TensorShape(1, length));
    }

    private static readonly MethodInfo ProductForwardPolicyBatchLogProbs =
        typeof(DpoTrainer).GetMethod("ForwardPolicyBatchLogProbs", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new MissingMethodException("DPO_SCORED_ROW_HEAD_FORWARD_MISSING");

    private static readonly MethodInfo ProductBackwardLogProbs =
        typeof(DpoTrainer).GetMethod("BackwardLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SCORED_ROW_HEAD_BACKWARD_MISSING");

    private static readonly MethodInfo ProductScoreSideLogProbs =
        typeof(DpoTrainer).GetMethod("ScoreSideLogProbs", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SCORED_ROW_HEAD_SIDE_SCORE_MISSING");

    private static readonly MethodInfo ProductBuildScoredRowMap =
        typeof(DpoTrainer).GetMethod("BuildScoredRowMap", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException("DPO_SCORED_ROW_HEAD_MAP_MISSING");

    private static readonly Type GraphType =
        typeof(DpoTrainer).GetNestedType("PolicyLogProbGraph", BindingFlags.NonPublic)
        ?? throw new MissingMethodException("DPO_SCORED_ROW_HEAD_GRAPH_MISSING");

    private static int[] ScoredRowMap(Tensor mask, int usefulLength)
        => Unwrap<int[]>(() => ProductBuildScoredRowMap.Invoke(null, [mask, usefulLength]));

    private static float SideScore(Tensor logits, Tensor ids, Tensor mask, bool sumTargets, bool shiftedInput,
        int usefulLength)
        => Unwrap<float>(() => ProductScoreSideLogProbs.Invoke(null,
            [logits, ids, mask, sumTargets, shiftedInput, usefulLength]));

    private static object PolicyGraph(DpoTrainer trainer, LlmModel model, DpoBatch batch, bool chosen)
        => Unwrap<object>(() => ProductForwardPolicyBatchLogProbs.Invoke(trainer, [model, batch, chosen]))!;

    private static void BackwardLogProbs(object graph, float upstream)
        => Unwrap<object?>(() => ProductBackwardLogProbs.Invoke(null, [graph, upstream]));

    // The former full graph: exactly five positional values, without a row map, plus
    // the two former fields. This is exactly how the preserved full path assembles it.
    private static object FullGraph(Tensor logits, Tensor ids, Tensor mask, float score, int usefulLength)
    {
        var graph = Activator.CreateInstance(GraphType, [logits, ids, mask, score, true])!;
        GraphType.GetProperty("ShiftedInput", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(graph, true);
        GraphType.GetProperty("UsefulLength", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(graph, usefulLength);
        Assert.Null(GraphOutputRowIndices(graph));
        return graph;
    }

    private static Tensor GraphLogits(object graph) => (Tensor)GraphType.GetProperty("Logits")!.GetValue(graph)!;

    private static float GraphLogProbability(object graph)
        => (float)GraphType.GetProperty("LogProbability")!.GetValue(graph)!;

    private static int[]? GraphOutputRowIndices(object graph)
        => (int[]?)GraphType.GetProperty("OutputRowIndices")!.GetValue(graph);

    private static int GraphForwardRowCount(object graph)
        => (int)GraphType.GetProperty("ForwardRowCount", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(graph)!;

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
                "scored-row-head").Admission);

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
        // Dropout is zero: the shortening concerns the output projection after
        // the full pass, and it spends no random numbers.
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
