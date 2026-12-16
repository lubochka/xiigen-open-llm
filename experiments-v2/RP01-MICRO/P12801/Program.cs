// The workflow of the experiment of queue 128, the requirement PHRASE-COVERAGE-CAP-01.
//
// The human question. The translator learned to compose a translation of learned
// phrases. To choose by which pieces to cover a string, it goes over
// the non-intersecting sets of segments. The enumeration is limited by the number of finished
// splits. The question: does the limit 256 lose the possibility to cover THE FIRST word
// of the string, and does the limit 2048 return the full coverage.
//
// The only factor is the limit of the enumeration in ONE parameterized copy
// of the composer: arm A = 256, arm B = 2048. Two diverging composers
// are forbidden by the card, so there is exactly one function Compose with the argument cap here.
//
// The training is real and is the product one: one call of
// TranslationMachine.TrainStructuredBatchAsync on 29 lessons, inside which
// the product ExecutorUnit.TrainOnExample writes the phrase memory. A cast
// of the dictionaries of the stand instead of the training is forbidden.
//
// A separate reference panel calls the LIVE product planner
// TranslationPhraseCompositionPlanner. This is not an arm of the experiment: it is counted
// separately as a control of the implementation because its cost does not enter
// the scientific budget of the card.
//
// The guard inside the program: a list of problems; the return code 0 only with an empty
// list, otherwise 9. An honest code nine is better than a tailored zero.

namespace P12801Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

// One training pair in a human form before it is turned into a product record.
internal sealed record LessonPair(string ExampleId, string Source, string Target);

// One row of the panel. The reference is set for both rows because both are checked.
internal sealed record PanelRow(string RowId, string Source, string Gold, string Kind);

// One learned correspondence of a phrase read from the saved state.
internal sealed record PhraseEntry(int Ordinal, string Key, string[] SourceTokens, string Target);

// The learned maps read from the product snapshot of the state.
internal sealed record LearnedMaps(
    IReadOnlyList<PhraseEntry> Phrases,
    IReadOnlyDictionary<string, string> TopicSource,
    IReadOnlyDictionary<string, string> LegacyExactSource,
    IReadOnlyDictionary<string, string> WordMap,
    IReadOnlyDictionary<string, string> SurfaceWordMap);

// The result of one call of the copied composer.
internal sealed record ComposeResult(
    string RowId,
    string Arm,
    int Cap,
    bool Succeeded,
    string Translation,
    int SourceTokenCount,
    int CoveredSourceTokens,
    double Coverage,
    int PhraseSpans,
    int PhraseTokens,
    int WordFallbackTokens,
    IReadOnlyList<string> ChosenSpans,
    IReadOnlyList<string> ChosenKeys,
    IReadOnlyList<int> OrdinalKey,
    int EnumeratedSegmentations,
    bool EnumerationCapHit,
    bool FellBackToGreedy,
    string RefusalKind,
    bool? ExactCorrect);

// The answer of the ordinary product consumer to one row.
internal sealed record ConsumerAnswer(
    string RowId,
    string Source,
    string Kind,
    string Gold,
    string Answer,
    string AdapterId,
    string Verdict,
    double Confidence,
    bool ExactCorrect,
    string Outcome);

// The result of the live product planner on one row.
internal sealed record PlannerReference(
    string RowId,
    int SourceTokenCount,
    int CoveredSourceTokens,
    int PhraseSpanCount,
    IReadOnlyList<string> ChosenSourceKeys,
    string Composed,
    bool ExactCorrect,
    string AlgorithmIdentity,
    int MaxPlannedSourceTokens,
    bool PlannerScopeAdmitted);

// A slice of the learned state.
internal sealed record StateView(
    string Sha256,
    string Version,
    bool HasStructuredTraining,
    int KnnEntryCount,
    IReadOnlyList<string> KnnEntries,
    IReadOnlyList<string> PhraseMapInStoredOrder,
    IReadOnlyList<string> TopicSourceMap,
    IReadOnlyList<string> LegacyExactSourceMap,
    IReadOnlyList<string> WordMap,
    IReadOnlyList<string> SurfaceWordMap,
    IReadOnlyList<string> TrainingHistory,
    IReadOnlyList<string> StructuredTrainingIdentities);

// The identity of the assembly and of the process: what exactly was executed.
internal sealed record RunIdentity(
    string Mode,
    int ProcessId,
    string ProcessStartUtc,
    string WorkingDirectory,
    string Configuration,
    string RuntimeVersion,
    string ExperimentAssemblyPath,
    string ExperimentAssemblySha256,
    string DomainAssemblyPath,
    string DomainAssemblySha256);

internal static class Program
{
    // ── The passport of the experiment ─────────────────────────────────────────────────────────
    private const string RequirementId = "PHRASE-COVERAGE-CAP-01";
    private const string QueueRow = "128";
    private const string NodeId = "P12801";
    private const string SourceId = "phrase-cap-fixture-v1";
    private const string BatchId = "PC01-main-v1";
    private const string Topic = "general";
    private const string SourceLang = "en";
    private const string TargetLang = "ru";
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // Arm A is the limit 256. Arm B is the limit 2048. This is the only factor.
    private const int CapA = 256;
    private const int CapB = 2048;

    // The limit of the length of a string for the enumeration: at a larger length the copy must
    // return to the greedy behaviour, as the product does.
    private const int MaxContentTokensForEnumeration = 8;

    // Twenty-nine lessons of the card in the given order S01…S29.
    private static readonly LessonPair[] Lessons =
    [
        new("PC01-S01", "red", "красные"),
        new("PC01-S02", "red birds", "красные птицы"),
        new("PC01-S03", "red birds build", "красные птицы строят"),
        new("PC01-S04", "red birds build warm", "красные птицы строят тёплые"),
        new("PC01-S05", "red birds build warm nests", "красные птицы строят тёплые гнёзда"),
        new("PC01-S06", "red birds build warm nests beside", "красные птицы строят тёплые гнёзда возле"),
        new("PC01-S07", "red birds build warm nests beside rivers", "красные птицы строят тёплые гнёзда возле рек"),
        new("PC01-S08", "birds", "птицы"),
        new("PC01-S09", "birds build", "птицы строят"),
        new("PC01-S10", "birds build warm", "птицы строят тёплые"),
        new("PC01-S11", "birds build warm nests", "птицы строят тёплые гнёзда"),
        new("PC01-S12", "birds build warm nests beside", "птицы строят тёплые гнёзда возле"),
        new("PC01-S13", "birds build warm nests beside rivers", "птицы строят тёплые гнёзда возле рек"),
        new("PC01-S14", "build", "строят"),
        new("PC01-S15", "build warm", "строят тёплые"),
        new("PC01-S16", "build warm nests", "строят тёплые гнёзда"),
        new("PC01-S17", "build warm nests beside", "строят тёплые гнёзда возле"),
        new("PC01-S18", "build warm nests beside rivers", "строят тёплые гнёзда возле рек"),
        new("PC01-S19", "warm", "тёплые"),
        new("PC01-S20", "warm nests", "тёплые гнёзда"),
        new("PC01-S21", "warm nests beside", "тёплые гнёзда возле"),
        new("PC01-S22", "warm nests beside rivers", "тёплые гнёзда возле рек"),
        new("PC01-S23", "nests", "гнёзда"),
        new("PC01-S24", "nests beside", "гнёзда возле"),
        new("PC01-S25", "nests beside rivers", "гнёзда возле рек"),
        new("PC01-S26", "beside", "возле"),
        new("PC01-S27", "beside rivers", "возле рек"),
        new("PC01-S28", "rivers", "рек"),
        new("PC01-S29", "Brave red", "Смелые красные")
    ];

    // The panel of the exam: both rows as a whole are absent in the lessons.
    private static readonly PanelRow[] Panel =
    [
        new("H-short", "Brave red birds", "Смелые красные птицы", "EXAM_POSITIVE_COMPOSITION"),
        new("H-long", "Brave red birds build warm nests beside rivers",
            "Смелые красные птицы строят тёплые гнёзда возле рек", "EXAM_CAP")
    ];

    // The order of the main panel assigned by the card.
    private static readonly (string RowId, string Arm, int Cap)[] MainOrder =
    [
        ("H-short", "A", CapA),
        ("H-short", "B", CapB),
        ("H-long", "B", CapB),
        ("H-long", "A", CapA)
    ];

    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions Stable = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions UnitJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The counters of the scientific budget: they are counted actually and not planned.
    private static int _trainBatches;
    private static int _trainedRows;
    private static int _consumerCalls;
    private static int _composerCalls;

    // The counter of the controls of the implementation: it is kept SEPARATELY from the scientific budget.
    private static int _plannerReferenceCalls;

    // The list of found problems: while it is empty, the experiment has the right to a zero code.
    private static readonly List<string> Problems = [];

    private static int Main(string[] args)
    {
        // The output in UTF-8 without a byte order mark so that the Russian text is readable.
        Console.OutputEncoding = new UTF8Encoding(false);

        // It is impossible to work without two arguments: the mode and the directory of the result.
        if (args.Length < 2)
        {
            Console.WriteLine("нужны два довода: режим (producer|child) и каталог результата");
            return 2;
        }

        // The mode of the process: the main producer or a reading descendant.
        var mode = args[0];
        // The directory of the result: it is created if it does not exist yet.
        var resultRoot = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(resultRoot);

        try
        {
            // The main process trains and measures; the descendant only reads.
            return mode switch
            {
                "producer" => RunProducer(resultRoot),
                "child" => RunChild(resultRoot),
                _ => Fail($"неизвестный режим: {mode}")
            };
        }
        catch (Exception ex)
        {
            // Any unexpected error is saved as evidence and not swallowed.
            var crash = Path.Combine(resultRoot, $"crash-{mode}.txt");
            File.WriteAllText(crash, ex.ToString().Replace("\r\n", "\n"), new UTF8Encoding(false));
            Console.WriteLine($"сбой режима {mode}: {ex.Message}");
            return 9;
        }
    }

    // Prints a problem and returns code nine.
    private static int Fail(string message)
    {
        Console.WriteLine(message);
        return 9;
    }

    // ── The main process: the cold, the training, the guards, the arms, the saving ─────────
    private static int RunProducer(string resultRoot)
    {
        // The identity of the assembly and of the process is recorded before any measurement.
        var identity = ReadIdentity("producer");

        // Exactly one product instance of the machine for the whole experiment.
        var machine = new TranslationMachine();

        // A snapshot of the state BEFORE training: it must differ from the snapshot AFTER.
        var before = Snapshot(machine);

        // ── The cold point: the memory is empty, both panels are read by both arms ──
        // Two calls of the ordinary product consumer.
        var coldConsumer = RunConsumerPanel(machine, Panel, "cold");
        // Four calls of the copied composer: two arms on two rows.
        var coldMaps = ReadLearnedMaps(ExportOrThrow(machine));
        var coldCompose = new List<ComposeResult>();
        foreach (var (rowId, arm, cap) in MainOrder)
            coldCompose.Add(Compose(Row(rowId), coldMaps, cap, $"cold-{arm}"));

        // ── Real training: ONE product batch of 29 lessons ──────────
        var batch = new TranslationLearningBatch(
            BatchId, TranslationMachine.DomainTag, Lessons.Select(BuildExample).ToList(), [SourceId]);
        _trainBatches += 1;
        var trainStopwatch = Stopwatch.StartNew();
        var trained = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
        trainStopwatch.Stop();
        // A failure of the training is a refusal of the experiment and not a reason to fill the dictionaries by hand.
        if (!trained.IsSuccess)
            return Fail($"настоящее обучение не состоялось: {trained.ErrorMessage}");
        _trainedRows = trained.Value!.RowsTrained;

        // A snapshot of the state AFTER training.
        var after = Snapshot(machine);
        // The checkpoint is saved only after an actual update.
        if (string.Equals(before.Sha256, after.Sha256, StringComparison.Ordinal))
            Problems.Add("состояние не изменилось обучением: отпечатки до и после совпали");

        // The learned maps are read from the exported state.
        var checkpoint = ExportOrThrow(machine);
        var maps = ReadLearnedMaps(checkpoint);

        // ── The guards on the actually learned state ─────────────────────────
        CheckGuards(maps, after);

        // ── The retention of what was learned and two rows of the exam by the ordinary consumer ───
        // Twenty-nine training rows as a control of the retention.
        var retentionRows = Lessons
            .Select(l => new PanelRow(l.ExampleId, l.Source, l.Target, "TRAIN_RETENTION"))
            .ToArray();
        var retention = RunConsumerPanel(machine, retentionRows, "after-train");
        // Two rows of the exam through the ordinary product consumer.
        var examConsumer = RunConsumerPanel(machine, Panel, "after-train");

        // ── The main comparison of the arms: the assigned order of the panel ───────────────
        var mainCompose = new List<ComposeResult>();
        foreach (var (rowId, arm, cap) in MainOrder)
            mainCompose.Add(Compose(Row(rowId), maps, cap, arm));

        // ── The switched-off factor: the code of arm B with the limit of arm A ────────────────
        var factorOff = new List<ComposeResult>();
        foreach (var rowId in new[] { "H-short", "H-long" })
            factorOff.Add(Compose(Row(rowId), maps, CapA, "factor-off"));
        // The switched-off factor must match arm A in all observations.
        foreach (var off in factorOff)
        {
            var armA = mainCompose.First(r => r.RowId == off.RowId && r.Arm == "A");
            var same = off.Succeeded == armA.Succeeded &&
                string.Equals(off.Translation, armA.Translation, StringComparison.Ordinal) &&
                string.Equals(off.RefusalKind, armA.RefusalKind, StringComparison.Ordinal) &&
                off.CoveredSourceTokens == armA.CoveredSourceTokens &&
                off.PhraseSpans == armA.PhraseSpans &&
                off.EnumeratedSegmentations == armA.EnumeratedSegmentations &&
                off.EnumerationCapHit == armA.EnumerationCapHit &&
                off.ChosenSpans.SequenceEqual(armA.ChosenSpans, StringComparer.Ordinal);
            if (!same)
                Problems.Add($"выключенный фактор не совпал с плечом A на строке {off.RowId}");
        }

        // ── Three checks of the sensitivity to the learned target ────────────────────
        // Each works on AN INDEPENDENT copy of the exported state, without training.
        var sensitivity = new List<object>();
        sensitivity.Add(RunSensitivity(checkpoint, "удалён оборот brave red", "brave red", null));
        sensitivity.Add(RunSensitivity(checkpoint, "подменена цель оборота birds build warm nests beside rivers",
            "birds build warm nests beside rivers", "ПОДМЕНА"));
        sensitivity.Add(RunSensitivity(checkpoint, "память оборотов очищена", null, null));

        // ── The reference panel of the live product planner ────────────────
        // This is a control of the implementation and not an arm of the experiment: it is counted separately.
        var plannerReference = Panel.Select(row => RunPlannerReference(row, maps)).ToList();

        // ── The limit of degeneration: it is counted without a single call of the model ───────
        var composerBefore = _composerCalls;
        var consumerBefore = _consumerCalls;
        var ceiling = ConstantAnswerCeiling();
        // The difference of the counters proves that the limit is counted without reading the model.
        var ceilingUsedNoModelCalls = composerBefore == _composerCalls && consumerBefore == _consumerCalls;
        if (!ceilingUsedNoModelCalls)
            Problems.Add("предел вырождения посчитан с обращением к модели");

        // ── Saving the state and the kit for an independent reading ──────────
        var checkpointPath = Path.Combine(resultRoot, "checkpoint.json");
        var saved = machine.SaveCheckpointAsync(checkpointPath).GetAwaiter().GetResult();
        if (!saved.IsSuccess)
            return Fail($"сохранение состояния не состоялось: {saved.ErrorMessage}");

        // The order of the phrases is saved WITHOUT the targets: the restoration must not
        // receive the right answers from this file.
        var phraseOrderPath = Path.Combine(resultRoot, "phrase-order.json");
        WriteJson(phraseOrderPath, new
        {
            примечание = "порядок чтения оборотов из сохранённого состояния; целей здесь нет намеренно",
            порядок = maps.Phrases.Select((p, i) => new { позиция = i, ключ = p.Key, номер_урока = p.Ordinal }).ToArray()
        });

        // The kit of the check: the fingerprints and the sizes of the saved files.
        var bundlePath = Path.Combine(resultRoot, "bundle.json");
        WriteJson(bundlePath, new
        {
            требование = RequirementId,
            строка_очереди = QueueRow,
            узел = NodeId,
            состояние = FileFacts(checkpointPath),
            порядок_оборотов = FileFacts(phraseOrderPath),
            ожидаемые_ключи_оборотов = maps.Phrases.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray(),
            ожидаемое_число_оборотов = maps.Phrases.Count,
            ожидаемое_число_записей_соседей = after.KnnEntryCount,
            тема = Topic,
            направление = Direction.ToString(),
            язык_источника = SourceLang,
            язык_цели = TargetLang
        });

        // ── All evidence of the main process ──────────────────────────────
        WriteJson(Path.Combine(resultRoot, "identity-producer.json"), identity);
        WriteJson(Path.Combine(resultRoot, "state-before.json"), before);
        WriteJson(Path.Combine(resultRoot, "state-after.json"), after);
        WriteJson(Path.Combine(resultRoot, "cold-consumer.json"), coldConsumer);
        WriteJson(Path.Combine(resultRoot, "cold-compose.json"), coldCompose);
        WriteJson(Path.Combine(resultRoot, "train-result.json"), new
        {
            партий = _trainBatches,
            обучено_строк = _trainedRows,
            идентификатор_партии = trained.Value!.BatchId,
            точность_до = trained.Value!.AccuracyBefore,
            точность_после = trained.Value!.AccuracyAfter,
            миллисекунд_настенных = trainStopwatch.ElapsedMilliseconds
        });
        WriteJson(Path.Combine(resultRoot, "retention.json"), retention);
        WriteJson(Path.Combine(resultRoot, "exam-consumer.json"), examConsumer);
        WriteJson(Path.Combine(resultRoot, "main-compose.json"), mainCompose);
        WriteJson(Path.Combine(resultRoot, "factor-off.json"), factorOff);
        WriteJson(Path.Combine(resultRoot, "sensitivity.json"), sensitivity);
        WriteJson(Path.Combine(resultRoot, "planner-reference.json"), plannerReference);

        // The score of the arms: how many rows of the panel every arm solved exactly.
        var scoreA = mainCompose.Count(r => r.Arm == "A" && r.ExactCorrect == true);
        var scoreB = mainCompose.Count(r => r.Arm == "B" && r.ExactCorrect == true);

        // A hit of the memory against a generalization: three numbers, as lesson 3 requires.
        var exactLessonRows = retention.Count(r => r.ExactCorrect);
        var acquiredWithoutLesson = examConsumer.Count(r => r.ExactCorrect);
        var correctInEveryArmIncludingUntrained = Panel.Count(row =>
            coldCompose.Any(c => c.RowId == row.RowId && c.ExactCorrect == true) &&
            mainCompose.Where(c => c.RowId == row.RowId).All(c => c.ExactCorrect == true));
        // A strict meaningful variant: right both in the original and in the repaired arm.
        var correctInBothTrainedArms = Panel.Count(row =>
            mainCompose.Any(c => c.RowId == row.RowId && c.Arm == "A" && c.ExactCorrect == true) &&
            mainCompose.Any(c => c.RowId == row.RowId && c.Arm == "B" && c.ExactCorrect == true));

        // The ranges of the confidence of the ordinary consumer for right and wrong answers.
        var confidenceCorrect = retention.Concat(examConsumer).Where(a => a.ExactCorrect).Select(a => a.Confidence).ToArray();
        var confidenceWrong = retention.Concat(examConsumer).Where(a => !a.ExactCorrect).Select(a => a.Confidence).ToArray();

        WriteJson(Path.Combine(resultRoot, "metrics.json"), new
        {
            требование = RequirementId,
            строка_очереди = QueueRow,
            плечо_A_предел = CapA,
            плечо_B_предел = CapB,
            счёт_плеча_A = $"{scoreA} из {Panel.Length}",
            счёт_плеча_B = $"{scoreB} из {Panel.Length}",
            предел_вырождения = new
            {
                лучший_постоянный_ответ = ceiling.Answer,
                точных_попаданий = $"{ceiling.Exact} из {Panel.Length}",
                посчитан_без_обращений_к_модели = ceilingUsedNoModelCalls
            },
            попадание_в_память_против_обобщения = new
            {
                строк_с_точным_уроком_верно = $"{exactLessonRows} из {Lessons.Length}",
                строк_без_урока_приобретённых_обучением = $"{acquiredWithoutLesson} из {Panel.Length}",
                строк_верных_во_всех_плечах_включая_необученное = correctInEveryArmIncludingUntrained,
                замечание_о_третьем_числе =
                    "третье число ноль по построению: необученное плечо имеет пустую память и не может ответить верно",
                строгий_вариант_верно_в_обоих_обученных_плечах = correctInBothTrainedArms,
                строгий_вариант_смысл =
                    "строки, верные и в исходном плече A, и в починенном плече B, фактору не приписываются"
            },
            уверенность = new
            {
                верные_ответы_диапазон = confidenceCorrect.Length == 0
                    ? "нет наблюдений"
                    : $"{confidenceCorrect.Min().ToString("F4", CultureInfo.InvariantCulture)} … {confidenceCorrect.Max().ToString("F4", CultureInfo.InvariantCulture)}",
                неверные_ответы_диапазон = confidenceWrong.Length == 0
                    ? "нет наблюдений"
                    : $"{confidenceWrong.Min().ToString("F4", CultureInfo.InvariantCulture)} … {confidenceWrong.Max().ToString("F4", CultureInfo.InvariantCulture)}",
                разделяет_ли_верные_и_неверные = confidenceCorrect.Length == 0 || confidenceWrong.Length == 0
                    ? "нечего разделять: одна из групп пуста"
                    : (confidenceCorrect.Min() > confidenceWrong.Max() ? "да, разделяет" : "нет, диапазоны пересекаются")
            },
            научный_бюджет = new
            {
                партий_обучения = _trainBatches,
                уроков = _trainedRows,
                обращений_к_обычному_потребителю = _consumerCalls,
                обращений_к_скопированному_сборщику = _composerCalls
            },
            контроли_реализации_отдельно = new
            {
                обращений_к_живому_планировщику = _plannerReferenceCalls
            }
        });

        // The guard of the budget: the actual numbers are compared with those assigned by the card.
        // The main process makes 2 cold + 31 after training = 33 calls
        // of the consumer and 4 + 4 + 2 + 3 = 13 calls of the composer. The rest is
        // with the descendant process.
        if (_trainedRows != Lessons.Length)
            Problems.Add($"обучено {_trainedRows} строк вместо {Lessons.Length}");
        if (_trainBatches != 1)
            Problems.Add($"партий обучения {_trainBatches} вместо одной");
        if (_consumerCalls != 33)
            Problems.Add($"обращений к потребителю {_consumerCalls} вместо 33 в основном процессе");
        if (_composerCalls != 13)
            Problems.Add($"обращений к сборщику {_composerCalls} вместо 13 в основном процессе");

        // The list of problems is always saved, even when it is empty.
        WriteJson(Path.Combine(resultRoot, "problems-producer.json"), Problems);

        // A human summary into the output stream so that the journal is readable without JSON.
        Console.WriteLine($"обучение: партий {_trainBatches}, строк {_trainedRows}");
        Console.WriteLine($"оборотов в памяти: {maps.Phrases.Count}");
        Console.WriteLine($"плечо A (предел {CapA}): {scoreA} из {Panel.Length}");
        Console.WriteLine($"плечо B (предел {CapB}): {scoreB} из {Panel.Length}");
        foreach (var r in mainCompose)
            Console.WriteLine($"  {r.RowId} плечо {r.Arm}: разбиений {r.EnumeratedSegmentations}, предел достигнут {r.EnumerationCapHit}, покрыто {r.CoveredSourceTokens} из {r.SourceTokenCount}, отрезков {r.PhraseSpans}, верно {r.ExactCorrect}, отказ «{r.RefusalKind}», текст «{r.Translation}»");
        Console.WriteLine($"проблем: {Problems.Count}");

        // A zero code only with an empty list of problems.
        return Problems.Count == 0 ? 0 : 9;
    }

    // ── The descendant process: only the reading of the saved state, without training ──
    private static int RunChild(string resultRoot)
    {
        // The identity of a separate process: another process number, another start time.
        var identity = ReadIdentity("child");

        // The state is read from the disk by the standard product way.
        var checkpointPath = Path.Combine(resultRoot, "checkpoint.json");
        var loaded = TranslationMachine.LoadCheckpointAsync(checkpointPath).GetAwaiter().GetResult();
        if (!loaded.IsSuccess)
            return Fail($"свежая загрузка не состоялась: {loaded.ErrorMessage}");
        var machine = loaded.Value!.Machine;

        // A snapshot of the loaded state and the learned maps from it.
        var loadedState = Snapshot(machine);
        var maps = ReadLearnedMaps(ExportOrThrow(machine));

        // The kit of the main process is read as an expectation and not as an answer.
        var bundle = JsonDocument.Parse(File.ReadAllText(Path.Combine(resultRoot, "bundle.json")));
        var expectedKeys = bundle.RootElement.GetProperty("ожидаемые_ключи_оборотов")
            .EnumerateArray().Select(e => e.GetString() ?? string.Empty).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var expectedPhraseCount = bundle.RootElement.GetProperty("ожидаемое_число_оборотов").GetInt32();
        var expectedKnn = bundle.RootElement.GetProperty("ожидаемое_число_записей_соседей").GetInt32();
        var expectedTopic = bundle.RootElement.GetProperty("тема").GetString();

        // A comparison of exactly the sets of keys and not "the target is present in the JSON".
        var actualKeys = maps.Phrases.Select(p => p.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        if (!expectedKeys.SequenceEqual(actualKeys, StringComparer.Ordinal))
            Problems.Add("множество ключей оборотов после свежей загрузки не совпало с ожидаемым");
        if (maps.Phrases.Count != expectedPhraseCount)
            Problems.Add($"оборотов после загрузки {maps.Phrases.Count} вместо {expectedPhraseCount}");
        if (loadedState.KnnEntryCount != expectedKnn)
            Problems.Add($"записей соседей после загрузки {loadedState.KnnEntryCount} вместо {expectedKnn}");

        // The targets are taken FROM the loaded state and are compared with the training table
        // only as a check of the retention; no reverse substitution happens.
        foreach (var lesson in Lessons)
        {
            var key = NormalizeMapKey(lesson.Source);
            var entry = maps.Phrases.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));
            if (entry is null)
                Problems.Add($"после загрузки нет оборота «{key}»");
            else if (!string.Equals(entry.Target, lesson.Target, StringComparison.Ordinal))
                Problems.Add($"после загрузки цель оборота «{key}» равна «{entry.Target}» вместо «{lesson.Target}»");
        }

        // The topic and the direction are compared separately from the keys.
        if (!string.Equals(expectedTopic, Topic, StringComparison.Ordinal))
            Problems.Add($"тема в комплекте «{expectedTopic}» вместо «{Topic}»");
        if (maps.TopicSource.Keys.Any(k => !k.StartsWith($"{Topic}|", StringComparison.Ordinal)))
            Problems.Add("в точной памяти после загрузки есть адрес с чужой темой");

        // Thirty-one calls of the ordinary consumer: 29 lessons and 2 exams.
        var retentionRows = Lessons
            .Select(l => new PanelRow(l.ExampleId, l.Source, l.Target, "TRAIN_RETENTION"))
            .ToArray();
        var retention = RunConsumerPanel(machine, retentionRows, "child");
        var examConsumer = RunConsumerPanel(machine, Panel, "child");

        // Four calls of the composer: two arms on two rows.
        var compose = new List<ComposeResult>();
        foreach (var (rowId, arm, cap) in MainOrder)
            compose.Add(Compose(Row(rowId), maps, cap, $"child-{arm}"));

        // There is no training in this process by construction: zero batches.
        if (_trainBatches != 0)
            Problems.Add("процесс-потомок обучал состояние, а это запрещено");
        if (_consumerCalls != 31)
            Problems.Add($"обращений к потребителю у потомка {_consumerCalls} вместо 31");
        if (_composerCalls != 4)
            Problems.Add($"обращений к сборщику у потомка {_composerCalls} вместо 4");

        WriteJson(Path.Combine(resultRoot, "identity-child.json"), identity);
        WriteJson(Path.Combine(resultRoot, "child-state.json"), loadedState);
        WriteJson(Path.Combine(resultRoot, "child-retention.json"), retention);
        WriteJson(Path.Combine(resultRoot, "child-exam-consumer.json"), examConsumer);
        WriteJson(Path.Combine(resultRoot, "child-compose.json"), compose);
        WriteJson(Path.Combine(resultRoot, "child-budget.json"), new
        {
            партий_обучения = _trainBatches,
            обращений_к_потребителю = _consumerCalls,
            обращений_к_сборщику = _composerCalls,
            номер_процесса = identity.ProcessId,
            старт_процесса = identity.ProcessStartUtc
        });
        WriteJson(Path.Combine(resultRoot, "problems-child.json"), Problems);

        Console.WriteLine($"свежая загрузка в отдельном процессе {identity.ProcessId}: оборотов {maps.Phrases.Count}, записей соседей {loadedState.KnnEntryCount}");
        foreach (var r in compose)
            Console.WriteLine($"  потомок {r.RowId} плечо {r.Arm}: разбиений {r.EnumeratedSegmentations}, предел достигнут {r.EnumerationCapHit}, верно {r.ExactCorrect}, текст «{r.Translation}»");
        Console.WriteLine($"проблем у потомка: {Problems.Count}");

        return Problems.Count == 0 ? 0 : 9;
    }

    // ── The guards on the actually learned state ─────────────────────────────
    private static void CheckGuards(LearnedMaps maps, StateView state)
    {
        // Exactly 29 unique normalized keys of phrases.
        if (maps.Phrases.Count != Lessons.Length)
            Problems.Add($"оборотов в памяти {maps.Phrases.Count} вместо {Lessons.Length}");
        // One address is one target, without doubles.
        var duplicateKeys = maps.Phrases.GroupBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        if (duplicateKeys.Length > 0)
            Problems.Add($"у оборотов есть повторяющиеся адреса: {string.Join(", ", duplicateKeys)}");
        // The keys and the targets equal the training data actually accepted.
        foreach (var lesson in Lessons)
        {
            var key = NormalizeMapKey(lesson.Source);
            var entry = maps.Phrases.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));
            if (entry is null)
                Problems.Add($"урок «{lesson.Source}» не попал в память оборотов");
            else if (!string.Equals(entry.Target, lesson.Target, StringComparison.Ordinal))
                Problems.Add($"цель оборота «{key}» равна «{entry.Target}» вместо «{lesson.Target}»");
        }

        // The long row has exactly eight words, the short one exactly three.
        var longTokens = NormalizedTokens(Row("H-long").Source);
        var shortTokens = NormalizedTokens(Row("H-short").Source);
        if (longTokens.Length != 8)
            Problems.Add($"у длинной строки {longTokens.Length} слов вместо восьми");
        if (shortTokens.Length != 3)
            Problems.Add($"у короткой строки {shortTokens.Length} слов вместо трёх");

        // The dictionaries of separate words are empty: otherwise the fallback path by words would add
        // a coverage that does not belong to the factor of the experiment.
        if (maps.WordMap.Count != 0)
            Problems.Add($"словарь слов не пуст: записей {maps.WordMap.Count}");
        if (maps.SurfaceWordMap.Count != 0)
            Problems.Add($"поверхностный словарь слов не пуст: записей {maps.SurfaceWordMap.Count}");

        // There must NOT be a single row of the exam in the exact memory.
        foreach (var row in Panel)
        {
            var address = $"{Topic}|{row.Source}";
            if (maps.TopicSource.Keys.Any(k => string.Equals(k, address, StringComparison.OrdinalIgnoreCase)))
                Problems.Add($"строка экзамена «{row.RowId}» попала в точную память");
            var exactKey = NormalizeMapKey(row.Source);
            if (maps.Phrases.Any(p => string.Equals(p.Key, exactKey, StringComparison.OrdinalIgnoreCase)))
                Problems.Add($"для строки экзамена «{row.RowId}» есть готовый оборот целиком");
        }
        // There must be no separate phrase "brave" without "red".
        if (maps.Phrases.Any(p => string.Equals(p.Key, "brave", StringComparison.OrdinalIgnoreCase)))
            Problems.Add("в памяти есть отдельный оборот «brave»");

        // Twenty-nine training sources must be in the exact memory.
        var missingExact = Lessons.Count(l =>
            !maps.TopicSource.Keys.Any(k => string.Equals(k, $"{Topic}|{l.Source}", StringComparison.OrdinalIgnoreCase)));
        if (missingExact != 0)
            Problems.Add($"в точной памяти не хватает {missingExact} учебных источников");

        // The records of the memory of neighbours: three records per lesson is an upper estimate,
        // the actual number is observed and compared with it without tailoring.
        if (state.KnnEntryCount > Lessons.Length * 3)
            Problems.Add($"записей соседей {state.KnnEntryCount} больше верхней оценки {Lessons.Length * 3}");
    }

    // ── The check of sensitivity on an independent copy of the state ──────────────
    private static object RunSensitivity(
        TranslationMachineCheckpoint source,
        string label,
        string? keyToChange,
        string? replacementTarget)
    {
        // The original list of phrases is taken from the exported state.
        var executor = source.Executors.First(e => e.Direction == Direction);
        // The new list is built as AN INDEPENDENT copy: the live memory does not change.
        List<ExecutorStringMapEntryCheckpoint> changed;
        if (keyToChange is null)
            // The third check: the phrase memory is cleared completely.
            changed = [];
        else if (replacementTarget is null)
            // The first check: exactly one named phrase is deleted.
            changed = executor.PhraseMap
                .Where(e => !string.Equals(e.Key, keyToChange, StringComparison.OrdinalIgnoreCase)).ToList();
        else
            // The second check: the target of exactly one phrase is replaced.
            changed = executor.PhraseMap
                .Select(e => string.Equals(e.Key, keyToChange, StringComparison.OrdinalIgnoreCase)
                    ? new ExecutorStringMapEntryCheckpoint(e.Key, replacementTarget)
                    : e)
                .ToList();

        // A copy of the state with a changed phrase memory and without any training.
        var copy = source with
        {
            Executors = source.Executors
                .Select(e => e.Direction == Direction ? e with { PhraseMap = changed } : e)
                .ToList()
        };

        // Arm B on the long row once each, as assigned by the card.
        var row = Row("H-long");
        var result = Compose(row, ReadLearnedMaps(copy), CapB, "sensitivity");

        return new
        {
            изменение = label,
            оборотов_в_копии = changed.Count,
            строка = row.RowId,
            предел = CapB,
            собрано = result.Succeeded,
            текст = result.Translation,
            отказ = result.RefusalKind,
            покрыто_слов = result.CoveredSourceTokens,
            отрезков = result.PhraseSpans,
            выбранные_адреса = result.ChosenKeys,
            совпало_с_эталоном = result.ExactCorrect,
            эталон_недостижим_ожидаемо = keyToChange is null || replacementTarget is null
        };
    }

    // ── The reference panel of the live product planner ────────────────────
    private static PlannerReference RunPlannerReference(PanelRow row, LearnedMaps maps)
    {
        // This call is a control of the implementation; it is counted by a separate counter.
        _plannerReferenceCalls += 1;

        // The words of the row are normalized by the same product rule.
        var sourceTokens = NormalizedTokens(row.Source);
        // The learned phrases are passed to the planner in its own form.
        var edges = maps.Phrases
            .Select(p => new TranslationPhraseEdge(p.Key, p.SourceTokens, p.Target))
            .ToArray();
        // The live product planner chooses the split as a whole.
        var plan = TranslationPhraseCompositionPlanner.Plan(sourceTokens, edges);
        // The composed text is glued by the same rule as in the product.
        var composed = NormalizeComposedTranslation(string.Join(" ", plan.Parts));

        // The scope of the planner: the direction, the length of the row and the absence of a dictionary of words.
        var scopeAdmitted = Direction == TranslationDirection.EN_RU &&
            sourceTokens.Length <= TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens &&
            maps.WordMap.Count == 0 && maps.SurfaceWordMap.Count == 0;

        return new PlannerReference(
            row.RowId,
            sourceTokens.Length,
            plan.CoveredSourceTokens,
            plan.PhraseSpanCount,
            plan.ChosenSourceKeys,
            composed,
            string.Equals(composed.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase),
            TranslationPhraseCompositionPlanner.AlgorithmIdentity,
            TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens,
            scopeAdmitted);
    }

    // ── The copied phrase composer: ONE function, the limit is an argument ─────────────
    //
    // The source of the copy: ExecutorUnit.TryComposeFromPhraseMappings and the prototype
    // of the enumeration of node P5401. There is exactly one difference of the arms, the value of the argument cap.
    private static ComposeResult Compose(PanelRow row, LearnedMaps maps, int cap, string arm)
    {
        // Every call of the composer gets into the scientific counter.
        _composerCalls += 1;

        // The parse of a row by the product parser of words.
        var tokens = new TranslationSemanticTokenizer().Tokenize(row.Source, SourceLang);
        // The normalized words of the row in the same order.
        var sourceTokens = tokens.Tokens
            .Select(token => NormalizeMapKey(token.Word))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToArray();

        // An empty memory or an empty row is an honest refusal and not an invented answer.
        if (maps.Phrases.Count == 0 || tokens.Tokens.Count == 0 || sourceTokens.Length == 0)
            return new ComposeResult(row.RowId, arm, cap, false, string.Empty, sourceTokens.Length,
                0, 0.0, 0, 0, 0, [], [], [], 0, false, false, "память оборотов или строка пусты", false);

        // At a length greater than the assigned one the copy returns to the greedy behaviour.
        var fellBackToGreedy = sourceTokens.Length > MaxContentTokensForEnumeration;

        // The enumeration of finished splits with the assigned limit.
        var segmentations = EnumerateSegmentations(sourceTokens, maps.Phrases, cap, out var capHit);
        var enumerated = segmentations.Count;

        // The choice of the best split: more covered words, then fewer segments,
        // then the smallest ordinal numbers in the order of appearance in the row.
        ComposePlan? best = null;
        (int Covered, int Spans, string OrdinalKey) bestKey = (-1, int.MaxValue, string.Empty);
        foreach (var segmentation in segmentations)
        {
            var plan = BuildPlanFromSegmentation(sourceTokens, tokens, maps, segmentation);
            var key = (
                Covered: plan.MatchedTokens,
                Spans: plan.PhraseSpans,
                OrdinalKey: string.Join(",", plan.OrdinalKey.Select(o => o.ToString("D4", CultureInfo.InvariantCulture))));
            var better = key.Covered > bestKey.Covered ||
                (key.Covered == bestKey.Covered && key.Spans < bestKey.Spans) ||
                (key.Covered == bestKey.Covered && key.Spans == bestKey.Spans &&
                 string.CompareOrdinal(key.OrdinalKey, bestKey.OrdinalKey) < 0);
            if (best is null || better)
            {
                best = plan;
                bestKey = key;
            }
        }
        var chosen = best ?? new ComposePlan([], 0, 0, 0, 0, [], [], []);

        // Further on come verbatim the product admission rules.
        var coverage = chosen.MatchedTokens / (double)sourceTokens.Length;
        var repeatedPhraseCoverage = chosen.PhraseSpans >= 2 &&
            chosen.PhraseTokens / (double)sourceTokens.Length >= 0.50;

        string refusal;
        if (chosen.PhraseSpans == 0)
            refusal = "ни один выученный оборот не подошёл";
        else if (!repeatedPhraseCoverage && coverage < 0.85)
            refusal = "покрытие исходных слов ниже порога";
        else if (chosen.Parts.Count == 0)
            refusal = "собирать нечего";
        else
            refusal = string.Empty;

        // A refusal is kept as a refusal: the right answer is not substituted.
        if (refusal.Length > 0)
            return new ComposeResult(row.RowId, arm, cap, false, string.Empty, sourceTokens.Length,
                chosen.MatchedTokens, coverage, chosen.PhraseSpans, chosen.PhraseTokens, chosen.WordFallbackTokens,
                chosen.SpanLabels, chosen.ChosenKeys, chosen.OrdinalKey, enumerated, capHit, fellBackToGreedy, refusal, false);

        // The gluing of the chosen pieces by the product rule.
        var translation = NormalizeComposedTranslation(string.Join(" ", chosen.Parts));
        // The check of the composition of the target for the direction English → Russian.
        if (!IsPhraseMapTargetCompatibleForDirection(tokens, translation))
            return new ComposeResult(row.RowId, arm, cap, false, string.Empty, sourceTokens.Length,
                chosen.MatchedTokens, coverage, chosen.PhraseSpans, chosen.PhraseTokens, chosen.WordFallbackTokens,
                chosen.SpanLabels, chosen.ChosenKeys, chosen.OrdinalKey, enumerated, capHit, fellBackToGreedy,
                "состав цели не подходит направлению", false);

        // An empty composed text is a refusal too.
        if (string.IsNullOrWhiteSpace(translation))
            return new ComposeResult(row.RowId, arm, cap, false, string.Empty, sourceTokens.Length,
                chosen.MatchedTokens, coverage, chosen.PhraseSpans, chosen.PhraseTokens, chosen.WordFallbackTokens,
                chosen.SpanLabels, chosen.ChosenKeys, chosen.OrdinalKey, enumerated, capHit, fellBackToGreedy,
                "собранный текст пуст", false);

        // The comparison with the reference happens AFTER the actual text is received.
        var correct = string.Equals(translation.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);

        return new ComposeResult(row.RowId, arm, cap, true, translation, sourceTokens.Length,
            chosen.MatchedTokens, coverage, chosen.PhraseSpans, chosen.PhraseTokens, chosen.WordFallbackTokens,
            chosen.SpanLabels, chosen.ChosenKeys, chosen.OrdinalKey, enumerated, capHit, fellBackToGreedy,
            "сборка состоялась", correct);
    }

    // The plan of the composition: what is taken, how much is covered, what the translation is glued of.
    private sealed record ComposePlan(
        List<string> Parts,
        int MatchedTokens,
        int PhraseSpans,
        int PhraseTokens,
        int WordFallbackTokens,
        List<string> SpanLabels,
        List<string> ChosenKeys,
        List<int> OrdinalKey);

    // All non-intersecting sets of segments of learned phrases up to the assigned limit.
    private static List<List<(int Start, PhraseEntry Phrase)>> EnumerateSegmentations(
        string[] sourceTokens,
        IReadOnlyList<PhraseEntry> phrases,
        int cap,
        out bool capHit)
    {
        // The gathered finished splits.
        var results = new List<List<(int Start, PhraseEntry Phrase)>>();
        // The current partial set of segments.
        var current = new List<(int Start, PhraseEntry Phrase)>();
        // The mark that the limit of the enumeration is reached.
        var hit = false;

        void Walk(int i)
        {
            // After the limit is reached the traversal stops.
            if (hit) return;
            // The end of the row: a finished split is received.
            if (i >= sourceTokens.Length)
            {
                // The limit is checked BEFORE the addition, so the number is not exceeded.
                if (results.Count >= cap) { hit = true; return; }
                results.Add([.. current]);
                return;
            }

            // A position can stay uncovered by a segment: this branch goes FIRST.
            Walk(i + 1);
            if (hit) return;

            // Then the phrases that fit exactly from this position are tried.
            foreach (var phrase in phrases)
            {
                if (!MatchesAt(sourceTokens, i, phrase.SourceTokens)) continue;
                current.Add((i, phrase));
                Walk(i + phrase.SourceTokens.Length);
                current.RemoveAt(current.Count - 1);
                if (hit) return;
            }
        }

        Walk(0);
        capHit = hit;
        return results;
    }

    // The composition of the translation by the chosen split.
    private static ComposePlan BuildPlanFromSegmentation(
        string[] sourceTokens,
        SemanticTokenSequence tokens,
        LearnedMaps maps,
        List<(int Start, PhraseEntry Phrase)> segmentation)
    {
        // The segments by the initial position for a quick reading.
        var byStart = segmentation.ToDictionary(s => s.Start, s => s.Phrase);

        var parts = new List<string>();
        var spanLabels = new List<string>();
        var chosenKeys = new List<string>();
        var ordinalKey = new List<int>();
        var matchedTokens = 0;
        var phraseSpans = 0;
        var phraseTokens = 0;
        var wordFallbackTokens = 0;

        var i = 0;
        while (i < sourceTokens.Length)
        {
            // A position begins a chosen segment of a phrase.
            if (byStart.TryGetValue(i, out var phrase))
            {
                parts.Add(phrase.Target);
                spanLabels.Add($"[{i}..{i + phrase.SourceTokens.Length - 1}] {phrase.Key} -> {phrase.Target}");
                chosenKeys.Add(phrase.Key);
                ordinalKey.Add(phrase.Ordinal);
                matchedTokens += phrase.SourceTokens.Length;
                phraseSpans++;
                phraseTokens += phrase.SourceTokens.Length;
                i += phrase.SourceTokens.Length;
                continue;
            }

            // An uncovered position goes through the fallback path by words.
            var token = tokens.Tokens[Math.Min(i, tokens.Tokens.Count - 1)];
            if (TryGetAcceptedWordMapping(token, maps, out var mapped))
            {
                parts.Add(mapped);
                matchedTokens++;
                wordFallbackTokens++;
                spanLabels.Add($"[{i}] слово {token.Word} -> {mapped}");
            }

            i++;
        }

        return new ComposePlan(parts, matchedTokens, phraseSpans, phraseTokens, wordFallbackTokens,
            spanLabels, chosenKeys, ordinalKey);
    }

    // ── The ordinary product consumer ──────────────────────────────────────
    private static IReadOnlyList<ConsumerAnswer> RunConsumerPanel(
        TranslationMachine machine,
        IReadOnlyList<PanelRow> rows,
        string stage)
    {
        // The consumer is raised by the standard product way.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException($"стадия {stage}: обычный потребитель недоступен: {orchestratorResult.ErrorMessage}");
        var orchestrator = orchestratorResult.Value!;

        var answers = new List<ConsumerAnswer>(rows.Count);
        foreach (var row in rows)
        {
            // The request is built the same way as an ordinary caller builds it.
            var request = new LogicalOrchestratorRequest(
                RunId: $"{NodeId}-{stage}-{row.RowId}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: row.Source,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = SourceLang,
                    ["target_language"] = TargetLang,
                    ["topic_domain"] = Topic
                });

            // Every call gets into the scientific counter of ordinary readings.
            _consumerCalls += 1;
            var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
            if (!run.IsSuccess)
                throw new InvalidOperationException($"стадия {stage}, строка {row.RowId}: {run.ErrorMessage}");

            var value = run.Value!;
            // The actual text of the answer without any substitution of the reference.
            var text = value.FinalHumanResult ?? string.Empty;
            var flowMetrics = value.FlowResult?.Metrics ?? new Dictionary<string, string>(StringComparer.Ordinal);
            var adapterId = flowMetrics.TryGetValue("adapter_id", out var ad) ? ad : "не сообщено";
            var confidence = flowMetrics.TryGetValue("confidence", out var cf) &&
                double.TryParse(cf, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 0.0;

            // The correctness is computed by a comparison of the actual text with the reference.
            var exactCorrect = string.Equals(text.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);
            var accepted = string.Equals(value.OverallVerdict, "TRANSLATED", StringComparison.Ordinal);
            var outcome = exactCorrect
                ? "верно"
                : accepted ? "ложное принятие" : "честный отказ";

            answers.Add(new ConsumerAnswer(
                row.RowId, row.Source, row.Kind, row.Gold,
                text, adapterId, value.OverallVerdict, confidence, exactCorrect, outcome));
        }

        return answers;
    }

    // ── Building one product training record ──────────────────────────
    private static TranslationLearningExample BuildExample(LessonPair pair)
    {
        // The signature is taken from the real product parser.
        var signature = new TranslationSemanticTokenizer().Tokenize(pair.Source, SourceLang).Signature;
        // The phrase correspondence is set by the card verbatim for every lesson.
        var phraseMappings = new[] { new ExecutorPhraseMapping(pair.Source, pair.Target) };
        return new TranslationLearningExample(
            ExampleId: pair.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(pair.Source, SourceLang, Topic), UnitJson),
            // The dictionary of separate words is deliberately empty: the factor of the experiment is only phrases.
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(pair.Target, 0.95, null, phraseMappings), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // ── The reading of the learned maps from the product snapshot of the state ─────────
    private static LearnedMaps ReadLearnedMaps(TranslationMachineCheckpoint checkpoint)
    {
        // The unit of the needed direction.
        var executor = checkpoint.Executors.First(e => e.Direction == Direction);

        // The ordinal numbers are assigned by the order of the lessons of the card.
        var lessonOrder = Lessons
            .Select((lesson, index) => (Key: NormalizeMapKey(lesson.Source), Ordinal: index + 1))
            .ToDictionary(x => x.Key, x => x.Ordinal, StringComparer.OrdinalIgnoreCase);

        // Unknown addresses receive numbers after the last lesson.
        var next = Lessons.Length + 1;
        var phrases = new List<PhraseEntry>();
        // The order of reading is THE ONE in which the phrases lie in the saved state.
        foreach (var entry in executor.PhraseMap)
        {
            var ordinal = lessonOrder.TryGetValue(entry.Key, out var known) ? known : next++;
            phrases.Add(new PhraseEntry(
                ordinal,
                entry.Key,
                entry.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                entry.Value));
        }

        return new LearnedMaps(
            phrases,
            // The exact memory is addressed by the pair "topic and source". An empty list
            // is admissible: the experiment must not fail because of the absence of a section.
            (executor.TopicSourceMap ?? []).ToDictionary(e => $"{e.TopicDomain}|{e.Source}", e => e.Target, StringComparer.OrdinalIgnoreCase),
            // The old memory by the source alone is kept for an observation.
            executor.ExactSourceMap.ToDictionary(e => e.Key, e => e.Value, StringComparer.OrdinalIgnoreCase),
            executor.WordMap.ToDictionary(e => $"{e.Lemma}|{e.Concept}", e => e.Target, StringComparer.OrdinalIgnoreCase),
            executor.SurfaceWordMap.ToDictionary(e => e.Key, e => e.Value, StringComparer.OrdinalIgnoreCase));
    }

    // A snapshot of the learned state with a stable fingerprint.
    private static StateView Snapshot(TranslationMachine machine)
    {
        var c = ExportOrThrow(machine);
        var executor = c.Executors.FirstOrDefault(e => e.Direction == Direction);

        return new StateView(
            Sha256: Sha256(StableState(c)),
            Version: c.Version,
            HasStructuredTraining: c.HasStructuredTraining,
            KnnEntryCount: c.KnnStore.Entries.Count,
            KnnEntries: c.KnnStore.Entries.Select(e => $"{e.Signature} :: {e.Source} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            PhraseMapInStoredOrder: executor?.PhraseMap.Select(e => $"{e.Key} -> {e.Value}").ToArray() ?? [],
            TopicSourceMap: (executor?.TopicSourceMap ?? []).Select(e => $"{e.TopicDomain}|{e.Source} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            LegacyExactSourceMap: executor?.ExactSourceMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            WordMap: executor?.WordMap.Select(e => $"{e.Lemma}/{e.Concept} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            SurfaceWordMap: executor?.SurfaceWordMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            TrainingHistory: c.TrainingHistory.Select(h => $"{h.BatchId}: строк {h.RowsTrained}, точность {h.AccuracyBefore.ToString("F4", CultureInfo.InvariantCulture)} -> {h.AccuracyAfter.ToString("F4", CultureInfo.InvariantCulture)}").ToArray(),
            StructuredTrainingIdentities: (c.StructuredTrainingIdentities ?? [])
                .Select(i => $"{i.ExampleId} | {i.UnitId} | {i.BatchId} | {i.SourceId}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray());
    }

    // The export of the state or an honest refusal.
    private static TranslationMachineCheckpoint ExportOrThrow(TranslationMachine machine)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess)
            throw new InvalidOperationException($"состояние недоступно: {exported.ErrorMessage}");
        return exported.Value!;
    }

    // The limit of a constant answer: the best result of the strategy "always one and the same thing".
    private static (int Exact, string Answer) ConstantAnswerCeiling()
    {
        // The candidates are taken ONLY from the reference answers of the panel plus an empty string.
        var candidates = Panel.Select(r => r.Gold).Distinct(StringComparer.Ordinal).Append(string.Empty);
        var best = (Exact: -1, Answer: string.Empty);
        foreach (var candidate in candidates)
        {
            // How many rows of the panel this constant answer would close.
            var exact = Panel.Count(r => string.Equals(candidate.Trim(), r.Gold, StringComparison.OrdinalIgnoreCase));
            if (exact > best.Exact) best = (exact, candidate);
        }
        return best;
    }

    // ── Verbatim copies of the product auxiliary rules ───────────────────

    // The normalized words of the row in the order of their appearance.
    private static string[] NormalizedTokens(string source)
        => new TranslationSemanticTokenizer().Tokenize(source, SourceLang).Tokens
            .Select(token => NormalizeMapKey(token.Word))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToArray();

    // A row of the panel by its name.
    private static PanelRow Row(string rowId) => Panel.First(r => r.RowId == rowId);

    private static bool MatchesAt(IReadOnlyList<string> sourceTokens, int start, IReadOnlyList<string> phraseTokens)
    {
        // A segment that goes beyond the end of the row does not fit.
        if (start + phraseTokens.Count > sourceTokens.Count)
            return false;
        // A comparison word by word without regard to the letter case.
        for (var j = 0; j < phraseTokens.Count; j++)
            if (!string.Equals(sourceTokens[start + j], phraseTokens[j], StringComparison.OrdinalIgnoreCase))
                return false;
        return true;
    }

    private static bool TryGetAcceptedWordMapping(SemanticToken token, LearnedMaps maps, out string mapped)
    {
        // The keys by the stem and by the surface form of a word.
        var lemmaKey = NormalizeMapKey(token.Lemma);
        var wordKey = NormalizeMapKey(token.Word);

        if (maps.WordMap.TryGetValue($"{lemmaKey}|{token.Concept}", out var byLemma) && !string.IsNullOrWhiteSpace(byLemma))
        { mapped = byLemma; return true; }
        if (maps.WordMap.TryGetValue($"{wordKey}|{token.Concept}", out var byWord) && !string.IsNullOrWhiteSpace(byWord))
        { mapped = byWord; return true; }
        if (maps.SurfaceWordMap.TryGetValue(lemmaKey, out var bySurfaceLemma) && !string.IsNullOrWhiteSpace(bySurfaceLemma))
        { mapped = bySurfaceLemma; return true; }
        if (maps.SurfaceWordMap.TryGetValue(wordKey, out var bySurfaceWord) && !string.IsNullOrWhiteSpace(bySurfaceWord))
        { mapped = bySurfaceWord; return true; }

        mapped = string.Empty;
        return false;
    }

    private static string NormalizeComposedTranslation(string value)
        => string.Join(" ", (value ?? string.Empty)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace(" !", "!", StringComparison.Ordinal)
            .Replace(" .", ".", StringComparison.Ordinal)
            .Replace(" ,", ",", StringComparison.Ordinal);

    private static bool ContainsCyrillic(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'Ѐ' and <= 'ӿ');

    private static bool IsPhraseMapTargetCompatibleForDirection(SemanticTokenSequence sourceTokens, string translation)
    {
        // An empty target never fits.
        if (string.IsNullOrWhiteSpace(translation))
            return false;
        // The direction of the experiment is English → Russian.
        return ContainsCyrillic(translation) && !LooksLikeCopiedSource(sourceTokens, translation);
    }

    private static bool LooksLikeCopiedSource(SemanticTokenSequence sourceTokens, string translation)
    {
        // The words of the source without service designations of code.
        var sourceWords = sourceTokens.Tokens
            .Where(token => token.Pos != TranslationPos.CODE_IDENTIFIER)
            .Select(token => NormalizeMapKey(token.Word))
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        // The words of the composed target.
        var targetWords = NormalizeMapKey(translation)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (sourceWords.Count == 0 || targetWords.Count == 0)
            return false;
        // Too large an intersection means a rewritten source.
        var overlap = sourceWords.Intersect(targetWords, StringComparer.OrdinalIgnoreCase).Count();
        return overlap / (double)Math.Max(sourceWords.Count, targetWords.Count) >= 0.80;
    }

    private static string NormalizeMapKey(string value)
    {
        // The trimming of the spaces at the edges before any other processing.
        var trimmed = (value ?? string.Empty).Trim();
        // A spoiled encoding is processed by a separate soft branch.
        if (LooksLikeUtf8Mojibake(trimmed))
            return string.Join(" ", trimmed
                .ToLowerInvariant()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(token => token.Trim('\'', '"', '`', '.', ',', '!', '?', ';', ':', '(', ')', '[', ']'))
                .Where(token => !string.IsNullOrWhiteSpace(token)));

        // The ordinary branch: lower case and only letters, digits and separators.
        return string.Join(" ", new string(trimmed
                .ToLowerInvariant()
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$' || char.IsWhiteSpace(ch))
                .ToArray())
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool LooksLikeUtf8Mojibake(string value)
        => (value ?? string.Empty).Contains("Ð", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ñ", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ã", StringComparison.Ordinal);

    // A stable fingerprint of the state: the timestamp of the export is excluded.
    private static string StableState(TranslationMachineCheckpoint checkpoint)
        => JsonSerializer.Serialize(new
        {
            checkpoint.Version,
            checkpoint.AccuracyAfterLastBatch,
            checkpoint.HasStructuredTraining,
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
            История = checkpoint.TrainingHistory
                .Select(h => new { h.BatchId, h.RowsTrained, h.AccuracyBefore, h.AccuracyAfter, h.PromotedUnitIds })
                .ToArray(),
            checkpoint.StructuredTrainingIdentities
        }, Stable);

    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static string Sha256File(string path)
        => File.Exists(path)
            ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant()
            : "файла нет";

    // The facts about a saved file: the path, the size and the fingerprint of the content.
    private static object FileFacts(string path) => new
    {
        путь = path,
        байт = File.Exists(path) ? new FileInfo(path).Length : 0L,
        отпечаток = Sha256File(path)
    };

    // The identity of the assembly and of the process read from the process itself.
    private static RunIdentity ReadIdentity(string mode)
    {
        // The assembly of the experiment and the assembly of the product area.
        var own = Assembly.GetExecutingAssembly().Location;
        var domain = typeof(TranslationMachine).Assembly.Location;
        var process = Process.GetCurrentProcess();

        return new RunIdentity(
            Mode: mode,
            ProcessId: process.Id,
            ProcessStartUtc: process.StartTime.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            WorkingDirectory: Directory.GetCurrentDirectory(),
#if DEBUG
            Configuration: "Debug",
#else
            Configuration: "Release",
#endif
            RuntimeVersion: Environment.Version.ToString(),
            ExperimentAssemblyPath: own,
            ExperimentAssemblySha256: Sha256File(own),
            DomainAssemblyPath: domain,
            DomainAssemblySha256: Sha256File(domain));
    }

    // All saved JSON files are written at once with Unix line feeds and without a mark.
    private static void WriteJson(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, Pretty);
        var lf = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!lf.EndsWith('\n')) lf += "\n";
        File.WriteAllText(path, lf, new UTF8Encoding(false));
    }
}
