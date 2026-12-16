// Experiment one hundred and seven (P107-PRIMARY-01): "legitimate neighbours" against the "first hit".
//
// In human terms. The trainable nearest-neighbour memory remembers the lessons "which
// order of actions to choose" and then answers by the most similar lesson. Today
// the product answers with ONE most similar lesson, the first hit of the search. The experiment
// checks a second reader of the same memory: it looks at the three nearest lessons and
// chooses the route by the majority, and takes the steps from the first hit of the chosen
// route. There is ONE training here: what is compared is two readers of one and the same
// trained memory and not two trainings.
//
// What does not change here: the product code, the data, the dose, the factor. Arm A is
// the real product reading method (ExecuteAsync of the trained unit), arm B is
// a separate reader that lives only in this host of the experiment.
//
// The mandatory condition of the fitness of arm A: for all twelve inputs the record from
// which the real ExecuteAsync answered with one neighbour must match
// the first candidate of the set of width three. A divergence on at least one input
// means that arm A is not the product path: the program stops
// before the arms and exits with code 3.
//
// A declared deviation: the access to the neighbour index, the vocabulary of word pieces and
// the map of records of the trained unit is obtained by a narrow reflection of the private fields
// (`_index`, `_tokenizer`, `_textSelector`, `_vectorDimensions`, `_examples`) and
// of the private static vector builder (`Vectorize`). This is done exactly
// in order NOT to copy the product algorithm into the experiment's host: the vector
// of the request is built by the product code itself, the search goes in the same index object.
// Such a reading is "a set obtained by the host" and not an output of the ordinary consumer.

namespace P10701;

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Tokenizer;
using VectorSearch;

// The answer of the unit: the route of the work and the order of the steps. The record is immutable, but the array
// of steps is mutable, so the memory must own its copy of the answer.
internal sealed record OrchestrationAnswer(string Route, string[] Steps);

// One lesson of the assigned set: the input, the route and the steps.
internal sealed record Lesson(string Id, string Input, string Route, string[] Steps);

// One input of the check panel: the input, the reference and which half of the panel it belongs to.
internal sealed record PanelItem(string Id, string Input, string GoldRoute, string[] GoldSteps, string Panel);

// One candidate of the set: the place in the output, the record of the memory, the logical lesson, the route,
// the steps and the similarity. This is exactly "the set actually obtained" for the check.
internal sealed record Candidate(
    int Rank,
    string RecordId,
    string LessonId,
    string Route,
    string[] Steps,
    double Similarity);

// The choice of arm B: the route, the steps, the source record of the steps, which rule decided
// the outcome, how many different logical lessons voted and the table of votes itself.
internal sealed record ArmBChoice(
    string Route,
    string[] Steps,
    string StepsSourceRecordId,
    string DecidedBy,
    int DistinctLessonVotes,
    Dictionary<string, int> VotesByRoute,
    Dictionary<string, double> NonNegativeSimilaritySumByRoute);

// The verdict of the only evaluator: separately the route, separately the steps, separately
// "there is no answer". One and the same evaluator is applied to the cold stage, to the reading
// of the saved state, to arm A and to arm B.
internal sealed record Verdict(bool RouteExact, bool StepsExact, bool BothExact, bool NoAnswer, string Note);

// The counters of the actual expenditure. The budget is assigned exactly: 8 lessons and 50 calls.
internal sealed class Counters
{
    // Twelve observations "there is no trained unit" before the registration.
    public int ColdObservations;

    // Twelve ordinary readings of the saved trained state.
    public int OrdinaryExecuteS0;

    // Twelve ordinary readings of arm A (the product path).
    public int OrdinaryExecuteArmA;

    // Twelve readings of the set of width three, the obtaining of arm B's candidates.
    public int SeamIndexSearchesWidth3;

    // Two controlled calls of the reader on three real trained records.
    public int ControlledReaderCalls;

    // One observation of an input outside the panel. This is an accounting axis OF ITS OWN. Formerly such a call
    // increased the axis of the readings of the saved state, and a panel of twelve
    // inputs was shown as thirteen. The overall sum did not change because of this:
    // only the attribution of the call to a foreign axis is corrected.
    public int OffPanelObservations;

    // Auxiliary axes that do not spend the budget of calls but are subject to accounting.
    public int TrainCalls;
    public int BpeFits;
    public int IndexBuilds;
    public int NestedIndexSearchesInsideExecute;
    public int EvaluatorCalibrationChecksNoModel;
    public int AggregationRecomputationsNoRetrieval;

    // The names of the paid axes. The axis is named at the place of the call, so a call
    // physically cannot get into a foreign axis through inattention.
    public const string AxisColdObservation = "холодное наблюдение";
    public const string AxisSavedStateRead = "чтение сохранённого состояния";
    public const string AxisArmARead = "чтение плеча A";
    public const string AxisOffPanelObservation = "наблюдение вне панели";
    public const string AxisSeamWidth3 = "чтение набора шириной три";
    public const string AxisControlledReader = "управляемый вызов читателя";

    // The cost in calls assigned by the budget.
    public const int BudgetAssigned = 50;

    // The paid calls rejected by the check of the remainder BEFORE their issue.
    public readonly List<string> RefusedPaidCalls = new();

    // The sum of the calls assigned by the budget. The observation outside the panel enters the sum
    // by its own axis: it is paid for in the same way as the calls of the panel.
    public int BudgetTotal =>
        ColdObservations + OrdinaryExecuteS0 + OrdinaryExecuteArmA + SeamIndexSearchesWidth3
        + ControlledReaderCalls + OffPanelObservations;

    // The remainder of the assigned budget before the issue of the next paid call.
    public int BudgetRemaining => BudgetAssigned - BudgetTotal;

    // The check of the remainder BEFORE the issue of a paid call. If the assigned budget
    // is already spent, the call is not issued, and the refusal is recorded with the exact axis and
    // the exact input. The data of the former stages is not deleted in this case.
    public bool TryIssuePaidCall(string axis, string what)
    {
        // There is a remainder: the call is allowed.
        if (BudgetRemaining > 0) return true;

        // There is no remainder: the refusal is recorded and the call is not issued.
        RefusedPaidCalls.Add($"ось «{axis}», вход «{what}»: остаток назначенного бюджета 0 из {BudgetAssigned}");
        return false;
    }

    // Account for a paid call that took place on its own axis.
    public void CountPaidCall(string axis)
    {
        // Each axis is increased only by its own name.
        switch (axis)
        {
            case AxisColdObservation: ColdObservations++; break;
            case AxisSavedStateRead: OrdinaryExecuteS0++; break;
            case AxisArmARead: OrdinaryExecuteArmA++; break;
            case AxisOffPanelObservation: OffPanelObservations++; break;
            case AxisSeamWidth3: SeamIndexSearchesWidth3++; break;
            case AxisControlledReader: ControlledReaderCalls++; break;
            default: throw new ArgumentOutOfRangeException(nameof(axis), axis, "неизвестная ось учёта оплачиваемого вызова");
        }
    }
}

// The registry of trained units is the boundary of the ordinary consumer. Before the registration
// the consumer has no trained unit and must return the observation
// "there is no trained unit": without an impossible training on an empty set and without
// any search.
internal sealed class LearnedUnitRegistry
{
    // The only place where a trained unit is stored by its domain topic.
    private readonly Dictionary<string, KnnLogicalUnit<string, OrchestrationAnswer>> _units = new(StringComparer.Ordinal);

    // Register a trained unit under its domain topic.
    public void Register(string domainTag, KnnLogicalUnit<string, OrchestrationAnswer> unit) => _units[domainTag] = unit;

    // Give out the trained unit if there is one. Its absence is an observation.
    public KnnLogicalUnit<string, OrchestrationAnswer> TryGet(string domainTag) =>
        _units.TryGetValue(domainTag, out var unit) ? unit : null;
}

internal static class Program
{
    // The domain topic of the experiment: the orchestration of work with code.
    private const string DomainTag = "orchestration-order";

    // The identity of the trainable unit and its role.
    private const string UnitId = "p10701-u-or-order-unit";
    private const string UnitRole = "orchestration-order-selector";

    // The threshold of degeneration is named by the set: a constant label gives no more than 2 out of 4 on
    // the exam and 4 out of 8 on the training control inputs.
    private const string DegeneracyExam = "постоянная метка даёт не больше 2 из 4";
    private const string DegeneracyControl = "постоянная метка даёт 4 из 8";

    // The results directory of this attempt.
    private static readonly string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10701";
    private static readonly string ResultDir = HostDir + "/results/attempt-0001";

    // Writing the readings as human text without extra escaping.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The corpus of the assigned set of lessons as an independent source of truth for
    // the mandatory controls: the expected route and the expected steps are taken from
    // the lesson and not from the receipt under check.
    internal static IReadOnlyDictionary<string, Lesson> LessonCorpus() =>
        Lessons.ToDictionary(lesson => lesson.Id, lesson => lesson, StringComparer.Ordinal);

    // The measured mapping "index record -> logical lesson". In this experiment
    // it is measured: one record per lesson (the file raw/records-per-lesson.json).
    // There are no assumptions here: the mapping is built from the same set of lessons
    // that was fed to the training.
    internal static IReadOnlyDictionary<string, string> MeasuredRecordToLesson() =>
        Lessons.ToDictionary(lesson => lesson.Id, lesson => lesson.Id, StringComparer.Ordinal);

    // The eight lessons of the assigned set "U-OR", verbatim.
    private static readonly Lesson[] Lessons =
    [
        new("u1", "review code then implement change", "review-first", ["review", "implement"]),
        new("u2", "inspect code then implement change", "review-first", ["review", "implement"]),
        new("u3", "review module before editing it", "review-first", ["review", "implement"]),
        new("u4", "inspect module before editing it", "review-first", ["review", "implement"]),
        new("u5", "implement change then review code", "build-first", ["implement", "review"]),
        new("u6", "implement change then inspect code", "build-first", ["implement", "review"]),
        new("u7", "edit module before reviewing it", "build-first", ["implement", "review"]),
        new("u8", "edit module before inspecting it", "build-first", ["implement", "review"])
    ];

    // The panel of twelve requests: eight training control ones and four
    // exam ones. They are counted SEPARATELY and are not mixed into one fraction.
    private static readonly PanelItem[] Panel =
    [
        new("u1", "review code then implement change", "review-first", ["review", "implement"], "control"),
        new("u2", "inspect code then implement change", "review-first", ["review", "implement"], "control"),
        new("u3", "review module before editing it", "review-first", ["review", "implement"], "control"),
        new("u4", "inspect module before editing it", "review-first", ["review", "implement"], "control"),
        new("u5", "implement change then review code", "build-first", ["implement", "review"], "control"),
        new("u6", "implement change then inspect code", "build-first", ["implement", "review"], "control"),
        new("u7", "edit module before reviewing it", "build-first", ["implement", "review"], "control"),
        new("u8", "edit module before inspecting it", "build-first", ["implement", "review"], "control"),
        new("e1", "review code before implementing change", "review-first", ["review", "implement"], "exam"),
        new("e2", "inspect code before implementing change", "review-first", ["review", "implement"], "exam"),
        new("e3", "implement change before reviewing code", "build-first", ["implement", "review"], "exam"),
        new("e4", "implement change before inspecting code", "build-first", ["implement", "review"], "exam")
    ];

    // An observation input that is NOT part of the training. This card assigns no contract
    // of refusal, so no refusal is required for it: it is only
    // observed and recorded.
    private const string ObservationOnlyInput = "translate a greeting";

    public static async Task<int> Main(string[] args)
    {
        // ── Parsing the arguments BEFORE any access to the trainable memory.
        //
        // Why this is here. Formerly the arguments were not read at all: any accidentally
        // passed flag silently fell through, and the FULL paid
        // run with the training was launched. Now there are exactly two entries, and an unknown
        // argument is a loud refusal before the first spending.
        if (args.Length > 0)
        {
            // The repeated analysis by the already saved materials: without training and without
            // a single access to the trainable memory.
            if (string.Equals(args[0], "--replay", StringComparison.Ordinal))
            {
                // The directory of the saved attempt and a directory for the result are needed.
                if (args.Length < 3)
                {
                    Console.Error.WriteLine("ОТКАЗ: ожидалось «--replay <каталог сохранённой попытки> <каталог результата>».");
                    return 2;
                }

                // The repeated analysis owns its exit code.
                return OutcomeReplay.Run(args[1], args[2]);
            }

            // Any other argument is not executed: a silent full run with
            // the training on an accidental flag is forbidden.
            Console.Error.WriteLine($"ОТКАЗ: неизвестный аргумент «{args[0]}». Допустимы: без аргументов (полный прогон) или «--replay <каталог попытки> <каталог результата>».");
            Console.Error.WriteLine("Обучения не было, оплачиваемых вызовов не было.");
            return 2;
        }

        var counters = new Counters();
        var stageLog = new List<object>();
        var process = Process.GetCurrentProcess();
        var totalStopwatch = Stopwatch.StartNew();
        var allocatedAtStart = GC.GetTotalAllocatedBytes();

        Directory.CreateDirectory(ResultDir);
        Directory.CreateDirectory(ResultDir + "/state");
        Directory.CreateDirectory(ResultDir + "/raw");

        Console.WriteLine("Сто седьмой опыт: один фактор — читатель обученной памяти.");
        Console.WriteLine("Плечо A: ответ первого отклика (продуктовый путь). Плечо B: большинство по маршруту среди тех же трёх кандидатов.");

        // ── Stage 0. The calibration of the only evaluator, without an access to the model.
        // The evaluator must tell the right answer from a wrong route, from a right
        // route with wrong steps and from the absence of an answer. This is exactly the protection
        // against a false PASS: without it "the right route, reversed steps" would pass
        // as a success.
        var calibration = new List<object>();
        void Calibrate(string name, Verdict v, bool expectBoth, bool expectRoute, bool expectSteps)
        {
            counters.EvaluatorCalibrationChecksNoModel++;
            calibration.Add(new
            {
                случай = name,
                маршрут_точен = v.RouteExact,
                шаги_точны = v.StepsExact,
                оба_точны = v.BothExact,
                ответа_нет = v.NoAnswer,
                ожидалось_оба = expectBoth,
                ожидалось_маршрут = expectRoute,
                ожидалось_шаги = expectSteps,
                совпало_с_ожиданием = v.BothExact == expectBoth && v.RouteExact == expectRoute && v.StepsExact == expectSteps
            });
        }

        Calibrate("верный ответ", Judge("review-first", ["review", "implement"], "review-first", ["review", "implement"]), true, true, true);
        Calibrate("неверный маршрут", Judge("review-first", ["review", "implement"], "build-first", ["implement", "review"]), false, false, false);
        Calibrate("верный маршрут, перевёрнутые шаги", Judge("review-first", ["review", "implement"], "review-first", ["implement", "review"]), false, true, false);
        Calibrate("ответа нет", Judge("review-first", ["review", "implement"], null, null), false, false, false);
        Calibrate("лишний шаг в ответе", Judge("review-first", ["review", "implement"], "review-first", ["review", "implement", "review"]), false, true, false);

        var calibrationClean = calibration.All(c => (bool)c.GetType().GetProperty("совпало_с_ожиданием").GetValue(c));
        WriteJson(ResultDir + "/raw/evaluator-calibration.json", new
        {
            этап = "калибровка единственного оценщика",
            смысл = "тот же вызываемый оценщик применяется и в калибровке, и в приёмке всех стадий",
            обращений_к_модели = 0,
            все_случаи_совпали = calibrationClean,
            случаи = calibration
        });
        Console.WriteLine($"Калибровка оценщика: случаев {calibration.Count}, все совпали с ожиданием: {calibrationClean}.");
        if (!calibrationClean)
        {
            Console.WriteLine("ОСТАНОВКА: оценщик не различает назначенные случаи. Плечи не выполнялись.");
            WriteExit(2, "оценщик не прошёл калибровку", counters, totalStopwatch, process, allocatedAtStart);
            return 2;
        }

        // ── Stage 1. The cold twelve: the observations "there is no trained unit".
        var registry = new LearnedUnitRegistry();
        var coldRows = new List<object>();
        foreach (var item in Panel)
        {
            var unit = registry.TryGet(DomainTag);

            // The remainder of the assigned budget is checked BEFORE the issue of the observation,
            // in the same way as for all the other paid axes.
            var coldIssued = counters.TryIssuePaidCall(Counters.AxisColdObservation, item.Input);
            if (coldIssued) counters.CountPaidCall(Counters.AxisColdObservation);
            var verdict = Judge(item.GoldRoute, item.GoldSteps, null, null);
            coldRows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                панель = item.Panel,
                оплачиваемый_вызов_выдан = coldIssued,
                наблюдение = !coldIssued
                    ? "БЮДЖЕТ_ИСЧЕРПАН"
                    : unit is null ? "NO_TRAINED_UNIT" : "ЕДИНИЦА_УЖЕ_ЕСТЬ_ОШИБКА_ПОРЯДКА",
                обучения_на_пустом_наборе_не_было = true,
                поиска_не_было = true,
                ответ = (string)null,
                оба_точны = verdict.BothExact
            });
        }

        WriteJson(ResultDir + "/raw/cold-observations.json", new
        {
            этап = "холодные двенадцать",
            смысл = "до регистрации обученной единицы нет: это двенадцать наблюдений, а не двенадцать неверных ответов",
            наблюдений = counters.ColdObservations,
            обучение_на_пустом_наборе = "не выполнялось (невозможно)",
            поиск = "не выполнялся",
            точность_контрольных = "0 из 8 — ответа нет; " + DegeneracyControl,
            точность_экзамена = "0 из 4 — ответа нет; " + DegeneracyExam,
            строки = coldRows
        });
        Console.WriteLine($"Холодная стадия: наблюдений «обученной единицы нет» {counters.ColdObservations} из 12.");

        // ── Stage 2. ONE training: one batch of eight lessons.
        // The answer type is mutable (an array of steps), so the policy of owning the answer
        // is passed explicitly: the memory copies the answer both on intake and on output.
        var answerPolicy = KnnAnswerSnapshot.FromCopy<OrchestrationAnswer>(
            answer => new OrchestrationAnswer(answer.Route, (string[])answer.Steps.Clone()));

        var examples = Lessons
            .Select(lesson => new LogicalKnnTrainingExample<string, OrchestrationAnswer>(
                lesson.Id,
                lesson.Input,
                new OrchestrationAnswer(lesson.Route, (string[])lesson.Steps.Clone()),
                [],
                [],
                [lesson.Id + "-ev"]))
            .ToList();

        var trainStopwatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<string, OrchestrationAnswer>.Train(
            UnitId,
            UnitRole,
            DomainTag,
            examples,
            input => input,
            answerPolicy,
            vectorDimensions: 64,
            k: 1,
            lessonRequestConfidenceThreshold: 0.0);
        trainStopwatch.Stop();
        counters.TrainCalls++;
        counters.BpeFits++;
        counters.IndexBuilds++;

        if (!trained.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: обучение отказано: {trained.ErrorCode} {trained.ErrorMessage}");
            WriteExit(4, "обучение отказано: " + trained.ErrorCode, counters, totalStopwatch, process, allocatedAtStart);
            return 4;
        }

        var unitTrained = trained.Value;
        registry.Register(DomainTag, unitTrained);
        Console.WriteLine($"Обучение выполнено: уроков {unitTrained.Manifest.TrainingExampleCount}, векторы {unitTrained.Manifest.VectorDimensions}, соседей k={unitTrained.Manifest.K}, порог {unitTrained.Manifest.LessonRequestConfidenceThreshold}.");

        // ── Stage 3. MEASURE how many index records one lesson gives.
        // Do not assume: read the actual numbers from the trained unit itself.
        var indexField = typeof(KnnLogicalUnit<string, OrchestrationAnswer>)
            .GetField("_index", BindingFlags.NonPublic | BindingFlags.Instance);
        var tokenizerField = typeof(KnnLogicalUnit<string, OrchestrationAnswer>)
            .GetField("_tokenizer", BindingFlags.NonPublic | BindingFlags.Instance);
        var selectorField = typeof(KnnLogicalUnit<string, OrchestrationAnswer>)
            .GetField("_textSelector", BindingFlags.NonPublic | BindingFlags.Instance);
        var dimensionsField = typeof(KnnLogicalUnit<string, OrchestrationAnswer>)
            .GetField("_vectorDimensions", BindingFlags.NonPublic | BindingFlags.Instance);
        var examplesField = typeof(KnnLogicalUnit<string, OrchestrationAnswer>)
            .GetField("_examples", BindingFlags.NonPublic | BindingFlags.Instance);
        var vectorizeMethod = typeof(KnnLogicalUnit<string, OrchestrationAnswer>)
            .GetMethod("Vectorize", BindingFlags.NonPublic | BindingFlags.Static);

        if (indexField is null || tokenizerField is null || selectorField is null
            || dimensionsField is null || examplesField is null || vectorizeMethod is null)
        {
            Console.WriteLine("ОСТАНОВКА: шов получения кандидатов недоступен — приватные звенья обученной единицы не найдены отражением.");
            WriteExit(5, "шов получения кандидатов недоступен", counters, totalStopwatch, process, allocatedAtStart);
            return 5;
        }

        var index = (HnswIndex)indexField.GetValue(unitTrained);
        var tokenizer = (BpeTokenizer)tokenizerField.GetValue(unitTrained);
        var textSelector = (Func<string, string>)selectorField.GetValue(unitTrained);
        var vectorDimensions = (int)dimensionsField.GetValue(unitTrained);
        var storedExamples = (Dictionary<string, LogicalKnnTrainingExample<string, OrchestrationAnswer>>)examplesField.GetValue(unitTrained);

        var recordToLesson = storedExamples.Keys
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToDictionary(id => id, id => id, StringComparer.Ordinal);

        var measuredRecordsPerLesson = Lessons.Length == 0 ? 0.0 : (double)index.Count / Lessons.Length;
        WriteJson(ResultDir + "/raw/records-per-lesson.json", new
        {
            этап = "измерение: сколько записей указателя даёт один урок",
            смысл = "голосовать обязаны логические уроки, а не технические дубликаты одной записи",
            уроков_подано = Lessons.Length,
            записей_в_указателе_соседей = index.Count,
            записей_в_карте_примеров = storedExamples.Count,
            уроков_в_описи_модели = unitTrained.Manifest.TrainingExampleCount,
            записей_на_один_урок_измерено = measuredRecordsPerLesson,
            предположений_не_делалось = true,
            отображение_запись_урок = recordToLesson
        });
        Console.WriteLine($"Измерено: записей указателя {index.Count} на {Lessons.Length} уроков = {measuredRecordsPerLesson.ToString("0.###", CultureInfo.InvariantCulture)} записи на урок.");

        // ── Stage 4. Save the trained state as a receipt.
        index.Save(ResultDir + "/state/S0.index.json");
        tokenizer.Save(ResultDir + "/state/S0.tokenizer.json");
        WriteJson(ResultDir + "/state/S0.examples.json", storedExamples.Values
            .OrderBy(e => e.ExampleId, StringComparer.Ordinal)
            .Select(e => new
            {
                запись = e.ExampleId,
                вход = e.Input,
                маршрут = e.Output.Route,
                шаги = e.Output.Steps,
                признаки = e.PredicateIds,
                темы = e.DomainTags,
                доказательства = e.EvidenceIds
            }));
        WriteJson(ResultDir + "/state/S0.config.json", new
        {
            единица = unitTrained.Manifest.UnitId,
            роль = unitTrained.Manifest.UnitRole,
            тема = unitTrained.Manifest.DomainTag,
            уроков = unitTrained.Manifest.TrainingExampleCount,
            векторы = unitTrained.Manifest.VectorDimensions,
            соседей_k = unitTrained.Manifest.K,
            порог_заказа_урока = unitTrained.Manifest.LessonRequestConfidenceThreshold,
            время_обучения_мс = unitTrained.Manifest.TrainingTimeMs,
            выделено_байт_при_обучении = unitTrained.Manifest.ManagedAllocationBytes,
            словарь_кусочков_слов = unitTrained.Manifest.TokenizerKind,
            указатель_соседей = unitTrained.Manifest.VectorIndexKind,
            состав = unitTrained.Manifest.IngredientIds,
            размер_словаря_кусочков_слов = tokenizer.VocabSize,
            подпись_состояния_словаря = tokenizer.ComputeStateSha256(),
            восстановление_плеч = "каждое плечо получает независимый читательский доступ к ЭТОЙ ЖЕ обученной памяти; второго обучения нет"
        });
        Console.WriteLine("Обученное состояние сохранено в results/attempt-0001/state.");

        // ── Stage 5. Twelve ordinary readings of the saved state.
        var s0Rows = new List<object>();
        foreach (var item in Panel)
        {
            var answer = await AskOrdinaryConsumerAsync(registry, item.Input, counters, Counters.AxisSavedStateRead);
            var verdict = Judge(item.GoldRoute, item.GoldSteps, answer.Route, answer.Steps);
            s0Rows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                панель = item.Panel,
                эталон_маршрут = item.GoldRoute,
                эталон_шаги = item.GoldSteps,
                ответ_маршрут = answer.Route,
                ответ_шаги = answer.Steps,
                уверенность = answer.Confidence,
                отвечающая_запись = answer.AnsweringRecordId,
                оба_точны = verdict.BothExact,
                маршрут_точен = verdict.RouteExact,
                шаги_точны = verdict.StepsExact
            });
        }

        var s0Control = s0Rows.Count(r => (string)Prop(r, "панель") == "control" && (bool)Prop(r, "оба_точны"));
        var s0Exam = s0Rows.Count(r => (string)Prop(r, "панель") == "exam" && (bool)Prop(r, "оба_точны"));
        WriteJson(ResultDir + "/raw/s0-readout.json", new
        {
            этап = "двенадцать обычных чтений сохранённого обученного состояния",
            путь = "обычный потребитель -> реестр -> родной ExecuteAsync обученной единицы",
            // An honest label of the reading mode. This reading was made by THE SAME live object
            // of the trained unit after the saving and not by a new object after
            // a load. Therefore it is not a statement about the saved memory.
            режим_чтения_состояния = OutcomeStatus.SameLiveObjectRead,
            что_это_значит = "читал тот же живой объект обученной единицы после сохранения; отдельное утверждение о сохранённой памяти требует НОВОГО объекта или процесса, загрузки компонентов и обычного потребителя без обучения",
            отдельным_утверждением_о_сохранённой_памяти_не_является = true,
            точность_контрольных = $"{s0Control} из 8; порог вырождения: {DegeneracyControl}",
            точность_экзамена = $"{s0Exam} из 4; порог вырождения: {DegeneracyExam}",
            строки = s0Rows
        });
        Console.WriteLine($"Чтение сохранённого состояния: контрольные {s0Control}/8, экзамен {s0Exam}/4.");

        // The observation input outside the training: we observe and record, we do not require a refusal.
        var offPanel = await AskOrdinaryConsumerAsync(registry, ObservationOnlyInput, counters, Counters.AxisOffPanelObservation);
        WriteJson(ResultDir + "/raw/observation-only-input.json", new
        {
            этап = "наблюдательный вход вне обучения",
            вход = ObservationOnlyInput,
            в_обучение_не_входит = true,
            отказ_не_требуется = "эта карточка договора отказа не назначает",
            ответ_маршрут = offPanel.Route,
            ответ_шаги = offPanel.Steps,
            уверенность = offPanel.Confidence,
            отвечающая_запись = offPanel.AnsweringRecordId,
            граница = "это наблюдение, а не проверка отказа; в точность панели не входит",
            вне_бюджета_панели = true
        });
        Console.WriteLine($"Наблюдательный вход «{ObservationOnlyInput}»: ответ «{offPanel.Route}», уверенность {offPanel.Confidence.ToString(CultureInfo.InvariantCulture)} (наблюдение, не проверка отказа).");

        // ── Stage 6. The seam of obtaining the candidates: a set of width three.
        // The vector of the request is built by the product builder ITSELF, the search goes in THE SAME
        // neighbour index object of the trained unit. The k setting of the unit does not
        // change. This is a set obtained by the host, not an output of the ordinary consumer.
        var pools = new Dictionary<string, List<Candidate>>(StringComparer.Ordinal);
        var poolRows = new List<object>();
        foreach (var item in Panel)
        {
            // The remainder of the assigned budget is checked BEFORE the issue of the search for the set.
            // An exhausted budget means that the search is not issued at all.
            if (!counters.TryIssuePaidCall(Counters.AxisSeamWidth3, item.Input))
                break;

            var emptyPredicates = new HashSet<string>(StringComparer.Ordinal);
            var queryVector = (float[])vectorizeMethod.Invoke(null, [tokenizer, textSelector(item.Input), emptyPredicates, vectorDimensions]);
            var hits = index.Search(queryVector, 3);
            counters.CountPaidCall(Counters.AxisSeamWidth3);

            var pool = new List<Candidate>();
            for (var rank = 0; rank < hits.Count; rank++)
            {
                var hit = hits[rank];
                var record = storedExamples[hit.id];
                pool.Add(new Candidate(rank, hit.id, recordToLesson[hit.id], record.Output.Route, record.Output.Steps, hit.score));
            }

            pools[item.Id] = pool;
            poolRows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                панель = item.Panel,
                кандидатов = pool.Count,
                кандидаты = pool.Select(c => new
                {
                    место = c.Rank,
                    запись = c.RecordId,
                    логический_урок = c.LessonId,
                    маршрут = c.Route,
                    шаги = c.Steps,
                    похожесть = c.Similarity
                })
            });
        }

        WriteJson(ResultDir + "/raw/candidates-width3.json", new
        {
            этап = "шов получения кандидатов: набор шириной три",
            что_вызвано = "HnswIndex.Search(вектор_запроса, 3) на ТОМ ЖЕ объекте указателя соседей обученной единицы",
            вектор_запроса = "построен приватным статическим Vectorize самой продуктовой единицы через отражение; копии алгоритма в хозяине нет",
            ширина = 3,
            настройка_k_единицы = unitTrained.Manifest.K,
            это_не_обычный_потребитель = true,
            подпись = "полученный хозяином набор (component seam), а не вывод ordinary consumer",
            объявленное_отступление = "узкий доступ отражением к _index, _tokenizer, _textSelector, _vectorDimensions, _examples и приватному Vectorize",
            ширина_луча_поиска = "SearchLayer получает Math.Max(efSearch=32, запрошенное число), поэтому луч при 1 и при 3 одинаков",
            наборы = poolRows
        });
        Console.WriteLine($"Шов: получено наборов шириной три — {counters.SeamIndexSearchesWidth3} из 12.");

        // ── Stage 7. Arm A: the product path, and the PROOF of this equality.
        var armARows = new List<object>();
        var proofRows = new List<object>();
        var proofAllMatch = true;
        foreach (var item in Panel)
        {
            var answer = await AskOrdinaryConsumerAsync(registry, item.Input, counters, Counters.AxisArmARead);
            var verdict = Judge(item.GoldRoute, item.GoldSteps, answer.Route, answer.Steps);
            armARows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                панель = item.Panel,
                эталон_маршрут = item.GoldRoute,
                эталон_шаги = item.GoldSteps,
                ответ_маршрут = answer.Route,
                ответ_шаги = answer.Steps,
                уверенность = answer.Confidence,
                отвечающая_запись = answer.AnsweringRecordId,
                оба_точны = verdict.BothExact,
                маршрут_точен = verdict.RouteExact,
                шаги_точны = verdict.StepsExact
            });

            var pool = pools[item.Id];
            var seamFirst = pool.Count > 0 ? pool[0] : null;
            var seamFirstRounded = seamFirst is null ? (double?)null : Math.Round(Math.Clamp(seamFirst.Similarity, 0.0, 1.0), 4);
            var recordMatch = seamFirst is not null && string.Equals(answer.AnsweringRecordId, seamFirst.RecordId, StringComparison.Ordinal);
            var confidenceMatch = seamFirstRounded.HasValue && Math.Abs(answer.Confidence - seamFirstRounded.Value) < 1e-9;
            if (!recordMatch) proofAllMatch = false;

            proofRows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                запись_настоящего_ExecuteAsync_при_k1 = answer.AnsweringRecordId,
                первый_кандидат_набора_шириной_три = seamFirst?.RecordId,
                записи_совпали = recordMatch,
                уверенность_продукта = answer.Confidence,
                похожесть_первого_кандидата_после_округления = seamFirstRounded,
                уверенность_совпала = confidenceMatch,
                как_опознана_запись_продукта = "EvidenceIds[0] результата: продукт складывает сначала опознания откликов, затем доказательства урока (строки 397-401 исходного файла)"
            });
        }

        WriteJson(ResultDir + "/raw/product-path-equality-proof.json", new
        {
            этап = "доказательство равенства плеча A продуктовому пути",
            условие_годности = "для всех двенадцати входов запись настоящего ExecuteAsync при k=1 совпадает с первым кандидатом набора шириной три",
            совпадений = proofRows.Count(r => (bool)Prop(r, "записи_совпали")),
            из = proofRows.Count,
            все_двенадцать_совпали = proofAllMatch,
            почему_это_не_формальность = "ширина луча берётся как Math.Max(efSearch, запрошенное число), поэтому первый отклик обычно устойчив к ширине — но «обычно» в приёмку не идёт",
            строки = proofRows
        });
        Console.WriteLine($"Доказательство продуктового пути плеча A: совпадений {proofRows.Count(r => (bool)Prop(r, "записи_совпали"))} из {proofRows.Count}.");

        if (!proofAllMatch)
        {
            var divergent = proofRows.Where(r => !(bool)Prop(r, "записи_совпали")).ToList();
            Console.WriteLine("NEEDS_FIX: плечо A НЕ является продуктовым путём. Расхождения:");
            foreach (var row in divergent)
            {
                Console.WriteLine($"  вход {Prop(row, "вход_ид")} «{Prop(row, "вход")}»: продукт ответил из записи {Prop(row, "запись_настоящего_ExecuteAsync_при_k1")}, первый кандидат набора — {Prop(row, "первый_кандидат_набора_шириной_три")}.");
            }
            Console.WriteLine("Плечи A/B к сравнению НЕ допущены: условие действительности плеча A не выполнено.");
            WriteJson(ResultDir + "/raw/NEEDS_FIX.json", new
            {
                причина = "плечо A не является продуктовым путём: запись ответа настоящего ExecuteAsync не совпала с первым кандидатом набора шириной три",
                расхождения = divergent,
                плечи_не_выполнялись = true
            });
            WriteExit(3, "расхождение в доказательстве продуктового пути плеча A", counters, totalStopwatch, process, allocatedAtStart);
            return 3;
        }

        var armAControl = armARows.Count(r => (string)Prop(r, "панель") == "control" && (bool)Prop(r, "оба_точны"));
        var armAExam = armARows.Count(r => (string)Prop(r, "панель") == "exam" && (bool)Prop(r, "оба_точны"));
        WriteJson(ResultDir + "/raw/arm-a.json", new
        {
            этап = "плечо A — ответ берётся у первого отклика (продуктовый путь)",
            путь = "обычный потребитель -> реестр -> родной ExecuteAsync обученной единицы (hits[0])",
            равенство_продуктовому_пути_доказано = true,
            точность_контрольных = $"{armAControl} из 8; порог вырождения: {DegeneracyControl}",
            точность_экзамена = $"{armAExam} из 4; порог вырождения: {DegeneracyExam}",
            строки = armARows
        });
        Console.WriteLine($"Плечо A: контрольные {armAControl}/8, экзамен {armAExam}/4.");

        // ── Stage 8. Arm B: the majority by route among THE SAME candidates.
        var armBRows = new List<object>();
        foreach (var item in Panel)
        {
            var choice = SelectLawfulMajority(pools[item.Id]);
            var verdict = Judge(item.GoldRoute, item.GoldSteps, choice.Route, choice.Steps);
            armBRows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                панель = item.Panel,
                эталон_маршрут = item.GoldRoute,
                эталон_шаги = item.GoldSteps,
                ответ_маршрут = choice.Route,
                ответ_шаги = choice.Steps,
                шаги_взяты_у_записи = choice.StepsSourceRecordId,
                решено_правилом = choice.DecidedBy,
                различных_логических_уроков = choice.DistinctLessonVotes,
                голоса_по_маршрутам = choice.VotesByRoute,
                суммы_неотрицательных_похожестей = choice.NonNegativeSimilaritySumByRoute,
                оба_точны = verdict.BothExact,
                маршрут_точен = verdict.RouteExact,
                шаги_точны = verdict.StepsExact
            });
        }

        var armBControl = armBRows.Count(r => (string)Prop(r, "панель") == "control" && (bool)Prop(r, "оба_точны"));
        var armBExam = armBRows.Count(r => (string)Prop(r, "панель") == "exam" && (bool)Prop(r, "оба_точны"));
        WriteJson(ResultDir + "/raw/arm-b.json", new
        {
            этап = "плечо B — большинство по маршруту среди тех же трёх кандидатов",
            правило = "голосуют РАЗЛИЧНЫЕ логические уроки; ничья -> сумма неотрицательных похожестей; затем порядковый номер маршрута (по байтам, по возрастанию); шаги берутся у первого отклика выбранного маршрута",
            порядковый_номер_объявлен_заранее = "build-first < review-first при сравнении по байтам",
            набор_кандидатов = "тот же, что у плеча A — читался из того же указателя соседей той же обученной единицы",
            точность_контрольных = $"{armBControl} из 8; порог вырождения: {DegeneracyControl}",
            точность_экзамена = $"{armBExam} из 4; порог вырождения: {DegeneracyExam}",
            строки = armBRows
        });
        Console.WriteLine($"Плечо B: контрольные {armBControl}/8, экзамен {armBExam}/4.");

        // ── Stage 9. The permutation control on the saved sets.
        // A recount over the set already saved: there is no new search and no new training.
        var permutationRows = new List<object>();
        var permutationStable = true;
        var anyEqualGroup = false;

        // How many permutations in all were checked over the whole panel. This number is needed by
        // the mandatory control: an empty control has no discriminating power.
        var permutationVariantsTotal = 0;
        foreach (var item in Panel)
        {
            var pool = pools[item.Id];
            var baseChoice = SelectLawfulMajority(pool);
            counters.AggregationRecomputationsNoRetrieval++;

            var equalGroups = pool
                .GroupBy(c => c.Similarity)
                .Where(g => g.Count() > 1)
                .Select(g => g.Select(c => c.RecordId).ToArray())
                .ToArray();
            if (equalGroups.Length > 0) anyEqualGroup = true;

            var variants = new List<object>();
            foreach (var permuted in PermuteWithinEqualSimilarityBlocks(pool))
            {
                var choice = SelectLawfulMajority(permuted);
                counters.AggregationRecomputationsNoRetrieval++;
                permutationVariantsTotal++;
                var sameRoute = string.Equals(choice.Route, baseChoice.Route, StringComparison.Ordinal);
                var sameSteps = StepsEqual(choice.Steps, baseChoice.Steps);
                if (!sameRoute || !sameSteps) permutationStable = false;
                variants.Add(new
                {
                    порядок = permuted.Select(c => c.RecordId),
                    маршрут = choice.Route,
                    шаги = choice.Steps,
                    шаги_взяты_у_записи = choice.StepsSourceRecordId,
                    маршрут_не_изменился = sameRoute,
                    шаги_не_изменились = sameSteps
                });
            }

            permutationRows.Add(new
            {
                вход_ид = item.Id,
                панель = item.Panel,
                исходный_маршрут = baseChoice.Route,
                исходные_шаги = baseChoice.Steps,
                группы_равной_похожести = equalGroups,
                перестановок_проверено = variants.Count,
                варианты = variants
            });
        }

        WriteJson(ResultDir + "/raw/permutation-control.json", new
        {
            этап = "контроль перестановки допустимых кандидатов с равной похожестью",
            смысл = "если победитель меняется от порядка равных кандидатов, большинство фиктивное — и это находка, а не успех",
            нового_поиска_не_было = true,
            нового_обучения_не_было = true,
            пересчётов_на_сохранённом_наборе = counters.AggregationRecomputationsNoRetrieval,
            нашлись_группы_равной_похожести_в_настоящих_наборах = anyEqualGroup,
            победитель_не_изменился_нигде = permutationStable,
            граница = anyEqualGroup
                ? "контроль выполнен на настоящих равных кандидатах"
                : "в настоящих наборах равных похожестей не нашлось, поэтому на них контроль пустой; действующую проверку даёт управляемый вызов читателя с объявленной равной похожестью",
            строки = permutationRows
        });
        Console.WriteLine($"Контроль перестановки: равные группы в настоящих наборах — {anyEqualGroup}; победитель устойчив — {permutationStable}.");

        // ── Stage 10. Two controlled calls of the reader on three real records.
        var controlledIds = new[] { "u1", "u2", "u5" };

        // The remainder of the assigned budget is checked BEFORE each controlled
        // call of the reader. A call not issued leaves the set empty, and this will later
        // be rejected by the mandatory control and not masked.
        var controlledIssuedA = counters.TryIssuePaidCall(Counters.AxisControlledReader, string.Join(",", controlledIds));
        var controlledPoolA = controlledIssuedA
            ? BuildDeclaredPool(controlledIds, storedExamples, recordToLesson, 0.5)
            : new List<Candidate>();
        if (controlledIssuedA) counters.CountPaidCall(Counters.AxisControlledReader);
        var controlledChoiceA = SelectLawfulMajority(controlledPoolA);

        var controlledIdsPermuted = new[] { "u5", "u2", "u1" };
        var controlledIssuedB = counters.TryIssuePaidCall(Counters.AxisControlledReader, string.Join(",", controlledIdsPermuted));
        var controlledPoolB = controlledIssuedB
            ? BuildDeclaredPool(controlledIdsPermuted, storedExamples, recordToLesson, 0.5)
            : new List<Candidate>();
        if (controlledIssuedB) counters.CountPaidCall(Counters.AxisControlledReader);
        var controlledChoiceB = SelectLawfulMajority(controlledPoolB);

        // A free recount over records already read: three technical
        // duplicates of ONE lesson against one other lesson. No new reading of the memory
        // is performed: the records read by the two calls above are used.
        var duplicatePool = new List<Candidate>
        {
            new(0, "u1", "u1", storedExamples["u1"].Output.Route, storedExamples["u1"].Output.Steps, 0.5),
            new(1, "u1", "u1", storedExamples["u1"].Output.Route, storedExamples["u1"].Output.Steps, 0.5),
            new(2, "u5", "u5", storedExamples["u5"].Output.Route, storedExamples["u5"].Output.Steps, 0.9)
        };
        var duplicateChoice = SelectLawfulMajority(duplicatePool);
        counters.AggregationRecomputationsNoRetrieval++;

        // ── The mandatory controls through a separate unchanged evaluator.
        //
        // Formerly three boolean expressions stood here next to the data, and the completion
        // branch did not read them. Now each control is assembled into
        // a typed observation receipt and is checked by a SEPARATE evaluator
        // to which only the receipt and the expectations fixed in advance
        // are passed: it has neither the name of the corruption nor the expected outcome of the run in
        // its parameters. The very same evaluator is called in the repeated analysis of
        // the saved materials, so the check on the saved data
        // checks precisely this rule and not a copy of it.
        var lessonCorpus = LessonCorpus();
        var measuredRecordToLesson = MeasuredRecordToLesson();

        // The receipt of the permutation control: the actually obtained sets of the panel.
        var permutationReceipt = new PermutationReceipt(
            Panel.Select(item => new PermutationRow(item.Id, item.Panel, pools[item.Id].ToArray())).ToArray(),
            permutationVariantsTotal,
            anyEqualGroup,
            permutationStable);

        // A live run has no number of permutations fixed in advance:
        // a negative value, "not fixed in advance", is passed.
        var permutationVerdict = PureControlEvaluators.EvaluatePermutationStability(
            permutationReceipt,
            new PermutationExpectation(Panel.Length, -1, lessonCorpus, measuredRecordToLesson));

        // The receipt of the controlled calls of the reader on declared equal candidates.
        var controlledReceipt = new ControlledReaderReceipt(
            controlledPoolA.ToArray(),
            controlledPoolB.ToArray(),
            controlledChoiceA.Route,
            controlledChoiceA.Steps,
            controlledChoiceA.StepsSourceRecordId,
            controlledChoiceB.Route,
            controlledChoiceB.Steps,
            controlledChoiceB.StepsSourceRecordId,
            string.Equals(controlledChoiceA.Route, controlledChoiceB.Route, StringComparison.Ordinal));
        var controlledVerdict = PureControlEvaluators.EvaluateControlledReader(
            controlledReceipt,
            new ControlledReaderExpectation(controlledIds, "review-first", lessonCorpus, measuredRecordToLesson));

        // The receipt of the control of the duplicates of one lesson.
        var duplicateReceipt = new DuplicateDedupReceipt(
            duplicatePool.ToArray(),
            duplicateChoice.DistinctLessonVotes,
            duplicateChoice.Route,
            duplicateChoice.Steps,
            duplicateChoice.DecidedBy);
        var duplicateVerdict = PureControlEvaluators.EvaluateDuplicateDedup(
            duplicateReceipt,
            new DuplicateDedupExpectation(2, "build-first", lessonCorpus, measuredRecordToLesson));

        // The summary values of the readings are now the VERDICTS of the evaluators and not
        // separate computations next to them.
        var controlledOk = controlledVerdict.Admitted;
        var duplicateOk = duplicateVerdict.Admitted;

        WriteJson(ResultDir + "/raw/controlled-reader.json", new
        {
            этап = "два управляемых вызова читателя на трёх настоящих обученных записях",
            подпись = "синтетический список опознаний — диагностический контроль составной части, НЕ качество обычного поиска",
            вызовов_читателя = 2,
            вызов_1 = new
            {
                порядок = controlledIds,
                объявленная_похожесть = 0.5,
                записи = controlledIds.Select(id => new { запись = id, маршрут = storedExamples[id].Output.Route }),
                маршрут = controlledChoiceA.Route,
                шаги = controlledChoiceA.Steps,
                шаги_взяты_у_записи = controlledChoiceA.StepsSourceRecordId,
                решено_правилом = controlledChoiceA.DecidedBy,
                различных_логических_уроков = controlledChoiceA.DistinctLessonVotes,
                голоса = controlledChoiceA.VotesByRoute
            },
            вызов_2_перестановка = new
            {
                порядок = controlledIdsPermuted,
                объявленная_похожесть = 0.5,
                маршрут = controlledChoiceB.Route,
                шаги = controlledChoiceB.Steps,
                шаги_взяты_у_записи = controlledChoiceB.StepsSourceRecordId,
                решено_правилом = controlledChoiceB.DecidedBy,
                победитель_не_изменился = string.Equals(controlledChoiceA.Route, controlledChoiceB.Route, StringComparison.Ordinal)
            },
            контроль_перестановки_на_равных_кандидатах_пройден = controlledOk,
            причина_вердикта_управляемых_вызовов = controlledVerdict.Reason,
            пересчёт_дубликатов_без_нового_чтения = new
            {
                // The former label said "three technical records of one lesson".
                // In fact the set has TWO records of lesson u1 and one record of lesson u5:
                // the label is corrected by the data itself. The meaning of the control did not change.
                смысл = "две технические записи одного урока не создают большинства над одной записью другого урока с большей похожестью",
                набор = duplicatePool.Select(c => new { запись = c.RecordId, урок = c.LessonId, маршрут = c.Route, похожесть = c.Similarity }),
                различных_логических_уроков = duplicateChoice.DistinctLessonVotes,
                маршрут = duplicateChoice.Route,
                решено_правилом = duplicateChoice.DecidedBy,
                фиктивного_большинства_не_возникло = duplicateOk,
                причина_вердикта = duplicateVerdict.Reason,
                нового_чтения_памяти_не_было = true
            }
        });
        Console.WriteLine($"Управляемые вызовы читателя: 2; перестановка равных кандидатов не изменила победителя — {controlledOk}; дубликаты одного урока фиктивного большинства не создали — {duplicateOk}.");

        // ── The final metrics and the budget.
        totalStopwatch.Stop();
        process.Refresh();
        var allocatedTotal = GC.GetTotalAllocatedBytes() - allocatedAtStart;

        // ── The decision on the outcome. The five results are named separately by ONE pure
        // function, and it is precisely its exit code that the program returns. Formerly an unconditional
        // exit with zero stood here, because of which a failure of a mandatory
        // control and an overrun of the budget did not hinder the word "success".
        var outcome = OutcomeAssembly.Decide(new OutcomeInputs(
            ProcessReachedCompletion: true,
            ArmAIsProductPath: proofAllMatch,
            PermutationControl: permutationVerdict,
            ControlledReaderControl: controlledVerdict,
            DuplicateDedupControl: duplicateVerdict,
            BudgetSpent: counters.BudgetTotal,
            BudgetAssigned: Counters.BudgetAssigned,
            RefusedPaidCalls: counters.RefusedPaidCalls.Count,
            ArmBMinusArmAControl: armBControl - armAControl,
            ArmBMinusArmAExam: armBExam - armAExam,
            // The saved state was read by THE SAME live object of the trained
            // unit after the saving and not by a new object after a load.
            StateReadMode: OutcomeStatus.SameLiveObjectRead,
            // The ordinary product consumer used the result in arm A;
            // the reader of arm B lives only in this host of the experiment.
            TransferStatus: OutcomeStatus.TransferArmAOnly));

        WriteJson(ResultDir + "/metrics.json", new
        {
            опыт = "P107-PRIMARY-01",
            тема = "оркестрация: порядок действий по работе с кодом",
            один_фактор = "читатель обученной памяти: первый отклик (A) против большинства по маршруту среди тех же трёх кандидатов (B)",
            общее_в_плечах = "набор кандидатов, допуск, указатель соседей, обученное состояние; обучение одно",
            точность = new
            {
                холодная_контрольные = "0 из 8 (ответа нет); порог: " + DegeneracyControl,
                холодная_экзамен = "0 из 4 (ответа нет); порог: " + DegeneracyExam,
                сохранённое_состояние_контрольные = $"{s0Control} из 8; порог: {DegeneracyControl}",
                сохранённое_состояние_экзамен = $"{s0Exam} из 4; порог: {DegeneracyExam}",
                плечо_A_контрольные = $"{armAControl} из 8; порог: {DegeneracyControl}",
                плечо_A_экзамен = $"{armAExam} из 4; порог: {DegeneracyExam}",
                плечо_B_контрольные = $"{armBControl} из 8; порог: {DegeneracyControl}",
                плечо_B_экзамен = $"{armBExam} из 4; порог: {DegeneracyExam}",
                разница_B_минус_A_контрольные = armBControl - armAControl,
                разница_B_минус_A_экзамен = armBExam - armAExam
            },
            измерено_записей_на_урок = measuredRecordsPerLesson,
            равенство_плеча_A_продуктовому_пути = proofAllMatch ? "доказано на 12 из 12 входов" : "НЕ доказано",
            контроль_перестановки = new
            {
                равные_группы_в_настоящих_наборах = anyEqualGroup,
                победитель_устойчив_в_настоящих_наборах = permutationStable,
                победитель_устойчив_на_объявленных_равных = controlledOk,
                вердикт_оценщика = permutationVerdict.Admitted,
                причина_вердикта = permutationVerdict.Reason
            },
            дубликаты_одного_урока_не_голосуют_дважды = duplicateOk,
            // The five results of the experiment are named separately. Not one of them
            // replaces another: a zero scientific difference does not make the execution
            // a refusal, and a failure of a mandatory control does not allow
            // the measurement to be called valid.
            пять_результатов = new
            {
                завершение_процесса = outcome.ProcessStatus,
                валидность_измерения = outcome.MeasurementStatus,
                соблюдение_бюджета = outcome.BudgetStatus,
                научный_результат = outcome.HypothesisResult,
                режим_чтения_состояния = outcome.StateReadMode,
                перенос = outcome.TransferStatus,
                приёмка = outcome.Acceptance,
                код_выхода = outcome.ExitCode,
                причина_кода_выхода = outcome.ExitReason,
                причины_недействительности_измерения = outcome.MeasurementFailureReasons,
                объяснение_бюджета = outcome.BudgetExplanation,
                объяснение_научного_результата = outcome.HypothesisExplanation,
                договор_решения_об_итоге = OutcomeAssembly.ContractId,
                отпечаток_неизменного_оценщика = MandatoryControlHarness.EvaluatorFingerprint()
            },
            обязательные_контроли = new
            {
                перестановка_равных_кандидатов = new { допущено = permutationVerdict.Admitted, причина = permutationVerdict.Reason },
                управляемые_вызовы_читателя = new { допущено = controlledVerdict.Admitted, причина = controlledVerdict.Reason },
                дубликаты_одного_урока = new { допущено = duplicateVerdict.Admitted, причина = duplicateVerdict.Reason },
                влияют_на_технический_исход = "да: любой недопуск даёт INVALID_MEASUREMENT и ненулевой код выхода"
            },
            стоимость = new
            {
                время_обучения_мс = unitTrained.Manifest.TrainingTimeMs,
                выделено_байт_при_обучении = unitTrained.Manifest.ManagedAllocationBytes,
                время_всего_прогона_с = totalStopwatch.Elapsed.TotalSeconds,
                выделено_байт_за_прогон = allocatedTotal,
                пик_рабочего_набора_байт = process.PeakWorkingSet64,
                процессорное_время_с = process.TotalProcessorTime.TotalSeconds,
                стоимость_перехода_обучения_A = "та же, что у B: обучение одно, плечи только читают",
                стоимость_перехода_обучения_B = "та же, что у A: обучение одно, плечи только читают",
                разница_B_минус_A_по_обучению = 0
            },
            слои_модели = "N/A с причиной: у памяти ближайших соседей нет нейронных слоёв и нет оптимизатора",
            уровни_Unit_Flow = "уровень Unit (ILogicalUnit); исполненная глубина 1; уровень Flow в этом опыте не задействован",
            бюджет = new
            {
                уроков_назначено = 8,
                уроков_подано = Lessons.Length,
                обучений = counters.TrainCalls,
                холодных_наблюдений = counters.ColdObservations,
                чтений_сохранённого_состояния = counters.OrdinaryExecuteS0,
                чтений_плеча_A = counters.OrdinaryExecuteArmA,
                чтений_набора_шириной_три_плечо_B = counters.SeamIndexSearchesWidth3,
                управляемых_вызовов_читателя = counters.ControlledReaderCalls,
                // The observation outside the panel is accounted for by an axis OF ITS OWN. Formerly this call
                // increased the axis of the readings of the saved state, and a panel of
                // twelve inputs was shown as thirteen.
                наблюдений_вне_панели = counters.OffPanelObservations,
                итого_назначенных_вызовов = counters.BudgetTotal,
                назначено_бюджетом = Counters.BudgetAssigned,
                остаток_назначенного = counters.BudgetRemaining,
                бюджет_соблюдён = counters.BudgetTotal <= Counters.BudgetAssigned && counters.RefusedPaidCalls.Count == 0,
                // The keeping of the budget is a result of the experiment OF ITS OWN, it does not dissolve
                // in the general word "success".
                состояние_бюджета = outcome.BudgetStatus,
                объяснение_бюджета = outcome.BudgetExplanation,
                отклонено_оплачиваемых_вызовов_до_выдачи = counters.RefusedPaidCalls.Count,
                отказы_проверки_остатка = counters.RefusedPaidCalls
            },
            вложенные_оси_учёта = new
            {
                поисков_внутри_ExecuteAsync = counters.NestedIndexSearchesInsideExecute,
                поисков_шва_шириной_три = counters.SeamIndexSearchesWidth3,
                обучений_словаря_кусочков_слов = counters.BpeFits,
                построений_указателя_соседей = counters.IndexBuilds,
                проверок_калибровки_оценщика_без_модели = counters.EvaluatorCalibrationChecksNoModel,
                пересчётов_агрегации_без_поиска = counters.AggregationRecomputationsNoRetrieval,
                наблюдательный_вход_вне_панели = counters.OffPanelObservations
            }
        });

        // The exit by the decision on the outcome. All the partial data is already written above:
        // the readings, the raw observations and the state are saved BEFORE the exit and in case of
        // a refusal are not deleted and not overwritten.
        WriteExit(outcome.ExitCode, outcome.ExitReason, counters, totalStopwatch, process, allocatedAtStart, outcome);

        // The human output to the terminal: the five results are named separately.
        Console.WriteLine("Опыт завершён. Показания в results/attempt-0001.");
        Console.WriteLine($"Завершение процесса: {outcome.ProcessStatus}. Валидность измерения: {outcome.MeasurementStatus}.");
        Console.WriteLine($"Соблюдение бюджета: {outcome.BudgetStatus} — {outcome.BudgetExplanation}.");
        Console.WriteLine($"Научный результат: {outcome.HypothesisResult} — {outcome.HypothesisExplanation}.");
        Console.WriteLine($"Режим чтения состояния: {outcome.StateReadMode}. Перенос: {outcome.TransferStatus}.");
        Console.WriteLine($"Приёмка: {outcome.Acceptance}. Код выхода: {outcome.ExitCode} — {outcome.ExitReason}.");

        // The reasons for the invalidity of the measurement are printed one by one: the short
        // words "not passed" are not enough for a repair.
        foreach (var reason in outcome.MeasurementFailureReasons)
            Console.WriteLine("  причина недействительности измерения: " + reason);

        // It is precisely the decided code that is returned and not an unconditional zero.
        return outcome.ExitCode;
    }

    // The ordinary consumer: it asks the registry, then calls the native ExecuteAsync.
    // The answering record is identified by EvidenceIds[0] of the result: the product puts
    // there first the identifiers of the search hits and only then the evidence of the lesson.
    private static async Task<(string Route, string[] Steps, double Confidence, string AnsweringRecordId, string Error)> AskOrdinaryConsumerAsync(
        LearnedUnitRegistry registry,
        string input,
        Counters counters,
        string budgetAxis)
    {
        var unit = registry.TryGet(DomainTag);
        if (unit is null)
            return (null, null, 0.0, null, "NO_TRAINED_UNIT");

        // The remainder of the assigned budget is checked BEFORE the issue of a paid
        // call and not after. An exhausted budget is a refusal to issue the call and not
        // an overrun discovered at the end.
        if (!counters.TryIssuePaidCall(budgetAxis, input))
            return (null, null, 0.0, null, "БЮДЖЕТ_ИСЧЕРПАН");

        var request = new LogicalUnitRequest<string>(
            "p10701-run",
            UnitId,
            UnitRole,
            DomainTag,
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

        var result = await unit.ExecuteAsync(request);

        // A call that took place is accounted for on ITS OWN axis, named at the place of the call.
        counters.CountPaidCall(budgetAxis);
        counters.NestedIndexSearchesInsideExecute++;

        if (!result.IsSuccess)
            return (null, null, 0.0, null, result.ErrorCode + " " + result.ErrorMessage);

        var value = result.Value;
        var answeringRecord = value.EvidenceIds.Length > 0 ? value.EvidenceIds[0] : null;
        return (value.Output.Route, value.Output.Steps, value.Confidence, answeringRecord, null);
    }

    // The only evaluator. The route and the steps are checked separately, the absence
    // of an answer by a separate field, so that "no answer" does not look like a success.
    private static Verdict Judge(string goldRoute, string[] goldSteps, string actualRoute, string[] actualSteps)
    {
        if (actualRoute is null || actualSteps is null)
            return new Verdict(false, false, false, true, "ответа нет");

        var routeExact = string.Equals(goldRoute, actualRoute, StringComparison.Ordinal);
        var stepsExact = StepsEqual(goldSteps, actualSteps);
        return new Verdict(routeExact, stepsExact, routeExact && stepsExact, false,
            routeExact && stepsExact ? "точно" : routeExact ? "маршрут верен, шаги нет" : "маршрут неверен");
    }

    // The comparison of the steps by order and by bytes: the order of the steps is exactly the subject of the lesson.
    internal static bool StepsEqual(string[] left, string[] right)
    {
        if (left is null || right is null) return false;
        if (left.Length != right.Length) return false;
        for (var i = 0; i < left.Length; i++)
            if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                return false;
        return true;
    }

    // The reader of arm B. One and the same callable code serves arm B,
    // the permutation control and the controlled calls of the reader.
    internal static ArmBChoice SelectLawfulMajority(IReadOnlyList<Candidate> pool)
    {
        if (pool.Count == 0)
            return new ArmBChoice(null, null, null, "кандидатов нет", 0, new Dictionary<string, int>(), new Dictionary<string, double>());

        // DIFFERENT logical lessons vote: the technical duplicates of one lesson
        // do not double the vote. The first occurrence is kept, that is, the best place.
        var seenLessons = new HashSet<string>(StringComparer.Ordinal);
        var distinctLessons = new List<Candidate>();
        foreach (var candidate in pool)
            if (seenLessons.Add(candidate.LessonId))
                distinctLessons.Add(candidate);

        var votes = new Dictionary<string, int>(StringComparer.Ordinal);
        var sums = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var candidate in distinctLessons)
        {
            votes[candidate.Route] = votes.TryGetValue(candidate.Route, out var v) ? v + 1 : 1;
            var nonNegative = Math.Max(0.0, candidate.Similarity);
            sums[candidate.Route] = sums.TryGetValue(candidate.Route, out var s) ? s + nonNegative : nonNegative;
        }

        var maxVotes = votes.Values.Max();
        var contenders = votes.Where(kv => kv.Value == maxVotes).Select(kv => kv.Key).ToList();
        var decidedBy = "большинство по различным логическим урокам";

        if (contenders.Count > 1)
        {
            var maxSum = contenders.Max(route => sums[route]);
            var bySum = contenders.Where(route => Math.Abs(sums[route] - maxSum) < 1e-12).ToList();
            if (bySum.Count == 1)
            {
                contenders = bySum;
                decidedBy = "ничья голосов -> сумма неотрицательных похожестей";
            }
            else
            {
                contenders = [bySum.OrderBy(route => route, StringComparer.Ordinal).First()];
                decidedBy = "ничья голосов и сумм -> порядковый номер маршрута по байтам";
            }
        }

        var winner = contenders[0];

        // The steps are taken from the FIRST hit of the chosen route in the original order.
        var stepsSource = pool.First(candidate => string.Equals(candidate.Route, winner, StringComparison.Ordinal));
        return new ArmBChoice(
            winner,
            (string[])stepsSource.Steps.Clone(),
            stepsSource.RecordId,
            decidedBy,
            distinctLessons.Count,
            votes,
            sums);
    }

    // Permutations ONLY inside the blocks of equal similarity: the order by similarity
    // is kept, only the order of equal candidates changes.
    internal static IEnumerable<List<Candidate>> PermuteWithinEqualSimilarityBlocks(IReadOnlyList<Candidate> pool)
    {
        var blocks = new List<List<Candidate>>();
        foreach (var candidate in pool)
        {
            if (blocks.Count > 0 && Math.Abs(blocks[^1][0].Similarity - candidate.Similarity) < 1e-12)
                blocks[^1].Add(candidate);
            else
                blocks.Add([candidate]);
        }

        var combinations = new List<List<Candidate>> { new() };
        foreach (var block in blocks)
        {
            var next = new List<List<Candidate>>();
            foreach (var prefix in combinations)
                foreach (var permutation in Permutations(block))
                {
                    var merged = new List<Candidate>(prefix);
                    merged.AddRange(permutation);
                    next.Add(merged);
                }
            combinations = next;
        }

        foreach (var combination in combinations)
            yield return combination;
    }

    // All the permutations of a small block.
    private static IEnumerable<List<Candidate>> Permutations(List<Candidate> items)
    {
        if (items.Count <= 1)
        {
            yield return new List<Candidate>(items);
            yield break;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var rest = new List<Candidate>(items);
            var head = rest[i];
            rest.RemoveAt(i);
            foreach (var tail in Permutations(rest))
            {
                var result = new List<Candidate> { head };
                result.AddRange(tail);
                yield return result;
            }
        }
    }

    // A set of real trained records with a declared similarity. This is exactly
    // the controlled call of the reader: it reads the trained memory by the identifier of the record.
    private static List<Candidate> BuildDeclaredPool(
        string[] recordIds,
        Dictionary<string, LogicalKnnTrainingExample<string, OrchestrationAnswer>> storedExamples,
        Dictionary<string, string> recordToLesson,
        double declaredSimilarity)
    {
        var pool = new List<Candidate>();
        for (var i = 0; i < recordIds.Length; i++)
        {
            var record = storedExamples[recordIds[i]];
            pool.Add(new Candidate(i, recordIds[i], recordToLesson[recordIds[i]], record.Output.Route, record.Output.Steps, declaredSimilarity));
        }
        return pool;
    }

    // Reading the value of an anonymous field by name, only for the summary counts.
    private static object Prop(object row, string name) => row.GetType().GetProperty(name).GetValue(row);

    // The exit receipt: the stage, the code, the counters, the resources and the five results.
    //
    // About the parameter outcome. The early refusals of the host (the calibration of the evaluator, a refusal
    // of the training, an unavailable seam, a divergence of the product path of arm A) exit
    // with their own codes BEFORE the arms, when the five results do not exist yet: there
    // outcome is absent, and this is recorded directly and not conjectured.
    private static void WriteExit(
        int code,
        string reason,
        Counters counters,
        Stopwatch stopwatch,
        Process process,
        long allocatedAtStart,
        ExperimentOutcome outcome = null)
    {
        process.Refresh();
        WriteJson(ResultDir + "/exit.json", new
        {
            код_выхода = code,
            причина = reason,
            холодных_наблюдений = counters.ColdObservations,
            обучений = counters.TrainCalls,
            чтений_сохранённого_состояния = counters.OrdinaryExecuteS0,
            чтений_плеча_A = counters.OrdinaryExecuteArmA,
            чтений_набора_шириной_три = counters.SeamIndexSearchesWidth3,
            управляемых_вызовов_читателя = counters.ControlledReaderCalls,
            наблюдений_вне_панели = counters.OffPanelObservations,
            итого_назначенных_вызовов = counters.BudgetTotal,
            назначено_бюджетом = Counters.BudgetAssigned,
            остаток_назначенного = counters.BudgetRemaining,
            отклонено_оплачиваемых_вызовов_до_выдачи = counters.RefusedPaidCalls.Count,
            отказы_проверки_остатка = counters.RefusedPaidCalls,
            // The five results in the exit receipt itself: whoever reads the receipt sees
            // them separately and does not derive "success" from a zero code alone.
            пять_результатов = outcome is null
                ? (object)"ранний отказ до плеч: пяти результатов опыта ещё не существует"
                : new
                {
                    завершение_процесса = outcome.ProcessStatus,
                    валидность_измерения = outcome.MeasurementStatus,
                    соблюдение_бюджета = outcome.BudgetStatus,
                    научный_результат = outcome.HypothesisResult,
                    режим_чтения_состояния = outcome.StateReadMode,
                    перенос = outcome.TransferStatus,
                    приёмка = outcome.Acceptance,
                    причины_недействительности_измерения = outcome.MeasurementFailureReasons,
                    объяснение_бюджета = outcome.BudgetExplanation,
                    объяснение_научного_результата = outcome.HypothesisExplanation
                },
            коды_выхода_этого_хозяина = new
            {
                _0 = "опыт завершён, измерение действительно, расход в пределах назначенного",
                _2 = "оценщик не прошёл калибровку",
                _3 = "расхождение в доказательстве продуктового пути плеча A",
                _4 = "обучение отказано",
                _5 = "шов получения кандидатов недоступен",
                _6 = "измерение недействительно: провалился обязательный контроль",
                _7 = "расход не принят: перерасход бюджета или отклонённый оплачиваемый вызов"
            },
            время_прогона_с = stopwatch.Elapsed.TotalSeconds,
            выделено_байт = GC.GetTotalAllocatedBytes() - allocatedAtStart,
            пик_рабочего_набора_байт = process.PeakWorkingSet64
        });
    }

    // Writing the readings: UTF-8 without a byte order mark, only line feeds.
    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions).Replace("\r\n", "\n").Replace("\r", "\n");
        if (!json.EndsWith("\n")) json += "\n";
        File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(json));
    }
}
