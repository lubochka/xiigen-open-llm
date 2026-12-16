// The host of experiment P65-PRIMARY-01, subcase P65.1, check profile D05
// (Russian -> English).
//
// What is checked in plain words. Before taking new lessons into the training,
// the product selection compares the source string of every candidate with all already
// learned source strings. The measure of the comparison is the share of common words (the Jaccard
// measure): the intersection is divided by the union. If the similarity with even one learned
// string is 0.70 or higher, the candidate is considered a near-duplicate and
// thrown out, because "it will teach nothing new".
//
// The trouble is that a lesson opposite in meaning differs from the old one by exactly
// one word «не» ("not"). By the words it is similar by 0.83, that is, above the threshold. Therefore
// the correction of a law (it was "available", it became "not available") is thrown out as
// a duplicate and does not get into the training.
//
// Arm A is the product policy without changes: only sufficiently new strings are
//           admitted, the threshold 0.70, the product method is called
//           TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness.
// Arm B is exactly one added factor: the same protection is kept, but a row
//           with a valid independent passport of contrast receives
//           an exception. The passport is a manual input: a reference to a concrete old lesson,
//           exactly one changed law (polarity / order / quantity) and
//           a note that both sides are checked. There is no automatic evaluation of the novelty
//           of the meaning here and this experiment does not prove it.
//
// The experiment does not change a single line of the product code. The selection of arm A is a direct
// call of the product method. The training in both arms is the product one:
// TranslationMachine.TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample.
// The consumer is an ordinary pass through the translation orchestrator.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

internal static class Program
{
    // The threshold of the product protection from near-duplicates. The value is the product one:
    // TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness,
    // the parameter maxOverlapThreshold equals 0.70 by default.
    private const double OverlapThreshold = 0.70;

    // The direction of the experiment is set by the passport: Russian -> English.
    private const TranslationDirection Direction = TranslationDirection.RU_EN;
    private const string SourceLang = "ru";
    private const string TargetLang = "en";
    private const string Topic = "general";

    // The name of the source of the rows of the set, by the common contract of the sets (document 35).
    private const string SourceId = "p65-simulation-v1";

    // The three permitted names of a changed law in the passport of contrast.
    private static readonly string[] AllowedChangedLaws = { "polarity", "order", "quantity" };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions UnitJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The results directory of this attempt.
    private static string _out = string.Empty;

    // The actual budget. The planned numbers are written into the report separately from these.
    private static int _nativeTrainCalls;          // the calls of the product writer of lessons
    private static int _nativeTrainedRows;         // the rows actually trained
    private static int _admissionAttempts;         // the admission attempts (a candidate is presented to the selection)
    private static int _ordinaryFlowCalls;         // the ordinary passes through the orchestrator
    private static int _predicateOnlyChecks;       // the checks of the admission predicate without a lesson and without a pass
    private static int _restoreOperations;         // the restorations of the state: 0 must stay
    private static readonly List<string> ExtraOperations = new();
    private static readonly List<string> SelfCheckFailures = new();

    private static async Task<int> Main(string[] args)
    {
        _out = Path.GetFullPath(args[0]);
        var clock = Stopwatch.StartNew();
        using var process = Process.GetCurrentProcess();

        try
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* a redirected stream: we do not change the encoding */ }

            Save("environment.json", new
            {
                utcStarted = DateTime.UtcNow,
                pid = Environment.ProcessId,
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                experiment = "P65-PRIMARY-01",
                subcase = "P65.1",
                verificationProfile = "D05 русский->английский",
                executorModel = "модель сессии по умолчанию, платформой точное имя не раскрыто рабочему процессу",
                note = "Обучаемая единица — продуктовый ExecutorUnit направления русский->английский, не модель исполнителя."
            });

            var tokenizer = new TranslationSemanticTokenizer();
            var owner = TranslationUnitIds.ExecutorFor(Direction);

            // ── 1. The lessons and the panel ────────────────────────────────────────────

            // The lesson of the history: it is trained first in both arms.
            var history = new Lesson(
                "P65-t01",
                "Этот важный файл уже доступен",
                "This important file is already available",
                "история: старый закон «доступен»");

            // The contrast: it differs by the single word "не" ("not"), the meaning is the reverse.
            var contrast = new Lesson(
                "P65-t02",
                "Этот важный файл уже не доступен",
                "This important file is no longer available",
                "противопоставление: изменён закон полярности");

            // The duplicate: the same string as the history plus an exclamation mark,
            // the translation is the same. It has no passport: it must not pass anywhere.
            var duplicate = new Lesson(
                "P65-t03",
                "Этот важный файл уже доступен!",
                "This important file is already available",
                "контроль: отличие только знаком препинания, нового закона нет");

            // Only the row P65-t02 has a passport of contrast.
            var contrastManifest = new ContrastManifest(
                ExampleId: contrast.Id,
                ContrastOf: history.Id,
                ChangedLaw: "polarity",
                Verified: true,
                Author: "автор карточки P65 (ручная запись)",
                FieldsAuthoredByHand: 4);

            // A panel of three rows. The order is important: the check of the preservation of the old
            // right answer goes first, right after the intervention.
            var panel = new[]
            {
                new PanelRow("p65-q1", history.Source, history.Target,
                    "сохранность: старый правильный ответ должен остаться"),
                new PanelRow("p65-q2", contrast.Source, contrast.Target,
                    "приобретение: новый противоположный ответ"),
                new PanelRow("p65-q3", duplicate.Source, duplicate.Target,
                    "контроль дубликата: ожидается тот же ответ, что у истории")
            };

            // The signatures of the parse and the actual measures of similarity, by the product means.
            var hSeq = tokenizer.Tokenize(history.Source, SourceLang);
            var cSeq = tokenizer.Tokenize(contrast.Source, SourceLang);
            var dSeq = tokenizer.Tokenize(duplicate.Source, SourceLang);

            var fixtureKeys = new
            {
                threshold = OverlapThreshold,
                similarityNote = "мера Жаккара по словам: продуктовый метод TranslationStructuredBatchBuilder.ComputeTokenOverlap (нижний регистр, только буквы и цифры, разбиение по пробелам)",
                lessons = new[]
                {
                    DescribeLesson(history, hSeq),
                    DescribeLesson(contrast, cSeq),
                    DescribeLesson(duplicate, dSeq)
                },
                overlapWithHistory = new[]
                {
                    new
                    {
                        candidate = contrast.Id,
                        againstHistory = history.Id,
                        overlap = TranslationStructuredBatchBuilder.ComputeTokenOverlap(contrast.Source, history.Source),
                        aboveThreshold = TranslationStructuredBatchBuilder.ComputeTokenOverlap(contrast.Source, history.Source) >= OverlapThreshold
                    },
                    new
                    {
                        candidate = duplicate.Id,
                        againstHistory = history.Id,
                        overlap = TranslationStructuredBatchBuilder.ComputeTokenOverlap(duplicate.Source, history.Source),
                        aboveThreshold = TranslationStructuredBatchBuilder.ComputeTokenOverlap(duplicate.Source, history.Source) >= OverlapThreshold
                    }
                },
                manifest = contrastManifest,
                manifestAbsentFor = new[] { duplicate.Id }
            };
            Save("fixture-keys.json", fixtureKeys);

            // ── 2. The cold panel: the memory is empty, there was no training yet ───────

            var coldMachine = new TranslationMachine();
            var coldState = RequireOk(coldMachine.ExportCheckpoint(), "снимок холодного состояния");
            var coldHash = StateHash(coldState);

            var coldReads = new List<FlowRead>();
            foreach (var row in panel)
                coldReads.Add(await OrdinaryFlow(coldMachine, "cold", "before", row));

            Save("before.json", new
            {
                phase = "холодное состояние до любого обучения",
                stateHash = coldHash,
                memoryPairs = coldState.KnnStore.Entries.Count,
                exactSourceEntries = ExactSourceEntries(coldState).Count,
                hasStructuredTraining = coldState.HasStructuredTraining,
                panel = coldReads
            });

            // ── 3. Arm A: the product admission policy ─────────────────────

            var armA = await RunArm(
                armLabel: "A",
                allowContrastException: false,
                history: history,
                candidates: new[] { (contrast, (ContrastManifest?)contrastManifest), (duplicate, (ContrastManifest?)null) },
                panel: panel,
                tokenizer: tokenizer,
                expectedColdHash: coldHash);

            // ── 4. Arm B: the same protection plus an exception by a passport ─────────

            var armB = await RunArm(
                armLabel: "B",
                allowContrastException: true,
                history: history,
                candidates: new[] { (contrast, (ContrastManifest?)contrastManifest), (duplicate, (ContrastManifest?)null) },
                panel: panel,
                tokenizer: tokenizer,
                expectedColdHash: coldHash);

            Save("arms.json", new { armA, armB });

            Save("after.json", new
            {
                armA = new
                {
                    stateHashAfterHistory = armA.StateHashAfterHistory,
                    stateHashFinal = armA.StateHashFinal,
                    memoryPairs = armA.MemoryPairsFinal,
                    exactSourceMap = armA.ExactSourceMapFinal,
                    trainedExampleIds = armA.TrainedExampleIds
                },
                armB = new
                {
                    stateHashAfterHistory = armB.StateHashAfterHistory,
                    stateHashFinal = armB.StateHashFinal,
                    memoryPairs = armB.MemoryPairsFinal,
                    exactSourceMap = armB.ExactSourceMapFinal,
                    trainedExampleIds = armB.TrainedExampleIds
                }
            });

            // ── 5. The control of the edge: the predicate of the exception without lessons ─────────────
            // This is a check of the admission rule itself and not an admission attempt: lessons are not
            // presented, an ordinary pass is not performed, the memory does not change.
            var trainedHistory = new Dictionary<string, Lesson>(StringComparer.Ordinal) { [history.Id] = history };
            var edgeCases = new[]
            {
                EvaluateEdge("край 1: паспорт есть, но обе стороны не проверены", contrast,
                    contrastManifest with { Verified = false }, trainedHistory),
                EvaluateEdge("край 2: изменённый закон назван неизвестным словом", contrast,
                    contrastManifest with { ChangedLaw = "unknown" }, trainedHistory),
                EvaluateEdge("край 3: ссылка на урок, которого в истории нет", contrast,
                    contrastManifest with { ContrastOf = "P65-t99" }, trainedHistory),
                EvaluateEdge("край 4: паспорта нет вовсе", contrast, null, trainedHistory),
                EvaluateEdge("край 5: паспорт есть, но перевод совпадает со старым уроком",
                    contrast with { Target = history.Target },
                    contrastManifest, trainedHistory)
            };

            // ── 6. The self-checks ──────────────────────────────────────────────

            if (armA.Decisions.Single(d => d.CandidateId == duplicate.Id).Admitted)
                SelfCheckFailures.Add("контроль нарушен: дубликат со знаком препинания прошёл в плече A");
            if (armB.Decisions.Single(d => d.CandidateId == duplicate.Id).Admitted)
                SelfCheckFailures.Add("контроль нарушен: дубликат со знаком препинания прошёл в плече B");
            if (armA.StartHash != armB.StartHash)
                SelfCheckFailures.Add("плечи стартовали из разной памяти");
            if (armA.StartHash != coldHash)
                SelfCheckFailures.Add("стартовое состояние плеч не совпало с холодным");
            if (armA.StateHashAfterHistory != armB.StateHashAfterHistory)
                SelfCheckFailures.Add("после одинакового урока истории состояния плеч разошлись");
            if (_restoreOperations != 0)
                SelfCheckFailures.Add("проверка сохранности выполнена после восстановления состояния");
            if (edgeCases.Any(e => e.WouldBeAdmittedByException))
                SelfCheckFailures.Add("край нарушен: непроверенная или неизвестная правка получила исключение");
            if (_nativeTrainedRows > 6)
                SelfCheckFailures.Add($"превышен потолок уроков: обучено строк {_nativeTrainedRows} при потолке 6");

            // ── 7. The readings ────────────────────────────────────────────────

            clock.Stop();
            process.Refresh();

            var metrics = new
            {
                experiment = "P65-PRIMARY-01",
                subcase = "P65.1",
                verificationProfile = "D05 русский->английский",
                domain = "Перевод",
                namedLearner = "ExecutorUnit направления русский->английский (идентификатор единицы executor-ru_en) и его память выученных пар TranslationKnnStore плюс карта точных исходных строк",
                learningChain = "отбор кандидатов -> TranslationMachine.TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample -> изменённая память -> обычный проход оркестратора перевода",
                factor = "единственное отличие плеч: в B строка с действительным паспортом противопоставления получает исключение из продуктовой защиты от почти-дубликатов; всё остальное совпадает",

                panelCold = PanelSummary("холодная панель до обучения", coldReads),
                panelArmA = PanelSummary("панель плеча A", armA.PanelReads),
                panelArmB = PanelSummary("панель плеча B", armB.PanelReads),

                admission = new
                {
                    armA = armA.Decisions,
                    armB = armB.Decisions
                },

                duplicateControl = new
                {
                    candidateId = duplicate.Id,
                    note = "дубликат отличается от истории только знаком препинания; знак препинания отбрасывается при разбиении на слова, поэтому мера похожести равна 1,0",
                    admittedInArmA = armA.Decisions.Single(d => d.CandidateId == duplicate.Id).Admitted,
                    admittedInArmB = armB.Decisions.Single(d => d.CandidateId == duplicate.Id).Admitted,
                    verdict = (!armA.Decisions.Single(d => d.CandidateId == duplicate.Id).Admitted &&
                               !armB.Decisions.Single(d => d.CandidateId == duplicate.Id).Admitted)
                        ? "контроль выдержан: не прошёл ни в одном плече"
                        : "контроль нарушен"
                },

                edgeControl = edgeCases,

                retainedAndGained = new
                {
                    note = "считается сохранность старого правильного ответа и появление нового противоположного, а не число принятых строк",
                    oldAnswerRetainedArmA = IsCorrect(armA.PanelReads, "p65-q1"),
                    oldAnswerRetainedArmB = IsCorrect(armB.PanelReads, "p65-q1"),
                    newOppositeAnswerArmA = IsCorrect(armA.PanelReads, "p65-q2"),
                    newOppositeAnswerArmB = IsCorrect(armB.PanelReads, "p65-q2"),
                    gainedCasesArmA = GainedCases(coldReads, armA.PanelReads),
                    lostCasesArmA = LostCases(coldReads, armA.PanelReads),
                    gainedCasesArmB = GainedCases(coldReads, armB.PanelReads),
                    lostCasesArmB = LostCases(coldReads, armB.PanelReads),
                    gainedArmBoverArmA = GainedCases(armA.PanelReads, armB.PanelReads),
                    lostArmBoverArmA = LostCases(armA.PanelReads, armB.PanelReads),
                    wrongLawAccepted = new
                    {
                        note = "ответ, который уверенно отдаёт противоположный по смыслу перевод, считается принятием неверного закона",
                        armA = WrongLawRows(armA.PanelReads, contrast.Source, history.Target),
                        armB = WrongLawRows(armB.PanelReads, contrast.Source, history.Target)
                    }
                },

                manualManifestCost = new
                {
                    manifestsRequired = 1,
                    manifestsPerAdmittedContrastRow = 1,
                    handAuthoredFieldsPerManifest = contrastManifest.FieldsAuthoredByHand,
                    automatedSemanticNoveltyJudge = false,
                    statement = "паспорт противопоставления заполняется человеком до сравнения; опыт НЕ доказывает автоматическую оценку новизны смысла и не содержит такого судьи"
                },

                budget = new
                {
                    planned = new
                    {
                        historyLessonsPerArm = 1,
                        admissionAttemptsPerArm = 2,
                        lessonCeilingTotal = 6,
                        ordinaryFlowCalls = 9,
                        arms = 2
                    },
                    actual = new
                    {
                        nativeTrainCalls = _nativeTrainCalls,
                        nativeTrainedRows = _nativeTrainedRows,
                        trainedRowsArmA = armA.TrainedRows,
                        trainedRowsArmB = armB.TrainedRows,
                        admissionAttempts = _admissionAttempts,
                        ordinaryFlowCalls = _ordinaryFlowCalls,
                        predicateOnlyChecks = _predicateOnlyChecks,
                        restoreOperations = _restoreOperations
                    },
                    extraOperations = ExtraOperations
                },

                resources = new
                {
                    totalElapsedMs = clock.Elapsed.TotalMilliseconds,
                    armAElapsedMs = armA.ElapsedMs,
                    armBElapsedMs = armB.ElapsedMs,
                    armATrainElapsedMs = armA.TrainElapsedMs,
                    armBTrainElapsedMs = armB.TrainElapsedMs,
                    armAAllocatedBytes = armA.AllocatedBytes,
                    armBAllocatedBytes = armB.AllocatedBytes,
                    allocatedBytesDeltaBminusA = armB.AllocatedBytes - armA.AllocatedBytes,
                    managedHeapBytesAtEnd = GC.GetTotalMemory(forceFullCollection: false),
                    processPeakWorkingSetBytes = process.PeakWorkingSet64,
                    processPeakPagedMemoryBytes = process.PeakPagedMemorySize64,
                    totalProcessorTimeMs = process.TotalProcessorTime.TotalMilliseconds,
                    note = "один прогон, без прогрева; разница по времени между плечами не объясняется и причиной не объявляется"
                },

                stateSize = new
                {
                    coldMemoryPairs = coldState.KnnStore.Entries.Count,
                    armAMemoryPairs = armA.MemoryPairsFinal,
                    armBMemoryPairs = armB.MemoryPairsFinal,
                    armAExactSourceEntries = armA.ExactSourceMapFinal.Count,
                    armBExactSourceEntries = armB.ExactSourceMapFinal.Count
                },

                modelAndFlowLevels = new
                {
                    modelLayersTotal = (string?)null,
                    modelLayersTrainable = (string?)null,
                    modelLayersNote = "не применимо: обучается дискретная память единицы, нейронной сети и слоёв в этом механизме нет",
                    unitFlowLevels = new[]
                    {
                        "уровень 5 ILearningMachine<TranslationDomain>: TranslationMachine (writer)",
                        "уровень 4 ILogicalOrchestrator: внутренний оркестратор перевода (consumer)",
                        "уровень 3 ILogicalFlow<TranslationRoutingRequest>: TranslationRoutingFlow, идентификатор translation-routing-flow",
                        "уровень 2 ILogicalUnit: SemanticTokenizerUnit, ExecutorUnit(ru_en), QualityVerifierUnit"
                    },
                    executedDepth = "все четыре уровня пройдены в каждом обычном проходе; состав уровней в плечах не менялся",
                    levelsChangedByFactor = false
                },

                selfCheckFailures = SelfCheckFailures
            };
            Save("metrics.json", metrics);

            var learningValidity = DetermineValidity(coldReads, armA.PanelReads, armB.PanelReads);
            Save("status.json", new
            {
                experiment = "P65-PRIMARY-01",
                subcase = "P65.1",
                verification_profile = "D05 русский->английский",
                execution_status = "COMPLETED",
                learning_validity = learningValidity,
                hypothesis_status = HypothesisStatus(armA.PanelReads, armB.PanelReads, learningValidity),
                self_check_failures = SelfCheckFailures,
                finished_at_utc = DateTime.UtcNow
            });

            Console.WriteLine("опыт P65-PRIMARY-01 завершён");
            Console.WriteLine($"обучено строк: всего {_nativeTrainedRows} (плечо A {armA.TrainedRows}, плечо B {armB.TrainedRows})");
            Console.WriteLine($"обычных проходов: {_ordinaryFlowCalls}");
            Console.WriteLine($"самопроверок нарушено: {SelfCheckFailures.Count}");
            foreach (var failure in SelfCheckFailures) Console.WriteLine("  " + failure);
            return SelfCheckFailures.Count == 0 ? 0 : 3;
        }
        catch (Exception ex)
        {
            // A failure is saved as a failure: the text, the stage and the actual counters.
            // It is not replaced by a zero accuracy and is not swallowed.
            try
            {
                Save("failure.json", new
                {
                    stage = "см. текст ошибки",
                    error = ex.ToString(),
                    nativeTrainCalls = _nativeTrainCalls,
                    nativeTrainedRows = _nativeTrainedRows,
                    admissionAttempts = _admissionAttempts,
                    ordinaryFlowCalls = _ordinaryFlowCalls,
                    utc = DateTime.UtcNow
                });
                Save("status.json", new
                {
                    experiment = "P65-PRIMARY-01",
                    subcase = "P65.1",
                    verification_profile = "D05 русский->английский",
                    execution_status = "FAILED",
                    learning_validity = "UNKNOWN",
                    hypothesis_status = "OPEN",
                    finished_at_utc = DateTime.UtcNow
                });
            }
            catch { /* if writing the report about the failure did not succeed either, a nonzero exit code stays */ }

            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    // ── One arm as a whole ───────────────────────────────────────────────────

    private static async Task<ArmResult> RunArm(
        string armLabel,
        bool allowContrastException,
        Lesson history,
        (Lesson Candidate, ContrastManifest? Manifest)[] candidates,
        PanelRow[] panel,
        TranslationSemanticTokenizer tokenizer,
        string expectedColdHash)
    {
        var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var armClock = Stopwatch.StartNew();

        // An arm begins with an equal empty memory.
        var machine = new TranslationMachine();
        var startState = RequireOk(machine.ExportCheckpoint(), $"стартовый снимок плеча {armLabel}");
        var startHash = StateHash(startState);

        var trainClock = Stopwatch.StartNew();

        // Step 1. The native lesson of the history is trained first and without a selection:
        // there is no history yet, there is nothing to compare with.
        var historyBatch = BuildBatch($"P6501-{armLabel}-history", new[] { history }, tokenizer);
        var historyResult = await TrainNative(machine, historyBatch);
        var trainedIds = new List<string> { history.Id };

        var stateAfterHistory = RequireOk(machine.ExportCheckpoint(), $"снимок после истории, плечо {armLabel}");
        var hashAfterHistory = StateHash(stateAfterHistory);

        // The list of the already learned source strings is the "training history"
        // with which the product selection compares the candidates.
        var historyASides = new List<string> { history.Source };
        var trainedHistory = new Dictionary<string, Lesson>(StringComparer.Ordinal) { [history.Id] = history };

        // Step 2. The admission attempts. There are exactly as many of them as the passport permitted.
        var decisions = new List<AdmissionDecision>();
        var admitted = new List<Lesson>();
        foreach (var (candidate, manifest) in candidates)
        {
            _admissionAttempts++;
            var decision = Admit(candidate, manifest, historyASides, trainedHistory, allowContrastException);
            decisions.Add(decision);
            if (decision.Admitted) admitted.Add(candidate);
        }

        // Step 3. The admitted rows are trained by the same product writer.
        LearningBatchResultView? admittedResult = null;
        if (admitted.Count > 0)
        {
            var admittedBatch = BuildBatch($"P6501-{armLabel}-admitted", admitted, tokenizer);
            admittedResult = await TrainNative(machine, admittedBatch);
            trainedIds.AddRange(admitted.Select(lesson => lesson.Id));
        }

        trainClock.Stop();

        var finalState = RequireOk(machine.ExportCheckpoint(), $"итоговый снимок плеча {armLabel}");

        // Step 4. The panel is read by the ordinary consumer right after the intervention,
        // before any restoration of the state. The first row of the panel is the check
        // of the preservation of the old right answer.
        var reads = new List<FlowRead>();
        foreach (var row in panel)
            reads.Add(await OrdinaryFlow(machine, armLabel, "after", row));

        armClock.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedStart;

        return new ArmResult(
            Arm: armLabel,
            ContrastExceptionEnabled: allowContrastException,
            StartHash: startHash,
            StateHashAfterHistory: hashAfterHistory,
            StateHashFinal: StateHash(finalState),
            HistoryBatch: historyResult,
            AdmittedBatch: admittedResult,
            Decisions: decisions,
            TrainedExampleIds: trainedIds,
            TrainedRows: historyResult.RowsTrained + (admittedResult?.RowsTrained ?? 0),
            MemoryPairsFinal: finalState.KnnStore.Entries.Count,
            ExactSourceMapFinal: ExactSourceEntries(finalState),
            MemoryEntriesFinal: finalState.KnnStore.Entries
                .Select(entry => new MemoryEntryView(entry.Signature, entry.Source, entry.Target))
                .ToList(),
            PanelReads: reads,
            ElapsedMs: armClock.Elapsed.TotalMilliseconds,
            TrainElapsedMs: trainClock.Elapsed.TotalMilliseconds,
            AllocatedBytes: allocated,
            StartedFromExpectedColdState: startHash == expectedColdHash);
    }

    // ── The selection of a candidate: the only changed section ─────────────────────

    private static AdmissionDecision Admit(
        Lesson candidate,
        ContrastManifest? manifest,
        IReadOnlyList<string> historyASides,
        IReadOnlyDictionary<string, Lesson> trainedHistory,
        bool allowContrastException)
    {
        // Step 1 is the same in both arms: the product protection from near-duplicates.
        // Exactly the product method is called and not a retelling of it.
        var pair = ToTrainReadyPair(candidate);
        var survivors = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            new[] { pair }, historyASides, OverlapThreshold);

        // The highest similarity with the history: it decides the outcome of step 1.
        var nearest = historyASides
            .Select(side => (Side: side, Overlap: TranslationStructuredBatchBuilder.ComputeTokenOverlap(candidate.Source, side)))
            .OrderByDescending(x => x.Overlap)
            .FirstOrDefault();

        if (survivors.Count > 0)
            return new AdmissionDecision(
                CandidateId: candidate.Id,
                CandidateSource: candidate.Source,
                MaxOverlapWithHistory: nearest.Overlap,
                Threshold: OverlapThreshold,
                PassedProductFilter: true,
                ManifestPresent: manifest is not null,
                ManifestValid: false,
                ManifestFailures: Array.Empty<string>(),
                ExceptionEnabled: allowContrastException,
                ExceptionApplied: false,
                Admitted: true,
                Outcome: "ДОПУЩЕН_КАК_НОВЫЙ",
                Reason: $"похожесть с историей {nearest.Overlap:F4} ниже порога {OverlapThreshold:F2}");

        // Step 2 is only in arm B: the exception by a valid passport.
        var failures = ValidateManifest(candidate, manifest, trainedHistory);
        var manifestValid = failures.Count == 0;

        if (allowContrastException && manifestValid)
            return new AdmissionDecision(
                CandidateId: candidate.Id,
                CandidateSource: candidate.Source,
                MaxOverlapWithHistory: nearest.Overlap,
                Threshold: OverlapThreshold,
                PassedProductFilter: false,
                ManifestPresent: true,
                ManifestValid: true,
                ManifestFailures: Array.Empty<string>(),
                ExceptionEnabled: true,
                ExceptionApplied: true,
                Admitted: true,
                Outcome: "ДОПУЩЕН_ПО_ПАСПОРТУ_ПРОТИВОПОСТАВЛЕНИЯ",
                Reason: $"похожесть {nearest.Overlap:F4} не ниже порога {OverlapThreshold:F2}, но паспорт противопоставления действителен: ссылка на урок {manifest!.ContrastOf}, изменённый закон {manifest.ChangedLaw}, обе стороны проверены вручную");

        return new AdmissionDecision(
            CandidateId: candidate.Id,
            CandidateSource: candidate.Source,
            MaxOverlapWithHistory: nearest.Overlap,
            Threshold: OverlapThreshold,
            PassedProductFilter: false,
            ManifestPresent: manifest is not null,
            ManifestValid: manifestValid,
            ManifestFailures: failures,
            ExceptionEnabled: allowContrastException,
            ExceptionApplied: false,
            Admitted: false,
            Outcome: "ОТКЛОНЁН_КАК_ПОЧТИ_ДУБЛИКАТ",
            Reason: allowContrastException
                ? $"похожесть {nearest.Overlap:F4} не ниже порога {OverlapThreshold:F2}, исключение не выдано: {(failures.Count == 0 ? "паспорт действителен, но исключение выключено" : string.Join("; ", failures))}"
                : $"похожесть {nearest.Overlap:F4} не ниже порога {OverlapThreshold:F2}; в этом плече исключений нет");
    }

    // The check of the passport only by the form: the reference, one named law, the note
    // of the check and both non-empty sides that differ from the named old lesson.
    // The meaning of the row is NOT evaluated here: there is no automatic judge of novelty.
    private static List<string> ValidateManifest(
        Lesson candidate,
        ContrastManifest? manifest,
        IReadOnlyDictionary<string, Lesson> trainedHistory)
    {
        var failures = new List<string>();

        if (manifest is null)
        {
            failures.Add("паспорта противопоставления нет");
            return failures;
        }

        if (!string.Equals(manifest.ExampleId, candidate.Id, StringComparison.Ordinal))
            failures.Add($"паспорт выписан на другую строку: {manifest.ExampleId}");

        if (string.IsNullOrWhiteSpace(manifest.ContrastOf) ||
            !trainedHistory.TryGetValue(manifest.ContrastOf, out var referenced))
        {
            failures.Add($"ссылка на старый урок не найдена в истории обучения: '{manifest.ContrastOf}'");
            referenced = null;
        }

        if (!AllowedChangedLaws.Contains(manifest.ChangedLaw, StringComparer.Ordinal))
            failures.Add($"изменённый закон назван недопустимо: '{manifest.ChangedLaw}' (разрешены polarity, order, quantity)");

        if (!manifest.Verified)
            failures.Add("обе стороны не отмечены как проверенные");

        if (string.IsNullOrWhiteSpace(candidate.Source)) failures.Add("исходная сторона пуста");
        if (string.IsNullOrWhiteSpace(candidate.Target)) failures.Add("целевая сторона пуста");

        if (referenced is not null)
        {
            if (string.Equals(candidate.Source.Trim(), referenced.Source.Trim(), StringComparison.OrdinalIgnoreCase))
                failures.Add("исходная строка совпадает со старым уроком: это не исправление закона");
            if (string.Equals(candidate.Target.Trim(), referenced.Target.Trim(), StringComparison.OrdinalIgnoreCase))
                failures.Add("перевод совпадает со старым уроком: изменённого закона в паре нет");
        }

        return failures;
    }

    // The check of the edge: the admission rule is evaluated without a lesson and without a pass.
    private static EdgeCheck EvaluateEdge(
        string label,
        Lesson candidate,
        ContrastManifest? manifest,
        IReadOnlyDictionary<string, Lesson> trainedHistory)
    {
        _predicateOnlyChecks++;
        var failures = ValidateManifest(candidate, manifest, trainedHistory);
        return new EdgeCheck(
            Case: label,
            CandidateId: candidate.Id,
            ManifestPresent: manifest is not null,
            Failures: failures,
            WouldBeAdmittedByException: failures.Count == 0,
            Note: failures.Count == 0
                ? "исключение было бы выдано"
                : "исключение не выдано: " + string.Join("; ", failures));
    }

    // ── The product training ─────────────────────────────────────────────────

    // The batch is assembled by the common contract of the sets (document 35, the section
    // Translation DTO): one row per lesson, the recipient is the ExecutorUnit
    // of the assigned direction, the signature is the native Signature of the parse.
    private static TranslationLearningBatch BuildBatch(
        string batchId,
        IReadOnlyList<Lesson> lessons,
        TranslationSemanticTokenizer tokenizer)
    {
        var unitId = TranslationUnitIds.ExecutorFor(Direction);
        var examples = lessons.Select(lesson => new TranslationLearningExample(
            ExampleId: lesson.Id,
            UnitId: unitId,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(lesson.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(lesson.Target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: tokenizer.Tokenize(lesson.Source, SourceLang).Signature,
            SourceId: SourceId,
            HeldOut: false)).ToArray();

        return new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: new[] { SourceId });
    }

    private static async Task<LearningBatchResultView> TrainNative(
        TranslationMachine machine,
        TranslationLearningBatch batch)
    {
        _nativeTrainCalls++;
        var result = RequireOk(await machine.TrainStructuredBatchAsync(batch), $"обучение партии {batch.BatchId}");
        _nativeTrainedRows += result.RowsTrained;
        return new LearningBatchResultView(
            BatchId: result.BatchId,
            RowsTrained: result.RowsTrained,
            ExampleIds: batch.Examples.Select(example => example.ExampleId).ToArray(),
            PromotedUnitIds: result.PromotedUnitIds.ToArray(),
            AccuracyBefore: result.AccuracyBefore,
            AccuracyAfter: result.AccuracyAfter,
            ElapsedMs: result.ElapsedMs);
    }

    // ── The ordinary pass through the orchestrator ─────────────────────────────────────

    private static async Task<FlowRead> OrdinaryFlow(
        TranslationMachine machine, string arm, string phase, PanelRow row)
    {
        _ordinaryFlowCalls++;

        var orchestratorResult = await machine.GetOrchestratorAsync();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException("Оркестратор недоступен: " + orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        var request = new LogicalOrchestratorRequest(
            $"P6501-{arm}-{phase}-{row.Id}",
            TranslationRoutingFlow.ScenarioId,
            row.Source,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                { "source_language", SourceLang },
                { "target_language", TargetLang },
                { "topic_domain", Topic }
            });

        var timer = Stopwatch.StartNew();
        var result = await orchestrator.RunAsync(request);
        timer.Stop();

        var flow = result.Value?.FlowResult;
        string? adapterId = null;
        if (flow is not null && flow.Metrics.TryGetValue("adapter_id", out var adapterValue))
            adapterId = adapterValue;
        var actual = result.Value?.FinalHumanResult;
        var knnReached = adapterId is not null && adapterId.Contains("-knn", StringComparison.Ordinal);

        return new FlowRead(
            Arm: arm,
            Phase: phase,
            Id: row.Id,
            Source: row.Source,
            Gold: row.Gold,
            Purpose: row.Purpose,
            Success: result.IsSuccess,
            Error: result.ErrorMessage,
            ErrorCode: result.ErrorCode,
            Actual: actual,
            Correct: string.Equals(actual, row.Gold, StringComparison.Ordinal),
            Verdict: result.Value?.OverallVerdict,
            AdapterId: adapterId,
            KnnReached: knnReached,
            KnnNote: knnReached
                ? "каскад памяти участвовал в этом ответе"
                : "KNN_NOT_REACHED: ответ выдан другой веткой (точное совпадение исходной строки, карта оборотов, карта слов, запасной путь) — каскад уровней памяти не достигнут",
            Metrics: flow?.Metrics,
            Warnings: flow?.Warnings,
            ElapsedMs: timer.Elapsed.TotalMilliseconds);
    }

    // ── The counts ─────────────────────────────────────────────────────────────

    private static object PanelSummary(string title, IReadOnlyList<FlowRead> reads)
    {
        // An attempt of a translation is considered an answer: the fallback stub path is not considered an answer.
        var answered = reads.Count(r => r.Actual is not null && !IsBootstrapPlaceholder(r.Actual));
        var correct = reads.Count(r => r.Correct);
        return new
        {
            panel = title,
            all = reads.Count,
            answered,
            correct,
            correctOverAll = reads.Count == 0 ? 0.0 : correct / (double)reads.Count,
            answeredOverAll = reads.Count == 0 ? 0.0 : answered / (double)reads.Count,
            correctOverAnswered = answered == 0 ? (double?)null : correct / (double)answered,
            rows = reads.Select(r => new
            {
                r.Id,
                r.Source,
                r.Gold,
                r.Actual,
                r.Correct,
                r.AdapterId,
                r.Verdict,
                r.Purpose
            }).ToArray()
        };
    }

    private static bool IsBootstrapPlaceholder(string? text)
        => text is not null && text.StartsWith("[RU_EN:BOOTSTRAP]", StringComparison.Ordinal);

    private static bool IsCorrect(IReadOnlyList<FlowRead> reads, string id)
        => reads.Single(r => r.Id == id).Correct;

    private static string[] GainedCases(IReadOnlyList<FlowRead> before, IReadOnlyList<FlowRead> after)
        => after.Where(a => a.Correct && !before.Single(b => b.Id == a.Id).Correct)
            .Select(a => $"{a.Id} ({a.Purpose})").ToArray();

    private static string[] LostCases(IReadOnlyList<FlowRead> before, IReadOnlyList<FlowRead> after)
        => after.Where(a => !a.Correct && before.Single(b => b.Id == a.Id).Correct)
            .Select(a => $"{a.Id} ({a.Purpose})").ToArray();

    // The acceptance of a wrong law: for a row with a changed polarity the answer
    // of the old lesson is given, that is, the opposite in meaning.
    private static object[] WrongLawRows(IReadOnlyList<FlowRead> reads, string contrastSource, string historyTarget)
        => reads
            .Where(r => string.Equals(r.Source, contrastSource, StringComparison.Ordinal))
            .Select(r => new
            {
                r.Id,
                r.Actual,
                oppositeMeaningReturned = string.Equals(r.Actual, historyTarget, StringComparison.Ordinal),
                note = string.Equals(r.Actual, historyTarget, StringComparison.Ordinal)
                    ? "на отрицательную строку выдан утвердительный перевод старого урока"
                    : "перевод старого урока на эту строку не выдан"
            })
            .ToArray<object>();

    private static string DetermineValidity(
        IReadOnlyList<FlowRead> cold,
        IReadOnlyList<FlowRead> armA,
        IReadOnlyList<FlowRead> armB)
    {
        var coldCorrect = cold.Count(r => r.Correct);
        var aCorrect = armA.Count(r => r.Correct);
        var bCorrect = armB.Count(r => r.Correct);

        // If neither before nor after any arm gives a right answer, this is 0 -> 0.
        if (coldCorrect == 0 && aCorrect == 0 && bCorrect == 0)
            return "INVALID_ZERO_TO_ZERO";

        // The acquisition of the skill in at least one arm after real training.
        if (aCorrect > coldCorrect || bCorrect > coldCorrect)
            return "VALID_FOR_NAMED_UNIT";

        return "INVALID_ZERO_TO_ZERO";
    }

    private static string HypothesisStatus(
        IReadOnlyList<FlowRead> armA,
        IReadOnlyList<FlowRead> armB,
        string validity)
    {
        if (validity != "VALID_FOR_NAMED_UNIT") return "OPEN";

        var contrastA = armA.Single(r => r.Id == "p65-q2").Correct;
        var contrastB = armB.Single(r => r.Id == "p65-q2").Correct;
        var retainedA = armA.Single(r => r.Id == "p65-q1").Correct;
        var retainedB = armB.Single(r => r.Id == "p65-q1").Correct;

        // The hypothesis: the exception by a passport lets the new law into the training
        // without losing the old right answer.
        if (!contrastA && contrastB && retainedA && retainedB)
            return "SUPPORTED_FOR_NAMED_METRIC";

        return "NOT_SUPPORTED_IN_VALID_COMPARISON";
    }

    // ── Service parts ────────────────────────────────────────────────────────────

    private static TranslationTrainReadyPair ToTrainReadyPair(Lesson lesson)
        => new(
            Id: lesson.Id,
            Source: SourceId,
            Direction: Direction.ToString(),
            PairFamily: "p65-history-admission",
            Prompt: lesson.Source,
            ASide: lesson.Source,
            Chosen: lesson.Target,
            Rejected: "[WRONG: missing translation]",
            ValidationOutcome: "train_ready",
            ValidationErrors: null);

    private static object DescribeLesson(Lesson lesson, SemanticTokenSequence sequence) => new
    {
        lesson.Id,
        lesson.Source,
        lesson.Target,
        lesson.Role,
        signature = sequence.Signature,
        prefixSignature = sequence.PrefixSignature,
        structureSignature = sequence.StructureSignature,
        pattern = sequence.Pattern.ToString()
    };

    private static List<MapEntryView> ExactSourceEntries(TranslationMachineCheckpoint checkpoint)
        => checkpoint.Executors
            .Where(executor => executor.Direction == Direction)
            .SelectMany(executor => executor.ExactSourceMap)
            .Select(entry => new MapEntryView(entry.Key, entry.Value))
            .ToList();

    private static string StateHash(TranslationMachineCheckpoint checkpoint)
    {
        var payload = JsonSerializer.Serialize(new
        {
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
            checkpoint.HasStructuredTraining
        }, Json);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    private static T RequireOk<T>(AgentInfrastructure.OperationResult<T> result, string what)
    {
        if (!result.IsSuccess) throw new InvalidOperationException($"{what}: {result.ErrorMessage} ({result.ErrorCode})");
        return result.Value!;
    }

    private static void Save(string name, object payload)
    {
        Directory.CreateDirectory(_out);
        var text = JsonSerializer.Serialize(payload, Json).Replace("\r\n", "\n").Replace("\r", "\n");
        File.WriteAllText(Path.Combine(_out, name), text + "\n", new UTF8Encoding(false));
    }

    // ── The records ───────────────────────────────────────────────────────────────

    private sealed record Lesson(string Id, string Source, string Target, string Role);

    private sealed record PanelRow(string Id, string Source, string Gold, string Purpose);

    private sealed record ContrastManifest(
        string ExampleId,
        string ContrastOf,
        string ChangedLaw,
        bool Verified,
        string Author,
        int FieldsAuthoredByHand);

    private sealed record AdmissionDecision(
        string CandidateId,
        string CandidateSource,
        double MaxOverlapWithHistory,
        double Threshold,
        bool PassedProductFilter,
        bool ManifestPresent,
        bool ManifestValid,
        IReadOnlyList<string> ManifestFailures,
        bool ExceptionEnabled,
        bool ExceptionApplied,
        bool Admitted,
        string Outcome,
        string Reason);

    private sealed record EdgeCheck(
        string Case,
        string CandidateId,
        bool ManifestPresent,
        IReadOnlyList<string> Failures,
        bool WouldBeAdmittedByException,
        string Note);

    private sealed record LearningBatchResultView(
        string BatchId,
        int RowsTrained,
        IReadOnlyList<string> ExampleIds,
        IReadOnlyList<string> PromotedUnitIds,
        double AccuracyBefore,
        double AccuracyAfter,
        long ElapsedMs);

    private sealed record MapEntryView(string Key, string Value);

    private sealed record MemoryEntryView(string Signature, string Source, string Target);

    private sealed record FlowRead(
        string Arm,
        string Phase,
        string Id,
        string Source,
        string Gold,
        string Purpose,
        bool Success,
        string? Error,
        string? ErrorCode,
        string? Actual,
        bool Correct,
        string? Verdict,
        string? AdapterId,
        bool KnnReached,
        string KnnNote,
        IReadOnlyDictionary<string, string>? Metrics,
        IReadOnlyList<string>? Warnings,
        double ElapsedMs);

    private sealed record ArmResult(
        string Arm,
        bool ContrastExceptionEnabled,
        string StartHash,
        string StateHashAfterHistory,
        string StateHashFinal,
        LearningBatchResultView HistoryBatch,
        LearningBatchResultView? AdmittedBatch,
        IReadOnlyList<AdmissionDecision> Decisions,
        IReadOnlyList<string> TrainedExampleIds,
        int TrainedRows,
        int MemoryPairsFinal,
        IReadOnlyList<MapEntryView> ExactSourceMapFinal,
        IReadOnlyList<MemoryEntryView> MemoryEntriesFinal,
        IReadOnlyList<FlowRead> PanelReads,
        double ElapsedMs,
        double TrainElapsedMs,
        long AllocatedBytes,
        bool StartedFromExpectedColdState);
}
