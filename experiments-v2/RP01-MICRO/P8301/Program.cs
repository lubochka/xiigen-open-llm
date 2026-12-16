// The working program of experiment 83 "the expression body of a method turns into emptiness"
// (passport P83-PRIMARY-01, subcase P83.1, check profile D02, the recognition
// of the structure and the roles of C# code).
//
// What the experiment checks in plain words. The mechanism of predicting the kind of the next
// method describes every method by the set of features of its body. If a method is written
// in one line through an arrow, the product extractor does NOT look into this
// expression and gives an EMPTY set. The question: what will change if in the absence
// of a block body the expression body is read.
//
// Arm A is the product code as it is: only the block body.
// Arm B is a copy of the extractor with one edit: in the absence of a block body
//     the expression body is read together with the expression itself.
// The training and the answer in both arms are performed by ONE AND THE SAME product
// predictor, so the only variable factor is the composition of the features.
//
// All numbers of the main panel are computed with ONE neighbour, as the card orders.
// Additional panels where the number of neighbours is five (as in the product) are marked
// separately and are not poured into the main result.

using System.Text.Json;
using System.Text.Json.Serialization;
using P8301Experiment;
using SemanticCompiler.Prediction;

var resultRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var repository = args.Length > 1 ? args[1] : "C:/Projects/llm_mvp_core";
Directory.CreateDirectory(resultRoot);

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never
};

// Writing a data file: UTF-8 without a byte order mark, only line feeds.
void Save(string name, object payload)
{
    var text = JsonSerializer.Serialize(payload, jsonOptions).Replace("\r\n", "\n").Replace("\r", "\n") + "\n";
    File.WriteAllText(Path.Combine(resultRoot, name), text, new System.Text.UTF8Encoding(false));
}

var selfCheckFailures = new List<string>();
void Require(bool condition, string description)
{
    if (!condition) selfCheckFailures.Add(description);
}

// ── The counters of predictions: the main budget of the card and the over-budget panels ──
var mainPredicts = 0;
var extraPredicts = 0;
string PredictMain(MethodKnnPredictor predictor, PackedMethod query)
{
    mainPredicts++;
    return predictor.Predict(query);
}

string PredictExtra(MethodKnnPredictor predictor, PackedMethod query)
{
    extraPredicts++;
    return predictor.Predict(query);
}

// ── The source data of the card, verbatim ───────────────────────────────────────
// Four training files with two methods each. The first method of every file is the question,
// the second is the right continuation. The calls R() and Calc() are defined nowhere:
// the parser builds a syntax tree and does not require a compilation, so
// it is NOT claimed that the set is compilable.
var trainFiles = new (string Name, string Source)[]
{
    ("F1 асинхронный через стрелку + блочный двойник",
        "class A{async Task<int> M()=>await R();async Task<int> N(){return await R();}}"),
    ("F2 оба асинхронных блочных",
        "class B{async Task<int> M(){return await R();}async Task<int> N(){return await R();}}"),
    ("F3 обычный через стрелку + блочный двойник",
        "class C{int M()=>Calc();int N(){return Calc();}}"),
    ("F4 оба обычных блочных",
        "class D{int M(){return Calc();}int N(){return Calc();}}")
};

// The exam: the same four first methods under the name Query, each in its own class.
// The exam is not given to the learner.
var examFiles = new (string Name, string Source)[]
{
    ("Q1 асинхронный через стрелку", "class Q1{async Task<int> Query()=>await R();}"),
    ("Q2 асинхронный блочный", "class Q2{async Task<int> Query(){return await R();}}"),
    ("Q3 обычный через стрелку", "class Q3{int Query()=>Calc();}"),
    ("Q4 обычный блочный", "class Q4{int Query(){return Calc();}}")
};

// The right answers declared by the card.
var goldFromCard = new[] { "Async", "Async", "Mixed", "Mixed" };

// ── Gathering the methods of an arm ───────────────────────────────────────────────────────
// Arm A calls the PRODUCT extraction. Arm B calls the copy with the edit switched on.
List<PackedMethod> CollectProduct((string Name, string Source)[] files)
{
    var all = new List<PackedMethod>();
    for (short fileId = 0; fileId < files.Length; fileId++)
    {
        var extracted = MethodExtractor.Extract(files[fileId].Source, fileId);
        if (!extracted.IsSuccess)
            throw new InvalidOperationException("Продуктовое извлечение отказало: " + extracted.ErrorMessage);
        all.AddRange(extracted.Value!);
    }

    return all;
}

List<PackedMethod> CollectCopy((string Name, string Source)[] files, bool readExpressionBody)
{
    var all = new List<PackedMethod>();
    for (short fileId = 0; fileId < files.Length; fileId++)
        all.AddRange(ExtractorCopy.Extract(files[fileId].Source, fileId, readExpressionBody));
    return all;
}

// ── Panel 0: the faithfulness of the copy of the extractor, proven by a number ──────────────────
// The copy with the edit SWITCHED OFF must match the product extraction by
// the signature, the set of features, the number of the file and the place in the file. Zero
// mismatches are required: otherwise arm B would be compared with another algorithm and not with
// the product plus one edit.
var faithfulnessRows = new List<object>();
var faithfulnessMismatches = 0;
var allFixtureSources = trainFiles.Concat(examFiles).ToArray();
for (short fileId = 0; fileId < allFixtureSources.Length; fileId++)
{
    var product = MethodExtractor.Extract(allFixtureSources[fileId].Source, fileId).Value!;
    var copy = ExtractorCopy.Extract(allFixtureSources[fileId].Source, fileId, readExpressionBody: false);
    for (var index = 0; index < Math.Max(product.Count, copy.Count); index++)
    {
        var same = index < product.Count && index < copy.Count
            && product[index].PackedString == copy[index].PackedString
            && product[index].KindBag.SetEquals(copy[index].KindBag)
            && product[index].FileId == copy[index].FileId
            && product[index].IndexInFile == copy[index].IndexInFile;
        if (!same) faithfulnessMismatches++;
        faithfulnessRows.Add(new
        {
            файл = allFixtureSources[fileId].Name,
            место = index,
            совпало = same,
            подписьПродукта = index < product.Count ? product[index].PackedString : "нет метода",
            подписьКопии = index < copy.Count ? copy[index].PackedString : "нет метода"
        });
    }
}

Save("faithfulness.json", new
{
    смысл = "копия извлекателя с выключенной правкой против продуктового извлечения",
    случаев = faithfulnessRows.Count,
    несовпадений = faithfulnessMismatches,
    строки = faithfulnessRows
});
Require(faithfulnessMismatches == 0, "копия извлекателя не совпала с продуктовой при выключенной правке");

// ── The right answers computed by the PRODUCT function of the kind of a method ──────────
// For every training file the right answer is the kind of its SECOND method.
// All second methods have a block body, so their set of features is the same
// in both arms and the right answer does not depend on the arm.
var goldComputed = new List<string>();
var goldRows = new List<object>();
for (short fileId = 0; fileId < trainFiles.Length; fileId++)
{
    var methods = MethodExtractor.Extract(trainFiles[fileId].Source, fileId).Value!;
    var next = methods[1];
    var canonical = MethodKnnPredictor.CanonicalType(next.KindBag);
    goldComputed.Add(canonical);
    goldRows.Add(new
    {
        файл = trainFiles[fileId].Name,
        второйМетодПодпись = next.PackedString,
        признакиВторогоМетода = next.KindBag.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
        видПродуктовойФункцией = canonical,
        видОбъявленныйКарточкой = goldFromCard[fileId],
        совпало = canonical == goldFromCard[fileId]
    });
}

Save("gold.json", new
{
    смысл = "правильные ответы считает продуктовая функция вида метода MethodKnnPredictor.CanonicalType",
    адресФункции = "12.SemanticCompiler/Prediction/MethodKnn.cs строки 297-310",
    строки = goldRows
});
Require(goldComputed.SequenceEqual(goldFromCard), "правильные ответы продукта не совпали с объявленными карточкой");

// ── The observed values of every method in every arm ───────────────────────
var observationRows = new List<object>();
var emptyBagsA = 0;
var emptyBagsB = 0;
void ObserveFiles((string Name, string Source)[] files, string panel)
{
    for (short fileId = 0; fileId < files.Length; fileId++)
    {
        var declarations = ExtractorCopy.Declarations(files[fileId].Source);
        for (var index = 0; index < declarations.Count; index++)
        {
            var armA = ExtractorCopy.Observe(declarations[index], fileId, files[fileId].Name, index, readExpressionBody: false);
            var armB = ExtractorCopy.Observe(declarations[index], fileId, files[fileId].Name, index, readExpressionBody: true);
            if (armA.KindBagCount == 0) emptyBagsA++;
            if (armB.KindBagCount == 0) emptyBagsB++;
            observationRows.Add(new
            {
                панель = panel,
                файл = files[fileId].Name,
                место = index,
                имяМетода = armA.Identifier,
                блочногоТелаНет = armA.BodyIsNull,
                выражениеТелоЕсть = armA.ExpressionBodyPresent,
                плечоAподпись = armA.PackedString,
                плечоAпризнаки = armA.KindBag,
                плечоAразмер = armA.KindBagCount,
                плечоAвид = armA.CanonicalType,
                плечоBподпись = armB.PackedString,
                плечоBпризнаки = armB.KindBag,
                плечоBразмер = armB.KindBagCount,
                плечоBвид = armB.CanonicalType
            });
        }
    }
}

ObserveFiles(trainFiles, "обучение");
ObserveFiles(examFiles, "экзамен");
Save("observations.json", new
{
    смысл = "по каждому методу набора: есть ли блочное тело, есть ли выражение-тело, признаки и подпись в двух плечах",
    пустыхНаборовПлечоA = emptyBagsA,
    пустыхНаборовПлечоB = emptyBagsB,
    строки = observationRows
});

// ── Three control numbers declared in advance ───────────────────────────────
// (1) the training pairs per arm; (2) the empty sets in every arm;
// (3) how much a constant answer gives.
var methodsA = CollectProduct(trainFiles);
var methodsB = CollectCopy(trainFiles, readExpressionBody: true);
var retoldPairsA = Diagnostics.RetoldPairs(methodsA);
var retoldPairsB = Diagnostics.RetoldPairs(methodsB);

// Constant answers: what accuracy the answer "always mixed" and
// "always asynchronous" gives on this exam.
var constantMixed = goldComputed.Count(gold => gold == "Mixed");
var constantAsync = goldComputed.Count(gold => gold == "Async");
var pairTargetTypes = retoldPairsA.Select(pair => MethodKnnPredictor.CanonicalType(pair.Next.KindBag)).ToList();

Save("control-numbers.json", new
{
    смысл = "три числа, названные до прогона, плюс контроль постоянного ответа",
    числоПервое_учебныхПарНаПлечо = new { плечоA = retoldPairsA.Count, плечоB = retoldPairsB.Count },
    порогДопускаПродукта = new
    {
        значение = 4,
        адресОбучения = "12.SemanticCompiler/SemanticCompilerFacade.cs строка 196",
        адресОтвета = "12.SemanticCompiler/SemanticCompilerFacade.cs строка 370"
    },
    числоВторое_пустыхНаборовИзДвенадцати = new { плечоA = emptyBagsA, плечоB = emptyBagsB },
    числоТретье_постоянныйОтвет = new
    {
        всегдаСмешанный = constantMixed,
        всегдаАсинхронный = constantAsync,
        изСкольки = goldComputed.Count,
        адресПостоянногоОтветаНеобученнойПамяти = "12.SemanticCompiler/Prediction/MethodKnn.cs строки 261-262"
    },
    видыЦелейВОбучении = pairTargetTypes
});
Require(retoldPairsA.Count == 4, "учебных пар в плече A не четыре");
Require(retoldPairsB.Count == 4, "учебных пар в плече B не четыре");
Require(emptyBagsA == 4, "пустых наборов в плече A не четыре");
Require(emptyBagsB == 0, "в плече B остались пустые наборы");
Require(constantMixed == 2 && constantAsync == 2, "контроль постоянного ответа дал не 2 из 4");

// ── The questions of the exam in every arm ──────────────────────────────────────────
PackedMethod ExamQueryProduct(int index)
    => MethodExtractor.Extract(examFiles[index].Source, (short)(100 + index)).Value![^1];

PackedMethod ExamQueryCopy(int index, bool readExpressionBody)
    => ExtractorCopy.Extract(examFiles[index].Source, (short)(100 + index), readExpressionBody)[^1];

// The file number of a question deliberately does not match the training ones: this way a question cannot
// accidentally stick together with the training. The product answer path takes the LAST method
// of the source (SemanticCompilerFacade.cs line 377); here it is also the only one.
var examA = Enumerable.Range(0, examFiles.Length).Select(ExamQueryProduct).ToList();
var examB = Enumerable.Range(0, examFiles.Length).Select(index => ExamQueryCopy(index, true)).ToList();

// ── The cold panel of the main budget: 4 predictions before training ────────────
var coldPredictor = new MethodKnnPredictor(k: 1);
var coldPairsBefore = coldPredictor.TrainingPairs;
var coldAverageBefore = coldPredictor.AverageNearestNeighbourDistance(examA);
var coldAnswers = examA.Select(query => PredictMain(coldPredictor, query)).ToList();
Save("cold.json", new
{
    смысл = "необученная память, основной бюджет: 4 предсказания до любого обучения",
    числоСоседей = 1,
    парДоОбучения = coldPairsBefore,
    среднееРасстояниеДоБлижайшего = coldAverageBefore,
    ответы = coldAnswers,
    правильныеОтветы = goldComputed,
    верно = coldAnswers.Where((answer, index) => answer == goldComputed[index]).Count(),
    пояснение = "необученная память отвечает постоянным «смешанный» по строкам 261-262, поэтому уже угадывает часть экзамена"
});
Require(coldPairsBefore == 0, "у свежей памяти число пар не ноль");
Require(coldAnswers.All(answer => answer == "Mixed"), "холодные ответы не постоянное «смешанный»");

// ── One pass of an arm: the training and two sets of answers ─────────────────────────
// It returns everything that the card requires to observe: the change of the state, the answers on
// the training methods, the answers of the exam, the neighbours with the distances and the ties.
ArmOutcome RunArm(
    string armName,
    List<PackedMethod> trainMethods,
    List<(PackedMethod Current, PackedMethod Next)> retoldPairs,
    List<PackedMethod> examQueries,
    int k,
    bool mainBudget,
    IReadOnlyList<string> pairFileNames)
{
    var predictor = new MethodKnnPredictor(k: k);
    var pairsBefore = predictor.TrainingPairs;
    var averageBefore = predictor.AverageNearestNeighbourDistance(examQueries);
    var fingerprintBefore = Diagnostics.FingerprintMaterial(Array.Empty<(PackedMethod, PackedMethod)>());

    predictor.Train(trainMethods);

    var pairsAfter = predictor.TrainingPairs;
    var averageAfter = predictor.AverageNearestNeighbourDistance(examQueries);
    var fingerprintAfter = Diagnostics.FingerprintMaterial(retoldPairs);

    // The answers to the training questions themselves are the control "has it learned what was shown".
    var trainControlRows = new List<object>();
    var trainControlCorrect = 0;
    for (var index = 0; index < retoldPairs.Count; index++)
    {
        var query = retoldPairs[index].Current;
        var gold = MethodKnnPredictor.CanonicalType(retoldPairs[index].Next.KindBag);
        var answer = mainBudget ? PredictMain(predictor, query) : PredictExtra(predictor, query);
        if (answer == gold) trainControlCorrect++;
        trainControlRows.Add(new
        {
            вопрос = query.PackedString,
            признаки = query.KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray(),
            ответ = answer,
            правильно = gold,
            верно = answer == gold
        });
    }

    // The exam.
    var examRows = new List<object>();
    var examCorrect = 0;
    var ties = 0;
    var tiesDecidingAnswer = 0;
    var purities = new List<double>();
    for (var index = 0; index < examQueries.Count; index++)
    {
        var query = examQueries[index];
        var gold = goldComputed[index];
        var answer = mainBudget ? PredictMain(predictor, query) : PredictExtra(predictor, query);
        if (answer == gold) examCorrect++;

        var neighbours = Diagnostics.Neighbours(retoldPairs, query, pairFileNames);
        var tie = Diagnostics.TieAtBoundary(neighbours, k);
        if (tie.CutIsArbitrary) ties++;
        if (tie.CutDecidesAnswer) tiesDecidingAnswer++;
        var purity = Diagnostics.NeighbourhoodPurity(neighbours, k, gold);
        purities.Add(purity);

        examRows.Add(new
        {
            вопрос = examFiles[index].Name,
            подпись = query.PackedString,
            признаки = query.KindBag.OrderBy(kind => kind, StringComparer.Ordinal).ToArray(),
            ответПродукта = answer,
            правильно = gold,
            верно = answer == gold,
            равноудалённаяГруппаГраницы = tie.EquidistantGroupSize,
            срезВнутриГруппыПроизволен = tie.CutIsArbitrary,
            срезРешаетОтвет = tie.CutDecidesAnswer,
            видыВГруппеГраницы = tie.GroupTypes,
            чистотаОкрестности = purity,
            соседи = neighbours.Take(Math.Min(6, neighbours.Count)).Select(row => new
            {
                параФайл = row.PairFile,
                расстояние = row.Distance,
                признакиПары = row.CurrentBag,
                предлагаетВид = row.ProposedNextType
            }).ToArray()
        });
    }

    var payload = new
    {
        плечо = armName,
        числоСоседей = k,
        основнойБюджет = mainBudget,
        обучение = new
        {
            парДо = pairsBefore,
            парПосле = pairsAfter,
            среднееРасстояниеДо = averageBefore,
            среднееРасстояниеПосле = averageAfter,
            отпечатокМатериалаДо = fingerprintBefore,
            отпечатокМатериалаПосле = fingerprintAfter,
            состояниеСменилось = pairsBefore != pairsAfter && fingerprintBefore != fingerprintAfter
        },
        контрольНаУчебных = new
        {
            верно = trainControlCorrect,
            изСкольки = retoldPairs.Count,
            строки = trainControlRows
        },
        экзамен = new
        {
            верно = examCorrect,
            изСкольки = examQueries.Count,
            ничьихНаГранице = ties,
            ничьихРешающихОтвет = tiesDecidingAnswer,
            средняяЧистотаОкрестности = purities.Count == 0 ? 0.0 : purities.Average(),
            строки = examRows
        }
    };

    return new ArmOutcome(
        Arm: armName,
        K: k,
        MainBudget: mainBudget,
        TrainControlCorrect: trainControlCorrect,
        TrainControlTotal: retoldPairs.Count,
        ExamCorrect: examCorrect,
        ExamTotal: examQueries.Count,
        Ties: ties,
        TiesDecidingAnswer: tiesDecidingAnswer,
        AveragePurity: purities.Count == 0 ? 0.0 : purities.Average(),
        Payload: payload);
}

var pairNamesMain = trainFiles.Select(file => file.Name).ToArray();

// ── Arm A of the main budget: one neighbour, the product code ───────────────────
var armA = RunArm("A — продуктовый код, только блочное тело", methodsA, retoldPairsA, examA, k: 1, mainBudget: true, pairNamesMain);
Save("arm-a.json", armA.Payload);

// ── Arm B of the main budget: one neighbour, one edit ───────────────────────
var armB = RunArm("B — копия извлекателя, при отсутствии блока читается выражение-тело", methodsB, retoldPairsB, examB, k: 1, mainBudget: true, pairNamesMain);
Save("arm-b.json", armB.Payload);

// ── Over-budget panel 1: a cold memory on the features of arm B ────────────
var coldB = new MethodKnnPredictor(k: 1);
var coldBAnswers = examB.Select(query => PredictExtra(coldB, query)).ToList();
Save("panel-1-cold-arm-b.json", new
{
    смысл = "сверхбюджетная панель: холодная память отвечает одинаково, какие бы признаки ни пришли",
    числоСоседей = 1,
    ответы = coldBAnswers,
    совпалоСХолоднойПанельюПлечаA = coldBAnswers.SequenceEqual(coldAnswers)
});

// ── Over-budget panel 2: five neighbours on the toy volume of the card ──────
// Five neighbours are the product setting (SemanticCompilerFacade.cs lines 45-46),
// but there are only four pairs, so the selection takes the whole table and the votes are divided
// in half. The panel shows that on the data of the card the production setting
// is unavailable to a measurement in principle.
var armA_k5 = RunArm("A при пяти соседях, объём карточки", methodsA, retoldPairsA, examA, k: 5, mainBudget: false, pairNamesMain);
var armB_k5 = RunArm("B при пяти соседях, объём карточки", methodsB, retoldPairsB, examB, k: 5, mainBudget: false, pairNamesMain);
Save("panel-2-five-neighbours-toy-volume.json", new
{
    смысл = "сверхбюджетная панель: продуктовое число соседей пять при четырёх парах",
    почему = "выборка ближайших берёт всю таблицу, голоса делятся пополам, ничья разрешается по алфавиту",
    плечоA = armA_k5.Payload,
    плечоB = armB_k5.Payload
});

// ── Over-budget panel 3: the sensitivity to the order of inserting the pairs ──────────
// The same data, but the files are given in the reverse order, so the table of pairs
// turns over. If the answer of an arm depends on the order, it is won by the order
// and not by the meaning of the code.
var trainReversed = trainFiles.Reverse().ToArray();
var methodsAreversed = new List<PackedMethod>();
for (var position = 0; position < trainReversed.Length; position++)
{
    var originalIndex = trainFiles.Length - 1 - position;
    methodsAreversed.AddRange(MethodExtractor.Extract(trainReversed[position].Source, (short)originalIndex).Value!);
}

var methodsBreversed = new List<PackedMethod>();
for (var position = 0; position < trainReversed.Length; position++)
{
    var originalIndex = trainFiles.Length - 1 - position;
    methodsBreversed.AddRange(ExtractorCopy.Extract(trainReversed[position].Source, (short)originalIndex, true));
}

var pairNamesReversed = trainReversed.Select(file => file.Name).ToArray();
var armAreversed = RunArm("A с обратным порядком вставки пар", methodsAreversed, Diagnostics.RetoldPairs(methodsAreversed), examA, k: 1, mainBudget: false, pairNamesReversed);
var armBreversed = RunArm("B с обратным порядком вставки пар", methodsBreversed, Diagnostics.RetoldPairs(methodsBreversed), examB, k: 1, mainBudget: false, pairNamesReversed);
Save("panel-3-pair-order-sensitivity.json", new
{
    смысл = "сверхбюджетная панель: тот же набор, обратный порядок вставки учебных пар",
    зачем = "показывает, выигран ли верный ответ смыслом кода или порядком пар в таблице",
    плечоAобратныйПорядок = armAreversed.Payload,
    плечоBобратныйПорядок = armBreversed.Payload
});

// ── Over-budget panel 4: which half of the edit moves the numbers ─────────────
// The edit consists of two halves: packing the signature and the set of features. The choice
// of a neighbour reads ONLY the set of features (MethodKnn.cs line 265), so
// the half "packing the signature" must not move a single answer.
var methodsBbagOnly = new List<PackedMethod>();
for (short fileId = 0; fileId < trainFiles.Length; fileId++)
{
    var declarations = ExtractorCopy.Declarations(trainFiles[fileId].Source);
    for (var index = 0; index < declarations.Count; index++)
    {
        methodsBbagOnly.Add(new PackedMethod(
            // the signature is left the product one, with the stub word
            PackedString: ExtractorCopy.PackMethod(declarations[index], readExpressionBody: false),
            // the features are taken by the edit
            KindBag: ExtractorCopy.ExtractKindBag(declarations[index], readExpressionBody: true),
            FileId: fileId,
            IndexInFile: index));
    }
}

var examBbagOnly = new List<PackedMethod>();
for (var index = 0; index < examFiles.Length; index++)
{
    var declarations = ExtractorCopy.Declarations(examFiles[index].Source);
    examBbagOnly.Add(new PackedMethod(
        PackedString: ExtractorCopy.PackMethod(declarations[^1], readExpressionBody: false),
        KindBag: ExtractorCopy.ExtractKindBag(declarations[^1], readExpressionBody: true),
        FileId: (short)(100 + index),
        IndexInFile: 0));
}

var armBbagOnly = RunArm("B только с правкой набора признаков, подпись продуктовая", methodsBbagOnly, Diagnostics.RetoldPairs(methodsBbagOnly), examBbagOnly, k: 1, mainBudget: false, pairNamesMain);
Save("panel-4-which-half-moves-numbers.json", new
{
    смысл = "сверхбюджетная панель: правка только набора признаков против правки обеих половин",
    ожидание = "подпись в выборе соседа не участвует, поэтому числа должны совпасть с полным плечом B",
    примерПодписи = new
    {
        плечоA = ExtractorCopy.PackMethod(ExtractorCopy.Declarations(trainFiles[0].Source)[0], false),
        плечоB = ExtractorCopy.PackMethod(ExtractorCopy.Declarations(trainFiles[0].Source)[0], true)
    },
    плечоBтолькоПризнаки = armBbagOnly.Payload
});

// ── Over-budget panel 5: the edges and the two-sided defect of the distance ───────────
// Here exactly what the coordinator strengthened is measured: an empty set gives
// the distance ZERO to any other empty one (a false perfect match) and
// EXACTLY ONE to any non-empty one (the maximal remoteness). So a method
// in one line is at the same time maximally far from its semantic twin and
// perfectly close to an abstract declaration.
var edgeFiles = new (string Name, string Source)[]
{
    ("асинхронный через стрелку", "class E1{async Task<int> M()=>await R();}"),
    ("его блочный смысловой двойник", "class E2{async Task<int> M(){return await R();}}"),
    ("обычный через стрелку", "class E3{int M()=>Calc();}"),
    ("абстрактный метод без тела", "abstract class E4{abstract int M();}"),
    ("объявление метода в интерфейсе", "interface E5{int M();}"),
    ("внешний метод без тела", "class E6{extern int M();}"),
    ("выражение-тело с условием", "class E7{int M()=>X>0?1:2;}"),
    ("выражение-тело с проверкой на пусто", "class E8{int M()=>X??0;}")
};

var edgeBagsA = new Dictionary<string, PackedMethod>(StringComparer.Ordinal);
var edgeBagsB = new Dictionary<string, PackedMethod>(StringComparer.Ordinal);
var edgeRows = new List<object>();
for (short fileId = 0; fileId < edgeFiles.Length; fileId++)
{
    var declaration = ExtractorCopy.Declarations(edgeFiles[fileId].Source)[0];
    var armAobs = ExtractorCopy.Observe(declaration, fileId, edgeFiles[fileId].Name, 0, false);
    var armBobs = ExtractorCopy.Observe(declaration, fileId, edgeFiles[fileId].Name, 0, true);
    edgeBagsA[edgeFiles[fileId].Name] = ExtractorCopy.Extract(edgeFiles[fileId].Source, fileId, false)[0];
    edgeBagsB[edgeFiles[fileId].Name] = ExtractorCopy.Extract(edgeFiles[fileId].Source, fileId, true)[0];
    edgeRows.Add(new
    {
        случай = edgeFiles[fileId].Name,
        блочногоТелаНет = armAobs.BodyIsNull,
        выражениеТелоЕсть = armAobs.ExpressionBodyPresent,
        плечоAпризнаки = armAobs.KindBag,
        плечоAвид = armAobs.CanonicalType,
        плечоBпризнаки = armBobs.KindBag,
        плечоBвид = armBobs.CanonicalType
    });
}

object DistancePair(string left, string right) => new
{
    слева = left,
    справа = right,
    плечоA = MethodKnnPredictor.JaccardDistance(edgeBagsA[left].KindBag, edgeBagsA[right].KindBag),
    плечоB = MethodKnnPredictor.JaccardDistance(edgeBagsB[left].KindBag, edgeBagsB[right].KindBag)
};

var distanceRows = new List<object>
{
    DistancePair("асинхронный через стрелку", "его блочный смысловой двойник"),
    DistancePair("асинхронный через стрелку", "абстрактный метод без тела"),
    DistancePair("асинхронный через стрелку", "объявление метода в интерфейсе"),
    DistancePair("асинхронный через стрелку", "внешний метод без тела"),
    DistancePair("асинхронный через стрелку", "обычный через стрелку"),
    DistancePair("обычный через стрелку", "абстрактный метод без тела")
};

Save("panel-5-edges-and-two-sided-distance.json", new
{
    смысл = "сверхбюджетная панель: края без тела и двусторонний дефект расстояния",
    дефектПерваяПоловина = "пустое против пустого даёт расстояние ноль — ложное идеальное совпадение",
    дефектВтораяПоловина = "пустое против непустого даёт расстояние ровно один — максимальная удалённость",
    адресДефекта = "12.SemanticCompiler/Prediction/MethodKnn.cs строки 275-283",
    края = edgeRows,
    расстояния = distanceRows
});

// The check of both halves of the defect by a number.
var dTwinA = MethodKnnPredictor.JaccardDistance(
    edgeBagsA["асинхронный через стрелку"].KindBag, edgeBagsA["его блочный смысловой двойник"].KindBag);
var dAbstractA = MethodKnnPredictor.JaccardDistance(
    edgeBagsA["асинхронный через стрелку"].KindBag, edgeBagsA["абстрактный метод без тела"].KindBag);
Require(Math.Abs(dTwinA - 1.0) < 1e-12, "в плече A расстояние до смыслового двойника не равно единице");
Require(Math.Abs(dAbstractA - 0.0) < 1e-12, "в плече A расстояние до абстрактного метода не равно нулю");
Require(ExtractorCopy.ExtractKindBag(ExtractorCopy.Declarations(edgeFiles[3].Source)[0], true).Count == 0,
    "правка плеча B выдумала признаки у абстрактного метода без тела");

// ── Over-budget panel 6: the product setting and a volume greater than the number of neighbours ──
// The requirement of the coordinator: the same logic of both arms, the number of neighbours five, and there are
// noticeably more than five pairs. The volume is gathered by repeating the same four forms of methods of
// the card, the shares of the kinds of targets are kept exactly in half.
const int copiesPerForm = 6;
var volumeFiles = new List<(string Name, string Source)>();
for (var copy = 1; copy <= copiesPerForm; copy++)
{
    volumeFiles.Add(($"F1 копия {copy}", $"class A{copy}{{async Task<int> M()=>await R();async Task<int> N(){{return await R();}}}}"));
    volumeFiles.Add(($"F2 копия {copy}", $"class B{copy}{{async Task<int> M(){{return await R();}}async Task<int> N(){{return await R();}}}}"));
    volumeFiles.Add(($"F3 копия {copy}", $"class C{copy}{{int M()=>Calc();int N(){{return Calc();}}}}"));
    volumeFiles.Add(($"F4 копия {copy}", $"class D{copy}{{int M(){{return Calc();}}int N(){{return Calc();}}}}"));
}

var volumeArray = volumeFiles.ToArray();
var volumeMethodsA = CollectProduct(volumeArray);
var volumeMethodsB = CollectCopy(volumeArray, readExpressionBody: true);
var volumePairsA = Diagnostics.RetoldPairs(volumeMethodsA);
var volumePairsB = Diagnostics.RetoldPairs(volumeMethodsB);
var volumeNames = volumeArray.Select(file => file.Name).ToArray();
var volumeTargetTypes = volumePairsA.Select(pair => MethodKnnPredictor.CanonicalType(pair.Next.KindBag)).ToList();

var armA_volume = RunArm("A при пяти соседях, объём больше числа соседей", volumeMethodsA, volumePairsA, examA, k: 5, mainBudget: false, volumeNames);
var armB_volume = RunArm("B при пяти соседях, объём больше числа соседей", volumeMethodsB, volumePairsB, examB, k: 5, mainBudget: false, volumeNames);
Save("panel-6-production-setting-with-volume.json", new
{
    смысл = "сверхбюджетная панель: продуктовое число соседей пять и обучающий объём, превышающий его",
    зачем = "без неё преимущество было бы доказано только на игрушечной настройке «один сосед, четыре пары»",
    копийКаждойФормы = copiesPerForm,
    файлов = volumeArray.Length,
    парПлечоA = volumePairsA.Count,
    парПлечоB = volumePairsB.Count,
    долиВидовЦелей = new
    {
        асинхронный = volumeTargetTypes.Count(type => type == "Async"),
        смешанный = volumeTargetTypes.Count(type => type == "Mixed"),
        прочие = volumeTargetTypes.Count(type => type != "Async" && type != "Mixed")
    },
    плечоA = armA_volume.Payload,
    плечоB = armB_volume.Payload
});
Require(volumePairsA.Count > 5, "объём шестой панели не превысил число соседей");
Require(volumePairsA.Count == volumePairsB.Count, "число пар шестой панели разошлось между плечами");

// ── The budget ───────────────────────────────────────────────────────────────────
Save("budget.json", new
{
    смысл = "основной бюджет карточки отдельно от сверхбюджетных панелей",
    основнойБюджетКарточки = new
    {
        объявлено = 20,
        фактически = mainPredicts,
        состав = "4 холодных + по 4 контрольных на учебных и 4 экзаменационных в каждом плече"
    },
    сверхБюджета = new
    {
        фактически = extraPredicts,
        панели = new[]
        {
            "1 — холодная память на признаках плеча B",
            "2 — пять соседей на объёме карточки",
            "3 — чувствительность к порядку вставки пар",
            "4 — какая половина правки двигает числа",
            "5 — края и двусторонний дефект расстояния (без предсказаний)",
            "6 — продуктовая настройка и объём больше числа соседей"
        }
    },
    числоСоседейПродукта = new { значение = 5, адрес = "12.SemanticCompiler/SemanticCompilerFacade.cs строки 45-46" },
    числоСоседейКарточки = 1
});
Require(mainPredicts == 20, "основной бюджет предсказаний не равен двадцати");

// ── The environment of the run ────────────────────────────────────────────────────────────
Save("environment.json", new
{
    опыт = "83",
    паспорт = "P83-PRIMARY-01",
    подслучай = "P83.1",
    профильПроверки = "D02 — распознавание структуры и ролей кода на C#",
    времяUtc = DateTime.UtcNow.ToString("o"),
    среда = Environment.Version.ToString(),
    система = Environment.OSVersion.ToString(),
    процесс = Environment.ProcessId,
    хранилище = repository,
    результаты = resultRoot,
    компилированностьНабораНеЗаявляется = true,
    пояснение = "разборщик строит дерево синтаксиса, вызовы R() и Calc() нигде не определены, и это не мешает извлечению"
});

// ── The outcome ─────────────────────────────────────────────────────────────────────
var armAexam = armA.ExamCorrect;
var armBexam = armB.ExamCorrect;

var status = new
{
    опыт = "83",
    паспорт = "P83-PRIMARY-01",
    execution_status = selfCheckFailures.Count == 0 ? "COMPLETED" : "COMPLETED_WITH_SELF_CHECK_FAILURES",
    learning_validity = "VALID_FOR_NAMED_UNIT",
    названнаяМера = "число верных предсказаний вида следующего метода на экзамене из четырёх случаев, основная панель, один сосед",
    числоA = armAexam,
    числоB = armBexam,
    разница = armBexam - armAexam,
    hypothesis_status = armBexam > armAexam ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
    основнаяПанельОдинСосед = new
    {
        плечоAэкзамен = armA.ExamCorrect,
        плечоBэкзамен = armB.ExamCorrect,
        плечоAучебные = armA.TrainControlCorrect,
        плечоBучебные = armB.TrainControlCorrect,
        плечоAничьих = armA.Ties,
        плечоBничьих = armB.Ties,
        плечоAничьихРешающихОтвет = armA.TiesDecidingAnswer,
        плечоBничьихРешающихОтвет = armB.TiesDecidingAnswer,
        плечоAчистотаОкрестности = armA.AveragePurity,
        плечоBчистотаОкрестности = armB.AveragePurity,
        постоянныйОтвет = Math.Max(constantMixed, constantAsync),
        плечоAпревосходитПостоянныйНа = armA.ExamCorrect - Math.Max(constantMixed, constantAsync),
        плечоBпревосходитПостоянныйНа = armB.ExamCorrect - Math.Max(constantMixed, constantAsync)
    },
    панель2_пятьСоседейОбъёмКарточки = new
    {
        плечоA = armA_k5.ExamCorrect,
        плечоB = armB_k5.ExamCorrect,
        разница = armB_k5.ExamCorrect - armA_k5.ExamCorrect,
        плечоAничьих = armA_k5.Ties,
        плечоBничьих = armB_k5.Ties
    },
    панель3_обратныйПорядокПар = new
    {
        плечоA = armAreversed.ExamCorrect,
        плечоB = armBreversed.ExamCorrect,
        плечоAсовпалоСПрямымПорядком = armAreversed.ExamCorrect == armA.ExamCorrect,
        плечоBсовпалоСПрямымПорядком = armBreversed.ExamCorrect == armB.ExamCorrect
    },
    панель4_толькоПризнаки = new
    {
        плечоB = armBbagOnly.ExamCorrect,
        совпалоСПолнымПлечомB = armBbagOnly.ExamCorrect == armB.ExamCorrect
    },
    панель6_продуктоваяНастройкаИОбъём = new
    {
        числоСоседей = 5,
        пар = volumePairsA.Count,
        плечоA = armA_volume.ExamCorrect,
        плечоB = armB_volume.ExamCorrect,
        разница = armB_volume.ExamCorrect - armA_volume.ExamCorrect,
        плечоAничьих = armA_volume.Ties,
        плечоBничьих = armB_volume.Ties,
        плечоAничьихРешающихОтвет = armA_volume.TiesDecidingAnswer,
        плечоBничьихРешающихОтвет = armB_volume.TiesDecidingAnswer,
        плечоAчистотаОкрестности = armA_volume.AveragePurity,
        плечоBчистотаОкрестности = armB_volume.AveragePurity,
        преимуществоВыживает = armB_volume.ExamCorrect > armA_volume.ExamCorrect
    },
    двустороннийДефектРасстояния = new
    {
        плечоA_доСмысловогоДвойника = dTwinA,
        плечоA_доАбстрактногоБезТела = dAbstractA,
        плечоB_доСмысловогоДвойника = MethodKnnPredictor.JaccardDistance(
            edgeBagsB["асинхронный через стрелку"].KindBag, edgeBagsB["его блочный смысловой двойник"].KindBag),
        плечоB_доАбстрактногоБезТела = MethodKnnPredictor.JaccardDistance(
            edgeBagsB["асинхронный через стрелку"].KindBag, edgeBagsB["абстрактный метод без тела"].KindBag)
    },
    самопроверок = new { несовпадений = selfCheckFailures.Count, список = selfCheckFailures },
    окончаниеUtc = DateTime.UtcNow.ToString("o")
};
Save("status.json", status);

Console.WriteLine("== Опыт 83: выражение-тело метода превращается в пусто ==");
Console.WriteLine($"Верность копии извлекателя: несовпадений {faithfulnessMismatches} из {faithfulnessRows.Count} случаев.");
Console.WriteLine($"Пустых наборов из двенадцати: плечо A {emptyBagsA}, плечо B {emptyBagsB}.");
Console.WriteLine($"Учебных пар: плечо A {retoldPairsA.Count}, плечо B {retoldPairsB.Count} (порог допуска продукта 4).");
Console.WriteLine($"Постоянный ответ: всегда смешанный {constantMixed} из 4, всегда асинхронный {constantAsync} из 4.");
Console.WriteLine($"Холодная память: ответы {string.Join(", ", coldAnswers)}; верно {coldAnswers.Where((a, i) => a == goldComputed[i]).Count()} из 4.");
Console.WriteLine($"ОДИН СОСЕД, экзамен: плечо A {armAexam} из 4, плечо B {armBexam} из 4, разница {armBexam - armAexam}.");
Console.WriteLine($"ОДИН СОСЕД, учебные вопросы: плечо A {armA.TrainControlCorrect} из 4, плечо B {armB.TrainControlCorrect} из 4.");
Console.WriteLine($"ОДИН СОСЕД, ничьи на границе: плечо A {armA.Ties} (решающих ответ {armA.TiesDecidingAnswer}), плечо B {armB.Ties} (решающих ответ {armB.TiesDecidingAnswer}).");
Console.WriteLine($"ОДИН СОСЕД, чистота окрестности: плечо A {armA.AveragePurity:0.000}, плечо B {armB.AveragePurity:0.000}.");
Console.WriteLine($"Панель 2 (ПЯТЬ СОСЕДЕЙ, объём карточки 4 пары): плечо A {armA_k5.ExamCorrect} из 4, плечо B {armB_k5.ExamCorrect} из 4.");
Console.WriteLine($"Панель 3 (обратный порядок пар, один сосед): плечо A {armAreversed.ExamCorrect} из 4, плечо B {armBreversed.ExamCorrect} из 4.");
Console.WriteLine($"Панель 4 (правка только признаков, один сосед): плечо B {armBbagOnly.ExamCorrect} из 4; совпало с полным плечом B: {armBbagOnly.ExamCorrect == armB.ExamCorrect}.");
Console.WriteLine($"Панель 6 (ПЯТЬ СОСЕДЕЙ, {volumePairsA.Count} пар): плечо A {armA_volume.ExamCorrect} из 4, плечо B {armB_volume.ExamCorrect} из 4; ничьих A {armA_volume.Ties}/решающих {armA_volume.TiesDecidingAnswer}, B {armB_volume.Ties}/решающих {armB_volume.TiesDecidingAnswer}; чистота A {armA_volume.AveragePurity:0.000}, B {armB_volume.AveragePurity:0.000}.");
Console.WriteLine($"Двусторонний дефект, плечо A: до смыслового двойника {dTwinA:0.000}, до абстрактного без тела {dAbstractA:0.000}.");
Console.WriteLine($"Предсказаний основного бюджета {mainPredicts}, сверх бюджета {extraPredicts}.");
Console.WriteLine($"Самопроверок с несовпадением: {selfCheckFailures.Count}.");
foreach (var failure in selfCheckFailures) Console.WriteLine("  несовпадение: " + failure);

return selfCheckFailures.Count == 0 ? 0 : 3;
