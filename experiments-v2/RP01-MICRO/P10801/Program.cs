// Experiment one hundred and eight (P108-PRIMARY-01): "the type of the carrier of predicate identifiers
// preserves the trained predicates".
//
// In human terms. The trainable nearest-neighbour memory remembers the lessons "which
// order of actions to choose" (review first or build first). Together with the text
// of the request the calling side can pass predicate identifiers, exactly the
// order of actions in question. These identifiers get into the SECOND
// half of the request vector, that is, they really take part in the search for a similar lesson.
//
// The defect that the experiment checks. The product intake of identifiers recognises EXACTLY
// one carrier type, an array of strings (`string[]`). If the very same semantic
// value arrived as a list (`List<string>`) or as a write-protected wrapper
// (`ReadOnlyCollection<string>`), the product SILENTLY considers that there are no identifiers:
// half of the vector stays zero, the similarity falls, and the calling side does not
// learn about this. The experiment measures this on one and the same trained memory.
//
// One factor, the intake of identifiers (ingress). Arm A is the real product reading
// path (`KnnLogicalUnit.ExecuteAsync`, the line "predicateObject is string[]").
// Arm B is the corrected intake that lives ONLY in this host of the experiment: it reads
// an array, a list and a protected wrapper in the same way, and on a null element inside
// the carrier gives a NAMED refusal instead of silently throwing the element out.
// Everything else is common to the arms: the same vocabulary of word pieces, the same vector
// builder, the same neighbour index, the same map of records, the same k=1, the same
// trained memory. There is ONE training.
//
// What does not change here: the product code, the assigned data (the set "U-OR"),
// the dose (8 lessons) and the factor. This host does not call a single git command.
//
// A declared deviation. The access to the neighbour index, the vocabulary of word pieces,
// the map of records, the number of dimensions and to the private static `Vectorize` and
// `NormalizePredicates` of the trained unit is obtained by a narrow reflection of private
// fields and methods. This is done exactly in order NOT to copy the product
// algorithm of parsing and building the vector into the experiment's host: the vector is built by the
// product code itself, the search goes in the same index object. Such a reading is
// "a seam obtained by the host" and not an output of the ordinary consumer, and is marked so in
// each reading.
//
// The mandatory condition of the fitness of arm A: for all twelve of its observations
// the record from which the real `ExecuteAsync` answered and its confidence must
// match what the vector restored by the product rule gives in the
// same index. A divergence on at least one observation means that arm A
// is not the product path: the program stops before the comparison of the arms and
// exits with code 3.

namespace P10801;

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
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

// One lesson of the assigned set "U-OR": the input, the route and the order of the steps.
internal sealed record Lesson(string Id, string Input, string Route, string[] Steps);

// One panel input: the input, the reference route, the reference steps and the half of the panel.
internal sealed record PanelItem(string Id, string Input, string GoldRoute, string[] GoldSteps, string Panel);

// One carrier of identifiers: the human name, the actual runtime
// type, the flag "the product intake recognises it" and the value itself.
internal sealed record CarrierCase(string Name, string RuntimeTypeName, bool MatchesProductionIngress, object Value);

// The verdict of the only evaluator: separately the route, separately the steps, separately
// "there is no answer", so that the absence of an answer does not look like a success.
internal sealed record Verdict(bool RouteExact, bool StepsExact, bool BothExact, bool NoAnswer, string Note);

// The observation of one reader: the answer, the identifiers delivered, the confidence,
// the answering record, the refusal (if there was one) and the actual request vector.
internal sealed record ReaderAnswer(
    string Route,
    string[] Steps,
    string[] AnswerPredicateIds,
    double Confidence,
    string AnsweringRecordId,
    string RefusalCode,
    string RefusalMessage,
    bool PredicatesRead,
    int PredicateCountRead,
    double PredicateTierSum,
    int PredicateTierNonZeroSlots,
    string QueryVectorSha256,
    // The ACCEPTED identifiers: the values themselves that reached the features and not their
    // number. The card requires comparing the input with what was accepted BY VALUES, so
    // the count "2 read" alone is not enough. null means "not observed":
    // for example, when the product intake failed before the normalisation.
    string[] ConsumedPredicateIds);

// The counters of the actual expenditure. The assigned dose: 8 lessons and 38 requests.
internal sealed class Counters
{
    // Four cold observations "there is no trained unit" before the registration.
    public int ColdObservations;

    // Eight ordinary readings of the trained memory on the training inputs (the controls).
    public int LearnedControls;

    // Twelve observations of arm A: four exams in three carriers.
    public int ArmAObservations;

    // Twelve observations of arm B: the same four exams in the same three.
    public int ArmBObservations;

    // The calls to the readers on the two assigned unfit inputs.
    public int InvalidQueryReaderObservations;

    // Auxiliary axes: the expenditure is accounted for but is not part of the assigned count of requests.
    public int TrainCalls;
    public int BpeFits;
    public int IndexBuilds;

    // The calls of the product ExecuteAsync. This is a MEASURED counter: it
    // is increased after each return of the product reading.
    //
    // Formerly this axis was called "searches inside the product ExecuteAsync", and this
    // was wrong: the product first normalises the identifiers
    // (KnnLogicalUnit.cs:491-498) and only then accesses the neighbour index.
    // On an array with a null element the normalisation fails on Trim BEFORE the search, and
    // the general exception is returned with the code KNN_LOGICAL_UNIT_INFERENCE_FAILED.
    // So such a call of the execution did not reach the search. The axis is renamed.
    public int ProductExecuteCalls;

    // The internal searches reached are not measured INSTRUMENTALLY: the count at the place
    // of the search call lives inside the product, and this measuring slice does not change
    // the product code. The field deliberately stays an unknown: an unmeasured
    // quantity is null and NOT zero.
    public int? ReachedSearchesInstrumented;

    // The calls of the product execution that refused BEFORE the internal search. They are used to
    // compute the estimate of the searches reached, and it is marked as derived from
    // the source and not as a reading of a counter.
    public int ProductExecuteRefusedBeforeSearch;

    public int SeamIndexSearches;
    public int FeatureBuilderCallsNoRetrieval;
    public int EvaluatorChecksNoModel;
    public int TypeIdentityChecksNoModel;

    // The sum of the panel requests assigned by the dose.
    public int PanelTotal => ColdObservations + LearnedControls + ArmAObservations + ArmBObservations;
}

// The registry of trained units is the boundary of the ordinary consumer. Before the registration
// there is no trained unit, and the consumer must return the observation
// "there is no trained unit": without an impossible training on an empty set and without
// any search.
internal sealed class LearnedUnitRegistry
{
    // The only place where a trained unit is stored by its domain topic.
    private readonly Dictionary<string, KnnLogicalUnit<string, OrchestrationAnswer>> _units = new(StringComparer.Ordinal);

    // Register a trained unit under its domain topic.
    public void Register(string domainTag, KnnLogicalUnit<string, OrchestrationAnswer> unit) => _units[domainTag] = unit;

    // Get the trained unit of the topic, or null if there is none yet.
    public KnnLogicalUnit<string, OrchestrationAnswer> TryGet(string domainTag) =>
        _units.TryGetValue(domainTag, out var unit) ? unit : null;
}

internal static class Program
{
    // The domain topic of the experiment: the orchestration of work with code.
    private const string DomainTag = "orchestration-order";

    // The identity of the trainable unit and its role.
    private const string UnitId = "p10801-u-or-carrier-unit";
    private const string UnitRole = "orchestration-order-selector";

    // The thresholds of degeneration are named by the set "U-OR": a constant label gives no more than
    // 2 out of 4 on the exam and 4 out of 8 on the training controls.
    private const string DegeneracyExam = "постоянная метка даёт не больше 2 из 4";
    private const string DegeneracyControl = "постоянная метка даёт 4 из 8";

    // The directories of the host and of the results of this attempt.
    private static readonly string HostDir = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10801";
    private static readonly string ResultDir = HostDir + "/results/attempt-0001";

    // Writing the readings as human text without extra escaping.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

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

    // Eight training controls: the same inputs with their original reference. This is
    // a check of the preservation of the memory, it is counted as a separate fraction.
    private static readonly PanelItem[] Controls =
    [
        new("u1", "review code then implement change", "review-first", ["review", "implement"], "control"),
        new("u2", "inspect code then implement change", "review-first", ["review", "implement"], "control"),
        new("u3", "review module before editing it", "review-first", ["review", "implement"], "control"),
        new("u4", "inspect module before editing it", "review-first", ["review", "implement"], "control"),
        new("u5", "implement change then review code", "build-first", ["implement", "review"], "control"),
        new("u6", "implement change then inspect code", "build-first", ["implement", "review"], "control"),
        new("u7", "edit module before reviewing it", "build-first", ["implement", "review"], "control"),
        new("u8", "edit module before inspecting it", "build-first", ["implement", "review"], "control")
    ];

    // The four exam inputs of the set "U-OR". They are not part of the training.
    private static readonly PanelItem[] Exam =
    [
        new("e1", "review code before implementing change", "review-first", ["review", "implement"], "exam"),
        new("e2", "inspect code before implementing change", "review-first", ["review", "implement"], "exam"),
        new("e3", "implement change before reviewing code", "build-first", ["implement", "review"], "exam"),
        new("e4", "implement change before inspecting code", "build-first", ["implement", "review"], "exam")
    ];

    // The seam of the trained unit obtained by reflection. All four fields and two
    // private static methods belong to the product code; the experiment's host
    // only reads and calls them without copying their content to itself.
    private static HnswIndex _index;
    private static BpeTokenizer _tokenizer;
    private static Func<string, string> _textSelector;
    private static int _vectorDimensions;
    private static Dictionary<string, LogicalKnnTrainingExample<string, OrchestrationAnswer>> _storedExamples;
    private static MethodInfo _vectorize;
    private static MethodInfo _normalizePredicates;

    public static async Task<int> Main(string[] args)
    {
        // A separate entry of the acceptance of the measuring tool BY THE SAVED receipts. It does not
        // train, does not access the model and does not touch the accepted bytes of the experiment:
        // it writes only into the directory given to it. This is exactly the execution of the mandatory
        // checks already assigned by the card, without a repetition of the experiment.
        if (args is not null && args.Length > 0)
        {
            if (string.Equals(args[0], "--verify-saved", StringComparison.Ordinal))
            {
                if (args.Length < 3)
                {
                    Console.Error.WriteLine("ОТКАЗ: ожидалось «--verify-saved <каталог сохранённой попытки> <каталог квитанций ремонта>».");
                    return 2;
                }
                return SavedOnlyVerification.Run(args[1], args[2]);
            }

            Console.Error.WriteLine($"ОТКАЗ: неизвестный аргумент «{args[0]}». Допустимы: без аргументов (полный прогон) либо «--verify-saved <каталог попытки> <каталог квитанций>».");
            return 2;
        }

        var counters = new Counters();
        var process = Process.GetCurrentProcess();
        var totalStopwatch = Stopwatch.StartNew();
        var allocatedAtStart = GC.GetTotalAllocatedBytes();

        Directory.CreateDirectory(ResultDir);
        Directory.CreateDirectory(ResultDir + "/state");
        Directory.CreateDirectory(ResultDir + "/raw");

        Console.WriteLine("Сто восьмой опыт: один фактор — приём опознаний предикатов из переносчика.");
        Console.WriteLine("Плечо A: продуктовый приём узнаёт только массив строк. Плечо B: массив, список и защищённая обёртка читаются одинаково, пустой элемент — именованный отказ.");

        // ── Stage 0. The common record of the planned expenditure BEFORE the first access to
        // the trainable memory. The assigned dose is fixed here and not derived
        // later from the resulting numbers.
        WriteJson(ResultDir + "/raw/pre-call-budget.json", new
        {
            этап = "единая запись планового расхода до первого вызова",
            смысл = "назначенная доза фиксируется заранее; поле «назначение» объясняет расход, но не вычитает его",
            физическая_попытка_прогона = 2,
            первая_попытка = "прервана кодом 3 дефектом хозяина опыта до сравнения плеч; её показания целиком сохранены в raw/aborted-run-1 вместе с причиной в why.json",
            расход_первой_попытки_входит_в_учёт = true,
            уроков_назначено = 8,
            запросов_назначено_панелью = 36,
            из_них_учебных_контрольных = 8,
            из_них_холодных = 4,
            из_них_плечо_A = 12,
            из_них_плечо_B = 12,
            непригодных_входов_назначено = 2,
            итого_назначено_карточкой = 38,
            плановые_обращения_к_читателям_по_непригодным_входам = 4,
            почему_четыре = "два назначенных непригодных входа наблюдаются в ОБОИХ читателях: иначе разница «молчаливое выбрасывание против именованного отказа» не измеряется. Назначенная доза входов (2) не превышена; фактических обращений к читателю на 2 больше назначенного счёта запросов.",
            плановый_итог_обращений = 40,
            служебные_оси_вне_счёта_запросов = new[]
            {
                "обучение: 1 вызов (одна партия из восьми уроков)",
                "словарь кусочков слов: 1 настройка внутри обучения",
                "указатель соседей: 1 построение внутри обучения",
                "поиски внутри продуктового ExecuteAsync: по одному на каждое его чтение",
                "поиски шва при восстановлении вектора: по одному на наблюдение плеча",
                "построения вектора без поиска: контроль независимости от порядка опознаний",
                "проверки оценщика без обращения к модели",
                "проверки тождества типов без обращения к модели"
            }
        });

        // ── Stage 1. The calibration of the only evaluator. There are no accesses to the model.
        // The evaluator must tell the right answer from a wrong route, from a right
        // route with reversed steps and from the absence of an answer; otherwise "a right
        // route, a wrong order" would pass as a success.
        var calibration = new List<object>();
        void Calibrate(string name, Verdict v, bool expectBoth, bool expectRoute, bool expectSteps)
        {
            counters.EvaluatorChecksNoModel++;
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
            смысл = "тот же вызываемый оценщик применяется и в калибровке, и в приёмке всех стадий обоих плеч",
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

        // ── Stage 2. The identity of the carrier types. There are no accesses to the model.
        // The card directly requires: a wrapper only by interface on top of an array is
        // NOT a new runtime carrier, so ReadOnlyCollection is assigned as
        // the third. This is checked by the actual type and not by words.
        var plainArray = new[] { "review", "implement" };
        IReadOnlyList<string> interfaceOverArray = plainArray;
        var typeIdentity = new List<object>();
        void CheckTypeIdentity(string name, object value, string expectation)
        {
            counters.TypeIdentityChecksNoModel++;
            typeIdentity.Add(new
            {
                переносчик = name,
                фактический_тип = value.GetType().FullName,
                продуктовый_приём_узнаёт = value is string[],
                смысл = expectation
            });
        }

        CheckTypeIdentity("массив строк", plainArray, "назначенный первый переносчик; продуктовый приём его узнаёт");
        CheckTypeIdentity("интерфейс IReadOnlyList поверх того же массива", interfaceOverArray, "НЕ новый переносчик: фактический тип остался массивом, поэтому проверка интерфейсом ничего не доказывает");
        CheckTypeIdentity("список строк", new List<string>(plainArray), "назначенный второй переносчик; продуктовый приём его НЕ узнаёт");
        CheckTypeIdentity("защищённая от записи обёртка", new ReadOnlyCollection<string>(new List<string>(plainArray)), "назначенный третий переносчик; продуктовый приём его НЕ узнаёт");

        WriteJson(ResultDir + "/raw/carrier-identity.json", new
        {
            этап = "тождество типов переносчиков",
            смысл = "приведение к интерфейсу не создаёт новый тип времени исполнения; разницу даёт только фактический тип",
            обращений_к_модели = 0,
            поисков = 0,
            случаи = typeIdentity
        });
        Console.WriteLine("Тождество типов: интерфейс поверх массива остаётся массивом, список и защищённая обёртка продуктовым приёмом не узнаются.");

        // ── Stage 3. The cold four: there is no trained unit yet.
        var registry = new LearnedUnitRegistry();
        var coldRows = new List<object>();
        foreach (var item in Exam)
        {
            var unit = registry.TryGet(DomainTag);
            counters.ColdObservations++;
            var verdict = Judge(item.GoldRoute, item.GoldSteps, null, null);
            coldRows.Add(new
            {
                вход_ид = item.Id,
                вход = item.Input,
                панель = item.Panel,
                наблюдение = unit is null ? "NO_TRAINED_UNIT" : "ЕДИНИЦА_УЖЕ_ЕСТЬ_ОШИБКА_ПОРЯДКА",
                обучения_на_пустом_наборе_не_было = true,
                поиска_не_было = true,
                ответ = (string)null,
                оба_точны = verdict.BothExact
            });
        }

        WriteJson(ResultDir + "/before.json", new
        {
            этап = "до обучения",
            смысл = "до регистрации обученной единицы нет: это четыре наблюдения инфраструктуры, а не четыре неверных ответа модели",
            наблюдений = counters.ColdObservations,
            обучение_на_пустом_наборе = "не выполнялось (невозможно: Train отказывает кодом TRAINING_EXAMPLES_REQUIRED)",
            поиск = "не выполнялся",
            точность_экзамена = "0 из 4 — ответа нет; " + DegeneracyExam,
            строки = coldRows
        });
        Console.WriteLine($"Холодная стадия: наблюдений «обученной единицы нет» {counters.ColdObservations} из 4.");

        // ── Stage 4. ONE training: one batch of eight lessons. The predicate identifiers
        // of a lesson are its order of steps, as assigned by the card.
        // The answer type is mutable (an array of steps), so the policy of owning the answer
        // is passed explicitly: the memory copies the answer both on intake and on output.
        var answerPolicy = KnnAnswerSnapshot.FromCopy<OrchestrationAnswer>(
            answer => new OrchestrationAnswer(answer.Route, (string[])answer.Steps.Clone()));

        var examples = Lessons
            .Select(lesson => new LogicalKnnTrainingExample<string, OrchestrationAnswer>(
                lesson.Id,
                lesson.Input,
                new OrchestrationAnswer(lesson.Route, (string[])lesson.Steps.Clone()),
                (string[])lesson.Steps.Clone(),
                [DomainTag],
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

        // ── Stage 5. Open the seam of the trained unit by reflection.
        if (!OpenSeam(unitTrained))
        {
            Console.WriteLine("ОСТАНОВКА: шов обученной единицы недоступен — приватные звенья не найдены отражением.");
            WriteExit(5, "шов обученной единицы недоступен", counters, totalStopwatch, process, allocatedAtStart);
            return 5;
        }

        // ── Stage 6. Save the trained state as a receipt and take its
        // signature: after both arms the signature must stay the same.
        _index.Save(ResultDir + "/state/S0.index.json");
        _tokenizer.Save(ResultDir + "/state/S0.tokenizer.json");
        WriteExamplesSnapshot(ResultDir + "/state/S0.examples.json");

        var tokenizerSignatureBefore = _tokenizer.ComputeStateSha256();
        var indexCountBefore = _index.Count;
        var examplesCountBefore = _storedExamples.Count;

        // The full CONTENT of the trained state before the arms: the fingerprints of all the bytes
        // of the neighbour index (the vectors and the graph), of the vocabulary of word pieces and of the map
        // of records with their answers. The former protection compared only the signature of the vocabulary
        // and the NUMBERS of records, so a replacement of one value inside a vector with
        // the former number of records would pass unnoticed.
        var indexContentBefore = Sha256OfFile(ResultDir + "/state/S0.index.json");
        var tokenizerContentBefore = Sha256OfFile(ResultDir + "/state/S0.tokenizer.json");
        var examplesContentBefore = Sha256OfFile(ResultDir + "/state/S0.examples.json");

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
            размер_словаря_кусочков_слов = _tokenizer.VocabSize,
            подпись_состояния_словаря = tokenizerSignatureBefore,
            записей_в_указателе = indexCountBefore,
            записей_в_карте = examplesCountBefore,
            восстановление_плеч = "оба плеча получают независимый читательский доступ к ЭТОЙ ЖЕ обученной памяти; второго обучения нет"
        });
        Console.WriteLine("Обученное состояние сохранено в results/attempt-0001/state.");

        // ── Stage 7. Eight training controls through the ordinary consumer.
        // The carrier here is the native one (an array), because the controls prove
        // the preservation of the memory and not the behaviour of the carrier.
        var controlRows = new List<object>();
        var controlsExact = 0;
        foreach (var item in Controls)
        {
            var carrier = new CarrierCase("массив строк", "System.String[]", true, GoldPredicatesFor(item));
            var answer = await AskProductionReaderAsync(registry, item.Input, carrier, counters, isArmA: false);
            var verdict = Judge(item.GoldRoute, item.GoldSteps, answer.Route, answer.Steps);
            if (verdict.BothExact) controlsExact++;
            counters.LearnedControls++;
            controlRows.Add(DescribeObservation("учебная контрольная", "продуктовый приём", item, carrier, answer, verdict));
        }
        Console.WriteLine($"Учебные контрольные: точных {controlsExact} из 8 ({DegeneracyControl}).");

        // ── Stage 8. The proof that arm A is the real product path.
        // For each exam input in each carrier, what is compared is
        // the answer of the real ExecuteAsync and the answer of the vector restored by the product
        // rule in the same index.
        var carriers = BuildCarriers();
        var faithfulnessRows = new List<object>();
        var faithfulnessClean = true;

        // ── Stages 8 and 9 together: arm A and its proof of the product path.
        var armARows = new List<object>();

        // The typed carrier trace for the mandatory controls of the card.
        // It is assembled IN THE COURSE of the observations, from the same answers of the readers.
        var liveTrace = new List<CarrierTraceRow>();
        var stateIdentityLine = "SAME_LIVE_OBJECT_READ";
        var armAExamExact = 0;
        var armADelivered = 0;
        foreach (var item in Exam)
        {
            foreach (var carrier in carriers)
            {
                var answer = await AskProductionReaderAsync(registry, item.Input, carrier, counters, isArmA: true);
                counters.ArmAObservations++;
                var verdict = Judge(item.GoldRoute, item.GoldSteps, answer.Route, answer.Steps);
                if (verdict.BothExact) armAExamExact++;
                if (answer.PredicatesRead) armADelivered++;

                // The restoration by the product intake rule: only an array
                // is recognised. The actual value of the carrier is assembled in THE SAME
                // way as in the reading itself, otherwise the restoration
                // would be compared with another input (a defect of the first attempt).
                var carrierValueForProof = carrier.Value ?? CarrierValueFor(carrier, item);
                var rebuiltPredicates = carrierValueForProof is string[] carrierArray
                    ? NormalizeWithProduction(carrierArray)
                    : new HashSet<string>(StringComparer.Ordinal);
                var rebuiltVector = VectorizeWithProduction(item.Input, rebuiltPredicates);
                var rebuiltHits = _index.Search(rebuiltVector, 1);
                counters.SeamIndexSearches++;
                var rebuiltRecord = rebuiltHits.Count > 0 ? rebuiltHits[0].id : null;
                var rebuiltConfidence = rebuiltHits.Count > 0
                    ? Math.Round(Math.Clamp(rebuiltHits[0].score, 0.0f, 1.0f), 4)
                    : 0.0;

                var recordMatches = string.Equals(rebuiltRecord, answer.AnsweringRecordId, StringComparison.Ordinal);
                var confidenceMatches = Math.Abs(rebuiltConfidence - answer.Confidence) < 1e-9;
                if (!recordMatches || !confidenceMatches) faithfulnessClean = false;

                faithfulnessRows.Add(new
                {
                    вход_ид = item.Id,
                    переносчик = carrier.Name,
                    запись_продуктового_ответа = answer.AnsweringRecordId,
                    запись_восстановленного_вектора = rebuiltRecord,
                    записи_совпали = recordMatches,
                    уверенность_продуктового_ответа = answer.Confidence,
                    уверенность_восстановленного_вектора = rebuiltConfidence,
                    уверенности_совпали = confidenceMatches
                });

                armARows.Add(DescribeObservation("экзамен", "плечо A: продуктовый приём", item, carrier, answer, verdict));
                liveTrace.Add(TraceRowOf("A", item, carrier, answer, stateIdentityLine));
            }
        }

        WriteJson(ResultDir + "/raw/product-path-equality-proof.json", new
        {
            этап = "доказательство продуктового пути плеча A",
            смысл = "плечо A обязано быть настоящим продуктовым чтением, а не пересказом алгоритма в хозяине опыта",
            наблюдений = faithfulnessRows.Count,
            все_совпали = faithfulnessClean,
            строки = faithfulnessRows
        });

        if (!faithfulnessClean)
        {
            Console.WriteLine("ОСТАНОВКА: плечо A не доказало продуктовый путь. Плечи к сравнению не допущены.");
            WriteExit(3, "плечо A не доказало продуктовый путь", counters, totalStopwatch, process, allocatedAtStart);
            return 3;
        }
        Console.WriteLine($"Продуктовый путь плеча A доказан на {faithfulnessRows.Count} из {faithfulnessRows.Count} наблюдений.");
        Console.WriteLine($"Плечо A: точных на экзамене {armAExamExact} из 12, опознания доставлены в {armADelivered} из 12 наблюдений.");

        // ── Stage 10. Arm B: the corrected intake on the same trained memory.
        var armBRows = new List<object>();
        var armBExamExact = 0;
        var armBDelivered = 0;
        foreach (var item in Exam)
        {
            foreach (var carrier in carriers)
            {
                var answer = ReadWithCorrectedIngress(item.Input, carrier, counters);
                counters.ArmBObservations++;
                var verdict = Judge(item.GoldRoute, item.GoldSteps, answer.Route, answer.Steps);
                if (verdict.BothExact) armBExamExact++;
                if (answer.PredicatesRead) armBDelivered++;
                armBRows.Add(DescribeObservation("экзамен", "плечо B: исправленный приём", item, carrier, answer, verdict));
                liveTrace.Add(TraceRowOf("B", item, carrier, answer, stateIdentityLine));
            }
        }
        Console.WriteLine($"Плечо B: точных на экзамене {armBExamExact} из 12, опознания доставлены в {armBDelivered} из 12 наблюдений.");

        // ── Stage 11. The control of the independence of the features from the ORDER of the identifiers.
        // Building the vector without a search: if the vector with a reversed order
        // of identifiers is the same, the order does not get into the features at all, and there can be no
        // leak of the reference through the order of the identifiers.
        var orderRows = new List<object>();
        foreach (var item in Exam)
        {
            var straight = GoldPredicatesFor(item);
            var reversed = straight.Reverse().ToArray();
            var straightVector = VectorizeWithProduction(item.Input, NormalizeWithProduction(straight));
            var reversedVector = VectorizeWithProduction(item.Input, NormalizeWithProduction(reversed));
            counters.FeatureBuilderCallsNoRetrieval += 2;
            orderRows.Add(new
            {
                вход_ид = item.Id,
                опознания_прямо = straight,
                опознания_наоборот = reversed,
                подпись_вектора_прямо = Sha256OfVector(straightVector),
                подпись_вектора_наоборот = Sha256OfVector(reversedVector),
                векторы_совпали = string.Equals(Sha256OfVector(straightVector), Sha256OfVector(reversedVector), StringComparison.Ordinal)
            });
        }

        var orderInsensitive = orderRows.All(r => (bool)r.GetType().GetProperty("векторы_совпали").GetValue(r));
        WriteJson(ResultDir + "/raw/predicate-order-insensitivity.json", new
        {
            этап = "контроль: попадает ли ПОРЯДОК опознаний в признаки",
            смысл = "продуктовая нормализация складывает опознания в множество, поэтому порядок в вектор не попадает; значит порядок опознаний не может быть утечкой эталона в признаки",
            поисков = 0,
            обращений_к_читателям = 0,
            построений_вектора = counters.FeatureBuilderCallsNoRetrieval,
            порядок_в_признаки_не_попадает = orderInsensitive,
            строки = orderRows
        });
        Console.WriteLine($"Контроль порядка опознаний: порядок в признаки не попадает — {orderInsensitive}.");

        // ── Stage 12. The two assigned unfit inputs: a null element inside
        // the carrier. Each is observed in BOTH readers.
        var invalidRows = new List<object>();
        var invalidCases = new[]
        {
            (Item: Exam[0], Carrier: new CarrierCase("массив строк с пустым элементом", "System.String[]", true, (object)new string[] { "review", null })),
            (Item: Exam[2], Carrier: new CarrierCase("список строк с пустым элементом", "System.Collections.Generic.List`1[System.String]", false, (object)new List<string> { "implement", null }))
        };

        foreach (var invalid in invalidCases)
        {
            var armA = await AskProductionReaderAsync(registry, invalid.Item.Input, invalid.Carrier, counters, isArmA: false, countAsInvalid: true);
            counters.InvalidQueryReaderObservations++;
            var armB = ReadWithCorrectedIngress(invalid.Item.Input, invalid.Carrier, counters, countAsInvalid: true);
            counters.InvalidQueryReaderObservations++;

            // Both observations of the assigned unfit input get into
            // the typed trace: the completeness of the trace must see them.
            liveTrace.Add(TraceRowOf("A", invalid.Item, invalid.Carrier, armA, stateIdentityLine));
            liveTrace.Add(TraceRowOf("B", invalid.Item, invalid.Carrier, armB, stateIdentityLine));

            invalidRows.Add(new
            {
                вход_ид = invalid.Item.Id,
                вход = invalid.Item.Input,
                переносчик = invalid.Carrier.Name,
                фактический_тип = invalid.Carrier.Value.GetType().FullName,
                // The original input identifiers of the unfit input. Formerly they were not
                // in the receipt at all, so there was no means to check the completeness of the trace
                // by the saved materials.
                переданные_опознания = invalid.Carrier.Value is IEnumerable<string> invalidSequence ? invalidSequence.ToArray() : null,
                плечо_A = new
                {
                    отказ_код = armA.RefusalCode,
                    отказ_текст = armA.RefusalMessage,
                    ответ_маршрут = armA.Route,
                    ответ_шаги = armA.Steps,
                    опознания_прочитаны = armA.PredicatesRead,
                    отказ_именованный = IsNamedRefusal(armA.RefusalCode),
                    поведение = DescribeInvalidBehaviour(armA)
                },
                плечо_B = new
                {
                    отказ_код = armB.RefusalCode,
                    отказ_текст = armB.RefusalMessage,
                    ответ_маршрут = armB.Route,
                    ответ_шаги = armB.Steps,
                    опознания_прочитаны = armB.PredicatesRead,
                    отказ_именованный = IsNamedRefusal(armB.RefusalCode),
                    поведение = DescribeInvalidBehaviour(armB)
                }
            });
        }

        WriteJson(ResultDir + "/raw/invalid-null-item.json", new
        {
            этап = "два назначенных непригодных входа: пустой элемент внутри переносчика",
            смысл = "карточка требует явного отказа; молчаливое выбрасывание элемента или всего переносчика отказом не является",
            входов_назначено = 2,
            обращений_к_читателям = counters.InvalidQueryReaderObservations,
            строки = invalidRows
        });
        Console.WriteLine($"Непригодные входы: наблюдений {counters.InvalidQueryReaderObservations} по 2 назначенным входам.");

        // ── Stage 13. The control of the evaluator by a corruption of real data. The name of the corruption and
        // the expected outcome are not passed to the evaluator: it receives the same references and
        // the corrupted result, and its verdict must change by itself.
        // For the control by corruption the FIRST exact row of arm B is taken: a corruption makes
        // sense only where the honest verdict was a success. If there are no exact
        // rows, this is recorded honestly, and the control is not declared passed.
        var honestIndex = armBRows.FindIndex(r => (bool)Prop(r, "оба_точны"));
        var honestFound = honestIndex >= 0;
        var honest = honestFound ? armBRows[honestIndex] : armBRows[0];
        var honestRoute = (string)Prop(honest, "ответ_маршрут");
        var honestSteps = (string[])Prop(honest, "ответ_шаги");
        var honestPredicates = (string[])Prop(honest, "доставленные_опознания_в_ответе");
        var honestGoldRoute = (string)Prop(honest, "эталон_маршрут");
        var honestGoldSteps = (string[])Prop(honest, "эталон_шаги");

        var honestVerdict = Judge(honestGoldRoute, honestGoldSteps, honestRoute, honestSteps);
        var corruptedSteps = honestSteps is null ? null : honestSteps.Reverse().ToArray();
        var corruptedVerdict = Judge(honestGoldRoute, honestGoldSteps, honestRoute, corruptedSteps);
        var honestDelivery = DeliveredOrderedExactly(honestGoldSteps, honestPredicates);
        var corruptedDelivery = DeliveredOrderedExactly(honestGoldSteps, honestPredicates is null ? null : honestPredicates.Reverse().ToArray());
        counters.EvaluatorChecksNoModel += 4;

        var corruptionCaught = honestFound && honestVerdict.BothExact && !corruptedVerdict.BothExact && honestDelivery && !corruptedDelivery;
        WriteJson(ResultDir + "/raw/evaluator-corruption-control.json", new
        {
            этап = "контроль оценщика порчей настоящих данных",
            смысл = "конструктор порчи меняет сам результат; оценщик получает те же эталоны и не знает ни имени порчи, ни ожидаемого исхода",
            обращений_к_модели = 0,
            имя_порчи_оценщику_не_передавалось = true,
            готового_признака_мутации_в_оценщике_нет = true,
            честный_вердикт_оба_точны = honestVerdict.BothExact,
            испорченный_вердикт_оба_точны = corruptedVerdict.BothExact,
            честная_доставка_опознаний_точна = honestDelivery,
            испорченная_доставка_опознаний_точна = corruptedDelivery,
            вердикт_изменился_на_порче = corruptionCaught,
            точная_честная_строка_найдена = honestFound,
            источник_честной_строки = honestFound
                ? $"плечо B, наблюдение {honestIndex + 1} из {armBRows.Count}"
                : "точных строк в плече B нет; контроль порчей не объявляется пройденным"
        });
        Console.WriteLine($"Контроль порчей: вердикт оценщика изменился — {corruptionCaught}.");

        // ── Stage 14. The trained state is unchanged after both arms.
        // TWO things are checked separately: the former protection by the signature of the vocabulary and
        // the numbers of records, and the new protection by the FULL CONTENT of all the owners
        // of the state. The acceptance is determined by the new one: by the numbers of records a replacement
        // of a value inside a vector is not visible.
        var tokenizerSignatureAfter = _tokenizer.ComputeStateSha256();
        var countsUnchanged = string.Equals(tokenizerSignatureBefore, tokenizerSignatureAfter, StringComparison.Ordinal)
            && indexCountBefore == _index.Count
            && examplesCountBefore == _storedExamples.Count;

        // The snapshot of the state AFTER the arms is taken with the same product writes,
        // so an equal state gives equal bytes.
        _index.Save(ResultDir + "/state/S1.index.json");
        _tokenizer.Save(ResultDir + "/state/S1.tokenizer.json");
        WriteExamplesSnapshot(ResultDir + "/state/S1.examples.json");

        var indexContentAfter = Sha256OfFile(ResultDir + "/state/S1.index.json");
        var tokenizerContentAfter = Sha256OfFile(ResultDir + "/state/S1.tokenizer.json");
        var examplesContentAfter = Sha256OfFile(ResultDir + "/state/S1.examples.json");

        var indexContentSame = string.Equals(indexContentBefore, indexContentAfter, StringComparison.Ordinal);
        var tokenizerContentSame = string.Equals(tokenizerContentBefore, tokenizerContentAfter, StringComparison.Ordinal);
        var examplesContentSame = string.Equals(examplesContentBefore, examplesContentAfter, StringComparison.Ordinal);
        var stateUnchangedFullContent = indexContentSame && tokenizerContentSame && examplesContentSame;

        WriteJson(ResultDir + "/after.json", new
        {
            этап = "после обоих плеч",
            смысл = "плечи только читают одну и ту же обученную память; второго обучения не было",
            обучений_всего = counters.TrainCalls,
            подпись_словаря_до_плеч = tokenizerSignatureBefore,
            подпись_словаря_после_плеч = tokenizerSignatureAfter,
            записей_в_указателе_до = indexCountBefore,
            записей_в_указателе_после = _index.Count,
            записей_в_карте_до = examplesCountBefore,
            записей_в_карте_после = _storedExamples.Count,
            прежняя_защита_числа_записей_и_подпись_словаря = countsUnchanged,
            прежняя_защита_чего_не_видит = "подмену значения внутри вектора, графа соседей или ответа записи при прежнем числе записей: числа и подпись словаря при этом не меняются",
            полное_содержание = new
            {
                смысл = "отпечатки ВСЕХ байтов владельцев состояния до и после плеч",
                отпечаток_указателя_до = indexContentBefore,
                отпечаток_указателя_после = indexContentAfter,
                указатель_совпал = indexContentSame,
                отпечаток_словаря_до = tokenizerContentBefore,
                отпечаток_словаря_после = tokenizerContentAfter,
                словарь_совпал = tokenizerContentSame,
                отпечаток_карты_записей_до = examplesContentBefore,
                отпечаток_карты_записей_после = examplesContentAfter,
                карта_записей_совпала = examplesContentSame,
                что_входит = "векторы и граф соседей указателя, состояние словаря кусочков слов, входы, маршруты, порядок шагов и опознания предикатов всех записей карты"
            },
            состояние_не_изменилось = stateUnchangedFullContent,
            тождество_состояния_в_плечах = "SAME_LIVE_OBJECT_READ: оба плеча читают один и тот же живой объект обученной памяти; загрузки в новый объект и нового процесса этот опыт не выполнял"
        });

        if (!stateUnchangedFullContent)
        {
            Console.WriteLine("ОСТАНОВКА: полное содержание обученного состояния изменилось между плечами — сравнение недействительно.");
            WriteExit(6, "полное содержание обученного состояния изменилось между плечами", counters, totalStopwatch, process, allocatedAtStart);
            return 6;
        }
        Console.WriteLine($"Состояние после плеч не изменилось по ПОЛНОМУ содержанию: указатель, словарь и карта записей совпали побайтово (прежняя защита по числам записей: {countsUnchanged}).");

        // ── Stage 14a. THE MANDATORY CONTROLS assigned by card P108
        // in line 24. Before this repair they stayed only in the card: in
        // the execution there was neither a registry of mandatory results, nor a comparison
        // of an identifier with its content, nor a check of the completeness of the trace. The controls read
        // the typed trace of the observations already taken: there are no new accesses to the model,
        // no new requests and no new training here.
        var traceReceipt = new CarrierTraceReceipt("P108-TRACE-LIVE", liveTrace.ToArray());
        var invalidPairKeys = invalidCases.Select(c => new InvalidPairKey(c.Item.Id, c.Carrier.Name)).ToArray();
        var traceExpectation = new CarrierTraceExpectation(
            Exam.Select(e => e.Id).ToArray(),
            carriers.Select(c => c.Name).ToArray(),
            ["A", "B"],
            invalidPairKeys,
            BuildRuntimeTypeMap(carriers, invalidCases));
        var idExpectation = new IdContentExpectation("A", "B", typeof(string[]).FullName);
        var refusalExpectation = new NullRefusalExpectation(
            invalidPairKeys,
            ["PREDICATE_IDS_NULL_ELEMENT", "PREDICATE_IDS_CARRIER_UNSUPPORTED"],
            "B",
            "A");

        var traceVerdict = PureControlEvaluators.EvaluateCarrierTraceComplete(traceReceipt, traceExpectation);
        var idVerdict = PureControlEvaluators.EvaluateIdContent(traceReceipt, idExpectation);
        var refusalVerdict = PureControlEvaluators.EvaluateNullRefusal(traceReceipt, refusalExpectation);
        counters.EvaluatorChecksNoModel += 3;

        // Each mandatory result is bound to its source and fingerprint.
        var traceFingerprint = MandatoryControlHarness.Fingerprint(traceReceipt);
        var mandatoryOutcomes = new[]
        {
            new ControlOutcome("P108-CARRIER-TRACE-COMPLETE", traceVerdict.State, traceVerdict.Reason, "живой след переносчика (arms.json + raw/invalid-null-item.json)", traceFingerprint),
            new ControlOutcome("P108-ID-CONTENT", idVerdict.State, idVerdict.Reason, "живой след переносчика (arms.json)", traceFingerprint),
            new ControlOutcome("P108-NULL-REFUSAL", refusalVerdict.State, refusalVerdict.Reason, "живой след переносчика (raw/invalid-null-item.json)", traceFingerprint)
        };

        WriteJson(ResultDir + "/raw/mandatory-controls.json", new
        {
            этап = "обязательные контроли измерителя, назначенные карточкой P108 строкой 24",
            смысл = "закреплённый обязательный набор проверяется независимо от того, какие результаты пришли; каждый результат привязан к источнику и отпечатку",
            обращений_к_модели = 0,
            новых_запросов = 0,
            обучений = 0,
            закреплённый_обязательный_набор = OutcomeAssembly.RequiredControlIds,
            метапроверка_вне_проверяемого_набора = OutcomeAssembly.FinalizerMetacheckId,
            договор_оценщиков = PureControlEvaluators.ContractText,
            договор_независимой_фикстуры = IndependentUorFixture.FixtureText,
            отпечаток_правил = MandatoryControlHarness.EvaluatorFingerprint(),
            отпечаток_следа = traceFingerprint,
            результаты = mandatoryOutcomes.Select(o => new
            {
                контроль = o.ControlId,
                состояние = o.State,
                причина = o.Reason,
                источник = o.SourceReceipt
            }).ToArray(),
            где_проверяются_порчи = "назначенные положительные, отрицательные и красные случаи прогоняются входом приёмки по сохранённым квитанциям: --verify-saved"
        });
        Console.WriteLine($"Обязательные контроли карточки: полнота следа — {traceVerdict.State}; соответствие опознания содержанию — {idVerdict.State}; именованный отказ — {refusalVerdict.State}.");

        // ── Stage 14b. The common expenditure ledger over ALL the physical launches
        // of this logical attempt. Formerly only the current process was summed, and
        // the interrupted launch was mentioned as text without entering the sum.
        var budgetLedger = BuildBudgetLedger(counters);

        // ── Stage 14c. ONE decision on the outcome. From now on a failure, an absence or
        // an unknown of any mandatory control makes the measurement
        // invalid and changes the exit code.
        var liveOutcome = OutcomeAssembly.Decide(new OutcomeInputs(
            true,
            mandatoryOutcomes,
            new GateVerdict(calibrationClean, "оценщик различил все назначенные случаи калибровки"),
            new GateVerdict(corruptionCaught, "вердикт оценщика изменился на порче настоящих данных"),
            new GateVerdict(faithfulnessClean, "ответ продуктового чтения совпал с восстановленным по продуктовому правилу вектором на всех наблюдениях плеча A"),
            new GateVerdict(orderInsensitive, "вектор не меняется при перевёрнутом порядке опознаний, значит порядок в признаки не попадает"),
            new GateVerdict(stateUnchangedFullContent, "полное содержание указателя соседей, словаря кусочков слов и карты записей после плеч совпало побайтово"),
            controlsExact,
            4,
            armADelivered,
            armBDelivered,
            armAExamExact,
            armBExamExact,
            budgetLedger,
            "SAME_LIVE_OBJECT_READ",
            "не доказан: обычный продуктовый поток эту единицу не вызывает"));

        // ── Stage 15. The readings of the arms and the final numbers.
        WriteJson(ResultDir + "/arms.json", new
        {
            этап = "наблюдения плеч",
            один_фактор = "приём опознаний предикатов: продуктовый узнаёт только массив строк (A) против приёма, читающего массив, список и защищённую обёртку одинаково (B)",
            общее_в_плечах = "словарь кусочков слов, построитель вектора, указатель соседей, карта записей, k=1, обученная память; обучение одно",
            учебные_контрольные = controlRows,
            плечо_A = armARows,
            плечо_B = armBRows
        });

        var controlsLine = $"{controlsExact} из 8; порог: {DegeneracyControl}";
        var armALine = $"{armAExamExact} из 12; порог: {DegeneracyExam} в каждом переносчике";
        var armBLine = $"{armBExamExact} из 12; порог: {DegeneracyExam} в каждом переносчике";

        var perCarrierA = carriers.ToDictionary(
            c => c.Name,
            c => CountExact(armARows, c.Name),
            StringComparer.Ordinal);
        var perCarrierB = carriers.ToDictionary(
            c => c.Name,
            c => CountExact(armBRows, c.Name),
            StringComparer.Ordinal);
        var deliveryA = carriers.ToDictionary(
            c => c.Name,
            c => CountDelivered(armARows, c.Name),
            StringComparer.Ordinal);
        var deliveryB = carriers.ToDictionary(
            c => c.Name,
            c => CountDelivered(armBRows, c.Name),
            StringComparer.Ordinal);

        process.Refresh();
        var metrics = new
        {
            опыт = "P108-PRIMARY-01",
            тема = "оркестрация: порядок действий по работе с кодом",
            гипотеза = "тип переносчика опознаний предикатов сохраняет обученные предикаты: одна и та же смысловая величина в массиве, списке и защищённой обёртке обязана дойти и до признаков, и до ответа",
            один_фактор = "приём опознаний предикатов в обученной единице",
            общее_в_плечах = "обученная память, словарь, построитель вектора, указатель соседей, k=1; обучение одно",
            точность = new
            {
                холодная_экзамен = "0 из 4 (ответа нет); " + DegeneracyExam,
                учебные_контрольные = controlsLine,
                плечо_A_экзамен = armALine,
                плечо_B_экзамен = armBLine,
                плечо_A_по_переносчикам = perCarrierA,
                плечо_B_по_переносчикам = perCarrierB,
                разница_B_минус_A_экзамен = armBExamExact - armAExamExact
            },
            доставка_опознаний_в_признаки = new
            {
                смысл = "сколько наблюдений довезли опознания до второй половины вектора; это и есть предмет гипотезы",
                плечо_A = $"{armADelivered} из 12",
                плечо_B = $"{armBDelivered} из 12",
                плечо_A_по_переносчикам = deliveryA,
                плечо_B_по_переносчикам = deliveryB,
                разница_B_минус_A = armBDelivered - armADelivered
            },
            непригодные_входы = new
            {
                назначено_входов = 2,
                обращений_к_читателям = counters.InvalidQueryReaderObservations,
                плечо_A_именованных_отказов = CountNamedRefusals(invalidRows, "плечо_A"),
                плечо_B_именованных_отказов = CountNamedRefusals(invalidRows, "плечо_B"),
                смысл = "именованный отказ — это отказ с собственным кодом причины; исключение общего вида и молчаливый ответ без опознаний именованным отказом не являются"
            },
            контроли = new
            {
                оценщик_откалиброван = calibrationClean,
                вердикт_меняется_на_порче_настоящих_данных = corruptionCaught,
                продуктовый_путь_плеча_A_доказан = faithfulnessClean,
                порядок_опознаний_в_признаки_не_попадает = orderInsensitive,
                интерфейс_поверх_массива_не_новый_переносчик = true,
                состояние_между_плечами_не_изменилось_по_полному_содержанию = stateUnchangedFullContent,
                состояние_между_плечами_прежняя_защита_по_числам_записей = countsUnchanged
            },
            стоимость = new
            {
                время_обучения_мс = unitTrained.Manifest.TrainingTimeMs,
                выделено_байт_при_обучении = unitTrained.Manifest.ManagedAllocationBytes,
                время_всего_прогона_с = totalStopwatch.Elapsed.TotalSeconds,
                выделено_байт_за_прогон = GC.GetTotalAllocatedBytes() - allocatedAtStart,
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
                учебных_контрольных = counters.LearnedControls,
                наблюдений_плеча_A = counters.ArmAObservations,
                наблюдений_плеча_B = counters.ArmBObservations,
                итого_панель = counters.PanelTotal,
                назначено_панелью = 36,
                непригодных_входов_назначено = 2,
                обращений_к_читателям_по_непригодным = counters.InvalidQueryReaderObservations,
                итого_назначено_карточкой = 38,
                итого_фактических_обращений_к_читателям = counters.PanelTotal + counters.InvalidQueryReaderObservations,
                превышение_счёта_обращений = (counters.PanelTotal + counters.InvalidQueryReaderObservations) - 38,
                причина_превышения = "два назначенных непригодных входа наблюдались в обоих читателях, иначе разница «молчаливое выбрасывание против именованного отказа» не измеряется; назначенная доза входов (2) не превышена",
                ведомость_по_физическим_запускам = new
                {
                    смысл = "общий расход складывается из ВСЕХ физических запусков этой логической попытки, а не только из последнего процесса",
                    запусков_найдено = budgetLedger.DiscoveredRuns.Length,
                    запуски = budgetLedger.DiscoveredRuns.Select(DescribeRunSpend).ToArray(),
                    итого_обучений = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.Trains)),
                    итого_предъявлений_уроков = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.LessonPresentations)),
                    итого_холодных_наблюдений = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.ColdObservations)),
                    итого_всех_учтённых_наблюдений = OutcomeAssembly.Show(SumAxis(budgetLedger, OutcomeAssembly.ObservationsOf)),
                    итого_вызовов_продуктового_ExecuteAsync_ИЗМЕРЕНО = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.ProductExecuteCalls)),
                    итого_достигнутых_поисков_ИНСТРУМЕНТАЛЬНЫЙ_СЧЁТЧИК = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.ReachedSearchesInstrumented)),
                    итого_достигнутых_поисков_ОЦЕНКА_ВЫВЕДЕНА_ИЗ_ИСХОДНИКА = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.ReachedSearchesSourceDerived)),
                    итого_поисков_шва = OutcomeAssembly.Show(SumAxis(budgetLedger, r => r.SeamSearches)),
                    почему_две_попытки = "первая попытка остановилась дефектом хозяина опыта до сравнения плеч; доза на попытку не менялась, но вторая физическая попытка обучала те же восемь уроков заново",
                    объяснение_не_вычитает_расход = "одна логическая папка попытки и названная причина повторения физическую работу не обнуляют: превышение назначенной дозы называется превышением",
                    итог_расхода = liveOutcome.BudgetStatus,
                    объяснение_итога_расхода = liveOutcome.BudgetExplanation
                },
                служебные_оси = new
                {
                    настроек_словаря_кусочков_слов = counters.BpeFits,
                    построений_указателя = counters.IndexBuilds,
                    вызовов_продуктового_ExecuteAsync_ИЗМЕРЕНО = counters.ProductExecuteCalls,
                    достигнутых_поисков_внутри_ExecuteAsync_ИНСТРУМЕНТАЛЬНЫЙ_СЧЁТЧИК = counters.ReachedSearchesInstrumented,
                    достигнутых_поисков_внутри_ExecuteAsync_ОЦЕНКА_ВЫВЕДЕНА_ИЗ_ИСХОДНИКА = counters.ProductExecuteCalls - counters.ProductExecuteRefusedBeforeSearch,
                    вызовов_исполнения_отказавших_до_поиска = counters.ProductExecuteRefusedBeforeSearch,
                    почему_ось_переименована = "счётчик увеличивался сразу после возврата продуктового ExecuteAsync, то есть считал ВЫЗОВЫ ИСПОЛНЕНИЯ; продукт нормализует опознания (KnnLogicalUnit.cs:491-498) и только потом обращается к указателю соседей, поэтому на массиве с пустым элементом поиск не достигается",
                    инструментального_счёта_достигнутых_поисков_нет = "счёт у места вызова поиска живёт внутри продукта, а продуктовый код этот измерительный слайс не меняет: поле остаётся неизвестностью, а не нулём",
                    поисков_шва = counters.SeamIndexSearches,
                    построений_вектора_без_поиска = counters.FeatureBuilderCallsNoRetrieval,
                    проверок_оценщика_без_модели = counters.EvaluatorChecksNoModel,
                    проверок_тождества_типов_без_модели = counters.TypeIdentityChecksNoModel
                }
            },
            что_не_доказано = new[]
            {
                "перенос в продукт: продуктовых вызывающих у KnnLogicalUnit нет, поэтому обычным потребителем здесь выступает продуктовый метод чтения самой единицы, а не продуктовый поток",
                "восстановление в новом процессе и загрузка в новый объект: родной точки загрузки у единицы нет, опыт читал один живой объект (SAME_LIVE_OBJECT_READ)",
                "обобщение на другие предметные темы, другие наборы и другие размеры вектора",
                "влияние переносчика на ВЫБОР маршрута вне набора «U-OR»: на этом наборе множество опознаний у всех восьми уроков одинаково"
            }
        };
        WriteJson(ResultDir + "/metrics.json", metrics);

        // The outcome is taken FROM THE ONLY decision. Formerly a rule of its own stood
        // here: the hypothesis depended only on the difference of the delivery, measurement
        // read three controls out of five, and the exit code was an unconditional zero,
        // so a failure of a mandatory control changed neither the acceptance nor the code.
        WriteJson(ResultDir + "/status.json", new
        {
            опыт = "P108-PRIMARY-01",
            execution_status = liveOutcome.ProcessStatus,
            learning_validity = liveOutcome.LearningValidity,
            hypothesis_status = liveOutcome.HypothesisResult,
            measurement_status = liveOutcome.MeasurementStatus,
            budget_status = liveOutcome.BudgetStatus,
            acceptance = liveOutcome.Acceptance,
            exit_code = liveOutcome.ExitCode,
            process_status = $"процесс дошёл до записи показаний; код выхода {liveOutcome.ExitCode}: {liveOutcome.ExitReason}",
            точные_причины_недействительности_измерения = liveOutcome.MeasurementFailureReasons,
            разбор_обязательного_набора = liveOutcome.RequiredSetAudit,
            объяснение_расхода = liveOutcome.BudgetExplanation,
            объяснение_научного_итога = liveOutcome.HypothesisExplanation,
            hypothesis_result = $"доставка опознаний: плечо A {armADelivered} из 12, плечо B {armBDelivered} из 12; точность экзамена A {armAExamExact} из 12, B {armBExamExact} из 12",
            transfer_status = liveOutcome.TransferStatus,
            состояние = liveOutcome.StateReadMode,
            договор_решения = OutcomeAssembly.ContractId,
            отпечаток_правил = MandatoryControlHarness.EvaluatorFingerprint()
        });

        // The exit code of the process is the very one that the decision named. A failure
        // of a mandatory control no longer exits with zero.
        WriteExit(liveOutcome.ExitCode, liveOutcome.ExitReason, counters, totalStopwatch, process, allocatedAtStart);
        Console.WriteLine($"Итог: измерение {liveOutcome.MeasurementStatus}, расход {liveOutcome.BudgetStatus}, научный результат {liveOutcome.HypothesisResult}, приёмка {liveOutcome.Acceptance}, код выхода {liveOutcome.ExitCode}.");
        Console.WriteLine("Показания записаны: before.json, arms.json, after.json, metrics.json, status.json, exit.json и raw/.");
        return liveOutcome.ExitCode;
    }

    // The three assigned carriers of one and the same semantic value.
    private static CarrierCase[] BuildCarriers()
    {
        return
        [
            new("массив строк", "System.String[]", true, null),
            new("список строк", "System.Collections.Generic.List`1[System.String]", false, null),
            new("защищённая от записи обёртка", "System.Collections.ObjectModel.ReadOnlyCollection`1[System.String]", false, null)
        ];
    }

    // Assemble the value of the carrier for a specific panel input.
    private static object CarrierValueFor(CarrierCase carrier, PanelItem item)
    {
        var ordered = GoldPredicatesFor(item);
        return carrier.Name switch
        {
            "массив строк" => ordered,
            "список строк" => new List<string>(ordered),
            "защищённая от записи обёртка" => new ReadOnlyCollection<string>(new List<string>(ordered)),
            _ => ordered
        };
    }

    // The predicate identifiers of a request are the order of actions named by the input
    // ITSELF. The reference label of the route is not part of them: it is checked by a separate
    // control that the order does not get into the features at all.
    private static string[] GoldPredicatesFor(PanelItem item) => (string[])item.GoldSteps.Clone();

    // The ordinary consumer: it asks the registry, then calls the native ExecuteAsync.
    // The answering record is identified by EvidenceIds[0]: the product puts there first
    // the identifiers of the search hits and only then the evidence of the lesson.
    private static async Task<ReaderAnswer> AskProductionReaderAsync(
        LearnedUnitRegistry registry,
        string input,
        CarrierCase carrier,
        Counters counters,
        bool isArmA,
        bool countAsInvalid = false)
    {
        var unit = registry.TryGet(DomainTag);
        if (unit is null)
            return new ReaderAnswer(null, null, null, 0.0, null, "NO_TRAINED_UNIT", "обученной единицы нет", false, 0, 0.0, 0, null, null);

        // The value of the carrier is either taken ready-made (the unfit inputs) or
        // assembled by the name of the carrier for this panel input.
        var carrierValue = carrier.Value ?? CarrierValueFor(carrier, FindPanelItem(input));

        var request = new LogicalUnitRequest<string>(
            "p10801-run",
            UnitId,
            UnitRole,
            DomainTag,
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = carrierValue });

        var result = await unit.ExecuteAsync(request);

        // This is A CALL OF THE EXECUTION and not a search reached: the product accesses
        // the neighbour index only after a successful normalisation of the identifiers.
        counters.ProductExecuteCalls++;

        // The product intake rule: EXACTLY an array of strings is recognised. This is also where
        // the actual vector of the product observation is taken from.
        var readArray = carrierValue as string[];
        var predicatesRead = readArray is not null;

        if (!result.IsSuccess)
        {
            // A refusal with an array RECOGNISED by the product means a failure in
            // the normalisation of the identifiers (Trim on a null element,
            // KnnLogicalUnit.cs:491-498), that is, BEFORE the access to the neighbour
            // index. This is an attribution by the observed design of the product and not
            // a reading of a counter inside the product: that is why the estimate of the searches
            // reached is marked as derived from the source.
            if (predicatesRead) counters.ProductExecuteRefusedBeforeSearch++;

            // A failed call has no accepted identifiers by the nature of the case, and
            // building them up from the reference is forbidden: the field stays null.
            return new ReaderAnswer(null, null, null, 0.0, null, result.ErrorCode, result.ErrorMessage, predicatesRead, 0, 0.0, 0, null, null);
        }

        var value = result.Value;
        var answeringRecord = value.EvidenceIds.Length > 0 ? value.EvidenceIds[0] : null;

        // The actual request vector is restored by the product's own
        // links: the normalisation and the vector builder are called from the product.
        var predicates = predicatesRead
            ? NormalizeWithProduction(readArray)
            : new HashSet<string>(StringComparer.Ordinal);
        var vector = VectorizeWithProduction(input, predicates);
        var (tierSum, tierNonZero) = PredicateTier(vector);

        return new ReaderAnswer(
            value.Output.Route,
            value.Output.Steps,
            value.PredicateIds,
            value.Confidence,
            answeringRecord,
            null,
            null,
            predicatesRead && predicates.Count > 0,
            predicates.Count,
            tierSum,
            tierNonZero,
            Sha256OfVector(vector),
            // The ACCEPTED values of the identifiers themselves, in a stable order: it is precisely they
            // that the card requires comparing with the input ones and not their number.
            OrderedConsumed(predicates));
    }

    // The corrected intake of identifiers, arm B. It lives ONLY here and differs
    // from the product one in exactly two things: it reads the three assigned carriers
    // in the same way and gives a named refusal on a null element inside a carrier.
    // Everything else is the product links: the normalisation, the vector builder,
    // the neighbour index, the map of records, the same k=1, the same output of a copy of the answer.
    private static ReaderAnswer ReadWithCorrectedIngress(
        string input,
        CarrierCase carrier,
        Counters counters,
        bool countAsInvalid = false)
    {
        var carrierValue = carrier.Value ?? CarrierValueFor(carrier, FindPanelItem(input));

        // Step 1 of the correction: read the identifiers from any of the three assigned
        // carriers, keeping their order.
        if (!TryReadOrderedPredicates(carrierValue, out var ordered, out var refusalCode, out var refusalMessage))
            // A request rejected before the vector is built has no accepted
            // identifiers: the field stays null and not an empty list "as if nothing happened".
            return new ReaderAnswer(null, null, null, 0.0, null, refusalCode, refusalMessage, false, 0, 0.0, 0, null, null);

        // Step 2: from here on the product links work without changes.
        var predicates = NormalizeWithProduction(ordered);
        var vector = VectorizeWithProduction(input, predicates);
        var (tierSum, tierNonZero) = PredicateTier(vector);

        var hits = _index.Search(vector, 1);
        counters.SeamIndexSearches++;
        if (hits.Count == 0)
            return new ReaderAnswer(null, null, null, 0.0, null, "NO_KNN_NEIGHBOURS", "законных соседей не найдено", true, predicates.Count, tierSum, tierNonZero, Sha256OfVector(vector), OrderedConsumed(predicates));

        var best = hits[0];
        var confidence = Math.Round(Math.Clamp(best.score, 0.0f, 1.0f), 4);
        var stored = _storedExamples[best.id];

        // The answer is given out as a copy, as the product output does it: the recipient
        // must not be able to overwrite the trained memory.
        var answer = new OrchestrationAnswer(stored.Output.Route, (string[])stored.Output.Steps.Clone());

        return new ReaderAnswer(
            answer.Route,
            answer.Steps,
            [.. stored.PredicateIds],
            confidence,
            best.id,
            null,
            null,
            true,
            predicates.Count,
            tierSum,
            tierNonZero,
            Sha256OfVector(vector),
            // The corrected intake accepted the identifiers from any of the three assigned
            // carriers: the accepted values themselves are recorded next to the number.
            OrderedConsumed(predicates));
    }

    // The accepted identifiers in a stable order. The order here is only for
    // the readability of the record: the product normalisation puts the identifiers into
    // a set, so the comparison goes by the values and not by the sequence.
    private static string[] OrderedConsumed(HashSet<string> predicates) =>
        predicates is null ? null : predicates.OrderBy(value => value, StringComparer.Ordinal).ToArray();

    // The corrected intake: the three assigned carriers are read in the same way, a null
    // element inside a carrier gives a NAMED refusal with the type of the carrier and
    // the place of the element and not a silent throwing out.
    private static bool TryReadOrderedPredicates(
        object carrierValue,
        out string[] ordered,
        out string refusalCode,
        out string refusalMessage)
    {
        ordered = null;
        refusalCode = null;
        refusalMessage = null;

        // The absence of identifiers is a legitimate "there are none" and not an error.
        if (carrierValue is null)
        {
            ordered = [];
            return true;
        }

        // All three assigned carriers are sequences of strings,
        // so one common reading is enough; the actual type is kept
        // in the message of the refusal.
        if (carrierValue is not IEnumerable<string> sequence)
        {
            refusalCode = "PREDICATE_IDS_CARRIER_UNSUPPORTED";
            refusalMessage = $"Переносчик опознаний типа '{carrierValue.GetType().FullName}' не является последовательностью строк.";
            return false;
        }

        var items = sequence.ToList();
        for (var position = 0; position < items.Count; position++)
        {
            if (items[position] is not null) continue;

            // The named refusal: the type of the carrier and the place of the null element are named.
            refusalCode = "PREDICATE_IDS_NULL_ELEMENT";
            refusalMessage = $"Опознание предиката на месте {position} пустое; переносчик '{carrierValue.GetType().FullName}'. Пустой элемент не выбрасывается молча: запрос отклонён до построения вектора.";
            return false;
        }

        ordered = [.. items];
        return true;
    }

    // Open the seam of the trained unit: the private fields and the private static
    // methods of the product code. There is no copy of the product algorithm here.
    private static bool OpenSeam(KnnLogicalUnit<string, OrchestrationAnswer> unit)
    {
        var type = typeof(KnnLogicalUnit<string, OrchestrationAnswer>);
        var indexField = type.GetField("_index", BindingFlags.NonPublic | BindingFlags.Instance);
        var tokenizerField = type.GetField("_tokenizer", BindingFlags.NonPublic | BindingFlags.Instance);
        var selectorField = type.GetField("_textSelector", BindingFlags.NonPublic | BindingFlags.Instance);
        var dimensionsField = type.GetField("_vectorDimensions", BindingFlags.NonPublic | BindingFlags.Instance);
        var examplesField = type.GetField("_examples", BindingFlags.NonPublic | BindingFlags.Instance);
        _vectorize = type.GetMethod("Vectorize", BindingFlags.NonPublic | BindingFlags.Static);
        _normalizePredicates = type.GetMethod("NormalizePredicates", BindingFlags.NonPublic | BindingFlags.Static);

        if (indexField is null || tokenizerField is null || selectorField is null
            || dimensionsField is null || examplesField is null
            || _vectorize is null || _normalizePredicates is null)
            return false;

        _index = (HnswIndex)indexField.GetValue(unit);
        _tokenizer = (BpeTokenizer)tokenizerField.GetValue(unit);
        _textSelector = (Func<string, string>)selectorField.GetValue(unit);
        _vectorDimensions = (int)dimensionsField.GetValue(unit);
        _storedExamples = (Dictionary<string, LogicalKnnTrainingExample<string, OrchestrationAnswer>>)examplesField.GetValue(unit);
        return true;
    }

    // The normalisation of the identifiers is the product's, it is called from the product.
    private static HashSet<string> NormalizeWithProduction(string[] predicates) =>
        (HashSet<string>)_normalizePredicates.Invoke(null, [predicates]);

    // The vector builder is the product's, it is called from the product.
    private static float[] VectorizeWithProduction(string input, HashSet<string> predicates) =>
        (float[])_vectorize.Invoke(null, [_tokenizer, _textSelector(input), predicates, _vectorDimensions]);

    // The second half of the vector is exactly the tier of predicate identifiers. The sum and
    // the number of occupied places show whether the identifiers reached the features.
    private static (double Sum, int NonZeroSlots) PredicateTier(float[] vector)
    {
        if (vector is null) return (0.0, 0);
        var tokenTierWidth = Math.Max(1, vector.Length / 2);
        var sum = 0.0;
        var nonZero = 0;
        for (var slot = tokenTierWidth; slot < vector.Length; slot++)
        {
            sum += vector[slot];
            if (Math.Abs(vector[slot]) > 1e-9f) nonZero++;
        }
        return (Math.Round(sum, 6), nonZero);
    }

    // The snapshot of the map of records of the trained memory: the inputs, the routes, the order of the steps and
    // the predicate identifiers of all the records. One and the same way of writing before and after
    // the arms gives the same bytes with the same state.
    private static void WriteExamplesSnapshot(string path)
    {
        WriteJson(path, _storedExamples.Values
            .OrderBy(e => e.ExampleId, StringComparer.Ordinal)
            .Select(e => new
            {
                запись = e.ExampleId,
                вход = e.Input,
                маршрут = e.Output.Route,
                шаги = e.Output.Steps,
                опознания_предикатов = e.PredicateIds,
                темы = e.DomainTags,
                доказательства = e.EvidenceIds
            }));
    }

    // The fingerprint of all the bytes of the file: it is used to compare the FULL content of the state.
    private static string Sha256OfFile(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // The signature of a vector: it shows that two vectors matched byte for byte.
    private static string Sha256OfVector(float[] vector)
    {
        if (vector is null) return null;
        var bytes = new byte[vector.Length * sizeof(float)];
        Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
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
    private static bool StepsEqual(string[] left, string[] right)
    {
        if (left is null || right is null) return false;
        if (left.Length != right.Length) return false;
        for (var i = 0; i < left.Length; i++)
            if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                return false;
        return true;
    }

    // The check of the delivery of the identifiers INTO THE ANSWER: the order must match the trained one.
    private static bool DeliveredOrderedExactly(string[] expectedOrdered, string[] actualOrdered) =>
        StepsEqual(expectedOrdered, actualOrdered);

    // A named refusal is a refusal with a reason code of its own. A general
    // runtime exception is not a named refusal.
    private static bool IsNamedRefusal(string refusalCode) =>
        refusalCode is "PREDICATE_IDS_NULL_ELEMENT" or "PREDICATE_IDS_CARRIER_UNSUPPORTED";

    // The human description of the behaviour of a reader on an unfit input.
    private static string DescribeInvalidBehaviour(ReaderAnswer answer)
    {
        if (IsNamedRefusal(answer.RefusalCode))
            return "именованный отказ: названа причина, тип переносчика и место пустого элемента";
        if (answer.RefusalCode is not null)
            return $"отказ без названной причины: код '{answer.RefusalCode}' описывает место сбоя, а не непригодность входа";
        return "ответ выдан: пустой элемент (или весь переносчик) выброшен молча, вызывающая сторона об этом не узнала";
    }

    // Find a panel input by its text: it is needed to assemble the value of the carrier.
    private static PanelItem FindPanelItem(string input)
    {
        foreach (var item in Controls)
            if (string.Equals(item.Input, input, StringComparison.Ordinal)) return item;
        foreach (var item in Exam)
            if (string.Equals(item.Input, input, StringComparison.Ordinal)) return item;
        return new PanelItem("вне-панели", input, null, [], "вне-панели");
    }

    // One reading of an observation in human fields.
    private static object DescribeObservation(
        string panel,
        string reader,
        PanelItem item,
        CarrierCase carrier,
        ReaderAnswer answer,
        Verdict verdict)
    {
        var carrierValue = carrier.Value ?? CarrierValueFor(carrier, item);
        return new
        {
            панель = panel,
            читатель = reader,
            вход_ид = item.Id,
            вход = item.Input,
            переносчик = carrier.Name,
            фактический_тип_переносчика = carrierValue.GetType().FullName,
            переданные_опознания = carrierValue is IEnumerable<string> seq ? seq.ToArray() : null,
            эталон_маршрут = item.GoldRoute,
            эталон_шаги = item.GoldSteps,
            ответ_маршрут = answer.Route,
            ответ_шаги = answer.Steps,
            доставленные_опознания_в_ответе = answer.AnswerPredicateIds,
            // The ACCEPTED values of the identifiers themselves: without them a comparison of the input with
            // the consumption is possible only by the number, and the number is not
            // enough for the card. null means "not observed".
            принятые_опознания = answer.ConsumedPredicateIds,
            опознания_доехали_до_признаков = answer.PredicatesRead,
            прочитано_опознаний = answer.PredicateCountRead,
            сумма_яруса_опознаний_в_векторе = answer.PredicateTierSum,
            занятых_мест_в_ярусе_опознаний = answer.PredicateTierNonZeroSlots,
            подпись_вектора_запроса = answer.QueryVectorSha256,
            уверенность = answer.Confidence,
            отвечающая_запись = answer.AnsweringRecordId,
            отказ_код = answer.RefusalCode,
            отказ_текст = answer.RefusalMessage,
            оба_точны = verdict.BothExact,
            маршрут_точен = verdict.RouteExact,
            шаги_точны = verdict.StepsExact,
            доставка_опознаний_точна = DeliveredOrderedExactly(item.GoldSteps, answer.AnswerPredicateIds)
        };
    }

    // One row of the carrier trace for the mandatory controls. This is the same
    // material that goes into the readings, only in typed form: the controls
    // must read the observations and not a retelling of the observations.
    private static CarrierTraceRow TraceRowOf(
        string arm,
        PanelItem item,
        CarrierCase carrier,
        ReaderAnswer answer,
        string stateIdentity)
    {
        // The actual value of the carrier is assembled in the same way as in
        // the reading itself, otherwise another input would get into the trace.
        var carrierValue = carrier.Value ?? CarrierValueFor(carrier, item);
        return new CarrierTraceRow(
            item.Id,
            arm,
            carrier.Name,
            carrierValue.GetType().FullName,
            // The original ORDER of the input identifiers stays in the trace as it is.
            carrierValue is IEnumerable<string> sequence ? sequence.ToArray() : null,
            answer.ConsumedPredicateIds,
            answer.ConsumedPredicateIds is null ? null : answer.PredicateCountRead,
            answer.PredicatesRead,
            answer.AnsweringRecordId,
            answer.Steps,
            item.GoldSteps,
            answer.RefusalCode,
            answer.RefusalMessage,
            stateIdentity);
    }

    // How many observations of this carrier are exact in the route and the steps.
    private static string CountExact(List<object> rows, string carrierName)
    {
        var selected = rows.Where(r => string.Equals((string)Prop(r, "переносчик"), carrierName, StringComparison.Ordinal)).ToList();
        return $"{selected.Count(r => (bool)Prop(r, "оба_точны"))} из {selected.Count}";
    }

    // How many observations of this carrier brought the identifiers to the features.
    private static string CountDelivered(List<object> rows, string carrierName)
    {
        var selected = rows.Where(r => string.Equals((string)Prop(r, "переносчик"), carrierName, StringComparison.Ordinal)).ToList();
        return $"{selected.Count(r => (bool)Prop(r, "опознания_доехали_до_признаков"))} из {selected.Count}";
    }

    // How many named refusals this reader gave on the unfit inputs.
    private static int CountNamedRefusals(List<object> rows, string armProperty)
    {
        var count = 0;
        foreach (var row in rows)
        {
            var arm = Prop(row, armProperty);
            if ((bool)Prop(arm, "отказ_именованный")) count++;
        }
        return count;
    }

    // Reading a field of an unnamed reading by name.
    private static object Prop(object row, string name) => row.GetType().GetProperty(name).GetValue(row);

    // Which ACTUAL type corresponds to each assigned name of
    // the carrier. The types are taken from the runtime in the same way in which they
    // get into the trace, so a stale string will not get into the contract.
    private static Dictionary<string, string> BuildRuntimeTypeMap(
        CarrierCase[] carriers,
        IEnumerable<(PanelItem Item, CarrierCase Carrier)> invalidCases)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var carrier in carriers)
            map[carrier.Name] = CarrierValueFor(carrier, Exam[0]).GetType().FullName;
        foreach (var invalid in invalidCases)
            map[invalid.Carrier.Name] = invalid.Carrier.Value.GetType().FullName;
        return map;
    }

    // The common expenditure ledger over ALL the physical launches of the logical attempt.
    // The interrupted launch is read from its saved exit receipt and enters
    // the sum; the current launch is taken from the counters of this process.
    private static BudgetLedger BuildBudgetLedger(Counters counters)
    {
        var runs = new List<RunSpend>();

        var abortedPath = ResultDir + "/raw/aborted-run-1/exit.json";
        if (File.Exists(abortedPath))
        {
            var text = File.ReadAllText(abortedPath);
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;

            // An absent axis stays an unknown and not a zero.
            int? Field(string name) =>
                root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;

            var abortedTrains = Field("обучений");
            var abortedExecutes = Field("поисков_внутри_продуктового_чтения");
            var abortedInvalid = Field("обращений_по_непригодным_входам");

            // The interrupted launch has no early refusals before the search exactly when
            // it did not observe the assigned unfit inputs. Otherwise the estimate
            // of the searches reached stays unknown and is not guessed.
            int? abortedDerived = abortedExecutes.HasValue && abortedInvalid.HasValue && abortedInvalid.Value == 0
                ? abortedExecutes
                : null;

            runs.Add(new RunSpend(
                "прерванный физический запуск (raw/aborted-run-1/exit.json)",
                Field("код_выхода"),
                abortedTrains,
                // The lesson presentations are derived from the assigned dose: eight
                // lessons per training. This is a derivation, and it is marked as a derivation.
                abortedTrains.HasValue ? abortedTrains.Value * Lessons.Length : null,
                Field("холодных_наблюдений"),
                Field("учебных_контрольных"),
                Field("наблюдений_плеча_A"),
                Field("наблюдений_плеча_B"),
                abortedInvalid,
                abortedExecutes,
                null,
                abortedDerived,
                Field("поисков_шва"),
                Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(text))).ToLowerInvariant()));
        }

        runs.Add(new RunSpend(
            "текущий физический запуск (exit.json)",
            null,
            counters.TrainCalls,
            counters.TrainCalls * Lessons.Length,
            counters.ColdObservations,
            counters.LearnedControls,
            counters.ArmAObservations,
            counters.ArmBObservations,
            counters.InvalidQueryReaderObservations,
            counters.ProductExecuteCalls,
            counters.ReachedSearchesInstrumented,
            counters.ProductExecuteCalls - counters.ProductExecuteRefusedBeforeSearch,
            counters.SeamIndexSearches,
            null));

        // All the launches found enter the sum: none of them may be thrown out,
        // the decision on the outcome of the expenditure watches this separately.
        return new BudgetLedger(8, 38, runs.ToArray(), runs.Select(run => run.RunKey).ToArray());
    }

    // One physical launch in human fields.
    private static object DescribeRunSpend(RunSpend run) => new
    {
        запуск = run.RunKey,
        код_выхода = OutcomeAssembly.Show(run.ExitCode),
        обучений = OutcomeAssembly.Show(run.Trains),
        предъявлений_уроков = OutcomeAssembly.Show(run.LessonPresentations),
        предъявления_уроков_это_вывод_из_дозы = "восемь уроков на одно обучение; отдельного счётчика предъявлений нет",
        холодных_наблюдений = OutcomeAssembly.Show(run.ColdObservations),
        учебных_контрольных = OutcomeAssembly.Show(run.LearnedControls),
        наблюдений_плеча_A = OutcomeAssembly.Show(run.ArmAObservations),
        наблюдений_плеча_B = OutcomeAssembly.Show(run.ArmBObservations),
        обращений_по_непригодным_входам = OutcomeAssembly.Show(run.InvalidReaderObservations),
        всех_учтённых_наблюдений = OutcomeAssembly.Show(OutcomeAssembly.ObservationsOf(run)),
        вызовов_продуктового_ExecuteAsync_ИЗМЕРЕНО = OutcomeAssembly.Show(run.ProductExecuteCalls),
        достигнутых_поисков_ИНСТРУМЕНТАЛЬНЫЙ_СЧЁТЧИК = OutcomeAssembly.Show(run.ReachedSearchesInstrumented),
        достигнутых_поисков_ОЦЕНКА_ВЫВЕДЕНА_ИЗ_ИСХОДНИКА = OutcomeAssembly.Show(run.ReachedSearchesSourceDerived),
        поисков_шва = OutcomeAssembly.Show(run.SeamSearches),
        отпечаток_квитанции = run.SourceSha256
    };

    // The sum of one axis over all the launches: an unknown axis makes the sum unknown.
    private static int? SumAxis(BudgetLedger ledger, Func<RunSpend, int?> axis)
    {
        var total = 0;
        foreach (var run in ledger.DiscoveredRuns)
        {
            var value = axis(run);
            if (!value.HasValue) return null;
            total += value.Value;
        }
        return total;
    }

    // The exit receipt: the stage, the code, the counters and the resources.
    private static void WriteExit(int code, string reason, Counters counters, Stopwatch stopwatch, Process process, long allocatedAtStart)
    {
        process.Refresh();
        WriteJson(ResultDir + "/exit.json", new
        {
            код_выхода = code,
            причина = reason,
            физическая_попытка_прогона = 2,
            первая_попытка_сохранена_в = "raw/aborted-run-1 (код 3, дефект хозяина опыта до сравнения плеч)",
            холодных_наблюдений = counters.ColdObservations,
            обучений = counters.TrainCalls,
            учебных_контрольных = counters.LearnedControls,
            наблюдений_плеча_A = counters.ArmAObservations,
            наблюдений_плеча_B = counters.ArmBObservations,
            обращений_по_непригодным_входам = counters.InvalidQueryReaderObservations,
            итого_панель = counters.PanelTotal,
            назначено_панелью = 36,
            итого_назначено_карточкой = 38,
            итого_фактических_обращений_к_читателям = counters.PanelTotal + counters.InvalidQueryReaderObservations,
            вызовов_продуктового_ExecuteAsync_ИЗМЕРЕНО = counters.ProductExecuteCalls,
            достигнутых_поисков_ИНСТРУМЕНТАЛЬНЫЙ_СЧЁТЧИК = counters.ReachedSearchesInstrumented,
            достигнутых_поисков_ОЦЕНКА_ВЫВЕДЕНА_ИЗ_ИСХОДНИКА = counters.ProductExecuteCalls - counters.ProductExecuteRefusedBeforeSearch,
            вызовов_исполнения_отказавших_до_поиска = counters.ProductExecuteRefusedBeforeSearch,
            поисков_внутри_продуктового_чтения = counters.ProductExecuteCalls,
            поле_поисков_внутри_продуктового_чтения_историческое = "имя оставлено для читателей прежних квитанций, но его значение — это ВЫЗОВЫ ИСПОЛНЕНИЯ, а не достигнутые поиски",
            поисков_шва = counters.SeamIndexSearches,
            построений_вектора_без_поиска = counters.FeatureBuilderCallsNoRetrieval,
            проверок_оценщика_без_модели = counters.EvaluatorChecksNoModel,
            проверок_тождества_типов_без_модели = counters.TypeIdentityChecksNoModel,
            время_прогона_с = stopwatch.Elapsed.TotalSeconds,
            выделено_байт = GC.GetTotalAllocatedBytes() - allocatedAtStart,
            пик_рабочего_набора_байт = process.PeakWorkingSet64,
            процессорное_время_с = process.TotalProcessorTime.TotalSeconds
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
