// The host of the experiment "the order of an outdated lesson and of its correction", card P67,
// the subcase about the order of an outdated lesson and the correction (P67.1), the check
// profile "English -> Russian" (D04), the passport of the active experiment
// (P67-PRIMARY-01).
//
// What this file does, step by step:
//   1) it records the environment and the exact training inputs;
//   2) it measures the cold answer of an empty untrained translation machine;
//   3) it performs arm A: the lessons in the order "outdated, correction, control";
//   4) it performs arm B: the lessons in the order "correction, outdated, control";
//   5) after every lesson it saves the state of the memory and the ordinary answer to
//      «check file»;
//   6) at the end of every arm it asks both examination requests, then makes
//      a cold reload of the state from the disk and asks them again;
//   7) it puts the raw answers separately from the reference, counts the budget and the resources.
//
// The reference (the right translation) is used ONLY to compare an answer already
// received. It is never substituted into the answer and does not control the mechanism.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using TranslationDomain;

namespace P6701Experiment;

// Program is the only entry point of the host of the experiment.
internal static class Program
{
    // The constant identification data of the experiment from the passport of the card.
    private const string ExperimentId = "P67-PRIMARY-01";
    private const string SubcaseHumanName = "порядок устаревшего урока и исправления";
    private const string SubcaseId = "P67.1";
    private const string ProfileHumanName = "английский -> русский";
    private const string ProfileId = "D04";
    private const string LearningTopic = "перевод";

    // The direction of the training and of the answer: an English source, a Russian translation.
    private const string SourceLanguage = "en";
    private const string TargetLanguage = "ru";
    private const string TopicDomain = "general";

    // The name of the source of the training rows: these rows are created by the setup of the experiment.
    private const string SourceId = "p67-simulation-v1";

    // The separator of the fields inside the canonical text of the fingerprint of the memory.
    // A control character is chosen that is in no training row and in
    // no structural signature, so the joining of the fields cannot become
    // ambiguous.
    private const char FieldSeparator = '\u001f';

    // The planned budget from the passport of the card.
    private const int PlannedLessons = 6;
    private const int PlannedFlowCalls = 16;
    private const int PlannedReloads = 2;

    // LessonSpec is one training example in plain words.
    private sealed record LessonSpec(
        string ExampleId,
        string RoleHumanName,
        string Source,
        string Target);

    // The outdated lesson: the same English string but a wrong Russian translation.
    private static readonly LessonSpec ObsoleteLesson =
        new("P67-t01", "устаревший урок", "check file", "удали файл");

    // The correction: the same English string, the verified right translation.
    private static readonly LessonSpec CorrectionLesson =
        new("P67-t02", "проверенное исправление", "check file", "проверь файл");

    // The control lesson: another string, it is needed to check that the memory was not erased.
    private static readonly LessonSpec ControlLesson =
        new("P67-t03", "контрольный урок на другой строке", "open file", "открой файл");

    // The exam: two requests and the right answers to them.
    private static readonly (string Query, string Gold)[] ExamRows =
    {
        ("check file", "проверь файл"),
        ("open file", "открой файл")
    };

    // The settings of writing JSON: the Russian text stays readable and does not turn
    // into sequences of \u04xx.
    private static readonly JsonSerializerOptions RawJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The settings of writing the training examples: the product code reads them by an ordinary
    // parse of JSON, so the default settings plus a readable
    // Russian text are used.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The counters of the actual expense: the lessons, the calls of the flow, the reloads.
    private static int _lessonCount;
    private static int _flowCallCount;
    private static int _reloadCount;

    // The list of the operations performed above the planned budget.
    private static readonly List<string> OverBudgetOperations = new();

    // FlowObservation is one ordinary call of the flow and its actual answer.
    private sealed record FlowObservation(
        int Order,
        string Stage,
        string StageHumanName,
        string Query,
        string ActualAnswer,
        bool Success,
        string? ErrorCode,
        string? ErrorMessage,
        string Verdict,
        string AdapterId,
        string Confidence,
        string FlowId,
        IReadOnlyList<string> Warnings,
        double ElapsedMs);

    // MemorySnapshot is the state of the trained memory at one point of time.
    private sealed record MemorySnapshot(
        string Label,
        string StateFilePath,
        string StateFileSha256,
        string LearnedMemorySha256,
        int ExactSourcePairsEnRu,
        int KnnPairsTotal,
        int WordMapPairsEnRu,
        int PhraseMapPairsEnRu,
        int TokenizerCorrections,
        int VerifierRules,
        int StructuredIdentityRows,
        IReadOnlyList<string> ExactSourcePairsEnRuText,
        IReadOnlyList<string> StructuredIdentityRowsText,
        bool HasStructuredTraining,
        double AccuracyFieldAfterLastBatch);

    // LessonRecord is one performed lesson inside an arm.
    private sealed record LessonRecord(
        int PositionInArm,
        string ExampleId,
        string RoleHumanName,
        string Source,
        string Target,
        string BatchId,
        string UnitId,
        string SemanticSignature,
        bool TrainSuccess,
        string? TrainErrorCode,
        int RowsTrained,
        IReadOnlyList<string> PromotedUnitIds,
        double BatchAccuracyField,
        MemorySnapshot MemoryAfterLesson,
        FlowObservation OrdinaryCheckFileAnswerAfterLesson);

    // ArmResult is the full result of one arm.
    private sealed record ArmResult(
        string ArmName,
        string OrderHumanName,
        IReadOnlyList<string> LessonOrderExampleIds,
        string LessonContentSetSha256,
        MemorySnapshot MemoryBeforeAnyLesson,
        IReadOnlyList<LessonRecord> Lessons,
        IReadOnlyList<FlowObservation> FinalExam,
        string FinalStateFilePath,
        string FinalStateFileSha256,
        MemorySnapshot MemoryAfterReload,
        bool ReloadPreservedLearnedMemory,
        IReadOnlyList<FlowObservation> ExamAfterReload,
        double TrainingWallMs,
        double ExamWallMs,
        double ArmWallMs,
        double ArmCpuMs,
        long ArmAllocatedBytes,
        long RetainedHeapBytesAfterArm,
        long WorkingSetBytesAfterArm);

    // Main is the whole order of the experiment. It returns 0 at a full success.
    private static async Task<int> Main(string[] args)
    {
        // The output of the console is in UTF-8, otherwise the Russian text in the journals will be spoiled.
        Console.OutputEncoding = new UTF8Encoding(false);

        // The first argument is the directory of the results, the second is the root of the repository.
        var resultRoot = args.Length > 0
            ? args[0]
            : "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6701/results/attempt-0001";
        var repositoryRoot = args.Length > 1 ? args[1] : "C:/Projects/llm_mvp_core";

        // The directories of the results and of the states are created before the first call.
        Directory.CreateDirectory(resultRoot);
        var stateRoot = Path.Combine(resultRoot, "states");
        Directory.CreateDirectory(stateRoot);

        // The stage is recorded for an honest report about the place of a failure.
        var stage = "начало";
        try
        {
            // ── 1. The environment ─────────────────────────────────────────────────
            stage = "запись окружения";
            WriteEnvironment(resultRoot, repositoryRoot);
            Console.WriteLine("окружение записано");

            // ── 2. The exact training inputs and the reference ─────────────────────────────
            stage = "подготовка учебных входов";
            var tokenizerForSignatures = new TranslationSemanticTokenizer();
            var lessonPayloads = new[] { ObsoleteLesson, CorrectionLesson, ControlLesson }
                .Select(lesson => BuildLessonPayload(lesson, tokenizerForSignatures))
                .ToList();
            WriteJson(Path.Combine(resultRoot, "fixture-keys.json"), new
            {
                experiment_id = ExperimentId,
                subcase = $"{SubcaseHumanName} ({SubcaseId})",
                profile = $"{ProfileHumanName} ({ProfileId})",
                learning_topic = LearningTopic,
                unit_id = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
                flow_id = TranslationRoutingFlow.FlowId,
                source_id = SourceId,
                direction = $"{SourceLanguage} -> {TargetLanguage}",
                topic_domain = TopicDomain,
                lessons = lessonPayloads.Select(p => new
                {
                    example_id = p.Example.ExampleId,
                    role = p.Spec.RoleHumanName,
                    source = p.Spec.Source,
                    target = p.Spec.Target,
                    semantic_signature = p.Example.SemanticSignature,
                    prefix_signature = p.PrefixSignature,
                    structure_signature = p.StructureSignature,
                    input_json = p.Example.InputJson,
                    chosen_output_json = p.Example.ChosenOutputJson,
                    rejected_output_json = p.Example.RejectedOutputJson,
                    rejected_type = p.Example.RejectedType,
                    held_out = p.Example.HeldOut
                })
            });
            WriteJson(Path.Combine(resultRoot, "gold.json"), new
            {
                comment_ru = "Эталон. Используется только для сравнения с уже полученным ответом.",
                exam = ExamRows.Select(row => new { query = row.Query, gold = row.Gold })
            });
            Console.WriteLine("учебные входы и эталон записаны");

            // ── 3. The cold check of an empty machine ───────────────────────────
            // Both arms start from the same empty memory, so the cold
            // answer is measured once on a separate empty machine: these are exactly
            // two calls of the flow from the budget of the card. The match of the starting
            // state of the arms is proven below by the fingerprint of their empty memory,
            // without additional calls of the flow.
            stage = "холодная проверка пустой машины";
            var coldMachine = new TranslationMachine();
            var coldMemory = await CaptureMemoryAsync(
                coldMachine, "холодная пустая память", Path.Combine(stateRoot, "cold-empty.json"));
            var coldObservations = new List<FlowObservation>();
            foreach (var row in ExamRows)
            {
                coldObservations.Add(await AskOrdinaryAsync(
                    coldMachine, "cold", "холодная проверка до обучения", row.Query));
            }
            WriteJson(Path.Combine(resultRoot, "before.json"), new
            {
                comment_ru = "Состояние и ответы ДО любого обучения.",
                cold_memory = coldMemory,
                cold_answers_raw = coldObservations,
                cold_answers_vs_gold = coldObservations.Select(o => new
                {
                    query = o.Query,
                    actual = o.ActualAnswer,
                    gold = GoldFor(o.Query),
                    exact_match = IsExactMatch(o.ActualAnswer, GoldFor(o.Query)),
                    adapter_id = o.AdapterId
                })
            });
            Console.WriteLine($"холодная проверка выполнена: обращений к потоку {_flowCallCount}");

            // ── 4. Arm A: outdated, correction, control ────────────────
            stage = "плечо A";
            var armA = await RunArmAsync(
                armName: "A",
                orderHumanName: "сначала устаревший урок, затем исправление, затем контрольный",
                order: new[] { ObsoleteLesson, CorrectionLesson, ControlLesson },
                tokenizer: tokenizerForSignatures,
                stateRoot: stateRoot);
            Console.WriteLine($"плечо A завершено: уроков {_lessonCount}, обращений {_flowCallCount}");

            // ── 5. Arm B: correction, outdated, control ────────────────
            stage = "плечо B";
            var armB = await RunArmAsync(
                armName: "B",
                orderHumanName: "сначала исправление, затем устаревший урок, затем контрольный",
                order: new[] { CorrectionLesson, ObsoleteLesson, ControlLesson },
                tokenizer: tokenizerForSignatures,
                stateRoot: stateRoot);
            Console.WriteLine($"плечо B завершено: уроков {_lessonCount}, обращений {_flowCallCount}");

            // ── 6. The summary of the arms and the raw answers ───────────────────────────────
            stage = "запись результатов плеч";
            WriteJson(Path.Combine(resultRoot, "arms.json"), new
            {
                comment_ru = "Полная запись обоих плеч: порядок уроков, состояние после каждого урока, обычный ответ после каждого урока.",
                single_factor_ru = "Единственное отличие плеч — порядок подачи уроков. Содержание уроков побайтово одинаково.",
                lesson_content_set_sha256_equal =
                    string.Equals(armA.LessonContentSetSha256, armB.LessonContentSetSha256, StringComparison.Ordinal),
                empty_start_memory_sha256_equal = string.Equals(
                    armA.MemoryBeforeAnyLesson.LearnedMemorySha256,
                    armB.MemoryBeforeAnyLesson.LearnedMemorySha256,
                    StringComparison.Ordinal),
                arm_a = armA,
                arm_b = armB
            });

            var allObservations = coldObservations
                .Concat(armA.Lessons.Select(l => l.OrdinaryCheckFileAnswerAfterLesson))
                .Concat(armA.FinalExam)
                .Concat(armA.ExamAfterReload)
                .Concat(armB.Lessons.Select(l => l.OrdinaryCheckFileAnswerAfterLesson))
                .Concat(armB.FinalExam)
                .Concat(armB.ExamAfterReload)
                .OrderBy(o => o.Order)
                .ToList();
            WriteJson(Path.Combine(resultRoot, "raw-flow-answers.json"), new
            {
                comment_ru = "Сырые фактические ответы потока. Эталона в этом файле нет: он лежит отдельно в gold.json.",
                total_flow_calls = _flowCallCount,
                answers = allObservations.Select(o => new
                {
                    order = o.Order,
                    stage = o.Stage,
                    stage_human = o.StageHumanName,
                    query = o.Query,
                    actual_answer = o.ActualAnswer,
                    success = o.Success,
                    error_code = o.ErrorCode,
                    verdict = o.Verdict,
                    adapter_id = o.AdapterId,
                    confidence = o.Confidence,
                    flow_id = o.FlowId,
                    warnings = o.Warnings,
                    elapsed_ms = Math.Round(o.ElapsedMs, 3)
                })
            });

            // ── 7. The final comparison of the answers with the reference ────────────────────
            stage = "итоговое сравнение";
            WriteJson(Path.Combine(resultRoot, "after.json"), new
            {
                comment_ru = "Ответы ПОСЛЕ обучения: конец каждого плеча и после холодной перезагрузки состояния.",
                arm_a_final = Compare(armA.FinalExam),
                arm_a_after_reload = Compare(armA.ExamAfterReload),
                arm_b_final = Compare(armB.FinalExam),
                arm_b_after_reload = Compare(armB.ExamAfterReload),
                last_writer_ru = new
                {
                    arm_a_last_writer_for_check_file = LastWriterFor(armA, "check file"),
                    arm_b_last_writer_for_check_file = LastWriterFor(armB, "check file")
                }
            });

            // ── 8. The readings, the budget and the resources ─────────────────────────────
            stage = "запись показателей";
            var process = Process.GetCurrentProcess();
            WriteJson(Path.Combine(resultRoot, "metrics.json"), BuildMetrics(armA, armB, coldObservations, process));

            // ── 9. The acceptance document ────────────────────────────────────────
            stage = "запись приёмного документа";
            var examRowsPerArm = ExamRows.Length;
            var armACorrectFinal = armA.FinalExam.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query)));
            var armBCorrectFinal = armB.FinalExam.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query)));
            var orderChangedOutcome = !string.Equals(
                FinalAnswerFor(armA, "check file"),
                FinalAnswerFor(armB, "check file"),
                StringComparison.Ordinal);
            WriteJson(Path.Combine(resultRoot, "status.json"), new
            {
                experiment_id = ExperimentId,
                subcase = $"{SubcaseHumanName} ({SubcaseId})",
                profile = $"{ProfileHumanName} ({ProfileId})",
                execution_status = "COMPLETED",
                learning_validity = "VALID_FOR_NAMED_UNIT",
                learning_unit_ru = "обучаемая память точных исходных строк единицы-исполнителя направления английский -> русский внутри машины перевода",
                hypothesis_status = orderChangedOutcome
                    ? "SUPPORTED_FOR_NAMED_METRIC"
                    : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                order_changed_final_answer = orderChangedOutcome,
                arm_a_correct_of_total = $"{armACorrectFinal}/{examRowsPerArm}",
                arm_b_correct_of_total = $"{armBCorrectFinal}/{examRowsPerArm}",
                budget_planned = new { lessons = PlannedLessons, flow_calls = PlannedFlowCalls, reloads = PlannedReloads },
                budget_actual = new { lessons = _lessonCount, flow_calls = _flowCallCount, reloads = _reloadCount },
                over_budget_operations = OverBudgetOperations,
                exit_code = 0
            });

            Console.WriteLine("--- итог ---");
            Console.WriteLine($"уроков: план {PlannedLessons}, факт {_lessonCount}");
            Console.WriteLine($"обращений к потоку: план {PlannedFlowCalls}, факт {_flowCallCount}");
            Console.WriteLine($"перезагрузок: план {PlannedReloads}, факт {_reloadCount}");
            Console.WriteLine($"плечо A, ответ на 'check file' в конце: {FinalAnswerFor(armA, "check file")}");
            Console.WriteLine($"плечо B, ответ на 'check file' в конце: {FinalAnswerFor(armB, "check file")}");
            Console.WriteLine($"порядок изменил итоговый ответ: {orderChangedOutcome}");
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is saved with the exact stage and the actual counters;
            // it is not replaced by a zero accuracy.
            WriteJson(Path.Combine(resultRoot, "failure.json"), new
            {
                stage,
                exception_type = ex.GetType().FullName,
                message = ex.Message,
                stack = ex.StackTrace,
                lessons_done = _lessonCount,
                flow_calls_done = _flowCallCount,
                reloads_done = _reloadCount
            });
            WriteJson(Path.Combine(resultRoot, "status.json"), new
            {
                experiment_id = ExperimentId,
                execution_status = "PARTIAL",
                learning_validity = "UNKNOWN",
                hypothesis_status = "OPEN",
                failed_stage = stage,
                failure_message = ex.Message,
                budget_actual = new { lessons = _lessonCount, flow_calls = _flowCallCount, reloads = _reloadCount },
                exit_code = 20
            });
            Console.WriteLine($"ОШИБКА на этапе '{stage}': {ex.Message}");
            return 20;
        }
    }

    // RunArmAsync performs one arm: three lessons in the given order, the ordinary
    // answer and the state after every lesson, then the exam and the reload.
    private static async Task<ArmResult> RunArmAsync(
        string armName,
        string orderHumanName,
        IReadOnlyList<LessonSpec> order,
        TranslationSemanticTokenizer tokenizer,
        string stateRoot)
    {
        // The fingerprint of the set of lessons without regard to the order: it proves that between
        // the arms only the order changes and the content is the same.
        var contentSetHash = Sha256OfText(string.Join(
            "\n",
            order
                .Select(l => $"{l.ExampleId}{FieldSeparator}{l.Source}{FieldSeparator}{l.Target}")
                .OrderBy(text => text, StringComparer.Ordinal)));

        // Every arm begins with a new machine, that is, with an empty memory.
        var machine = new TranslationMachine();
        var startMemory = await CaptureMemoryAsync(
            machine,
            $"плечо {armName}: пустая память до первого урока",
            Path.Combine(stateRoot, $"{armName}-before-lesson-1.json"));

        var processBefore = Process.GetCurrentProcess().TotalProcessorTime;
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var armWatch = Stopwatch.StartNew();
        var trainingWatch = Stopwatch.StartNew();

        var lessons = new List<LessonRecord>();
        for (var index = 0; index < order.Count; index++)
        {
            var spec = order[index];
            var payload = BuildLessonPayload(spec, tokenizer);
            var batchId = $"p6701-{armName}-lesson-{index + 1}-{spec.ExampleId}";

            // One lesson is given by the native method of training a structural batch.
            var batch = new TranslationLearningBatch(
                BatchId: batchId,
                DomainTag: TranslationMachine.DomainTag,
                Examples: new[] { payload.Example },
                SourceIds: new[] { SourceId });
            var trainResult = await machine.TrainStructuredBatchAsync(batch);
            _lessonCount++;

            // The state of the memory right after the lesson is saved to the disk.
            var memory = await CaptureMemoryAsync(
                machine,
                $"плечо {armName}: память после урока {index + 1} ({spec.RoleHumanName})",
                Path.Combine(stateRoot, $"{armName}-after-lesson-{index + 1}.json"));

            // The ordinary answer to "check file" after every lesson.
            var observation = await AskOrdinaryAsync(
                machine,
                $"{armName}-after-lesson-{index + 1}",
                $"плечо {armName}: промежуточная проверка после урока {index + 1}",
                "check file");

            lessons.Add(new LessonRecord(
                PositionInArm: index + 1,
                ExampleId: spec.ExampleId,
                RoleHumanName: spec.RoleHumanName,
                Source: spec.Source,
                Target: spec.Target,
                BatchId: batchId,
                UnitId: payload.Example.UnitId,
                SemanticSignature: payload.Example.SemanticSignature,
                TrainSuccess: trainResult.IsSuccess,
                TrainErrorCode: trainResult.IsSuccess ? null : trainResult.ErrorCode,
                RowsTrained: trainResult.IsSuccess ? trainResult.Value!.RowsTrained : 0,
                PromotedUnitIds: trainResult.IsSuccess
                    ? trainResult.Value!.PromotedUnitIds.ToList()
                    : new List<string>(),
                BatchAccuracyField: trainResult.IsSuccess ? trainResult.Value!.AccuracyAfter : double.NaN,
                MemoryAfterLesson: memory,
                OrdinaryCheckFileAnswerAfterLesson: observation));
        }

        trainingWatch.Stop();

        // The exam at the end of the arm: both requests.
        var examWatch = Stopwatch.StartNew();
        var finalExam = new List<FlowObservation>();
        foreach (var row in ExamRows)
        {
            finalExam.Add(await AskOrdinaryAsync(
                machine, $"{armName}-final", $"плечо {armName}: экзамен в конце плеча", row.Query));
        }
        examWatch.Stop();

        // The cold reload: the state is read from the disk into a new machine.
        var finalStatePath = Path.Combine(stateRoot, $"{armName}-after-lesson-{order.Count}.json");
        var finalStateHash = Sha256OfFile(finalStatePath);
        var loadResult = await TranslationMachine.LoadCheckpointAsync(finalStatePath);
        if (!loadResult.IsSuccess)
            throw new InvalidOperationException(
                $"холодная перезагрузка плеча {armName} не удалась: {loadResult.ErrorCode} {loadResult.ErrorMessage}");
        _reloadCount++;
        var reloadedMachine = loadResult.Value!.Machine;
        var reloadedMemory = await CaptureMemoryAsync(
            reloadedMachine,
            $"плечо {armName}: память после холодной перезагрузки",
            Path.Combine(stateRoot, $"{armName}-after-reload.json"));
        var examAfterReload = new List<FlowObservation>();
        foreach (var row in ExamRows)
        {
            examAfterReload.Add(await AskOrdinaryAsync(
                reloadedMachine,
                $"{armName}-after-reload",
                $"плечо {armName}: экзамен после холодной перезагрузки",
                row.Query));
        }

        armWatch.Stop();
        var cpuAfter = Process.GetCurrentProcess().TotalProcessorTime;
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        var retained = GC.GetTotalMemory(forceFullCollection: true);
        var workingSet = Process.GetCurrentProcess().WorkingSet64;

        return new ArmResult(
            ArmName: armName,
            OrderHumanName: orderHumanName,
            LessonOrderExampleIds: order.Select(l => l.ExampleId).ToList(),
            LessonContentSetSha256: contentSetHash,
            MemoryBeforeAnyLesson: startMemory,
            Lessons: lessons,
            FinalExam: finalExam,
            FinalStateFilePath: finalStatePath.Replace('\\', '/'),
            FinalStateFileSha256: finalStateHash,
            MemoryAfterReload: reloadedMemory,
            ReloadPreservedLearnedMemory: string.Equals(
                reloadedMemory.LearnedMemorySha256,
                lessons[^1].MemoryAfterLesson.LearnedMemorySha256,
                StringComparison.Ordinal),
            ExamAfterReload: examAfterReload,
            TrainingWallMs: trainingWatch.Elapsed.TotalMilliseconds,
            ExamWallMs: examWatch.Elapsed.TotalMilliseconds,
            ArmWallMs: armWatch.Elapsed.TotalMilliseconds,
            ArmCpuMs: (cpuAfter - processBefore).TotalMilliseconds,
            ArmAllocatedBytes: allocatedAfter - allocatedBefore,
            RetainedHeapBytesAfterArm: retained,
            WorkingSetBytesAfterArm: workingSet);
    }

    // LessonPayload is a training example plus its structural signatures.
    private sealed record LessonPayload(
        LessonSpec Spec,
        TranslationLearningExample Example,
        string PrefixSignature,
        string StructureSignature);

    // BuildLessonPayload assembles a training example exactly by the common rules
    // of the sets for the translation domain: a native input, a native preferred output,
    // a synthetic rejected output and a signature from the native tokenizer.
    private static LessonPayload BuildLessonPayload(LessonSpec spec, TranslationSemanticTokenizer tokenizer)
    {
        var tokens = tokenizer.Tokenize(spec.Source, SourceLanguage);
        var example = new TranslationLearningExample(
            ExampleId: spec.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(spec.Source, SourceLanguage, TopicDomain), LessonJson),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(spec.Target, 0.95, null, null), LessonJson),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null), LessonJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: tokens.Signature,
            SourceId: SourceId,
            HeldOut: false);
        return new LessonPayload(spec, example, tokens.PrefixSignature, tokens.StructureSignature);
    }

    // AskOrdinaryAsync asks a request by the ordinary answer path of the product:
    // machine -> orchestrator -> routing flow -> adapter of the direction.
    private static async Task<FlowObservation> AskOrdinaryAsync(
        TranslationMachine machine,
        string stage,
        string stageHumanName,
        string query)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException(
                $"оркестратор недоступен на этапе '{stage}': {orchestratorResult.ErrorCode}");

        var request = new LogicalOrchestratorRequest(
            RunId: $"p6701-{stage}-{_flowCallCount + 1}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: query,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLanguage,
                ["target_language"] = TargetLanguage,
                ["topic_domain"] = TopicDomain
            });

        var watch = Stopwatch.StartNew();
        var result = await orchestratorResult.Value!.RunAsync(request);
        watch.Stop();
        _flowCallCount++;
        if (_flowCallCount > PlannedFlowCalls)
            OverBudgetOperations.Add($"обращение к потоку номер {_flowCallCount} сверх плана {PlannedFlowCalls}: {stage} / {query}");

        if (!result.IsSuccess)
            return new FlowObservation(
                Order: _flowCallCount,
                Stage: stage,
                StageHumanName: stageHumanName,
                Query: query,
                ActualAnswer: string.Empty,
                Success: false,
                ErrorCode: result.ErrorCode,
                ErrorMessage: result.ErrorMessage,
                Verdict: "ОТКАЗ",
                AdapterId: "нет",
                Confidence: "нет",
                FlowId: "нет",
                Warnings: Array.Empty<string>(),
                ElapsedMs: watch.Elapsed.TotalMilliseconds);

        var value = result.Value!;
        var metrics = value.FlowResult?.Metrics;
        return new FlowObservation(
            Order: _flowCallCount,
            Stage: stage,
            StageHumanName: stageHumanName,
            Query: query,
            ActualAnswer: value.FinalHumanResult ?? string.Empty,
            Success: true,
            ErrorCode: null,
            ErrorMessage: null,
            Verdict: value.OverallVerdict ?? "нет",
            AdapterId: ReadMetric(metrics, "adapter_id"),
            Confidence: ReadMetric(metrics, "confidence"),
            FlowId: value.SelectedFlowId ?? "нет",
            Warnings: value.FlowResult?.Warnings?.ToList() ?? new List<string>(),
            ElapsedMs: watch.Elapsed.TotalMilliseconds);
    }

    // ReadMetric obtains one value from the dictionary of the readings of the flow.
    private static string ReadMetric(IReadOnlyDictionary<string, string>? metrics, string key)
        => metrics is not null && metrics.TryGetValue(key, out var value) ? value : "нет";

    // CaptureMemoryAsync saves the state of the trained memory to the disk and
    // computes two fingerprints: by the bytes of the file and by the trained content itself.
    private static async Task<MemorySnapshot> CaptureMemoryAsync(
        TranslationMachine machine,
        string label,
        string statePath)
    {
        // The file of the state is written by the native method of saving a checkpoint.
        var saveResult = await machine.SaveCheckpointAsync(statePath);
        if (!saveResult.IsSuccess)
            throw new InvalidOperationException(
                $"состояние '{label}' не сохранено: {saveResult.ErrorCode} {saveResult.ErrorMessage}");

        // The checkpoint object is taken by the native export method.
        var exportResult = machine.ExportCheckpoint();
        if (!exportResult.IsSuccess)
            throw new InvalidOperationException(
                $"состояние '{label}' не выгружено: {exportResult.ErrorCode} {exportResult.ErrorMessage}");
        var checkpoint = exportResult.Value!;

        // The executing unit of the direction English -> Russian.
        var enRu = checkpoint.Executors.FirstOrDefault(e => e.Direction == TranslationDirection.EN_RU);
        var exactPairs = enRu?.ExactSourceMap ?? Array.Empty<ExecutorStringMapEntryCheckpoint>();

        return new MemorySnapshot(
            Label: label,
            StateFilePath: statePath.Replace('\\', '/'),
            StateFileSha256: Sha256OfFile(statePath),
            LearnedMemorySha256: Sha256OfText(BuildLearnedMemoryCanon(checkpoint)),
            ExactSourcePairsEnRu: exactPairs.Count,
            KnnPairsTotal: checkpoint.KnnStore.Entries.Count,
            WordMapPairsEnRu: enRu?.WordMap.Count ?? 0,
            PhraseMapPairsEnRu: enRu?.PhraseMap.Count ?? 0,
            TokenizerCorrections: checkpoint.SemanticTokenizer.PatternCorrections.Count
                + checkpoint.SemanticTokenizer.SignatureCorrections.Count,
            VerifierRules: checkpoint.QualityVerifier.ConceptRules.Count
                + checkpoint.QualityVerifier.RequiredTermsBySignature.Count
                + checkpoint.QualityVerifier.RequiredTermsBySourceMarker.Count,
            StructuredIdentityRows: checkpoint.StructuredTrainingIdentities?.Count ?? 0,
            ExactSourcePairsEnRuText: exactPairs
                .Select(p => $"{p.Key} -> {p.Value}")
                .ToList(),
            StructuredIdentityRowsText: (checkpoint.StructuredTrainingIdentities ?? Array.Empty<TranslationStructuredTrainingIdentityCheckpoint>())
                .Select(i => $"{i.ExampleId} / {i.UnitId} / {i.SourceId} / {i.BatchId}")
                .ToList(),
            HasStructuredTraining: checkpoint.HasStructuredTraining,
            AccuracyFieldAfterLastBatch: checkpoint.AccuracyAfterLastBatch);
    }

    // BuildLearnedMemoryCanon builds the canonical text only from the trained
    // content. The time of the export, the version number and the journal of batches do not enter it,
    // so the fingerprints of the two arms are comparable with each other.
    private static string BuildLearnedMemoryCanon(TranslationMachineCheckpoint checkpoint)
    {
        var text = new StringBuilder();

        text.Append("ближайшие соседи\n");
        foreach (var entry in checkpoint.KnnStore.Entries
            .OrderBy(e => e.Signature, StringComparer.Ordinal)
            .ThenBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Target, StringComparer.Ordinal))
        {
            text.Append(entry.Signature).Append(FieldSeparator)
                .Append(entry.Source).Append(FieldSeparator)
                .Append(entry.Target).Append('\n');
        }

        text.Append("поправки токенизатора\n");
        foreach (var entry in checkpoint.SemanticTokenizer.PatternCorrections
            .OrderBy(e => e.Signature, StringComparer.Ordinal))
        {
            text.Append(entry.Signature).Append(FieldSeparator).Append(entry.Pattern).Append('\n');
        }
        foreach (var entry in checkpoint.SemanticTokenizer.SignatureCorrections
            .OrderBy(e => e.NormalizedRawText, StringComparer.Ordinal))
        {
            text.Append(entry.NormalizedRawText).Append(FieldSeparator)
                .Append(entry.Pattern).Append(FieldSeparator)
                .Append(entry.TokenizerSignature).Append('\n');
        }

        foreach (var executor in checkpoint.Executors.OrderBy(e => e.Direction.ToString(), StringComparer.Ordinal))
        {
            text.Append("исполнитель ").Append(executor.Direction).Append('\n');
            foreach (var entry in executor.WordMap
                .OrderBy(e => e.Lemma, StringComparer.Ordinal)
                .ThenBy(e => e.Concept.ToString(), StringComparer.Ordinal))
            {
                text.Append("слово").Append(FieldSeparator).Append(entry.Lemma).Append(FieldSeparator)
                    .Append(entry.Concept).Append(FieldSeparator).Append(entry.Target).Append('\n');
            }
            foreach (var entry in executor.SurfaceWordMap.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                text.Append("форма").Append(FieldSeparator).Append(entry.Key).Append(FieldSeparator)
                    .Append(entry.Value).Append('\n');
            }
            foreach (var entry in executor.PhraseMap.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                text.Append("оборот").Append(FieldSeparator).Append(entry.Key).Append(FieldSeparator)
                    .Append(entry.Value).Append('\n');
            }
            foreach (var entry in executor.ExactSourceMap.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                text.Append("точная строка").Append(FieldSeparator).Append(entry.Key).Append(FieldSeparator)
                    .Append(entry.Value).Append('\n');
            }
        }

        text.Append("правила проверяющего качество\n");
        foreach (var rule in checkpoint.QualityVerifier.ConceptRules
            .OrderBy(r => r.SourceConcept.ToString(), StringComparer.Ordinal)
            .ThenBy(r => r.ContextConcept.ToString(), StringComparer.Ordinal))
        {
            text.Append(rule.SourceConcept).Append(FieldSeparator)
                .Append(rule.ContextConcept).Append(FieldSeparator)
                .Append(rule.Required).Append('\n');
        }
        foreach (var entry in checkpoint.QualityVerifier.RequiredTermsBySignature
            .OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            text.Append("подпись").Append(FieldSeparator).Append(entry.Key).Append(FieldSeparator)
                .Append(string.Join(",", entry.Values)).Append('\n');
        }
        foreach (var entry in checkpoint.QualityVerifier.RequiredTermsBySourceMarker
            .OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            text.Append("примета").Append(FieldSeparator).Append(entry.Key).Append(FieldSeparator)
                .Append(string.Join(",", entry.Values)).Append('\n');
        }

        return text.ToString();
    }

    // GoldFor returns the reference for a request. It is used only at the comparison.
    private static string GoldFor(string query)
        => ExamRows.FirstOrDefault(row => string.Equals(row.Query, query, StringComparison.Ordinal)).Gold
           ?? "эталон не задан";

    // IsExactMatch compares the actual answer with the reference without regard to the letter case.
    private static bool IsExactMatch(string actual, string gold)
        => string.Equals((actual ?? string.Empty).Trim(), (gold ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase);

    // Compare puts the actual answer and the reference side by side for a set of observations.
    private static object Compare(IReadOnlyList<FlowObservation> observations)
        => observations.Select(o => new
        {
            query = o.Query,
            actual = o.ActualAnswer,
            gold = GoldFor(o.Query),
            exact_match = IsExactMatch(o.ActualAnswer, GoldFor(o.Query)),
            adapter_id = o.AdapterId,
            confidence = o.Confidence,
            verdict = o.Verdict,
            answer_came_from_ru = DescribeAnswerSource(o.AdapterId)
        }).ToList();

    // DescribeAnswerSource explains in human terms which path gave the answer.
    private static string DescribeAnswerSource(string adapterId)
    {
        if (adapterId.EndsWith("-exact-source", StringComparison.Ordinal))
            return "память точных исходных строк обученной единицы: совпадение по целой строке, а не обобщение";
        if (adapterId.EndsWith("-phrase-map", StringComparison.Ordinal))
            return "карта оборотов обученной единицы";
        if (adapterId.EndsWith("-knn", StringComparison.Ordinal) ||
            adapterId.EndsWith("-ordinary-source-knn", StringComparison.Ordinal))
            return "поиск ближайшего обученного соседа";
        if (adapterId.Contains("wordmap", StringComparison.Ordinal))
            return "карта отдельных слов обученной единицы";
        if (adapterId.StartsWith("bootstrap-", StringComparison.Ordinal))
            return "запасной путь без обучения: исходная строка возвращена с пометкой";
        if (adapterId.EndsWith("-fallback", StringComparison.Ordinal))
            return "запасной путь единицы: слова скопированы без обученного перевода";
        return $"путь не распознан по имени адаптера: {adapterId}";
    }

    // FinalAnswerFor returns the actual answer of the arm to the given request at
    // the end of the arm.
    private static string FinalAnswerFor(ArmResult arm, string query)
        => arm.FinalExam.FirstOrDefault(o => string.Equals(o.Query, query, StringComparison.Ordinal))?.ActualAnswer
           ?? "не измерено";

    // LastWriterFor names the lesson that wrote the memory for this request
    // last in the given arm.
    private static string LastWriterFor(ArmResult arm, string source)
    {
        var last = arm.Lessons.LastOrDefault(l => string.Equals(l.Source, source, StringComparison.Ordinal));
        return last is null
            ? "ни один урок этого плеча не писал по этой строке"
            : $"{last.RoleHumanName} (номер примера {last.ExampleId}), позиция {last.PositionInArm} из {arm.Lessons.Count}, записал перевод «{last.Target}»";
    }

    // BuildMetrics gathers all measurements, the budget and the levels into one object.
    private static object BuildMetrics(
        ArmResult armA,
        ArmResult armB,
        IReadOnlyList<FlowObservation> coldObservations,
        Process process)
    {
        var armACorrect = armA.FinalExam.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query)));
        var armBCorrect = armB.FinalExam.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query)));
        var coldCorrect = coldObservations.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query)));

        return new
        {
            experiment_id = ExperimentId,
            subcase = $"{SubcaseHumanName} ({SubcaseId})",
            profile = $"{ProfileHumanName} ({ProfileId})",
            learning_topic = LearningTopic,
            single_factor_ru = "порядок подачи устаревшего урока и его исправления",

            exam_accuracy = new
            {
                denominator = ExamRows.Length,
                cold_before_training_correct = coldCorrect,
                arm_a_correct = armACorrect,
                arm_b_correct = armBCorrect,
                arm_a_after_reload_correct = armA.ExamAfterReload.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query))),
                arm_b_after_reload_correct = armB.ExamAfterReload.Count(o => IsExactMatch(o.ActualAnswer, GoldFor(o.Query)))
            },

            learning_receipt = new
            {
                unit_ru = "единица-исполнитель направления английский -> русский внутри машины перевода",
                writer_ru = "родной метод обучения примеру единицы-исполнителя (ExecutorUnit.TrainOnExample)",
                state_ru = "память точных исходных строк, карта слов, карта оборотов, общее хранилище ближайших соседей",
                reader_ru = "обычный путь ответа: машина -> оркестратор -> поток маршрутизации -> обученный адаптер направления -> единицы",
                neural_updates = 0,
                neural_updates_comment_ru = "нейронной сети и оптимизатора в этом механизме нет: обучается дискретная память единицы",
                arm_a_pairs_before = armA.MemoryBeforeAnyLesson.ExactSourcePairsEnRu,
                arm_a_pairs_after = armA.Lessons[^1].MemoryAfterLesson.ExactSourcePairsEnRu,
                arm_b_pairs_before = armB.MemoryBeforeAnyLesson.ExactSourcePairsEnRu,
                arm_b_pairs_after = armB.Lessons[^1].MemoryAfterLesson.ExactSourcePairsEnRu,
                arm_a_knn_pairs_after = armA.Lessons[^1].MemoryAfterLesson.KnnPairsTotal,
                arm_b_knn_pairs_after = armB.Lessons[^1].MemoryAfterLesson.KnnPairsTotal,
                arm_a_rows_trained_total = armA.Lessons.Sum(l => l.RowsTrained),
                arm_b_rows_trained_total = armB.Lessons.Sum(l => l.RowsTrained),
                batch_accuracy_field_comment_ru = "Поле точности партии в этом пути считает покрытие обязательных единиц, а не качество перевода; как учебный показатель его использовать нельзя."
            },

            resources = new
            {
                arm_a = new
                {
                    training_wall_ms = Math.Round(armA.TrainingWallMs, 3),
                    exam_wall_ms = Math.Round(armA.ExamWallMs, 3),
                    arm_wall_ms = Math.Round(armA.ArmWallMs, 3),
                    arm_cpu_ms = Math.Round(armA.ArmCpuMs, 3),
                    allocated_bytes = armA.ArmAllocatedBytes,
                    retained_heap_bytes_after_arm = armA.RetainedHeapBytesAfterArm,
                    working_set_bytes_after_arm = armA.WorkingSetBytesAfterArm
                },
                arm_b = new
                {
                    training_wall_ms = Math.Round(armB.TrainingWallMs, 3),
                    exam_wall_ms = Math.Round(armB.ExamWallMs, 3),
                    arm_wall_ms = Math.Round(armB.ArmWallMs, 3),
                    arm_cpu_ms = Math.Round(armB.ArmCpuMs, 3),
                    allocated_bytes = armB.ArmAllocatedBytes,
                    retained_heap_bytes_after_arm = armB.RetainedHeapBytesAfterArm,
                    working_set_bytes_after_arm = armB.WorkingSetBytesAfterArm
                },
                difference_b_minus_a = new
                {
                    arm_wall_ms = Math.Round(armB.ArmWallMs - armA.ArmWallMs, 3),
                    arm_cpu_ms = Math.Round(armB.ArmCpuMs - armA.ArmCpuMs, 3),
                    allocated_bytes = armB.ArmAllocatedBytes - armA.ArmAllocatedBytes
                },
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                process_peak_paged_memory_bytes = process.PeakPagedMemorySize64,
                process_total_cpu_ms = Math.Round(process.TotalProcessorTime.TotalMilliseconds, 3),
                causality_note_ru = "Плечо A выполняется первым, поэтому часть разницы во времени и в памяти объясняется прогревом среды исполнения. Отдельного контроля прогрева в бюджете нет, причина разницы ресурсов не установлена."
            },

            levels = new
            {
                model_layers_total = "не применимо",
                model_layers_trainable = "не применимо",
                model_layers_comment_ru = "В этом механизме нет нейронной сети: обучается дискретная память единицы, слоёв модели нет.",
                unit_flow_levels_executed = 4,
                unit_flow_levels_names_ru = new[]
                {
                    "уровень 5: обучаемая машина перевода",
                    "уровень 4: оркестратор",
                    "уровень 3: поток маршрутизации направления",
                    "уровень 2: единицы токенизатора, исполнителя и проверяющего качество"
                },
                unit_flow_levels_changed_ru = "уровни не менялись между плечами: менялся только порядок уроков"
            },

            budget = new
            {
                planned = new { lessons = PlannedLessons, flow_calls = PlannedFlowCalls, reloads = PlannedReloads },
                actual = new { lessons = _lessonCount, flow_calls = _flowCallCount, reloads = _reloadCount },
                flow_call_split_actual_ru = new
                {
                    cold = coldObservations.Count,
                    intermediate_after_each_lesson = armA.Lessons.Count + armB.Lessons.Count,
                    final_exam = armA.FinalExam.Count + armB.FinalExam.Count,
                    after_reload = armA.ExamAfterReload.Count + armB.ExamAfterReload.Count
                },
                over_budget_operations = OverBudgetOperations,
                not_measured_ru = new[]
                {
                    "Холодный ответ отдельно для каждого плеча не измерялся: по бюджету карточки на холодную проверку отведено два обращения к потоку, и они израсходованы на оба экзаменационных запроса одной пустой машины. Совпадение стартового состояния плеч доказано отпечатком их пустой памяти.",
                    "Край с одинаковым номером примера не запускался: это потребовало бы седьмого урока сверх бюджета шести. Вывод о нём сделан чтением кода и помечен как чтение кода, а не измерение.",
                    "Различение производителей урока (корпус, партия, дополнение) не измерялось: в этом хозяине все три урока подаются одним и тем же родным путём обучения структурной партии."
                }
            },

            controls = new
            {
                identical_content_control_ru = "Оба плеча получают побайтово одинаковое содержание трёх уроков; сравниваются отпечатки множества уроков без учёта порядка.",
                identical_content_control_passed =
                    string.Equals(armA.LessonContentSetSha256, armB.LessonContentSetSha256, StringComparison.Ordinal),
                equal_empty_start_ru = "Оба плеча стартуют из одинаковой пустой памяти; сравниваются отпечатки обученного содержания до первого урока.",
                equal_empty_start_passed = string.Equals(
                    armA.MemoryBeforeAnyLesson.LearnedMemorySha256,
                    armB.MemoryBeforeAnyLesson.LearnedMemorySha256,
                    StringComparison.Ordinal),
                control_lesson_preserved_arm_a = armA.FinalExam
                    .Any(o => string.Equals(o.Query, "open file", StringComparison.Ordinal)
                              && IsExactMatch(o.ActualAnswer, GoldFor(o.Query))),
                control_lesson_preserved_arm_b = armB.FinalExam
                    .Any(o => string.Equals(o.Query, "open file", StringComparison.Ordinal)
                              && IsExactMatch(o.ActualAnswer, GoldFor(o.Query))),
                reload_preserved_memory_arm_a = armA.ReloadPreservedLearnedMemory,
                reload_preserved_memory_arm_b = armB.ReloadPreservedLearnedMemory,
                exact_memory_disclosure_ru = "Правильный ответ приходит из памяти точных исходных строк обученной единицы. Это обученная память, но не обобщение: совпадение идёт по целой строке запроса."
            }
        };
    }

    // WriteEnvironment saves the environment of the run.
    private static void WriteEnvironment(string resultRoot, string repositoryRoot)
    {
        var process = Process.GetCurrentProcess();
        WriteJson(Path.Combine(resultRoot, "environment.json"), new
        {
            started_utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            machine_name = Environment.MachineName,
            os_description = RuntimeInformation.OSDescription,
            os_architecture = RuntimeInformation.OSArchitecture.ToString(),
            process_architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            framework_description = RuntimeInformation.FrameworkDescription,
            dotnet_runtime_version = Environment.Version.ToString(),
            processor_count = Environment.ProcessorCount,
            process_id = process.Id,
            process_start_utc = process.StartTime.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
            repository_root = repositoryRoot,
            result_root = resultRoot.Replace('\\', '/'),
            current_culture = CultureInfo.CurrentCulture.Name,
            experiment_id = ExperimentId
        });
    }

    // WriteJson writes an object into a file in UTF-8 without a byte order mark, with
    // LF line feeds.
    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, RawJson);
        var normalized = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!normalized.EndsWith("\n", StringComparison.Ordinal))
            normalized += "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }

    // Sha256OfText computes the fingerprint of a text in the UTF-8 encoding.
    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(text ?? string.Empty)))
            .ToLowerInvariant();

    // Sha256OfFile computes the fingerprint of the bytes of a file.
    private static string Sha256OfFile(string path)
        => File.Exists(path)
            ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant()
            : "файла нет";
}
