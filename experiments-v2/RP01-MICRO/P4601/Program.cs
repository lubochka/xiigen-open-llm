// The workflow of experiment P46-PRIMARY-01, subcase P46.1,
// check profile D07 "The choice of the intent and the route".
//
// WHAT IS CHECKED. The mechanism remembers which transitions between the steps of work
// occurred and predicts the next step by these counters. The experiment
// measures what changes if the same transitions are counted with a different
// weight: three times more for files f1 and f2 and as they are for files f3 and f4.
// Neither the order nor the labels change at that.
//
// WHAT THE MECHANISM REALLY IS. The name of the product class is `E29DpoPairValue`,
// and a word in it refers to preference training. This name is
// misleading. There is neither an accepted nor a rejected side of a pair here, there is no
// reward margin and no selection of preferences. There is a table of counters
// "current step → next step": every presentation of a pair adds
// one (`d[n] = d.GetValueOrDefault(n, 0) + 1;`), the answer is the largest
// counter (`d.MaxBy(kv => kv.Value).Key`), at equality the first
// recorded one. A tripled weight is literally presenting the same pair three times.
// Therefore in all records the mechanism is called a weighted frequency
// of transitions, and the old name is given only as a quotation.
//
// WHAT IS EXECUTED FROM THE PRODUCT. The writer of the memory `BuildBigram` and the ordinary
// consumer `Evaluate` from `35.ExperimentsV2/Experiments/E29DpoPairValue.cs`
// are called by a reference to the project through reflection, because they are declared
// private static. The accessibility of the product members did not change, not
// a single line of the product algorithm is copied.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P4601";
const string ResultRoot = HostRoot + "/results/attempt-0001";
const string Repository = "C:/Projects/llm_mvp_core";

// The fingerprints of the product files at the moment of the first reading by the performer.
// They are compared once more here, before the first call of the mechanism.
var pinnedProductFiles = new Dictionary<string, string>
{
    ["35.ExperimentsV2/Experiments/E29DpoPairValue.cs"] =
        "739d3a354c4600e273577cbaa88f42c5b857ab17b0fee5b6c35bdf73da4b858f",
    ["35.ExperimentsV2/ExperimentsV2.csproj"] =
        "f7d6f65311c740f6d69a9d5988d617865b094b0fb45ce52edbbc15df8b7784ed",
};

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* the output is written into a file all the same */ }

Directory.CreateDirectory(ResultRoot);
Directory.CreateDirectory(ResultRoot + "/states");

var processStopwatch = Stopwatch.StartNew();

// ── The vocabulary of the set SEQ-CODE: a local codec and not a promise of equality
//    to the product enumerations ────────────────────────────────────────────
var stepNames = new Dictionary<int, string>
{
    [0] = "NULL_CHECK",
    [1] = "RETURN",
    [2] = "LOAD",
    [3] = "SAVE",
    [4] = "CALL",
    [5] = "AWAIT",
};
var stepHuman = new Dictionary<int, string>
{
    [0] = "проверка на пустое значение",
    [1] = "возврат из метода",
    [2] = "чтение данных",
    [3] = "сохранение данных",
    [4] = "вызов другого метода",
    [5] = "ожидание завершения",
};

string StepLabel(int code) =>
    stepNames.TryGetValue(code, out var n)
        ? $"{code} ({n}, {stepHuman[code]})"
        : $"{code} (вне словаря обучения)";

// ── The set SEQ-CODE verbatim from the document of sets, lines 110–115 ──────────
var trainFiles = new[]
{
    new TrainFile("f1", "A", new[] { 0, 1, 0, 1 }, true),
    new TrainFile("f2", "A", new[] { 2, 3, 2, 3 }, true),
    new TrainFile("f3", "B", new[] { 0, 3, 0, 3 }, false),
    new TrainFile("f4", "B", new[] { 4, 5, 4, 5 }, false),
};

var allPairs = new List<(int Current, int Next)>();
var pairRows = new List<PairRow>();
foreach (var file in trainFiles)
{
    for (int i = 0; i + 1 < file.Steps.Length; i++)
    {
        allPairs.Add((file.Steps[i], file.Steps[i + 1]));
        pairRows.Add(new PairRow(file.Id, file.Project, file.Weighted,
            file.Steps[i], file.Steps[i + 1], i + 1));
    }
}

// Arm B: the weight 3 for the pairs of files f1 and f2. The form of the weighting is taken exactly the same
// as in the product: the same list twice more on top of the common one.
var chosenPairs = new List<(int Current, int Next)>();
foreach (var row in pairRows)
    if (row.Weighted) chosenPairs.Add((row.Current, row.Next));

var presentationsA = new List<(int Current, int Next)>(allPairs);
var presentationsB = new List<(int Current, int Next)>(allPairs);
presentationsB.AddRange(chosenPairs);
presentationsB.AddRange(chosenPairs);

// The vocabulary only from the training set.
var trainVocabulary = new SortedSet<int>();
foreach (var (c, n) in allPairs) { trainVocabulary.Add(c); trainVocabulary.Add(n); }

// The examination requests: from the source-disjoint files t1..t4, lines 113–114.
var examRows = new[]
{
    new ExamRow("e1", "t1", "A", 0, 1),
    new ExamRow("e2", "t2", "A", 2, 3),
    new ExamRow("e3", "t3", "B", 0, 3),
    new ExamRow("e4", "t4", "B", 4, 5),
};

// ── The access to the product mechanism through reflection ───────────────────────
var productType = typeof(ExperimentsV2.E29DpoPairValue);
var buildBigram = productType.GetMethod("BuildBigram",
    BindingFlags.NonPublic | BindingFlags.Static)
    ?? throw new InvalidOperationException("не найден продуктовый писатель памяти BuildBigram");
var evaluate = productType.GetMethod("Evaluate",
    BindingFlags.NonPublic | BindingFlags.Static)
    ?? throw new InvalidOperationException("не найден продуктовый потребитель Evaluate");

int callsBuildBigram = 0;
int callsEvaluateBudget = 0;
int callsEvaluateOverBudget = 0;
int callsEvaluateConfirm = 0;
int callsEvaluateRefusalProof = 0;
int stateReadouts = 0;
int goldGivenToLearner = 0;

Dictionary<int, Dictionary<int, int>> Build(List<(int Current, int Next)> pairs)
{
    callsBuildBigram++;
    return (Dictionary<int, Dictionary<int, int>>)buildBigram.Invoke(null, new object[] { pairs })!;
}

double ProductVerdict(Dictionary<int, Dictionary<int, int>> model, int current, int expected)
{
    var one = new List<(int, int)> { (current, expected) };
    return (double)evaluate.Invoke(null, new object[] { model, one })!;
}

// ── The comparison of the product snapshot already in the workflow ─────────────────────
var runtimeRows = new List<Dictionary<string, object?>>();
bool allPinsMatch = true;
foreach (var (relative, expectedHash) in pinnedProductFiles)
{
    var full = Path.Combine(Repository, relative);
    var actualHash = Sha256OfFile(full);
    var same = string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
    if (!same) allPinsMatch = false;
    runtimeRows.Add(Obj(
        ("path", relative),
        ("sha256_сейчас", actualHash),
        ("sha256_при_первом_чтении", expectedHash),
        ("содержимое_совпало", same)));
}

var headAtRun = File.Exists(ResultRoot + "/head.txt")
    ? File.ReadAllText(ResultRoot + "/head.txt").Trim()
    : "НЕ ПРОЧИТАНА";

WriteLf(ResultRoot + "/product-source-reconciliation-runtime.json", Json(Obj(
    ("когда", "в рабочем процессе, до первого обращения к механизму"),
    ("зачем", "результат про код, которого уже нет, непригоден; в репозитории параллельно работает второй исполнитель"),
    ("вершина_ветки_на_прогоне", headAtRun),
    ("все_файлы_совпали_с_первым_чтением", allPinsMatch),
    ("файлы", runtimeRows))));

if (!allPinsMatch)
{
    Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; ни одного обращения к механизму не выполнено");
    return 8;
}

// ── A cold memory: a real empty instance before any fit ─────────
var coldModel = Build(new List<(int Current, int Next)>());
var predictions = new List<Dictionary<string, object?>>();
var refusalProofRows = new List<Dictionary<string, object?>>();

Dictionary<string, object?> Predict(
    Dictionary<int, Dictionary<int, int>> model,
    string arm, string panel, string rowId, string sourceFile, string project,
    int current, int expected, bool inBudget)
{
    // 1. The reader of the state: it chooses the next step WITHOUT the reference, repeating
    //    exactly the same selection as the product consumer (the largest
    //    counter; strictly greater, so at equality the first
    //    recorded one stays).
    stateReadouts++;
    var hasEntry = model.TryGetValue(current, out var inner) && inner!.Count > 0;
    var order = new List<KeyValuePair<int, int>>();
    int predicted = -1, bestCount = 0, runnerUp = 0;
    bool tie = false;
    if (hasEntry)
    {
        foreach (var kv in inner!) order.Add(kv);
        bestCount = int.MinValue;
        foreach (var kv in order)
            if (kv.Value > bestCount) { bestCount = kv.Value; predicted = kv.Key; }
        foreach (var kv in order)
            if (kv.Key != predicted && kv.Value > runnerUp) runnerUp = kv.Value;
        int atBest = 0;
        foreach (var kv in order) if (kv.Value == bestCount) atBest++;
        tie = atBest > 1;
    }

    // 2. The product consumer: its verdict by the reference. The reference goes
    //    to the evaluator: this is its work; it does not get into the writer of the memory
    //    a single time.
    if (inBudget) callsEvaluateBudget++; else callsEvaluateOverBudget++;
    var verdict = ProductVerdict(model, current, expected);
    var correctByProduct = verdict >= 0.999;

    // 3. The confirmation: the same product consumer but asked about
    //    the answer of the reader of the state. It proves that the reader names
    //    exactly the next step that the product would choose.
    bool? readerMatchesProduct = null;
    if (hasEntry)
    {
        callsEvaluateConfirm++;
        readerMatchesProduct = ProductVerdict(model, current, predicted) >= 0.999;
    }
    else
    {
        // 4. The proof of a refusal: the product consumer is asked about all
        //    six designations of the vocabulary and must refuse at each.
        var refused = new List<int>();
        foreach (var candidate in trainVocabulary)
        {
            callsEvaluateRefusalProof++;
            if (ProductVerdict(model, current, candidate) < 0.999) refused.Add(candidate);
        }
        refusalProofRows.Add(Obj(
            ("строка", rowId),
            ("плечо", arm),
            ("текущий_шаг", StepLabel(current)),
            ("спрошено_обозначений", trainVocabulary.Count),
            ("отказано_на_всех", refused.Count == trainVocabulary.Count)));
    }

    var counters = new Dictionary<string, object?>();
    foreach (var kv in order) counters[StepLabel(kv.Key)] = kv.Value;

    var row = Obj(
        ("строка", rowId),
        ("панель", panel),
        ("плечо", arm),
        ("в_назначенном_бюджете", inBudget),
        ("группа", GroupName(project)),
        ("файл_источник", sourceFile),
        ("проект", project),
        ("текущий_шаг", StepLabel(current)),
        ("эталон", StepLabel(expected)),
        ("текущий_шаг_в_словаре_обучения", trainVocabulary.Contains(current)),
        ("запись_в_памяти_есть", hasEntry),
        ("счётчики_в_порядке_записи", counters),
        ("предсказано", hasEntry ? StepLabel(predicted) : "ОТКАЗ: записи нет"),
        ("как_выбрано", !hasEntry
            ? "записи нет — отказ"
            : tie ? "ничья по счётчикам; остался первый записанный"
                  : "наибольший счётчик"),
        ("перевес_над_вторым", hasEntry ? bestCount - runnerUp : 0),
        ("ничья", tie),
        ("верно_по_продуктовому_потребителю", correctByProduct),
        ("предсказание_получено_без_эталона", true),
        ("читатель_состояния_совпал_с_продуктом", readerMatchesProduct),
        ("согласованность_вердикта_и_читателя",
            correctByProduct == (hasEntry && predicted == expected)),
        ("эталон_передан_писателю_памяти", false));
    predictions.Add(row);
    return row;
}

string GroupName(string project) => project switch
{
    "A" => "взвешенная (файлы f1,f2 — проект A)",
    "B" => "невзвешенная (файлы f3,f4 — проект B)",
    _ => "вне групп",
};

// The cold examination panel is 4 predictions within the budget.
foreach (var e in examRows)
    Predict(coldModel, "холодная память", "экзамен", "cold-" + e.Id, e.SourceFile, e.Project,
        e.Current, e.Expected, inBudget: true);

// The cold panel of controls on the training rows is above the budget.
for (int i = 0; i < pairRows.Count; i++)
{
    var p = pairRows[i];
    Predict(coldModel, "холодная память", "контроль_на_обучающих_строках",
        $"cold-c{i + 1:00}", p.FileId, p.Project, p.Current, p.Next, inBudget: false);
}

var coldStateDump = DumpState(coldModel);

// ── Arm A: the weight 1 for every pair ──────────────────────────────────────────
var armA = Build(presentationsA);
RunArm("A", armA);

// ── Arm B: the weight 3 for the pairs of files f1 and f2 ───────────────────────────────────
var armB = Build(presentationsB);
RunArm("B", armB);

void RunArm(string arm, Dictionary<int, Dictionary<int, int>> model)
{
    foreach (var e in examRows)
        Predict(model, arm, "экзамен", $"{arm}-{e.Id}", e.SourceFile, e.Project,
            e.Current, e.Expected, inBudget: true);
    for (int i = 0; i < pairRows.Count; i++)
    {
        var p = pairRows[i];
        Predict(model, arm, "контроль_на_обучающих_строках", $"{arm}-c{i + 1:00}",
            p.FileId, p.Project, p.Current, p.Next, inBudget: true);
    }
}

// ── Words outside the vocabulary: an over-budget probe, one per arm ────────────
const int outOfVocabularyStep = 6;
Predict(armA, "A", "вне_словаря", "A-oov", "нет (придуманное обозначение)", "нет",
    outOfVocabularyStep, 0, inBudget: false);
Predict(armB, "B", "вне_словаря", "B-oov", "нет (придуманное обозначение)", "нет",
    outOfVocabularyStep, 0, inBudget: false);

// ── The mass of the weights: a direct check by a number over the state itself ───────────────
int MassOf(Dictionary<int, Dictionary<int, int>> model)
{
    int sum = 0;
    foreach (var outer in model.Values) foreach (var v in outer.Values) sum += v;
    return sum;
}
var massA = MassOf(armA);
var massB = MassOf(armB);

// ── The table of the conflict by files ───────────────────────────────────────────
var conflictRows = new List<Dictionary<string, object?>>();
foreach (var current in trainVocabulary)
{
    var contributions = new List<Dictionary<string, object?>>();
    var filesSeen = new List<string>();
    foreach (var file in trainFiles)
    {
        var fromThisFile = pairRows.FindAll(r => r.FileId == file.Id && r.Current == current);
        if (fromThisFile.Count == 0) continue;
        var targets = new SortedSet<int>();
        foreach (var r in fromThisFile) targets.Add(r.Next);
        foreach (var target in targets)
        {
            int times = fromThisFile.FindAll(r => r.Next == target).Count;
            contributions.Add(Obj(
                ("файл", file.Id),
                ("проект", file.Project),
                ("группа", GroupName(file.Project)),
                ("записанный_переход", $"{StepLabel(current)} → {StepLabel(target)}"),
                ("вес_пары_в_плече_A", 1),
                ("вес_пары_в_плече_B", file.Weighted ? 3 : 1),
                ("предъявлений_в_плече_A", times),
                ("предъявлений_в_плече_B", times * (file.Weighted ? 3 : 1))));
        }
        filesSeen.Add(file.Id);
    }

    var a = Describe(armA, current);
    var b = Describe(armB, current);
    conflictRows.Add(Obj(
        ("текущий_шаг", StepLabel(current)),
        ("файлов_записало_этот_шаг", filesSeen.Count),
        ("конфликт_между_файлами", filesSeen.Count > 1),
        ("записи_по_файлам", contributions),
        ("плечо_A", a),
        ("плечо_B", b),
        ("победитель_сменился_от_веса", (string?)a["победитель"] != (string?)b["победитель"])));
}

Dictionary<string, object?> Describe(Dictionary<int, Dictionary<int, int>> model, int current)
{
    var counters = new Dictionary<string, object?>();
    int predicted = -1, bestCount = int.MinValue, runnerUp = 0, atBest = 0;
    if (model.TryGetValue(current, out var inner))
    {
        foreach (var kv in inner)
        {
            counters[StepLabel(kv.Key)] = kv.Value;
            if (kv.Value > bestCount) { bestCount = kv.Value; predicted = kv.Key; }
        }
        foreach (var kv in inner)
        {
            if (kv.Key != predicted && kv.Value > runnerUp) runnerUp = kv.Value;
            if (kv.Value == bestCount) atBest++;
        }
    }
    return Obj(
        ("счётчики_в_порядке_записи", counters),
        ("победитель", predicted < 0 ? "нет записи" : StepLabel(predicted)),
        ("перевес_над_вторым", predicted < 0 ? 0 : bestCount - runnerUp),
        ("ничья", atBest > 1),
        ("чем_решено", predicted < 0
            ? "нет записи"
            : atBest > 1 ? "ничья по счётчикам — решил порядок записи файлов"
                         : "перевес счётчика"));
}

// ── The summaries by groups and the limit of a constant answer ─────────────────────────
Dictionary<string, object?> Tally(string panel, string arm, string? group)
{
    int total = 0, right = 0;
    var targets = new List<int>();
    foreach (var row in predictions)
    {
        if ((string?)row["панель"] != panel) continue;
        if ((string?)row["плечо"] != arm) continue;
        if (group is not null && (string?)row["группа"] != group) continue;
        total++;
        if ((bool)row["верно_по_продуктовому_потребителю"]!) right++;
        targets.Add(ExpectedCodeOf(row));
    }
    var ceiling = ConstantCeiling(targets);
    return Obj(
        ("всего", total),
        ("верно", right),
        ("предел_постоянного_ответа", ceiling.Best),
        ("постоянный_ответ_с_пределом", ceiling.Label < 0 ? "нет" : StepLabel(ceiling.Label)),
        ("предел_превышен", total > 0 && right > ceiling.Best),
        ("на_пределе_ровно", total > 0 && right == ceiling.Best));
}

int ExpectedCodeOf(Dictionary<string, object?> row)
{
    var text = (string)row["эталон"]!;
    return int.Parse(text.Split(' ')[0], CultureInfo.InvariantCulture);
}

(int Best, int Label) ConstantCeiling(List<int> targets)
{
    int best = 0, label = -1;
    foreach (var candidate in trainVocabulary)
    {
        int hits = targets.FindAll(t => t == candidate).Count;
        if (hits > best) { best = hits; label = candidate; }
    }
    return (best, label);
}

var weightedGroup = GroupName("A");
var unweightedGroup = GroupName("B");

var groupTable = Obj(
    ("пояснение", "взвешенная группа — файлы f1 и f2 (проект A), им в плече B дан вес 3; невзвешенная группа — файлы f3 и f4 (проект B), вес 1 в обоих плечах"),
    ("экзамен", Obj(
        ("взвешенная_до", Tally("экзамен", "холодная память", weightedGroup)),
        ("взвешенная_после_A", Tally("экзамен", "A", weightedGroup)),
        ("взвешенная_после_B", Tally("экзамен", "B", weightedGroup)),
        ("невзвешенная_до", Tally("экзамен", "холодная память", unweightedGroup)),
        ("невзвешенная_после_A", Tally("экзамен", "A", unweightedGroup)),
        ("невзвешенная_после_B", Tally("экзамен", "B", unweightedGroup)),
        ("общая_до", Tally("экзамен", "холодная память", null)),
        ("общая_после_A", Tally("экзамен", "A", null)),
        ("общая_после_B", Tally("экзамен", "B", null)))),
    ("контроли_на_обучающих_строках", Obj(
        ("взвешенная_до", Tally("контроль_на_обучающих_строках", "холодная память", weightedGroup)),
        ("взвешенная_после_A", Tally("контроль_на_обучающих_строках", "A", weightedGroup)),
        ("взвешенная_после_B", Tally("контроль_на_обучающих_строках", "B", weightedGroup)),
        ("невзвешенная_до", Tally("контроль_на_обучающих_строках", "холодная память", unweightedGroup)),
        ("невзвешенная_после_A", Tally("контроль_на_обучающих_строках", "A", unweightedGroup)),
        ("невзвешенная_после_B", Tally("контроль_на_обучающих_строках", "B", unweightedGroup)),
        ("общая_до", Tally("контроль_на_обучающих_строках", "холодная память", null)),
        ("общая_после_A", Tally("контроль_на_обучающих_строках", "A", null)),
        ("общая_после_B", Tally("контроль_на_обучающих_строках", "B", null)))));

// An exact return of what was learned: a mark with a justification for every control.
var trainControlNotes = new List<Dictionary<string, object?>>();
foreach (var row in predictions)
{
    if ((string?)row["панель"] != "контроль_на_обучающих_строках") continue;
    if ((string?)row["плечо"] == "холодная память") continue;
    var right = (bool)row["верно_по_продуктовому_потребителю"]!;
    trainControlNotes.Add(Obj(
        ("строка", row["строка"]),
        ("плечо", row["плечо"]),
        ("файл_источник", row["файл_источник"]),
        ("группа", row["группа"]),
        ("верно", right),
        ("точный_возврат_выученного", right),
        ("обоснование_пометки", right
            ? "это именно точный возврат, а не обобщение: обозначение текущего шага то же самое, что в обучении, и записанный для него следующий шаг оказался наибольшим счётчиком. Ключ памяти совпадает с обучающим ключом буква в букву"
            : "возврата нет: у этого обозначения текущего шага в памяти лежит переход из другого файла с не меньшим счётчиком, и он перебивает запись этого файла. Память глобальна по обозначению шага и не хранит, из какого файла пришёл переход")));
}

// The divergences between the arms for every prediction.
int disagreements = 0;
var disagreementRows = new List<Dictionary<string, object?>>();
foreach (var e in examRows) CompareArms("экзамен", "A-" + e.Id, "B-" + e.Id);
for (int i = 0; i < pairRows.Count; i++)
    CompareArms("контроль_на_обучающих_строках", $"A-c{i + 1:00}", $"B-c{i + 1:00}");

void CompareArms(string panel, string idA, string idB)
{
    var ra = predictions.Find(r => (string?)r["строка"] == idA)!;
    var rb = predictions.Find(r => (string?)r["строка"] == idB)!;
    var same = (string?)ra["предсказано"] == (string?)rb["предсказано"];
    if (!same) disagreements++;
    disagreementRows.Add(Obj(
        ("панель", panel),
        ("строка_A", idA),
        ("строка_B", idB),
        ("группа", ra["группа"]),
        ("предсказано_A", ra["предсказано"]),
        ("предсказано_B", rb["предсказано"]),
        ("перевес_A", ra["перевес_над_вторым"]),
        ("перевес_B", rb["перевес_над_вторым"]),
        ("ничья_A", ra["ничья"]),
        ("ничья_B", rb["ничья"]),
        ("решение_разошлось", !same)));
}

// The refusals: by separate numbers, without mixing them with errors.
int refusalsOutOfVocabulary = 0, refusalsNoEntryInVocabulary = 0, wrongAnswers = 0;
foreach (var row in predictions)
{
    var hasEntry = (bool)row["запись_в_памяти_есть"]!;
    var inVocab = (bool)row["текущий_шаг_в_словаре_обучения"]!;
    var right = (bool)row["верно_по_продуктовому_потребителю"]!;
    if (!hasEntry && !inVocab) refusalsOutOfVocabulary++;
    else if (!hasEntry) refusalsNoEntryInVocabulary++;
    else if (!right) wrongAnswers++;
}

// ── The protection from an empty run ─────────────────────────────────────────────
var expectedCounts = Obj(
    ("предъявлений_в_плече_A", 12),
    ("предъявлений_в_плече_B", 24),
    ("масса_весов_A", 12),
    ("масса_весов_B", 24),
    ("обращений_к_писателю_памяти", 3),
    ("бюджетных_предсказаний", 36),
    ("сверхбюджетных_предсказаний", 14),
    ("подтверждающих_обращений_к_потребителю", 32),
    ("обращений_доказательства_отказа", 108),
    ("чтений_состояния", 50),
    ("эталон_передан_писателю_памяти_раз", 0));
var actualCounts = Obj(
    ("предъявлений_в_плече_A", presentationsA.Count),
    ("предъявлений_в_плече_B", presentationsB.Count),
    ("масса_весов_A", massA),
    ("масса_весов_B", massB),
    ("обращений_к_писателю_памяти", callsBuildBigram),
    ("бюджетных_предсказаний", callsEvaluateBudget),
    ("сверхбюджетных_предсказаний", callsEvaluateOverBudget),
    ("подтверждающих_обращений_к_потребителю", callsEvaluateConfirm),
    ("обращений_доказательства_отказа", callsEvaluateRefusalProof),
    ("чтений_состояния", stateReadouts),
    ("эталон_передан_писателю_памяти_раз", goldGivenToLearner));

var guardMismatches = new List<string>();
foreach (var key in expectedCounts.Keys)
{
    var want = Convert.ToInt32(expectedCounts[key], CultureInfo.InvariantCulture);
    var got = Convert.ToInt32(actualCounts[key], CultureInfo.InvariantCulture);
    if (want != got) guardMismatches.Add($"{key}: ожидалось {want}, фактически {got}");
    if (want != 0 && got == 0) guardMismatches.Add($"{key}: ноль обращений");
}

bool readerAlwaysMatched = true, verdictAlwaysConsistent = true, refusalAlwaysProven = true;
foreach (var row in predictions)
{
    if (row["читатель_состояния_совпал_с_продуктом"] is bool m && !m) readerAlwaysMatched = false;
    if (!(bool)row["согласованность_вердикта_и_читателя"]!) verdictAlwaysConsistent = false;
}
foreach (var row in refusalProofRows)
    if (!(bool)row["отказано_на_всех"]!) refusalAlwaysProven = false;
if (!readerAlwaysMatched) guardMismatches.Add("читатель состояния разошёлся с продуктовым потребителем");
if (!verdictAlwaysConsistent) guardMismatches.Add("вердикт продукта не согласуется с ответом читателя состояния");
if (!refusalAlwaysProven) guardMismatches.Add("отказ доказан не на всех обозначениях словаря");

// ── Saving the raw states and the summaries ───────────────────────────────────
var armADump = DumpState(armA);
var armBDump = DumpState(armB);
var emptyDump = DumpState(new Dictionary<int, Dictionary<int, int>>());

WriteLf(ResultRoot + "/states/cold-before-fit.json", Json(coldStateDump));
WriteLf(ResultRoot + "/states/arm-a-before-fit.json", Json(emptyDump));
WriteLf(ResultRoot + "/states/arm-a-after-fit.json", Json(armADump));
WriteLf(ResultRoot + "/states/arm-b-before-fit.json", Json(emptyDump));
WriteLf(ResultRoot + "/states/arm-b-after-fit.json", Json(armBDump));

Dictionary<string, object?> DumpState(Dictionary<int, Dictionary<int, int>> model)
{
    var entries = new List<Dictionary<string, object?>>();
    int mass = 0;
    foreach (var outer in model)
    {
        var inner = new List<Dictionary<string, object?>>();
        foreach (var kv in outer.Value)
        {
            inner.Add(Obj(("следующий_шаг", StepLabel(kv.Key)), ("счётчик", kv.Value)));
            mass += kv.Value;
        }
        entries.Add(Obj(
            ("текущий_шаг", StepLabel(outer.Key)),
            ("цели_в_порядке_записи", inner)));
    }
    var canonical = Json(entries);
    return Obj(
        ("замечание", "это своя сериализация счётчиков и ключей: у продуктового механизма собственного сохранения нет вовсе — таблица живёт только внутри вызова и после него теряется"),
        ("ключей_текущего_шага", model.Count),
        ("масса_весов_суммой_счётчиков", mass),
        ("отпечаток_состояния_sha256", Sha256OfText(canonical)),
        ("записи", entries));
}

WriteLf(ResultRoot + "/before.json", Json(Obj(
    ("опыт", "P46-PRIMARY-01"),
    ("подслучай", "P46.1"),
    ("профиль_проверки", "D07 «Выбор намерения и маршрута»; назначен архитектором родительской сессии"),
    ("чем_механизм_является_на_деле", "взвешенная частота переходов: таблица счётчиков «текущий шаг → следующий шаг», ответ — наибольший счётчик. Пар «лучше/хуже», отвергаемой стороны и запаса вознаграждения здесь нет"),
    ("старое_имя_в_коде", "E29DpoPairValue — цитата имени, не описание механизма"),
    ("словарь_набора", stepNames.ToDictionary(k => k.Key.ToString(CultureInfo.InvariantCulture), v => (object?)$"{v.Value} — {stepHuman[v.Key]}")),
    ("словарь_только_из_обучающего_набора", trainVocabulary),
    ("обучающие_файлы", trainFiles.Select(f => Obj(
        ("файл", f.Id), ("проект", f.Project), ("шаги", f.Steps),
        ("вес_в_плече_A", 1), ("вес_в_плече_B", f.Weighted ? 3 : 1),
        ("группа", GroupName(f.Project)))).ToList()),
    ("пары_переходов", pairRows.Select(p => Obj(
        ("файл", p.FileId), ("проект", p.Project),
        ("переход", $"{StepLabel(p.Current)} → {StepLabel(p.Next)}"),
        ("номер_в_файле", p.Position))).ToList()),
    ("экзаменационные_запросы", examRows.Select(e => Obj(
        ("строка", e.Id), ("файл_источник", e.SourceFile), ("проект", e.Project),
        ("текущий_шаг", StepLabel(e.Current)), ("эталон", StepLabel(e.Expected)),
        ("группа", GroupName(e.Project)))).ToList()),
    ("холодное_состояние", coldStateDump),
    ("холодные_предсказания", predictions.FindAll(r => (string?)r["плечо"] == "холодная память")))));

WriteLf(ResultRoot + "/arms.json", Json(Obj(
    ("плечо_A", Obj(
        ("фактор", "вес 1 у каждой из двенадцати пар"),
        ("предъявлений", presentationsA.Count),
        ("масса_весов", massA),
        ("состояние_до_подгонки", emptyDump),
        ("состояние_после_подгонки", armADump))),
    ("плечо_B", Obj(
        ("фактор", "вес 3 у пар файлов f1 и f2, вес 1 у пар файлов f3 и f4"),
        ("форма_взвешивания", "та же, что в продукте: общий список пар, затем список выбранных файлов ещё дважды поверх"),
        ("предъявлений", presentationsB.Count),
        ("масса_весов", massB),
        ("состояние_до_подгонки", emptyDump),
        ("состояние_после_подгонки", armBDump))),
    ("все_предсказания", predictions),
    ("расхождения_между_плечами", disagreementRows),
    ("доказательство_отказа", refusalProofRows))));

var metrics = Obj(
    ("опыт", "P46-PRIMARY-01"),
    ("подслучай", "P46.1"),
    ("профиль_проверки", "D07 «Выбор намерения и маршрута»"),
    ("чем_механизм_является_на_деле", Obj(
        ("название_в_отчёте", "взвешенная частота переходов"),
        ("имя_в_коде", "E29DpoPairValue"),
        ("почему_имя_вводит_в_заблуждение", "в коде нет ни принимаемой, ни отвергаемой стороны пары, нет запаса вознаграждения и нет отбора предпочтений; есть прибавление единицы к счётчику и выбор наибольшего счётчика"),
        ("обучение_предпочтению_заявляется", false))),
    ("таблица_по_группам", groupTable),
    ("конфликт_переходов_по_файлам", conflictRows),
    ("расхождений_решения_между_плечами", disagreements),
    ("всего_пар_сравнения_плеч", disagreementRows.Count),
    ("контроли_на_обучающих_строках", trainControlNotes),
    ("отказы", Obj(
        ("вне_словаря_обучения", refusalsOutOfVocabulary),
        ("в_словаре_но_записи_в_памяти_нет", refusalsNoEntryInVocabulary),
        ("ошибочные_ответы_не_отказы", wrongAnswers),
        ("замечание", "отказы считаны отдельным числом и с ошибками не смешаны"))),
    ("масса_весов", Obj(
        ("назначено_A", 12), ("фактически_A", massA), ("сошлось_A", massA == 12),
        ("назначено_B", 24), ("фактически_B", massB), ("сошлось_B", massB == 24))),
    ("бюджет", Obj(
        ("назначено_предъявлений_пар", 24),
        ("как_прочитано", "24 — это предел на плечо; у плеча B ровно 24, у плеча A 12, суммой по двум плечам 36"),
        ("фактически_предъявлений_A", presentationsA.Count),
        ("фактически_предъявлений_B", presentationsB.Count),
        ("назначено_предсказаний", 36),
        ("фактически_бюджетных_предсказаний", callsEvaluateBudget),
        ("сверхбюджетные_группы", new List<Dictionary<string, object?>>
        {
            Obj(("группа", "холодная панель контролей на обучающих строках"),
                ("предсказаний", 12),
                ("почему_обязательна", "договор 30 требует измерить поведение до обучения; бюджетная строка даёт только 4 холодных наблюдения, и они израсходованы на экзаменационную панель. Без этого «9 из 12 после» не отличается от «так было всегда»")),
            Obj(("группа", "проба слова вне словаря"),
                ("предсказаний", 2),
                ("почему_обязательна", "карточка требует считать отказы по словам вне словаря отдельным числом, а на назначенной панели ни одного такого обозначения нет: без пробы правило отказа не исполняется ни разу")),
            Obj(("группа", "подтверждение читателя состояния продуктовым потребителем"),
                ("обращений", callsEvaluateConfirm),
                ("почему_обязательна", "продуктовый потребитель возвращает только долю правильных ответов, а карточка требует запись по каждому предсказанию и таблицу конфликта по файлам. Чтобы названный следующий шаг был фактом продукта, а не моим пересказом, тот же потребитель спрошен про ответ читателя")),
            Obj(("группа", "доказательство отказа на всех обозначениях словаря"),
                ("обращений", callsEvaluateRefusalProof),
                ("почему_обязательна", "отказ обязан быть измеренным, а не выведенным: для каждой строки без записи в памяти продуктовый потребитель спрошен про все шесть обозначений и отказал на каждом")),
        }),
        ("дефект_постановки", "бюджетная строка карточки считает предъявления пар и предсказания, но не предусматривает ни одной операции под собственные обязательные контроли карточки и договоров 30 и 32. Это двенадцатая карточка подряд с тем же дефектом"))),
    ("защита_от_пустого_прогона", Obj(
        ("ожидалось", expectedCounts),
        ("фактически", actualCounts),
        ("несовпадений", guardMismatches),
        ("пройдена", guardMismatches.Count == 0))),
    ("ресурсы", Obj(
        ("рабочая_часть_прогона_мс", Math.Round(processStopwatch.Elapsed.TotalMilliseconds, 4)),
        ("процессорное_время_мс", Math.Round(Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds, 4)),
        ("пик_рабочего_набора_байт", Process.GetCurrentProcess().PeakWorkingSet64),
        ("замечание", "разницу во времени между плечами фактору приписывать нельзя: холодные наблюдения идут первыми и несут разовые затраты первого исполнения, а сами плечи стоят заведомо меньше разрешающей способности замера"))),
    ("граница_вывода", new List<string>
    {
        "измерено только на назначенной панели SEQ-CODE: двенадцать пар переходов, четыре экзаменационных запроса, двенадцать контролей на обучающих строках",
        "экзаменационные файлы t1..t4 действительно другие, но ключ памяти — только обозначение текущего шага, поэтому ни один экзаменационный запрос не создаёт нового ключа: обобщение на незнакомый ключ этой панелью не проверяется вовсе",
        "вывод относится к весу 3 против веса 1 при неизменных порядке и метках; другие значения веса не проверялись",
        "остальные подслучаи карточки P46 не затрагивались",
    }));

WriteLf(ResultRoot + "/metrics.json", Json(metrics));

WriteLf(ResultRoot + "/after.json", Json(Obj(
    ("плечо_A_после_подгонки", armADump),
    ("плечо_B_после_подгонки", armBDump),
    ("отпечаток_состояния_изменился_A", (string?)armADump["отпечаток_состояния_sha256"] != (string?)emptyDump["отпечаток_состояния_sha256"]),
    ("отпечаток_состояния_изменился_B", (string?)armBDump["отпечаток_состояния_sha256"] != (string?)emptyDump["отпечаток_состояния_sha256"]),
    ("состояния_плеч_различаются", (string?)armADump["отпечаток_состояния_sha256"] != (string?)armBDump["отпечаток_состояния_sha256"]),
    ("предсказания_плеч_различаются", disagreements > 0),
    ("собственного_сохранения_у_механизма_нет", "продуктовый механизм не имеет ни снимка, ни вывоза, ни ввоза, ни указателя: таблица счётчиков создаётся внутри вызова и теряется вместе с ним. Сериализация состояния в этом опыте — своя"))));

Console.WriteLine($"обращений к писателю памяти: {callsBuildBigram}");
Console.WriteLine($"предсказаний в бюджете: {callsEvaluateBudget}, сверх бюджета: {callsEvaluateOverBudget}");
Console.WriteLine($"масса весов: плечо A {massA}, плечо B {massB}");
Console.WriteLine($"расхождений решения между плечами: {disagreements} из {disagreementRows.Count}");
Console.WriteLine($"отказы: вне словаря {refusalsOutOfVocabulary}, записи нет {refusalsNoEntryInVocabulary}; ошибочных ответов {wrongAnswers}");

if (guardMismatches.Count > 0)
{
    Console.WriteLine("ОСТАНОВКА: защита от пустого прогона не пройдена:");
    foreach (var m in guardMismatches) Console.WriteLine("  " + m);
    return 9;
}

Console.WriteLine("защита от пустого прогона пройдена");
return 0;

// ── Auxiliary ───────────────────────────────────────────────────────
static Dictionary<string, object?> Obj(params (string Key, object? Value)[] items)
{
    var d = new Dictionary<string, object?>();
    foreach (var (k, v) in items) d[k] = v;
    return d;
}

string Json(object? value) => JsonSerializer.Serialize(value, jsonOptions);

static void WriteLf(string path, string text)
{
    var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
    if (!normalized.EndsWith("\n", StringComparison.Ordinal)) normalized += "\n";
    File.WriteAllText(path, normalized, new UTF8Encoding(false));
}

static string Sha256OfFile(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}

static string Sha256OfText(string text) =>
    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

sealed record TrainFile(string Id, string Project, int[] Steps, bool Weighted);
sealed record PairRow(string FileId, string Project, bool Weighted, int Current, int Next, int Position);
sealed record ExamRow(string Id, string SourceFile, string Project, int Current, int Expected);
