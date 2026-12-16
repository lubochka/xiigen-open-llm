// The host of the experiment "did the feedback become a lesson or only a status"
// (experiment number 58, subcase 58.1), attempt 01.
//
// The question of the experiment: what gets into the "rejected" side of a corrective lesson,
//   variant A: the prepared string of the corpus "[WRONG: missing translation]";
//   variant B: the actual wrong answer that the machine gave to this same request.
//
// Arm A is the real code of the product: the builder of the training batch
// (TranslationStructuredBatchBuilder), the translation machine
// (TranslationMachine.TrainStructuredBatchAsync) and the trained units
// (ExecutorUnit.TrainOnExample). The product code does not change, it is attached by a reference to the project.
//
// The reference is read from before.json already lying on the disk. The program cannot create it:
// if there is no file, the experiment stops. The reference cannot be tailored to the result.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

Console.OutputEncoding = Encoding.UTF8;

// The directory of the results comes as the first argument from the launcher.
var resultsDir = args.Length > 0
    ? args[0]
    : throw new InvalidOperationException("Нужен каталог результатов первым аргументом.");
var sharedDir = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(resultsDir)!)!, "shared");
Directory.CreateDirectory(resultsDir);
Directory.CreateDirectory(sharedDir);

var jsonOut = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

// ── An additional check above the budget: whether the memory snapshots of the two arms themselves are equal ──
// It is started by a separate command already AFTER the main run and does not change its artifacts.
// It is needed because the match of the answers of the panel is weaker than a byte-for-byte match of the memory.
if (args.Length > 1 && args[1] == "state-check")
{
    await RunStateCheck(resultsDir, sharedDir, jsonOut);
    return 0;
}

// ── Step 0. The reference fixed before the run ───────────────────────────────────
var beforePath = Path.Combine(resultsDir, "before.json");
if (!File.Exists(beforePath))
    throw new InvalidOperationException(
        $"Эталон не найден: {beforePath}. Он должен быть записан ДО прогона; программа его не создаёт.");

using var beforeDoc = JsonDocument.Parse(File.ReadAllText(beforePath, Encoding.UTF8));
var beforeRoot = beforeDoc.RootElement;

// A row of the set: the identifier, the source text and the reference translation.
var trainRows = ReadRows(beforeRoot.GetProperty("train"));
var examRows = ReadRows(beforeRoot.GetProperty("exam"));
var corpusRejected = beforeRoot.GetProperty("korpusnayaStrokaOtvergnuto").GetString()!;

if (trainRows.Count != 8 || examRows.Count != 8)
    throw new InvalidOperationException(
        $"Ожидались 8 обучающих и 8 экзаменационных строк, получено {trainRows.Count} и {examRows.Count}.");

Console.WriteLine($"Эталон прочитан: {trainRows.Count} уроков, {examRows.Count} экзаменационных запросов.");

// The counters of calls: the training separately, the questioning separately.
var trainingCallLog = new List<TrainingCall>();
var askCount = 0;

// ── Step 1. An empty memory: the panel before any training ──────────────────────────
var machine0 = new TranslationMachine();
var panelCold = await RunPanel(machine0, examRows, "cold_before_training");
Console.WriteLine($"Панель до обучения: совпало с эталоном {panelCold.Count(r => r.Correct)} из {panelCold.Count}.");

// ── Step 2. The initial snapshot of the memory: 8 lessons through the real batch builder ──
var setupPairs = trainRows
    .Select(r => MakePair(r.Id, r.Source, r.Gold, corpusRejected))
    .ToList();

var setupBatch = TranslationStructuredBatchBuilder.BuildGeneralBatch(
    batchId: "P5801-setup",
    pairs: setupPairs,
    heldOut: false,
    signatureMode: TranslationSignatureMode.Structural);

var setupResult = await machine0.TrainStructuredBatchAsync(setupBatch);
if (!setupResult.IsSuccess)
    throw new InvalidOperationException($"Начальное обучение не удалось: {setupResult.ErrorCode} {setupResult.ErrorMessage}");

trainingCallLog.Add(DescribeTraining("setup_8_lessons", setupBatch, setupResult.Value!));
Console.WriteLine($"Начальное обучение: {setupResult.Value!.RowsTrained} примеров, обучены единицы {string.Join(", ", setupResult.Value!.PromotedUnitIds)}.");

// The snapshot is saved once and further on is only read: both arms start from it.
var s0Path = Path.Combine(sharedDir, "S0.json");
var saveResult = await machine0.SaveCheckpointAsync(s0Path);
if (!saveResult.IsSuccess)
    throw new InvalidOperationException($"Снимок памяти не сохранён: {saveResult.ErrorCode} {saveResult.ErrorMessage}");

// ── Step 3. The first panel: 8 examination answers after the initial training ─
var panelS0 = await RunPanel(machine0, examRows, "after_setup_training");
var correctS0 = panelS0.Count(r => r.Correct);
Console.WriteLine($"Панель после начального обучения: совпало с эталоном {correctS0} из {panelS0.Count}.");

// The control questions about the lessons themselves check that the training took place at all.
var trainControls = await RunPanel(machine0, trainRows, "train_controls_after_setup");
Console.WriteLine($"Контроль по урокам: совпало {trainControls.Count(r => r.Correct)} из {trainControls.Count}.");

// ── Step 4. The first wrong exam in the fixed order ────────────────
var firstWrong = panelS0.FirstOrDefault(r => !r.Correct);

var armA = new List<PanelRow>();
var armB = new List<PanelRow>();
TranslationLearningBatch? batchA = null;
TranslationLearningBatch? batchB = null;
LearningBatchResult? resA = null;
LearningBatchResult? resB = null;
string outcome;

if (firstWrong is null)
{
    // An honest outcome: there is no error, there is nothing to build a corrective lesson from.
    outcome = "NO_CONTRAST";
    Console.WriteLine("Ошибочных ответов в первой панели нет: исход NO_CONTRAST, повторное обучение не выполняется.");
}
else
{
    outcome = "CONTRAST_RUN";
    Console.WriteLine($"Первый ошибочный экзамен: {firstWrong.Id}. Эталон «{firstWrong.Gold}», фактический ответ «{firstWrong.Actual}».");

    // The corrective pair. Exactly one field differs, the "rejected" side.
    var correctiveId = firstWrong.Id + "-corrective";
    var pairA = MakePair(correctiveId, firstWrong.Source, firstWrong.Gold, corpusRejected);
    var pairB = MakePair(correctiveId, firstWrong.Source, firstWrong.Gold, firstWrong.Actual);

    batchA = TranslationStructuredBatchBuilder.BuildGeneralBatch(
        "P5801-corrective-A", [pairA], false, TranslationSignatureMode.Structural);
    batchB = TranslationStructuredBatchBuilder.BuildGeneralBatch(
        "P5801-corrective-B", [pairB], false, TranslationSignatureMode.Structural);

    // Arm A: a separate clone of the same snapshot.
    var loadA = await TranslationMachine.LoadCheckpointAsync(s0Path);
    if (!loadA.IsSuccess) throw new InvalidOperationException($"Клон A не восстановлен: {loadA.ErrorCode} {loadA.ErrorMessage}");
    var machineA = loadA.Value!.Machine;
    resA = (await machineA.TrainStructuredBatchAsync(batchA)).Value
        ?? throw new InvalidOperationException("Корректирующее обучение руки A не удалось.");
    trainingCallLog.Add(DescribeTraining("corrective_A_corpus_string", batchA, resA));
    armA = await RunPanel(machineA, examRows, "after_corrective_A");

    // Arm B: a separate clone of the same snapshot.
    var loadB = await TranslationMachine.LoadCheckpointAsync(s0Path);
    if (!loadB.IsSuccess) throw new InvalidOperationException($"Клон B не восстановлен: {loadB.ErrorCode} {loadB.ErrorMessage}");
    var machineB = loadB.Value!.Machine;
    resB = (await machineB.TrainStructuredBatchAsync(batchB)).Value
        ?? throw new InvalidOperationException("Корректирующее обучение руки B не удалось.");
    trainingCallLog.Add(DescribeTraining("corrective_B_actual_wrong_answer", batchB, resB));
    armB = await RunPanel(machineB, examRows, "after_corrective_B");

    Console.WriteLine($"Панель после корректирующего урока: рука A {armA.Count(r => r.Correct)} из 8, рука B {armB.Count(r => r.Correct)} из 8.");
}

// ── Step 5. The ceiling of a constant answer ────────────────────────────────────────
// The candidates: all references, all actually observed answers and an empty string.
var constantCandidates = new List<string>();
constantCandidates.AddRange(examRows.Select(r => r.Gold));
constantCandidates.AddRange(panelCold.Select(r => r.Actual));
constantCandidates.AddRange(panelS0.Select(r => r.Actual));
constantCandidates.AddRange(armA.Select(r => r.Actual));
constantCandidates.AddRange(armB.Select(r => r.Actual));
constantCandidates.Add(string.Empty);

var constantScores = constantCandidates
    .Distinct(StringComparer.Ordinal)
    .Select(candidate => new
    {
        otvet = candidate,
        pokryvaetEkzamenov = examRows.Count(r => string.Equals(r.Gold, candidate, StringComparison.Ordinal))
    })
    .OrderByDescending(x => x.pokryvaetEkzamenov)
    .ThenBy(x => x.otvet, StringComparer.Ordinal)
    .ToList();

var constantCeiling = constantScores.Count == 0 ? 0 : constantScores.Max(x => x.pokryvaetEkzamenov);

// ── Step 6. How the built lessons A and B actually differ ─────────────────
var lessonDiff = batchA is null || batchB is null
    ? null
    : CompareBatches(batchA, batchB);

// ── Step 7. Writing all artifacts ────────────────────────────────────────────
WriteJson("arms.json", new
{
    smysl = "Корректирующий урок каждой руки: что сборщик партии фактически положил в сторону «выбрано» и в сторону «отвергнуто».",
    ishod = outcome,
    vybrannyjOshibochnyjEkzamen = firstWrong is null ? null : new
    {
        id = firstWrong.Id,
        istochnik = firstWrong.Source,
        etalon = firstWrong.Gold,
        fakticheskijOtvet = firstWrong.Actual
    },
    rukaA = batchA is null ? null : DescribeBatch("сторона «отвергнуто» = заготовленная строка корпуса", corpusRejected, batchA),
    rukaB = batchB is null ? null : DescribeBatch("сторона «отвергнуто» = фактический ошибочный ответ", firstWrong?.Actual ?? "", batchB),
    razlichiyaUrokov = lessonDiff
});

WriteJson("after.json", new
{
    smysl = "Фактические ответы обычного потребителя на восьми экзаменационных запросах в каждой точке опыта.",
    panelDoObucheniya = panelCold,
    kontrolPoUrokam = trainControls,
    panelPosleNachalnogoObucheniya = panelS0,
    panelPosleKorrektiruyushegoUrokaA = armA,
    panelPosleKorrektiruyushegoUrokaB = armB
});

var changedA = firstWrong is null ? null : DescribeChange(panelS0, armA);
var changedB = firstWrong is null ? null : DescribeChange(panelS0, armB);

WriteJson("measurements.json", new
{
    smysl = "Числа до правки и после правки. «До правки» = состояние после начального обучения на 8 уроках. «После правки» = состояние после добавления ровно одного корректирующего урока.",
    ishod = outcome,
    sovpalosEtalonom = new
    {
        doLyubogoObucheniya = panelCold.Count(r => r.Correct),
        doPravkiPosleNachalnogoObucheniya = correctS0,
        poslePravkiRukaA = firstWrong is null ? (int?)null : armA.Count(r => r.Correct),
        poslePravkiRukaB = firstWrong is null ? (int?)null : armB.Count(r => r.Correct),
        vsegoEkzamenov = examRows.Count
    },
    smyslovyeSloty = new
    {
        poyasnenie = "Доля верно сохранённых смысловых мест: действующее лицо, действие, объект, отрицание. Мерка опыта, не продуктовая.",
        doLyubogoObucheniya = SlotSummary(panelCold),
        doPravki = SlotSummary(panelS0),
        poslePravkiRukaA = firstWrong is null ? null : SlotSummary(armA),
        poslePravkiRukaB = firstWrong is null ? null : SlotSummary(armB)
    },
    kontrolPoUrokam = new
    {
        poyasnenie = "Ответы на те же восемь строк, на которых машина училась. Ненулевое значение доказывает, что обучение состоялось.",
        sovpalo = trainControls.Count(r => r.Correct),
        vsego = trainControls.Count
    },
    izmenilosPoslePravki = new
    {
        rukaA = changedA,
        rukaB = changedB
    },
    vyzovyObucheniya = trainingCallLog,
    vsegoObrashenijKPotrebitelyu = askCount,
    potolokPostoyannogoOtveta = new
    {
        poyasnenie = "Сколько из восьми экзаменов покрыл бы один и тот же постоянный ответ. Панель осмысленна только если она обыгрывает этот потолок.",
        potolok = constantCeiling,
        vsegoEkzamenov = examRows.Count,
        kandidaty = constantScores,
        panelObygryvaetPotolokDoPravki = correctS0 > constantCeiling,
        panelObygryvaetPotolokRukaA = firstWrong is null ? (bool?)null : armA.Count(r => r.Correct) > constantCeiling,
        panelObygryvaetPotolokRukaB = firstWrong is null ? (bool?)null : armB.Count(r => r.Correct) > constantCeiling
    }
});

WriteJson("status.json", new
{
    ishod = outcome,
    obuchenieVypolneno = trainingCallLog.Count > 0,
    kolichestvoVyzovovObucheniya = trainingCallLog.Count,
    snimokPamyati = s0Path,
    zavershenoUtc = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture)
});

Console.WriteLine("Все артефакты записаны. Исход: " + outcome);
return 0;

// ── The auxiliary parts of the host ──────────────────────────────────────────────

List<Row> ReadRows(JsonElement array) => array.EnumerateArray()
    .Select(e => new Row(
        e.GetProperty("id").GetString()!,
        e.GetProperty("source").GetString()!,
        e.GetProperty("gold").GetString()!))
    .ToList();

TranslationTrainReadyPair MakePair(string id, string source, string chosen, string rejected)
    => new(
        Id: id,
        Source: "p58-simulation-v1",
        Direction: "EN_RU",
        PairFamily: "t-enru",
        Prompt: source,
        ASide: source,
        Chosen: chosen,
        Rejected: rejected,
        ValidationOutcome: "train_ready",
        ValidationErrors: null);

async Task<List<PanelRow>> RunPanel(TranslationMachine machine, List<Row> rows, string phase)
{
    var orchestratorResult = await machine.GetOrchestratorAsync();
    if (!orchestratorResult.IsSuccess)
        throw new InvalidOperationException($"Оркестратор недоступен: {orchestratorResult.ErrorCode}");
    var orchestrator = orchestratorResult.Value!;

    var panel = new List<PanelRow>(rows.Count);
    foreach (var row in rows)
    {
        var request = new LogicalOrchestratorRequest(
            RunId: $"p5801-{phase}-{row.Id}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: row.Source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            });

        askCount++;
        var run = await orchestrator.RunAsync(request);
        var actual = run.IsSuccess
            ? run.Value!.FinalHumanResult ?? string.Empty
            : $"<ОТКАЗ:{run.ErrorCode}>";

        panel.Add(new PanelRow(
            phase,
            row.Id,
            row.Source,
            row.Gold,
            actual,
            string.Equals(actual, row.Gold, StringComparison.Ordinal),
            Slots(row.Gold, actual)));
    }

    return panel;
}

// The semantic places of a sentence: the acting person, the action, the object, the negation.
SlotCheck Slots(string gold, string actual)
{
    var g = gold.ToLowerInvariant();
    var a = actual.ToLowerInvariant();
    return new SlotCheck(
        Actor: Marker(g, a, "анна", "борис"),
        Action: Marker(g, a, "откр", "закр"),
        Object: Marker(g, a, "дверь", "окно"),
        Polarity: g.Contains(" не ") == a.Contains(" не "));

    static bool Marker(string gold, string actual, params string[] options)
    {
        var expected = options.FirstOrDefault(gold.Contains);
        return expected is not null && actual.Contains(expected);
    }
}

object SlotSummary(List<PanelRow> panel) => new
{
    deystvuyusheeLico = panel.Count(r => r.Slots.Actor),
    deystvie = panel.Count(r => r.Slots.Action),
    obyekt = panel.Count(r => r.Slots.Object),
    otricanie = panel.Count(r => r.Slots.Polarity),
    vsego = panel.Count
};

TrainingCall DescribeTraining(string stage, TranslationLearningBatch batch, LearningBatchResult result) => new(
    Stage: stage,
    BatchId: batch.BatchId,
    ExamplesInBatch: batch.Examples.Count,
    RowsTrained: result.RowsTrained,
    TrainedUnitIds: result.PromotedUnitIds.ToArray(),
    AccuracyBefore: result.AccuracyBefore,
    AccuracyAfter: result.AccuracyAfter,
    ElapsedMs: result.ElapsedMs);

object DescribeBatch(string what, string pairRejectedField, TranslationLearningBatch batch) => new
{
    chtoVStoroneOtvergnuto = what,
    poleOtvergnutoIshodnojPary = pairRejectedField,
    identifikatorPartii = batch.BatchId,
    primery = batch.Examples.Select(e => new
    {
        id = e.ExampleId,
        edinica = e.UnitId,
        vhod = e.InputJson,
        storonaVybrano = e.ChosenOutputJson,
        storonaOtvergnuto = e.RejectedOutputJson,
        tipOtkaza = e.RejectedType,
        podpis = e.SemanticSignature,
        istochnik = e.SourceId
    }).ToArray()
};

object CompareBatches(TranslationLearningBatch a, TranslationLearningBatch b)
{
    var rows = a.Examples.Zip(b.Examples, (ea, eb) => new
    {
        edinica = ea.UnitId,
        vhodOdinakov = string.Equals(ea.InputJson, eb.InputJson, StringComparison.Ordinal),
        storonaVybranoOdinakova = string.Equals(ea.ChosenOutputJson, eb.ChosenOutputJson, StringComparison.Ordinal),
        storonaOtvergnutoOdinakova = string.Equals(ea.RejectedOutputJson, eb.RejectedOutputJson, StringComparison.Ordinal),
        tipOtkazaOdinakov = string.Equals(ea.RejectedType, eb.RejectedType, StringComparison.Ordinal),
        podpisOdinakova = string.Equals(ea.SemanticSignature, eb.SemanticSignature, StringComparison.Ordinal),
        otvergnutoA = ea.RejectedOutputJson,
        otvergnutoB = eb.RejectedOutputJson,
        vhodA = ea.InputJson,
        vhodB = eb.InputJson
    }).ToArray();

    return new
    {
        poyasnenie = "Построчное сравнение двух корректирующих уроков. Отличаться должна только сторона «отвергнуто» и то, что из неё выводится.",
        stroki = rows,
        vseStoronyVybranoSovpadayut = rows.All(r => r.storonaVybranoOdinakova),
        vseStoronyOtvergnutoSovpadayut = rows.All(r => r.storonaOtvergnutoOdinakova),
        vsePodpisiSovpadayut = rows.All(r => r.podpisOdinakova),
        vseVhodySovpadayut = rows.All(r => r.vhodOdinakov)
    };
}

object DescribeChange(List<PanelRow> before, List<PanelRow> after)
{
    var pairs = before.Zip(after, (b, a) => new { b, a }).ToArray();
    return new
    {
        tekstOtvetaIzmenilsya = pairs.Count(p => !string.Equals(p.b.Actual, p.a.Actual, StringComparison.Ordinal)),
        staloVerno = pairs.Count(p => !p.b.Correct && p.a.Correct),
        staloNeverno = pairs.Count(p => p.b.Correct && !p.a.Correct),
        izmenilosNoVsyoRavnoNeverno = pairs.Count(p =>
            !p.b.Correct && !p.a.Correct && !string.Equals(p.b.Actual, p.a.Actual, StringComparison.Ordinal)),
        neIzmenilos = pairs.Count(p => string.Equals(p.b.Actual, p.a.Actual, StringComparison.Ordinal)),
        postrochno = pairs.Select(p => new
        {
            id = p.b.Id,
            doPravki = p.b.Actual,
            poslePravki = p.a.Actual,
            etalon = p.b.Gold,
            izmenilsya = !string.Equals(p.b.Actual, p.a.Actual, StringComparison.Ordinal)
        }).ToArray()
    };
}

void WriteJson(string name, object payload)
    => File.WriteAllText(Path.Combine(resultsDir, name), JsonSerializer.Serialize(payload, jsonOut), new UTF8Encoding(false));

// An additional check: two clones of one snapshot receive a corrective lesson
// that differs only by the "rejected" side, after which their memory is compared byte for byte.
static async Task RunStateCheck(string resultsDir, string sharedDir, JsonSerializerOptions jsonOut)
{
    var statesDir = Path.Combine(resultsDir, "states");
    Directory.CreateDirectory(statesDir);

    // We take the chosen wrong exam from the main result already recorded.
    using var armsDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(resultsDir, "arms.json"), Encoding.UTF8));
    var chosenExam = armsDoc.RootElement.GetProperty("vybrannyjOshibochnyjEkzamen");
    var examId = chosenExam.GetProperty("id").GetString()!;
    var source = chosenExam.GetProperty("istochnik").GetString()!;
    var gold = chosenExam.GetProperty("etalon").GetString()!;
    var actualWrong = chosenExam.GetProperty("fakticheskijOtvet").GetString()!;

    using var beforeDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(resultsDir, "before.json"), Encoding.UTF8));
    var corpusRejected = beforeDoc.RootElement.GetProperty("korpusnayaStrokaOtvergnuto").GetString()!;

    var s0Path = Path.Combine(sharedDir, "S0.json");
    var correctiveId = examId + "-corrective";

    static TranslationTrainReadyPair Pair(string id, string src, string chosen, string rejected)
        => new(id, "p58-simulation-v1", "EN_RU", "t-enru", src, src, chosen, rejected, "train_ready", null);

    async Task<string> TrainAndSave(string armName, string rejectedSide)
    {
        var load = await TranslationMachine.LoadCheckpointAsync(s0Path);
        if (!load.IsSuccess) throw new InvalidOperationException($"Клон {armName} не восстановлен: {load.ErrorCode}");
        // The name of the batch is the same in both arms: exactly the "rejected" side must differ,
        // otherwise the name of the batch itself gets into the accounting fields of the snapshot and creates a false difference.
        var batch = TranslationStructuredBatchBuilder.BuildGeneralBatch(
            "P5801-statecheck",
            [Pair(correctiveId, source, gold, rejectedSide)],
            false,
            TranslationSignatureMode.Structural);
        var train = await load.Value!.Machine.TrainStructuredBatchAsync(batch);
        if (!train.IsSuccess) throw new InvalidOperationException($"Обучение {armName} не удалось: {train.ErrorCode}");
        var path = Path.Combine(statesDir, $"{armName}.json");
        var save = await load.Value!.Machine.SaveCheckpointAsync(path);
        if (!save.IsSuccess) throw new InvalidOperationException($"Снимок {armName} не сохранён: {save.ErrorCode}");
        return path;
    }

    var pathA = await TrainAndSave("A", corpusRejected);
    var pathB = await TrainAndSave("B", actualWrong);

    // The snapshot is divided into two slices: the trained memory and the service accounting.
    // The service accounting contains the time of the work, which changes from run to run
    // and is not learned knowledge.
    string[] learnedKeys = ["knn_store", "semantic_tokenizer", "executors", "quality_verifier"];
    string[] bookkeepingKeys = ["training_history", "structured_training_identities", "exported_at_utc", "version", "accuracy_after_last_batch", "has_structured_training"];

    static string Slice(string path, string[] keys)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path, Encoding.UTF8))!.AsObject();
        var picked = new System.Text.Json.Nodes.JsonObject();
        foreach (var key in keys)
            if (node.TryGetPropertyValue(key, out var value))
                picked[key] = value?.DeepClone();
        return picked.ToJsonString();
    }

    static string Sha(string value)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    var learnedA = Slice(pathA, learnedKeys);
    var learnedB = Slice(pathB, learnedKeys);
    var bookA = Slice(pathA, bookkeepingKeys);
    var bookB = Slice(pathB, bookkeepingKeys);

    var payload = new
    {
        smysl = "Добавочная проверка СВЕРХ бюджета паспорта: два клона одного снимка получили корректирующий урок, отличающийся ровно стороной «отвергнуто». Сравнивается сама обученная память, а не только ответы панели.",
        vypolnenoPosleOsnovnogoProgona = true,
        dopolnitelnyhPrimerovObucheniya = 6,
        vybrannyjEkzamen = examId,
        storonaOtvergnutoRukaA = corpusRejected,
        storonaOtvergnutoRukaB = actualWrong,
        imyaPartiiOdinakovoe = "P5801-statecheck",
        snimokA = pathA,
        snimokB = pathB,
        obuchennayaPamyat = new
        {
            chtoSravnivalos = learnedKeys,
            poyasnenie = "Хранилище ближайших соседей, память разборщика предложения, память исполнительной единицы и память проверяющей единицы.",
            sha256RukaA = Sha(learnedA),
            sha256RukaB = Sha(learnedB),
            sovpadaetPobaytovo = string.Equals(learnedA, learnedB, StringComparison.Ordinal)
        },
        sluzhebnyjUchet = new
        {
            chtoSravnivalos = bookkeepingKeys,
            poyasnenie = "История обучения, список учтённых примеров, время выгрузки. Содержит замеры времени, которые меняются от прогона к прогону.",
            sha256RukaA = Sha(bookA),
            sha256RukaB = Sha(bookB),
            sovpadaetPobaytovo = string.Equals(bookA, bookB, StringComparison.Ordinal)
        }
    };

    File.WriteAllText(
        Path.Combine(resultsDir, "state-equality-check.json"),
        JsonSerializer.Serialize(payload, jsonOut),
        new UTF8Encoding(false));

    Console.WriteLine($"Обученная память совпадает побайтово: {payload.obuchennayaPamyat.sovpadaetPobaytovo}");
    Console.WriteLine($"  A {payload.obuchennayaPamyat.sha256RukaA}");
    Console.WriteLine($"  B {payload.obuchennayaPamyat.sha256RukaB}");
    Console.WriteLine($"Служебный учёт совпадает побайтово: {payload.sluzhebnyjUchet.sovpadaetPobaytovo}");
}

// ── The records of the host ─────────────────────────────────────────────────────────────

internal sealed record Row(string Id, string Source, string Gold);

internal sealed record SlotCheck(bool Actor, bool Action, bool Object, bool Polarity);

internal sealed record PanelRow(
    [property: JsonPropertyName("etap")] string Phase,
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("istochnik")] string Source,
    [property: JsonPropertyName("etalon")] string Gold,
    [property: JsonPropertyName("fakticheskijOtvet")] string Actual,
    [property: JsonPropertyName("sovpalTochno")] bool Correct,
    [property: JsonPropertyName("sloty")] SlotCheck Slots);

internal sealed record TrainingCall(
    [property: JsonPropertyName("etap")] string Stage,
    [property: JsonPropertyName("identifikatorPartii")] string BatchId,
    [property: JsonPropertyName("primerovVPartii")] int ExamplesInBatch,
    [property: JsonPropertyName("obucheniyNaPrimerah")] int RowsTrained,
    [property: JsonPropertyName("obuchennyeEdinicy")] string[] TrainedUnitIds,
    [property: JsonPropertyName("tochnostDo")] double AccuracyBefore,
    [property: JsonPropertyName("tochnostPosle")] double AccuracyAfter,
    [property: JsonPropertyName("millisekund")] long ElapsedMs);
