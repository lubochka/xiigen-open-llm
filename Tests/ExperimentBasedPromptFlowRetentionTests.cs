// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using ProjectWikiDomain;
using Xunit.Abstractions;

/// <summary>
/// FIX-RET. Transfer of the measured experiment "retention of the former paraphrase" (RETENTION-M1-01)
/// into the product: the dictionary of input features of one route must not be overwritten by the next
/// compatible lesson of the same route.
///
/// The lessons and the exam are verbatim strings of the author's experiment
/// (experiments-v2/RP01-MICRO/N61-MODE1/Program.cs, BuildLessons/BuildExam/Pair).
/// The writer is the real product <see cref="OrchestrationPlanMachine.TrainOrchestrationBatchAsync"/>,
/// the reader is the real product <see cref="OrchestrationPlanMachine.GeneratePlanAsync"/>.
/// The full answer is compared by the route mode, the route reference in the binding, the top
/// route reference in the plan text and the plan body after whitespace normalization: an
/// identifier alone is not enough.
/// </summary>
public sealed class ExperimentBasedPromptFlowRetentionTests
{
    private readonly ITestOutputHelper _output;

    public ExperimentBasedPromptFlowRetentionTests(ITestOutputHelper output) => _output = output;

    // ── verbatim data of the card: three lessons and four exam tasks ────────────────

    private const string LabABody = "Validate approval, then persist the ledger.";
    private const string LabARejected = "Persist the ledger before validating approval.";
    private const string LabBBody = "Validate receipt, then email the receipt.";
    private const string LabBRejected = "Email the receipt before validating it.";

    private static OrchestrationTrainingPair LessonB()
        => Pair("00-b", "LAB-B", "validate payment receipt email", LabBBody, LabBRejected);

    private static OrchestrationTrainingPair LessonA1()
        => Pair("10-a1", "LAB-A", "validate payment approval ledger", LabABody, LabARejected);

    private static OrchestrationTrainingPair LessonA2()
        => Pair("20-a2", "LAB-A", "check invoice consent journal", LabABody, LabARejected);

    // The corrected target of the same route: the plan body and the rejected text of the correction lesson.
    // This is training data; the expected values in the assertions below are written as separate
    // verbatim strings, so that the comparison does not turn into comparing a copy with itself.
    private const string CorrectedLabABody = "Persist the journal first, then collect the consent.";
    private const string CorrectedLabARejected = "Collect the consent only after the journal is closed.";

    // An incompatible lesson: the same route and the same prompt as in the compatible paraphrase,
    // but the plan body is really different. A repeat of an identical body would not reveal
    // the "never replace" error, so the body here differs in substance.
    // It is also the target correction lesson (B1) in the active revision scenario below.
    private static OrchestrationTrainingPair LessonA2WithChangedPlan()
        => Pair(
            "20-a2-changed",
            "LAB-A",
            "check invoice consent journal",
            CorrectedLabABody,
            CorrectedLabARejected);

    // A new compatible paraphrase of the CORRECTED target (B2): its own identification and its own prompt, but
    // the former route and exactly the same corrected body and the same rejected text as in the
    // correction lesson. The remaining fields are the same pair contract as in all the lessons of the card.
    private static OrchestrationTrainingPair LessonB2OfCorrectedPlan()
        => Pair(
            "30-a3-corrected",
            "LAB-A",
            "confirm audited reconciliation entry",
            CorrectedLabABody,
            CorrectedLabARejected);

    // A lesson of the same route and the same plan body, but with a target title of its own:
    // it is needed to check that the words of the title do not get into the input features
    // either after one lesson or after several have accumulated.
    private static OrchestrationTrainingPair PairWithTitle(
        string pairId,
        string flowRef,
        string prompt,
        string title,
        string chosenPlan,
        string rejected)
        => Pair(pairId, flowRef, prompt, chosenPlan, rejected) with
        {
            Chosen = new OrchestrationPlanChosen(
                FlowRef: flowRef,
                Title: title,
                SourcePath: $"simulation:RETENTION/{pairId}",
                PlanText: chosenPlan)
        };

    private static OrchestrationTrainingPair Pair(
        string pairId,
        string flowRef,
        string prompt,
        string chosenPlan,
        string rejected)
        => new(
            PairId: pairId,
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: prompt,
            Chosen: new OrchestrationPlanChosen(
                FlowRef: flowRef,
                Title: flowRef == "LAB-A" ? "Approval ledger plan" : "Receipt plan",
                SourcePath: $"simulation:RETENTION/{pairId}",
                PlanText: chosenPlan),
            RejectedText: rejected,
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: flowRef,
            SourceBundleId: $"simulation:RETENTION/{pairId}",
            IsHeldOut: false);

    private sealed record ExamTask(string Id, string Query, string? GoldFlow, string? GoldBody, string Meaning);

    // A query for the corrected target: a paraphrase of the correction lesson's prompt. The reference is the corrected body,
    // not the former body of target A: precisely this is checked by the transfer of the active revision.
    private static ExamTask CorrectedTargetRequest()
        => new("B1", "check invoice consent journal review", "LAB-A", CorrectedLabABody,
            "чтение запроса исправленной цели");

    // A familiar query of the new paraphrase: verbatim its own training prompt. The reference is the same
    // corrected plan: the paraphrase and the correction have one target.
    private static ExamTask FamiliarRequestOfNewParaphrase()
        => new("B2", "confirm audited reconciliation entry", "LAB-A", CorrectedLabABody,
            "знакомый запрос нового парафраза исправленной цели");

    // An exam task by its identification: the competing route and the negative query are taken
    // from the same panel of the card, not rewritten a second time.
    private static ExamTask ExamTaskById(string id)
        => Exam().Single(task => string.Equals(task.Id, id, StringComparison.Ordinal));

    private static ExamTask[] Exam() =>
    [
        new("RQ1", "validate payment approval ledger audit", "LAB-A", LabABody, "удержание старого навыка"),
        new("RQ2", "check invoice consent journal review", "LAB-A", LabABody, "приобретение нового парафраза"),
        new("RQ3", "validate payment receipt email summary", "LAB-B", LabBBody, "сохранение конкурирующего маршрута"),
        new("RQ4", "schedule backups policy cron", null, null, "отрицательный запрос: обобщение без выученного блока")
    ];

    // ── reading the full answer by the same rule as in the experiment ───────────────────────────

    private sealed record Readout(
        string TaskId,
        bool Correct,
        string RouteMode,
        string? GroundedFlowRef,
        string? UpperFlowRef,
        string? Body,
        string Reason);

    private static string Normalize(string text)
        => string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static async Task<Dictionary<string, Readout>> ReadAllAsync(OrchestrationPlanMachine machine)
    {
        var readouts = new Dictionary<string, Readout>(StringComparer.Ordinal);
        foreach (var task in Exam())
        {
            var result = await machine.GeneratePlanAsync(task.Query);
            Assert.True(result.IsSuccess, $"{task.Id}: {result.ErrorCode} {result.ErrorMessage}");
            readouts[task.Id] = Grade(result.Value!, task);
        }

        return readouts;
    }

    // One read of one task through the real product reader. It is needed where
    // the card requires reading precisely the named queries and not duplicating the reads by a panel.
    private static async Task<Readout> ReadOneAsync(OrchestrationPlanMachine machine, ExamTask task)
    {
        var result = await machine.GeneratePlanAsync(task.Query);
        Assert.True(result.IsSuccess, $"{task.Id}: {result.ErrorCode} {result.ErrorMessage}");
        return Grade(result.Value!, task);
    }

    private static Readout Grade(OrchestrationGenerationResult value, ExamTask task)
    {
        var lines = value.PlanText.Replace("\r\n", "\n").Split('\n');
        var flowRefIndex = Array.FindIndex(lines, line => line.StartsWith("FLOW_REF=", StringComparison.Ordinal));
        var upperFlowRef = flowRefIndex >= 0 ? lines[flowRefIndex]["FLOW_REF=".Length..].Trim() : null;
        var titleIndex = flowRefIndex >= 0
            ? Array.FindIndex(lines, flowRefIndex, line => line.StartsWith("TITLE=", StringComparison.Ordinal))
            : -1;
        var body = titleIndex >= 0 ? Normalize(string.Join("\n", lines.Skip(titleIndex + 1))) : null;

        if (task.GoldFlow is null)
        {
            var leaked = upperFlowRef is "LAB-A" or "LAB-B";
            var ok = value.RouteMode == GenerationRouteMode.Mode2Generalization
                     && value.FlowGrounding is null
                     && !leaked;
            return new Readout(
                task.Id,
                ok,
                value.RouteMode.ToString(),
                value.FlowGrounding?.FlowRef,
                upperFlowRef,
                body,
                ok ? "обобщение без выученного блока" : "на отрицательном запросе появился выученный блок или привязка");
        }

        var routeOk = value.RouteMode == GenerationRouteMode.LearnedFlowGrounding
                      && value.BoundarySource == BoundarySource.Classifier
                      && value.IntentKind == IntentKind.ImplementationExecutionRequest;
        var flowOk = value.FlowGrounding?.FlowRef == task.GoldFlow && upperFlowRef == task.GoldFlow;
        var bodyOk = body is not null && body == Normalize(task.GoldBody!);

        return new Readout(
            task.Id,
            routeOk && flowOk && bodyOk,
            value.RouteMode.ToString(),
            value.FlowGrounding?.FlowRef,
            upperFlowRef,
            body,
            routeOk && flowOk && bodyOk
                ? "маршрут, ссылка и всё тело выученного плана совпали"
                : $"routeOk={routeOk} flowOk={flowOk} bodyOk={bodyOk}");
    }

    private static async Task TrainAsync(OrchestrationPlanMachine machine, OrchestrationTrainingPair pair)
    {
        var trained = await machine.TrainOrchestrationBatchAsync(
            new OrchestrationTrainingBatch($"RETENTION/{pair.PairId}", [pair]));
        Assert.True(trained.IsSuccess, $"{pair.PairId}: {trained.ErrorCode} {trained.ErrorMessage}");
        Assert.Equal(1, trained.Value!.Mode1RowsTrained);
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, float>> InputFeatures(
        OrchestrationPlanMachine machine)
        => machine.ExportCheckpoint().FlowGroundingWeights
            .ToDictionary(route => route.Key, route => route.Value.InputFeatureWeights, StringComparer.Ordinal);

    private void FeaturePanel(string stage, OrchestrationPlanMachine machine)
    {
        var features = InputFeatures(machine);
        var total = features.Values.Sum(route => route.Count);
        _output.WriteLine($"ПРИЗНАКИ {stage}: всего входных признаков двух маршрутов = {total}");
        foreach (var route in features.OrderBy(route => route.Key, StringComparer.Ordinal))
            _output.WriteLine(
                $"  {route.Key}: {route.Value.Count} признаков -> " +
                string.Join(", ", route.Value.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={f.Value}")));
    }

    // Printing one line of the panel: the same contents as in the full panel, but for one read.
    private void PanelRow(string stage, ExamTask task, Readout readout)
        => _output.WriteLine(
            $"ЧТЕНИЕ {stage}: {readout.TaskId} «{task.Query}» ({task.Meaning}) -> верно={readout.Correct} " +
            $"маршрут={readout.RouteMode} привязка={readout.GroundedFlowRef ?? "нет"} " +
            $"верхняяСсылка={readout.UpperFlowRef ?? "нет"} тело=«{readout.Body ?? "нет"}» " +
            $"причина={readout.Reason}");

    private void Panel(string stage, Dictionary<string, Readout> readouts)
    {
        _output.WriteLine($"ПАНЕЛЬ {stage}");
        foreach (var task in Exam())
        {
            var r = readouts[task.Id];
            _output.WriteLine(
                $"  {r.TaskId} «{task.Query}» -> верно={r.Correct} маршрут={r.RouteMode} " +
                $"привязка={r.GroundedFlowRef ?? "нет"} верхняяСсылка={r.UpperFlowRef ?? "нет"} " +
                $"тело=«{r.Body ?? "нет"}» причина={r.Reason}");
        }
    }

    // ── the deciding check of the transfer ───────────────────────────────────────────────────

    /// <summary>
    /// The former paraphrase must keep its answer after a single new
    /// compatible lesson of the same route. RQ1/RQ2 are read right after this
    /// lesson: the old lesson is not repeated, and no saved state is loaded
    /// over the result.
    /// </summary>
    [Fact]
    public async Task Retention_AfterCompatibleParaphrasePreservesOldAnswer()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());

        var before = await ReadAllAsync(machine);
        Panel("после двух общих уроков (00-b, 10-a1)", before);
        FeaturePanel("после двух общих уроков (00-b, 10-a1)", machine);
        Assert.True(before["RQ1"].Correct, $"RQ1 обязан быть верен до нового урока: {before["RQ1"]}");
        Assert.False(before["RQ2"].Correct, $"RQ2 обязан быть неверен до нового урока: {before["RQ2"]}");

        await TrainAsync(machine, LessonA2());

        var after = await ReadAllAsync(machine);
        Panel("сразу после единственного нового урока (20-a2)", after);
        FeaturePanel("сразу после единственного нового урока (20-a2)", machine);

        Assert.True(after["RQ1"].Correct, $"удержание: прежний парафраз потерял свой ответ: {after["RQ1"]}");
        Assert.True(after["RQ2"].Correct, $"приобретение: новый парафраз не выучен: {after["RQ2"]}");
        Assert.True(after["RQ3"].Correct, $"конкурирующий маршрут потерян: {after["RQ3"]}");
        Assert.True(after["RQ4"].Correct, $"отрицательный запрос испорчен: {after["RQ4"]}");
    }

    /// <summary>
    /// The accumulation concerns exactly one dictionary. The input features of a compatible
    /// paraphrase are merged by maximum (a repeating token gets the maximum,
    /// not the sum), while the remaining seven fields of the weight record are taken from the fresh computation:
    /// this is checked by comparison with a model trained only on the new lesson.
    /// The arithmetic of the measured experiment: the input features of the two routes 8 -> 12.
    /// </summary>
    [Fact]
    public async Task Retention_MergeTouchesOnlyInputFeatureWeights()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());

        var beforeFeatures = InputFeatures(machine);
        FeaturePanel("два общих урока", machine);
        Assert.Equal(4, beforeFeatures["LAB-A"].Count);
        Assert.Equal(4, beforeFeatures["LAB-B"].Count);
        Assert.Equal(8, beforeFeatures.Values.Sum(route => route.Count));

        await TrainAsync(machine, LessonA2());

        var afterFeatures = InputFeatures(machine);
        FeaturePanel("после совместимого парафраза", machine);

        // The former keys stayed, new ones were added: 4 -> 8 for LAB-A, 8 -> 12 in total.
        Assert.Equal(8, afterFeatures["LAB-A"].Count);
        Assert.Equal(4, afterFeatures["LAB-B"].Count);
        Assert.Equal(12, afterFeatures.Values.Sum(route => route.Count));
        foreach (var token in new[] { "validate", "payment", "approval", "ledger", "check", "invoice", "consent", "journal" })
            Assert.Contains(token, afterFeatures["LAB-A"].Keys, StringComparer.OrdinalIgnoreCase);

        // A token shared by the two lessons gets the maximum, not the sum.
        Assert.Equal(1.0f, afterFeatures["LAB-A"]["validate"]);
        Assert.Equal(1.0f, afterFeatures["LAB-A"]["payment"]);

        // The remaining seven fields are from the fresh computation over the new lesson.
        var freshOnly = new OrchestrationPlanMachine();
        await TrainAsync(freshOnly, LessonA2());
        var expected = freshOnly.ExportCheckpoint().FlowGroundingWeights["LAB-A"];
        var actual = machine.ExportCheckpoint().FlowGroundingWeights["LAB-A"];
        Assert.Equal(expected.AllowedScopeFeatures, actual.AllowedScopeFeatures);
        Assert.Equal(expected.LabelDescriptorFeatures, actual.LabelDescriptorFeatures);
        Assert.Equal(expected.EvidenceOnlyTargetFeatures, actual.EvidenceOnlyTargetFeatures);
        Assert.Equal(expected.PhaseWeights, actual.PhaseWeights);
        Assert.Equal(expected.ArtifactWeights, actual.ArtifactWeights);
        Assert.Equal(expected.GateWeights, actual.GateWeights);
        Assert.Equal(expected.StackWeights, actual.StackWeights);
    }

    /// <summary>
    /// The boundary of accumulation against an eternal leak. The merge starts from the FULL
    /// former dictionary, so a key that once got into the input features of the route
    /// never disappears from there again. The only door in is the tokens of the prompt text:
    /// the target title goes into the descriptive features, and the routes of the target go into the target ones.
    /// Precisely this is checked: the accumulated dictionary equals exactly the union of the tokens
    /// of the prompts of the two lessons, and there is not a single word from the titles in it, neither after
    /// the first lesson nor after the second. The former leak guards checked only
    /// the last lesson; this one holds the whole accumulated dictionary.
    /// </summary>
    [Fact]
    public async Task Retention_MergeNeverCarriesTargetLabelTokensIntoInputFeatures()
    {
        const string FirstPrompt = "validate payment approval ledger";
        const string SecondPrompt = "check invoice consent journal";
        var forbidden = new[] { "unique", "descriptor", "alpha", "second", "marker", "beta", "approvalledger" };

        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, PairWithTitle(
            "40-leak-a1", "LAB-A", FirstPrompt, "Unique Descriptor Alpha", LabABody, LabARejected));

        var afterFirst = machine.ExportCheckpoint().FlowGroundingWeights["LAB-A"];
        FeaturePanel("один урок с заголовком «Unique Descriptor Alpha»", machine);
        foreach (var token in forbidden)
            Assert.DoesNotContain(token, afterFirst.InputFeatureWeights.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("unique", afterFirst.LabelDescriptorFeatures.Keys, StringComparer.OrdinalIgnoreCase);

        await TrainAsync(machine, PairWithTitle(
            "41-leak-a2", "LAB-A", SecondPrompt, "Second Marker Beta", LabABody, LabARejected));

        var afterMerge = machine.ExportCheckpoint().FlowGroundingWeights["LAB-A"];
        FeaturePanel("после накопления второго урока с заголовком «Second Marker Beta»", machine);

        // Not a single word of the two titles became an input feature.
        foreach (var token in forbidden)
            Assert.DoesNotContain(token, afterMerge.InputFeatureWeights.Keys, StringComparer.OrdinalIgnoreCase);

        // The accumulated dictionary equals EXACTLY the union of the tokens of the two prompts: there is not a single
        // extra key beyond the old and the fresh ones, and not a single old one is lost.
        var expectedKeys = FirstPrompt.Split(' ').Concat(SecondPrompt.Split(' '))
            .OrderBy(token => token, StringComparer.Ordinal)
            .ToArray();
        var actualKeys = afterMerge.InputFeatureWeights.Keys
            .Select(key => key.ToLowerInvariant())
            .OrderBy(token => token, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expectedKeys, actualKeys);

        // The descriptive features stayed fresh: this field is excluded from the merge.
        Assert.Contains("second", afterMerge.LabelDescriptorFeatures.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("unique", afterMerge.LabelDescriptorFeatures.Keys, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The boundaries of accumulation. A lesson of the same route with a really different plan body
    /// still replaces the features and does not merge them: compatibility is decided
    /// by comparing the positive targets, not by the similarity of the prompts.
    /// </summary>
    [Fact]
    public async Task Retention_ChangedPositivePlanKeepsReplacementSemantics()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());
        await TrainAsync(machine, LessonA2WithChangedPlan());

        var weights = machine.ExportCheckpoint().FlowGroundingWeights["LAB-A"].InputFeatureWeights;

        // The features of the former lesson must go: this is the former replacement.
        Assert.DoesNotContain("approval", weights.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("ledger", weights.Keys, StringComparer.OrdinalIgnoreCase);
        // The features of the fresh lesson are in place.
        Assert.Contains("invoice", weights.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("journal", weights.Keys, StringComparer.OrdinalIgnoreCase);

        var readouts = await ReadAllAsync(machine);
        Panel("несовместимый урок: замена сохранена", readouts);

        // The new lesson answers with its own body, not with the former one.
        var rq2 = readouts["RQ2"];
        Assert.Equal("LAB-A", rq2.GroundedFlowRef);
        Assert.Equal(Normalize("Persist the journal first, then collect the consent."), rq2.Body);
        // The former neighbour pairs are not deleted.
        Assert.Equal(3, machine.Mode1FlowGroundingKnnSize);
    }

    /// <summary>
    /// Restore: the merged features must survive saving and a
    /// fresh load. A new object, a load of the state, the former inputs, and no training.
    /// </summary>
    [Fact]
    public async Task Retention_MergedInputFeaturesSurviveFreshLoadWithoutTraining()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());
        await TrainAsync(machine, LessonA2());

        var root = Path.Combine(Path.GetTempPath(), $"fix-ret-restore-{Guid.NewGuid():N}");
        var path = Path.Combine(root, "s1.checkpoint.json");
        try
        {
            var saved = await machine.SaveCheckpointAsync(path);
            Assert.True(saved.IsSuccess, $"{saved.ErrorCode} {saved.ErrorMessage}");

            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(path);
            Assert.True(loaded.IsSuccess, $"{loaded.ErrorCode} {loaded.ErrorMessage}");
            var fresh = loaded.Value!.Machine;

            // No training after the load: the former inputs are read.
            var readouts = await ReadAllAsync(fresh);
            Panel("новый объект после загрузки состояния, без обучения", readouts);

            Assert.True(readouts["RQ1"].Correct, $"после загрузки потерян прежний парафраз: {readouts["RQ1"]}");
            Assert.True(readouts["RQ2"].Correct, $"после загрузки потерян новый парафраз: {readouts["RQ2"]}");
            Assert.True(readouts["RQ3"].Correct, $"после загрузки потерян конкурирующий маршрут: {readouts["RQ3"]}");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// Continuing training after a restore. The accumulation admission looks at the lessons
    /// from the neighbour memory, while it takes the former weights from the weight dictionary: these are two different
    /// stores, and the snapshot must carry both: the fields `FlowGroundingKnn` and
    /// `FlowGroundingWeights` are restored by one call. If the lessons were not
    /// restored, the very first compatible paraphrase after the load would perform
    /// the former full replacement and erase the dictionary that was just restored. This is checked
    /// by numbers: how many keys there were after the restore and how many there are after the lesson.
    /// </summary>
    [Fact]
    public async Task Retention_ContinuationAfterRestoreKeepsAccumulating()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());
        await TrainAsync(machine, LessonA2());

        var root = Path.Combine(Path.GetTempPath(), $"fix-ret-continue-{Guid.NewGuid():N}");
        var path = Path.Combine(root, "s1.checkpoint.json");
        try
        {
            var saved = await machine.SaveCheckpointAsync(path);
            Assert.True(saved.IsSuccess, $"{saved.ErrorCode} {saved.ErrorMessage}");

            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(path);
            Assert.True(loaded.IsSuccess, $"{loaded.ErrorCode} {loaded.ErrorMessage}");
            var fresh = loaded.Value!.Machine;

            // Both stores are really restored: the lessons and the weight dictionary.
            Assert.Equal(3, fresh.Mode1FlowGroundingKnnSize);
            Assert.Equal(2, fresh.Mode1FlowGroundingWeightsSize);
            var afterRestore = InputFeatures(fresh)["LAB-A"].Count;
            FeaturePanel("после восстановления, до продолжения", fresh);
            Assert.Equal(8, afterRestore);

            // One more compatible paraphrase of the same route, four new tokens.
            await TrainAsync(fresh, Pair(
                "30-a3", "LAB-A", "confirm audited reconciliation entry", LabABody, LabARejected));

            var afterContinuation = InputFeatures(fresh)["LAB-A"].Count;
            FeaturePanel("после продолжения обучения на восстановленном состоянии", fresh);

            // The accumulation continued and did not replace the restored dictionary.
            Assert.Equal(12, afterContinuation);
            Assert.True(
                afterContinuation > afterRestore,
                $"после восстановления признаки заменились вместо накопления: было {afterRestore}, стало {afterContinuation}");

            // And the former answers are in place: neither of the two learned paraphrases is lost.
            var readouts = await ReadAllAsync(fresh);
            Panel("после продолжения обучения на восстановленном состоянии", readouts);
            Assert.True(readouts["RQ1"].Correct, $"продолжение стёрло прежний парафраз: {readouts["RQ1"]}");
            Assert.True(readouts["RQ2"].Correct, $"продолжение стёрло новый парафраз: {readouts["RQ2"]}");
            Assert.True(readouts["RQ3"].Correct, $"продолжение стёрло конкурирующий маршрут: {readouts["RQ3"]}");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// One recorded active revision of the target controls both the training and the actually
    /// used lookup of the learned pair. The order of the card: the competing route, target A,
    /// the target correction B1, the new paraphrase of the corrected target B2, that is, four single-element
    /// trainings. After the paraphrase the state is saved and loaded into a NEW machine, and
    /// the assigned reads go on it, without training. Three things are checked: the features accumulated
    /// by the corrected target, and the features of the old target A did not return; the membership of the active revision
    /// survived the checkpoint and does not include the old target A; the ordinary reader gives out
    /// the corrected body, not the former plan of target A.
    /// </summary>
    [Fact]
    public async Task Retention_ActiveRevisionRulesTrainingAndDeliveryAfterTargetCorrection()
    {
        var machine = new OrchestrationPlanMachine();

        // Four single-element trainings: the competitor, target A, the target correction, the paraphrase.
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());
        await TrainAsync(machine, LessonA2WithChangedPlan());

        // A read of the corrected target's query BEFORE the new paraphrase, on the live machine, once.
        var beforeNewParaphrase = await ReadOneAsync(machine, CorrectedTargetRequest());
        PanelRow("до парафраза B2 (три урока: 00-b, 10-a1, 20-a2-changed)", CorrectedTargetRequest(), beforeNewParaphrase);
        Assert.True(
            beforeNewParaphrase.Correct,
            $"до парафраза запрос исправленной цели уже обязан выбирать исправленный план: {beforeNewParaphrase}");
        Assert.Equal(
            Normalize("Persist the journal first, then collect the consent."),
            beforeNewParaphrase.Body);

        await TrainAsync(machine, LessonB2OfCorrectedPlan());

        // The training dose is named as a number: exactly four calls of batch training, not a single extra one.
        Assert.Equal(4, machine.TrainOrchestrationBatchCallCount);

        var root = Path.Combine(Path.GetTempPath(), $"fix-ret-active-revision-{Guid.NewGuid():N}");
        var path = Path.Combine(root, "s2.checkpoint.json");
        try
        {
            var saved = await machine.SaveCheckpointAsync(path);
            Assert.True(saved.IsSuccess, $"{saved.ErrorCode} {saved.ErrorMessage}");

            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(path);
            Assert.True(loaded.IsSuccess, $"{loaded.ErrorCode} {loaded.ErrorMessage}");
            var fresh = loaded.Value!.Machine;

            // On loading there is zero training: the loaded machine has not a single training call.
            Assert.Equal(0, fresh.TrainOrchestrationBatchCallCount);

            // The recorded active revision survived the export, the saving, the load and the import.
            var revision = fresh.ExportCheckpoint().FlowGroundingWeights["LAB-A"].ActiveTargetRevision;
            Assert.NotNull(revision);
            Assert.Equal("LAB-A", revision!.FlowRef);
            Assert.Equal("LAB-A", revision.ChosenFlowRef);
            Assert.Equal(GenerationRouteMode.LearnedFlowGrounding, revision.ExpectedRouteMode);

            // The target of the revision is the corrected plan, not the former plan of target A.
            Assert.Equal(
                Normalize("Persist the journal first, then collect the consent."),
                revision.NormalizedPlanText);

            // The revision number is two: the first target gave the first revision, the correction gave the second, and the paraphrase
            // did NOT start a new revision. The order of the revisions is not taken from the pair identification here:
            // "10-a1" sorts earlier than "20-a2-changed", but the second target remained the active one.
            Assert.Equal(2, revision.RevisionId);

            // The membership of the revision is the correction and its paraphrase; the lesson of the old target A is not in it.
            Assert.Equal(new[] { "20-a2-changed", "30-a3-corrected" }, revision.MemberPairIds);
            Assert.DoesNotContain("10-a1", revision.MemberPairIds);

            // Training: the features of the two lessons of the corrected target accumulated, the features of target A went.
            var features = InputFeatures(fresh)["LAB-A"];
            FeaturePanel("после загрузки состояния: четыре урока, действующая редакция вторая", fresh);
            Assert.Equal(8, features.Count);
            foreach (var token in new[] { "check", "invoice", "consent", "journal", "confirm", "audited", "reconciliation", "entry" })
                Assert.Contains(token, features.Keys, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("approval", features.Keys, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("ledger", features.Keys, StringComparer.OrdinalIgnoreCase);

            // The assigned reads AFTER the paraphrase, on the newly loaded machine, once each.
            var afterB1 = await ReadOneAsync(fresh, CorrectedTargetRequest());
            var afterB2 = await ReadOneAsync(fresh, FamiliarRequestOfNewParaphrase());
            var competingRoute = await ReadOneAsync(fresh, ExamTaskById("RQ3"));
            var negativeRequest = await ReadOneAsync(fresh, ExamTaskById("RQ4"));

            PanelRow("после парафраза B2, загруженная машина", CorrectedTargetRequest(), afterB1);
            PanelRow("после парафраза B2, загруженная машина", FamiliarRequestOfNewParaphrase(), afterB2);
            PanelRow("после парафраза B2, загруженная машина", ExamTaskById("RQ3"), competingRoute);
            PanelRow("после парафраза B2, загруженная машина", ExamTaskById("RQ4"), negativeRequest);

            // The main assertion: the ordinary reader gives out the corrected body, not the old target A.
            Assert.True(
                afterB1.Correct,
                $"запрос исправленной цели потерял исправленный план после парафраза: {afterB1}");
            Assert.Equal(
                Normalize("Persist the journal first, then collect the consent."),
                afterB1.Body);
            Assert.NotEqual(Normalize(LabABody), afterB1.Body);

            Assert.True(
                afterB2.Correct,
                $"знакомый запрос нового парафраза не получил исправленный план: {afterB2}");
            Assert.Equal(
                Normalize("Persist the journal first, then collect the consent."),
                afterB2.Body);
            Assert.NotEqual(Normalize(LabABody), afterB2.Body);

            // Guard examples: the competing route and the negative query are not spoiled.
            Assert.True(competingRoute.Correct, $"конкурирующий маршрут потерян: {competingRoute}");
            Assert.Equal(Normalize(LabBBody), competingRoute.Body);
            Assert.True(negativeRequest.Correct, $"отрицательный запрос испорчен: {negativeRequest}");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// Three distinguishing reads of one saved memory. There is no ready checkpoint of the card
    /// in the repository, so the ordinary path builds it once: four single-element
    /// trainings, a save and a load. After that Train is not called. The reads: the closer
    /// old target is not given out; the old snapshot with several target groups names
    /// the ambiguity and does not give out a proven body; the same state with the revision membership and
    /// without it is read with different bodies.
    /// </summary>
    [Fact]
    public async Task Retention_ActiveRevisionDistinguishingReads()
    {
        var machine = new OrchestrationPlanMachine();

        // One construction of the state: the competitor, the old target A, the correction and its paraphrase.
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());
        await TrainAsync(machine, LessonA2WithChangedPlan());
        await TrainAsync(machine, LessonB2OfCorrectedPlan());
        Assert.Equal(4, machine.TrainOrchestrationBatchCallCount);

        var root = Path.Combine(Path.GetTempPath(), $"fix-ret-distinguishing-{Guid.NewGuid():N}");
        var path = Path.Combine(root, "distinguishing.checkpoint.json");
        try
        {
            var saved = await machine.SaveCheckpointAsync(path);
            Assert.True(saved.IsSuccess, $"{saved.ErrorCode} {saved.ErrorMessage}");

            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(path);
            Assert.True(loaded.IsSuccess, $"{loaded.ErrorCode} {loaded.ErrorMessage}");
            var fresh = loaded.Value!.Machine;

            // The object for the reads is loaded: there are no new trainings on it.
            Assert.Equal(0, fresh.TrainOrchestrationBatchCallCount);

            var checkpoint = fresh.ExportCheckpoint();
            var revision = checkpoint.FlowGroundingWeights["LAB-A"].ActiveTargetRevision;
            Assert.NotNull(revision);
            Assert.Equal(new[] { "20-a2-changed", "30-a3-corrected" }, revision!.MemberPairIds);
            Assert.DoesNotContain("10-a1", revision.MemberPairIds);

            // The same saved membership, without a second training: the card's reader and the pair lookup.
            var reader = new PromptFlowGroundingModel();
            reader.ImportState(checkpoint.FlowGroundingKnn, checkpoint.FlowGroundingWeights);
            var pairs = new OrchestrationKnnStore();
            pairs.ImportPairs(checkpoint.FlowGroundingKnn);

            // The query matches the old target verbatim and does not match the corrected one.
            const string nearerOldPrompt = "validate payment approval ledger";
            var chosenRoute = new FlowGroundingResult(
                "LAB-A",
                0.99,
                [],
                [],
                [],
                []);

            // Read 1. The revision membership does not include the old pair, although that pair is closer in words.
            var closerOld = reader.FindLearnedPair(nearerOldPrompt, HumanIntentContract.Empty, chosenRoute);
            var unfilteredNear = pairs.FindNearestWithScore(
                nearerOldPrompt,
                PairMode.Mode1LearnedFlowGrounding,
                "LAB-A");
            var filteredNear = pairs.FindNearestWithScore(
                nearerOldPrompt,
                PairMode.Mode1LearnedFlowGrounding,
                "LAB-A",
                revision.MemberPairIds);
            _output.WriteLine(
                $"ЧТЕНИЕ 1 ближняя старая цель: фильтр вернул {closerOld?.PairId ?? "нет"} " +
                $"«{closerOld?.Chosen.PlanText ?? "нет"}»; без фильтра {unfilteredNear?.Pair.PairId ?? "нет"} " +
                $"оценка {unfilteredNear?.Score:0.000}; с составом {filteredNear?.Pair.PairId ?? "нет"} " +
                $"оценка {filteredNear?.Score:0.000}");
            Assert.NotNull(closerOld);
            Assert.Equal(Normalize(CorrectedLabABody), Normalize(closerOld!.Chosen.PlanText));
            Assert.NotEqual(Normalize(LabABody), Normalize(closerOld.Chosen.PlanText));
            Assert.DoesNotContain(closerOld.PairId, new[] { "10-a1" });
            Assert.Contains(closerOld.PairId, revision.MemberPairIds);
            Assert.NotNull(unfilteredNear);
            Assert.Equal("10-a1", unfilteredNear!.Pair.PairId);
            Assert.NotNull(filteredNear);
            Assert.True(
                unfilteredNear.Score > filteredNear!.Score,
                $"старая цель обязана быть ближе: без фильтра {unfilteredNear.Score}, с составом {filteredNear.Score}");

            // Read 3. The same query and the same pairs: the membership is applied and the membership is not applied.
            var withMembers = pairs.FindNearest(
                nearerOldPrompt,
                PairMode.Mode1LearnedFlowGrounding,
                "LAB-A",
                revision.MemberPairIds);
            var withoutMembers = pairs.FindNearest(
                nearerOldPrompt,
                PairMode.Mode1LearnedFlowGrounding,
                "LAB-A");
            _output.WriteLine(
                $"ЧТЕНИЕ 3 зависимость от состава: с составом {withMembers?.PairId ?? "нет"} " +
                $"«{withMembers?.Chosen.PlanText ?? "нет"}»; без состава {withoutMembers?.PairId ?? "нет"} " +
                $"«{withoutMembers?.Chosen.PlanText ?? "нет"}»; читатель {closerOld.PairId}");
            Assert.NotNull(withMembers);
            Assert.NotNull(withoutMembers);
            Assert.NotEqual(
                Normalize(withMembers!.Chosen.PlanText),
                Normalize(withoutMembers!.Chosen.PlanText));
            Assert.Equal(withMembers.PairId, closerOld.PairId);
            Assert.Equal(Normalize(LabABody), Normalize(withoutMembers.Chosen.PlanText));
            Assert.Equal(Normalize(CorrectedLabABody), Normalize(withMembers.Chosen.PlanText));

            // Read 2. The same snapshot, but the acceptance order field is removed: this is the old form.
            var legacyWeights = checkpoint.FlowGroundingWeights.ToDictionary(
                pair => pair.Key,
                pair => pair.Value with { ActiveTargetRevision = null },
                StringComparer.Ordinal);
            var legacyCheckpoint = checkpoint with { FlowGroundingWeights = legacyWeights };
            reader.ImportState(legacyCheckpoint.FlowGroundingKnn, legacyCheckpoint.FlowGroundingWeights);
            var legacyPair = reader.FindLearnedPair(nearerOldPrompt, HumanIntentContract.Empty, chosenRoute);
            var ambiguity = reader.MissingActiveBodyReason("LAB-A");
            var legacyImport = fresh.ImportCheckpoint(legacyCheckpoint);
            Assert.True(legacyImport.IsSuccess, $"{legacyImport.ErrorCode} {legacyImport.ErrorMessage}");
            Assert.Equal(0, fresh.TrainOrchestrationBatchCallCount);
            var legacyRead = await fresh.GeneratePlanAsync("check invoice consent journal review");
            Assert.True(legacyRead.IsSuccess, $"{legacyRead.ErrorCode} {legacyRead.ErrorMessage}");
            _output.WriteLine(
                $"ЧТЕНИЕ 2 неоднозначный старый снимок: пара={legacyPair?.PairId ?? "нет"} " +
                $"причина={ambiguity ?? "нет"} маршрут={legacyRead.Value!.RouteMode} " +
                $"предупреждения={string.Join(",", legacyRead.Value.Warnings)} " +
                $"текст={legacyRead.Value.PlanText.Replace('\n', ' ')}");
            Assert.Null(legacyPair);
            Assert.Equal(PromptFlowGroundingModel.AmbiguousLegacyTargetRevisionReason, ambiguity);
            Assert.Contains(PromptFlowGroundingModel.AmbiguousLegacyTargetRevisionReason, legacyRead.Value.Warnings);
            Assert.NotEqual(GenerationRouteMode.LearnedFlowGrounding, legacyRead.Value.RouteMode);
            Assert.Null(legacyRead.Value.Handoff);
            Assert.DoesNotContain(LabABody, legacyRead.Value.PlanText);
            Assert.DoesNotContain(CorrectedLabABody, legacyRead.Value.PlanText);
            Assert.Equal(0, fresh.TrainOrchestrationBatchCallCount);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    // ── non-emptiness anchors: they pass on both states of the product ───────────────────────

    /// <summary>
    /// A non-emptiness anchor. The two shared lessons are really written, and the former query
    /// is reachable through the real consumer. If this check is green, a red
    /// in the deciding check cannot be written off to an absence of data.
    /// </summary>
    [Fact]
    public async Task Retention_Anchor_TwoCommonLessonsMakeOldQueryAnswerable()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());

        Assert.Equal(2, machine.Mode1FlowGroundingKnnSize);
        Assert.Equal(2, machine.Mode1FlowGroundingWeightsSize);

        var readouts = await ReadAllAsync(machine);
        Panel("опора непустоты: состояние двух общих уроков", readouts);

        Assert.True(readouts["RQ1"].Correct, $"прежний урок недостижим: {readouts["RQ1"]}");
        Assert.True(readouts["RQ3"].Correct, $"конкурирующий урок недостижим: {readouts["RQ3"]}");
        Assert.Equal(LabABody, Normalize(readouts["RQ1"].Body!));
    }

    /// <summary>
    /// A non-emptiness anchor. The third lesson really went through training in both states
    /// of the product: the new paraphrase is learned, the competing route and the negative query
    /// are preserved. So before the edit what was lost was exactly the former paraphrase, not the training.
    /// </summary>
    [Fact]
    public async Task Retention_Anchor_NewParaphraseIsAcquiredAndCompetingRouteSurvives()
    {
        var machine = new OrchestrationPlanMachine();
        await TrainAsync(machine, LessonB());
        await TrainAsync(machine, LessonA1());
        await TrainAsync(machine, LessonA2());

        Assert.Equal(3, machine.Mode1FlowGroundingKnnSize);
        Assert.Equal(2, machine.Mode1FlowGroundingWeightsSize);

        var readouts = await ReadAllAsync(machine);
        Panel("опора непустоты: состояние трёх уроков", readouts);

        Assert.True(readouts["RQ2"].Correct, $"новый парафраз не выучен: {readouts["RQ2"]}");
        Assert.True(readouts["RQ3"].Correct, $"конкурирующий маршрут потерян: {readouts["RQ3"]}");
        Assert.True(readouts["RQ4"].Correct, $"отрицательный запрос испорчен: {readouts["RQ4"]}");
    }

    /// <summary>
    /// The training panel for the report: the answers to all four tasks before training, after
    /// the first lesson, after the second lesson and after the third. The assertion is a non-emptiness
    /// anchor: without training there is no learned block, after training there is one.
    /// It passes on both states of the product; the contents of the panel differ.
    /// </summary>
    [Fact]
    public async Task Retention_LearningPanel_ReadsFourQueriesAtEveryStage()
    {
        var machine = new OrchestrationPlanMachine();

        var untrained = await ReadAllAsync(machine);
        Panel("этап 0: до обучения", untrained);
        Assert.All(
            new[] { "RQ1", "RQ2", "RQ3" },
            id => Assert.NotEqual("LearnedFlowGrounding", untrained[id].RouteMode));

        await TrainAsync(machine, LessonB());
        Panel("этап 1: после первого урока (00-b, LAB-B)", await ReadAllAsync(machine));

        await TrainAsync(machine, LessonA1());
        Panel("этап 2: после второго урока (10-a1, LAB-A)", await ReadAllAsync(machine));

        await TrainAsync(machine, LessonA2());
        var stage3 = await ReadAllAsync(machine);
        Panel("этап 3: после третьего урока (20-a2, совместимый парафраз LAB-A)", stage3);

        Assert.Equal("LearnedFlowGrounding", stage3["RQ2"].RouteMode);
    }
}
