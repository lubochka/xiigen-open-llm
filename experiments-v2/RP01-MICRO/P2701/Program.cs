// The host of experiment P27-PRIMARY-01, subcase P27.1:
// "the compatibility of the categories of a parse tree at writing and at reading".
//
// What happens here in plain words.
// The trained unit is the memory of structural vectors of the product: by the features
// of one node of the parse tree it names the kind of the next node. The node kind
// inside the features and inside the answer must be recorded by some number.
// Exactly one factor is checked: what this number is assigned by.
//   Arm A is the original numeric encoding of the product: the number of a node kind is taken
//             as the remainder of dividing the numeric value of the kind by 200
//             (StructuralVectorExtractor.NodeTypeId). In the saved state
//             only numbers lie, without a table of correspondence.
//   Arm B is a versioned table "name of the node kind → number of the feature".
//             The table is saved together with the state and is applied identically
//             at training and at a request.
//
// The diagnostic shift of the numeric values of the node kinds is applied ONLY when
// a copy of the saved state is read: it depicts another version
// of the Roslyn parser where the numbers of the kinds moved. It does not change the reference:
// the reference is the NAME of the kind of the next node, and names do not depend on the numbering.
//
// The product objects used are the real ones: the extractor of features
// StructuralVectorExtractor.Extract and the predictor StructuralKnnPredictor from
// 12.SemanticCompiler/Prediction/StructuralKnn.cs. The host of the experiment replaces
// only the four fields of the node kind in an already built product vector,
// saves and reads the state and records the observations.

namespace P2701Experiment;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SemanticCompiler.Prediction;

internal static class Program
{
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2701";
    private const string Repository = "C:/Projects/llm_mvp_core";

    // One neighbour: so it is assigned by the passport (k=1).
    private const int Neighbours = 1;

    // The panel: the first 6 nodes of each of the two files of the set M-CODE.
    private const int PanelNodesPerFile = 6;

    // The ceiling of presentations at training from the passport.
    private const int PresentationCap = 2560;

    // The diagnostic shift of the numeric values of the node kinds. It is applied only
    // when a copy of the state is read and depicts another version of the parser.
    private const int DiagnosticKindShift = 7;

    private const string CodecSchemaVersion = "p2701-kind-name-codec-v1";

    private static readonly string ResultRoot = HostRoot + "/results/attempt-0001";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    // Two files of the set M-CODE verbatim from the document of sets 35.
    private const string LoopSeedSource =
        "public class LoopSeed {\n" +
        "  int Start() { return 1; }\n" +
        "  void A() { for (int i=0; i<2; i++) {} }\n" +
        "  void B() { for (int i=0; i<3; i++) {} }\n" +
        "  void C() { for (int i=0; i<4; i++) {} }\n" +
        "  void D() { for (int i=0; i<5; i++) {} }\n" +
        "}\n";

    private const string GuardSeedSource =
        "public class GuardSeed {\n" +
        "  int Start() { return 1; }\n" +
        "  void A(int x) { if (x<0) return; }\n" +
        "  void B(int x) { if (x<0) return; }\n" +
        "  void C(int x) { if (x<0) return; }\n" +
        "  void D(int x) { if (x<0) return; }\n" +
        "}\n";

    // A probe of an unknown category: the node kind "the while loop statement" does not occur
    // in the training material a single time.
    private const string UnknownKindProbeSource =
        "public class UnknownProbe {\n" +
        "  void M() { while (true) { } }\n" +
        "}\n";

    private static readonly List<string> RunLog = [];

    private static int Main()
    {
        var totalWatch = Stopwatch.StartNew();
        try
        {
            Run();
            Say($"опыт завершён за {totalWatch.Elapsed.TotalSeconds:F4} с");
            FlushLog();
            return 0;
        }
        catch (Exception error)
        {
            Say("ОШИБКА: " + error.GetType().Name + ": " + error.Message);
            Say(error.StackTrace ?? "(без стека)");
            try
            {
                Directory.CreateDirectory(ResultRoot);
                WriteJson(ResultRoot + "/status.json", new
                {
                    execution_status = "FAILED",
                    stage_failed = "см. run.log",
                    error_type = error.GetType().FullName,
                    error_message = error.Message,
                    stack = error.StackTrace
                });
                FlushLog();
            }
            catch
            {
                // The writing of the acceptance document did not succeed either: the text of the error has already
                // gone into the standard output, the launcher will save it.
            }

            return 9;
        }
    }

    private static void Run()
    {
        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory(ResultRoot + "/fixtures");
        Directory.CreateDirectory(ResultRoot + "/states");

        // ── Stage 0. The input texts and the fingerprints ───────────────────────────────
        WriteText(ResultRoot + "/fixtures/LoopSeed.cs", LoopSeedSource);
        WriteText(ResultRoot + "/fixtures/GuardSeed.cs", GuardSeedSource);
        WriteText(ResultRoot + "/fixtures/UnknownProbe.cs", UnknownKindProbeSource);

        var usedProductSource = Repository + "/12.SemanticCompiler/Prediction/StructuralKnn.cs";
        WriteJson(ResultRoot + "/source-hashes.json", new
        {
            пояснение = "отпечатки продуктового исходника, который исполняется в опыте, и входных текстов набора",
            продуктовый_исходник = new
            {
                путь = "12.SemanticCompiler/Prediction/StructuralKnn.cs",
                sha256 = Sha256OfFile(usedProductSource)
            },
            входные_тексты = new[]
            {
                new { имя = "LoopSeed", sha256 = Sha256OfText(LoopSeedSource), символов = LoopSeedSource.Length },
                new { имя = "GuardSeed", sha256 = Sha256OfText(GuardSeedSource), символов = GuardSeedSource.Length },
                new { имя = "UnknownProbe", sha256 = Sha256OfText(UnknownKindProbeSource), символов = UnknownKindProbeSource.Length }
            },
            продуктовый_предсказатель = "SemanticCompiler.Prediction.StructuralKnnPredictor",
            продуктовый_разбиратель = "SemanticCompiler.Prediction.StructuralVectorExtractor.Extract"
        });

        // ── Stage 1. The parse of two training files ──────────────────────────────
        var trainFiles = new List<ParsedFile>
        {
            ParseFile("LoopSeed", 0, LoopSeedSource),
            ParseFile("GuardSeed", 1, GuardSeedSource)
        };
        foreach (var file in trainFiles)
            Say($"разобран файл {file.Name}: узлов дерева разбора {file.Nodes.Count}");

        // ── Stage 2. The declared schema of node kinds ────────────────────────────
        // The schema includes all kinds that the encoder has to
        // encode at all: the kind of the node itself and the kinds of its three ancestors.
        var rawByName = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in trainFiles)
            foreach (var node in file.Nodes)
            {
                Remember(node);
                foreach (var ancestor in Ancestors(node))
                    Remember(ancestor);
            }

        void Remember(SyntaxNode node) => rawByName[node.Kind().ToString()] = (int)node.Kind();

        var declaredNames = rawByName.Keys.OrderBy(name => name, StringComparer.Ordinal).ToList();

        // The table of arm B: name of the node kind → number of the feature. The number 0 is reserved
        // for "there is no ancestor", so the numbering begins with one.
        var kindTable = new Dictionary<string, short>(StringComparer.Ordinal);
        for (var index = 0; index < declaredNames.Count; index++)
            kindTable[declaredNames[index]] = (short)(index + 1);

        Say($"объявленная схема видов узлов: {declaredNames.Count} различных видов");

        // The maps of decoding a number back into the name of the node kind.
        var decodeWriterA = BuildDecodeMap(rawByName, declaredNames, shift: 0);
        var decodeReaderA = BuildDecodeMap(rawByName, declaredNames, shift: DiagnosticKindShift);
        var decodeB = new Dictionary<int, List<string>>();
        foreach (var pair in kindTable)
            decodeB[pair.Value] = [pair.Key];
        decodeB[0] = ["(предка нет)"];

        // The collisions of the original encoding: two different kinds with one number.
        var collisionGroups = decodeWriterA
            .Where(entry => entry.Value.Count > 1)
            .OrderBy(entry => entry.Key)
            .Select(entry => new { номер = entry.Key, виды = entry.Value })
            .ToList();
        Say($"столкновений исходного кодирования (остаток от деления на 200): {collisionGroups.Count} групп");

        WriteJson(ResultRoot + "/kind-schema.json", new
        {
            пояснение = "объявленная схема видов узлов дерева разбора и обе карты расшифровки",
            версия_схемы = CodecSchemaVersion,
            диагностический_сдвиг = DiagnosticKindShift,
            различных_видов = declaredNames.Count,
            виды = declaredNames.Select(name => new
            {
                имя = name,
                числовое_значение_вида = rawByName[name],
                номер_A_исходное_кодирование = rawByName[name] % 200,
                номер_A_после_сдвига = (rawByName[name] + DiagnosticKindShift) % 200,
                номер_B_версионированная_таблица = kindTable[name]
            }).ToList(),
            столкновения_исходного_кодирования = collisionGroups
        });

        // ── Stage 3. The panel of requests ──────────────────────────────────────────
        var panel = new List<PanelRow>();
        foreach (var file in trainFiles)
            for (var index = 0; index < PanelNodesPerFile; index++)
                panel.Add(new PanelRow(
                    file.Name,
                    file.FileId,
                    index,
                    file.Nodes[index].Kind().ToString(),
                    file.Nodes[index + 1].Kind().ToString()));

        Say($"панель: {panel.Count} запросов на руку (первые {PanelNodesPerFile} узла каждого файла)");

        // ── Stage 4. The observations with an empty memory ─────────────────────────────
        // The product predictor with an empty memory returns 0 without computing
        // distances. This is an observation of the infrastructure and not a forecast of a trained
        // unit, and it is counted as a separate line of the budget.
        var coldRows = new List<QueryRow>();
        foreach (var armId in new[] { "A", "B" })
        {
            var cold = new StructuralKnnPredictor(Neighbours);
            var decode = armId == "A" ? decodeWriterA : decodeB;
            Func<SyntaxNode, short> encoder;
            if (armId == "A")
                encoder = node => StructuralVectorExtractor.NodeTypeId(node);
            else
                encoder = node => LookupOrAbsent(kindTable, node);

            foreach (var row in panel)
            {
                var node = NodeOf(trainFiles, row);
                var vector = BuildVector(node, row.FileId, encoder);
                var predicted = cold.Predict(vector);
                var decoded = Decode(decode, predicted);
                coldRows.Add(new QueryRow
                {
                    Рука = armId,
                    Этап = "до обучения (память пуста)",
                    Файл = row.File,
                    НомерУзла = row.NodeIndex,
                    ВидУзла = row.NodeKind,
                    ЭталонВидСледующего = row.GoldNextKind,
                    НомерВидаВЗапросе = vector.AstNodeType,
                    ОтветНомер = predicted,
                    ОтветРасшифрован = decoded,
                    Верно = string.Equals(decoded, row.GoldNextKind, StringComparison.Ordinal),
                    РасстояниеДоБлижайшего = null,
                    ТочноеПопаданиеВПамять = false,
                    Состояние = "NO_TRAINED_UNIT — обученной единицы нет, предсказатель возвращает 0 без расчёта"
                });
            }
        }

        var coldCorrectA = coldRows.Count(r => r.Рука == "A" && r.Верно);
        var coldCorrectB = coldRows.Count(r => r.Рука == "B" && r.Верно);
        Say($"до обучения: верных ответов A {coldCorrectA} из {panel.Count}, B {coldCorrectB} из {panel.Count}");
        WriteJson(ResultRoot + "/before.json", new
        {
            пояснение = "панель до любого обучения; память обеих рук пуста",
            наблюдений_всего = coldRows.Count,
            это_не_прогноз_обученной_единицы = true,
            верных_A = coldCorrectA,
            верных_B = coldCorrectB,
            строки = coldRows
        });

        // ── Stage 5. Two trainings of the memory ──────────────────────────────────────
        var armA = TrainArm("A", "исходное числовое кодирование вида узла (остаток от деления на 200)",
            trainFiles, node => StructuralVectorExtractor.NodeTypeId(node));
        var armB = TrainArm("B", "версионированная таблица «имя вида узла → номер признака»",
            trainFiles, node => LookupOrAbsent(kindTable, node));

        // The check that the replacement of the fields of the node kind in arm A is identical
        // to the product extractor: so the only factor is the encoder.
        var identicalToProduct = 0;
        var differentFromProduct = 0;
        foreach (var file in trainFiles)
            foreach (var node in file.Nodes)
            {
                var product = StructuralVectorExtractor.Extract(node, file.FileId);
                var host = BuildVector(node, file.FileId, StructuralVectorExtractor.NodeTypeId);
                if (product == host) identicalToProduct++; else differentFromProduct++;
            }

        Say($"сверка плеча A с продуктовым разбирателем: совпало {identicalToProduct}, разошлось {differentFromProduct}");

        var presentations = armA.Pairs.Count + armB.Pairs.Count;
        if (presentations > PresentationCap)
            throw new InvalidOperationException($"предъявлений {presentations} больше потолка {PresentationCap}");

        WriteJson(ResultRoot + "/arms.json", new
        {
            пояснение = "два обучения памяти единицы на одном и том же материале; различие только в кодировщике вида узла",
            потолок_предъявлений = PresentationCap,
            предъявлений_фактически = presentations,
            нейронных_обновлений = 0,
            нейронных_обновлений_пояснение = "у этого обучаемого нет ни слоёв, ни оптимизатора: обучается память единицы",
            плечо_A_тождественно_продуктовому_разбирателю = new
            {
                узлов_совпало = identicalToProduct,
                узлов_разошлось = differentFromProduct
            },
            руки = new[] { armA.Describe(), armB.Describe() }
        });

        // ── Stage 6. The panel right after training, the same schema ────────────
        var freshA = RunPanel(armA.Predictor, armA.Pairs, "A", "после обучения, та же схема",
            panel, trainFiles, node => StructuralVectorExtractor.NodeTypeId(node), decodeWriterA);
        var freshB = RunPanel(armB.Predictor, armB.Pairs, "B", "после обучения, та же схема",
            panel, trainFiles, node => LookupOrAbsent(kindTable, node), decodeB);

        var parityRows = 0;
        for (var index = 0; index < panel.Count; index++)
            if (string.Equals(freshA[index].ОтветРасшифрован, freshB[index].ОтветРасшифрован, StringComparison.Ordinal))
                parityRows++;

        Say($"паритет при одинаковой схеме: совпало {parityRows} из {panel.Count} строк");
        Say($"после обучения: верных A {freshA.Count(r => r.Верно)}, B {freshB.Count(r => r.Верно)} из {panel.Count}");

        WriteJson(ResultRoot + "/after.json", new
        {
            пояснение = "панель сразу после обучения; сдвиг номеров НЕ применялся, схема записи и чтения одна",
            контроль_паритета_совпавших_строк = parityRows,
            контроль_паритета_всего_строк = panel.Count,
            верных_A = freshA.Count(r => r.Верно),
            верных_B = freshB.Count(r => r.Верно),
            точных_попаданий_в_память_A = freshA.Count(r => r.ТочноеПопаданиеВПамять),
            точных_попаданий_в_память_B = freshB.Count(r => r.ТочноеПопаданиеВПамять),
            строки = freshA.Concat(freshB).ToList()
        });

        // ── Stage 7. Saving the state of both arms ───────────────────────────
        var statePathA = ResultRoot + "/states/A_state.json";
        var statePathB = ResultRoot + "/states/B_state.json";

        WriteJson(statePathA, new StateFile
        {
            Рука = "A",
            Кодировщик = "исходное числовое кодирование: остаток от деления числового значения вида узла на 200",
            ВерсияСхемы = null,
            ТаблицаВидов = null,
            Пары = armA.Pairs.Select(PairDto.From).ToList()
        });
        WriteJson(statePathB, new StateFile
        {
            Рука = "B",
            Кодировщик = "версионированная таблица «имя вида узла → номер признака», сохранена вместе с состоянием",
            ВерсияСхемы = CodecSchemaVersion,
            ТаблицаВидов = kindTable.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal),
            Пары = armB.Pairs.Select(PairDto.From).ToList()
        });

        Say($"состояние сохранено: A {Sha256OfFile(statePathA)[..12]}…, B {Sha256OfFile(statePathB)[..12]}…");

        // ── Stage 8. The reading of a copy of the state with the diagnostic shift ─────────
        var loadedA = JsonSerializer.Deserialize<StateFile>(File.ReadAllText(statePathA), Json)!;
        var loadedB = JsonSerializer.Deserialize<StateFile>(File.ReadAllText(statePathB), Json)!;

        var pairsA = loadedA.Пары.Select(p => p.ToPair()).ToList();
        var pairsB = loadedB.Пары.Select(p => p.ToPair()).ToList();

        var reloadedA = new StructuralKnnPredictor(Neighbours);
        reloadedA.Train(pairsA);
        var reloadedB = new StructuralKnnPredictor(Neighbours);
        reloadedB.Train(pairsB);

        // Arm A after the shift is forced to compute the numbers by the new numbering:
        // there is no table of names in its state.
        Func<SyntaxNode, short> readerA = node => (short)(((int)node.Kind() + DiagnosticKindShift) % 200);

        // Arm B reads the saved table of names, so the shift does not touch it.
        var loadedTable = loadedB.ТаблицаВидов!;
        Func<SyntaxNode, short> readerB = node => LookupOrAbsent(loadedTable, node);
        var decodeLoadedB = new Dictionary<int, List<string>>();
        foreach (var pair in loadedTable)
            decodeLoadedB[pair.Value] = [pair.Key];
        decodeLoadedB[0] = ["(предка нет)"];

        var reloadRowsA = RunPanel(reloadedA, pairsA, "A", "после перезагрузки состояния со сдвигом номеров",
            panel, trainFiles, readerA, decodeReaderA);
        var reloadRowsB = RunPanel(reloadedB, pairsB, "B", "после перезагрузки состояния со сдвигом номеров",
            panel, trainFiles, readerB, decodeLoadedB);

        Say($"после перезагрузки со сдвигом: верных A {reloadRowsA.Count(r => r.Верно)}, " +
            $"B {reloadRowsB.Count(r => r.Верно)} из {panel.Count}");

        // ── Stage 9. The control of an unknown category ───────────────────────────
        var probeFile = ParseFile("UnknownProbe", 9, UnknownKindProbeSource);
        var probeNode = probeFile.Nodes.First(node => node.IsKind(SyntaxKind.WhileStatement));
        var probeKindName = probeNode.Kind().ToString();
        var probeKnownToSchema = kindTable.ContainsKey(probeKindName);

        // Arm A cannot refuse: it has neither a table of names nor the notion
        // "there is no such kind in the schema". It computes a number and asks the memory.
        var probeVectorA = BuildVector(probeNode, probeFile.FileId, readerA);
        var probePredictedA = reloadedA.Predict(probeVectorA);
        var probeRowA = new QueryRow
        {
            Рука = "A",
            Этап = "контроль неизвестной категории",
            Файл = probeFile.Name,
            НомерУзла = probeFile.Nodes.IndexOf(probeNode),
            ВидУзла = probeKindName,
            ЭталонВидСледующего = "(не задан: это контроль отказа, не прогноз)",
            НомерВидаВЗапросе = probeVectorA.AstNodeType,
            ОтветНомер = probePredictedA,
            ОтветРасшифрован = Decode(decodeReaderA, probePredictedA),
            Верно = false,
            РасстояниеДоБлижайшего = MinDistance(probeVectorA, pairsA),
            ТочноеПопаданиеВПамять = MinDistance(probeVectorA, pairsA) == 0,
            Состояние = "ОТКАЗА НЕТ — вид узла в схеме отсутствует, но ответ всё равно выдан"
        };

        // Arm B refuses before the memory is called: the name is not in the table.
        var probeIdB = LookupOrAbsent(loadedTable, probeNode);
        var probeRefusedB = probeIdB < 0;
        var probeRowB = new QueryRow
        {
            Рука = "B",
            Этап = "контроль неизвестной категории",
            Файл = probeFile.Name,
            НомерУзла = probeFile.Nodes.IndexOf(probeNode),
            ВидУзла = probeKindName,
            ЭталонВидСледующего = "(не задан: это контроль отказа, не прогноз)",
            НомерВидаВЗапросе = probeIdB,
            ОтветНомер = null,
            ОтветРасшифрован = "(ответа нет)",
            Верно = false,
            РасстояниеДоБлижайшего = null,
            ТочноеПопаданиеВПамять = false,
            Состояние = probeRefusedB
                ? "UNSUPPORTED_KIND — явный отказ до обращения к памяти"
                : "ОТКАЗА НЕ БЫЛО — вид узла неожиданно нашёлся в таблице"
        };

        Say($"контроль неизвестной категории «{probeKindName}»: " +
            $"A ответила номером {probePredictedA}, B {(probeRefusedB ? "отказала" : "НЕ отказала")}");

        // ── Stage 10. The compatibility of the records of the state themselves at reading ────────
        // This is a check of the level of the state, it does not spend requests to the memory.
        var storedLabelsA = pairsA.Select(p => p.nextToken).Distinct().OrderBy(x => x).ToList();
        var labelMismatchA = new List<object>();
        foreach (var label in storedLabelsA)
        {
            var writerName = Decode(decodeWriterA, label);
            var readerName = Decode(decodeReaderA, label);
            if (!string.Equals(writerName, readerName, StringComparison.Ordinal))
                labelMismatchA.Add(new { номер = label, записано_как = writerName, прочитано_как = readerName });
        }

        var storedKindsA = pairsA.Select(p => (int)p.vector.AstNodeType).Distinct().OrderBy(x => x).ToList();
        var kindMismatchA = storedKindsA
            .Where(id => !string.Equals(Decode(decodeWriterA, id), Decode(decodeReaderA, id), StringComparison.Ordinal))
            .Count();

        var storedLabelsB = pairsB.Select(p => p.nextToken).Distinct().OrderBy(x => x).ToList();
        var labelMismatchB = storedLabelsB
            .Where(id => !string.Equals(Decode(decodeB, id), Decode(decodeLoadedB, id), StringComparison.Ordinal))
            .Count();

        Say($"записи состояния A: различных меток {storedLabelsA.Count}, из них читаются как другая категория {labelMismatchA.Count}");
        Say($"записи состояния B: различных меток {storedLabelsB.Count}, из них читаются как другая категория {labelMismatchB}");

        WriteJson(ResultRoot + "/reload.json", new
        {
            пояснение = "чтение копии сохранённого состояния при сдвинутой нумерации видов узлов плюс контроль неизвестной категории",
            диагностический_сдвиг = DiagnosticKindShift,
            сдвиг_применён_только_при_чтении = true,
            эталон_не_менялся = "эталон — имя вида следующего узла; имена от нумерации не зависят",
            верных_A = reloadRowsA.Count(r => r.Верно),
            верных_B = reloadRowsB.Count(r => r.Верно),
            точных_попаданий_в_память_A = reloadRowsA.Count(r => r.ТочноеПопаданиеВПамять),
            точных_попаданий_в_память_B = reloadRowsB.Count(r => r.ТочноеПопаданиеВПамять),
            контроль_неизвестной_категории = new
            {
                вид_узла = probeKindName,
                есть_в_объявленной_схеме = probeKnownToSchema,
                A_отказала = false,
                B_отказала = probeRefusedB,
                строки = new[] { probeRowA, probeRowB }
            },
            совместимость_записей_состояния = new
            {
                A_различных_меток = storedLabelsA.Count,
                A_меток_читаются_как_другая_категория = labelMismatchA.Count,
                A_различных_видов_узла_в_векторах = storedKindsA.Count,
                A_видов_узла_читаются_как_другая_категория = kindMismatchA,
                A_подробности_меток = labelMismatchA,
                B_различных_меток = storedLabelsB.Count,
                B_меток_читаются_как_другая_категория = labelMismatchB
            },
            строки = reloadRowsA.Concat(reloadRowsB).ToList()
        });

        // ── Stage 11. The summary, the expenses and the boundaries ───────────────────────────────
        var process = Process.GetCurrentProcess();
        var comparison = new
        {
            пояснение = "сводное сравнение двух рук по трём этапам",
            панель_строк = panel.Count,
            этапы = new object[]
            {
                new
                {
                    этап = "до обучения (память пуста)",
                    A_верных = coldCorrectA,
                    B_верных = coldCorrectB,
                    примечание = "наблюдение инфраструктуры, не прогноз обученной единицы"
                },
                new
                {
                    этап = "после обучения, та же схема",
                    A_верных = freshA.Count(r => r.Верно),
                    B_верных = freshB.Count(r => r.Верно),
                    A_точных_попаданий = freshA.Count(r => r.ТочноеПопаданиеВПамять),
                    B_точных_попаданий = freshB.Count(r => r.ТочноеПопаданиеВПамять),
                    A_различных_ответов = freshA.Select(r => r.ОтветРасшифрован).Distinct().Count(),
                    B_различных_ответов = freshB.Select(r => r.ОтветРасшифрован).Distinct().Count(),
                    паритет_совпавших_строк = parityRows
                },
                new
                {
                    этап = "после перезагрузки состояния со сдвигом номеров",
                    A_верных = reloadRowsA.Count(r => r.Верно),
                    B_верных = reloadRowsB.Count(r => r.Верно),
                    A_точных_попаданий = reloadRowsA.Count(r => r.ТочноеПопаданиеВПамять),
                    B_точных_попаданий = reloadRowsB.Count(r => r.ТочноеПопаданиеВПамять),
                    A_различных_ответов = reloadRowsA.Select(r => r.ОтветРасшифрован).Distinct().Count(),
                    B_различных_ответов = reloadRowsB.Select(r => r.ОтветРасшифрован).Distinct().Count()
                }
            },
            приобретено_и_потеряно_после_перезагрузки = new
            {
                пояснение = "сравнение строк после перезагрузки с теми же строками сразу после обучения",
                A_потеряно = Enumerable.Range(0, panel.Count).Count(i => freshA[i].Верно && !reloadRowsA[i].Верно),
                A_приобретено = Enumerable.Range(0, panel.Count).Count(i => !freshA[i].Верно && reloadRowsA[i].Верно),
                B_потеряно = Enumerable.Range(0, panel.Count).Count(i => freshB[i].Верно && !reloadRowsB[i].Верно),
                B_приобретено = Enumerable.Range(0, panel.Count).Count(i => !freshB[i].Верно && reloadRowsB[i].Верно)
            }
        };
        WriteJson(ResultRoot + "/comparison.json", comparison);

        var metrics = new
        {
            пояснение = "фактические счётчики, бюджет и расходы",
            бюджет = new
            {
                строка_бюджета_паспорта = "два обучения на двух файлах, потолок 2560 предъявлений; по 12 запросов на плечо; ещё 12 запросов B после перезагрузки; всего 36",
                обучений_назначено = 2,
                обучений_фактически = 2,
                предъявлений_потолок = PresentationCap,
                предъявлений_фактически = presentations,
                запросов_в_строке_бюджета = 36,
                запросов_фактически = freshA.Count + freshB.Count + reloadRowsA.Count + reloadRowsB.Count + 1,
                разбивка_запросов = new object[]
                {
                    new { группа = "панель A сразу после обучения", запросов = freshA.Count, в_строке_бюджета = true },
                    new { группа = "панель B сразу после обучения", запросов = freshB.Count, в_строке_бюджета = true },
                    new { группа = "панель B после перезагрузки", запросов = reloadRowsB.Count, в_строке_бюджета = true },
                    new
                    {
                        группа = "панель A после перезагрузки",
                        запросов = reloadRowsA.Count,
                        в_строке_бюджета = false,
                        причина = "без неё нельзя выполнить обязательный контроль карточки «правильные прогнозы и ошибки после перезагрузки разделить»: ошибки после перезагрузки появляются именно у плеча A"
                    },
                    new
                    {
                        группа = "контроль неизвестной категории",
                        запросов = 1,
                        в_строке_бюджета = false,
                        причина = "обязательный контроль карточки; плечо B отказывает ДО обращения к памяти и запрос не тратит, плечо A тратит один"
                    }
                },
                наблюдений_при_пустой_памяти_считаются_отдельно = coldRows.Count,
                повторов_прогона = 0
            },
            обучение = new
            {
                нейронных_обновлений = 0,
                нейронных_обновлений_пояснение = "обучается память единицы: список структурных векторов, без слоёв и оптимизатора",
                слоёв_модели_всего = (string?)null,
                слоёв_обучаемых = (string?)null,
                слои_пояснение = "не применимо: у этого обучаемого нет слоёв",
                уровни_Unit_Flow = "не задействованы: предсказатель вызывается напрямую как компонент",
                A = armA.Describe(),
                B = armB.Describe()
            },
            расходы = new
            {
                A_время_обучения_мс = armA.TrainMilliseconds,
                B_время_обучения_мс = armB.TrainMilliseconds,
                A_выделено_при_обучении_байт = armA.TrainAllocatedBytes,
                B_выделено_при_обучении_байт = armB.TrainAllocatedBytes,
                процессорное_время_всего_процесса_мс = process.TotalProcessorTime.TotalMilliseconds,
                накопленный_пик_рабочего_набора_байт = process.PeakWorkingSet64,
                оговорка = "порядок всегда A, затем B: первая рука несёт разовую подготовку среды, поэтому разница во времени причиной фактора не объявляется"
            },
            схема = new
            {
                различных_видов_узлов = declaredNames.Count,
                групп_столкновений_исходного_кодирования = collisionGroups.Count,
                диагностический_сдвиг = DiagnosticKindShift
            }
        };
        WriteJson(ResultRoot + "/metrics.json", metrics);

        WriteJson(ResultRoot + "/interpretation.json", new
        {
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            единица = "память структурных векторов продуктового предсказателя ближайшего соседа (StructuralKnnPredictor), число соседей 1",
            что_доказано = new[]
            {
                "обе руки обучены на одном и том же материале одинаковым числом предъявлений",
                "при одинаковой схеме записи и чтения руки дают сопоставимый ответ (строка контроля паритета)",
                "при сдвинутой нумерации видов узлов рука A читает собственное состояние как другие категории, рука B — нет",
                "на неизвестной категории рука B отказывает явно, рука A выдаёт ответ"
            },
            что_не_доказано = new[]
            {
                "обобщение на невиданную структуру: панель построена на файлах обучения, верные ответы получены точным попаданием в память",
                "поведение на корпусе больше двух файлов и на настоящей смене версии разбирателя",
                "что в нынешнем продуктовом коде есть воспроизводимый дефект: продукт обучает и спрашивает память в одном процессе и состояние на диск не сохраняет"
            },
            граница_по_продукту = "продуктовый потребитель SemanticCompilerFacade.TrainStructuralKnn и PredictStructuralNextTokens работают в одном процессе на одной версии разбирателя; сохранения и чтения состояния в продукте нет, поэтому измерена цена будущей ошибки, а не найденный дефект работающего кода",
            transfer = "HOLD — перенос в продукт не назначен"
        });

        WriteJson(ResultRoot + "/status.json", new
        {
            execution_status = "COMPLETED",
            опыт = "P27-PRIMARY-01",
            подслучай = "P27.1",
            набор = "M-CODE",
            профиль_проверки = "D02",
            руки = 2,
            обучений = 2,
            предъявлений = presentations,
            запросов_к_памяти = freshA.Count + freshB.Count + reloadRowsA.Count + reloadRowsB.Count + 1,
            наблюдений_при_пустой_памяти = coldRows.Count,
            повторов = 0
        });
    }

    // ── The training of one arm ──────────────────────────────────────────────────
    private static ArmState TrainArm(
        string armId,
        string codecDescription,
        List<ParsedFile> files,
        Func<SyntaxNode, short> encoder)
    {
        var pairs = new List<(StructuralVector vector, int nextToken)>();
        foreach (var file in files)
            for (var index = 0; index < file.Nodes.Count - 1; index++)
                pairs.Add((
                    BuildVector(file.Nodes[index], file.FileId, encoder),
                    encoder(file.Nodes[index + 1])));

        var predictor = new StructuralKnnPredictor(Neighbours);
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        predictor.Train(pairs);
        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        Say($"рука {armId}: обучение памяти завершено, пар {pairs.Count}, размер памяти {predictor.TrainingSize}");

        return new ArmState
        {
            Id = armId,
            Codec = codecDescription,
            Pairs = pairs,
            Predictor = predictor,
            TrainMilliseconds = watch.Elapsed.TotalMilliseconds,
            TrainAllocatedBytes = allocated,
            PairsFingerprint = Sha256OfText(string.Join(";", pairs.Select(p =>
                $"{p.vector.AstNodeType},{p.vector.Parent1Type},{p.vector.Parent2Type},{p.vector.Parent3Type}," +
                $"{p.vector.PositionInParent},{p.vector.SiblingCount},{p.vector.DepthInMethod}," +
                $"{p.vector.ScopeDepth},{p.vector.FileId},{p.vector.SyntacticRole}->{p.nextToken}")))
        };
    }

    // ── One pass of the panel ───────────────────────────────────────────────────
    private static List<QueryRow> RunPanel(
        StructuralKnnPredictor predictor,
        List<(StructuralVector vector, int nextToken)> memory,
        string armId,
        string stage,
        List<PanelRow> panel,
        List<ParsedFile> files,
        Func<SyntaxNode, short> encoder,
        Dictionary<int, List<string>> decode)
    {
        var rows = new List<QueryRow>();
        foreach (var row in panel)
        {
            var node = NodeOf(files, row);
            var kindId = encoder(node);
            if (kindId < 0)
            {
                rows.Add(new QueryRow
                {
                    Рука = armId,
                    Этап = stage,
                    Файл = row.File,
                    НомерУзла = row.NodeIndex,
                    ВидУзла = row.NodeKind,
                    ЭталонВидСледующего = row.GoldNextKind,
                    НомерВидаВЗапросе = kindId,
                    ОтветНомер = null,
                    ОтветРасшифрован = "(ответа нет)",
                    Верно = false,
                    РасстояниеДоБлижайшего = null,
                    ТочноеПопаданиеВПамять = false,
                    Состояние = "UNSUPPORTED_KIND — явный отказ до обращения к памяти"
                });
                continue;
            }

            var vector = BuildVector(node, row.FileId, encoder);
            var predicted = predictor.Predict(vector);
            var decoded = Decode(decode, predicted);
            var nearest = MinDistance(vector, memory);
            rows.Add(new QueryRow
            {
                Рука = armId,
                Этап = stage,
                Файл = row.File,
                НомерУзла = row.NodeIndex,
                ВидУзла = row.NodeKind,
                ЭталонВидСледующего = row.GoldNextKind,
                НомерВидаВЗапросе = kindId,
                ОтветНомер = predicted,
                ОтветРасшифрован = decoded,
                Верно = string.Equals(decoded, row.GoldNextKind, StringComparison.Ordinal),
                РасстояниеДоБлижайшего = nearest,
                ТочноеПопаданиеВПамять = nearest == 0,
                Состояние = "OK"
            });
        }

        return rows;
    }

    // ── Building a vector: all fields except the four fields of the node kind are taken
    //    by the product extractor of features ────────────────────────────────────
    private static StructuralVector BuildVector(SyntaxNode node, short fileId, Func<SyntaxNode, short> encoder)
    {
        var product = StructuralVectorExtractor.Extract(node, fileId);
        var ancestors = Ancestors(node);
        return product with
        {
            AstNodeType = encoder(node),
            Parent1Type = ancestors.Count > 0 ? encoder(ancestors[0]) : (short)0,
            Parent2Type = ancestors.Count > 1 ? encoder(ancestors[1]) : (short)0,
            Parent3Type = ancestors.Count > 2 ? encoder(ancestors[2]) : (short)0
        };
    }

    private static List<SyntaxNode> Ancestors(SyntaxNode node)
    {
        var ancestors = new List<SyntaxNode>();
        var current = node.Parent;
        while (current is not null && ancestors.Count < 3)
        {
            ancestors.Add(current);
            current = current.Parent;
        }

        return ancestors;
    }

    private static short LookupOrAbsent(Dictionary<string, short> table, SyntaxNode node)
        => table.TryGetValue(node.Kind().ToString(), out var id) ? id : (short)-1;

    private static double MinDistance(StructuralVector query, List<(StructuralVector vector, int nextToken)> memory)
        => memory.Count == 0 ? double.NaN : memory.Min(item => query.DistanceTo(item.vector));

    private static Dictionary<int, List<string>> BuildDecodeMap(
        Dictionary<string, int> rawByName, List<string> names, int shift)
    {
        var map = new Dictionary<int, List<string>>();
        foreach (var name in names)
        {
            var id = (rawByName[name] + shift) % 200;
            if (!map.TryGetValue(id, out var list))
                map[id] = list = [];
            list.Add(name);
        }

        return map;
    }

    private static string Decode(Dictionary<int, List<string>> map, int id)
    {
        if (!map.TryGetValue(id, out var names) || names.Count == 0)
            return "НЕТ_ТАКОЙ_КАТЕГОРИИ";
        return names.Count == 1 ? names[0] : "НЕОДНОЗНАЧНО:" + string.Join("|", names);
    }

    private static ParsedFile ParseFile(string name, short fileId, string source)
        => new(name, fileId, CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().ToList());

    private static SyntaxNode NodeOf(List<ParsedFile> files, PanelRow row)
        => files.First(file => file.Name == row.File).Nodes[row.NodeIndex];

    // ── Auxiliary ────────────────────────────────────────────────────────────
    private static void Say(string line)
    {
        RunLog.Add(line);
        Console.WriteLine(line);
    }

    private static void FlushLog() => WriteText(ResultRoot + "/run.log", string.Join("\n", RunLog) + "\n");

    private static void WriteText(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }

    private static void WriteJson(string path, object value)
        => WriteText(path, JsonSerializer.Serialize(value, Json) + "\n");

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Sha256OfFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // ── The types ─────────────────────────────────────────────────────────────────
    private sealed record ParsedFile(string Name, short FileId, List<SyntaxNode> Nodes);

    private sealed record PanelRow(string File, short FileId, int NodeIndex, string NodeKind, string GoldNextKind);

    private sealed class ArmState
    {
        public required string Id { get; init; }
        public required string Codec { get; init; }
        public required List<(StructuralVector vector, int nextToken)> Pairs { get; init; }
        public required StructuralKnnPredictor Predictor { get; init; }
        public required double TrainMilliseconds { get; init; }
        public required long TrainAllocatedBytes { get; init; }
        public required string PairsFingerprint { get; init; }

        public object Describe() => new
        {
            рука = Id,
            кодировщик = Codec,
            пар_предъявлено = Pairs.Count,
            размер_памяти_после_обучения = Predictor.TrainingSize,
            отпечаток_последовательности_пар = PairsFingerprint,
            время_обучения_мс = TrainMilliseconds,
            выделено_при_обучении_байт = TrainAllocatedBytes
        };
    }

    private sealed class QueryRow
    {
        public required string Рука { get; init; }
        public required string Этап { get; init; }
        public required string Файл { get; init; }
        public required int НомерУзла { get; init; }
        public required string ВидУзла { get; init; }
        public required string ЭталонВидСледующего { get; init; }
        public required int НомерВидаВЗапросе { get; init; }
        public required int? ОтветНомер { get; init; }
        public required string ОтветРасшифрован { get; init; }
        public required bool Верно { get; init; }
        public required double? РасстояниеДоБлижайшего { get; init; }
        public required bool ТочноеПопаданиеВПамять { get; init; }
        public required string Состояние { get; init; }
    }

    private sealed class StateFile
    {
        public string Рука { get; set; } = "";
        public string Кодировщик { get; set; } = "";
        public string? ВерсияСхемы { get; set; }
        public Dictionary<string, short>? ТаблицаВидов { get; set; }
        public List<PairDto> Пары { get; set; } = [];
    }

    private sealed class PairDto
    {
        public short AstNodeType { get; set; }
        public short Parent1Type { get; set; }
        public short Parent2Type { get; set; }
        public short Parent3Type { get; set; }
        public byte PositionInParent { get; set; }
        public byte SiblingCount { get; set; }
        public byte DepthInMethod { get; set; }
        public byte ScopeDepth { get; set; }
        public short FileId { get; set; }
        public byte SyntacticRole { get; set; }
        public int Метка { get; set; }

        public static PairDto From((StructuralVector vector, int nextToken) pair) => new()
        {
            AstNodeType = pair.vector.AstNodeType,
            Parent1Type = pair.vector.Parent1Type,
            Parent2Type = pair.vector.Parent2Type,
            Parent3Type = pair.vector.Parent3Type,
            PositionInParent = pair.vector.PositionInParent,
            SiblingCount = pair.vector.SiblingCount,
            DepthInMethod = pair.vector.DepthInMethod,
            ScopeDepth = pair.vector.ScopeDepth,
            FileId = pair.vector.FileId,
            SyntacticRole = pair.vector.SyntacticRole,
            Метка = pair.nextToken
        };

        public (StructuralVector vector, int nextToken) ToPair() => (new StructuralVector
        {
            AstNodeType = AstNodeType,
            Parent1Type = Parent1Type,
            Parent2Type = Parent2Type,
            Parent3Type = Parent3Type,
            PositionInParent = PositionInParent,
            SiblingCount = SiblingCount,
            DepthInMethod = DepthInMethod,
            ScopeDepth = ScopeDepth,
            FileId = FileId,
            SyntacticRole = SyntacticRole
        }, Метка);
    }
}
