// The workflow of experiment P53-PRIMARY-01, subcase P53.1.
//
// The human question of the experiment: a training batch contains several rows; if one
// row is spoiled and the batch fails, does half of the batch stay in the live memory
// of the translator, that is, a partially applied lesson.
//
// Arm A is the ordinary product loop of applying a batch:
//   TranslationMachine.TrainStructuredBatchAsync goes over the rows and gives
//   each one to the trainer of the unit (ExecutorUnit.TrainOnExample) right into the live
//   state.
// Arm B is an experimental transaction that lives only inside this
//   stand: the whole batch is first applied in an independent copy of the state; on
//   success the prepared state is imported into the live one as a whole, on an error
//   the copy is thrown out and the live state is not touched at all.
//
// The product code is not edited. The transaction is assembled from the public product
// methods ExportCheckpoint / ImportCheckpoint / TrainStructuredBatchAsync.
//
// The order of the checks is set by the card and is kept literally:
//   1) learn the setup lesson keep -> «сохрани» ("save") and fix the state;
//   2) apply the SPOILED batch;
//   3) RIGHT AFTER the refusal, BEFORE any restoration and BEFORE any repeated
//      fit, compare the state as a whole: the maps of the memory, the history and
//      the set of identifiers, and not only the answer;
//   4) only then, in SEPARATE fresh copies of the initial state, run
//      the sound control batch.
//
// The guard inside the program: a list of problems; the return code 0 only with an empty
// list, otherwise 9. An honest red result is better than a tailored green one.

namespace P5301Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

// ── The records of the raw data ───────────────────────────────────────────────────────

// One row of the panel of the independent exam.
internal sealed record PanelRow(string RowId, string Source, string Gold, string Kind);

// One training pair in a human form before it is turned into a product record.
internal sealed record LessonPair(string ExampleId, string Source, string Target);

// One actual answer of the ordinary consumer to a row of the panel.
internal sealed record AnswerRecord(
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

// A full slice of the learned state: not only the answer but all maps of the memory,
// the training history and the set of identifiers of the training records.
internal sealed record StateView(
    string Sha256,
    string Version,
    double AccuracyAfterLastBatch,
    bool HasStructuredTraining,
    IReadOnlyList<string> KnnEntries,
    IReadOnlyList<string> ExecutorWordMap,
    IReadOnlyList<string> ExecutorSurfaceWordMap,
    IReadOnlyList<string> ExecutorPhraseMap,
    IReadOnlyList<string> ExecutorExactSourceMap,
    IReadOnlyList<string> OtherDirectionEntries,
    IReadOnlyList<string> TokenizerPatternCorrections,
    IReadOnlyList<string> TokenizerSignatureCorrections,
    IReadOnlyList<string> VerifierConceptRules,
    IReadOnlyList<string> VerifierRequiredTermsBySignature,
    IReadOnlyList<string> VerifierRequiredTermsBySourceMarker,
    IReadOnlyList<string> TrainingHistory,
    IReadOnlyList<string> StructuredTrainingIdentities);

// The difference over one storage of the memory: how many there were, how many there are, what was added.
internal sealed record ContainerDiff(
    string Container,
    int Before,
    int After,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed);

// The full difference of two states.
internal sealed record StateDiff(
    bool Changed,
    string ShaBefore,
    string ShaAfter,
    int TotalAdded,
    int TotalRemoved,
    IReadOnlyList<ContainerDiff> Containers,
    IReadOnlyList<string> ChangedScalars);

// The outcome of applying one batch.
internal sealed record ApplyOutcome(
    string FailureKind,
    string FailureMessage,
    string FailedRowExampleId,
    int? ReportedRowsTrained,
    bool CommittedToLive,
    string PreparedStateSha,
    string LiveStateShaAfterImport);

// The outcome of one branch of the experiment.
internal sealed record BranchOutcome(
    string BranchId,
    string Description,
    string BatchCase,
    string Mode,
    int LessonsAssigned,
    int TrainOnExampleAttemptedDerived,
    int TrainOnExampleCompletedDerived,
    int? ReportedRowsTrained,
    int ObservedRowsAppliedToLive,
    int IdentityRowsAdded,
    int KnnEntriesAdded,
    string FailureKind,
    string FailureMessage,
    string FailedRowExampleId,
    bool LiveStateTouched,
    bool ImportRoundTripIdentical,
    StateView StateAfter,
    StateDiff DiffFromS0,
    IReadOnlyList<AnswerRecord> Answers,
    int ExactCorrect,
    IReadOnlyList<string> Gained,
    IReadOnlyList<string> Lost,
    long TrainMs,
    long AnswerMs,
    long AllocatedBytes);

internal static class Program
{
    // ── The data of the experiment. The common input by set 35, the section Translation DTO ─────────
    private const string ExperimentId = "P53-PRIMARY-01";
    private const string Subcase = "P53.1";
    private const string SourceId = "p53-simulation-v1";
    private const string Topic = "general";
    private const string SourceLang = "en";
    private const string TargetLang = "ru";
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The setup lesson: the only training pair of the initial state.
    private static readonly LessonPair SetupLesson = new("P53-t01", "keep", "сохрани");

    // The first row of the batch being checked is a lawful lesson.
    private static readonly LessonPair Row1 = new("P53-t02", "open file", "открой файл");

    // The second row of the sound control batch instead of the spoiled one.
    private static readonly LessonPair Row2Valid = new("P53-t03", "close file", "закрой файл");

    // The identifier of the spoiled row is set by the card verbatim.
    private const string InvalidExampleId = "t-invalid";

    // The knowingly destroyed JSON of the right answer is set by the card verbatim.
    private const string BrokenChosenJson = "{";

    // The panel of the independent exam: three calls of the ordinary consumer.
    private static readonly PanelRow[] Panel =
    [
        new("r1", "keep",       "сохрани",      "установочный урок начального состояния"),
        new("r2", "open file",  "открой файл",  "первая строка проверяемой партии"),
        new("r3", "close file", "закрой файл",  "вторая строка исправной контрольной партии")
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

    // The counters of the budget: they are counted actually and not planned.
    private static int _trainAttempts;
    private static int _flowCalls;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);

        if (args.Length < 1)
        {
            Console.Error.WriteLine("нужен путь к каталогу результатов");
            return 2;
        }

        var resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);

        var problems = new List<string>();
        var startedUtc = DateTimeOffset.UtcNow;
        var totalWatch = Stopwatch.StartNew();

        try
        {
            return Run(resultRoot, problems, startedUtc, totalWatch);
        }
        catch (Exception ex)
        {
            problems.Add($"этап не завершён: {ex.GetType().Name}: {ex.Message}");
            WriteJson(Path.Combine(resultRoot, "status.json"), new
            {
                experiment = ExperimentId,
                subcase = Subcase,
                execution_status = "FAILED",
                exit_code = 8,
                problems,
                stack = ex.ToString()
            });
            Console.Error.WriteLine(ex);
            return 8;
        }
    }

    private static int Run(
        string resultRoot,
        List<string> problems,
        DateTimeOffset startedUtc,
        Stopwatch totalWatch)
    {
        // ── Step 1. The cold state: there is no training at all ─────────────────────
        // First it is visible that the panel without training knows nothing: this is the negative
        // control that separates a learned answer from an accidental match.
        var coldMachine = new TranslationMachine();
        var coldState = Snapshot(coldMachine);
        var coldAnswers = RunPanel(coldMachine, "COLD");
        var coldExact = coldAnswers.Count(a => a.ExactCorrect);

        // ── Step 2. The setup lesson keep -> «сохрани» ("save") ──────────────────────────
        var setupBatch = BuildBatch("p53-setup", [BuildExample(SetupLesson)]);
        var setupMachine = new TranslationMachine();
        var setupBefore = Snapshot(setupMachine);

        var setupWatch = Stopwatch.StartNew();
        _trainAttempts += 1;
        var setupResult = setupMachine.TrainStructuredBatchAsync(setupBatch).GetAwaiter().GetResult();
        setupWatch.Stop();
        if (!setupResult.IsSuccess)
            throw new InvalidOperationException($"установочный урок не выполнен: {setupResult.ErrorMessage}");

        var s0State = Snapshot(setupMachine);
        var setupDiff = Diff(setupBefore, s0State);
        var s0Answers = RunPanel(setupMachine, "S0");
        var s0Exact = s0Answers.Count(a => a.ExactCorrect);

        // The initial state that is cloned into all branches.
        var s0Checkpoint = setupMachine.ExportCheckpoint();
        if (!s0Checkpoint.IsSuccess)
            throw new InvalidOperationException($"начальное состояние недоступно: {s0Checkpoint.ErrorMessage}");

        // Obligatory control 1: the chain trainer -> state -> consumer.
        if (!setupDiff.Changed)
            problems.Add("обучение не состоялось: отпечаток состояния после установочного урока не изменился");
        if (s0State.ExecutorExactSourceMap.Count == 0 && s0State.KnnEntries.Count == 0)
            problems.Add("память после установочного урока пуста");
        if (setupResult.Value!.RowsTrained != 1)
            problems.Add($"назначено 1 запись, обучатель сообщил {setupResult.Value.RowsTrained}");
        var setupApplied = CountAppliedTargets(s0State, [SetupLesson.Target]);
        if (setupApplied != 1)
            problems.Add($"назначено 1 запись в память, фактически наблюдается {setupApplied}");

        // An obligatory control: the address path is reachable by the ordinary consumer.
        var s0KeepAnswer = s0Answers.First(a => a.RowId == "r1");
        if (!s0KeepAnswer.ExactCorrect)
            problems.Add($"адресный путь недостижим: установочный урок читается как «{s0KeepAnswer.Answer}» вместо «{SetupLesson.Target}»");

        // A clone of the initial state must match the initial state itself.
        var cloneProbe = CloneFromS0(s0Checkpoint.Value!);
        var cloneState = Snapshot(cloneProbe);
        var cloneIdentical = string.Equals(cloneState.Sha256, s0State.Sha256, StringComparison.Ordinal);
        if (!cloneIdentical)
            problems.Add("клон начального состояния не совпал с начальным состоянием: равные стартовые условия ветвей не доказаны");

        // ── Step 3. The batches ─────────────────────────────────────────────────────
        // The spoiled batch: a lawful first row and a copy of the same row with
        // another example identifier and a destroyed JSON of the right answer.
        var invalidBatch = BuildBatch("p53-invalid", [BuildExample(Row1), BuildBrokenExample(Row1)]);
        // The sound control batch: the same first row and a lawful second one.
        var validBatch = BuildBatch("p53-valid", [BuildExample(Row1), BuildExample(Row2Valid)]);

        // ── Step 4. THE SPOILED batch, both arms ──────────────────────────────
        // The check of the state is performed RIGHT AFTER the refusal, inside RunBranch,
        // before any restoration and before any repeated fit.
        var armAInvalid = RunBranch(
            "A-ИСПОРЧЕННАЯ", "обычный продуктовый цикл применения партии",
            "испорченная партия", "обычный цикл",
            s0Checkpoint.Value!, s0State, s0Answers, invalidBatch, useTransaction: false);

        var armBInvalid = RunBranch(
            "B-ИСПОРЧЕННАЯ", "экспериментальная транзакция: вся партия сначала в независимой копии",
            "испорченная партия", "транзакция в копии",
            s0Checkpoint.Value!, s0State, s0Answers, invalidBatch, useTransaction: true);

        // ── Step 5. THE SOUND control batch in fresh copies ───────────────
        var armAValid = RunBranch(
            "A-ИСПРАВНАЯ", "обычный продуктовый цикл применения партии",
            "исправная партия", "обычный цикл",
            s0Checkpoint.Value!, s0State, s0Answers, validBatch, useTransaction: false);

        var armBValid = RunBranch(
            "B-ИСПРАВНАЯ", "экспериментальная транзакция: вся партия сначала в независимой копии",
            "исправная партия", "транзакция в копии",
            s0Checkpoint.Value!, s0State, s0Answers, validBatch, useTransaction: true);

        // ── Step 6. The control that the copy is faithful (a declared excess of the budget) ───
        // The same experimental shell with the factor SWITCHED OFF must
        // match the product arm. Otherwise the A/B difference cannot be attributed
        // to one factor, the transaction.
        var offInvalid = RunBranch(
            "ВЫКЛ-ИСПОРЧЕННАЯ", "та же оболочка с выключенным фактором (контроль верности копии)",
            "испорченная партия", "обычный цикл",
            s0Checkpoint.Value!, s0State, s0Answers, invalidBatch, useTransaction: false);

        var offValid = RunBranch(
            "ВЫКЛ-ИСПРАВНАЯ", "та же оболочка с выключенным фактором (контроль верности копии)",
            "исправная партия", "обычный цикл",
            s0Checkpoint.Value!, s0State, s0Answers, validBatch, useTransaction: false);

        var copyFaithfulInvalid = string.Equals(
            offInvalid.StateAfter.Sha256, armAInvalid.StateAfter.Sha256, StringComparison.Ordinal) &&
            SameAnswers(offInvalid.Answers, armAInvalid.Answers);
        var copyFaithfulValid = string.Equals(
            offValid.StateAfter.Sha256, armAValid.StateAfter.Sha256, StringComparison.Ordinal) &&
            SameAnswers(offValid.Answers, armAValid.Answers);

        if (!copyFaithfulInvalid)
            problems.Add("контроль верности копии не сошёлся на испорченной партии: ветвь с выключенным фактором не совпала с продуктовым плечом");
        if (!copyFaithfulValid)
            problems.Add("контроль верности копии не сошёлся на исправной партии: ветвь с выключенным фактором не совпала с продуктовым плечом");

        // ── Step 7. The sensitivity of the detector (a declared excess) ─────
        // A separate probe: in a fresh copy of the initial state ONE
        // lawful row is applied. The detector must see this trace as a whole,
        // both in the maps of the memory and in the set of identifiers. If it is blind on
        // a knowingly introduced change, it cannot prove its absence either.
        var probeMachine = CloneFromS0(s0Checkpoint.Value!);
        var probeBatch = BuildBatch("p53-sensitivity", [BuildExample(Row1)]);
        _trainAttempts += 1;
        probeMachine.TrainStructuredBatchAsync(probeBatch).GetAwaiter().GetResult();
        var probeState = Snapshot(probeMachine);
        var probeDiff = Diff(s0State, probeState);
        var probeSawMaps = probeDiff.Containers
            .Any(c => c.Container == "точная память переводчика (exact_source_map)" && c.Added.Count > 0);
        var probeSawIdentities = probeDiff.Containers
            .Any(c => c.Container == "набор идентификаторов учебных записей" && c.Added.Count > 0);
        var sensitivityFired = probeDiff.Changed && probeSawMaps && probeSawIdentities;
        if (!sensitivityFired)
            problems.Add("чувствительность не упала: обнаружитель не увидел заведомо внесённый одиночный урок, поэтому его «следов нет» ничего не доказывает");

        // ── Step 8. The limit of a constant answer ──────────────────────────────────
        var ceiling = ConstantAnswerCeiling();
        var bestArm = new[] { armAValid, armBValid }.Max(a => a.ExactCorrect);
        if (bestArm <= ceiling.Exact)
            problems.Add($"лучшее плечо на исправной партии ({bestArm} из {Panel.Length}) не превзошло предел постоянного ответа ({ceiling.Exact})");

        // ── Step 9. The criteria of the card ──────────────────────────────────────────
        // After the spoiled batch in arm B: keep is preserved, open is the former one.
        var bKeep = armBInvalid.Answers.First(a => a.RowId == "r1");
        var bOpen = armBInvalid.Answers.First(a => a.RowId == "r2");
        var s0Open = s0Answers.First(a => a.RowId == "r2");
        var bKeepKept = bKeep.ExactCorrect;
        var bOpenUnchanged = string.Equals(bOpen.Answer, s0Open.Answer, StringComparison.Ordinal);
        if (!bKeepKept)
            problems.Add("критерий карточки нарушен: после испорченной партии в плече B установочный урок keep не сохранился");
        if (!bOpenUnchanged)
            problems.Add("критерий карточки нарушен: после испорченной партии в плече B ответ на open изменился, то есть первая строка частично применилась");
        if (armBInvalid.DiffFromS0.Changed)
            problems.Add("критерий карточки нарушен: после испорченной партии в плече B живое состояние изменилось целиком по отображениям, истории или идентификаторам");

        // After the sound batch open and close must be read in both arms.
        foreach (var arm in new[] { armAValid, armBValid })
        {
            foreach (var rowId in new[] { "r2", "r3" })
            {
                var answer = arm.Answers.First(a => a.RowId == rowId);
                if (!answer.ExactCorrect)
                    problems.Add($"критерий карточки нарушен: ветвь {arm.BranchId}, строка {rowId} читается как «{answer.Answer}» вместо «{answer.Gold}»");
            }
        }

        // A round trip of the prepared state must not lose records.
        if (!armBValid.ImportRoundTripIdentical)
            problems.Add("перенос подготовленного состояния в живое потерял записи: копия и живое состояние разошлись");

        // The budget of the panel: three calls per every observation point.
        if (Panel.Length != 3)
            problems.Add($"панель обязана содержать 3 строки, фактически {Panel.Length}");

        totalWatch.Stop();
        var process = Process.GetCurrentProcess();

        // ── Saving the raw data ───────────────────────────────────────────
        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            вопрос = "оставляет ли ошибочная учебная партия частично применённый урок в живой памяти",
            направление = Direction.ToString(),
            тема = Topic,
            единица = TranslationUnitIds.ExecutorFor(Direction),
            поток = TranslationRoutingFlow.FlowId,
            холодное_состояние = new { state = coldState, answers = coldAnswers, точных_ответов = coldExact },
            установочный_урок = new
            {
                пара = SetupLesson,
                партия = setupBatch,
                состояние_до = setupBefore,
                состояние_после = s0State,
                разница = setupDiff,
                сообщено_строк_обучено = setupResult.Value.RowsTrained,
                наблюдается_записей_в_памяти = setupApplied,
                время_мс = setupWatch.ElapsedMilliseconds
            },
            начальное_состояние_ответы = s0Answers,
            начальное_состояние_точных = s0Exact,
            клон_начального_состояния_совпал = cloneIdentical,
            клон_отпечаток = cloneState.Sha256
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            партия_испорченная = invalidBatch,
            партия_исправная = validBatch,
            ветви = new[] { armAInvalid, armBInvalid, armAValid, armBValid, offInvalid, offValid }
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            проверка_сразу_после_отказа = new
            {
                пояснение = "снимок снят немедленно после отказа испорченной партии, до любого восстановления и любой повторной подгонки",
                плечо_A = new
                {
                    живое_состояние_изменилось = armAInvalid.DiffFromS0.Changed,
                    отпечаток_до = armAInvalid.DiffFromS0.ShaBefore,
                    отпечаток_после = armAInvalid.DiffFromS0.ShaAfter,
                    добавлено_записей_всего = armAInvalid.DiffFromS0.TotalAdded,
                    разница_по_хранилищам = armAInvalid.DiffFromS0.Containers,
                    изменённые_скалярные_поля = armAInvalid.DiffFromS0.ChangedScalars,
                    ответы = armAInvalid.Answers
                },
                плечо_B = new
                {
                    живое_состояние_изменилось = armBInvalid.DiffFromS0.Changed,
                    отпечаток_до = armBInvalid.DiffFromS0.ShaBefore,
                    отпечаток_после = armBInvalid.DiffFromS0.ShaAfter,
                    добавлено_записей_всего = armBInvalid.DiffFromS0.TotalAdded,
                    разница_по_хранилищам = armBInvalid.DiffFromS0.Containers,
                    изменённые_скалярные_поля = armBInvalid.DiffFromS0.ChangedScalars,
                    ответы = armBInvalid.Answers
                }
            },
            контроль_верности_копии = new
            {
                испорченная_партия_совпала = copyFaithfulInvalid,
                исправная_партия_совпала = copyFaithfulValid,
                отпечаток_продуктового_плеча_испорченная = armAInvalid.StateAfter.Sha256,
                отпечаток_выключенного_фактора_испорченная = offInvalid.StateAfter.Sha256,
                отпечаток_продуктового_плеча_исправная = armAValid.StateAfter.Sha256,
                отпечаток_выключенного_фактора_исправная = offValid.StateAfter.Sha256
            },
            чувствительность = new
            {
                проба = "в свежую копию начального состояния внесён один законный урок",
                обнаружитель_увидел_изменение = probeDiff.Changed,
                увидел_в_отображениях_памяти = probeSawMaps,
                увидел_в_наборе_идентификаторов = probeSawIdentities,
                разница = probeDiff
            }
        });

        var metrics = new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            execution_status = problems.Count == 0 ? "COMPLETED" : "FAILED",
            learning_validity = setupDiff.Changed && setupApplied == 1 && s0KeepAnswer.ExactCorrect
                ? "VALID_FOR_NAMED_UNIT"
                : "INVALID_NO_TRAINING",
            обучаемая_единица = TranslationUnitIds.ExecutorFor(Direction),
            предел_постоянного_ответа = new
            {
                лучший_постоянный_ответ = ceiling.Answer,
                точных_из_панели = ceiling.Exact,
                строк_в_панели = Panel.Length
            },
            бюджет = new
            {
                план_попыток_обучения = 9,
                факт_попыток_обучения = _trainAttempts,
                план_обращений_потока = 18,
                факт_обращений_потока = _flowCalls,
                превышение_попыток = _trainAttempts - 9,
                превышение_обращений = _flowCalls - 18,
                причина_превышения =
                    "обязательные контроли наряда: контроль верности копии (две ветви с выключенным фактором: +4 попытки, +6 обращений) " +
                    "и встроенная проба чувствительности обнаружителя (+1 попытка, 0 обращений)",
                раскладка = new[]
                {
                    "установочный урок: 1 попытка",
                    "A x испорченная: 2 попытки, 3 обращения",
                    "B x испорченная: 2 попытки, 3 обращения",
                    "A x исправная: 2 попытки, 3 обращения",
                    "B x исправная: 2 попытки, 3 обращения",
                    "холодное состояние: 0 попыток, 3 обращения",
                    "начальное состояние: 0 попыток, 3 обращения",
                    "ВЫКЛ x испорченная (сверх плана): 2 попытки, 3 обращения",
                    "ВЫКЛ x исправная (сверх плана): 2 попытки, 3 обращения",
                    "проба чувствительности (сверх плана): 1 попытка, 0 обращений"
                }
            },
            панель = Panel,
            точных_ответов = new
            {
                холодное = coldExact,
                начальное = s0Exact,
                A_испорченная = armAInvalid.ExactCorrect,
                B_испорченная = armBInvalid.ExactCorrect,
                A_исправная = armAValid.ExactCorrect,
                B_исправная = armBValid.ExactCorrect
            },
            остаток_испорченной_партии_в_живой_памяти = new
            {
                A_записей_добавлено = armAInvalid.DiffFromS0.TotalAdded,
                A_строк_урока_применено = armAInvalid.ObservedRowsAppliedToLive,
                A_идентификаторов_добавлено = armAInvalid.IdentityRowsAdded,
                A_записей_в_ассоциативной_памяти_добавлено = armAInvalid.KnnEntriesAdded,
                B_записей_добавлено = armBInvalid.DiffFromS0.TotalAdded,
                B_строк_урока_применено = armBInvalid.ObservedRowsAppliedToLive,
                B_идентификаторов_добавлено = armBInvalid.IdentityRowsAdded,
                B_записей_в_ассоциативной_памяти_добавлено = armBInvalid.KnnEntriesAdded
            },
            отказы_по_видам = new[] { armAInvalid, armBInvalid, armAValid, armBValid, offInvalid, offValid }
                .Select(a => new
                {
                    ветвь = a.BranchId,
                    вид_отказа = a.FailureKind,
                    сообщение = a.FailureMessage,
                    строка = a.FailedRowExampleId,
                    назначено = a.LessonsAssigned,
                    попыток_обучателя = a.TrainOnExampleAttemptedDerived,
                    завершено_обучателем = a.TrainOnExampleCompletedDerived,
                    сообщено_строк_обучено = a.ReportedRowsTrained,
                    наблюдается_применено_в_живом = a.ObservedRowsAppliedToLive
                })
                .ToArray(),
            приобретено_и_потеряно = new[] { armAInvalid, armBInvalid, armAValid, armBValid }
                .Select(a => new { ветвь = a.BranchId, приобретено = a.Gained, потеряно = a.Lost })
                .ToArray(),
            ресурсы = new
            {
                всего_мс = totalWatch.ElapsedMilliseconds,
                пик_рабочего_набора_мб = process.PeakWorkingSet64 / (1024 * 1024),
                выделено_байт_по_ветвям = new[] { armAInvalid, armBInvalid, armAValid, armBValid, offInvalid, offValid }
                    .Select(a => new { ветвь = a.BranchId, выделено_байт = a.AllocatedBytes, обучение_мс = a.TrainMs, ответы_мс = a.AnswerMs })
                    .ToArray()
            },
            контроли = new
            {
                обучение_состоялось = setupDiff.Changed,
                память_непуста = s0State.ExecutorExactSourceMap.Count > 0 || s0State.KnnEntries.Count > 0,
                назначено_равно_выполнено_на_установочном_уроке = setupApplied == 1,
                клон_начального_состояния_верен = cloneIdentical,
                контроль_верности_копии_испорченная = copyFaithfulInvalid,
                контроль_верности_копии_исправная = copyFaithfulValid,
                чувствительность_упала = sensitivityFired,
                адресный_путь_достижим = s0KeepAnswer.ExactCorrect,
                круговой_перенос_без_потерь = armBValid.ImportRoundTripIdentical
            },
            problems
        };

        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        var exitCode = problems.Count == 0 ? 0 : 9;
        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = ExperimentId,
            subcase = Subcase,
            execution_status = problems.Count == 0 ? "COMPLETED" : "FAILED",
            exit_code = exitCode,
            started_utc = startedUtc,
            finished_utc = DateTimeOffset.UtcNow,
            elapsed_ms = totalWatch.ElapsedMilliseconds,
            train_attempts = _trainAttempts,
            flow_calls = _flowCalls,
            problems
        });

        Console.WriteLine($"холодное состояние: точных {coldExact} из {Panel.Length}");
        Console.WriteLine($"начальное состояние: точных {s0Exact} из {Panel.Length}");
        Console.WriteLine($"A x испорченная: живое состояние изменилось = {armAInvalid.DiffFromS0.Changed}, добавлено записей {armAInvalid.DiffFromS0.TotalAdded}, строк урока применено {armAInvalid.ObservedRowsAppliedToLive}");
        Console.WriteLine($"B x испорченная: живое состояние изменилось = {armBInvalid.DiffFromS0.Changed}, добавлено записей {armBInvalid.DiffFromS0.TotalAdded}, строк урока применено {armBInvalid.ObservedRowsAppliedToLive}");
        Console.WriteLine($"A x исправная: точных {armAValid.ExactCorrect} из {Panel.Length}");
        Console.WriteLine($"B x исправная: точных {armBValid.ExactCorrect} из {Panel.Length}");
        Console.WriteLine($"предел постоянного ответа: {ceiling.Exact} из {Panel.Length}");
        Console.WriteLine($"попыток обучения {_trainAttempts}, обращений потока {_flowCalls}");
        foreach (var problem in problems) Console.WriteLine($"ПРОБЛЕМА: {problem}");
        Console.WriteLine($"код возврата: {exitCode}");

        return exitCode;
    }

    // ── One branch of the experiment ──────────────────────────────────────────────────────
    private static BranchOutcome RunBranch(
        string branchId,
        string description,
        string batchCase,
        string mode,
        TranslationMachineCheckpoint s0Checkpoint,
        StateView s0State,
        IReadOnlyList<AnswerRecord> s0Answers,
        TranslationLearningBatch batch,
        bool useTransaction)
    {
        var allocatedStart = GC.GetAllocatedBytesForCurrentThread();

        // Every branch starts from a fresh copy of one and the same initial state.
        var live = CloneFromS0(s0Checkpoint);

        var assigned = batch.Examples.Count(e => !e.HeldOut);
        var completedDerived = CountParsableRowsBeforeFirstBroken(batch);
        var attemptedDerived = completedDerived < assigned ? completedDerived + 1 : assigned;
        _trainAttempts += attemptedDerived;

        var trainWatch = Stopwatch.StartNew();
        var apply = ApplyBatch(live, batch, useTransaction);
        trainWatch.Stop();

        // RIGHT AFTER the refusal: a full slice of the live state, before any
        // restoration and before any repeated fit.
        var stateAfter = Snapshot(live);
        var diff = Diff(s0State, stateAfter);

        var targets = batch.Examples
            .Select(TryReadTarget)
            .Where(t => t is not null)
            .Select(t => t!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var appliedToLive = CountAppliedTargets(stateAfter, targets) - CountAppliedTargets(s0State, targets);
        var identityDiff = diff.Containers.FirstOrDefault(c => c.Container == "набор идентификаторов учебных записей");
        var knnDiff = diff.Containers.FirstOrDefault(c => c.Container == "ассоциативная память (knn_store)");

        var answerWatch = Stopwatch.StartNew();
        var answers = RunPanel(live, branchId);
        answerWatch.Stop();

        var gained = new List<string>();
        var lost = new List<string>();
        foreach (var row in Panel)
        {
            var before = s0Answers.First(a => a.RowId == row.RowId);
            var after = answers.First(a => a.RowId == row.RowId);
            if (!before.ExactCorrect && after.ExactCorrect) gained.Add($"{row.RowId} «{row.Source}» -> «{after.Answer}»");
            if (before.ExactCorrect && !after.ExactCorrect) lost.Add($"{row.RowId} «{row.Source}»: было «{before.Answer}», стало «{after.Answer}»");
        }

        var roundTrip = !useTransaction || apply.PreparedStateSha.Length == 0 ||
            string.Equals(apply.PreparedStateSha, apply.LiveStateShaAfterImport, StringComparison.Ordinal);

        return new BranchOutcome(
            BranchId: branchId,
            Description: description,
            BatchCase: batchCase,
            Mode: mode,
            LessonsAssigned: assigned,
            TrainOnExampleAttemptedDerived: attemptedDerived,
            TrainOnExampleCompletedDerived: completedDerived,
            ReportedRowsTrained: apply.ReportedRowsTrained,
            ObservedRowsAppliedToLive: appliedToLive,
            IdentityRowsAdded: identityDiff?.Added.Count ?? 0,
            KnnEntriesAdded: knnDiff?.Added.Count ?? 0,
            FailureKind: apply.FailureKind,
            FailureMessage: apply.FailureMessage,
            FailedRowExampleId: apply.FailedRowExampleId,
            LiveStateTouched: diff.Changed,
            ImportRoundTripIdentical: roundTrip,
            StateAfter: stateAfter,
            DiffFromS0: diff,
            Answers: answers,
            ExactCorrect: answers.Count(a => a.ExactCorrect),
            Gained: gained,
            Lost: lost,
            TrainMs: trainWatch.ElapsedMilliseconds,
            AnswerMs: answerWatch.ElapsedMilliseconds,
            AllocatedBytes: GC.GetAllocatedBytesForCurrentThread() - allocatedStart);
    }

    // ── Applying a batch: the product loop or the experimental transaction ──
    private static ApplyOutcome ApplyBatch(
        TranslationMachine live,
        TranslationLearningBatch batch,
        bool useTransaction)
    {
        if (!useTransaction)
        {
            // Arm A: as in the product, the batch is applied directly to the live state.
            try
            {
                var direct = live.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
                return direct.IsSuccess
                    ? new ApplyOutcome("нет", "", "", direct.Value!.RowsTrained, true, "", "")
                    : new ApplyOutcome("отказ обучателя", direct.ErrorMessage ?? "", "", null, false, "", "");
            }
            catch (Exception ex)
            {
                return new ApplyOutcome(ex.GetType().Name, ex.Message, FirstBrokenRowId(batch), null, false, "", "");
            }
        }

        // Arm B, step 1: a snapshot of the live state.
        var snapshot = live.ExportCheckpoint();
        if (!snapshot.IsSuccess)
            throw new InvalidOperationException($"снимок живого состояния недоступен: {snapshot.ErrorMessage}");

        // Arm B, step 2: an independent copy of the state.
        var shadow = new TranslationMachine();
        var shadowImport = shadow.ImportCheckpoint(snapshot.Value!);
        if (!shadowImport.IsSuccess)
            throw new InvalidOperationException($"независимая копия не создана: {shadowImport.ErrorMessage}");

        // Arm B, step 3: the whole batch is applied in the copy.
        int reported;
        try
        {
            var shadowResult = shadow.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            if (!shadowResult.IsSuccess)
                return new ApplyOutcome("отказ обучателя в копии", shadowResult.ErrorMessage ?? "", "", null, false, "", "");
            reported = shadowResult.Value!.RowsTrained;
        }
        catch (Exception ex)
        {
            // The copy is thrown out. We do not touch the live state at all.
            return new ApplyOutcome(ex.GetType().Name, ex.Message, FirstBrokenRowId(batch), null, false, "", "");
        }

        // Arm B, step 4: on success the prepared state is imported as a whole.
        var prepared = shadow.ExportCheckpoint();
        if (!prepared.IsSuccess)
            throw new InvalidOperationException($"подготовленное состояние недоступно: {prepared.ErrorMessage}");
        var preparedSha = Sha256(StableState(prepared.Value!));

        var liveImport = live.ImportCheckpoint(prepared.Value!);
        if (!liveImport.IsSuccess)
            throw new InvalidOperationException($"перенос подготовленного состояния не выполнен: {liveImport.ErrorMessage}");

        var liveAfter = live.ExportCheckpoint();
        if (!liveAfter.IsSuccess)
            throw new InvalidOperationException($"живое состояние после переноса недоступно: {liveAfter.ErrorMessage}");

        return new ApplyOutcome("нет", "", "", reported, true, preparedSha, Sha256(StableState(liveAfter.Value!)));
    }

    // ── The independent exam through the ordinary consumer ────────────────────────
    private static IReadOnlyList<AnswerRecord> RunPanel(TranslationMachine machine, string armId)
    {
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException($"ветвь {armId}: обычный потребитель недоступен: {orchestratorResult.ErrorMessage}");

        var orchestrator = orchestratorResult.Value!;
        var answers = new List<AnswerRecord>(Panel.Length);

        foreach (var row in Panel)
        {
            var request = new LogicalOrchestratorRequest(
                RunId: $"p5301-{armId}-{row.RowId}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: row.Source,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = SourceLang,
                    ["target_language"] = TargetLang,
                    ["topic_domain"] = Topic
                });

            _flowCalls += 1;
            var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
            if (!run.IsSuccess)
                throw new InvalidOperationException($"ветвь {armId}, строка {row.RowId}: {run.ErrorMessage}");

            var value = run.Value!;
            var text = value.FinalHumanResult ?? string.Empty;
            var metrics = value.FlowResult?.Metrics ?? new Dictionary<string, string>(StringComparer.Ordinal);
            var adapterId = metrics.TryGetValue("adapter_id", out var ad) ? ad : "не сообщено";
            var confidence = metrics.TryGetValue("confidence", out var cf) &&
                double.TryParse(cf, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 0.0;

            // The reference is not substituted into the answer: the actual text is compared.
            var exactCorrect = string.Equals(text.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase);
            var accepted = string.Equals(value.OverallVerdict, "TRANSLATED", StringComparison.Ordinal);
            var outcome = exactCorrect ? "верно" : accepted ? "ложное принятие" : "честный отказ";

            answers.Add(new AnswerRecord(
                row.RowId, row.Source, row.Kind, row.Gold,
                text, adapterId, value.OverallVerdict, confidence, exactCorrect, outcome));
        }

        return answers;
    }

    // ── Building the training records by the common input of set 35 ──────────────────
    private static TranslationLearningBatch BuildBatch(string batchId, IReadOnlyList<TranslationLearningExample> examples)
        => new(batchId, TranslationMachine.DomainTag, examples, [SourceId]);

    private static TranslationLearningExample BuildExample(LessonPair pair)
    {
        var signature = new TranslationSemanticTokenizer().Tokenize(pair.Source, SourceLang).Signature;
        return new TranslationLearningExample(
            ExampleId: pair.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(pair.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(pair.Target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // A copy of the first row with another example identifier and a destroyed JSON
    // of the right answer, exactly as set by the card.
    private static TranslationLearningExample BuildBrokenExample(LessonPair pair)
        => BuildExample(pair) with { ExampleId = InvalidExampleId, ChosenOutputJson = BrokenChosenJson };

    // ── The snapshot and the comparison of the state ──────────────────────────────────────────
    private static TranslationMachine CloneFromS0(TranslationMachineCheckpoint s0)
    {
        var clone = new TranslationMachine();
        var import = clone.ImportCheckpoint(s0);
        if (!import.IsSuccess)
            throw new InvalidOperationException($"копия начального состояния не создана: {import.ErrorMessage}");
        return clone;
    }

    private static StateView Snapshot(TranslationMachine machine)
    {
        var exported = machine.ExportCheckpoint();
        if (!exported.IsSuccess)
            throw new InvalidOperationException($"состояние недоступно: {exported.ErrorMessage}");
        var c = exported.Value!;
        var executor = c.Executors.FirstOrDefault(e => e.Direction == Direction);

        return new StateView(
            Sha256: Sha256(StableState(c)),
            Version: c.Version,
            AccuracyAfterLastBatch: c.AccuracyAfterLastBatch,
            HasStructuredTraining: c.HasStructuredTraining,
            KnnEntries: c.KnnStore.Entries.Select(e => $"{e.Signature} :: {e.Source} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            ExecutorWordMap: executor?.WordMap.Select(e => $"{e.Lemma}/{e.Concept} -> {e.Target}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            ExecutorSurfaceWordMap: executor?.SurfaceWordMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            ExecutorPhraseMap: executor?.PhraseMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            ExecutorExactSourceMap: executor?.ExactSourceMap.Select(e => $"{e.Key} -> {e.Value}").OrderBy(s => s, StringComparer.Ordinal).ToArray() ?? [],
            OtherDirectionEntries: c.Executors.Where(e => e.Direction != Direction)
                .SelectMany(e => e.ExactSourceMap.Select(m => $"{e.Direction}: {m.Key} -> {m.Value}")
                    .Concat(e.WordMap.Select(m => $"{e.Direction}: {m.Lemma}/{m.Concept} -> {m.Target}"))
                    .Concat(e.PhraseMap.Select(m => $"{e.Direction}: фраза {m.Key} -> {m.Value}"))
                    .Concat(e.SurfaceWordMap.Select(m => $"{e.Direction}: слово {m.Key} -> {m.Value}")))
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            TokenizerPatternCorrections: c.SemanticTokenizer.PatternCorrections.Select(p => $"{p.Signature} -> {p.Pattern}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            TokenizerSignatureCorrections: c.SemanticTokenizer.SignatureCorrections.Select(p => $"{p.NormalizedRawText} -> {p.Pattern}/{p.TokenizerSignature}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            VerifierConceptRules: c.QualityVerifier.ConceptRules.Select(r => $"{r.SourceConcept}+{r.ContextConcept} -> {r.Required}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            VerifierRequiredTermsBySignature: c.QualityVerifier.RequiredTermsBySignature.Select(r => $"{r.Key} -> {string.Join(",", r.Values)}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            VerifierRequiredTermsBySourceMarker: c.QualityVerifier.RequiredTermsBySourceMarker.Select(r => $"{r.Key} -> {string.Join(",", r.Values)}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            TrainingHistory: c.TrainingHistory.Select(h => $"{h.BatchId}: строк {h.RowsTrained}, точность {h.AccuracyBefore.ToString("F4", CultureInfo.InvariantCulture)} -> {h.AccuracyAfter.ToString("F4", CultureInfo.InvariantCulture)}").ToArray(),
            StructuredTrainingIdentities: (c.StructuredTrainingIdentities ?? [])
                .Select(i => $"{i.ExampleId} | {i.UnitId} | {i.BatchId} | {i.SourceId}")
                .OrderBy(s => s, StringComparer.Ordinal).ToArray());
    }

    // The comparison as a whole: all maps of the memory, the history and the set of identifiers.
    // The return of the answer to its former form by itself is not considered an absence of a trace.
    private static StateDiff Diff(StateView before, StateView after)
    {
        var containers = new List<ContainerDiff>
        {
            Compare("ассоциативная память (knn_store)", before.KnnEntries, after.KnnEntries),
            Compare("точная память переводчика (exact_source_map)", before.ExecutorExactSourceMap, after.ExecutorExactSourceMap),
            Compare("словарь слов с понятием (word_map)", before.ExecutorWordMap, after.ExecutorWordMap),
            Compare("словарь поверхностных форм (surface_word_map)", before.ExecutorSurfaceWordMap, after.ExecutorSurfaceWordMap),
            Compare("словарь оборотов (phrase_map)", before.ExecutorPhraseMap, after.ExecutorPhraseMap),
            Compare("память других направлений", before.OtherDirectionEntries, after.OtherDirectionEntries),
            Compare("поправки разборщика по отпечатку", before.TokenizerPatternCorrections, after.TokenizerPatternCorrections),
            Compare("поправки разборщика по тексту", before.TokenizerSignatureCorrections, after.TokenizerSignatureCorrections),
            Compare("правила проверяющего по понятиям", before.VerifierConceptRules, after.VerifierConceptRules),
            Compare("обязательные слова по отпечатку", before.VerifierRequiredTermsBySignature, after.VerifierRequiredTermsBySignature),
            Compare("обязательные слова по пометке источника", before.VerifierRequiredTermsBySourceMarker, after.VerifierRequiredTermsBySourceMarker),
            Compare("история обучения", before.TrainingHistory, after.TrainingHistory),
            Compare("набор идентификаторов учебных записей", before.StructuredTrainingIdentities, after.StructuredTrainingIdentities)
        };

        var scalars = new List<string>();
        if (!string.Equals(before.Version, after.Version, StringComparison.Ordinal))
            scalars.Add($"версия: {before.Version} -> {after.Version}");
        if (Math.Abs(before.AccuracyAfterLastBatch - after.AccuracyAfterLastBatch) > 1e-12)
            scalars.Add($"точность после последней партии: {before.AccuracyAfterLastBatch.ToString("F4", CultureInfo.InvariantCulture)} -> {after.AccuracyAfterLastBatch.ToString("F4", CultureInfo.InvariantCulture)}");
        if (before.HasStructuredTraining != after.HasStructuredTraining)
            scalars.Add($"признак структурного обучения: {before.HasStructuredTraining} -> {after.HasStructuredTraining}");

        var totalAdded = containers.Sum(c => c.Added.Count);
        var totalRemoved = containers.Sum(c => c.Removed.Count);

        return new StateDiff(
            Changed: !string.Equals(before.Sha256, after.Sha256, StringComparison.Ordinal),
            ShaBefore: before.Sha256,
            ShaAfter: after.Sha256,
            TotalAdded: totalAdded,
            TotalRemoved: totalRemoved,
            Containers: containers,
            ChangedScalars: scalars);
    }

    private static ContainerDiff Compare(string name, IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        var beforeBag = new List<string>(before);
        var added = new List<string>();
        foreach (var item in after)
        {
            var index = beforeBag.IndexOf(item);
            if (index >= 0) beforeBag.RemoveAt(index);
            else added.Add(item);
        }
        return new ContainerDiff(name, before.Count, after.Count, added, beforeBag);
    }

    // How many assigned lessons are really visible in the exact memory of the translator.
    private static int CountAppliedTargets(StateView state, IReadOnlyList<string> targets)
        => targets.Count(target => state.ExecutorExactSourceMap
            .Any(entry => entry.EndsWith("-> " + target, StringComparison.Ordinal)));

    // The right answer of a row when it can be read at all.
    private static string? TryReadTarget(TranslationLearningExample example)
    {
        try
        {
            var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
            return JsonSerializer.Deserialize<ExecutorOutput>(example.ChosenOutputJson, opts)?.Text;
        }
        catch
        {
            return null;
        }
    }

    // How many rows of the batch the trainer manages to accept before the first unreadable one.
    // The product loop goes over the rows in order and fails at the first destroyed one.
    private static int CountParsableRowsBeforeFirstBroken(TranslationLearningBatch batch)
    {
        var count = 0;
        foreach (var example in batch.Examples.Where(e => !e.HeldOut))
        {
            if (TryReadTarget(example) is null) return count;
            count += 1;
        }
        return count;
    }

    private static string FirstBrokenRowId(TranslationLearningBatch batch)
        => batch.Examples.Where(e => !e.HeldOut).FirstOrDefault(e => TryReadTarget(e) is null)?.ExampleId ?? "не определена";

    private static bool SameAnswers(IReadOnlyList<AnswerRecord> left, IReadOnlyList<AnswerRecord> right)
        => left.Count == right.Count &&
           left.Zip(right).All(pair =>
               string.Equals(pair.First.Answer, pair.Second.Answer, StringComparison.Ordinal) &&
               string.Equals(pair.First.Verdict, pair.Second.Verdict, StringComparison.Ordinal) &&
               string.Equals(pair.First.AdapterId, pair.Second.AdapterId, StringComparison.Ordinal));

    // The limit of a constant answer: the best result of the strategy "always one and the same thing".
    private static (int Exact, string Answer) ConstantAnswerCeiling()
    {
        var candidates = Panel.Select(r => r.Gold).Distinct(StringComparer.Ordinal).Append(string.Empty);
        var best = (Exact: -1, Answer: string.Empty);
        foreach (var candidate in candidates)
        {
            var exact = Panel.Count(r => string.Equals(candidate.Trim(), r.Gold, StringComparison.OrdinalIgnoreCase));
            if (exact > best.Exact) best = (exact, candidate);
        }
        return best;
    }

    // A stable fingerprint of the learned state: the timestamp of the export and
    // the clock readings from the training history are excluded, otherwise the fingerprint would change
    // without a single new record in the memory.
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

    // All saved JSON files are written at once with Unix line feeds: the whitespace check
    // before a commit complains about Windows line feeds, which the serializer puts.
    private static void WriteJson(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, Pretty);
        var lf = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!lf.EndsWith('\n')) lf += "\n";
        File.WriteAllText(path, lf, new UTF8Encoding(false));
    }
}
