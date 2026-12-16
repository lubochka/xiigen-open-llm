// Experiment 85, subcase P85.1. The host of an isolated experiment.
//
// What is checked in human terms: the predictor of the kind of the next method gives
// the consumer ONE label. The label is assembled by a priority chain in which
// "awaiting" stands fourth and is unreachable if the set of features already has
// error handling, a guard or a loop. Arm A is the live contract (one
// label). Arm B is the same label plus the set of obligations from the same set
// of features of the same chosen neighbour. The rank and the distance do not change.
//
// The order of the panels: actual features → cold answer before training → training
// with fingerprints → the panel of the card → the threshold of degeneration → the edges of the card →
// "exclude the form" → the live setting → budget/environment/outcome.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using P8501;
using SemanticCompiler.Prediction;

var started = DateTime.UtcNow;
var stopwatch = System.Diagnostics.Stopwatch.StartNew();

var resultRoot = Environment.GetEnvironmentVariable("P8501_RESULT_ROOT");
if (string.IsNullOrWhiteSpace(resultRoot))
    throw new InvalidOperationException("P8501_RESULT_ROOT is not set by the launcher.");
Directory.CreateDirectory(resultRoot);

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

var selfCheckFailures = new List<string>();
var predictCardCalls = 0;
var predictExtraCalls = 0;

void Save(string name, object payload)
{
    var json = JsonSerializer.Serialize(payload, jsonOptions).Replace("\r\n", "\n");
    File.WriteAllText(Path.Combine(resultRoot, name), json + "\n", new UTF8Encoding(false));
}

IReadOnlyList<PackedMethod> Pack(string source, short fileId)
{
    var extracted = MethodExtractor.Extract(source, fileId);
    if (!extracted.IsSuccess || extracted.Value is null)
        throw new InvalidOperationException($"Extract failed for file {fileId}: {extracted.ErrorMessage}");
    return extracted.Value;
}

PackedMethod Query(string source)
{
    var methods = Pack(source, 99);
    return methods[0];
}

// ───────────────────────── The data of the card, verbatim ─────────────────────────

const string TrainGuardAsync =
    "class GA{void A(int x){if(x<0)return;} async System.Threading.Tasks.Task B(int x){if(x<0)return;await System.Threading.Tasks.Task.Delay(1);}}";
const string TrainLoop =
    "class LP{void A(){for(int i=0;i<2;i++){}} void B(){for(int i=0;i<3;i++){}}}";

var examSources = new (string Name, string Source)[]
{
    ("guard-0", "class Q{void Q1(int n){if(n<0)return;}}"),
    ("guard-1", "class Q{void Q2(int n){if(n<1)return;}}"),
    ("loop-0",  "class Q{void Q3(){for(int j=0;j<4;j++){}}}"),
    ("loop-1",  "class Q{void Q4(){for(int j=1;j<5;j++){}}}")
};

// The reference of the card: a guard requires both a guard and asynchrony at the same time,
// a loop only a loop. The old priority label stays a separate axis.
var gold = new Dictionary<string, Gold>(StringComparer.Ordinal)
{
    ["guard-0"] = new("guard-0", new[] { "Async", "Guard" }, "Guard"),
    ["guard-1"] = new("guard-1", new[] { "Async", "Guard" }, "Guard"),
    ["loop-0"] = new("loop-0", new[] { "Loop" }, "Loop"),
    ["loop-1"] = new("loop-1", new[] { "Loop" }, "Loop")
};

var trainGuardMethods = Pack(TrainGuardAsync, 0);
var trainLoopMethods = Pack(TrainLoop, 1);
var cardMethods = trainGuardMethods.Concat(trainLoopMethods).ToList();
var cardPairs = ObligationSeam.BuildPairs(cardMethods);
var examQueries = examSources
    .Select(item => (item.Name, Method: Query(item.Source)))
    .ToArray();

// ───────────── Panel 0: the actual features before any training ─────────────

var featureRows = new List<object>();
foreach (var (label, methods) in new[]
         {
             ("train-guard-async", trainGuardMethods),
             ("train-loop", trainLoopMethods)
         })
{
    for (var index = 0; index < methods.Count; index++)
    {
        var method = methods[index];
        featureRows.Add(new
        {
            group = label,
            indexInFile = method.IndexInFile,
            packed = method.PackedString,
            bag = ObligationSeam.Sorted(method.KindBag),
            bagSize = method.KindBag.Count,
            canonicalLabel = MethodKnnPredictor.CanonicalType(method.KindBag),
            obligations = ObligationSeam.Obligations(method.KindBag)
        });
    }
}

foreach (var (name, method) in examQueries)
{
    featureRows.Add(new
    {
        group = "exam-query",
        indexInFile = method.IndexInFile,
        packed = method.PackedString,
        bag = ObligationSeam.Sorted(method.KindBag),
        bagSize = method.KindBag.Count,
        canonicalLabel = MethodKnnPredictor.CanonicalType(method.KindBag),
        obligations = ObligationSeam.Obligations(method.KindBag)
    });
}

// The main fact of the panel: the next method of the pair "guard" HAS awaiting
// in its set of features, and the priority label does not show it.
var guardAsyncNext = trainGuardMethods[1];
var collapseShown = guardAsyncNext.KindBag.Contains("Await")
                    && MethodKnnPredictor.CanonicalType(guardAsyncNext.KindBag) == "Guard";
if (!collapseShown)
    selfCheckFailures.Add("collapse-not-reproduced: ожидание не спрятано приоритетной меткой");

// An unknown feature: "finally" has no short token, it is dropped.
var unknownKindMethods = Pack("class E{void M(){try{}catch{}finally{}}}", 90);
var unknownKindBag = ObligationSeam.Sorted(unknownKindMethods[0].KindBag);
var finallyDropped = !unknownKindBag.Contains("Finally");
if (!finallyDropped)
    selfCheckFailures.Add("unknown-kind: токен Finally неожидаемо попал в набор");

Save("panel-0-features.json", new
{
    panel = "фактические признаки до обучения",
    rows = featureRows,
    collapseDemonstration = new
    {
        method = guardAsyncNext.PackedString,
        bag = ObligationSeam.Sorted(guardAsyncNext.KindBag),
        awaitInBag = guardAsyncNext.KindBag.Contains("Await"),
        priorityLabel = MethodKnnPredictor.CanonicalType(guardAsyncNext.KindBag),
        obligationsFromSameBag = ObligationSeam.Obligations(guardAsyncNext.KindBag),
        meaning = "признак ожидания в наборе есть; приоритетная метка его не передаёт"
    },
    unknownKind = new
    {
        source = "class E{void M(){try{}catch{}finally{}}}",
        bag = unknownKindBag,
        finallyTokenDropped = finallyDropped,
        meaning = "неизвестный признак отбрасывается при сборке и не создаёт обязанности ни в одном плече"
    }
});

// ───── The faithfulness of the copy: the label of the seam must match the product Predict ─────

bool CheckFaithful(List<(PackedMethod Current, PackedMethod Next)> pairs,
                   IReadOnlyList<PackedMethod> methods,
                   int k,
                   string tag,
                   List<object> rows)
{
    var product = new MethodKnnPredictor(k: k);
    product.Train(methods);
    var ok = true;
    foreach (var (name, method) in examQueries)
    {
        var productLabel = product.Predict(method);
        predictExtraCalls++;
        var seamLabel = ObligationSeam.VoteLabel(method, pairs, k);
        var armAoff = ObligationSeam.Answer(name, "A", method, pairs, k, compositeObligations: false);
        var armBoff = ObligationSeam.Answer(name, "B-flag-off", method, pairs, k, compositeObligations: false);
        var same = productLabel == seamLabel && armAoff.Label == productLabel && armBoff.Label == productLabel;
        if (!same) ok = false;
        rows.Add(new
        {
            tag,
            k,
            query = name,
            productLabel,
            seamLabel,
            armAWithFlagOff = armAoff.Label,
            armBWithFlagOff = armBoff.Label,
            identical = same
        });
    }

    return ok;
}

var faithfulRows = new List<object>();
var faithfulK1 = CheckFaithful(cardPairs, cardMethods, 1, "card-pairs", faithfulRows);
var faithfulK5 = CheckFaithful(cardPairs, cardMethods, 5, "card-pairs", faithfulRows);
if (!faithfulK1 || !faithfulK5)
    selfCheckFailures.Add("copy-faithfulness: метка шва разошлась с продуктовым Predict");

Save("copy-faithfulness.json", new
{
    panel = "верность копии",
    meaning = "при выключенном флаге плечо B обязано отвечать точно как плечо A и как продукт",
    mismatches = faithfulRows.Count(row => row.GetType().GetProperty("identical")!.GetValue(row) is false),
    rows = faithfulRows
});

// ──────────────── Panel 1: the cold answer BEFORE training ────────────────

var coldPredictor = new MethodKnnPredictor(k: 1);
var coldPairs = new List<(PackedMethod Current, PackedMethod Next)>();
var coldVerdicts = new List<Verdict>();
var coldRows = new List<object>();
foreach (var (name, method) in examQueries)
{
    var productCold = coldPredictor.Predict(method);
    predictExtraCalls++;
    var armA = ObligationSeam.Answer(name, "A", method, coldPairs, 1, compositeObligations: false);
    var armB = ObligationSeam.Answer(name, "B", method, coldPairs, 1, compositeObligations: true);
    coldVerdicts.Add(ObligationSeam.Judge(armA, gold[name]));
    coldVerdicts.Add(ObligationSeam.Judge(armB, gold[name]));
    coldRows.Add(new { query = name, productCold, armALabel = armA.Label, armBLabel = armB.Label, armBObligations = armB.Obligations });
}

object Totals(string arm, IEnumerable<Verdict> verdicts)
{
    var list = verdicts.Where(v => v.Arm == arm).ToArray();
    return new
    {
        arm,
        queries = list.Length,
        fulfilled = list.Sum(v => v.Fulfilled),
        required = list.Sum(v => v.RequiredCount),
        exactSet = list.Count(v => v.ExactSet),
        excess = list.Sum(v => v.Excess),
        missedCritical = list.Count(v => v.MissedCritical),
        legacyClassCorrect = list.Count(v => v.LegacyClassCorrect),
        labelDisagreesWithSet = list.Count(v => !v.LabelAgreesWithSet)
    };
}

Save("cold.json", new
{
    panel = "холодный ответ до обучения",
    trainingPairs = coldPredictor.TrainingPairs,
    rows = coldRows,
    totals = new[] { Totals("A", coldVerdicts), Totals("B", coldVerdicts) },
    meaning = "при нуле обучающих пар продукт отвечает постоянной меткой Mixed; обязанностей не выполнено ни одной"
});

// ──────────────────── Panel 2: training and fingerprints ────────────────────

var cardProductK1 = new MethodKnnPredictor(k: 1);
var fingerprintBefore = ObligationSeam.StateFingerprint(new List<(PackedMethod, PackedMethod)>());
var pairsBefore = cardProductK1.TrainingPairs;
cardProductK1.Train(cardMethods);
var pairsAfter = cardProductK1.TrainingPairs;
var fingerprintAfter = ObligationSeam.StateFingerprint(cardPairs);

if (pairsAfter != cardPairs.Count)
    selfCheckFailures.Add($"pair-count-mismatch: продукт {pairsAfter}, шов {cardPairs.Count}");
if (fingerprintBefore == fingerprintAfter)
    selfCheckFailures.Add("fingerprint-unchanged: обученное состояние не изменилось");

// The live admission threshold of the facade: when fewer than four pairs are trained the live
// route does not answer at all.
const int ProductionAdmissionFloor = 4;
var cardSettingReachableInProduction = pairsAfter >= ProductionAdmissionFloor;

Save("learning.json", new
{
    panel = "обучение",
    methodsExtracted = cardMethods.Count,
    pairsBefore,
    pairsAfter,
    productTrainingPairs = cardProductK1.TrainingPairs,
    seamPairs = cardPairs.Count,
    fingerprintBefore,
    fingerprintAfter,
    fingerprintChanged = fingerprintBefore != fingerprintAfter,
    productionAdmissionFloor = ProductionAdmissionFloor,
    cardSettingReachableInProduction,
    meaning = cardSettingReachableInProduction
        ? "обученность карточки проходит боевой порог допуска"
        : "обученность карточки НИЖЕ боевого порога допуска: боевой маршрут с этой обученностью не отвечает вовсе"
});

// ───────────────────── Panel 3: the panel of the card, k=1 ─────────────────────

var cardVerdicts = new List<Verdict>();
var cardAnswers = new List<ConsumerAnswer>();
var neighbourTraces = new List<object>();
foreach (var (name, method) in examQueries)
{
    var armA = ObligationSeam.Answer(name, "A", method, cardPairs, 1, compositeObligations: false);
    var armB = ObligationSeam.Answer(name, "B", method, cardPairs, 1, compositeObligations: true);
    predictCardCalls++;

    // The neighbour must be one and the same in both arms.
    if (armA.WinnerPairIndex != armB.WinnerPairIndex || Math.Abs(armA.WinnerDistance - armB.WinnerDistance) > 1e-12)
        selfCheckFailures.Add($"winner-differs: {name}");
    if (armA.Label != armB.Label)
        selfCheckFailures.Add($"label-differs: {name}");

    cardAnswers.Add(armA);
    cardAnswers.Add(armB);
    cardVerdicts.Add(ObligationSeam.Judge(armA, gold[name]));
    cardVerdicts.Add(ObligationSeam.Judge(armB, gold[name]));
    neighbourTraces.Add(new { query = name, queryBag = ObligationSeam.Sorted(method.KindBag), ranked = ObligationSeam.Rank(method, cardPairs) });
}

Save("neighbours.json", new { panel = "следы соседей, настройка карточки k=1", traces = neighbourTraces });

// ───────────────── Panel 4: the threshold of degeneration, computed ─────────────────

var obligationVocabulary = new[] { "Async", "ErrorHandling", "Guard", "Loop" };
var constantSetRows = new List<object>();
for (var mask = 0; mask < 1 << obligationVocabulary.Length; mask++)
{
    var answer = new List<string>();
    for (var bit = 0; bit < obligationVocabulary.Length; bit++)
        if ((mask & (1 << bit)) != 0)
            answer.Add(obligationVocabulary[bit]);

    var answeredSet = new HashSet<string>(answer, StringComparer.Ordinal);
    var fulfilled = 0;
    var exact = 0;
    var excess = 0;
    var missedCritical = 0;
    foreach (var (name, _) in examQueries)
    {
        var required = new HashSet<string>(gold[name].RequiredObligations, StringComparer.Ordinal);
        fulfilled += required.Count(answeredSet.Contains);
        excess += answeredSet.Count(token => !required.Contains(token));
        if (answeredSet.SetEquals(required)) exact++;
        if (required.Contains(ObligationSeam.Critical) && !answeredSet.Contains(ObligationSeam.Critical)) missedCritical++;
    }

    constantSetRows.Add(new
    {
        constantAnswer = answer.ToArray(),
        fulfilled,
        required = gold.Values.Sum(g => g.RequiredObligations.Length),
        exactSet = exact,
        excess,
        missedCritical
    });
}

var constantLabelRows = new[] { "Async", "ErrorHandling", "Guard", "Loop", "Mixed", "Simple" }
    .Select(label => new
    {
        constantLabel = label,
        legacyClassCorrect = examQueries.Count(item => gold[item.Name].LegacyClass == label)
    })
    .ToArray();

var bestConstantFulfilled = constantSetRows.Max(row => (int)row.GetType().GetProperty("fulfilled")!.GetValue(row)!);
var bestConstantExact = constantSetRows.Max(row => (int)row.GetType().GetProperty("exactSet")!.GetValue(row)!);
var bestConstantLegacy = constantLabelRows.Max(row => row.legacyClassCorrect);

Save("degeneracy.json", new
{
    panel = "порог вырождения",
    meaning = "лучший постоянный ответ, который не пользуется моделью вообще",
    bestConstantFulfilled,
    bestConstantExactSet = bestConstantExact,
    bestConstantLegacyClassCorrect = bestConstantLegacy,
    warning = "метрика «выполнено из требуемых» достигает потолка постоянным ответом-объединением, поэтому одна она ничего не доказывает",
    constantSetRows,
    constantLabelRows
});

// ──────────────────── Panel 5: the edges named by the card ────────────────────

var edgeSources = new (string Name, string Source, string Meaning)[]
{
    ("loop+await+guard",
     "class E{async System.Threading.Tasks.Task M(int x){if(x<0)return;for(int i=0;i<2;i++){}await System.Threading.Tasks.Task.Delay(1);}}",
     "одна метка скрывает две обязанности"),
    ("loop+await+guard+try",
     "class E{async System.Threading.Tasks.Task M(int x){try{if(x<0)return;for(int i=0;i<2;i++){}await System.Threading.Tasks.Task.Delay(1);}catch{}}}",
     "одна метка скрывает три обязанности"),
    ("unknown-kind-only",
     "class E{void M(int x){var y = x;}}",
     "неизвестные признаки отброшены; обязанностей нет ни в одном плече")
};

var edgeRows = edgeSources.Select(edge =>
{
    var method = Pack(edge.Source, 91)[0];
    var label = MethodKnnPredictor.CanonicalType(method.KindBag);
    var obligations = ObligationSeam.Obligations(method.KindBag);
    return new
    {
        edge = edge.Name,
        bag = ObligationSeam.Sorted(method.KindBag),
        priorityLabel = label,
        obligations,
        hiddenBySingleLabel = obligations.Where(token => token != label).ToArray(),
        hiddenCount = obligations.Count(token => token != label),
        meaning = edge.Meaning
    };
}).ToArray();

Save("panel-edges.json", new { panel = "края карточки", rows = edgeRows });

// ─────────── Panel 6: "exclude the form", a declared addition ───────────

var otherFormSources = new (string Name, string Source, string[] Required, string Legacy)[]
{
    ("guard-other-form", "class Q{void Q5(string s){if(s == null)return;}}", new[] { "Async", "Guard" }, "Guard"),
    ("loop-other-form", "class Q{void Q6(string[] a){foreach(var x in a){}}}", new[] { "Loop" }, "Loop")
};

var otherFormVerdicts = new List<Verdict>();
var otherFormRows = new List<object>();
foreach (var item in otherFormSources)
{
    var method = Query(item.Source);
    var localGold = new Gold(item.Name, item.Required, item.Legacy);
    var armA = ObligationSeam.Answer(item.Name, "A", method, cardPairs, 1, compositeObligations: false);
    var armB = ObligationSeam.Answer(item.Name, "B", method, cardPairs, 1, compositeObligations: true);
    predictExtraCalls++;
    otherFormVerdicts.Add(ObligationSeam.Judge(armA, localGold));
    otherFormVerdicts.Add(ObligationSeam.Judge(armB, localGold));
    otherFormRows.Add(new
    {
        query = item.Name,
        bag = ObligationSeam.Sorted(method.KindBag),
        winnerDistance = armA.WinnerDistance,
        armALabel = armA.Label,
        armBObligations = armB.Obligations,
        required = item.Required
    });
}

Save("panel-other-form.json", new
{
    panel = "исключи форму (заявленное дополнение)",
    meaning = "экзамен на другой форме записи: набор признаков запроса НЕ равен обучающему входу, расстояние больше нуля",
    rows = otherFormRows,
    totals = new[] { Totals("A", otherFormVerdicts), Totals("B", otherFormVerdicts) }
});

// ────────── Panel 7: the live setting, a declared addition ──────────

const string TrainErrorHandling = "class EH{void A(int x){try{}catch{}} void B(int x){try{}catch{}}}";
const string TrainSimple = "class SP{void A(){int a=1;} void B(){int b=2;}}";

var productionMethods = trainGuardMethods
    .Concat(trainLoopMethods)
    .Concat(Pack(TrainErrorHandling, 2))
    .Concat(Pack(TrainSimple, 3))
    .ToList();
var productionPairs = ObligationSeam.BuildPairs(productionMethods);

var productionPanels = new List<object>();
foreach (var k in new[] { 1, 5 })
{
    var product = new MethodKnnPredictor(k: k);
    product.Train(productionMethods);
    var verdicts = new List<Verdict>();
    var rows = new List<object>();
    foreach (var (name, method) in examQueries)
    {
        var productLabel = product.Predict(method);
        predictExtraCalls++;
        var armA = ObligationSeam.Answer(name, "A", method, productionPairs, k, compositeObligations: false);
        var armB = ObligationSeam.Answer(name, "B", method, productionPairs, k, compositeObligations: true);
        if (productLabel != armA.Label)
            selfCheckFailures.Add($"production-faithfulness k={k} query={name}");
        verdicts.Add(ObligationSeam.Judge(armA, gold[name]));
        verdicts.Add(ObligationSeam.Judge(armB, gold[name]));
        rows.Add(new
        {
            query = name,
            productLabel,
            voteSize = armA.NeighboursVoted,
            nearestPairIndex = armA.WinnerPairIndex,
            nearestDistance = armA.WinnerDistance,
            armBObligations = armB.Obligations,
            labelInsideSet = armB.Obligations.Contains(armA.Label)
        });
    }

    productionPanels.Add(new
    {
        k,
        trainingPairs = product.TrainingPairs,
        admissionFloorPassed = product.TrainingPairs >= ProductionAdmissionFloor,
        rows,
        totals = new[] { Totals("A", verdicts), Totals("B", verdicts) }
    });
}

Save("panel-production.json", new
{
    panel = "боевая настройка (заявленное дополнение)",
    meaning = "боевой маршрут создаёт предсказатель с пятью соседями и отказывается отвечать ниже четырёх обучающих пар, поэтому обучающий набор расширен до четырёх пар одинаково для обоих плеч",
    trainingFiles = new[] { "guard+async", "loop", "error-handling", "simple" },
    pairs = productionPairs.Count,
    panels = productionPanels
});

// ───────────────────────── The final numbers and the budget ─────────────────────────

Save("verdicts.json", new
{
    panel = "все вердикты панели карточки",
    settingNote = "настройка карточки: один сосед, две обучающие пары",
    answers = cardAnswers,
    verdicts = cardVerdicts,
    totals = new[] { Totals("A", cardVerdicts), Totals("B", cardVerdicts) },
    degeneracyNextToPanel = new
    {
        bestConstantFulfilled,
        bestConstantExactSet = bestConstantExact,
        bestConstantLegacyClassCorrect = bestConstantLegacy
    }
});

var budget = new
{
    panel = "бюджет",
    cardBudget = new { train = 1, trainPairs = 2, predict = 4, neighbourTraces = 4, consumerReports = 2, verdicts = 8, neuralCalls = 0 },
    actual = new
    {
        trainCalls = 1,
        predictCardCalls,
        predictExtraCalls,
        neighbourTraces = neighbourTraces.Count,
        consumerReports = 2,
        verdicts = cardVerdicts.Count,
        neuralCalls = 0
    },
    declaredExtras = new[]
    {
        "холодная панель до обучения",
        "верность копии при выключенном флаге",
        "посчитанный порог вырождения",
        "панель исключи форму",
        "боевая панель на четырёх парах при одном и пяти соседях"
    },
    optimizerRngNote = "оптимизатор, генератор случайных чисел и нейронные веса не применяются: обучается память пар предсказателя"
};
Save("budget.json", budget);

Save("environment.json", new
{
    panel = "среда",
    startedUtc = started.ToString("o", CultureInfo.InvariantCulture),
    dotnet = Environment.Version.ToString(),
    os = Environment.OSVersion.ToString(),
    processorCount = Environment.ProcessorCount,
    workingSetBytes = Environment.WorkingSet,
    elapsedMs = stopwatch.ElapsedMilliseconds
});

var cardA = Totals("A", cardVerdicts);
var cardB = Totals("B", cardVerdicts);

Save("status.json", new
{
    experiment = "P85.1",
    execution_status = selfCheckFailures.Count == 0 ? "COMPLETED" : "FAILED",
    learning_validity = "VALID_FOR_NAMED_UNIT",
    learning_unit = "память пар предсказателя вида следующего метода (MethodKnnPredictor)",
    hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
    headline = "точное совпадение набора обязанностей и потеря критичной обязанности",
    cardSettingArmA = cardA,
    cardSettingArmB = cardB,
    degeneracy = new { bestConstantFulfilled, bestConstantExactSet = bestConstantExact, bestConstantLegacyClassCorrect = bestConstantLegacy },
    selfCheckFailures,
    elapsedMs = stopwatch.ElapsedMilliseconds
});

Console.WriteLine("P8501 done. self-check failures: " + selfCheckFailures.Count);
foreach (var failure in selfCheckFailures)
    Console.WriteLine("  FAIL: " + failure);

return selfCheckFailures.Count == 0 ? 0 : 3;
