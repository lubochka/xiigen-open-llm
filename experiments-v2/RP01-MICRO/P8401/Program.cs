// The working program of experiment 84 "the family of lambdas and the preserved arity"
// (passport P84-PRIMARY-01, subcase P84.1, check profile D02,
// the recognition of the structure and the roles of C# code).
//
// The question of the experiment in plain words. The mechanism of predicting the kind of the next method
// describes every method by the set of features of its body. A lambda without parentheses
// x=>x+1 and a lambda with parentheses (x)=>x+1 it names by DIFFERENT features, although
// by the meaning they are one and the same. The question: what will change if both kinds
// of a lambda are given one common name of the feature.
//
// Arm A is the product code as it is: two different features.
// Arm B is the only change: both kinds of a lambda give the feature Lambda.
//
// The main things that the experiment must check and not assume:
//   1. the actual features before any training (the zero panel): the whole
//      calculation rests on them;
//   2. the faithfulness of the copy of the extractor: with the edit switched off zero mismatches
//      with the product;
//   3. the probe of two arguments with a number (x,y)=>x+1 is the decisive probe of the whole
//      experiment: if the distance is zero in BOTH arms, the collapse of two
//      arguments with one is already in the product and is not introduced by arm B;
//   4. next to every accuracy panel stands the threshold of degeneration: the best constant
//      answer and the cold answer without training.

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using P8401Experiment;
using SemanticCompiler.Prediction;

// ── The input parameters and the writing of files ────────────────────────────────────────
var resultRoot = args.Length > 0 ? args[0] : throw new ArgumentException("нужен каталог результатов");
var repositoryRoot = args.Length > 1 ? args[1] : "C:/Projects/llm_mvp_core";
Directory.CreateDirectory(resultRoot);

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

var selfCheckFailures = new List<string>();
var predictCallsCard = 0;
var predictCallsExtra = 0;
var startedAt = DateTime.UtcNow;
var clock = Stopwatch.StartNew();

void Save(string name, object payload)
{
    var text = JsonSerializer.Serialize(payload, jsonOptions).Replace("\r\n", "\n");
    File.WriteAllText(Path.Combine(resultRoot, name), text, new UTF8Encoding(false));
}

// Two counters of predictions: the budget of the card and the declared additions.
// They must not be mixed: the card requires them separately.
string PredictCard(MethodKnnPredictor predictor, PackedMethod query)
{
    predictCallsCard++;
    return predictor.Predict(query);
}

string PredictExtra(MethodKnnPredictor predictor, PackedMethod query)
{
    predictCallsExtra++;
    return predictor.Predict(query);
}

// ── The samples of the card, verbatim ───────────────────────────────────────────────
var fixtures = new (string Form, string Source, string Gold)[]
{
    ("F1 лямбда без скобок x=>x+1",
     "class A{Func<int,int>M(){return x=>x+1;}void N(){for(int i=0;i<2;i++){}}}",
     "Loop"),
    ("F2 лямбда со скобками (x)=>x+1",
     "class B{Func<int,int>M(){return (x)=>x+1;}void N(){for(int i=0;i<2;i++){}}}",
     "Loop"),
    ("F3 два аргумента (x,y)=>x+y",
     "class C{Func<int,int,int>M(){return (x,y)=>x+y;}void N(int n){if(n<0)return;}}",
     "Guard"),
    ("F4 метод без лямбды",
     "class D{int M(){return 1;}void N(int n){if(n<0)return;}}",
     "Guard")
};

// The exam of the card: the same four methods M with a new class and the name Query.
var examFixtures = new (string Form, string Source, string Gold)[]
{
    ("E1 лямбда без скобок", "class Q1{Func<int,int>Query(){return x=>x+1;}}", "Loop"),
    ("E2 лямбда со скобками", "class Q2{Func<int,int>Query(){return (x)=>x+1;}}", "Loop"),
    ("E3 два аргумента", "class Q3{Func<int,int,int>Query(){return (x,y)=>x+y;}}", "Guard"),
    ("E4 без лямбды", "class Q4{int Query(){return 1;}}", "Guard")
};

// The probe of two arguments WITH A NUMBER is the decisive probe of the experiment.
const string ArityProbeSource = "class P{Func<int,int,int>Probe(){return (x,y)=>x+1;}}";
// The edge with the modifier of asynchrony: there are no lambdas, so the factor does not concern it.
const string AsyncEdgeSource = "class E{async Task<int>Edge(){await T();return 1;}}";

// ── Parsing one file into the product records of a method ──────────────────────────
List<PackedMethod> Pack(string source, short fileId, bool collapse)
{
    var methods = CSharpSyntaxTree.ParseText(source).GetRoot()
        .DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
    var packed = new List<PackedMethod>(methods.Count);
    for (var index = 0; index < methods.Count; index++)
    {
        packed.Add(new PackedMethod(
            PackedString: ExtractorCopy.PackMethod(methods[index], collapse),
            KindBag: ExtractorCopy.ExtractKindBag(methods[index], collapse),
            FileId: fileId,
            IndexInFile: index));
    }

    return packed;
}

// The training pairs by the rule of the product: only neighbouring methods of one file
// (MethodKnn.cs lines 195-206). We build them by the same rule so that the analysis of the neighbours
// describes exactly the table that the product received.
List<TrainPair> BuildPairs((string Form, string Source, string Gold)[] files, bool collapse, out List<PackedMethod> allMethods)
{
    allMethods = new List<PackedMethod>();
    var pairs = new List<TrainPair>();
    for (short fileId = 0; fileId < files.Length; fileId++)
    {
        var packed = Pack(files[fileId].Source, fileId, collapse);
        allMethods.AddRange(packed);
        for (var index = 0; index < packed.Count - 1; index++)
            pairs.Add(new TrainPair(files[fileId].Form, packed[index], packed[index + 1]));
    }

    return pairs;
}

// ── The zero panel: the actual features before any training ──────────────────
var observations = new List<TokenObservation>();
var goldMismatches = new List<string>();
var copyMismatches = 0;

foreach (var (form, source, gold) in fixtures)
{
    var methods = CSharpSyntaxTree.ParseText(source).GetRoot()
        .DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
    var product = MethodExtractor.Extract(source, 0);
    if (!product.IsSuccess)
    {
        selfCheckFailures.Add($"продуктовое извлечение не прошло у {form}: {product.ErrorMessage}");
        continue;
    }

    for (var index = 0; index < methods.Count; index++)
    {
        var bagA = ExtractorCopy.ExtractKindBag(methods[index], false);
        var bagB = ExtractorCopy.ExtractKindBag(methods[index], true);
        var productBag = product.Value![index].KindBag;
        var packedA = ExtractorCopy.PackMethod(methods[index], false);
        var packedB = ExtractorCopy.PackMethod(methods[index], true);
        var productPacked = product.Value![index].PackedString;

        var bagMatches = bagA.SetEquals(productBag);
        var packedMatches = string.Equals(packedA, productPacked, StringComparison.Ordinal);
        if (!bagMatches || !packedMatches)
            copyMismatches++;

        observations.Add(new TokenObservation(
            Fixture: form,
            Role: index == 0 ? "метод-запрос M" : "следующий метод N",
            MethodName: methods[index].Identifier.ToString(),
            ArmATokens: Diagnostics.Sorted(bagA),
            ArmBTokens: Diagnostics.Sorted(bagB),
            ProductTokens: Diagnostics.Sorted(productBag),
            ArmAPacked: packedA,
            ArmBPacked: packedB,
            ProductPacked: productPacked,
            CopyBagMatchesProduct: bagMatches,
            CopyPackedMatchesProduct: packedMatches,
            ArmAHasCollapsedLambdaToken: bagA.Contains("Lambda"),
            ArmBHasSplitLambdaToken: bagB.Contains("SimpleLambda") || bagB.Contains("ParenthesizedLambda"),
            CanonicalTypeArmA: MethodKnnPredictor.CanonicalType(bagA),
            CanonicalTypeArmB: MethodKnnPredictor.CanonicalType(bagB)));
    }

    // We compute the right answer by the product function of the kind of a method over the set
    // of the NEXT method and do not take it from the card on trust.
    if (methods.Count >= 2)
    {
        var computedGold = MethodKnnPredictor.CanonicalType(
            ExtractorCopy.ExtractKindBag(methods[1], false));
        if (!string.Equals(computedGold, gold, StringComparison.Ordinal))
            goldMismatches.Add($"{form}: карточка говорит {gold}, продуктовая функция вида даёт {computedGold}");
    }
}

if (copyMismatches != 0)
    selfCheckFailures.Add($"копия извлекателя при выключенной правке не совпала с продуктом, несовпадений {copyMismatches}");
if (goldMismatches.Count != 0)
    selfCheckFailures.AddRange(goldMismatches.Select(text => "правильный ответ карточки не подтвердился: " + text));

// The check of the dead branch: in arm A the feature Lambda must not be anywhere, and in
// arm B not a single separate feature of a lambda must stay.
var deadBranchProof = new Dictionary<string, object>
{
    ["заявление"] = "явная ветка общего названия Lambda (MethodKnn.cs строка 174) для настоящих лямбд не срабатывает никогда",
    ["в плече A признак Lambda встречается"] = observations.Any(row => row.ArmAHasCollapsedLambdaToken),
    ["в плече B раздельные признаки лямбды встречаются"] = observations.Any(row => row.ArmBHasSplitLambdaToken),
    ["фактические признаки лямбды в плече A"] = observations
        .SelectMany(row => row.ArmATokens)
        .Where(token => token.Contains("Lambda", StringComparison.Ordinal))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(token => token, StringComparer.Ordinal)
        .ToArray(),
    ["фактические признаки лямбды в плече B"] = observations
        .SelectMany(row => row.ArmBTokens)
        .Where(token => token.Contains("Lambda", StringComparison.Ordinal))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(token => token, StringComparer.Ordinal)
        .ToArray()
};

if (observations.Any(row => row.ArmAHasCollapsedLambdaToken))
    selfCheckFailures.Add("в плече A появился признак Lambda: утверждение о мёртвой ветке неверно");
if (observations.Any(row => row.ArmBHasSplitLambdaToken))
    selfCheckFailures.Add("в плече B остался раздельный признак лямбды: правка не применилась");

Save("panel-0-features.json", new Dictionary<string, object>
{
    ["панель"] = "нулевая: фактические признаки до любого обучения и верность копии",
    ["несовпадений копии с продуктом"] = copyMismatches,
    ["требуется несовпадений"] = 0,
    ["правильные ответы карточки подтверждены продуктовой функцией вида"] = goldMismatches.Count == 0,
    ["мёртвая ветка"] = deadBranchProof,
    ["наблюдения"] = observations
});

// ── The control "a method without a lambda": the sets of both arms must match ──────────
var noLambdaRow = observations.First(row => row.Fixture.StartsWith("F4", StringComparison.Ordinal) && row.Role == "метод-запрос M");
var noLambdaIdentical = noLambdaRow.ArmATokens.SequenceEqual(noLambdaRow.ArmBTokens, StringComparer.Ordinal);
if (!noLambdaIdentical)
    selfCheckFailures.Add("контроль «метод без лямбды» нарушен: наборы плеч A и B различаются");

// ── The distances between the samples in every arm ───────────────────────────────
Dictionary<string, object> DistanceMatrix(bool collapse)
{
    var bags = fixtures
        .Select(fixture => (fixture.Form, Bag: Pack(fixture.Source, 0, collapse)[0].KindBag))
        .ToArray();
    var rows = new List<Dictionary<string, object>>();
    for (var left = 0; left < bags.Length; left++)
    {
        for (var right = left + 1; right < bags.Length; right++)
        {
            rows.Add(new Dictionary<string, object>
            {
                ["пара"] = bags[left].Form + " ↔ " + bags[right].Form,
                ["расстояние"] = Math.Round(MethodKnnPredictor.JaccardDistance(bags[left].Bag, bags[right].Bag), 6)
            });
        }
    }

    return new Dictionary<string, object> { ["строки"] = rows };
}

var distancesArmA = DistanceMatrix(false);
var distancesArmB = DistanceMatrix(true);
var twinArmA = ((List<Dictionary<string, object>>)distancesArmA["строки"])[0]["расстояние"];
var twinArmB = ((List<Dictionary<string, object>>)distancesArmB["строки"])[0]["расстояние"];

Save("distances.json", new Dictionary<string, object>
{
    ["панель"] = "расстояния между образцами: ноль — одинаково, один — ничего общего",
    ["смысловые близнецы F1 ↔ F2 в плече A"] = twinArmA,
    ["смысловые близнецы F1 ↔ F2 в плече B"] = twinArmB,
    ["плечо A"] = distancesArmA,
    ["плечо B"] = distancesArmB
});

// ── The threshold of degeneration ────────────────────────────────────────────────────────
// The best constant answer: how many cases the most frequent right answer
// takes if one always answers with it and learns nothing.
int ConstantAnswerBest((string Form, string Source, string Gold)[] queries)
    => queries.GroupBy(query => query.Gold, StringComparer.Ordinal).Max(group => group.Count());

// ── The cold answer: the memory is empty, there was no training ───────────────────────────
var coldPredictor = new MethodKnnPredictor(k: 1);
var coldRecordsBefore = coldPredictor.TrainingSize;
var coldAnswers = new List<PanelAnswer>();
foreach (var (form, source, gold) in fixtures)
{
    var query = Pack(source, 0, false)[0];
    var answer = PredictCard(coldPredictor, query);
    coldAnswers.Add(new PanelAnswer(
        Query: form,
        QueryTokens: Diagnostics.Sorted(query.KindBag),
        Gold: gold,
        Answer: answer,
        Correct: string.Equals(answer, gold, StringComparison.Ordinal),
        VoteReplicatedFromNeighbours: "нет соседей: память пуста",
        ProductAnswerMatchesReplicatedVote: true,
        EquidistantGroupSizeAtCut: 0,
        CutDecidesAnswer: false,
        Neighbours: []));
}

var coldCorrect = coldAnswers.Count(row => row.Correct);
Save("cold.json", new Dictionary<string, object>
{
    ["панель"] = "холодный ответ до обучения",
    ["записей в памяти до обучения"] = coldRecordsBefore,
    ["верных"] = coldCorrect,
    ["всего"] = coldAnswers.Count,
    ["лучший постоянный ответ"] = ConstantAnswerBest(fixtures),
    ["ответы"] = coldAnswers
});

// ── One common run of an accuracy panel ───────────────────────────────────────
PanelResult RunPanel(
    string panel,
    string arm,
    bool collapse,
    int neighbourCount,
    string neighbourCountSetting,
    (string Form, string Source, string Gold)[] trainFiles,
    (string Form, string Source, string Gold)[] queryFiles,
    bool leaveOwnFormOut,
    string fixtureOrder,
    bool countInCardBudget,
    MethodKnnPredictor? sharedPredictor)
{
    var answers = new List<PanelAnswer>();
    var trainingPairsSeen = 0;

    foreach (var (queryForm, querySource, gold) in queryFiles)
    {
        // Which files get into the table of the memory for this query.
        var files = leaveOwnFormOut
            ? trainFiles.Where(file => !SameForm(file.Form, queryForm)).ToArray()
            : trainFiles;

        var pairs = BuildPairs(files, collapse, out var methods);
        var predictor = sharedPredictor ?? new MethodKnnPredictor(k: neighbourCount);
        if (sharedPredictor is null)
            predictor.Train(methods);

        if (predictor.TrainingSize != pairs.Count)
            selfCheckFailures.Add($"{panel}/{arm}: продукт собрал {predictor.TrainingSize} пар, разбор соседей — {pairs.Count}");
        trainingPairsSeen = predictor.TrainingSize;

        var query = Pack(querySource, 999, collapse)[0];
        var answer = countInCardBudget ? PredictCard(predictor, query) : PredictExtra(predictor, query);
        var ordered = Diagnostics.Neighbours(query, pairs);
        var replicated = Diagnostics.ReplicateVote(ordered, neighbourCount);
        var (groupSize, cutDecides) = Diagnostics.CutAtBoundary(ordered, neighbourCount, answer);

        if (!string.Equals(answer, replicated, StringComparison.Ordinal))
            selfCheckFailures.Add($"{panel}/{arm}/{queryForm}: ответ продукта {answer}, повтор голоса по соседям {replicated}");

        answers.Add(new PanelAnswer(
            Query: queryForm,
            QueryTokens: Diagnostics.Sorted(query.KindBag),
            Gold: gold,
            Answer: answer,
            Correct: string.Equals(answer, gold, StringComparison.Ordinal),
            VoteReplicatedFromNeighbours: replicated,
            ProductAnswerMatchesReplicatedVote: string.Equals(answer, replicated, StringComparison.Ordinal),
            EquidistantGroupSizeAtCut: groupSize,
            CutDecidesAnswer: cutDecides,
            Neighbours: ordered.Select(row => new NeighbourRow(row.Form, Math.Round(row.Distance, 6), row.NextCanonicalType)).ToArray()));
    }

    return new PanelResult(
        Panel: panel,
        Arm: arm,
        NeighbourCount: neighbourCount,
        NeighbourCountSetting: neighbourCountSetting,
        TrainingPairs: trainingPairsSeen,
        Correct: answers.Count(row => row.Correct),
        Total: answers.Count,
        ConstantAnswerBest: ConstantAnswerBest(queryFiles),
        ColdCorrect: coldCorrect,
        FixtureOrder: fixtureOrder,
        Answers: answers.ToArray());
}

// Two forms are considered one if their short name up to the first
// space matches. It is needed only to exclude all copies of the form of the query.
static bool SameForm(string left, string right)
{
    static string Key(string value)
    {
        var text = value.Split(' ')[0];
        return text.Length > 2 ? text[..2] : text;
    }

    return string.Equals(Key(left), Key(right), StringComparison.Ordinal);
}

// ── The main training section: one training per arm, then the panels of the card ───
var arms = new[]
{
    ("A продуктовый код: два разных признака лямбды", false),
    ("B одно общее название лямбды", true)
};

var cardPanels = new List<PanelResult>();
var extraPanels = new List<PanelResult>();
var learning = new List<Dictionary<string, object>>();

foreach (var (arm, collapse) in arms)
{
    var pairs = BuildPairs(fixtures, collapse, out var methods);
    var predictor = new MethodKnnPredictor(k: 1);
    var recordsBefore = predictor.TrainingSize;
    var fingerprintBefore = Diagnostics.MaterialFingerprint([]);

    // The cold answer of exactly this predictor before training: the proof
    // that the memory is empty and not inherited.
    var coldOwn = PredictExtra(predictor, Pack(fixtures[0].Source, 0, collapse)[0]);

    predictor.Train(methods);
    var recordsAfter = predictor.TrainingSize;
    var fingerprintAfter = Diagnostics.MaterialFingerprint(pairs);

    if (recordsAfter != pairs.Count)
        selfCheckFailures.Add($"плечо {arm}: после обучения записей {recordsAfter}, пар в разборе {pairs.Count}");
    if (recordsAfter == recordsBefore)
        selfCheckFailures.Add($"плечо {arm}: обучение не изменило число записей — обучения не было");

    learning.Add(new Dictionary<string, object>
    {
        ["плечо"] = arm,
        ["записей в памяти до обучения"] = recordsBefore,
        ["записей в памяти после обучения"] = recordsAfter,
        ["отпечаток учебного материала до обучения"] = fingerprintBefore,
        ["отпечаток учебного материала после обучения"] = fingerprintAfter,
        ["холодный ответ этого плеча до обучения"] = coldOwn,
        ["учебные пары"] = pairs.Select(pair => new Dictionary<string, object>
        {
            ["форма"] = pair.Form,
            ["признаки запроса"] = Diagnostics.Sorted(pair.Current.KindBag),
            ["признаки следующего метода"] = Diagnostics.Sorted(pair.Next.KindBag),
            ["вид следующего метода"] = MethodKnnPredictor.CanonicalType(pair.Next.KindBag)
        }).ToArray()
    });

    cardPanels.Add(RunPanel(
        "проверка на учебном", arm, collapse, 1, "один сосед, настройка карточки",
        fixtures, fixtures, false, "прямой", true, predictor));
    cardPanels.Add(RunPanel(
        "экзамен карточки: новый класс и имя Query", arm, collapse, 1, "один сосед, настройка карточки",
        fixtures, examFixtures, false, "прямой", true, predictor));
}

Save("learning.json", new Dictionary<string, object>
{
    ["участок"] = "обязательное обучение: память до и после, число записей, отпечаток материала",
    ["плечи"] = learning
});

// An honest comparison: whether the features of the exam match the features of the training set.
// If they match, the exam checks the independence from names and not a generalization.
var examIdentityRows = new List<Dictionary<string, object>>();
for (var index = 0; index < fixtures.Length; index++)
{
    var trainBag = Pack(fixtures[index].Source, 0, false)[0].KindBag;
    var examBag = Pack(examFixtures[index].Source, 0, false)[0].KindBag;
    examIdentityRows.Add(new Dictionary<string, object>
    {
        ["учебная форма"] = fixtures[index].Form,
        ["экзаменационная форма"] = examFixtures[index].Form,
        ["признаки совпадают побайтово"] = trainBag.SetEquals(examBag),
        ["признаки учебного запроса"] = Diagnostics.Sorted(trainBag),
        ["признаки экзаменационного запроса"] = Diagnostics.Sorted(examBag)
    });
}

Save("exam-identity.json", new Dictionary<string, object>
{
    ["панель"] = "совпадают ли признаки экзамена с учебными: имена класса и метода в признаки не входят",
    ["все четыре совпали"] = examIdentityRows.All(row => (bool)row["признаки совпадают побайтово"]),
    ["строки"] = examIdentityRows
});

// ── Addition 1: the exclusion of the own pair, one neighbour ─────────────────────────
var reversedFixtures = fixtures.Reverse().ToArray();
var productionFiles = fixtures.SelectMany(fixture => Enumerable.Repeat(fixture, 3)).ToArray();
var reversedProduction = productionFiles.Reverse().ToArray();

foreach (var (arm, collapse) in arms)
{
    extraPanels.Add(RunPanel(
        "исключение своей пары", arm, collapse, 1, "один сосед, настройка карточки",
        fixtures, fixtures, true, "прямой", false, null));
    extraPanels.Add(RunPanel(
        "исключение своей пары, обратный порядок файлов", arm, collapse, 1, "один сосед, настройка карточки",
        reversedFixtures, fixtures, true, "обратный", false, null));
    extraPanels.Add(RunPanel(
        "продуктовая настройка, объём больше числа соседей", arm, collapse, 5, "пять соседей, настройка продукта",
        productionFiles, fixtures, true, "прямой", false, null));
    extraPanels.Add(RunPanel(
        "продуктовая настройка, обратный порядок файлов", arm, collapse, 5, "пять соседей, настройка продукта",
        reversedProduction, fixtures, true, "обратный", false, null));
}

Save("panels.json", new Dictionary<string, object>
{
    ["панели бюджета карточки"] = cardPanels,
    ["объявленные дополнительные панели"] = extraPanels
});

// ── Addition 2: the decisive probe of two arguments WITH A NUMBER ───────────────────
var arityRows = new List<Dictionary<string, object>>();
foreach (var (arm, collapse) in arms)
{
    var probe = Pack(ArityProbeSource, 999, collapse)[0];
    var pairs = BuildPairs(fixtures, collapse, out var methods);
    var predictor = new MethodKnnPredictor(k: 1);
    predictor.Train(methods);
    var answer = PredictExtra(predictor, probe);
    var ordered = Diagnostics.Neighbours(probe, pairs);

    var oneArgumentNoBrackets = MethodKnnPredictor.JaccardDistance(probe.KindBag, Pack(fixtures[0].Source, 0, collapse)[0].KindBag);
    var oneArgumentWithBrackets = MethodKnnPredictor.JaccardDistance(probe.KindBag, Pack(fixtures[1].Source, 0, collapse)[0].KindBag);
    var twoArgumentsNoNumber = MethodKnnPredictor.JaccardDistance(probe.KindBag, Pack(fixtures[2].Source, 0, collapse)[0].KindBag);

    arityRows.Add(new Dictionary<string, object>
    {
        ["плечо"] = arm,
        ["проба"] = "(x,y)=>x+1 — два аргумента и число в теле",
        ["признаки пробы"] = Diagnostics.Sorted(probe.KindBag),
        ["расстояние до одного аргумента без скобок F1"] = Math.Round(oneArgumentNoBrackets, 6),
        ["расстояние до одного аргумента со скобками F2"] = Math.Round(oneArgumentWithBrackets, 6),
        ["расстояние до двух аргументов без числа F3"] = Math.Round(twoArgumentsNoNumber, 6),
        ["схлопнулась с одноаргументной лямбдой"] = oneArgumentNoBrackets < 1e-12 || oneArgumentWithBrackets < 1e-12,
        ["ответ"] = answer,
        ["соседи"] = ordered.Select(row => new NeighbourRow(row.Form, Math.Round(row.Distance, 6), row.NextCanonicalType)).ToArray()
    });
}

var arityCollapsedInBothArms = arityRows.All(row => (bool)row["схлопнулась с одноаргументной лямбдой"]);
Save("panel-arity-probe.json", new Dictionary<string, object>
{
    ["панель"] = "решающая проба: два аргумента и число в теле",
    ["вопрос"] = "вносит ли плечо B схлопывание двух аргументов с одним, или оно уже есть в продукте",
    ["схлопнулась в обоих плечах"] = arityCollapsedInBothArms,
    ["вывод"] = arityCollapsedInBothArms
        ? "схлопывание двух аргументов с одним уже есть в продукте, плечом B не вносится; утверждение карточки о сохранённой арности не подтвердилось"
        : "схлопывание различается между плечами: вывод надо строить по фактическим числам ниже",
    ["строки"] = arityRows
});

// ── Addition 3: the edge with the modifier of asynchrony ────────────────────────
var asyncMethod = CSharpSyntaxTree.ParseText(AsyncEdgeSource).GetRoot()
    .DescendantNodes().OfType<MethodDeclarationSyntax>().First();
var asyncArmA = ExtractorCopy.ExtractKindBag(asyncMethod, false);
var asyncArmB = ExtractorCopy.ExtractKindBag(asyncMethod, true);
var asyncIdentical = asyncArmA.SetEquals(asyncArmB);
var asyncAnswers = new List<Dictionary<string, object>>();
foreach (var (arm, collapse) in arms)
{
    var pairs = BuildPairs(fixtures, collapse, out var methods);
    var predictor = new MethodKnnPredictor(k: 1);
    predictor.Train(methods);
    var query = Pack(AsyncEdgeSource, 999, collapse)[0];
    asyncAnswers.Add(new Dictionary<string, object>
    {
        ["плечо"] = arm,
        ["признаки"] = Diagnostics.Sorted(query.KindBag),
        ["ответ"] = PredictExtra(predictor, query)
    });
}

if (!asyncIdentical)
    selfCheckFailures.Add("край с модификатором асинхронности изменился: наборы плеч A и B различаются");

Save("panel-async-edge.json", new Dictionary<string, object>
{
    ["панель"] = "край с модификатором асинхронности остаётся прежним",
    ["исходник"] = AsyncEdgeSource,
    ["наборы плеч совпадают побайтово"] = asyncIdentical,
    ["признаки плеча A"] = Diagnostics.Sorted(asyncArmA),
    ["признаки плеча B"] = Diagnostics.Sorted(asyncArmB),
    ["ответы"] = asyncAnswers
});

// ── The acquired and the lost cases by every panel ──────────────────────
var gainLossRows = new List<Dictionary<string, object>>();
var allPanels = cardPanels.Concat(extraPanels).ToList();
foreach (var panelName in allPanels.Select(panel => panel.Panel).Distinct(StringComparer.Ordinal))
{
    var left = allPanels.First(panel => panel.Panel == panelName && panel.Arm.StartsWith("A", StringComparison.Ordinal));
    var right = allPanels.First(panel => panel.Panel == panelName && panel.Arm.StartsWith("B", StringComparison.Ordinal));
    var gained = new List<string>();
    var lost = new List<string>();
    for (var index = 0; index < left.Answers.Length; index++)
    {
        if (!left.Answers[index].Correct && right.Answers[index].Correct)
            gained.Add(left.Answers[index].Query);
        if (left.Answers[index].Correct && !right.Answers[index].Correct)
            lost.Add(left.Answers[index].Query);
    }

    gainLossRows.Add(new Dictionary<string, object>
    {
        ["панель"] = panelName,
        ["настройка соседей"] = left.NeighbourCountSetting,
        ["порядок файлов"] = left.FixtureOrder,
        ["плечо A верных"] = left.Correct,
        ["плечо B верных"] = right.Correct,
        ["всего"] = left.Total,
        ["лучший постоянный ответ"] = left.ConstantAnswerBest,
        ["холодный ответ"] = left.ColdCorrect,
        ["приобретено"] = gained.ToArray(),
        ["потеряно"] = lost.ToArray()
    });
}

var totalLost = gainLossRows.Sum(row => ((string[])row["потеряно"]).Length);
var totalGained = gainLossRows.Sum(row => ((string[])row["приобретено"]).Length);

Save("gain-loss.json", new Dictionary<string, object>
{
    ["панель"] = "приобретённые и потерянные случаи, рядом с порогом вырождения",
    ["потеряно случаев всего"] = totalLost,
    ["приобретено случаев всего"] = totalGained,
    ["охранная проверка потеряна хоть на одной панели"] = gainLossRows.Any(row =>
        ((string[])row["потеряно"]).Any(query => query.Contains("F3", StringComparison.Ordinal) || query.Contains("F4", StringComparison.Ordinal)
            || query.Contains("E3", StringComparison.Ordinal) || query.Contains("E4", StringComparison.Ordinal))),
    ["строки"] = gainLossRows
});

// ── The budget, the environment, the outcome ─────────────────────────────────────────────────────
clock.Stop();
Save("budget.json", new Dictionary<string, object>
{
    ["бюджет карточки: предсказаний разрешено"] = 20,
    ["бюджет карточки: предсказаний выполнено"] = predictCallsCard,
    ["бюджет карточки: учебных пар разрешено"] = 8,
    ["бюджет карточки: учебных пар выполнено"] = learning.Sum(row => (int)row["записей в памяти после обучения"]),
    ["объявленные дополнения: предсказаний выполнено"] = predictCallsExtra,
    ["объявленные дополнения: перечень"] = new[]
    {
        "исключение своей пары, один сосед, прямой и обратный порядок — 16 предсказаний",
        "продуктовая настройка пять соседей на объёме 12 пар, прямой и обратный порядок — 16 предсказаний",
        "решающая проба двух аргументов с числом — 2 предсказания",
        "край с модификатором асинхронности — 2 предсказания",
        "холодный ответ каждого плеча до обучения — 2 предсказания"
    }
});

Save("environment.json", new Dictionary<string, object>
{
    ["начало по всемирному времени"] = startedAt.ToString("o"),
    ["длительность работы, миллисекунды"] = clock.ElapsedMilliseconds,
    ["исполнение дотнет"] = Environment.Version.ToString(),
    ["операционная система"] = Environment.OSVersion.ToString(),
    ["каталог результатов"] = resultRoot,
    ["корень репозитория"] = repositoryRoot,
    ["оговорка"] = "время и память одного короткого прогона не являются измерением цены фактора"
});

var armACardCorrect = cardPanels.Where(panel => panel.Arm.StartsWith("A", StringComparison.Ordinal)).Sum(panel => panel.Correct);
var armBCardCorrect = cardPanels.Where(panel => panel.Arm.StartsWith("B", StringComparison.Ordinal)).Sum(panel => panel.Correct);

Save("metrics.json", new Dictionary<string, object>
{
    ["главное измеренное число"] = "расстояние между смысловыми близнецами x=>x+1 и (x)=>x+1",
    ["расстояние между близнецами в плече A"] = twinArmA,
    ["расстояние между близнецами в плече B"] = twinArmB,
    ["починка мёртвой ветки: признак Lambda в плече A встречается"] = observations.Any(row => row.ArmAHasCollapsedLambdaToken),
    ["починка мёртвой ветки: признак Lambda в плече B выдан"] = observations.Any(row => row.ArmBTokens.Contains("Lambda")),
    ["панели карточки: плечо A верных из 8"] = armACardCorrect,
    ["панели карточки: плечо B верных из 8"] = armBCardCorrect,
    ["решающая проба: схлопнулась в обоих плечах"] = arityCollapsedInBothArms,
    ["контроль метода без лямбды: наборы плеч совпали"] = noLambdaIdentical,
    ["край асинхронности: наборы плеч совпали"] = asyncIdentical,
    ["потеряно случаев всего"] = totalLost,
    ["приобретено случаев всего"] = totalGained,
    ["панели"] = gainLossRows
});

var executionStatus = selfCheckFailures.Count == 0 ? "COMPLETED" : "COMPLETED_WITH_SELF_CHECK_FAILURES";
Save("status.json", new Dictionary<string, object>
{
    ["execution_status"] = executionStatus,
    ["learning_validity"] = selfCheckFailures.Count == 0
        ? "VALID_FOR_NAMED_UNIT"
        : "UNKNOWN",
    ["единица обучения"] = "память предсказателя вида следующего метода MethodKnnPredictor, пары «метод → следующий метод»",
    ["hypothesis_status"] = selfCheckFailures.Count != 0
        ? "OPEN"
        : (Convert.ToDouble(twinArmB) < Convert.ToDouble(twinArmA) && totalLost == 0
            ? "SUPPORTED_FOR_NAMED_METRIC"
            : "NOT_SUPPORTED_IN_VALID_COMPARISON"),
    ["показатель гипотезы"] = "расстояние между смысловыми близнецами плюс устранение никогда не срабатывающей ветки",
    ["самопроверок не прошло"] = selfCheckFailures.Count,
    ["самопроверки"] = selfCheckFailures
});

Console.WriteLine("Опыт 84: семья лямбд и сохранённая арность");
Console.WriteLine($"  несовпадений копии с продуктом: {copyMismatches} (требуется 0)");
Console.WriteLine($"  признак Lambda в плече A: {observations.Any(row => row.ArmAHasCollapsedLambdaToken)} (ожидается false — ветка мёртвая)");
Console.WriteLine($"  расстояние между близнецами: плечо A {twinArmA}, плечо B {twinArmB}");
Console.WriteLine($"  панели карточки: плечо A {armACardCorrect} из 8, плечо B {armBCardCorrect} из 8");
foreach (var row in gainLossRows)
    Console.WriteLine($"  панель «{row["панель"]}» ({row["порядок файлов"]}): A {row["плечо A верных"]} из {row["всего"]}, B {row["плечо B верных"]} из {row["всего"]}, постоянный ответ {row["лучший постоянный ответ"]}, холодный {row["холодный ответ"]}");
Console.WriteLine($"  решающая проба двух аргументов: схлопнулась в обоих плечах {arityCollapsedInBothArms}");
Console.WriteLine($"  приобретено {totalGained}, потеряно {totalLost}");
Console.WriteLine($"  предсказаний по бюджету карточки {predictCallsCard}, по объявленным дополнениям {predictCallsExtra}");
Console.WriteLine($"  исход: {executionStatus}, самопроверок не прошло {selfCheckFailures.Count}");
foreach (var failure in selfCheckFailures)
    Console.WriteLine("  самопроверка: " + failure);

return selfCheckFailures.Count == 0 ? 0 : 3;
