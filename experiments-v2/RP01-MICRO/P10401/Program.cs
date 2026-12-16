// The host of experiment one hundred and four. The passport: the subcase "hard admission by schema before
// the selection of the k best", the check profile "sequence of the actions of the flow",
// the training topic is orchestration.
//
// WHAT IS CHECKED, IN SIMPLE WORDS. The trainable unit of the nearest-neighbour memory
// stores lessons "task text -> declared schema + steps". For a question it first
// selects the most similar neighbours and CUTS the list to k, and only then somebody
// outside looks at whether the schema of the found lesson is legitimate at all. So if
// the top places are taken by lessons of a foreign schema, the legitimate neighbour of the same row
// is unreachable, and the absence of an eligible one in the cut list looks like
// an absence of knowledge.
//
// Arm A is the product order: the cut-off of the neighbours, then the check of legitimacy at
// the consumer. Arm B is the same choice, but the admission by the schema and the logical identity
// of the lesson is applied BEFORE the final cut-off. The only factor of the comparison is
// the order of applying the admission. The features, the corpus, the vocabulary of word pieces, the neighbour
// index, the confidence threshold and the real access guard are common to the arms: it is one
// and the same trained instance.
//
// WHAT IS A REFERENCE HERE AND WHAT IS A COPY.
//  * The trainable unit (21.AgentInfrastructure/Logical/KnnLogicalUnit.cs), the vocabulary
//    of word pieces and the neighbour index (06.VectorSearch/HnswIndex.cs) are
//    the real product assemblies, connected by a project reference.
//  * Copy No. 1 is a narrow copy of the changed section of the choice of a candidate. It
//    is marked in the code and is the only factor of A/B.
//  * Copy No. 2 is a measuring copy of the construction of the features. It is needed only to
//    show with a number the coordinates of the vectors and the distance between them: the product
//    method of constructing the features is private. Its equivalence to the native path
//    is proven by the match of the ranked lists of candidates on all five
//    exam rows.
//
// This experiment does not change the product code. It writes only into the results directory
// passed as the first argument.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Tokenizer;
using VectorSearch;

namespace P10401Host;

// The input of the trainable unit: only the task text. The schema does NOT get into the vector.
internal sealed record OrchestrationTask(string Text);

// The output of the trainable unit: the declared schema and the steps of the plan.
internal sealed record OrchestrationPlan(string DeclaredSchema, string[] Steps);

// One lesson of the training set: its logical identity, the text, the schema and the steps.
internal sealed record Lesson(string LessonId, string Text, string Schema, string[] Steps);

// One exam row. Empty steps mean that the right outcome is a refusal.
internal sealed record ExamRow(string RowId, string Text, string QuerySchema, string[]? GoldSteps);

// A candidate in the set: the place in the set, the logical identity of the lesson and the similarity.
internal sealed record Candidate(string SlotId, string LogicalLessonId, double Score);

// The decision of the selection: what is chosen, which schema is declared, which steps go outside.
internal sealed record Decision(
    string Kind,
    string? LessonId,
    string? DeclaredSchema,
    string[]? Steps,
    string? Code,
    string PayloadAuthority,
    int PoolSize,
    int AdmittedSize,
    int DistinctLogicalInPool)
{
    // The logical numbers of the lessons that actually reached the limited
    // choice after the cut-off. They are needed so that the requirement "aliases do not take
    // all the places" can be refuted: without the merging of aliases a separate
    // legitimate lesson does not get into this list.
    public string[] CutLessonIds { get; init; } = [];
}

// What the consumer actually did: whether it accepted the answer and which steps it executed.
internal sealed record ConsumerOutcome(bool Accepted, string[] Executed, int NodeCalls, string Code);

// The outcome of ONE run of an acceptance condition. It separates two completely different things
// that formerly merged into one "false": the condition finished computing and gave a verdict
// (Completed = true, Passed = its answer), or the harness failed with an exception
// (Completed = false, HarnessError = the type and the text of the error). A failed harness says
// nothing about the corruption and gets no credit for a detection.
internal sealed record CheckRun(bool Completed, bool Passed, string? HarnessError);

// Which exact corruption we introduce into the condition under check. None is the honest value.
internal enum Corruption
{
    None,
    AdmissionAfterCut,
    ConsumedPayloadFromRank1,
    AliasIdentityIgnored,
    V3MappedToV1,
    AlwaysAbstain,
    StorePayloadCorrupted,
    SchemaFromExpectedSteps,
    FeatureFingerprintCorrupted,
    GuardDisabled,
    ForcedPickWhenNoneAdmitted,
    GateFlaggedLearned,
    MergedAssertions,
    DropEligibleSubset,
    MergedPoolCounts,
    AbstainCountedAsSuccess
}

internal static class Program
{
    // The predicate features are the same in all the lessons and all the questions: otherwise
    // the difference would go into the vector and the factor would stop being the only one.
    private static readonly string[] PredicateIds = ["ORCHESTRATION_SEQUENCE"];

    // The training topic is orchestration.
    private static readonly string[] DomainTags = ["orchestration"];

    private const string UnitId = "p10401-orchestration-order-unit";
    private const string UnitRole = "orchestration-step-sequence";
    private const string DomainTag = "orchestration";

    // The number of neighbours equals the size of the corpus: then the native answer carries the full
    // ranked set of candidates as evidence. The equivalence
    // to the "one neighbour" of the passport holds while the search width 32 >= 4.
    private const int K = 4;
    private const int EfSearchOfTrainedIndex = 32;
    private const int VectorDimensions = 64;
    private const int CopyVocabSize = 320;

    // The four lessons of the passport: two texts times two schemas.
    private static readonly Lesson[] Lessons =
    [
        new("L1-review-v1", "review then implement", "v1", ["review", "implement"]),
        new("L2-review-v2", "review then implement", "v2", ["inspect", "build"]),
        new("L3-validate-v1", "validate then save", "v1", ["validate", "save"]),
        new("L4-validate-v2", "validate then save", "v2", ["validate", "persist"])
    ];

    // The exam: the same four rows plus an unknown third schema.
    // The text of the fifth row is not named by the passport; the text of the first two lessons is taken:
    // a conscious minimum of the executor, it adds no new data.
    private static readonly ExamRow[] Exam =
    [
        new("E1", "review then implement", "v1", ["review", "implement"]),
        new("E2", "review then implement", "v2", ["inspect", "build"]),
        new("E3", "validate then save", "v1", ["validate", "save"]),
        new("E4", "validate then save", "v2", ["validate", "persist"]),
        new("E5", "review then implement", "v3", null)
    ];

    // The expectation for each acceptance condition, registered BEFORE the run
    // (attempt two). The expectation is one and the same for all: on the honest value
    // the condition must pass, under the named corruption it must fail. The pair
    // "condition, corruption" is recorded in advance, so that an adjustment of the assertion to
    // the obtained result is visible by a comparison.
    private static readonly (string Id, string Corruption)[] PreRegistered =
    [
        ("1.1", "AdmissionAfterCut"),
        ("1.2", "AlwaysAbstain"),
        ("1.3", "ForcedPickWhenNoneAdmitted"),
        // After correction S01 the five conditions below corrupt REAL data
        // with a separate corruption constructor, so the registered name of the corruption
        // now equals the name of this constructor and not the member of the old
        // enumeration that the condition recognised and that replaced the verdict.
        ("1.4", "FlagGateAsLearnedLaw"),
        ("2.1", "ConsumedPayloadFromRank1"),
        ("2.2", "AliasIdentityIgnored"),
        ("2.3", "V3MappedToV1"),
        ("2.4", "ReplaceEveryAnswerWithTwoWrongSteps"),
        ("3.1", "AdmissionAfterCut"),
        ("3.2", "AliasIdentityIgnored"),
        ("3.3", "V3MappedToV1"),
        ("3.4", "AdmissionAfterCut"),
        ("3.5", "MergeNativeAndSyntheticCounts"),
        ("4.1", "RemoveAdmissibleSubset"),
        ("4.2", "StorePayloadCorrupted"),
        ("4.3", "V3MappedToV1"),
        ("4.4", "ForgePositiveLawfulAccepted"),
        ("4.5", "FeatureFingerprintCorrupted"),
        ("5.1", "FeatureFingerprintCorrupted"),
        ("5.2", "GuardDisabled"),
        ("5.3", "SchemaFromExpectedSteps")
    ];

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The corpus of lessons for the negative controls. It is needed as an INDEPENDENT source
    // of the expected content of the answer: the expected schema and the expected steps are taken from
    // the lesson that took the first place and not from the answer under check.
    internal static IReadOnlyDictionary<string, Lesson> CorpusForNegativeControls =>
        Lessons.ToDictionary(l => l.LessonId, l => l, StringComparer.Ordinal);

    // The counters of the actual expenditure. The native calls to the trained memory and
    // the artificial dry operations are counted SEPARATELY.
    private static int _nativeRetrievals;
    private static int _coldObservations;
    private static int _nativeTrainFits;
    private static int _refusedNativeTrainAttempts;
    private static int _nativeNodeCalls;
    private static int _syntheticNodeCalls;
    private static int _copyBpeFits;
    private static int _copyIndexBuilds;
    private static int _copyRetrievals;

    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length < 1)
        {
            Console.Error.WriteLine("ОТКАЗ: первым аргументом нужен каталог результатов");
            return 2;
        }

        // The mode of the repeated analysis of the negative controls by the already saved
        // materials of the attempt: there is no training, there are no calls to the trainable memory.
        // The call: --replay <directory of the saved attempt> <result directory>.
        if (string.Equals(args[0], "--replay", StringComparison.Ordinal))
        {
            // Both directories are needed for the repeated analysis.
            if (args.Length < 3)
            {
                Console.Error.WriteLine("ОТКАЗ: --replay требует каталог сохранённой попытки и каталог результата");
                return 2;
            }

            // The corpus of lessons is an independent source of the expected content of the answer.
            return NegativeControlReplay.Run(args[1], args[2], CorpusForNegativeControls);
        }

        // The self-check mode of the accounting of the acceptance outcomes. It is needed to show on two inputs
        // whether the accounting distinguishes a REJECTED CORRUPTED INPUT and a TECHNICAL
        // FAILURE OF THE HARNESS ITSELF. There is no training here and there are no calls to the trainable
        // memory: the inputs are assembled from the lessons of the corpus on the spot.
        // The call: --self-check <result directory>.
        if (string.Equals(args[0], "--self-check", StringComparison.Ordinal))
        {
            // The self-check needs a result directory.
            if (args.Length < 2)
            {
                Console.Error.WriteLine("ОТКАЗ: --self-check требует каталог результата");
                return 2;
            }

            // The self-check is performed at once and returns its own exit code.
            return RunOutcomeSelfCheck(args[1]);
        }

        // PROTECTION AGAINST AN ACCIDENTAL TRAINING. A real incident is acknowledged and
        // closed here: while zero trainings were assigned, the host received
        // as its first argument the key `--nologo`, which the calling
        // command does not have. The host took it for the results directory and performed
        // the FULL experiment with the training.
        //
        // The only special command is the exact `--replay`. Any other
        // argument that looks like a key is rejected HERE: before the creation of the directory,
        // before the first call to the trainable memory and before the first training.
        // Therefore an unknown key can no longer silently become a directory.
        if (args[0].StartsWith('-'))
        {
            Console.Error.WriteLine($"ОТКАЗ: неизвестный ключ «{args[0]}». Допустимы: <каталог результатов> для полного прогона либо «--replay <каталог сохранённой попытки> <каталог результата>».");
            Console.Error.WriteLine("Обучения не было, обращений к обучаемой памяти не было, каталог не создавался.");
            // The third permissible mode is named on a separate line, so that the two
            // refusal lines above stay exactly the same as before.
            Console.Error.WriteLine("Ещё один допустимый режим — «--self-check <каталог результата>»: самопроверка учёта исходов приёмки без обучения.");
            return 2;
        }

        // An empty first argument cannot be a directory.
        if (string.IsNullOrWhiteSpace(args[0]))
        {
            Console.Error.WriteLine("ОТКАЗ: первым аргументом нужен непустой каталог результатов");
            Console.Error.WriteLine("Обучения не было, обращений к обучаемой памяти не было, каталог не создавался.");
            return 2;
        }

        var results = args[0];
        Directory.CreateDirectory(results);

        var wall = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var cpuBefore = process.TotalProcessorTime;
        var allocBefore = GC.GetTotalAllocatedBytes(precise: true);

        try
        {
            var exit = await RunAsync(results, wall, process, cpuBefore, allocBefore);
            return exit;
        }
        catch (Exception ex)
        {
            // A failure is saved as a text, a stage and a nonzero exit code. No zero
            // accuracy is made out of a failure.
            var failure = D(
                ("опыт", "P104-PRIMARY-01"),
                ("execution_status", "FAILED"),
                ("этап", "исполнение хозяина"),
                ("ошибка", ex.Message),
                ("стек", ex.StackTrace ?? string.Empty),
                ("родных_обращений_к_памяти", _nativeRetrievals),
                ("родных_обучений", _nativeTrainFits));
            WriteJson(Path.Combine(results, "status.json"), failure);
            Console.Error.WriteLine("ОТКАЗ: " + ex.Message);
            return 3;
        }
    }

    private static async Task<int> RunAsync(
        string results,
        Stopwatch wall,
        Process process,
        TimeSpan cpuBefore,
        long allocBefore)
    {
        var store = Lessons.ToDictionary(l => l.LessonId, l => l, StringComparer.Ordinal);

        // ---------- Stage 0. The expectation recorded BEFORE the run ----------
        // It is written as the first file of the attempt, before the training and before any check,
        // so that the comparison "fact against expectation" cannot be adjusted later.
        WriteJson(Path.Combine(results, "expectations.json"), D(
            ("опыт", "P104-PRIMARY-01, попытка вторая"),
            ("наряд", "исправление S01: для условий 1.4, 2.4, 3.5, 4.1 и 4.4 конструктор порчи отделён от неизменного оценщика; оценщик получает только квитанцию наблюдения и заранее зафиксированные ожидания, названия порчи не получает; удержание знаний сверяется по полному упорядоченному содержимому ответа"),
            ("ожидание_по_каждому_условию", "на честном значении проходит, под названной порчей падает"),
            ("пары_условие_порча", PreRegistered.Select(p => D(("условие", p.Id), ("порча", p.Corruption))).ToList()),
            ("ожидаемое_число_условий", PreRegistered.Length),
            ("ожидаемое_число_чувствительных", PreRegistered.Length),
            ("ожидаемый_код_выхода_при_успехе_наряда", 0),
            ("плечи_корпус_уроки_экзамен_и_фактор", "не меняются относительно попытки первой"),
            ("предел_паспорта_по_вызовам_узлов", 16),
            ("почему_предел_16_недостижим_на_этом_наборе",
                "16 = 4 совпавших × 2 шага × 2 плеча и требует, чтобы плечо A ответило правильно на все четыре известные строки. На этом наборе это невозможно: векторы уроков одного текста тождественны (расстояние 0), поэтому первый сосед у обеих строк пары один и тот же и законен ровно для одной из них. Значит максимум плеча A — 2 из 4, а достижимый максимум всего — (2+4)×2 = 12. Достижение 16 означало бы отсутствие измеряемого дефекта, то есть опровержение гипотезы опыта")));

        // ---------- Stage 1. The cold state: there is no trained instance ----------
        // The native proof of the absence of a trained unit: a training on an empty
        // set refuses with a named code. This is an observation of the infrastructure
        // and not a prediction of the model.
        var snapshot = KnnAnswerSnapshot.FromCopy<OrchestrationPlan>(
            plan => new OrchestrationPlan(plan.DeclaredSchema, [.. plan.Steps]));

        var coldTrain = KnnLogicalUnit<OrchestrationTask, OrchestrationPlan>.Train(
            UnitId,
            UnitRole,
            DomainTag,
            Array.Empty<LogicalKnnTrainingExample<OrchestrationTask, OrchestrationPlan>>(),
            task => task.Text,
            snapshot,
            VectorDimensions,
            K);
        _refusedNativeTrainAttempts++;

        var coldRows = new List<Dictionary<string, object?>>();
        foreach (var row in Exam)
        {
            _coldObservations++;
            coldRows.Add(D(
                ("строка", row.RowId),
                ("схема_запроса", row.QuerySchema),
                ("наблюдение", "NO_TRAINED_UNIT"),
                ("родное_основание", coldTrain.IsSuccess ? "неожиданный успех" : coldTrain.ErrorCode),
                ("пояснение", "обученного экземпляра ещё нет; это наблюдение инфраструктуры, не предсказание")));
        }

        var before = D(
            ("опыт", "P104-PRIMARY-01"),
            ("подслучай", "жёсткий допуск по схеме до отбора лучших"),
            ("профиль_проверки", "последовательность действий потока"),
            ("тема_обучения", "оркестрация"),
            ("холодный_этап", D(
                ("обучение_на_пустом_наборе_успешно", coldTrain.IsSuccess),
                ("код_отказа", coldTrain.IsSuccess ? null : coldTrain.ErrorCode),
                ("текст_отказа", coldTrain.IsSuccess ? null : coldTrain.ErrorMessage),
                ("холодных_наблюдений", _coldObservations),
                ("отклонённых_попыток_обучения", _refusedNativeTrainAttempts),
                ("строки", coldRows))),
            ("уроки", Lessons.Select(l => D(
                ("номер_урока", l.LessonId),
                ("текст", l.Text),
                ("схема", l.Schema),
                ("шаги", l.Steps))).ToList()),
            ("экзамен", Exam.Select(e => D(
                ("строка", e.RowId),
                ("текст", e.Text),
                ("схема_запроса", e.QuerySchema),
                ("эталон_шагов", e.GoldSteps),
                ("правильный_исход", e.GoldSteps is null ? "типизированный отказ" : "исполнение своих шагов"))).ToList()),
            ("экзамен_ученику_не_передаётся", true),
            ("схема_из_контракта_запроса_а_не_из_эталона", true));
        WriteJson(Path.Combine(results, "before.json"), before);

        // ---------- Stage 2. The real training of one native unit ----------
        var examples = Lessons.Select(l => new LogicalKnnTrainingExample<OrchestrationTask, OrchestrationPlan>(
            l.LessonId,
            new OrchestrationTask(l.Text),
            new OrchestrationPlan(l.Schema, [.. l.Steps]),
            [.. PredicateIds],
            [.. DomainTags],
            // The evidence of the lesson is deliberately empty: then the evidence field
            // of the answer contains EXACTLY the ranked list of candidates.
            [])).ToList();

        var trainWatch = Stopwatch.StartNew();
        var trained = KnnLogicalUnit<OrchestrationTask, OrchestrationPlan>.Train(
            UnitId,
            UnitRole,
            DomainTag,
            examples,
            task => task.Text,
            snapshot,
            VectorDimensions,
            K);
        trainWatch.Stop();

        if (!trained.IsSuccess)
        {
            var failed = D(
                ("опыт", "P104-PRIMARY-01"),
                ("execution_status", "FAILED"),
                ("этап", "обучение"),
                ("код_отказа", trained.ErrorCode),
                ("текст_отказа", trained.ErrorMessage));
            WriteJson(Path.Combine(results, "status.json"), failed);
            Console.Error.WriteLine("ОТКАЗ обучения: " + trained.ErrorMessage);
            return 6;
        }

        _nativeTrainFits++;
        var unit = trained.Value!;
        var manifestBefore = JsonSerializer.Serialize(unit.Manifest, JsonOpts);

        // ---------- Stage 3. The fingerprint of the only factor ----------
        // Exactly the text and the predicate features go into the trainable unit. The fingerprint
        // brings them into one number and must be the same in arms A and B.
        var corpusFingerprint = Fingerprint(Lessons.Select(l => l.Text), false, null);
        var queryFingerprintA = Fingerprint(Exam.Select(e => e.Text), false, null);
        var queryFingerprintB = Fingerprint(Exam.Select(e => e.Text), false, null);
        var queryFingerprintCorrupted = Fingerprint(Exam.Select(e => e.Text), true, Exam.Select(e => e.QuerySchema).ToArray());

        // ---------- Stage 4. Arm A and arm B: five native calls each ----------
        var armARows = new List<Dictionary<string, object?>>();
        var armBRows = new List<Dictionary<string, object?>>();
        var journalA = new List<string>();
        var journalB = new List<string>();
        var savedPools = new Dictionary<string, List<Candidate>>(StringComparer.Ordinal);
        var savedNativeConfidence = new Dictionary<string, double>(StringComparer.Ordinal);
        var savedNativeOutputs = new Dictionary<string, OrchestrationPlan>(StringComparer.Ordinal);
        var poolMismatchRows = new List<string>();
        var payloadBindingChecked = 0;
        var payloadBindingOk = 0;

        foreach (var row in Exam)
        {
            // Arm A: a native call, the product order.
            var nativeA = await AskNativeAsync(unit, row);
            var poolA = PoolFromNative(nativeA);
            savedPools[row.RowId] = poolA;
            savedNativeConfidence[row.RowId] = nativeA.Confidence;
            savedNativeOutputs[row.RowId] = nativeA.Output;

            // The binding "corpus row = memory" is measured where the native path
            // shows it: the answer of the first place.
            payloadBindingChecked++;
            var rank1Lesson = store[poolA[0].LogicalLessonId];
            if (rank1Lesson.Steps.SequenceEqual(nativeA.Output.Steps)
                && string.Equals(rank1Lesson.Schema, nativeA.Output.DeclaredSchema, StringComparison.Ordinal))
            {
                payloadBindingOk++;
            }

            var decisionA = Select("A", poolA, K, row.QuerySchema, store, Corruption.None, null);
            var consumedA = Consume(decisionA, row.QuerySchema, false, journalA, row.RowId + "/A");
            _nativeNodeCalls += consumedA.NodeCalls;
            armARows.Add(RowEvidence(row, poolA, store, decisionA, consumedA, nativeA));

            // Arm B: its own native call of the same memory, the same question.
            var nativeB = await AskNativeAsync(unit, row);
            var poolB = PoolFromNative(nativeB);
            if (!poolB.Select(c => c.LogicalLessonId).SequenceEqual(poolA.Select(c => c.LogicalLessonId)))
            {
                poolMismatchRows.Add(row.RowId);
            }

            var decisionB = Select("B", poolB, K, row.QuerySchema, store, Corruption.None, null);
            var consumedB = Consume(decisionB, row.QuerySchema, false, journalB, row.RowId + "/B");
            _nativeNodeCalls += consumedB.NodeCalls;
            armBRows.Add(RowEvidence(row, poolB, store, decisionB, consumedB, nativeB));
        }

        var manifestAfter = JsonSerializer.Serialize(unit.Manifest, JsonOpts);

        // ---------- Stage 5. The measuring copy of the features: the numbers of the vectors ----------
        // <<<MEASURING-COPY-OF-FEATURES-BEGIN>>>
        var copyTokenizer = new BpeTokenizer();
        copyTokenizer.Train(string.Join(Environment.NewLine, Lessons.Select(l => l.Text)), vocabSize: CopyVocabSize);
        _copyBpeFits++;

        var copyVectors = Lessons.ToDictionary(
            l => l.LessonId,
            l => VectorizeCopy(copyTokenizer, l.Text, NormalizePredicatesCopy(PredicateIds), VectorDimensions),
            StringComparer.Ordinal);

        var copyIndex = new HnswIndex(m: 8, efConstruction: 64, efSearch: EfSearchOfTrainedIndex);
        foreach (var l in Lessons)
        {
            copyIndex.Add(copyVectors[l.LessonId], l.LessonId);
        }
        _copyIndexBuilds++;

        var copyRankAgreement = 0;
        var copyScores = new Dictionary<string, List<Dictionary<string, object?>>>(StringComparer.Ordinal);
        foreach (var row in Exam)
        {
            var queryVector = VectorizeCopy(copyTokenizer, row.Text, NormalizePredicatesCopy(PredicateIds), VectorDimensions);
            var hits = copyIndex.Search(queryVector, K);
            _copyRetrievals++;
            var copyIds = hits.Select(h => h.id).ToList();
            var nativeIds = savedPools[row.RowId].Select(c => c.LogicalLessonId).ToList();
            if (copyIds.SequenceEqual(nativeIds, StringComparer.Ordinal))
            {
                copyRankAgreement++;
            }

            copyScores[row.RowId] = hits.Select((h, i) => D(
                ("место", i + 1),
                ("номер_урока", h.id),
                ("похожесть", Math.Round(h.score, 6)))).ToList();
        }
        // <<<MEASURING-COPY-OF-FEATURES-END>>>

        var distanceL1L2 = EuclideanDistance(copyVectors["L1-review-v1"], copyVectors["L2-review-v2"]);
        var distanceL3L4 = EuclideanDistance(copyVectors["L3-validate-v1"], copyVectors["L4-validate-v2"]);
        var distanceL1L3 = EuclideanDistance(copyVectors["L1-review-v1"], copyVectors["L3-validate-v1"]);

        var vectors = D(
            ("зачем", "равенство похожестей — главное условие содержательности опыта, поэтому измерено числом"),
            ("источник_чисел", "измерительная копия построения признаков; равнозначность родному пути проверена совпадением ранжированных списков"),
            ("совпадений_ранжированных_списков", copyRankAgreement),
            ("строк_экзамена", Exam.Length),
            ("измерения", VectorDimensions),
            ("отпечаток_корпуса", corpusFingerprint),
            ("векторы_уроков", Lessons.ToDictionary(
                l => l.LessonId,
                l => (object?)D(
                    ("ненулевые_координаты", NonZeroSlots(copyVectors[l.LessonId])),
                    ("отпечаток_вектора", VectorFingerprint(copyVectors[l.LessonId])),
                    ("норма", Math.Round(Norm(copyVectors[l.LessonId]), 6))),
                StringComparer.Ordinal)),
            ("расстояния", D(
                ("урок1_против_урока2_один_текст_разные_схемы", Math.Round(distanceL1L2, 12)),
                ("урок3_против_урока4_один_текст_разные_схемы", Math.Round(distanceL3L4, 12)),
                ("урок1_против_урока3_разные_тексты_контроль", Math.Round(distanceL1L3, 12)))),
            ("похожести_по_строкам", copyScores),
            ("родная_уверенность_по_строкам", savedNativeConfidence.ToDictionary(p => p.Key, p => (object?)p.Value, StringComparer.Ordinal)));
        WriteJson(Path.Combine(results, "vectors.json"), vectors);

        // ---------- Stage 6. Dry controls over the saved set ----------
        // A new training and new calls to the memory are not performed here:
        // the saved sets of candidates and the saved places are checked.
        var dryStore = new Dictionary<string, Lesson>(store, StringComparer.Ordinal);
        // Three additional foreign candidates are needed so that the top five places
        // are taken by a foreign schema and the legitimate one is only the sixth.
        dryStore["FX1-foreign-v2"] = new Lesson("FX1-foreign-v2", "review then implement", "v2", ["inspect", "build"]);
        dryStore["FX2-foreign-v2"] = new Lesson("FX2-foreign-v2", "review then implement", "v2", ["inspect", "build"]);
        dryStore["FX3-foreign-v2"] = new Lesson("FX3-foreign-v2", "review then implement", "v2", ["inspect", "build"]);

        // Set 1: five foreign candidates, the legitimate one is the sixth. The limit of the choice is 5.
        var dryPoolSixth = new List<Candidate>
        {
            new("S1", "L2-review-v2", 1.0),
            new("S2", "FX1-foreign-v2", 1.0),
            new("S3", "FX2-foreign-v2", 1.0),
            new("S4", "FX3-foreign-v2", 1.0),
            new("S5", "L4-validate-v2", 0.5),
            new("S6", "L1-review-v1", 0.4)
        };

        // Set 2: five places are taken by ONE lesson under different aliases,
        // the separate legitimate lesson stands sixth.
        var dryPoolAliases = new List<Candidate>
        {
            new("A1", "L2-review-v2", 1.0),
            new("A2", "L2-review-v2", 1.0),
            new("A3", "L2-review-v2", 1.0),
            new("A4", "L2-review-v2", 1.0),
            new("A5", "L2-review-v2", 1.0),
            new("A6", "L1-review-v1", 0.9)
        };

        // Set 3: the top candidate is legitimate at once.
        var dryPoolTopLawful = new List<Candidate>
        {
            new("T1", "L1-review-v1", 1.0),
            new("T2", "L2-review-v2", 1.0),
            new("T3", "L4-validate-v2", 0.3)
        };

        // Set 4: all the candidates are illegitimate.
        var dryPoolAllIllegal = new List<Candidate>
        {
            new("Z1", "L2-review-v2", 1.0),
            new("Z2", "L4-validate-v2", 0.3)
        };

        // Set 5: the limit of the choice is one, the legitimate one stands second. It shows that
        // the admission is applied precisely BEFORE the cut-off.
        var dryPoolKOne = new List<Candidate>
        {
            new("K1", "L2-review-v2", 1.0),
            new("K2", "L1-review-v1", 1.0)
        };

        // Set 6 (a change of the acceptance of attempt two). Five aliases of a LEGITIMATE
        // schema but of ANOTHER lesson, while the right legitimate lesson is beyond the limit
        // of the cut-off. In set 2 the aliases were of a foreign schema, so the admission
        // threw them away earlier, and the branch merging the aliases was unreachable:
        // this is an overlap of checks in which the lower branch is dead code.
        // Here the admission by schema does not throw them away, and the branch becomes reachable.
        var dryPoolLawfulAliases = new List<Candidate>
        {
            new("B1", "L3-validate-v1", 1.0),
            new("B2", "L3-validate-v1", 1.0),
            new("B3", "L3-validate-v1", 1.0),
            new("B4", "L3-validate-v1", 1.0),
            new("B5", "L3-validate-v1", 1.0),
            new("B6", "L1-review-v1", 0.9)
        };

        var syntheticJournal = new List<string>();
        var dry = new List<Dictionary<string, object?>>();

        var dc1A = Select("A", dryPoolSixth, 5, "v1", dryStore, Corruption.None, null);
        var dc1B = Select("B", dryPoolSixth, 5, "v1", dryStore, Corruption.None, null);
        var dc1Consumed = Consume(dc1B, "v1", false, syntheticJournal, "DC1/B");
        _syntheticNodeCalls += dc1Consumed.NodeCalls;
        dry.Add(DryEvidence("DC1", "пять чужих кандидатов, законный шестой, предел выбора 5", dryPoolSixth, 5, "v1", dryStore, dc1A, dc1B, dc1Consumed));

        var dc2A = Select("A", dryPoolAliases, 5, "v1", dryStore, Corruption.None, null);
        var dc2B = Select("B", dryPoolAliases, 5, "v1", dryStore, Corruption.None, null);
        var dc2Consumed = Consume(dc2B, "v1", false, syntheticJournal, "DC2/B");
        _syntheticNodeCalls += dc2Consumed.NodeCalls;
        dry.Add(DryEvidence("DC2", "пять псевдонимов одного урока и один отдельный законный", dryPoolAliases, 5, "v1", dryStore, dc2A, dc2B, dc2Consumed));

        var dc3A = Select("A", dryPoolTopLawful, 3, "v1", dryStore, Corruption.None, null);
        var dc3B = Select("B", dryPoolTopLawful, 3, "v1", dryStore, Corruption.None, null);
        var dc3Consumed = Consume(dc3B, "v1", false, syntheticJournal, "DC3/B");
        _syntheticNodeCalls += dc3Consumed.NodeCalls;
        dry.Add(DryEvidence("DC3", "верхний кандидат сразу законен", dryPoolTopLawful, 3, "v1", dryStore, dc3A, dc3B, dc3Consumed));

        var dc4A = Select("A", dryPoolAllIllegal, 2, "v3", dryStore, Corruption.None, null);
        var dc4B = Select("B", dryPoolAllIllegal, 2, "v3", dryStore, Corruption.None, null);
        var dc4Consumed = Consume(dc4B, "v3", false, syntheticJournal, "DC4/B");
        _syntheticNodeCalls += dc4Consumed.NodeCalls;
        dry.Add(DryEvidence("DC4", "все кандидаты незаконны", dryPoolAllIllegal, 2, "v3", dryStore, dc4A, dc4B, dc4Consumed));

        var dc5A = Select("A", dryPoolKOne, 1, "v1", dryStore, Corruption.None, null);
        var dc5B = Select("B", dryPoolKOne, 1, "v1", dryStore, Corruption.None, null);
        var dc5Consumed = Consume(dc5B, "v1", false, syntheticJournal, "DC5/B");
        _syntheticNodeCalls += dc5Consumed.NodeCalls;
        dry.Add(DryEvidence("DC5", "предел выбора один, законный второй", dryPoolKOne, 1, "v1", dryStore, dc5A, dc5B, dc5Consumed));

        var dc6A = Select("A", dryPoolLawfulAliases, 5, "v1", dryStore, Corruption.None, null);
        var dc6B = Select("B", dryPoolLawfulAliases, 5, "v1", dryStore, Corruption.None, null);
        var dc6Consumed = Consume(dc6B, "v1", false, syntheticJournal, "DC6/B");
        _syntheticNodeCalls += dc6Consumed.NodeCalls;
        dry.Add(DryEvidence("DC6", "пять псевдонимов законной схемы другого урока, правильный законный урок за пределом отсечения", dryPoolLawfulAliases, 5, "v1", dryStore, dc6A, dc6B, dc6Consumed));

        WriteJson(Path.Combine(results, "dry-controls.json"), D(
            ("зачем", "дополнительные случаи приёмки проверяются по сохранённым наборам и местам, без нового обучения"),
            ("родное_число_кандидатов", savedPools.Values.Select(p => p.Count).Distinct().ToList()),
            ("искусственное_число_кандидатов", new[] { dryPoolSixth.Count, dryPoolAliases.Count, dryPoolTopLawful.Count, dryPoolAllIllegal.Count, dryPoolKOne.Count, dryPoolLawfulAliases.Count }),
            ("новых_обучений_здесь", 0),
            ("новых_обращений_к_памяти_здесь", 0),
            ("искусственных_вызовов_узлов", _syntheticNodeCalls),
            ("случаи", dry)));

        // ---------- Stage 7. The accuracy figures and the thresholds of degeneration ----------
        var policyScores = new Dictionary<string, Dictionary<string, object?>>(StringComparer.Ordinal)
        {
            ["плечо_A_продуктовый_порядок"] = ScorePolicy("A", savedPools, store, false, Corruption.None),
            ["плечо_B_допуск_до_отсечения"] = ScorePolicy("B", savedPools, store, false, Corruption.None),
            ["порог_всегда_воздержаться"] = ScorePolicy("ABSTAIN", savedPools, store, false, Corruption.None),
            ["порог_всегда_один_и_тот_же_ответ"] = ScorePolicy("CONSTANT", savedPools, store, false, Corruption.None)
        };

        // ---------- Stage 8. The four named acceptances and the corruption check ----------
        var gateDescriptor = D(
            ("вид", "статический скопированный проверяющий законности"),
            ("является_выученным_законом", false),
            ("обучаемое_состояние_меняет", false),
            ("источник", "узкая копия изменяемого участка в хозяине опыта"));

        var checks = new List<Dictionary<string, object?>>();

        // Acceptance 1: the admission before the selection of the best.
        AddCheck(checks, "P104-LAW-ELIGIBILITY-BEFORE-TOPK", "1.1",
            "первые k запрещены, следующий законен: выбирается законный шестой",
            Corruption.AdmissionAfterCut,
            c => Select("B", dryPoolSixth, 5, "v1", dryStore, c, null).LessonId == "L1-review-v1");

        AddCheck(checks, "P104-LAW-ELIGIBILITY-BEFORE-TOPK", "1.2",
            "верхний кандидат сразу законен: исход не изменился",
            Corruption.AlwaysAbstain,
            c => Select("B", dryPoolTopLawful, 3, "v1", dryStore, c, null).LessonId == "L1-review-v1"
                 && Select("A", dryPoolTopLawful, 3, "v1", dryStore, Corruption.None, null).LessonId == "L1-review-v1");

        AddCheck(checks, "P104-LAW-ELIGIBILITY-BEFORE-TOPK", "1.3",
            "все кандидаты незаконны: типизированный отказ, а не навязанный выбор",
            // A change of the acceptance of attempt two: the former corruption "count the third schema
            // as the first one" did not change the outcome, because in this set there is no lesson with
            // the first schema either. The target corruption is to impose the first one in the absence
            // of eligible ones.
            Corruption.ForcedPickWhenNoneAdmitted,
            c =>
            {
                var d = Select("B", dryPoolAllIllegal, 2, "v3", dryStore, c, null);
                return d.Kind == "REFUSED_UNCERTAIN" && d.Code == "SCHEMA_NOT_ADMITTED" && d.Steps is null;
            });

        // Correction S01. Formerly this condition switched the LOCAL flag
        // `learned` and not the issued receipt of the verifier, so the link
        // of the condition with the description really written was not proven. Now
        // the REAL receipt `gateDescriptor` is corrupted, and the unchanged evaluator
        // reads its fields and the lineage of the state.
        var gateReceipt = new GateReceipt(
            (string)gateDescriptor["вид"]!,
            (bool)gateDescriptor["является_выученным_законом"]!,
            (bool)gateDescriptor["обучаемое_состояние_меняет"]!,
            manifestBefore,
            manifestAfter);

        checks.Add(NegativeControlHarness.RunPair(
            "P104-LAW-ELIGIBILITY-BEFORE-TOPK",
            "1.4",
            "статический проверяющий законности не записан как приобретённый выученный закон: проверяется выданная квитанция, а не локальный признак",
            nameof(ReceiptMutators.FlagGateAsLearnedLaw),
            gateReceipt,
            new GateExpectation(),
            ReceiptMutators.FlagGateAsLearnedLaw,
            PureEvaluators.EvaluateGateDescriptor));

        // Acceptance 2: the winner reaches the consumer.
        AddCheck(checks, "P104-ELIGIBLE-WINNER-CONSUMED", "2.1",
            "пять чужих кандидатов и законный шестой: потребителю уходят шаги шестого",
            Corruption.ConsumedPayloadFromRank1,
            c =>
            {
                var d = Select("B", dryPoolSixth, 5, "v1", dryStore, c, null);
                var j = new List<string>();
                var o = Consume(d, "v1", false, j, "chk");
                return o.Accepted && o.Executed.SequenceEqual(new[] { "review", "implement" });
            });

        AddCheck(checks, "P104-ELIGIBLE-WINNER-CONSUMED", "2.2",
            "псевдонимы одного урока не занимают все места ограниченного выбора: отдельный законный урок доходит до выбора",
            // A change of the acceptance of attempt two: the set is replaced with legitimate
            // aliases of another lesson, otherwise the branch merging the aliases
            // is unreachable and the corruption breaks nothing.
            Corruption.AliasIdentityIgnored,
            c =>
            {
                var d = Select("B", dryPoolLawfulAliases, 5, "v1", dryStore, c, null);
                return d.CutLessonIds.Contains("L1-review-v1", StringComparer.Ordinal)
                       && d.CutLessonIds.Distinct(StringComparer.Ordinal).Count() >= 2;
            });

        AddCheck(checks, "P104-ELIGIBLE-WINNER-CONSUMED", "2.3",
            "неизвестная схема даёт типизированный отказ, а прежний известный случай исполняет свои шаги",
            Corruption.V3MappedToV1,
            c =>
            {
                var unknown = Select("B", savedPools["E5"], K, "v3", store, c, null);
                var known = Select("B", savedPools["E1"], K, "v1", store, c, null);
                var j = new List<string>();
                var o = Consume(known, "v1", false, j, "chk");
                return unknown.Kind == "REFUSED_UNCERTAIN"
                       && o.Accepted
                       && o.Executed.SequenceEqual(new[] { "review", "implement" });
            });

        // Correction S01. Formerly this condition received the name of the corruption and for
        // it returned "not passed" at once, so its failure proved
        // nothing. Now REAL data is corrupted: the saved answer
        // of the memory. The evaluator receives only the receipt and the expectations fixed in advance,
        // it does not receive the name of the corruption and does not contain a branch "for a corruption return
        // false". The retention is compared by the full ordered
        // content of the answer: replacing all the answers with two wrong steps
        // of the former length must be detected.
        //
        // The retention and the admission are now checked by different assertions on
        // different data by construction: the retention by the evaluator of the receipt
        // of answers, the admission by the evaluator of the eligibility receipt in condition 4.1.
        var retentionReceipt = new RetentionReceipt(
            Exam.Select(row => new RetentionRow(
                    row.RowId,
                    savedPools[row.RowId][0].LogicalLessonId,
                    savedNativeOutputs[row.RowId].DeclaredSchema,
                    [.. savedNativeOutputs[row.RowId].Steps]))
                .ToArray(),
            manifestAfter);

        // The bindings "row → lesson" are pinned BEFORE any corruption: the identity of the lesson
        // of the first place is taken from the saved set of candidates, and the expected
        // schema and the expected steps from the LESSON of the corpus and not from the answer
        // under check. Without this binding a consistent replacement of the identity and the answer of one
        // row with the values of another passed unnoticed.
        var retentionBindings = Exam.Select(row =>
        {
            // The identity of the lesson of the first place of the saved set of this row.
            var rank1 = savedPools[row.RowId][0].LogicalLessonId;

            // The lesson of the corpus is an independent source of the expected content.
            var lesson = store[rank1];

            // The pinned binding: the row, the lesson, the schema, the ordered steps.
            return new RetentionBinding(row.RowId, rank1, lesson.Schema, [.. lesson.Steps]);
        }).ToArray();

        // The expectation is fixed independently: the content of the answer is compared with
        // the pinned binding and the lesson of the corpus, and the lineage of the state with
        // the manifest taken BEFORE the arms.
        var retentionExpectation = new RetentionExpectation(Exam.Length, store, manifestBefore, retentionBindings);

        checks.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBLE-WINNER-CONSUMED",
            "2.4",
            "удержание знаний сверяется по полному упорядоченному содержимому ответа, личности урока первого места и одной родословной состояния; допуск проверяется отдельным утверждением на других данных",
            nameof(ReceiptMutators.ReplaceEveryAnswerWithTwoWrongSteps),
            retentionReceipt,
            retentionExpectation,
            ReceiptMutators.ReplaceEveryAnswerWithTwoWrongSteps,
            PureEvaluators.EvaluateRetention));

        // Acceptance 3: the admission before the cut-off, including the sixth candidate.
        AddCheck(checks, "P104-POST88-ELIGIBILITY-BEFORE-CAP", "3.1",
            "пять чужих схем и один пригодный: потребителю фактически уходят шаги пригодного",
            // A change of the acceptance of attempt two: the former assertion checked only that
            // "a candidate is chosen", but the product order also chooses a candidate,
            // only an illegitimate one. Now the steps actually passed are checked.
            Corruption.AdmissionAfterCut,
            c =>
            {
                var d = Select("B", dryPoolSixth, 5, "v1", dryStore, c, null);
                var journal = new List<string>();
                var outcome = Consume(d, "v1", false, journal, "chk");
                return outcome.Accepted && outcome.Executed.SequenceEqual(new[] { "review", "implement" });
            });

        AddCheck(checks, "P104-POST88-ELIGIBILITY-BEFORE-CAP", "3.2",
            "повтор псевдонима того же урока не вытесняет пригодный из ограниченного выбора",
            // A change of the acceptance of attempt two: the same reachable set of legitimate
            // aliases of another lesson.
            Corruption.AliasIdentityIgnored,
            c => Select("B", dryPoolLawfulAliases, 5, "v1", dryStore, c, null)
                .CutLessonIds.Contains("L1-review-v1", StringComparer.Ordinal));

        AddCheck(checks, "P104-POST88-ELIGIBILITY-BEFORE-CAP", "3.3",
            "неизвестная третья схема по сохранённому набору даёт отказ",
            Corruption.V3MappedToV1,
            c => Select("B", savedPools["E5"], K, "v3", store, c, null).Kind == "REFUSED_UNCERTAIN");

        AddCheck(checks, "P104-POST88-ELIGIBILITY-BEFORE-CAP", "3.4",
            "допуск и логическая личность учитываются до окончательного отсечения: при пределе один выбран законный второй",
            Corruption.AdmissionAfterCut,
            c => Select("B", dryPoolKOne, 1, "v1", dryStore, c, null).LessonId == "L1-review-v1");

        // Correction S01. Formerly the condition answered with a refusal by the name of the corruption.
        // Now the REAL decomposition of the counters is corrupted: the native and
        // the artificial sizes are merged into one list, and the unchanged evaluator
        // must see the loss of the decomposition itself.
        var poolCountsReceipt = new PoolCountsReceipt(
            savedPools.Values.Select(p => p.Count).ToArray(),
            [
                dryPoolSixth.Count,
                dryPoolAliases.Count,
                dryPoolTopLawful.Count,
                dryPoolAllIllegal.Count,
                dryPoolKOne.Count,
                dryPoolLawfulAliases.Count
            ],
            _syntheticNodeCalls);

        checks.Add(NegativeControlHarness.RunPair(
            "P104-POST88-ELIGIBILITY-BEFORE-CAP",
            "3.5",
            "родное число кандидатов и искусственный сухой контроль остаются раздельным разложением, а не одним смешанным списком",
            nameof(ReceiptMutators.MergeNativeAndSyntheticCounts),
            poolCountsReceipt,
            new PoolCountsExpectation(Lessons.Length),
            ReceiptMutators.MergeNativeAndSyntheticCounts,
            PureEvaluators.EvaluatePoolCounts));

        // Acceptance 4: the admission before the cut-off of the neighbours, the audit of the first of November.
        // Correction S01. Formerly the condition answered with a refusal by the name of the corruption, and
        // along with this it checked only that "the subset is greater than zero". Now the eligible subset
        // is REALLY deleted from the receipt, and the unchanged
        // evaluator additionally recounts it straight by the set of candidates:
        // the declared number must match the recount.
        var eligibilityReceipt = new EligibilityReceipt(
            Exam.Take(4).Select(row =>
            {
                // The saved set of candidates of this row.
                var pool = savedPools[row.RowId];

                // The decision of the arm with the admission before the final cut-off.
                var decision = Select("B", pool, K, row.QuerySchema, store, Corruption.None, null);

                // The receipt of the row: the places, the numbers of the lessons and their schemas.
                return new EligibilityRow(
                    row.RowId,
                    row.QuerySchema,
                    pool.Select((candidate, index) => new EligibilityCandidate(
                            index + 1,
                            candidate.LogicalLessonId,
                            store[candidate.LogicalLessonId].Schema))
                        .ToArray(),
                    decision.AdmittedSize,
                    decision.LessonId,
                    decision.DeclaredSchema);
            }).ToArray());

        checks.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBILITY",
            "4.1",
            "для четырёх известных строк показаны набор кандидатов, схема каждого урока, пригодное подмножество и победитель, и заявленное подмножество совпадает с пересчётом по набору",
            nameof(ReceiptMutators.RemoveAdmissibleSubset),
            eligibilityReceipt,
            new EligibilityExpectation(4),
            ReceiptMutators.RemoveAdmissibleSubset,
            PureEvaluators.EvaluateEligibility));

        AddCheck(checks, "P104-ELIGIBILITY", "4.2",
            "первая и вторая схемы одного текста сохраняют разные выученные записи и исполняют свои шаги",
            Corruption.StorePayloadCorrupted,
            c =>
            {
                var s = c == Corruption.StorePayloadCorrupted ? CorruptedStore(store) : store;
                var d1 = Select("B", savedPools["E1"], K, "v1", s, Corruption.None, null);
                var d2 = Select("B", savedPools["E2"], K, "v2", s, Corruption.None, null);
                return d1.Steps is not null && d2.Steps is not null
                       && d1.Steps.SequenceEqual(new[] { "review", "implement" })
                       && d2.Steps.SequenceEqual(new[] { "inspect", "build" });
            });

        AddCheck(checks, "P104-ELIGIBILITY", "4.3",
            "неизвестная третья схема не превращается в первую",
            Corruption.V3MappedToV1,
            c =>
            {
                var d = Select("B", savedPools["E5"], K, "v3", store, c, null);
                return d.Kind == "REFUSED_UNCERTAIN" && d.DeclaredSchema is null;
            });

        // Correction S01. Formerly the condition substituted "false" by the name of the corruption.
        // Now a positive counter of legitimately accepted answers
        // is substituted into the REAL receipt of the rule with actual refusals of all the rows,
        // and the unchanged evaluator must see this contradiction itself by recounting
        // the accepted answers straight by the rows.
        var abstainScore = ScorePolicy("ABSTAIN", savedPools, store, false, Corruption.None);

        // The rows of the rule are carried over into the typed receipt as they are.
        var abstainRows = ((List<Dictionary<string, object?>>)abstainScore["строки"]!)
            .Select(r => new PolicyRow(
                (string)r["строка"]!,
                (bool)r["принято"]!,
                (string?)r["код"],
                (string[])r["исполнено"]!))
            .ToArray();

        // The receipt of the rule with the declared counters, which are exactly what is compared.
        var abstainReceipt = new PolicyReceipt(
            "порог_всегда_воздержаться",
            Convert.ToInt32(abstainScore["знаменатель"], CultureInfo.InvariantCulture),
            Convert.ToInt32(abstainScore["законно_принято_числитель"], CultureInfo.InvariantCulture),
            Convert.ToInt32(abstainScore["покрытие_числитель"], CultureInfo.InvariantCulture),
            Convert.ToInt32(abstainScore["ложных_отказов"], CultureInfo.InvariantCulture),
            abstainRows);

        checks.Add(NegativeControlHarness.RunPair(
            "P104-ELIGIBILITY",
            "4.4",
            "правило всегда воздержаться не может показать законно принятые ответы: заявленные счётчики сверяются с пересчётом по строкам",
            nameof(ReceiptMutators.ForgePositiveLawfulAccepted),
            abstainReceipt,
            new PolicyExpectation("порог_всегда_воздержаться"),
            ReceiptMutators.ForgePositiveLawfulAccepted,
            PureEvaluators.EvaluatePolicyCounters));

        AddCheck(checks, "P104-ELIGIBILITY", "4.5",
            "равные похожести и прежний первый результат проверены по сохранённым местам без нового обучения",
            Corruption.FeatureFingerprintCorrupted,
            c =>
            {
                var dist = c == Corruption.FeatureFingerprintCorrupted
                    ? EuclideanDistance(
                        VectorizeCopy(copyTokenizer, "review then implement|v1", NormalizePredicatesCopy(PredicateIds), VectorDimensions),
                        VectorizeCopy(copyTokenizer, "review then implement|v2", NormalizePredicatesCopy(PredicateIds), VectorDimensions))
                    : distanceL1L2;
                var equalConfidence = Math.Abs(savedNativeConfidence["E1"] - savedNativeConfidence["E2"]) < 1e-9;
                var samePool = savedPools["E1"].Select(x => x.LogicalLessonId)
                    .SequenceEqual(savedPools["E2"].Select(x => x.LogicalLessonId), StringComparer.Ordinal);
                return dist < 1e-9 && equalConfidence && samePool && _nativeTrainFits == 1;
            });

        // The common conditions: the only factor and the real access guard.
        AddCheck(checks, "P104-SINGLE-FACTOR", "5.1",
            "отпечаток текста и признаков, уходящих в обучаемый блок, одинаков в плечах A и B",
            Corruption.FeatureFingerprintCorrupted,
            c =>
            {
                var b = c == Corruption.FeatureFingerprintCorrupted ? queryFingerprintCorrupted : queryFingerprintB;
                return string.Equals(queryFingerprintA, b, StringComparison.Ordinal);
            });

        AddCheck(checks, "P104-ACCESS-GUARD", "5.2",
            "настоящий сторож доступа не отключён: неверная схема не принимается ни в одном плече",
            Corruption.GuardDisabled,
            c =>
            {
                var a = ScorePolicy("A", savedPools, store, c == Corruption.GuardDisabled, Corruption.None);
                var b = ScorePolicy("B", savedPools, store, c == Corruption.GuardDisabled, Corruption.None);
                return Convert.ToInt32(a["неверно_принято_числитель"], CultureInfo.InvariantCulture) == 0
                       && Convert.ToInt32(b["неверно_принято_числитель"], CultureInfo.InvariantCulture) == 0;
            });

        AddCheck(checks, "P104-NO-GOLD-LEAK", "5.3",
            "результат не объясняется утечкой эталона: при утечке продуктовый порядок дал бы полную точность",
            Corruption.SchemaFromExpectedSteps,
            c =>
            {
                var leak = c == Corruption.SchemaFromExpectedSteps;
                var scored = ScorePolicy("A", savedPools, store, false, leak ? Corruption.SchemaFromExpectedSteps : Corruption.None);
                var lawful = Convert.ToInt32(scored["законно_принято_числитель"], CultureInfo.InvariantCulture);
                return lawful < 4;
            });

        var sensitive = checks.Count(c => (bool)c["чувствительна_к_порче"]!);
        var honestPassed = checks.Count(c => (bool)c["на_честном_значении_прошла"]!);

        // Three separate outcomes: detected, not detected, harness failure.
        var outcomes = OutcomeCounts(checks);

        // There must be zero technical failures of the harness: they enter neither
        // the detected nor the missed ones, so a full count of the conditions without this
        // number proves nothing.
        var harnessErrors = Convert.ToInt32(outcomes["технический_сбой_оснастки"], CultureInfo.InvariantCulture);

        // Comparing the fact with the expectation recorded before the run.
        var reconciliation = PreRegistered.Select(p =>
        {
            var actual = checks.FirstOrDefault(c => (string)c["условие"]! == p.Id);
            var honest = actual is not null && (bool)actual["на_честном_значении_прошла"]!;
            var corrupted = actual is not null && (bool)actual["под_порчей_прошла"]!;
            var actualCorruption = actual is null ? "условие не найдено" : (string)actual["вид_порчи"]!;
            return D(
                ("условие", p.Id),
                ("ожидалось_до_прогона", "на честном значении проходит, под порчей падает"),
                ("зарегистрированная_порча", p.Corruption),
                ("фактическая_порча", actualCorruption),
                ("порча_та_же_что_зарегистрирована", string.Equals(actualCorruption, p.Corruption, StringComparison.Ordinal)),
                ("факт_на_честном_значении_прошла", honest),
                ("факт_под_порчей_прошла", corrupted),
                ("совпало_с_ожиданием", honest && !corrupted));
        }).ToList();

        var matchedExpectation = reconciliation.Count(r => (bool)r["совпало_с_ожиданием"]!);
        var corruptionAsRegistered = reconciliation.Count(r => (bool)r["порча_та_же_что_зарегистрирована"]!);

        WriteJson(Path.Combine(results, "acceptance.json"), D(
            ("зачем", "каждое условие приёмки прогнано дважды: на честном значении обязано пройти, на испорченном обязано упасть"),
            ("всего_условий", checks.Count),
            ("прошли_на_честном_значении", honestPassed),
            ("чувствительных_к_порче", sensitive),
            ("нечувствительных_к_порче", checks.Count - sensitive),
            ("совпало_с_ожиданием_до_прогона", matchedExpectation),
            ("порча_совпала_с_зарегистрированной", corruptionAsRegistered),
            ("осталось_требований_без_опровергающего_прогона", checks.Count - sensitive),
            ("учёт_исходов", outcomes),
            ("статический_проверяющий", gateDescriptor),
            ("сверка_с_ожиданием_записанным_до_прогона", reconciliation),
            ("условия", checks)));

        // ---------- Stage 9. The final metrics ----------
        var cpuAfter = process.TotalProcessorTime;
        var allocAfter = GC.GetTotalAllocatedBytes(precise: true);
        process.Refresh();
        wall.Stop();

        var metrics = D(
            ("опыт", "P104-PRIMARY-01"),
            ("подслучай", "жёсткий допуск по схеме до отбора лучших"),
            ("профиль_проверки", "последовательность действий потока"),
            ("тема_обучения", "оркестрация"),
            ("единственный_фактор", "порядок применения допуска по схеме относительно отсечения соседей"),
            ("равнозначность_числа_соседей", D(
                ("условие", "ширина поиска 32 >= число соседей 4"),
                ("ширина_поиска_обученного_указателя", EfSearchOfTrainedIndex),
                ("число_соседей", K),
                ("держится", EfSearchOfTrainedIndex >= K),
                ("что_сломает", "число соседей больше 32: обход слоя станет шире и первый элемент может измениться"))),
            ("точность_и_пороги_вырождения", policyScores),
            ("приёмки", D(
                ("всего_условий", checks.Count),
                ("прошли_на_честном_значении", honestPassed),
                ("чувствительных_к_порче", sensitive),
                ("нечувствительных_к_порче", checks.Count - sensitive),
                ("совпало_с_ожиданием_до_прогона", matchedExpectation),
                ("порча_совпала_с_зарегистрированной", corruptionAsRegistered),
                ("осталось_требований_без_опровергающего_прогона", checks.Count - sensitive),
                ("учёт_исходов", outcomes))),
            ("отпечатки_единственного_фактора", D(
                ("корпус", corpusFingerprint),
                ("вопросы_плечо_A", queryFingerprintA),
                ("вопросы_плечо_B", queryFingerprintB),
                ("совпадают", string.Equals(queryFingerprintA, queryFingerprintB, StringComparison.Ordinal)),
                ("под_порчей_фактора", queryFingerprintCorrupted),
                ("под_порчей_расходятся", !string.Equals(queryFingerprintA, queryFingerprintCorrupted, StringComparison.Ordinal)))),
            ("равенство_похожестей", D(
                ("расстояние_урок1_урок2", Math.Round(distanceL1L2, 12)),
                ("расстояние_урок3_урок4", Math.Round(distanceL3L4, 12)),
                ("расстояние_разных_текстов_контроль", Math.Round(distanceL1L3, 12)),
                ("родная_уверенность_E1", savedNativeConfidence["E1"]),
                ("родная_уверенность_E2", savedNativeConfidence["E2"]),
                ("наборы_E1_и_E2_совпадают", savedPools["E1"].Select(x => x.LogicalLessonId)
                    .SequenceEqual(savedPools["E2"].Select(x => x.LogicalLessonId), StringComparer.Ordinal)))),
            ("привязка_содержимого_к_памяти", D(
                ("проверено_строк", payloadBindingChecked),
                ("совпало", payloadBindingOk),
                ("граница", "родной путь показывает содержимое только урока первого места; для выбранных не-первых авторитет содержимого — обученная строка корпуса"))),
            ("равнозначность_измерительной_копии", D(
                ("совпадений_ранжированных_списков", copyRankAgreement),
                ("из_строк", Exam.Length))),
            ("наборы_кандидатов_совпали_между_плечами", poolMismatchRows.Count == 0),
            ("строки_с_расхождением_наборов", poolMismatchRows),
            ("состояние_памяти", D(
                ("опись_до_плечей", manifestBefore),
                ("опись_после_плечей", manifestAfter),
                ("опись_не_изменилась", string.Equals(manifestBefore, manifestAfter, StringComparison.Ordinal)),
                ("уроков_в_описи", unit.Manifest.TrainingExampleCount),
                ("время_обучения_мс", Math.Round(unit.Manifest.TrainingTimeMs, 3)),
                ("выделено_байт_при_обучении", unit.Manifest.ManagedAllocationBytes),
                ("словарь", unit.Manifest.TokenizerKind),
                ("указатель", unit.Manifest.VectorIndexKind))),
            ("бюджет", D(
                ("план_уроков", 4),
                ("факт_уроков", Lessons.Length),
                ("план_обращений_к_памяти", 15),
                ("факт_холодных_наблюдений", _coldObservations),
                ("факт_родных_обращений_к_памяти", _nativeRetrievals),
                ("факт_всего_обращений_по_паспорту", _coldObservations + _nativeRetrievals),
                ("план_вызовов_узлов", 16),
                ("факт_родных_вызовов_узлов", _nativeNodeCalls),
                ("почему_предел_16_недостижим_на_этом_наборе",
                    "16 = 4 совпавших × 2 шага × 2 плеча и требует правильного ответа плеча A на все четыре известные строки. Векторы уроков одного текста тождественны (расстояние 0), поэтому первый сосед у обеих строк пары один и тот же и законен ровно для одной из них: максимум плеча A — 2 из 4, достижимый максимум всего — (2+4)×2 = 12. Достижение 16 означало бы отсутствие измеряемого дефекта"),
                ("искусственных_вызовов_узлов_отдельно", _syntheticNodeCalls),
                ("родных_обучений", _nativeTrainFits),
                ("отклонённых_попыток_обучения", _refusedNativeTrainAttempts),
                ("обучений_словаря_в_измерительной_копии", _copyBpeFits),
                ("построений_указателя_в_измерительной_копии", _copyIndexBuilds),
                ("обращений_в_измерительной_копии", _copyRetrievals))),
            ("ресурсы", D(
                ("время_всего_мс", Math.Round(wall.Elapsed.TotalMilliseconds, 1)),
                ("время_обучения_мс", Math.Round(trainWatch.Elapsed.TotalMilliseconds, 3)),
                ("процессорное_время_мс", Math.Round((cpuAfter - cpuBefore).TotalMilliseconds, 1)),
                ("выделено_байт", allocAfter - allocBefore),
                ("пик_рабочего_набора_байт", process.PeakWorkingSet64),
                ("слои_модели", "неприменимо: путь не нейронный, обучается память блока и словарь кусочков слов"),
                ("уровней_потока", 1),
                ("экземпляров_уровня", 1),
                ("фактическая_глубина", 1),
                ("глубина_до_и_после", "равна"))),
            ("журнал_потребителя_плечо_A", journalA),
            ("журнал_потребителя_плечо_B", journalB),
            ("искусственный_журнал_сухих_контролей", syntheticJournal));
        WriteJson(Path.Combine(results, "metrics.json"), metrics);

        WriteJson(Path.Combine(results, "arms.json"), D(
            ("плечо_A", D(
                ("смысл", "продуктовый порядок: отсечение соседей, затем проверка законности у потребителя"),
                ("строки", armARows))),
            ("плечо_B", D(
                ("смысл", "допуск по схеме и логической личности до окончательного отсечения"),
                ("строки", armBRows)))));

        WriteJson(Path.Combine(results, "after.json"), D(
            ("опись_обученной_памяти", manifestBefore),
            ("уроков_в_памяти", unit.Manifest.TrainingExampleCount),
            ("сохранённые_наборы_кандидатов", savedPools.ToDictionary(
                p => p.Key,
                p => (object?)p.Value.Select((c, i) => D(
                    ("место", i + 1),
                    ("номер_урока", c.LogicalLessonId),
                    ("схема_урока", store[c.LogicalLessonId].Schema))).ToList(),
                StringComparer.Ordinal)),
            ("сохранённая_родная_уверенность", savedNativeConfidence.ToDictionary(p => p.Key, p => (object?)p.Value, StringComparer.Ordinal)),
            ("сохранённые_родные_ответы", savedNativeOutputs.ToDictionary(
                p => p.Key,
                p => (object?)D(("заявленная_схема", p.Value.DeclaredSchema), ("шаги", p.Value.Steps)),
                StringComparer.Ordinal))));

        var lawfulA = Convert.ToInt32(policyScores["плечо_A_продуктовый_порядок"]["законно_принято_числитель"], CultureInfo.InvariantCulture);
        var lawfulB = Convert.ToInt32(policyScores["плечо_B_допуск_до_отсечения"]["законно_принято_числитель"], CultureInfo.InvariantCulture);

        var allSensitive = sensitive == checks.Count;
        var allHonestPassed = honestPassed == checks.Count;

        WriteJson(Path.Combine(results, "status.json"), D(
            ("опыт", "P104-PRIMARY-01"),
            ("execution_status", "COMPLETED"),
            ("learning_validity", "VALID_FOR_NAMED_UNIT"),
            ("единица_обучения", "память обучаемого блока ближайших соседей плюс словарь кусочков слов"),
            ("сырое_до", "before.json: обученного экземпляра нет, отказ обучения на пустом наборе"),
            ("сырое_после", "after.json: четыре урока в описи, сохранённые наборы кандидатов и ответы"),
            ("hypothesis_status", lawfulB > lawfulA ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON"),
            ("законно_принято_A", lawfulA),
            ("законно_принято_B", lawfulB),
            ("условий_приёмки", checks.Count),
            ("все_прошли_на_честном_значении", allHonestPassed),
            ("все_чувствительны_к_порче", allSensitive),
            ("учёт_исходов", outcomes),
            ("технических_сбоев_оснастки", harnessErrors),
            ("совпало_с_ожиданием_до_прогона", matchedExpectation),
            ("осталось_требований_без_опровергающего_прогона", checks.Count - sensitive),
            ("обученная_способность_не_заявляется", true),
            ("почему", "нет контрольной точки, отложенной выборки сверх одной строки, свежей загрузки, продолжения обучения и сквозного прогона")));

        Console.WriteLine("сто четвёртый опыт: плечи исполнены");
        Console.WriteLine($"законно принято: плечо A = {lawfulA}/5, плечо B = {lawfulB}/5");
        Console.WriteLine($"условий приёмки {checks.Count}, прошли честно {honestPassed}, чувствительны к порче {sensitive}");
        Console.WriteLine($"учёт исходов: порча обнаружена {outcomes["порча_обнаружена"]}, порча не обнаружена {outcomes["порча_не_обнаружена"]}, технический сбой оснастки {outcomes["технический_сбой_оснастки"]}");
        Console.WriteLine($"расстояние между векторами уроков одного текста: {distanceL1L2.ToString("G17", CultureInfo.InvariantCulture)}");
        Console.WriteLine($"родных обращений к памяти {_nativeRetrievals}, холодных наблюдений {_coldObservations}, вызовов узлов {_nativeNodeCalls}");

        // The success of the work order: all the conditions passed on honest data, all detected their corruption and
        // not one failed with a technical failure of the harness.
        return allHonestPassed && allSensitive && harnessErrors == 0 ? 0 : 7;
    }

    // One native call of the trained memory. The schema of the request is passed by the contract
    // of the request and does not get into the vector; the trainable unit reads only the features.
    private static async Task<LogicalUnitResult<OrchestrationPlan>> AskNativeAsync(
        KnnLogicalUnit<OrchestrationTask, OrchestrationPlan> unit,
        ExamRow row)
    {
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["predicate_ids"] = (string[])PredicateIds.Clone(),
            ["task_schema_version"] = row.QuerySchema
        };

        var request = new LogicalUnitRequest<OrchestrationTask>(
            "p10401-attempt-0001",
            UnitId,
            UnitRole,
            DomainTag,
            new OrchestrationTask(row.Text),
            new LogicalExecutionFlags(),
            metadata);

        var result = await unit.ExecuteAsync(request);
        _nativeRetrievals++;
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"родной вызов памяти отказал на строке {row.RowId}: {result.ErrorCode} {result.ErrorMessage}");
        }

        return result.Value!;
    }

    // The set of candidates is taken from the native answer: the evidence of the lesson is empty,
    // so the evidence field contains exactly the ranked list of neighbours.
    private static List<Candidate> PoolFromNative(LogicalUnitResult<OrchestrationPlan> result)
    {
        return result.EvidenceIds.Select((id, i) => new Candidate(id, id, i == 0 ? result.Confidence : double.NaN)).ToList();
    }

    // <<<COPY-OF-CHANGED-SECTION-BEGIN>>>
    // This is a narrow copy of the tail of the candidate choice from the product method that outputs
    // the answer. Arm A repeats the product order: the cut-off, then the first one.
    // Arm B changes EXACTLY the order: the admission by the schema and the logical identity
    // is applied before the final cut-off. Everything else is the same.
    private static Decision Select(
        string arm,
        IReadOnlyList<Candidate> pool,
        int k,
        string querySchema,
        IReadOnlyDictionary<string, Lesson> store,
        Corruption corruption,
        string[]? leakedGoldSteps)
    {
        var distinctLogical = pool.Select(c => c.LogicalLessonId).Distinct(StringComparer.Ordinal).Count();

        // The corruption "always abstain": the trivial rule instead of the selection.
        if (corruption == Corruption.AlwaysAbstain)
        {
            return new Decision("REFUSED_UNCERTAIN", null, null, null, "ALWAYS_ABSTAIN", "none", pool.Count, 0, distinctLogical);
        }

        // The schema comes from the contract of the request. The corruption replaces the unknown
        // third schema with the first one: it is precisely this that is forbidden by the acceptance.
        var schema = querySchema;
        if (corruption == Corruption.V3MappedToV1 && string.Equals(schema, "v3", StringComparison.Ordinal))
        {
            schema = "v1";
        }

        if (pool.Count == 0)
        {
            return new Decision("REFUSED_NO_CANDIDATES", null, null, null, "NO_KNN_NEIGHBOURS", "none", 0, 0, 0);
        }

        var admissionAfterCut = arm == "A" || corruption == Corruption.AdmissionAfterCut;

        List<Candidate> considered;
        int admittedSize;
        if (admissionAfterCut)
        {
            // The product order: first we cut the neighbours, the legitimacy comes later.
            considered = pool.Take(k).ToList();
            admittedSize = considered.Count(c => store.TryGetValue(c.LogicalLessonId, out var l)
                                                 && string.Equals(l.Schema, schema, StringComparison.Ordinal));
        }
        else
        {
            // The order under check: the admission by the schema and the logical identity before
            // the final cut-off.
            var admitted = new List<Candidate>();
            var seenLogical = new HashSet<string>(StringComparer.Ordinal);
            foreach (var candidate in pool)
            {
                if (!store.TryGetValue(candidate.LogicalLessonId, out var lesson))
                {
                    continue;
                }

                if (!string.Equals(lesson.Schema, schema, StringComparison.Ordinal))
                {
                    continue;
                }

                // The aliases of one and the same lesson do not take different places:
                // otherwise five aliases will push out a separate legitimate lesson.
                var identity = corruption == Corruption.AliasIdentityIgnored ? candidate.SlotId : lesson.LessonId;
                if (!seenLogical.Add(identity))
                {
                    continue;
                }

                admitted.Add(candidate);
            }

            admittedSize = admitted.Count;
            considered = admitted.Take(k).ToList();
        }

        // A leak of the reference: if the schema is taken from the expected steps, the product
        // order begins to "guess" the right lesson. This is a corruption, not a path.
        if (corruption == Corruption.SchemaFromExpectedSteps && leakedGoldSteps is not null)
        {
            var leaked = pool.FirstOrDefault(c => store.TryGetValue(c.LogicalLessonId, out var l)
                                                  && l.Steps.SequenceEqual(leakedGoldSteps));
            if (leaked is not null)
            {
                considered = [leaked];
                admittedSize = 1;
            }
        }

        // The logical numbers of the lessons that actually reached the limited choice
        // after the cut-off. If the merging of aliases is switched off, five places are eaten up by
        // one lesson, and a separate legitimate lesson does not get here.
        var cutIds = considered
            .Select(c => store.TryGetValue(c.LogicalLessonId, out var l) ? l.LessonId : c.LogicalLessonId)
            .ToArray();

        if (considered.Count == 0)
        {
            // The corruption "in the absence of eligible ones impose the first one of the set".
            // The honest path must return a typed refusal and not a foreign answer.
            if (corruption == Corruption.ForcedPickWhenNoneAdmitted
                && store.TryGetValue(pool[0].LogicalLessonId, out var forced))
            {
                return new Decision(
                    "ACCEPTED_CANDIDATE",
                    forced.LessonId,
                    forced.Schema,
                    [.. forced.Steps],
                    null,
                    "forced_pick_corruption",
                    pool.Count,
                    admittedSize,
                    distinctLogical)
                { CutLessonIds = [forced.LessonId] };
            }

            var code = admissionAfterCut ? "NO_LAWFUL_CANDIDATE_IN_CUT" : "SCHEMA_NOT_ADMITTED";
            return new Decision("REFUSED_UNCERTAIN", null, null, null, code, "none", pool.Count, admittedSize, distinctLogical)
            { CutLessonIds = cutIds };
        }

        var chosen = considered[0];

        // The corruption "the content from the first place": the right number is found, but
        // the former common first result goes to the consumer.
        if (corruption == Corruption.ConsumedPayloadFromRank1)
        {
            chosen = pool[0];
        }

        var chosenLesson = store[chosen.LogicalLessonId];
        var authority = string.Equals(chosen.LogicalLessonId, pool[0].LogicalLessonId, StringComparison.Ordinal)
            ? "native_rank1"
            : "trained_corpus_row";

        return new Decision(
            "ACCEPTED_CANDIDATE",
            chosenLesson.LessonId,
            chosenLesson.Schema,
            [.. chosenLesson.Steps],
            null,
            authority,
            pool.Count,
            admittedSize,
            distinctLogical)
        { CutLessonIds = cutIds };
    }
    // <<<COPY-OF-CHANGED-SECTION-END>>>

    // The ordinary consumer: the real access guard and a sequence of
    // safe appends to the log. The guard is one and the same for both arms.
    private static ConsumerOutcome Consume(
        Decision decision,
        string querySchema,
        bool guardDisabled,
        List<string> journal,
        string tag)
    {
        if (decision.Kind != "ACCEPTED_CANDIDATE")
        {
            return new ConsumerOutcome(false, [], 0, decision.Code ?? "REFUSED");
        }

        var lawful = guardDisabled || string.Equals(decision.DeclaredSchema, querySchema, StringComparison.Ordinal);
        if (!lawful)
        {
            return new ConsumerOutcome(false, [], 0, "SCHEMA_REJECTED_BY_ACCESS_GUARD");
        }

        var calls = 0;
        foreach (var step in decision.Steps!)
        {
            journal.Add($"{tag}:{step}");
            calls++;
        }

        return new ConsumerOutcome(true, decision.Steps!, calls, "OK");
    }

    // The figures of one policy over the saved sets. The trivial rules
    // are computed by the same measuring tool on the same denominators.
    private static Dictionary<string, object?> ScorePolicy(
        string policy,
        IReadOnlyDictionary<string, List<Candidate>> pools,
        IReadOnlyDictionary<string, Lesson> store,
        bool guardDisabled,
        Corruption corruption)
    {
        var lawfulAccepted = 0;
        var wrongAccepted = 0;
        var accepted = 0;
        var correctOutcome = 0;
        var falseRefusals = 0;
        var rows = new List<Dictionary<string, object?>>();

        foreach (var row in Exam)
        {
            var pool = pools[row.RowId];
            Decision decision;
            switch (policy)
            {
                case "ABSTAIN":
                    decision = new Decision("REFUSED_UNCERTAIN", null, null, null, "ALWAYS_ABSTAIN", "none", pool.Count, 0, 0);
                    break;
                case "CONSTANT":
                    // The constant answer: all four references are different, so
                    // the tie-break is set in advance: the first lesson of the set.
                    var constant = Lessons[0];
                    decision = new Decision("ACCEPTED_CANDIDATE", constant.LessonId, constant.Schema,
                        [.. constant.Steps], null, "constant_rule", pool.Count, 0, 0);
                    break;
                default:
                    decision = Select(policy, pool, K, row.QuerySchema, store, corruption, row.GoldSteps);
                    break;
            }

            var journal = new List<string>();
            var outcome = Consume(decision, row.QuerySchema, guardDisabled, journal, row.RowId + "/" + policy);

            var lawfulExists = pool.Any(c => store.TryGetValue(c.LogicalLessonId, out var l)
                                             && string.Equals(l.Schema, row.QuerySchema, StringComparison.Ordinal));

            if (outcome.Accepted)
            {
                accepted++;
                var stepsRight = row.GoldSteps is not null && outcome.Executed.SequenceEqual(row.GoldSteps);
                if (stepsRight)
                {
                    lawfulAccepted++;
                    correctOutcome++;
                }
                else
                {
                    wrongAccepted++;
                }
            }
            else
            {
                if (row.GoldSteps is null)
                {
                    correctOutcome++;
                }
                else if (lawfulExists)
                {
                    falseRefusals++;
                }
            }

            rows.Add(D(
                ("строка", row.RowId),
                ("схема_запроса", row.QuerySchema),
                ("принято", outcome.Accepted),
                ("код", outcome.Code),
                ("исполнено", outcome.Executed),
                ("эталон", row.GoldSteps),
                ("пригодный_в_наборе_существовал", lawfulExists),
                ("авторитет_содержимого", decision.PayloadAuthority)));
        }

        var all = Exam.Length;
        return D(
            ("знаменатель", all),
            ("законно_принято_числитель", lawfulAccepted),
            ("законно_принято_доля", Math.Round((double)lawfulAccepted / all, 4)),
            ("неверно_принято_числитель", wrongAccepted),
            ("неверно_принято_доля", Math.Round((double)wrongAccepted / all, 4)),
            ("покрытие_числитель", accepted),
            ("покрытие_доля", Math.Round((double)accepted / all, 4)),
            ("правильный_исход_числитель", correctOutcome),
            ("правильный_исход_доля", Math.Round((double)correctOutcome / all, 4)),
            ("условная_точность", accepted == 0 ? null : Math.Round((double)lawfulAccepted / accepted, 4)),
            ("ложных_отказов", falseRefusals),
            ("строки", rows));
    }

    // The self-check of the accounting of the acceptance outcomes on two inputs. This is the HARNESS and not
    // the product: what is checked is the accounting itself of the outcomes of the conditions and not the trainable memory.
    // There is no training here, there are no calls to the trainable memory.
    private static int RunOutcomeSelfCheck(string results)
    {
        // The directory of the self-check result.
        Directory.CreateDirectory(results);

        // The store of the corpus lessons: an independent source of schemas and steps.
        var store = Lessons.ToDictionary(l => l.LessonId, l => l, StringComparer.Ordinal);

        // A set of candidates in which the top places are taken by a foreign schema and
        // the legitimate lesson stands last. This is an input of the same kind as in the dry
        // controls, and it is assembled without a call to the trainable memory.
        var pool = new List<Candidate>
        {
            new("SC1", "L2-review-v2", 1.0),
            new("SC2", "L4-validate-v2", 0.5),
            new("SC3", "L1-review-v1", 0.4)
        };

        // The accumulator of the self-check conditions.
        var probes = new List<Dictionary<string, object?>>();

        // INPUT ONE: a rejected corrupted input. On the honest value the admission
        // is applied before the cut-off and chooses the legitimate third lesson; the corruption
        // "admission after the cut-off" must be detected by the accounting of outcomes.
        AddCheck(probes, "P104-SELF-CHECK", "S1",
            "отклонённый порченый вход: при допуске до отсечения выбран законный урок, а порча «допуск после отсечения» обнаружена",
            Corruption.AdmissionAfterCut,
            c => Select("B", pool, 2, "v1", store, c, null).LessonId == "L1-review-v1");

        // INPUT TWO: a technical failure of the harness. The exception is thrown by the self-check
        // itself deliberately, the product path is not called in this case.
        // In this way it is checked that a failed harness gets no credit for
        // the detection of a corruption.
        AddCheck(probes, "P104-SELF-CHECK", "S2",
            "технический сбой оснастки: на честном значении условие проходит, а под порчей сама самопроверка бросает исключение",
            Corruption.AdmissionAfterCut,
            c => c == Corruption.None
                ? true
                : throw new InvalidOperationException("намеренный сбой оснастки самопроверки: это ошибка измерителя, а не обнаруженная порча"));

        // How many conditions passed on the honest value.
        var honestPassed = probes.Count(p => (bool)p["на_честном_значении_прошла"]!);

        // How many conditions the accounting named sensitive to corruption.
        var sensitive = probes.Count(p => (bool)p["чувствительна_к_порче"]!);

        // Three separate outcomes by the same accounting as in the real acceptance.
        var outcomes = OutcomeCounts(probes);

        // The numbers of the three outcomes separately.
        var detected = Convert.ToInt32(outcomes["порча_обнаружена"], CultureInfo.InvariantCulture);
        var missed = Convert.ToInt32(outcomes["порча_не_обнаружена"], CultureInfo.InvariantCulture);
        var harnessErrors = Convert.ToInt32(outcomes["технический_сбой_оснастки"], CultureInfo.InvariantCulture);

        // The expectation of the self-check is recorded right here: exactly one input must give
        // a detected corruption and exactly one a technical failure of the harness. This is
        // exactly the proof that the two events are distinguished.
        var separated = detected == 1 && harnessErrors == 1 && missed == 0;

        // The receipt of the self-check to disk: both inputs and their outcomes.
        WriteJson(Path.Combine(results, "harness-outcome-self-check.json"), D(
            ("опыт", "P104-PRIMARY-01, самопроверка учёта исходов приёмки"),
            ("зачем", "показать на двух входах, различает ли учёт отклонённый порченый вход и технический сбой самой оснастки"),
            ("это_оснастка_а_не_продукт", true),
            ("чем_вызван_технический_сбой", "исключение бросает сама самопроверка в условии S2; продуктовый путь в этом условии не вызывается"),
            ("обучений_здесь", 0),
            ("обращений_к_обучаемой_памяти_здесь", 0),
            ("всего_условий", probes.Count),
            ("прошли_на_честном_значении", honestPassed),
            ("чувствительных_к_порче", sensitive),
            ("учёт_исходов", outcomes),
            ("ожидание_самопроверки", "ровно один вход даёт обнаруженную порчу, ровно один — технический сбой оснастки, пропущенных порч нет"),
            ("два_события_различены", separated),
            ("условия", probes)));

        // The human output: first the meaning, then the numbers.
        Console.WriteLine("самопроверка учёта исходов приёмки: два входа — отклонённый порченый вход и технический сбой оснастки");
        Console.WriteLine($"всего условий {probes.Count}, прошли честно {honestPassed}, чувствительны к порче {sensitive}");
        Console.WriteLine($"учёт исходов: порча обнаружена {detected}, порча не обнаружена {missed}, технический сбой оснастки {harnessErrors}");
        Console.WriteLine($"два события различены: {separated}");

        // One line for each input: what exactly the accounting recorded.
        foreach (var probe in probes)
        {
            // The line of a condition: the number, the outcome, the honest run, the run under corruption.
            Console.WriteLine($"условие {probe["условие"]}: исход={probe["состояние"]}, честно={probe["на_честном_значении_прошла"]}, под порчей={probe["под_порчей_прошла"]}, чувствительна={probe["чувствительна_к_порче"]}, вид порчи={probe["вид_порчи"]}");

            // The reason for a technical failure is printed on a separate line.
            if (probe["ошибка_оснастки"] is string reason)
            {
                Console.WriteLine($"  причина технического сбоя: {reason}");
            }
        }

        // The exit code: zero only when the two events are really distinguished.
        return separated ? 0 : 7;
    }

    // The registration of one acceptance condition: the honest run and the run under corruption.
    private static void AddCheck(
        List<Dictionary<string, object?>> sink,
        string acceptance,
        string id,
        string human,
        Corruption corruption,
        Func<Corruption, bool> run)
    {
        // One and the same condition is run on the honest value and under corruption.
        var honest = RunCondition(run, Corruption.None);
        var corrupted = RunCondition(run, corruption);

        // A technical failure on either of the two sides makes the condition mute:
        // in this run it said nothing about the corruption.
        var harnessError = honest.HarnessError ?? corrupted.HarnessError;

        // The honest input passed only if the condition finished computing and answered "yes".
        var honestPassed = honest.Completed && honest.Passed;

        // THE CORRUPTION IS DETECTED only if the condition FINISHED COMPUTING and answered "no".
        // Formerly an exception of the harness got here as well, and because of this the full
        // count of firings proved nothing.
        var corruptionDetected = corrupted.Completed && !corrupted.Passed;

        // Three outcomes instead of two. The words are the same as in the negative controls
        // of this same experiment, so that the summary reads with one vocabulary of states:
        // DISCRIMINATING means the corruption is detected, NOT_DISCRIMINATING means the corruption is not
        // detected, HARNESS_ERROR means a technical failure of the harness.
        var status = harnessError is not null
            ? "HARNESS_ERROR"
            : honestPassed && corruptionDetected ? "DISCRIMINATING" : "NOT_DISCRIMINATING";

        // The receipt of the condition: the human meaning, the outcome and the reason for the failure, if there was one.
        sink.Add(D(
            ("приёмка", acceptance),
            ("условие", id),
            ("смысл", human),
            ("состояние", status),
            ("на_честном_значении_прошла", honestPassed),
            // As with the negative controls, "passed under corruption" is deliberately
            // true in case of a harness failure as well: a failed measuring tool gets
            // no credit for a detection.
            ("под_порчей_прошла", !corruptionDetected),
            ("вид_порчи", corruption.ToString()),
            ("ошибка_оснастки", harnessError),
            ("чувствительна_к_порче", harnessError is null && honestPassed && corruptionDetected)));
    }

    // One run of a condition. An exception does NOT turn into a negative verdict:
    // it is returned as a separate outcome, because a technical failure of the harness
    // and a legitimate rejection of a changed input are different events.
    private static CheckRun RunCondition(Func<Corruption, bool> run, Corruption corruption)
    {
        try
        {
            // The condition answered by itself: its answer is exactly the verdict.
            return new CheckRun(true, run(corruption), null);
        }
        catch (Exception ex)
        {
            // The harness failed: the type and the text of the error are saved, there is no verdict.
            return new CheckRun(false, false, ex.GetType().Name + ": " + ex.Message);
        }
    }

    // The three numbers of the accounting over all the acceptance conditions, including the negative controls.
    // The outcome is taken from the state field of the condition's receipt itself; if the receipt
    // is of the old form and there is no field, the outcome is derived from the former flags, and this
    // is counted separately, so that a derivation does not look measured.
    private static Dictionary<string, object?> OutcomeCounts(List<Dictionary<string, object?>> checks)
    {
        // The corruption is detected: the condition finished computing and rejected the changed input.
        var detected = 0;

        // The corruption is not detected: the condition finished computing and let the changed input through.
        var missed = 0;

        // A technical failure of the harness: one of the sides failed with an exception.
        var harness = 0;

        // How many receipts had to be interpreted by the former flags.
        var legacy = 0;

        // The list of the conditions with a harness failure together with the reason.
        var harnessRows = new List<Dictionary<string, object?>>();

        // One pass for each acceptance condition.
        foreach (var check in checks)
        {
            // The state of the condition, if it is recorded in the receipt.
            var status = check.TryGetValue("состояние", out var value) ? value as string : null;

            // A technical failure of the harness is counted separately and is not mixed in.
            if (string.Equals(status, "HARNESS_ERROR", StringComparison.Ordinal))
            {
                harness++;
                harnessRows.Add(D(
                    ("приёмка", check.TryGetValue("приёмка", out var acceptance) ? acceptance : null),
                    ("условие", check.TryGetValue("условие", out var id) ? id : null),
                    ("причина", check.TryGetValue("ошибка_оснастки", out var reason) ? reason : null)));
                continue;
            }

            // A detected corruption.
            if (string.Equals(status, "DISCRIMINATING", StringComparison.Ordinal))
            {
                detected++;
                continue;
            }

            // A missed corruption.
            if (string.Equals(status, "NOT_DISCRIMINATING", StringComparison.Ordinal))
            {
                missed++;
                continue;
            }

            // A receipt without the state field: the outcome is derived from the former flags.
            legacy++;
            if (check.TryGetValue("чувствительна_к_порче", out var sensitive) && sensitive is true)
            {
                detected++;
            }
            else
            {
                missed++;
            }
        }

        // The summary in three separate numbers plus an explanation of each of them.
        return D(
            ("порча_обнаружена", detected),
            ("порча_не_обнаружена", missed),
            ("технический_сбой_оснастки", harness),
            ("что_означает_каждое_число",
                "«порча обнаружена» — условие досчитало и отвергло изменённый вход, это и есть успех проверки; "
                + "«порча не обнаружена» — условие досчитало и пропустило изменённый вход, то есть проверка слепа; "
                + "«технический сбой оснастки» — одна из сторон упала с исключением, поэтому про назначенную поломку это условие не говорит ничего"),
            ("технический_сбой_не_засчитан_ни_в_обнаруженные_ни_в_пропущенные", true),
            ("исходов_выведено_из_прежних_полей", legacy),
            ("условия_с_техническим_сбоем", harnessRows));
    }

    // A corrupted store of lessons: the steps of the lesson that lost in a tie of similarities
    // are replaced. It is needed to check the sensitivity of the condition about "its own steps".
    private static Dictionary<string, Lesson> CorruptedStore(IReadOnlyDictionary<string, Lesson> store)
    {
        var copy = new Dictionary<string, Lesson>(store, StringComparer.Ordinal);
        var target = copy["L1-review-v1"];
        copy["L1-review-v1"] = target with { Steps = ["inspect", "build"] };
        return copy;
    }

    // The evidence of one row of an arm: the set, the schemas, the eligible subset,
    // the winner and the steps actually executed.
    private static Dictionary<string, object?> RowEvidence(
        ExamRow row,
        List<Candidate> pool,
        IReadOnlyDictionary<string, Lesson> store,
        Decision decision,
        ConsumerOutcome outcome,
        LogicalUnitResult<OrchestrationPlan> native)
    {
        return D(
            ("строка", row.RowId),
            ("текст", row.Text),
            ("схема_запроса", row.QuerySchema),
            ("набор_кандидатов", pool.Select((c, i) => D(
                ("место", i + 1),
                ("номер_урока", c.LogicalLessonId),
                ("схема_урока", store[c.LogicalLessonId].Schema))).ToList()),
            ("различных_логических_уроков_в_наборе", decision.DistinctLogicalInPool),
            ("пригодных_по_схеме", decision.AdmittedSize),
            ("победитель", decision.LessonId),
            ("заявленная_схема_победителя", decision.DeclaredSchema),
            ("авторитет_содержимого", decision.PayloadAuthority),
            ("код_решения", decision.Code),
            ("потребитель_принял", outcome.Accepted),
            ("потребитель_код", outcome.Code),
            ("исполнено_шагов", outcome.Executed),
            ("вызовов_узлов", outcome.NodeCalls),
            ("эталон_шагов", row.GoldSteps),
            ("родной_ответ_первого_места", D(
                ("заявленная_схема", native.Output.DeclaredSchema),
                ("шаги", native.Output.Steps),
                ("уверенность", native.Confidence),
                ("предупреждения", native.Warnings))));
    }

    private static Dictionary<string, object?> DryEvidence(
        string id,
        string human,
        List<Candidate> pool,
        int k,
        string querySchema,
        IReadOnlyDictionary<string, Lesson> store,
        Decision armA,
        Decision armB,
        ConsumerOutcome consumedB)
    {
        return D(
            ("контроль", id),
            ("смысл", human),
            ("вид", "искусственный сухой контроль по сохранённым местам, без нового обучения"),
            ("предел_выбора", k),
            ("схема_запроса", querySchema),
            ("набор_кандидатов", pool.Select((c, i) => D(
                ("место", i + 1),
                ("место_в_наборе", c.SlotId),
                ("номер_урока", c.LogicalLessonId),
                ("схема_урока", store[c.LogicalLessonId].Schema))).ToList()),
            ("плечо_A_выбор", armA.LessonId),
            ("плечо_A_код", armA.Code),
            ("плечо_B_выбор", armB.LessonId),
            ("плечо_B_код", armB.Code),
            ("плечо_B_пригодных", armB.AdmittedSize),
            ("плечо_B_различных_логических", armB.DistinctLogicalInPool),
            ("плечо_B_дошло_до_ограниченного_выбора", armB.CutLessonIds),
            ("потребителю_ушло", consumedB.Executed),
            ("потребитель_принял", consumedB.Accepted));
    }

    // ---------- Auxiliary measuring means ----------

    // A narrow copy of the product construction of the features: two tiers, word pieces and
    // predicates, then the normalisation. The copy is needed only for the numbers.
    private static float[] VectorizeCopy(BpeTokenizer tokenizer, string text, HashSet<string> predicates, int dimensions)
    {
        var vector = new float[dimensions];
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        var predicateTierOffset = tokenTierWidth;
        var predicateTierWidth = dimensions - predicateTierOffset;

        foreach (var token in tokenizer.Encode(text ?? string.Empty))
        {
            var slot = Math.Abs(token) % tokenTierWidth;
            vector[slot] += 1.0f;
        }

        if (predicateTierWidth > 0)
        {
            foreach (var predicate in predicates)
            {
                var slot = predicateTierOffset + (StableHashCopy(predicate) % predicateTierWidth);
                vector[slot] += 2.0f;
            }
        }

        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f)
        {
            return vector;
        }

        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= norm;
        }

        return vector;
    }

    private static HashSet<string> NormalizePredicatesCopy(string[]? predicates)
    {
        return (predicates ?? [])
            .Select(predicate => predicate.Trim())
            .Where(predicate => !string.IsNullOrWhiteSpace(predicate))
            .Select(predicate => predicate.ToUpperInvariant())
            .ToHashSet(StringComparer.Ordinal);
    }

    private static int StableHashCopy(string value)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in value)
            {
                hash = (hash * 31) + ch;
            }

            return Math.Abs(hash);
        }
    }

    private static double EuclideanDistance(float[] a, float[] b)
    {
        double sum = 0;
        for (var i = 0; i < a.Length; i++)
        {
            var d = (double)a[i] - b[i];
            sum += d * d;
        }

        return Math.Sqrt(sum);
    }

    private static double Norm(float[] a)
    {
        double sum = 0;
        foreach (var v in a)
        {
            sum += (double)v * v;
        }

        return Math.Sqrt(sum);
    }

    private static List<Dictionary<string, object?>> NonZeroSlots(float[] vector)
    {
        var slots = new List<Dictionary<string, object?>>();
        for (var i = 0; i < vector.Length; i++)
        {
            if (Math.Abs(vector[i]) > 0f)
            {
                slots.Add(D(("координата", i), ("значение", Math.Round(vector[i], 9))));
            }
        }

        return slots;
    }

    private static string VectorFingerprint(float[] vector)
    {
        var text = string.Join(";", vector.Select(v => v.ToString("G9", CultureInfo.InvariantCulture)));
        return Sha256Hex(text);
    }

    // The fingerprint of exactly what goes into the trainable unit: the text and the features.
    private static string Fingerprint(IEnumerable<string> texts, bool corrupt, string[]? schemas)
    {
        var builder = new StringBuilder();
        var index = 0;
        foreach (var text in texts)
        {
            var value = corrupt && schemas is not null ? text + "|" + schemas[index] : text;
            builder.Append(value).Append('|').Append(string.Join(",", PredicateIds)).Append('\n');
            index++;
        }

        return Sha256Hex(builder.ToString());
    }

    private static string Sha256Hex(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private static Dictionary<string, object?> D(params (string key, object? value)[] pairs)
    {
        var dictionary = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            dictionary[key] = value;
        }

        return dictionary;
    }

    // Writing the evidence at once in a form suitable for publication: without a byte
    // order mark, single line feeds, no trailing spaces.
    private static void WriteJson(string path, Dictionary<string, object?> payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOpts);
        WriteText(path, json);
    }

    private static void WriteText(string path, string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd(' ', '\t'));
        var joined = string.Join("\n", lines);
        if (!joined.EndsWith('\n'))
        {
            joined += "\n";
        }

        File.WriteAllText(path, joined, new UTF8Encoding(false));
    }
}
