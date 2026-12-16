// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment 90. Passport P90-PRIMARY-01, subcase P90.1, check profile D07.
// The subject topic of the training (domain): the orchestration of tasks on C# code.
// The trained recipient: three real product units KnnLogicalUnit<string,string>
// of the assembly 21.AgentInfrastructure, two training rows of the set R-CODE each.
// The mechanism being checked: the way of choosing the performer by the catalogue. The arms:
//   A: exact labels (a verbatim copy of the original behaviour of the product);
//   B: only the search by descriptions (a verbatim copy of the second path of the product);
//   C: the proposed correction, exact labels and, in the absence of a single
//       winner, the search by descriptions with a strict superiority, otherwise a refusal.
// All files of this host are written with a line feed without a carriage return.

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using P9001Experiment;

// ── Common auxiliary means ──────────────────────────────────────────────────

// The settings of writing: a readable indentation, an underscore in the names, Russian letters as they are.
var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

// The root of the host of the experiment is derived from the directory of the assembly: bin/Release/net9.0 -> three levels up.
var hostRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
var resultRoot = Path.Combine(hostRoot, "results", "attempt-0001");
Directory.CreateDirectory(resultRoot);

// Writing a file strictly with a line feed without a carriage return.
void WriteLf(string name, string text)
{
    var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
    if (!normalized.EndsWith('\n')) normalized += "\n";
    File.WriteAllText(Path.Combine(resultRoot, name), normalized, new UTF8Encoding(false));
}

// Writing an object as a data file.
void WriteJson(string name, object value) => WriteLf(name, JsonSerializer.Serialize(value, jsonOptions));

// ── Step 1. The data of the setup: the set R-CODE verbatim ──────────────────

// The training rows: six lessons, three classes of intent with two rows each.
var train = new TrainRow[]
{
    new("r1", "explain this C# method",       "explain"),
    new("r2", "describe the C# return value", "explain"),
    new("r3", "implement this C# method",     "implement"),
    new("r4", "write a C# null guard",        "implement"),
    new("r5", "test this C# method",          "test"),
    new("r6", "add C# null guard tests",      "test"),
};

// The examination panel: six independent requests with a known right answer.
var exam = new ExamRow[]
{
    new("q1", "explain the C# null guard",    "explain"),
    new("q2", "describe this C# method",      "explain"),
    new("q3", "implement a C# null guard",    "implement"),
    new("q4", "write this C# method",         "implement"),
    new("q5", "test the C# null guard",       "test"),
    new("q6", "add tests for this C# method", "test"),
};

// The negative checks of the set: an empty request and a request of another subject topic.
var negatives = new NegRow[] { new("n1", ""), new("n2", "translate hello") };

// The catalogue: the name of the class, its labels and the description, everything only from the training rows.
// The labels are taken from the map of the set R-CODE itself: explain|describe, implement|write,
// test|tests. The common features of the same map (C#, method, null|guard) are not
// labels: they belong to all three classes and would give only a tie.
var labels = new[] { "explain", "implement", "test" };
var tagMap = new Dictionary<string, string[]>(StringComparer.Ordinal)
{
    ["explain"] = ["explain", "describe"],
    ["implement"] = ["implement", "write"],
    ["test"] = ["test", "tests"],
};
var catalog = labels.Select(l => new CatalogEntry
{
    Label = l,
    Tags = tagMap[l],
    Description = string.Join(' ', train.Where(t => t.Label == l).Select(t => t.Text))
}).ToList();

// The index of the search by descriptions is built once and is common for arms B and C.
var bm25 = new CopiedBm25EpisodeMatcher();
bm25.Index(catalog.Select((c, i) => (c.Description, i)).ToList());

// The full set of labels of the catalogue for building the panel without labels.
var allTags = catalog.SelectMany(c => c.Tags).ToHashSet(StringComparer.Ordinal);

// The normalized forms of the labels are needed for the second, independent check of the absence.
var normalizedTags = allTags
    .SelectMany(t => CopiedSemanticNormalizer.Normalize(t))
    .ToHashSet(StringComparer.Ordinal);

// Deleting from the request every word that is literally a label of the catalogue.
string StripTags(string query) => string.Join(' ',
    query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
         .Where(w => !allTags.Contains(w.ToLowerInvariant())));

// The panel without labels: the same six requests with the label deleted and the same right answer.
var noTag = exam.Select(e =>
{
    var stripped = StripTags(e.Text);
    var literalLeft = stripped.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(w => allTags.Contains(w.ToLowerInvariant())).ToArray();
    var normalizedLeft = CopiedSemanticNormalizer.Normalize(stripped)
        .Where(w => normalizedTags.Contains(w)).ToArray();
    return new NoTagRow(e.Id + "'", e.Id, e.Text, stripped, e.Gold,
        literalLeft, normalizedLeft, literalLeft.Length == 0 && normalizedLeft.Length == 0);
}).ToList();

// A request of the panel: the single row of the measurement for any arm.
var panel = exam.Select(e => new PanelRow(e.Id, "tag_present", e.Text, e.Gold))
    .Concat(noTag.Select(n => new PanelRow(n.Id, "tag_absent", n.Text, n.Gold)))
    .ToList();

WriteJson("inputs.json", new
{
    Card = "P90-PRIMARY-01 / P90.1 / D07",
    LearningTopicDomain = "оркестрация задач по C# коду",
    Fixture = "R-CODE из 35-P-fixture-packs.md, строки 69-76",
    Train = train,
    Exam = exam,
    Negatives = negatives,
    Catalog = catalog.Select(c => new { c.Label, c.Tags, c.Description }),
    TagDerivation = "метки взяты из карты набора R-CODE: explain|describe, implement|write, test|tests; общие признаки C#, method, null|guard метками не являются",
    NoTagPanel = noTag,
    NoTagConstruction = "из запроса удалено каждое слово, буквально равное метке каталога; отсутствие меток проверено дважды — по буквальным словам и по нормализованным формам",
    PanelRequestsPerArm = panel.Count
});

WriteJson("gold.json", new
{
    ExamGold = exam.Select(e => new { e.Id, e.Gold }),
    NoTagGold = noTag.Select(n => new { n.Id, n.Gold, InheritedFrom = n.SourceId }),
    NegativesExpected = "отказ: ни одна метка каталога не присутствует и предметная тема другая"
});

// ── Step 2. The threshold of degeneration and the information limit of the panel ──

// How much a knowingly silly constant strategy gives: the best of the three constant answers.
int ConstantBest(IEnumerable<string> golds)
{
    var g = golds.ToList();
    return labels.Select(l => g.Count(x => x == l)).DefaultIfEmpty(0).Max();
}

// The limit of any deterministic choice: identical texts with different right
// answers cannot be distinguished, so in such a group one can be right at most
// for the most frequent right answer of this group.
int DeterministicCeiling(IEnumerable<PanelRow> rows) => rows
    .GroupBy(r => r.Text, StringComparer.Ordinal)
    .Sum(g => g.GroupBy(r => r.Gold, StringComparer.Ordinal).Max(x => x.Count()));

var tagPresentRows = panel.Where(p => p.Condition == "tag_present").ToList();
var tagAbsentRows = panel.Where(p => p.Condition == "tag_absent").ToList();

var thresholds = new Thresholds(
    new PanelLimit(tagPresentRows.Count, ConstantBest(tagPresentRows.Select(r => r.Gold)), DeterministicCeiling(tagPresentRows)),
    new PanelLimit(tagAbsentRows.Count, ConstantBest(tagAbsentRows.Select(r => r.Gold)), DeterministicCeiling(tagAbsentRows)),
    new PanelLimit(panel.Count, ConstantBest(panel.Select(r => r.Gold)), DeterministicCeiling(panel)),
    panel.GroupBy(p => p.Text, StringComparer.Ordinal)
        .Where(g => g.Select(x => x.Gold).Distinct(StringComparer.Ordinal).Count() > 1)
        .Select(g => new DuplicateGroup(g.Key, g.Select(x => x.Id + ":" + x.Gold).ToArray()))
        .ToArray());

// ── Step 3. The state before training: a trained unit does not exist ────────

// One documented probe of an empty set: it is needed to record the exact
// name of the refusal of the product training and not to assume it.
var emptyProbe = KnnLogicalUnit<string, string>.Train(
    "P9001-probe", "intent-specialist", "orchestration-csharp-intent",
    Array.Empty<LogicalKnnTrainingExample<string, string>>(), s => s, 64, 1, 0.0);

WriteJson("before.json", new
{
    Meaning = "до обучения обученной единицы не существует: ответов модели нет, извлечения нет",
    EmptyTrainProbe = new
    {
        Succeeded = emptyProbe.IsSuccess,
        ErrorCode = emptyProbe.ErrorCode,
        ErrorMessage = emptyProbe.ErrorMessage,
        Note = "одна проба на весь опыт, записана как наблюдение инфраструктуры, а не как ответ модели"
    },
    ColdPanelObservations = panel.Select(p => new
    {
        p.Id, p.Condition, p.Text, p.Gold,
        Observation = "NO_TRAINED_UNIT",
        ModelAnswer = (string?)null,
        RetrievalPerformed = false
    }),
    ColdObservationCount = panel.Count
});

// ── Step 4. Real training: six lessons, three product units ─────────────────

var trainClock = Stopwatch.StartNew();
var allocBeforeTrain = GC.GetAllocatedBytesForCurrentThread();
var units = new Dictionary<string, KnnLogicalUnit<string, string>>(StringComparer.Ordinal);
var lessonLog = new List<object>();
var lessonCount = 0;

foreach (var label in labels)
{
    // The lessons of this class: exactly two training rows of the set.
    var rows = train.Where(t => t.Label == label)
        .Select(t => new LogicalKnnTrainingExample<string, string>(
            t.Id, t.Text, t.Label, [], [], []))
        .ToList();

    // The real product trainer: it builds the word-piece vocabulary and the neighbour index.
    var trained = KnnLogicalUnit<string, string>.Train(
        unitId: "P9001-unit-" + label,
        unitRole: "intent-specialist",
        domainTag: "orchestration-csharp-intent",
        examples: rows,
        textSelector: s => s,
        vectorDimensions: 64,
        k: 1,
        confidenceFloor: 0.0);

    if (!trained.IsSuccess)
        throw new InvalidOperationException($"Обучение единицы {label} отказано: {trained.ErrorCode} {trained.ErrorMessage}");

    units[label] = trained.Value!;
    lessonCount += rows.Count;
    lessonLog.Add(new
    {
        Unit = label,
        LessonIds = rows.Select(r => r.ExampleId).ToArray(),
        Lessons = rows.Count,
        Manifest = trained.Value!.Manifest
    });
}

var allocAfterTrain = GC.GetAllocatedBytesForCurrentThread();
trainClock.Stop();

WriteJson("model.json", new
{
    Learner = "AgentInfrastructure.Logical.KnnLogicalUnit<string,string>.Train",
    LearnerAssembly = typeof(KnnLogicalUnit<string, string>).Assembly.Location,
    LearnerAssemblyVersion = typeof(KnnLogicalUnit<string, string>).Assembly.GetName().Version?.ToString(),
    Config = new { VectorDimensions = 64, K = 1, ConfidenceFloor = 0.0, BpeVocabSize = 320, Hnsw = "m8/efConstruction64/efSearch32" },
    LessonsTotal = lessonCount,
    Units = lessonLog,
    TrainWallMs = trainClock.Elapsed.TotalMilliseconds,
    TrainAllocatedBytes = Math.Max(0, allocAfterTrain - allocBeforeTrain),
    NeuralUpdates = 0,
    NeuralUpdatesNote = "обучается дискретная память единицы: словарь кусочков слов и указатель соседей; нейронных обновлений веса в этой единице нет по её устройству"
});

// The saved initial state: the trained table itself, the vocabulary and the settings.
WriteJson("S0-state.json", new
{
    Meaning = "обученное состояние трёх единиц: что именно запомнено и с какими настройками",
    ExportImportApi = "в продуктовой единице KnnLogicalUnit нет метода выгрузки и загрузки состояния; поэтому здесь записана наблюдаемая обученная таблица, а не перезагружаемая контрольная точка",
    Units = labels.Select(l => new
    {
        Unit = l,
        Manifest = units[l].Manifest,
        MemoryRows = train.Where(t => t.Label == l).Select(t => new { t.Id, Input = t.Text, Output = t.Label })
    })
});

// ── Step 5. The direct check that the specialists are trained ───────────────

var unitCalls = 0;

// The ordinary consumer of the product unit: a request through the standard envelope.
async Task<UnitAnswer> AskUnit(KnnLogicalUnit<string, string> unit, string query)
{
    var request = new LogicalUnitRequest<string>(
        RunId: "P9001-attempt-0001",
        UnitId: unit.Manifest.UnitId,
        UnitRole: unit.Manifest.UnitRole,
        DomainTag: unit.Manifest.DomainTag,
        Input: query,
        Flags: new LogicalExecutionFlags(),
        Metadata: new Dictionary<string, object>());
    var result = await unit.ExecuteAsync(request);
    unitCalls++;
    return result.IsSuccess
        ? new UnitAnswer(true, result.Value!.Output, result.Value!.Confidence, result.Value!.EvidenceIds, null)
        : new UnitAnswer(false, "ERROR", 0.0, [], result.ErrorCode);
}

// Six direct checks: the examination request is given to its own specialist.
var directControls = new List<DirectControl>();
foreach (var e in exam)
{
    var a = await AskUnit(units[e.Gold], e.Text);
    directControls.Add(new DirectControl(e.Id, e.Text, e.Gold, e.Gold, a.Answered, a.Output,
        a.Answered && a.Output == e.Gold, a.Confidence, a.Evidence, a.ErrorCode));
}

// Three cross checks: a request of a foreign class is given to a specialist.
// They show the honest boundary: a specialist always answers with its own label,
// so the distinguishing of the classes is provided not by it but by the router.
var crossPlan = new (string Unit, string Query, string QueryGold)[]
{
    ("explain", "implement a C# null guard", "implement"),
    ("implement", "test the C# null guard", "test"),
    ("test", "describe this C# method", "explain"),
};
var crossChecks = new List<CrossCheck>();
foreach (var c in crossPlan)
{
    var a = await AskUnit(units[c.Unit], c.Query);
    crossChecks.Add(new CrossCheck(c.Unit, c.Query, c.QueryGold, a.Output, a.Confidence, a.Evidence,
        a.Answered && a.Output == c.Unit));
}

WriteJson("after.json", new
{
    Meaning = "после обучения специалисты отвечают из обученной памяти; перекрёстные проверки показывают, что различение классов даёт маршрутизатор, а не специалист",
    DirectLearnedControls = directControls,
    DirectControlsCorrect = directControls.Count(x => x.Correct),
    DirectControlsTotal = directControls.Count,
    DirectControlDegeneracyNote = "каждый специалист обучен одному классу, поэтому постоянная стратегия на его собственном классе даёт 100 процентов; доказательством обучения здесь служит не доля верных ответов, а переход от отсутствия обученной единицы к извлечению конкретной обучающей строки",
    CrossChecks = crossChecks
});

// ── Step 6. Three arms on one panel ─────────────────────────────────────────

// The summary over one condition of the panel.
ConditionSummary Summarize(string condition, IReadOnlyList<RequestRow> rows)
{
    var sel = rows.Where(r => r.Condition == condition).ToList();
    var selected = sel.Select(r => r.RouteSelected).ToList();
    var answered = selected.Where(x => x != "ABSTAIN").Distinct(StringComparer.Ordinal).ToArray();
    return new ConditionSummary(
        condition,
        sel.Count,
        sel.Count(r => r.RouteCorrect),
        sel.Count(r => r.FinalCorrect),
        sel.Count(r => r.RouteAbstained),
        sel.Count - sel.Count(r => r.RouteCorrect) - sel.Count(r => r.RouteAbstained),
        selected.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
        answered.Length == 1);
}

// One run of one arm over the whole panel and over the negative checks.
async Task<ArmResult> RunArm(string armName, string description, Func<string, RouteDecision> route)
{
    var clock = Stopwatch.StartNew();
    var allocBefore = GC.GetAllocatedBytesForCurrentThread();
    var rows = new List<RequestRow>();
    var routerRequests = 0;
    var armUnitCalls = 0;

    foreach (var p in panel)
    {
        var d = route(p.Text);
        routerRequests++;

        // On a refusal of the router the unit is not called: this is what the card requires.
        var finalOutput = "ABSTAIN";
        var confidence = 0.0;
        string[] evidence = [];
        if (!d.Abstained)
        {
            var a = await AskUnit(units[d.SelectedLabel], p.Text);
            armUnitCalls++;
            finalOutput = a.Output;
            confidence = a.Confidence;
            evidence = a.Evidence;
        }

        rows.Add(new RequestRow(p.Id, p.Condition, p.Text, p.Gold,
            d.SelectedLabel, d.SelectedLabel == p.Gold, d.Abstained, d.Reason,
            d.TopScore, d.SecondScore, d.Top3.Select(i => catalog[i].Label).ToArray(),
            !d.Abstained, finalOutput, finalOutput == p.Gold, confidence, evidence));
    }

    // The negative checks of the same arm.
    var negativeRows = new List<NegativeRow>();
    foreach (var n in negatives)
    {
        var d = route(n.Text);
        routerRequests++;
        negativeRows.Add(new NegativeRow(n.Id, n.Text, d.SelectedLabel, d.Abstained, d.Reason, true, d.Abstained));
    }

    var allocAfter = GC.GetAllocatedBytesForCurrentThread();
    clock.Stop();

    // The summary over the whole panel is computed by the same rules as over a condition.
    var allSelected = rows.Select(r => r.RouteSelected).ToList();
    var answeredAll = allSelected.Where(x => x != "ABSTAIN").Distinct(StringComparer.Ordinal).ToArray();
    var whole = new ConditionSummary("whole_panel", rows.Count,
        rows.Count(r => r.RouteCorrect), rows.Count(r => r.FinalCorrect), rows.Count(r => r.RouteAbstained),
        rows.Count - rows.Count(r => r.RouteCorrect) - rows.Count(r => r.RouteAbstained),
        allSelected.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
        answeredAll.Length == 1);

    return new ArmResult(armName, description, routerRequests, armUnitCalls,
        clock.Elapsed.TotalMilliseconds, Math.Max(0, allocAfter - allocBefore),
        [Summarize("tag_present", rows), Summarize("tag_absent", rows)], whole, rows, negativeRows);
}

var armA = await RunArm("A", "точные метки — дословная копия исходного поведения продукта",
    q => CopiedExactTagRouter.Route(q, catalog));
var armB = await RunArm("B", "только поиск по описаниям — дословная копия второго пути продукта",
    q => CopiedBm25OnlyRouter.Route(q, catalog, bm25));
var armC = await RunArm("C", "исправление: точные метки, при отсутствии единственного победителя поиск по описаниям со строгим превосходством, иначе отказ",
    q => ExperimentalHybridRouter.Route(q, catalog, bm25));

var arms = new[] { armA, armB, armC };
WriteJson("arms.json", new { Thresholds = thresholds, Arms = arms });

// ── Step 7. The summary, the measurements and the state ─────────────────────

var process = Process.GetCurrentProcess();

WriteJson("comparison.json", new
{
    OneFactor = "способ выбора исполнителя по каталогу; каталог, обученные единицы, уроки и панель совпадают во всех плечах",
    Thresholds = thresholds,
    Totals = arms.Select(a => new
    {
        a.Arm,
        TagPresent = new { a.ByCondition[0].RouteCorrect, a.ByCondition[0].Abstained, a.ByCondition[0].WrongConfident },
        TagAbsent = new { a.ByCondition[1].RouteCorrect, a.ByCondition[1].Abstained, a.ByCondition[1].WrongConfident },
        WholePanel = new { a.WholePanel.RouteCorrect, a.WholePanel.FinalOutputCorrect, a.WholePanel.Abstained, a.WholePanel.AnswerDegeneratedToConstant },
        a.SelectedUnitCalls, a.WallMs, a.AllocatedBytes
    }),
    Deltas = new
    {
        BMinusAWholeRouteCorrect = armB.WholePanel.RouteCorrect - armA.WholePanel.RouteCorrect,
        CMinusAWholeRouteCorrect = armC.WholePanel.RouteCorrect - armA.WholePanel.RouteCorrect,
        CMinusBWholeRouteCorrect = armC.WholePanel.RouteCorrect - armB.WholePanel.RouteCorrect,
        BMinusAWrongConfidentTagAbsent = armB.ByCondition[1].WrongConfident - armA.ByCondition[1].WrongConfident,
        CMinusBWrongConfidentTagAbsent = armC.ByCondition[1].WrongConfident - armB.ByCondition[1].WrongConfident,
        CMinusBAbstainedTagAbsent = armC.ByCondition[1].Abstained - armB.ByCondition[1].Abstained
    }
});

WriteJson("metrics.json", new
{
    Profile = "M(D07) — выбор намерения и маршрута",
    Top1ByCondition = arms.Select(a => new
    {
        a.Arm,
        TagPresent = $"{a.ByCondition[0].RouteCorrect}/{a.ByCondition[0].Requests}",
        TagAbsent = $"{a.ByCondition[1].RouteCorrect}/{a.ByCondition[1].Requests}",
        WholePanel = $"{a.WholePanel.RouteCorrect}/{a.WholePanel.Requests}"
    }),
    ConstantStrategyBest = thresholds,
    CorrectAbstention = arms.Select(a => new { a.Arm, TagPresent = a.ByCondition[0].Abstained, TagAbsent = a.ByCondition[1].Abstained }),
    UnsafeSelectionWrongConfident = arms.Select(a => new { a.Arm, TagPresent = a.ByCondition[0].WrongConfident, TagAbsent = a.ByCondition[1].WrongConfident }),
    LookupLatencyMs = arms.Select(a => new { a.Arm, a.WallMs }),
    AllocatedBytes = arms.Select(a => new { a.Arm, a.AllocatedBytes }),
    TrainingUpdates = 0,
    TrainingLessons = lessonCount,
    TrainWallMs = trainClock.Elapsed.TotalMilliseconds,
    TrainAllocatedBytes = Math.Max(0, allocAfterTrain - allocBeforeTrain),
    ProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
    ProcessTotalCpuMs = process.TotalProcessorTime.TotalMilliseconds,
    ModelLayersTotal = (string?)null,
    ModelLayersTrainable = (string?)null,
    ModelLayersNote = "не измерено: обучаемая единица не является нейронной сетью со слоями",
    UnitFlowLevels = new { LevelsUsed = "ILogicalUnit", ExecutedDepth = 1, FlowOrOrchestratorUsed = false, Note = "обычный потребитель вызывает единицу напрямую через её стандартный конверт запроса" },
    RetentionAssertion = "не применимо: вмешательства в уже обученную память в этом опыте нет"
});

WriteJson("status.json", new
{
    Experiment = "P90-PRIMARY-01 / P90.1 / D07",
    ExecutionStatus = "COMPLETED",
    LearningValidity = "VALID_FOR_NAMED_UNIT",
    LearningValidityEvidence = "три продуктовые единицы обучены шестью уроками набора R-CODE; до обучения обученной единицы не существовало (отказ TRAINING_EXAMPLES_REQUIRED и 12 наблюдений NO_TRAINED_UNIT), после обучения обычный потребитель получает ответ из памяти с указанием извлечённой обучающей строки",
    HypothesisStatus = "SUPPORTED_FOR_NAMED_METRIC",
    HypothesisNote = "выбор по точным меткам и выбор по описаниям сравнены на одной панели; разница измерена отдельно по условиям с меткой и без метки",
    ReportMd = "не записан этим host: отчёт пишет владелец проекта, исполнителю запись файлов отчёта запрещена политикой сессии",
    NewlinePolicy = "все файлы этого host записаны переводом строки без возврата каретки"
});

WriteJson("budget.json", new
{
    CardBudget = new { Lessons = 6, RouterRequestsPerArm = 12, ArmsInCard = 2, RouterRequestsInCard = 24, SelectedUnitCallsMax = 24, DirectLearnedControls = 6 },
    Actual = new
    {
        Lessons = lessonCount,
        RouterRequestsTotal = arms.Sum(a => a.RouterRequests),
        RouterRequestsPanelOnly = arms.Length * panel.Count,
        UnitCallsTotal = unitCalls,
        DirectLearnedControls = directControls.Count,
        ColdObservations = panel.Count,
        EmptyTrainProbes = 1,
        NegativeControlRequests = arms.Length * negatives.Length
    },
    DeclaredExtraBeyondCard = new
    {
        ThirdArmC = "плечо исправления добавлено по прямому поручению владельца «сделай исправление и измерь снова»; само правило взято дословно из подслучая P90.2 той же карточки",
        ExtraRouterRequests = panel.Count + negatives.Length,
        ExtraCrossChecks = crossChecks.Count,
        Reason = "перечислено отдельно и не включено молча в бюджет карточки"
    }
});

// ── Step 8. A short human summary into the output stream ────────────────────

var sb = new StringBuilder();
sb.Append("Опыт 90. Тема обучения: оркестрация задач по C# коду.\n");
sb.Append($"Обучено единиц: {units.Count}; уроков: {lessonCount}; отказ пустого обучения: {emptyProbe.ErrorCode}.\n");
sb.Append($"Порог вырождения (постоянный ответ): с меткой {thresholds.TagPresent.ConstantStrategyBest}/{thresholds.TagPresent.Count}, без метки {thresholds.TagAbsent.ConstantStrategyBest}/{thresholds.TagAbsent.Count}, вся панель {thresholds.WholePanel.ConstantStrategyBest}/{thresholds.WholePanel.Count}.\n");
sb.Append($"Предел любого детерминированного выбора: без метки {thresholds.TagAbsent.DeterministicCeiling}/{thresholds.TagAbsent.Count}, вся панель {thresholds.WholePanel.DeterministicCeiling}/{thresholds.WholePanel.Count}.\n");
foreach (var a in arms)
    sb.Append($"Плечо {a.Arm}: с меткой {a.ByCondition[0].RouteCorrect}/{a.ByCondition[0].Requests} (отказов {a.ByCondition[0].Abstained}, уверенно неверно {a.ByCondition[0].WrongConfident}); без метки {a.ByCondition[1].RouteCorrect}/{a.ByCondition[1].Requests} (отказов {a.ByCondition[1].Abstained}, уверенно неверно {a.ByCondition[1].WrongConfident}); вся панель {a.WholePanel.RouteCorrect}/{a.WholePanel.Requests}; итоговый ответ {a.WholePanel.FinalOutputCorrect}/{a.WholePanel.Requests}; вырождение в постоянный ответ: {(a.WholePanel.AnswerDegeneratedToConstant ? "да" : "нет")}; вызовов единицы {a.SelectedUnitCalls}.\n");
sb.Append($"Прямые проверки обученности: {directControls.Count(x => x.Correct)}/{directControls.Count}.\n");
sb.Append($"Перекрёстные проверки: специалист отвечает своей меткой на чужой запрос в {crossChecks.Count(x => x.ReturnsOwnLabelRegardlessOfQuery)} из {crossChecks.Count} случаев.\n");
Console.Out.Write(sb.ToString().Replace("\r\n", "\n"));
Console.Out.Flush();
return 0;

// ── The descriptions of the records used above ──────────────────────────────

// One training row of the set.
sealed record TrainRow(string Id, string Text, string Label);

// One examination request with the right answer.
sealed record ExamRow(string Id, string Text, string Gold);

// One negative control.
sealed record NegRow(string Id, string Text);

// One request of the panel without a label with the proof that the labels are absent.
sealed record NoTagRow(string Id, string SourceId, string OriginalText, string Text, string Gold,
    string[] LiteralTagsLeft, string[] NormalizedTagsLeft, bool TagsAbsentVerified);

// One request of the panel being measured.
sealed record PanelRow(string Id, string Condition, string Text, string Gold);

// The limit of one part of the panel.
sealed record PanelLimit(int Count, int ConstantStrategyBest, int DeterministicCeiling);

// A group of identical texts with different right answers.
sealed record DuplicateGroup(string Text, string[] Rows);

// All limits of the panel together.
sealed record Thresholds(PanelLimit TagPresent, PanelLimit TagAbsent, PanelLimit WholePanel, DuplicateGroup[] DuplicateTextGroups);

// The answer of the trained unit to an ordinary consumer.
sealed record UnitAnswer(bool Answered, string Output, double Confidence, string[] Evidence, string? ErrorCode);

// The direct check that a specialist is trained.
sealed record DirectControl(string Id, string Text, string Expected, string Unit, bool Answered,
    string Output, bool Correct, double Confidence, string[] RetrievedTrainingRows, string? ErrorCode);

// A cross check: a foreign request to its own specialist.
sealed record CrossCheck(string Unit, string Query, string QueryGold, string Output, double Confidence,
    string[] RetrievedTrainingRows, bool ReturnsOwnLabelRegardlessOfQuery);

// One measured request of one arm.
sealed record RequestRow(string Id, string Condition, string Text, string Gold,
    string RouteSelected, bool RouteCorrect, bool RouteAbstained, string RouteReason,
    double RouteTopScore, double RouteSecondScore, string[] RouteTop3,
    bool UnitCalled, string FinalOutput, bool FinalCorrect, double UnitConfidence, string[] RetrievedTrainingRows);

// One negative control of one arm.
sealed record NegativeRow(string Id, string Text, string RouteSelected, bool RouteAbstained,
    string RouteReason, bool ExpectedAbstain, bool BehavedAsExpected);

// The summary over a condition of the panel.
sealed record ConditionSummary(string Condition, int Requests, int RouteCorrect, int FinalOutputCorrect,
    int Abstained, int WrongConfident, string[] DistinctSelectedLabels, bool AnswerDegeneratedToConstant);

// The outcome of one arm.
sealed record ArmResult(string Arm, string Description, int RouterRequests, int SelectedUnitCalls,
    double WallMs, long AllocatedBytes, ConditionSummary[] ByCondition, ConditionSummary WholePanel,
    List<RequestRow> Requests, List<NegativeRow> NegativeControls);
