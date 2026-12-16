// Experiment 82: "one file on both sides of the split of the training data"
// (card P82, subcase P82.1, passport P82-PRIMARY-01).
//
// What the experiment checks in plain words. The predictor of the next node of the code
// parse learns on a stream of nodes of two files in a row. The training part is cut off by
// the share 0.8 of the total number of nodes, and this share falls into the middle of the second file.
// Arm A repeats this rule. Arm B takes the whole first file into the training and
// nothing more. The only variable factor is the composition of the training nodes.
//
// What the program prints into the raw data:
//   environment.json        : the environment of the run;
//   fixture-keys.json       : the fingerprints of the texts of the training and examination files;
//   gold.json               : the reference of the exam separately from the output of the predictor;
//   control-numbers.json    : the three control numbers and the control of degeneration;
//   label-mapping.json      : the mapping "label -> kind of node" for every panel;
//   before.json             : the state before training for every arm;
//   training-pairs-*.json   : the actual training pairs of every arm;
//   arms.json               : the arms as a whole: both panels for every case;
//   faithfulness.json       : the proof that the retelling of the prediction is faithful;
//   after.json              : the state after training for every arm;
//   metrics.json            : the final numbers;
//   status.json             : the outcome of the run and three separate verdicts;
//   failure.json            : only when the run breaks off.
//
// The product code does not change: the training and the prediction are called in the product.

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using P8201Experiment;
using SemanticCompiler.Prediction;

// The time of the beginning and the clock of the run: they will go into the section of resources.
var startedUtc = DateTimeOffset.UtcNow;
var clock = Stopwatch.StartNew();

// Where to write the raw data and where the repository of the project lies.
var resultRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var repositoryRoot = args.Length > 1 ? args[1] : "не передан";
Directory.CreateDirectory(resultRoot);

// Writing without a BOM and only with a line feed: a requirement of the contract of the experiments.
var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

void Save(string name, object payload)
{
    var text = JsonSerializer.Serialize(payload, jsonOptions)
        .Replace("\r\n", "\n")
        .Replace("\r", "\n");
    File.WriteAllText(Path.Combine(resultRoot, name), text + "\n", new UTF8Encoding(false));
}

// The collisions of the product label formula on the whole list of the node kinds of the parser.
// This is the answer to the question "do collisions happen at all", which cannot be decided by a panel of 54
// cases. The formula here is the same, and its equality to the product function
// is proven separately on all nodes of the panel.
object BuildWholeEnumerationCollisions()
{
    // The mark of a node kind by the name: the ending of the name of the node kind.
    var nodeLikeSuffixes = new[] { "Declaration", "Statement", "Expression", "Clause", "Pattern", "Directive" };

    var allKinds = Enum.GetValues<SyntaxKind>()
        .Where(kind => kind != SyntaxKind.None)
        .Select(kind => new { Code = (int)kind, Name = kind.ToString() })
        .ToList();

    // A collision is when DIFFERENT codes of node kinds share one remainder.
    var allGroups = allKinds
        .GroupBy(kind => kind.Code % 200)
        .Where(group => group.Select(kind => kind.Code).Distinct().Count() > 1)
        .ToList();

    var nodeLike = allKinds
        .Where(kind => nodeLikeSuffixes.Any(suffix => kind.Name.EndsWith(suffix, StringComparison.Ordinal)))
        .ToList();

    var nodeLikeGroups = nodeLike
        .GroupBy(kind => kind.Code % 200)
        .Where(group => group.Select(kind => kind.Code).Distinct().Count() > 1)
        .OrderBy(group => group.Key)
        .ToList();

    return new
    {
        всегоВидовВПеречне = allKinds.Count,
        наименьшийКодВида = allKinds.Min(kind => kind.Code),
        наибольшийКодВида = allKinds.Max(kind => kind.Code),
        столкнувшихсяОстатков = allGroups.Count,
        видовВСтолкновениях = allGroups.Sum(group => group.Select(kind => kind.Code).Distinct().Count()),
        узловыхВидовПоИмени = nodeLike.Count,
        столкнувшихсяОстатковСредиУзловыхВидов = nodeLikeGroups.Count,
        примерыСтолкновенийУзловыхВидов = nodeLikeGroups
            .Take(20)
            .Select(group => new
            {
                остаток = group.Key,
                слилисьВиды = group
                    .GroupBy(kind => kind.Code)
                    .OrderBy(byCode => byCode.Key)
                    .Select(byCode => new { видУзла = byCode.First().Name, кодВида = byCode.Key })
                    .ToList()
            })
            .ToList(),
        вывод = nodeLikeGroups.Count > 0
            ? "продуктовая формула сталкивает разные узловые виды и вне этой панели: столкнувшихся остатков среди узловых видов "
              + nodeLikeGroups.Count
            : "на всём перечне узловых видов столкновений нет"
    };
}

// The accumulator of mismatches: it decides the exit code of the program.
var selfCheckFailures = new List<string>();

// The counters of the budget of the card: the training fits and the prediction calls.
var fitCount = 0;
var examPredictCalls = 0;
var probePredictCalls = 0;

try
{
    // ── The training and the examination files ──────────────────────────────────────
    //
    // The text is taken verbatim from the set of samples of the experiments 35-P (M-CODE, lines 78-103
    // of the file docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md).
    // The order of the training files is set by the card: first LoopSeed, then GuardSeed.
    var loopSeed = """
public class LoopSeed {
  int Start() { return 1; }
  void A() { for (int i=0; i<2; i++) {} }
  void B() { for (int i=0; i<3; i++) {} }
  void C() { for (int i=0; i<4; i++) {} }
  void D() { for (int i=0; i<5; i++) {} }
}
""";

    var guardSeed = """
public class GuardSeed {
  int Start() { return 1; }
  void A(int x) { if (x<0) return; }
  void B(int x) { if (x<0) return; }
  void C(int x) { if (x<0) return; }
  void D(int x) { if (x<0) return; }
}
""";

    var trainFiles = new List<(string Name, string Source)>
    {
        ("LoopSeed", loopSeed),
        ("GuardSeed", guardSeed)
    };

    var queryFiles = new List<(string Name, string Source)>
    {
        ("Q1", "public class Q1 { void M(){for(int j=0;j<7;j++) {}} }"),
        ("Q2", "public class Q2 { void M(){for(int j=1;j<9;j++) {}} }"),
        ("Q3", "public class Q3 { void M(int n){if(n<0)return;} }"),
        ("Q4", "public class Q4 { void M(int n){if(n<1)return;} }")
    };

    // The fingerprints of the texts: they bind the result to the exact input data.
    var fixtureKeys = trainFiles.Concat(queryFiles)
        .Select(file => new
        {
            file = file.Name,
            role = trainFiles.Any(train => train.Name == file.Name) ? "учебный" : "экзаменационный",
            chars = file.Source.Length,
            sourceHash = E09FileSplitSeam.Sha256(file.Source)
        })
        .ToList();

    Save("environment.json", new
    {
        опыт = "82: один файл по обе стороны разделения обучающих данных",
        паспорт = "P82-PRIMARY-01",
        хозяинОпыта = "experiments-v2/RP01-MICRO/P8201",
        началоUtc = startedUtc.ToString("O"),
        машина = Environment.MachineName,
        пользователь = Environment.UserName,
        операционнаяСистема = Environment.OSVersion.ToString(),
        средаИсполнения = Environment.Version.ToString(),
        ядер = Environment.ProcessorCount,
        хранилищеПроекта = repositoryRoot,
        кудаПишем = resultRoot,
        продуктовыеИсточники = new[]
        {
            new
            {
                файл = "35.ExperimentsV2/Experiments/E09StructuralKnn.cs",
                отпечаток = "ecdee56878050a1845be42b4fb62218b8f35210ef31d06da98cedca2f0fb29e9",
                роль = "источник правила разделения 0,8 и построения потока узлов; не изменялся"
            },
            new
            {
                файл = "12.SemanticCompiler/Prediction/StructuralKnn.cs",
                отпечаток = "e2b446733de5cd9c6d7dcd27cbf952a3bd4d30d69a184f34ca4732de88a4ea94",
                роль = "продуктовый вектор, расстояние, обучение и предсказание; вызывается как есть"
            }
        }
    });

    Save("fixture-keys.json", fixtureKeys);

    // ── The stream of nodes ──────────────────────────────────────────────────────────
    //
    // The training files get the numbers 0 and 1, as in the live code. The examination ones get
    // numbers from ten so that the numbers do not cross in the raw data; this does not affect
    // the measurement, the number of the file does not take part in the distance.
    var trainPool = E09FileSplitSeam.BuildPool(trainFiles);
    var queryPools = queryFiles
        .Select((file, index) => (
            Name: file.Name,
            Nodes: E09FileSplitSeam.BuildPool(new List<(string, string)> { (file.Name, file.Source) }, (short)(10 + index))))
        .ToList();

    // ── The three control numbers (requirement 3) ─────────────────────────────────
    var totalTrainNodes = trainPool.Count;
    var nodesInFirstFile = trainPool.Count(node => node.FileId == 0);
    // The share 0.8 is computed exactly as in the live line 30: by truncation.
    var splitValue = (int)(totalTrainNodes * 0.8);
    var splitEqualsFileBoundary = splitValue == nodesInFirstFile;
    var armBFitsInSplit = nodesInFirstFile <= splitValue;

    // ── The composition of the training nodes by arms ─────────────────────────────────────
    // Arm A: the first floor(0.8 x N) nodes of the common stream, the live lines 30-31.
    var armANodes = trainPool.Take(splitValue).ToList();
    // Arm B: the whole first file and nothing more, the only change.
    var armBNodes = trainPool.Where(node => node.FileId == 0).ToList();

    var crossFileArmA = E09FileSplitSeam.CrossFileAdjacencyCount(armANodes);
    var crossFileArmB = E09FileSplitSeam.CrossFileAdjacencyCount(armBNodes);

    // ── The label encoders ────────────────────────────────────────────────────
    //
    // The main measurement: ONE common stable encoder of the node kind built
    // on the whole training set of both arms so that a label means one and the same thing in both
    // arms and matches the reference by the node kind. This is a change of the measurement.
    var sharedCodec = KindCodec.BuildShared(trainPool);

    // The diagnostic panel: a per-file numbering, one for every file,
    // a retelling of the live lines 113-114. Exactly it acts in the original logic.
    var perFileCodecs = new Dictionary<short, KindCodec>();
    foreach (var group in trainPool.GroupBy(node => node.FileId))
        perFileCodecs[group.Key] = KindCodec.BuildPerFile(group, group.First().FileName);
    foreach (var query in queryPools)
        perFileCodecs[query.Nodes[0].FileId] = KindCodec.BuildPerFile(query.Nodes, query.Name);

    Save("label-mapping.json", new
    {
        пояснение = "метка -> вид узла: основная панель и диагностическая панель",
        основнаяПанель = new
        {
            кодировщик = sharedCodec.Name,
            меткаНеВстречался = sharedCodec.UnknownCode,
            разныхВидов = sharedCodec.Size,
            отображение = sharedCodec.MappingForRaw()
        },
        диагностическаяПанель = perFileCodecs
            .OrderBy(pair => pair.Key)
            .Select(pair => new
            {
                номерФайла = pair.Key,
                кодировщик = pair.Value.Name,
                меткаНеВстречался = pair.Value.UnknownCode,
                разныхВидов = pair.Value.Size,
                отображение = pair.Value.MappingForRaw()
            })
            .ToList()
    });

    // The ambiguity of a label in the diagnostic panel: one and the same label in two
    // training files can mean different node kinds. This is the corruption
    // of the label space because of which the comparison of the arms can turn over.
    var ambiguity = new List<object>();
    var ambiguousLabelCount = 0;
    var labelsOfFirstFile = perFileCodecs[0];
    if (perFileCodecs.ContainsKey(1))
    {
        var labelsOfSecondFile = perFileCodecs[1];
        var maxLabel = Math.Max(labelsOfFirstFile.Size, labelsOfSecondFile.Size);
        for (var label = 0; label < maxLabel; label++)
        {
            var kindInFirst = label < labelsOfFirstFile.Size ? labelsOfFirstFile.DecodeKindName(label) : "нет такой метки";
            var kindInSecond = label < labelsOfSecondFile.Size ? labelsOfSecondFile.DecodeKindName(label) : "нет такой метки";
            var same = string.Equals(kindInFirst, kindInSecond, StringComparison.Ordinal);
            if (!same) ambiguousLabelCount++;
            ambiguity.Add(new
            {
                метка = label,
                вПервомФайле = kindInFirst,
                воВторомФайле = kindInSecond,
                означаетОдноИТоЖе = same
            });
        }
    }

    Save("control-numbers.json", new
    {
        триЧисла = new
        {
            узловВПервомФайле = nodesInFirstFile,
            узловВоВторомФайле = trainPool.Count(node => node.FileId == 1),
            всегоУзловВУчебномПотоке = totalTrainNodes,
            значениеДоли08 = splitValue,
            // Two different numbers that are easy to confuse. The first is a property of the arm:
            // how many times neighbouring nodes of its stream come from different files.
            // The second is the requirement of the card itself: how many interfile transitions
            // got into the TRAINING PAIRS. It is counted by the data in every arm and
            // is printed in arms.json and metrics.json, the section «контрольПоПарам» (the control by pairs).
            стыковФайловВПотокеУзловПлечаA = crossFileArmA,
            стыковФайловВПотокеУзловПлечаB = crossFileArmB,
            межфайловыхПереходовВОбучающихПарах = "считается по данным в каждом плече, см. контрольПоПарам"
        },
        аналитическийКонтроль = new
        {
            доля08СовпалаСГраницейФайла = splitEqualsFileBoundary,
            вывод = splitEqualsFileBoundary
                ? "доля 0,8 совпала с границей файла: плечи тождественны, разницы быть не может"
                : "доля 0,8 не совпала с границей файла: плечи различны, разница измерима",
            плечоBПомещаетсяВДолю08 = armBFitsInSplit,
            третьейПосадкиНет = true
        },
        двусмысленностьМетки = new
        {
            пояснение = "в пер-файловой нумерации одна метка в двух файлах может означать разные виды узлов",
            двусмысленныхМеток = ambiguousLabelCount,
            построчно = ambiguity
        }
    });

    // ── The exam: external, the same for both arms ──────────────────────────
    //
    // The reference is set by the card: the kind of the next node by Roslyn, not Loop and not Guard.
    // The first 32 transitions inside every examination file are taken.
    var examCases = new List<ExamCase>();
    foreach (var query in queryPools)
    {
        var taken = 0;
        for (var index = 0; index + 1 < query.Nodes.Count && taken < 32; index++)
        {
            var current = query.Nodes[index];
            var next = query.Nodes[index + 1];
            if (current.FileId != next.FileId) continue;
            if (next.PositionInFile != current.PositionInFile + 1) continue;
            examCases.Add(new ExamCase(
                QueryName: query.Name,
                QueryFileId: current.FileId,
                PositionInFile: current.PositionInFile,
                CurrentKindName: current.KindName,
                Vector: current.Vector,
                GoldKindInt: next.KindInt,
                GoldKindName: next.KindName,
                GoldProductLabel: next.ProductLabel));
            taken++;
        }
    }

    // ── The third panel: the product label encoder ──────────────────────────
    //
    // The product puts as the label of the next node the remainder of dividing the code of the node kind by
    // 200 (12.SemanticCompiler/Prediction/StructuralKnn.cs line 199 and line
    // 273 of the consumer 12.SemanticCompiler/SemanticCompilerFacade.cs). The same
    // remainder stands in four fields of the vector itself (lines 145-148). The codes of the node
    // kinds of the parser go far beyond 200, so two DIFFERENT node kinds
    // can give one remainder and merge into one label.
    //
    // The labels are taken by a call of the product function and not by my formula. The match
    // of the product value with the formula "the remainder of dividing by 200" is checked
    // separately on all nodes of the panel: this proves that the formula in the report is
    // the product one and not one retold on trust.
    var panelNodes = trainPool.Concat(queryPools.SelectMany(query => query.Nodes)).ToList();
    var productFormulaMismatches = panelNodes.Count(node => node.ProductLabel != node.KindInt % 200);
    if (productFormulaMismatches != 0)
        selfCheckFailures.Add($"продуктовая метка разошлась с формулой «остаток от деления на 200» в {productFormulaMismatches} узлах");

    var panelKinds = panelNodes
        .Select(node => new { node.KindInt, node.KindName, node.ProductLabel })
        .Distinct()
        .OrderBy(kind => kind.KindInt)
        .ToList();

    var collisionGroups = panelKinds
        .GroupBy(kind => kind.ProductLabel)
        .Where(group => group.Select(kind => kind.KindInt).Distinct().Count() > 1)
        .OrderBy(group => group.Key)
        .ToList();

    var collidingLabels = collisionGroups.Select(group => group.Key).ToHashSet();

    Save("product-codec-collisions.json", new
    {
        пояснение = "продуктовый кодировщик метки: остаток от деления кода вида узла на 200",
        продуктовыйИсточник = new
        {
            функция = "StructuralVectorExtractor.NodeTypeId, 12.SemanticCompiler/Prediction/StructuralKnn.cs строка 159",
            меткаСледующегоУзлаПриОбучении = "строка 199 того же файла и строка 273 потребителя SemanticCompilerFacade.cs",
            четыреПоляВектора = "строки 145-148 того же файла: вид узла и три родителя",
            производственныйПотребитель = "SemanticCompilerFacade.cs: поле строка 21, создание строка 45, обучение строка 279, предсказание строка 363"
        },
        проверкаФормулы = new
        {
            узловПанели = panelNodes.Count,
            расхожденийСФормулой = productFormulaMismatches,
            вывод = productFormulaMismatches == 0
                ? "продуктовая функция на всех узлах панели равна остатку от деления кода вида узла на 200"
                : "продуктовая функция не равна этой формуле: формулу в отчёте называть нельзя"
        },
        видыУзловПанели = new
        {
            разныхВидов = panelKinds.Count,
            наименьшийКодВида = panelKinds.Min(kind => kind.KindInt),
            наибольшийКодВида = panelKinds.Max(kind => kind.KindInt),
            видовСКодомБольше199 = panelKinds.Count(kind => kind.KindInt >= 200),
            построчно = panelKinds.Select(kind => new
            {
                видУзла = kind.KindName,
                кодВида = kind.KindInt,
                продуктоваяМетка = kind.ProductLabel
            }).ToList()
        },
        столкновения = new
        {
            столкнувшихсяМеток = collisionGroups.Count,
            вывод = collisionGroups.Count == 0
                ? "на этой панели два разных вида узла ни разу не дали один остаток"
                : "на этой панели есть метки, в которые слились разные виды узлов",
            построчно = collisionGroups.Select(group => new
            {
                продуктоваяМетка = group.Key,
                слилисьВиды = group.Select(kind => new { видУзла = kind.KindName, кодВида = kind.KindInt }).ToList()
            }).ToList()
        },
        границаРиска = "панель мала: отсутствие столкновения на ней не означает отсутствия столкновений вообще, "
                       + "потому что остаток от деления на 200 сталкивает любые два вида узлов, различающиеся на 200",
        // ── The same formula on the whole list of the node kinds of the parser ─────────────
        //
        // A panel of 54 cases is too small to judge the encoder by it.
        // Therefore the same formula is computed on the whole list of the node kinds of Roslyn.
        // The formula is not taken on trust: it is proven above that the product function
        // equals it on all nodes of the panel, zero divergences.
        //
        // Node kinds here are those whose name ends with Declaration,
        // Statement, Expression, Clause, Pattern or Directive. This is a mark by
        // the name and not a proof that the node is reachable by parsing: the list
        // of Roslyn mixes nodes, tokens, keywords and trivia.
        поВсемуПеречнюВидовУзлов = BuildWholeEnumerationCollisions()
    });

    Save("gold.json", new
    {
        пояснение = "эталон экзамена: вид следующего узла разбора кода, по Roslyn",
        источникЭталона = "карточка P82: gold = вид следующего узла, не Loop и не Guard",
        всегоСлучаев = examCases.Count,
        случаи = examCases.Select(item => new
        {
            файл = item.QueryName,
            местоВФайле = item.PositionInFile,
            текущийУзел = item.CurrentKindName,
            эталонВидСледующегоУзла = item.GoldKindName,
            эталонЧисловойВид = item.GoldKindInt
        }).ToList()
    });

    // ── The run of one arm ──────────────────────────────────────────────────
    var armResults = new List<object>();
    var armSummaries = new List<ArmSummary>();
    // The control of the interfile transitions by pairs and the split by the examination
    // files: they are gathered inside the arm and printed in the summary.
    var pairControlByArm = new Dictionary<string, object>();
    var perQueryByArm = new Dictionary<string, object>();
    var faithfulnessRows = new List<object>();
    var beforeRows = new List<object>();
    var afterRows = new List<object>();

    foreach (var arm in new[]
             {
                 (Key: "A", Name: "как сейчас: первые floor(0,8 x N) узлов общего потока", Nodes: armANodes),
                 (Key: "B", Name: "изменение: целиком первый файл LoopSeed", Nodes: armBNodes)
             })
    {
        // The training pairs of the main panel: the common stable encoder.
        var sharedPairs = E09FileSplitSeam.FileLocalPairs(arm.Nodes, sharedCodec);

        // The training pairs of the diagnostic panel: every file has its own numbering.
        var diagnosticPairs = new List<LabeledPair>();
        foreach (var group in arm.Nodes.GroupBy(node => node.FileId).OrderBy(group => group.Key))
            diagnosticPairs.AddRange(E09FileSplitSeam.FileLocalPairs(group.ToList(), perFileCodecs[group.Key]));

        // The training pairs of the third panel: the label of the next node is put by
        // the product encoder, the remainder of dividing the code of the node kind by 200.
        var productPairs = E09FileSplitSeam.FileLocalPairs(arm.Nodes, next => next.ProductLabel);

        // The fingerprint of the trained state BEFORE training: there are no pairs.
        var fingerprintBefore = E09FileSplitSeam.FingerprintTrainingState(new List<LabeledPair>());

        // A fresh product predictor for every arm, five neighbours.
        var predictor = new StructuralKnnPredictor(k: 5);
        var trainingSizeBefore = predictor.TrainingSize;

        // A cold answer before training: the product promises zero (lines 209-210).
        var coldAnswer = predictor.Predict(examCases[0].Vector);
        probePredictCalls++;

        beforeRows.Add(new
        {
            плечо = arm.Key,
            числоПар = trainingSizeBefore,
            отпечатокОбучаемогоСостояния = fingerprintBefore,
            холодныйОтвет = coldAnswer,
            холодныйОтветОжидался = 0,
            холодныйЗапрос = new
            {
                файл = examCases[0].QueryName,
                местоВФайле = examCases[0].PositionInFile,
                текущийУзел = examCases[0].CurrentKindName
            }
        });

        if (coldAnswer != 0)
            selfCheckFailures.Add($"плечо {arm.Key}: холодный ответ до обучения равен {coldAnswer}, а продукт обещает ноль");
        if (trainingSizeBefore != 0)
            selfCheckFailures.Add($"плечо {arm.Key}: до обучения в предсказателе уже {trainingSizeBefore} пар");

        // TRAINING: the product public method, one fit per arm.
        var fitClock = Stopwatch.StartNew();
        predictor.Train(E09FileSplitSeam.ForTraining(sharedPairs));
        fitClock.Stop();
        fitCount++;

        var trainingSizeAfter = predictor.TrainingSize;
        var fingerprintAfter = E09FileSplitSeam.FingerprintTrainingState(sharedPairs);

        // The same cold request after training.
        var warmAnswer = predictor.Predict(examCases[0].Vector);
        probePredictCalls++;

        if (fingerprintAfter == fingerprintBefore)
            selfCheckFailures.Add($"плечо {arm.Key}: отпечаток обучаемого состояния не изменился — обучения не было");
        if (trainingSizeAfter != sharedPairs.Count)
            selfCheckFailures.Add($"плечо {arm.Key}: продукт сообщает {trainingSizeAfter} пар, а передано {sharedPairs.Count}");
        if (arm.Nodes.Count > 512)
            selfCheckFailures.Add($"плечо {arm.Key}: обучающих узлов {arm.Nodes.Count}, бюджет карточки 512");

        afterRows.Add(new
        {
            плечо = arm.Key,
            числоПар = trainingSizeAfter,
            отпечатокОбучаемогоСостояния = fingerprintAfter,
            отпечатокИзменился = fingerprintAfter != fingerprintBefore,
            парДоОбучения = 0,
            парПослеОбучения = trainingSizeAfter,
            ответНаТотЖеЗапросПослеОбучения = warmAnswer,
            видУзлаПоЭтомуОтвету = sharedCodec.DecodeKindName(warmAnswer),
            времяПосадкиМс = Math.Round(fitClock.Elapsed.TotalMilliseconds, 3)
        });

        // The control of degeneration: the most frequent label in the training of this arm.
        var constantLabel = sharedPairs.Count == 0
            ? sharedCodec.UnknownCode
            : sharedPairs.GroupBy(pair => pair.NextLabel)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .First().Key;

        // ── The exam of both panels ────────────────────────────────────────────
        var panelRows = new List<object>();
        var sharedCorrect = 0;
        var sharedCorrectByKind = 0;
        var diagnosticCorrect = 0;
        var constantCorrect = 0;
        var covered = 0;
        var retoldMismatches = 0;
        var labelKindDisagreements = 0;
        var distinctPredictions = new HashSet<int>();

        var retoldTraining = E09FileSplitSeam.ForRetold(sharedPairs);
        var retoldDiagnosticTraining = E09FileSplitSeam.ForRetold(diagnosticPairs);
        var retoldProductTraining = E09FileSplitSeam.ForRetold(productPairs);

        // The third panel: the counters of right answers and of two kinds of divergence from
        // the panel of the full code of the node kind.
        var productCorrect = 0;
        var lostByProductCodec = 0;
        var falseCreditByProductCodec = 0;
        var goldWithCollidingLabel = 0;

        // The counters for every examination file separately.
        var perQueryTotal = new Dictionary<string, int>();
        var perQuerySharedOk = new Dictionary<string, int>();
        var perQueryDiagnosticOk = new Dictionary<string, int>();
        foreach (var query in queryPools)
        {
            perQueryTotal[query.Name] = 0;
            perQuerySharedOk[query.Name] = 0;
            perQueryDiagnosticOk[query.Name] = 0;
        }

        var examClock = Stopwatch.StartNew();
        foreach (var item in examCases)
        {
            // The main panel: the product prediction, the label of the common encoder.
            var predictedLabel = predictor.Predict(item.Vector);
            examPredictCalls++;
            distinctPredictions.Add(predictedLabel);

            var goldLabel = sharedCodec.Encode(item.GoldKindInt);
            var goldKnown = goldLabel != sharedCodec.UnknownCode;
            if (goldKnown) covered++;

            var correctByLabel = predictedLabel == goldLabel && goldKnown;
            // The proof that the comparison goes by node KINDS and not by numbers:
            // the label is decoded into a node kind and compared with the reference kind.
            var predictedKindInt = sharedCodec.DecodeKindInt(predictedLabel);
            var correctByKind = predictedKindInt == item.GoldKindInt && goldKnown;
            if (correctByLabel != correctByKind) labelKindDisagreements++;
            if (correctByLabel) sharedCorrect++;
            if (correctByKind) sharedCorrectByKind++;

            // The control of degeneration on the same case.
            if (constantLabel == goldLabel && goldKnown) constantCorrect++;

            // The diagnostic panel: the original per-file numbering.
            var diagnosticPrediction = E09FileSplitSeam.RetoldPredict(retoldDiagnosticTraining, item.Vector, 5);
            var diagnosticGold = perFileCodecs[item.QueryFileId].Encode(item.GoldKindInt);
            var diagnosticHit = diagnosticPrediction == diagnosticGold;
            if (diagnosticHit) diagnosticCorrect++;

            // The third panel: exactly the product label encoder.
            var productPrediction = E09FileSplitSeam.RetoldPredict(retoldProductTraining, item.Vector, 5);
            var productHit = productPrediction == item.GoldProductLabel;
            if (productHit) productCorrect++;
            // A loss: the full code of the node kind gave the right answer and the product remainder did not.
            if (correctByKind && !productHit) lostByProductCodec++;
            // A false credit: the product remainder "guessed" only because two
            // different node kinds merged into one label.
            if (!correctByKind && productHit) falseCreditByProductCodec++;
            var goldLabelCollides = collidingLabels.Contains(item.GoldProductLabel);
            if (goldLabelCollides) goldWithCollidingLabel++;

            // The same two outcomes but separately by the examination file.
            perQueryTotal[item.QueryName]++;
            if (correctByKind) perQuerySharedOk[item.QueryName]++;
            if (diagnosticHit) perQueryDiagnosticOk[item.QueryName]++;

            // Which node kinds the predicted label means in different training files.
            var diagnosticMeanings = arm.Nodes
                .Select(node => node.FileId)
                .Distinct()
                .OrderBy(fileId => fileId)
                .Select(fileId => new
                {
                    номерФайла = fileId,
                    видУзла = perFileCodecs[fileId].DecodeKindName(diagnosticPrediction)
                })
                .ToList();

            // The check that the retelling is faithful: the same retelling on the common encoder
            // must give exactly what the product Predict gave.
            var retoldOnShared = E09FileSplitSeam.RetoldPredict(retoldTraining, item.Vector, 5);
            if (retoldOnShared != predictedLabel) retoldMismatches++;

            panelRows.Add(new
            {
                файл = item.QueryName,
                местоВФайле = item.PositionInFile,
                текущийУзел = item.CurrentKindName,
                эталонВидСледующегоУзла = item.GoldKindName,
                основнаяПанель = new
                {
                    предсказаннаяМетка = predictedLabel,
                    предсказанныйВидУзла = sharedCodec.DecodeKindName(predictedLabel),
                    эталоннаяМетка = goldLabel,
                    эталонЗнакомКодировщику = goldKnown,
                    совпалоПоМетке = correctByLabel,
                    совпалоПоВидуУзла = correctByKind
                },
                диагностическаяПанель = new
                {
                    предсказаннаяМетка = diagnosticPrediction,
                    чтоЭтаМеткаОзначаетПоФайлам = diagnosticMeanings,
                    эталоннаяМеткаВНумерацииЭкзаменационногоФайла = diagnosticGold,
                    совпало = diagnosticHit
                },
                продуктоваяПанель = new
                {
                    предсказаннаяМетка = productPrediction,
                    эталоннаяМетка = item.GoldProductLabel,
                    совпало = productHit,
                    эталоннаяМеткаСтолкнулась = goldLabelCollides,
                    потеряОтносительноПолногоКода = correctByKind && !productHit,
                    ложныйЗачёт = !correctByKind && productHit
                },
                контрольВырождения = new
                {
                    постояннаяМетка = constantLabel,
                    постоянныйВидУзла = sharedCodec.DecodeKindName(constantLabel),
                    совпалоБы = constantLabel == goldLabel && goldKnown
                }
            });
        }
        examClock.Stop();

        faithfulnessRows.Add(new
        {
            плечо = arm.Key,
            случаев = examCases.Count,
            несовпаденийПересказаСПродуктом = retoldMismatches,
            вывод = retoldMismatches == 0
                ? "пересказ правила пяти соседей совпал с продуктовым предсказанием на всех случаях"
                : "пересказ расходится с продуктом: диагностическая панель недостоверна"
        });

        if (retoldMismatches != 0)
            selfCheckFailures.Add($"плечо {arm.Key}: пересказ предсказания разошёлся с продуктом в {retoldMismatches} случаях");
        if (labelKindDisagreements != 0)
            selfCheckFailures.Add($"плечо {arm.Key}: сверка по метке и сверка по виду узла разошлись в {labelKindDisagreements} случаях");

        // ── The control of interfile transitions counted by the data ────────────
        //
        // The requirement of the card is zero interfile transitions IN THE TRAINING PAIRS.
        // The junction of the files in the stream of nodes of arm A itself exists, and this is a property
        // of the arm and not a violation: the original rule of pairs would make a pair of it,
        // and here it is dropped. Therefore two different numbers are counted.
        //
        // The check goes by the data: for every pair the place of its source
        // node in the stream of the arm is taken and it is checked that the next node of the stream is from the same
        // file. The arithmetic is reconciled at the same time: there must be exactly as many pairs
        // as there are adjacent transitions in the stream minus the dropped junctions.
        var nodePlaceInArm = new Dictionary<(short, int), int>();
        for (var index = 0; index < arm.Nodes.Count; index++)
            nodePlaceInArm[(arm.Nodes[index].FileId, arm.Nodes[index].PositionInFile)] = index;

        var crossFileInPairs = 0;
        foreach (var pair in sharedPairs)
        {
            var place = nodePlaceInArm[(pair.FileId, pair.FromPositionInFile)];
            if (place + 1 >= arm.Nodes.Count || arm.Nodes[place + 1].FileId != pair.FileId)
                crossFileInPairs++;
        }

        var adjacentTransitions = arm.Nodes.Count - 1;
        var seamsInStream = E09FileSplitSeam.CrossFileAdjacencyCount(arm.Nodes);

        if (crossFileInPairs != 0)
            selfCheckFailures.Add($"плечо {arm.Key}: межфайловых переходов в обучающих парах {crossFileInPairs}, карточка требует ноль");
        if (sharedPairs.Count != adjacentTransitions - seamsInStream)
            selfCheckFailures.Add($"плечо {arm.Key}: пар {sharedPairs.Count}, а смежных переходов минус стыки {adjacentTransitions - seamsInStream}");

        pairControlByArm[arm.Key] = new
        {
            смежныхПереходовВПотокеПлеча = adjacentTransitions,
            стыковФайловВПотокеПлеча = seamsInStream,
            отброшеноСтыков = seamsInStream,
            обучающихПар = sharedPairs.Count,
            арифметикаСходится = sharedPairs.Count == adjacentTransitions - seamsInStream,
            межфайловыхПереходовВОбучающихПарах = crossFileInPairs
        };

        // The split by the examination files: exactly it shows where
        // the difference of the arms comes from.
        perQueryByArm[arm.Key] = perQueryTotal.Keys
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => (object)new
            {
                файл = name,
                случаев = perQueryTotal[name],
                основнаяПанельВерно = perQuerySharedOk[name],
                диагностическаяПанельВерно = perQueryDiagnosticOk[name]
            })
            .ToList();

        // The actual training pairs of the arm go into the raw data as a whole.
        var sourceHashByFile = trainFiles.ToDictionary(
            file => file.Name,
            file => E09FileSplitSeam.Sha256(file.Source));

        Save($"training-pairs-arm-{arm.Key.ToLowerInvariant()}.json", new
        {
            плечо = arm.Key,
            составОбучения = arm.Name,
            обучающихУзлов = arm.Nodes.Count,
            обучающихПар = sharedPairs.Count,
            пары = sharedPairs.Select(pair => new
            {
                sourceHash = sourceHashByFile[pair.FileName],
                файл = pair.FileName,
                position = pair.FromPositionInFile,
                currentVector = E09FileSplitSeam.VectorText(pair.Vector),
                nextKind = pair.NextKindName,
                nextKindInt = pair.NextKindInt,
                меткаОбщегоКодировщика = pair.NextLabel
            }).ToList()
        });

        var summary = new ArmSummary(
            Key: arm.Key,
            Name: arm.Name,
            TrainNodes: arm.Nodes.Count,
            TrainPairs: sharedPairs.Count,
            UniquePositions: sharedPairs.Select(pair => pair.FileName + ":" + pair.FromPositionInFile).Distinct().Count(),
            UniqueVectors: sharedPairs.Select(pair => E09FileSplitSeam.VectorText(pair.Vector)).Distinct().Count(),
            DistinctLabels: sharedPairs.Select(pair => pair.NextLabel).Distinct().Count(),
            SharedCorrect: sharedCorrect,
            DiagnosticCorrect: diagnosticCorrect,
            ProductCorrect: productCorrect,
            LostByProductCodec: lostByProductCodec,
            FalseCreditByProductCodec: falseCreditByProductCodec,
            GoldWithCollidingLabel: goldWithCollidingLabel,
            ConstantCorrect: constantCorrect,
            Covered: covered,
            ExamTotal: examCases.Count,
            DistinctPredictions: distinctPredictions.Count,
            ExamMilliseconds: Math.Round(examClock.Elapsed.TotalMilliseconds, 3),
            FingerprintBefore: fingerprintBefore,
            FingerprintAfter: fingerprintAfter,
            ColdAnswer: coldAnswer,
            WarmAnswer: warmAnswer,
            ConstantLabel: constantLabel,
            ConstantKindName: sharedCodec.DecodeKindName(constantLabel),
            FilesInTraining: arm.Nodes.Select(node => node.FileName).Distinct().ToList());

        armSummaries.Add(summary);

        armResults.Add(new
        {
            плечо = arm.Key,
            составОбучения = arm.Name,
            файловВОбучении = summary.FilesInTraining,
            обучающихУзлов = summary.TrainNodes,
            обучающихПар = summary.TrainPairs,
            уникальныхМестОбучения = summary.UniquePositions,
            уникальныхВекторов = summary.UniqueVectors,
            разныхМеток = summary.DistinctLabels,
            контрольПоПарам = pairControlByArm[arm.Key],
            поЭкзаменационнымФайлам = perQueryByArm[arm.Key],
            основнаяПанель = new
            {
                верно = sharedCorrect,
                верноПоВидуУзла = sharedCorrectByKind,
                всего = examCases.Count,
                точность = examCases.Count == 0 ? 0 : Math.Round((double)sharedCorrect / examCases.Count, 4),
                охват = examCases.Count == 0 ? 0 : Math.Round((double)covered / examCases.Count, 4),
                разныхОтветов = distinctPredictions.Count
            },
            диагностическаяПанель = new
            {
                верно = diagnosticCorrect,
                всего = examCases.Count,
                точность = examCases.Count == 0 ? 0 : Math.Round((double)diagnosticCorrect / examCases.Count, 4)
            },
            продуктоваяПанель = new
            {
                кодировщик = "продуктовый: остаток от деления кода вида узла на 200",
                обучающихПар = productPairs.Count,
                разныхМеток = productPairs.Select(pair => pair.NextLabel).Distinct().Count(),
                верно = productCorrect,
                всего = examCases.Count,
                точность = examCases.Count == 0 ? 0 : Math.Round((double)productCorrect / examCases.Count, 4),
                потерьОтносительноПолногоКода = lostByProductCodec,
                ложныхЗачётов = falseCreditByProductCodec,
                эталонныхМетокСоСтолкновением = goldWithCollidingLabel
            },
            контрольВырождения = new
            {
                постояннаяМетка = constantLabel,
                постоянныйВидУзла = sharedCodec.DecodeKindName(constantLabel),
                верноБыло = constantCorrect,
                точность = examCases.Count == 0 ? 0 : Math.Round((double)constantCorrect / examCases.Count, 4),
                плечоОбходитКонтроль = sharedCorrect > constantCorrect
            },
            задержка = new
            {
                всегоМс = summary.ExamMilliseconds,
                наОдноПредсказаниеМкс = examCases.Count == 0
                    ? 0
                    : Math.Round(summary.ExamMilliseconds * 1000.0 / examCases.Count, 1)
            },
            размерПамяти = new
            {
                пар = summary.TrainPairs,
                оценкаБайт = summary.TrainPairs * 20,
                пояснение = "оценка: пять коротких целых, пять байтов и метка на пару"
            },
            построчно = panelRows
        });
    }

    Save("before.json", beforeRows);
    Save("after.json", afterRows);
    Save("faithfulness.json", faithfulnessRows);
    Save("arms.json", new
    {
        экзамен = "внешний, одинаковый для обоих плеч; первые 32 перехода внутри каждого файла",
        случаев = examCases.Count,
        плечи = armResults
    });

    // ── The budget of the card ─────────────────────────────────────────────────────
    if (fitCount != 2)
        selfCheckFailures.Add($"посадок обучения {fitCount}, бюджет карточки ровно 2");
    if (examPredictCalls > 256)
        selfCheckFailures.Add($"вызовов предсказания на экзамене {examPredictCalls}, бюджет карточки 256");
    foreach (var summary in armSummaries)
        if (summary.ExamTotal > 128)
            selfCheckFailures.Add($"плечо {summary.Key}: случаев экзамена {summary.ExamTotal}, бюджет карточки 128 на плечо");

    var armA = armSummaries.First(item => item.Key == "A");
    var armB = armSummaries.First(item => item.Key == "B");

    // ── The final numbers ──────────────────────────────────────────────────────
    var process = Process.GetCurrentProcess();
    clock.Stop();

    Save("metrics.json", new
    {
        триКонтрольныхЧисла = new
        {
            узловВПервомФайле = nodesInFirstFile,
            значениеДоли08 = splitValue,
            стыковФайловВПотокеУзловA = crossFileArmA,
            стыковФайловВПотокеУзловB = crossFileArmB
        },
        контрольПоПарам = new
        {
            пояснение = "требование карточки: ноль межфайловых переходов в обучающих парах каждого плеча",
            плечоA = pairControlByArm["A"],
            плечоB = pairControlByArm["B"]
        },
        поЭкзаменационнымФайлам = new
        {
            пояснение = "откуда берётся разница плеч: разбивка по экзаменационным файлам",
            плечоA = perQueryByArm["A"],
            плечоB = perQueryByArm["B"]
        },
        аналитическийКонтроль = new
        {
            доля08СовпалаСГраницейФайла = splitEqualsFileBoundary,
            плечиТождественны = splitEqualsFileBoundary
        },
        основнаяПанель = new
        {
            кодировщик = sharedCodec.Name,
            плечоA = new { верно = armA.SharedCorrect, всего = armA.ExamTotal, точность = Math.Round((double)armA.SharedCorrect / armA.ExamTotal, 4) },
            плечоB = new { верно = armB.SharedCorrect, всего = armB.ExamTotal, точность = Math.Round((double)armB.SharedCorrect / armB.ExamTotal, 4) },
            разницаВерных = armB.SharedCorrect - armA.SharedCorrect,
            разницаТочности = Math.Round((double)(armB.SharedCorrect - armA.SharedCorrect) / armA.ExamTotal, 4)
        },
        диагностическаяПанель = new
        {
            кодировщик = "пер-файловая нумерация, пересказ живых строк 113-114",
            плечоA = new { верно = armA.DiagnosticCorrect, всего = armA.ExamTotal, точность = Math.Round((double)armA.DiagnosticCorrect / armA.ExamTotal, 4) },
            плечоB = new { верно = armB.DiagnosticCorrect, всего = armB.ExamTotal, точность = Math.Round((double)armB.DiagnosticCorrect / armB.ExamTotal, 4) },
            разницаВерных = armB.DiagnosticCorrect - armA.DiagnosticCorrect,
            двусмысленныхМеток = ambiguousLabelCount
        },
        панелиРасходятся = (armB.SharedCorrect - armA.SharedCorrect) != (armB.DiagnosticCorrect - armA.DiagnosticCorrect),
        продуктоваяПанель = new
        {
            кодировщик = "продуктовый: остаток от деления кода вида узла на 200, функция NodeTypeId строка 159",
            плечоA = new
            {
                верно = armA.ProductCorrect,
                всего = armA.ExamTotal,
                точность = Math.Round((double)armA.ProductCorrect / armA.ExamTotal, 4),
                потерьОтносительноПолногоКода = armA.LostByProductCodec,
                ложныхЗачётов = armA.FalseCreditByProductCodec
            },
            плечоB = new
            {
                верно = armB.ProductCorrect,
                всего = armB.ExamTotal,
                точность = Math.Round((double)armB.ProductCorrect / armB.ExamTotal, 4),
                потерьОтносительноПолногоКода = armB.LostByProductCodec,
                ложныхЗачётов = armB.FalseCreditByProductCodec
            },
            столкнувшихсяМеток = collisionGroups.Count,
            эталонныхМетокСоСтолкновениемA = armA.GoldWithCollidingLabel,
            видовУзловПанели = panelKinds.Count,
            видовСКодомБольше199 = panelKinds.Count(kind => kind.KindInt >= 200),
            прямойОтвет = (armA.LostByProductCodec + armB.LostByProductCodec) > 0
                ? "продуктовый кодировщик теряет верные ответы на этой панели: "
                  + armA.LostByProductCodec + " в плече A и " + armB.LostByProductCodec + " в плече B"
                : collisionGroups.Count == 0
                    ? "на этой панели столкновений нет, поэтому продуктовый кодировщик верных ответов не теряет; "
                      + "панель мала, и это не доказывает отсутствия столкновений вообще"
                    : "столкновения на этой панели есть, но верных ответов продуктовый кодировщик не потерял; "
                      + "ложных зачётов " + (armA.FalseCreditByProductCodec + armB.FalseCreditByProductCodec)
        },
        контрольВырождения = new
        {
            плечоA = new { постоянныйВидУзла = armA.ConstantKindName, верноБыло = armA.ConstantCorrect, плечоОбходит = armA.SharedCorrect > armA.ConstantCorrect },
            плечоB = new { постоянныйВидУзла = armB.ConstantKindName, верноБыло = armB.ConstantCorrect, плечоОбходит = armB.SharedCorrect > armB.ConstantCorrect }
        },
        обучение = new
        {
            плечоA = new { парДо = 0, парПосле = armA.TrainPairs, отпечатокДо = armA.FingerprintBefore, отпечатокПосле = armA.FingerprintAfter, холодныйОтвет = armA.ColdAnswer, ответПослеОбучения = armA.WarmAnswer },
            плечоB = new { парДо = 0, парПосле = armB.TrainPairs, отпечатокДо = armB.FingerprintBefore, отпечатокПосле = armB.FingerprintAfter, холодныйОтвет = armB.ColdAnswer, ответПослеОбучения = armB.WarmAnswer }
        },
        бюджет = new
        {
            посадокОбучения = fitCount,
            посадокРазрешено = 2,
            вызововПредсказанияНаЭкзамене = examPredictCalls,
            вызововПредсказанияРазрешено = 256,
            проверочныхВызововПредсказания = probePredictCalls,
            обучающихУзловA = armA.TrainNodes,
            обучающихУзловB = armB.TrainNodes,
            обучающихУзловРазрешено = 512,
            лишнихОперацийМодели = 0
        },
        уровниМоделиИПотока = new
        {
            обучаемаяЕдиница = "StructuralKnnPredictor, 12.SemanticCompiler/Prediction/StructuralKnn.cs строка 166",
            обучаемоеСостояние = "список пар вектор -> метка следующего узла, строка 168",
            нейроннаяСеть = "не применяется",
            оптимизатор = "не применяется",
            шагиОбучения = "не применяется: обучение этой единицы — установка списка пар",
            уровеньИерархии = "не применяется: единица вызывается напрямую, вне ILogicalUnit"
        },
        ресурсы = new
        {
            всегоМс = Math.Round(clock.Elapsed.TotalMilliseconds, 1),
            процессорМс = Math.Round(process.TotalProcessorTime.TotalMilliseconds, 1),
            пикПамятиМб = Math.Round(process.PeakWorkingSet64 / 1024.0 / 1024.0, 2),
            управляемаяКучаМб = Math.Round(GC.GetTotalMemory(false) / 1024.0 / 1024.0, 2)
        }
    });

    // ── Three separate verdicts ──────────────────────────────────────────────
    var executionStatus = selfCheckFailures.Count == 0 ? "COMPLETED" : "COMPLETED_WITH_SELF_CHECK_FAILURES";

    var learningValidity = armA.FingerprintBefore != armA.FingerprintAfter
                           && armB.FingerprintBefore != armB.FingerprintAfter
                           && armA.TrainPairs > 0 && armB.TrainPairs > 0
        ? "VALID_FOR_NAMED_UNIT"
        : "INVALID_NO_LEARNING";

    var difference = armB.SharedCorrect - armA.SharedCorrect;
    var hypothesisStatus = splitEqualsFileBoundary
        ? "NOT_APPLICABLE_ARMS_IDENTICAL"
        : difference > 0
            ? "SUPPORTED"
            : difference < 0
                ? "CONTRADICTED"
                : "NO_EFFECT";

    Save("status.json", new
    {
        опыт = "82",
        execution_status = executionStatus,
        learning_validity = learningValidity,
        hypothesis_status = hypothesisStatus,
        названнаяМера = "число верных предсказаний вида следующего узла на внешнем экзамене из "
                        + examCases.Count + " случаев, основная панель",
        числоA = armA.SharedCorrect,
        числоB = armB.SharedCorrect,
        разница = difference,
        самопроверок = new
        {
            несовпадений = selfCheckFailures.Count,
            список = selfCheckFailures
        },
        окончаниеUtc = DateTimeOffset.UtcNow.ToString("O")
    });

    // The exit code: zero only with clean self-checks.
    return selfCheckFailures.Count == 0 ? 0 : 3;
}
catch (Exception error)
{
    // A break of the run is recorded by a separate file and not by a silent exit.
    Save("failure.json", new
    {
        опыт = "82",
        execution_status = "FAILED",
        сообщение = error.Message,
        типОшибки = error.GetType().FullName,
        стек = error.StackTrace,
        посадокОбучения = fitCount,
        вызововПредсказания = examPredictCalls + probePredictCalls,
        окончаниеUtc = DateTimeOffset.UtcNow.ToString("O")
    });
    Console.Error.WriteLine("Опыт 82 сорвался: " + error.Message);
    return 1;
}

// One case of the exam: the vector of the current node and the reference kind of the next one.
internal sealed record ExamCase(
    string QueryName,
    short QueryFileId,
    int PositionInFile,
    string CurrentKindName,
    StructuralVector Vector,
    int GoldKindInt,
    string GoldKindName,
    // The reference label by the product encoder: the remainder of dividing by 200
    // received by a call of the product function.
    int GoldProductLabel);

// The outcome of one arm in a form convenient for the summary.
internal sealed record ArmSummary(
    string Key,
    string Name,
    int TrainNodes,
    int TrainPairs,
    int UniquePositions,
    int UniqueVectors,
    int DistinctLabels,
    int SharedCorrect,
    int DiagnosticCorrect,
    int ProductCorrect,
    int LostByProductCodec,
    int FalseCreditByProductCodec,
    int GoldWithCollidingLabel,
    int ConstantCorrect,
    int Covered,
    int ExamTotal,
    int DistinctPredictions,
    double ExamMilliseconds,
    string FingerprintBefore,
    string FingerprintAfter,
    int ColdAnswer,
    int WarmAnswer,
    int ConstantLabel,
    string ConstantKindName,
    List<string> FilesInTraining);
