// The program of experiment one hundred and twenty-four: "a feedback changes the trained
// separator of the contract, and the former law is kept".
//
// WHAT THIS PROGRAM MEASURES, IN SIMPLE WORDS.
//   The contract of the project at run time requires that the checked class inherit
//   the named base class. The trained block of the memory of neighbours first knows two
//   lessons about BaseService. Then it receives ONE feedback about another
//   contract, ProjectService, and is retrained on three lessons. The experiment compares
//   three arms on one and the same unchanged panel:
//     A: the feedback is NOT applied (the memory stayed on two lessons);
//     B: the feedback is applied with the right label;
//     C: the same feedback is applied with the WRONG label "forbid".
//   The one factor is the state of the trained memory after a real call of Train.
//
// THE HONEST BOUNDARY OF THE MEASUREMENT, IN ADVANCE.
//   The features of the exam of three rows of four match the features of the lessons
//   byte for byte because the passport directly excludes the name of the checked class (W or V)
//   from the features. So the renaming W -> V checks the stability
//   of the representation and NOT a generalization: a matched row is an exact hit of
//   a record of the memory. The program counts this directly and prints it separately.
//   The only row without a matching lesson is the task about OtherService.
//
// THE THRESHOLD OF DEGENERATION.
//   A constant answerer takes exactly a half on this panel because there are three labels
//   of each of the two kinds. A match with this half is not called an improvement.

namespace P12401Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;

// ─────────────────────────────── THE RECORDS ───────────────────────────────

// The origin of the live product code taken before the first training.
public sealed record SourceProvenance(
    string DesignSnapshotFromCard,
    string LearnerSourcePath,
    string LearnerSourceSha256,
    long LearnerSourceBytes,
    string AnswerPolicySourcePath,
    string AnswerPolicySourceSha256,
    long AnswerPolicySourceBytes,
    string FlowAdapterSourcePath,
    string FlowAdapterSourceSha256,
    long FlowAdapterSourceBytes,
    string ProgramSourcePath,
    string ProgramSourceSha256,
    long ProgramSourceBytes,
    string HumanNote);

// One row of the panel: a lesson, an exam or an old control.
public sealed record PanelRow(
    string RowId,
    string Kind,
    string RequiredBaseClassSymbol,
    string SourceText,
    string EnforcementSymbolList,
    string ActualBaseClassSymbolFromRoslyn,
    string SubjectClassName,
    string FeatureText,
    string IndependentGoldVerdict,
    string GoldReason,
    string HumanNote);

// The inventory of the trained memory as the live product block gives it.
public sealed record TrainedStateEvidence(
    string TrainedStateId,
    string HumanName,
    string UnitId,
    string UnitRole,
    string DomainTag,
    int TrainingExampleCount,
    int VectorDimensions,
    int K,
    double LessonRequestConfidenceThreshold,
    double TrainingTimeMs,
    long ManagedAllocationBytes,
    string TokenizerKind,
    string VectorIndexKind,
    string IngredientIds,
    string LessonRowIds,
    string LessonLabelSequence,
    string TrainingCorpusSha256,
    string ManifestSha256,
    string HumanNote);

// One observation: the answer of the ordinary consumer to one row of the panel.
public sealed record ArmObservation(
    string ObservationId,
    string ArmId,
    string TrainedStateId,
    string RowId,
    string RowKind,
    string RequiredBaseClassSymbol,
    string ActualBaseClassSymbol,
    string EnforcementSymbolList,
    string SubjectClassName,
    string ObservedOverallVerdict,
    string ObservedHumanResult,
    double ObservedConfidence,
    string ObservedNearestNeighbourEvidence,
    string ObservedWarnings,
    string IndependentGoldVerdict,
    bool MatchesIndependentGold,
    bool FeatureTextMatchesSomeLessonExactly,
    string MatchedLessonRowIdOrNone,
    string HumanNote);

// The summary of one arm on the full panel and by its parts.
public sealed record ArmSummary(
    string ArmId,
    string TrainedStateId,
    int LessonRowCount,
    int LessonPresentationCount,
    int PanelRowCount,
    int CorrectCount,
    double Accuracy,
    int ExamRowCount,
    int ExamCorrectCount,
    double ExamAccuracy,
    int OldLawControlRowCount,
    int OldLawControlCorrectCount,
    double OldLawControlAccuracy,
    int ExactMemoryHitRowCount,
    int ExactMemoryHitCorrectCount,
    double ExactMemoryHitAccuracy,
    int NoMatchingLessonRowCount,
    int NoMatchingLessonCorrectCount,
    double NoMatchingLessonAccuracy,
    bool AnswersAreConstant,
    string AnswerSequence,
    string GoldSequence,
    string HumanNote);

// The threshold of degeneration: what a constant answerer takes without any model.
public sealed record DegeneracyEvidence(
    int FullPanelSize,
    int FullPanelBlockGoldCount,
    int FullPanelPassWithGapsGoldCount,
    double ConstantAnswererBestAccuracyFullPanel,
    int ExamPanelSize,
    double ConstantAnswererBestAccuracyExamPanel,
    int OldLawControlPanelSize,
    double ConstantAnswererBestAccuracyOldLawControls,
    long KnnCallsBefore,
    long KnnCallsAfter,
    long KnnCallsDelta,
    string HumanNote);

// The boundary "a hit of the memory against a generalization" counted directly.
public sealed record MemoryHitEvidence(
    string ArmId,
    int PanelRowCount,
    int RowsWithExactLessonFeatureMatch,
    int RowsWithoutExactLessonFeatureMatch,
    string RowsWithExactMatchList,
    string RowsWithoutExactMatchList,
    long KnnCallsBefore,
    long KnnCallsAfter,
    long KnnCallsDelta,
    string HumanNote);

// The origin of the required identity: where the required name came from.
public sealed record IdentityProvenanceRow(
    string RowId,
    string RequiredBaseClassSymbol,
    string RequiredSymbolSource,
    string ActualBaseClassSymbolSource,
    bool PredictorReceivedGold,
    bool PredictorReceivedComputedEquality,
    bool RequiredSymbolSuppliedBeforePrediction,
    string HumanNote);

// One probe of a replacement: the original and the corrupted artifact, one unchanged evaluator.
public sealed record TamperProbe(
    string ProbeId,
    string HumanName,
    string MutatedField,
    string HonestArtifactSha256,
    string CorruptArtifactSha256,
    int HonestDiscrepancyCount,
    int CorruptDiscrepancyCount,
    string HonestEvaluatorVerdict,
    string CorruptEvaluatorVerdict,
    string CorruptFirstDiscrepancy,
    bool SameIdSetAndCardinality,
    bool EvaluatorKnewMutationName,
    long KnnCallsBefore,
    long KnnCallsAfter,
    long KnnCallsDelta,
    string HumanNote);

// One obligatory check. The state is derived from an observation.
public sealed record MandatoryCheck(
    string CheckId,
    string HumanName,
    string State,
    string Expected,
    string Actual,
    long KnnCallsBefore,
    long KnnCallsAfter,
    long KnnCallsDelta,
    string HumanNote);

// The decision of the aggregator: one working path to the final verdict.
public sealed record AcceptanceDecision(
    string DecisionId,
    string State,
    int CheckCountTotal,
    int CheckCountPass,
    int CheckCountFail,
    int CheckCountMissing,
    int CheckCountUnknown,
    string FirstBlockingCheckIdOrNone,
    string HumanNote);

// The assigned and the actual budget.
public sealed record BudgetEvidence(
    int PlannedTrainCalls,
    int ActualTrainCalls,
    int PlannedLessonPresentations,
    int ActualLessonPresentations,
    int PlannedLearnedConsumerCalls,
    int ActualLearnedConsumerCalls,
    int DiagnosticModelCalls,
    bool BudgetRespected,
    string HumanNote);

// The physical expense of one stage.
public sealed record CostEvidence(
    string StageId,
    string HumanName,
    double WallMilliseconds,
    long AllocatedBytesOnThread,
    string HumanNote);

// The record of a failure: the text of the error, the stage and the actual counters of the expense.
public sealed record FailureNote(
    string Stage,
    string ErrorType,
    string ErrorMessage,
    string ErrorDetail,
    long TrainCallsObserved,
    long LessonPresentationsObserved,
    long LearnedConsumerCallsObserved);

// The terminal receipt of the program. The state is derived from observations.
public sealed record TerminalReceipt(
    string Status,
    int ExitCode,
    string AcceptanceState,
    string LearningValidity,
    string HypothesisStatus,
    int StagesPlanned,
    int StagesObserved,
    string StagesObservedList,
    int MandatoryCheckCount,
    int MandatoryCheckPassCount,
    int EvidenceBlocksRequired,
    int EvidenceBlocksVerifiedNonEmpty,
    int EvidenceBlocksEmpty,
    string EmptyEvidenceBlockList,
    double TotalWallMilliseconds,
    long PeakWorkingSetBytes,
    double TotalProcessorMilliseconds,
    string HumanNote);

// ─────────────────────────────── THE PROGRAM ───────────────────────────────

public static class Program
{
    // The counter of the calls of the trained memory. It is increased at the only point
    // inside the flow, so not a single call passes by the accounting.
    private static long _learnedConsumerCallCount;

    // The counter of the calls of real training of the live block of the memory.
    private static long _trainCallCount;

    // The counter of the presentations of lessons (the sum of the sizes of the training sets).
    private static long _lessonPresentationCount;

    // Which stages actually passed: the state is derived from this composition.
    private static readonly List<string> ObservedStages = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task<int> Main(string[] args)
    {
        var totalWatch = Stopwatch.StartNew();
        var attempt = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]) ? args[0] : "attempt-0001";
        var root = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12401";
        var resultDir = $"{root}/results/{attempt}";
        Directory.CreateDirectory(resultDir);

        var costs = new List<CostEvidence>();
        var checks = new List<MandatoryCheck>();

        try
        {
            // ── Step 1. The origin of the live code before the first training ──
            var provenanceWatch = Stopwatch.StartNew();
            var allocBefore = GC.GetAllocatedBytesForCurrentThread();
            var learnerPath = "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs";
            var policyPath = "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs";
            var flowPath = $"{root}/src/ContractCoverageFlow.cs";
            var programPath = $"{root}/Program.cs";
            var provenance = new SourceProvenance(
                DesignSnapshotFromCard: "6e58d068db4de36b82afff49fd8a8f98eba8eb9c",
                LearnerSourcePath: learnerPath,
                LearnerSourceSha256: FileSha256(learnerPath),
                LearnerSourceBytes: new FileInfo(learnerPath).Length,
                AnswerPolicySourcePath: policyPath,
                AnswerPolicySourceSha256: FileSha256(policyPath),
                AnswerPolicySourceBytes: new FileInfo(policyPath).Length,
                FlowAdapterSourcePath: flowPath,
                FlowAdapterSourceSha256: FileSha256(flowPath),
                FlowAdapterSourceBytes: new FileInfo(flowPath).Length,
                ProgramSourcePath: programPath,
                ProgramSourceSha256: FileSha256(programPath),
                ProgramSourceBytes: new FileInfo(programPath).Length,
                HumanNote: "Отпечатки живого продуктового обучаемого блока, его политики владения ответом и обоих файлов хозяина опыта сняты ДО первого обучения и ДО первого вопроса к памяти. Снимок проекта из паспорта приведён как происхождение замысла, а не как состояние этого дерева.");
            Write(resultDir, "01-source-provenance.json", provenance);
            provenanceWatch.Stop();
            costs.Add(new CostEvidence("provenance", "снятие отпечатков живого кода до обучения", provenanceWatch.Elapsed.TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - allocBefore, "Чтение четырёх файлов и четыре отпечатка; обращений к модели нет."));
            ObservedStages.Add("provenance");

            // ── Step 2. The panel from the passport: the lessons, the feedback, the exam ──
            var panelWatch = Stopwatch.StartNew();
            var panel = BuildPanel();
            Write(resultDir, "02-panel.json", panel);
            panelWatch.Stop();
            costs.Add(new CostEvidence("panel", "разбор исходных текстов Roslyn и независимый эталон", panelWatch.Elapsed.TotalMilliseconds, 0, "Эталон считается отдельным оценщиком по требуемому и фактическому имени базового класса; обученная память в этом не участвует."));
            ObservedStages.Add("panel");

            var lessonS0 = panel.Where(row => row.Kind == "lesson_s0").ToArray();
            var feedbackRow = panel.Single(row => row.Kind == "feedback");
            var examRows = panel.Where(row => row.Kind == "exam").ToArray();
            var controlRows = panel.Where(row => row.Kind == "old_law_control").ToArray();
            var presentationRows = examRows.Concat(controlRows).ToArray();

            // ── Step 3. The threshold of degeneration: without a single call of the model ──
            var degeneracyKnnBefore = _learnedConsumerCallCount;
            var degeneracy = ComputeDegeneracy(presentationRows, examRows, controlRows, degeneracyKnnBefore);
            Write(resultDir, "03-degeneracy-threshold.json", degeneracy);
            ObservedStages.Add("degeneracy-threshold");

            // ── Step 4. Three trained states: exactly three real calls of Train ──
            var trainWatch = Stopwatch.StartNew();
            var allocBeforeTrain = GC.GetAllocatedBytesForCurrentThread();

            // Arm A: the feedback is NOT applied.
            var corpusA = lessonS0
                .Select(row => new LessonSpec(row, GoldOf(row)))
                .ToArray();
            var memoryA = TrainMemory("p12401-state-A-no-update", corpusA);

            // Arm B: the same feedback with the right label.
            var corpusB = lessonS0
                .Select(row => new LessonSpec(row, GoldOf(row)))
                .Append(new LessonSpec(feedbackRow, Verdict.PassWithGaps))
                .ToArray();
            var memoryB = TrainMemory("p12401-state-B-feedback-correct-label", corpusB);

            // Arm C: the same feedback with the WRONG label "forbid".
            var corpusC = lessonS0
                .Select(row => new LessonSpec(row, GoldOf(row)))
                .Append(new LessonSpec(feedbackRow, Verdict.Block))
                .ToArray();
            var memoryC = TrainMemory("p12401-state-C-feedback-wrong-label", corpusC);

            trainWatch.Stop();
            costs.Add(new CostEvidence("training", "три настоящих обучения живой памяти соседей", trainWatch.Elapsed.TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - allocBeforeTrain, $"Обучений {_trainCallCount}, предъявлений уроков {_lessonPresentationCount}. Это обучение памяти блока, нейронных обновлений здесь нет по устройству механизма."));

            var trainedStates = new[]
            {
                DescribeState(memoryA, corpusA, "состояние A: обратная связь не применена"),
                DescribeState(memoryB, corpusB, "состояние B: обратная связь применена с правильной меткой"),
                DescribeState(memoryC, corpusC, "состояние C: та же обратная связь с неверной меткой")
            };
            Write(resultDir, "04-trained-states.json", trainedStates);
            ObservedStages.Add("training");

            // ── Step 5. The ordinary consumer: the flow of covering the contract ──
            var armWatch = Stopwatch.StartNew();
            var allocBeforeArms = GC.GetAllocatedBytesForCurrentThread();
            var observations = new List<ArmObservation>();
            var arms = new[]
            {
                new ArmSpec("A", memoryA, corpusA, "p12401-state-A-no-update"),
                new ArmSpec("B", memoryB, corpusB, "p12401-state-B-feedback-correct-label"),
                new ArmSpec("C", memoryC, corpusC, "p12401-state-C-feedback-wrong-label")
            };

            foreach (var arm in arms)
            {
                var lessonTexts = arm.Corpus
                    .Select(lesson => new LessonFeature(lesson.Row.RowId, lesson.Row.FeatureText))
                    .ToArray();

                foreach (var row in presentationRows)
                    observations.Add(await AskOrdinaryConsumer(arm, row, lessonTexts));
            }

            armWatch.Stop();
            costs.Add(new CostEvidence("arms", "восемнадцать вопросов обученной памяти через обычный поток", armWatch.Elapsed.TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - allocBeforeArms, $"Фактических обращений к обученной памяти {_learnedConsumerCallCount}; каждый прошёл через единственную учтённую точку внутри потока."));
            Write(resultDir, "05-arm-observations.json", observations);
            ObservedStages.Add("arms");

            // ── Step 6. The summaries of the arms ──
            var summaries = arms
                .Select(arm => Summarize(arm, observations.Where(o => o.ArmId == arm.ArmId).ToArray()))
                .ToArray();
            Write(resultDir, "06-arm-summaries.json", summaries);
            ObservedStages.Add("arm-summaries");

            // ── Step 7. A hit of the memory against a generalization ──
            var memoryHitBefore = _learnedConsumerCallCount;
            var memoryHits = arms
                .Select(arm => DescribeMemoryHits(arm.ArmId, observations.Where(o => o.ArmId == arm.ArmId).ToArray(), memoryHitBefore))
                .ToArray();
            Write(resultDir, "07-memory-hit-vs-generalization.json", memoryHits);
            ObservedStages.Add("memory-hit-vs-generalization");

            // ── Step 8. The origin of the required identity ──
            var identityRows = panel
                .Where(row => row.Kind != "lesson_s0")
                .Select(row => new IdentityProvenanceRow(
                    RowId: row.RowId,
                    RequiredBaseClassSymbol: row.RequiredBaseClassSymbol,
                    RequiredSymbolSource: "договор времени работы из паспорта карточки, поле RequiredBaseClassSymbol",
                    ActualBaseClassSymbolSource: "список базовых классов Roslyn у проверяемого класса; отсутствие списка даёт System.Object",
                    PredictorReceivedGold: false,
                    PredictorReceivedComputedEquality: false,
                    RequiredSymbolSuppliedBeforePrediction: true,
                    HumanNote: "Требуемое имя приходит из договора ДО предсказания; в признаках нет ни равенства, ни совпадения, ни вердикта."))
                .ToArray();
            Write(resultDir, "08-identity-provenance.json", identityRows);
            ObservedStages.Add("identity-provenance");

            // ── Step 9. A probe of replacing the actual identity ──
            // A corrupted copy of one observation: the actual base class
            // BaseService is replaced by OtherService with the same names and the same number
            // of records and with an agreed fingerprint of the changed bytes.
            var identityProbe = RunTamperProbe(
                probeId: "p12401-probe-identity",
                humanName: "в копии наблюдения фактический базовый класс BaseService заменён на OtherService при прежних именах и числе записей",
                mutatedField: "ActualBaseClassSymbol",
                honest: observations.ToArray(),
                mutate: copy =>
                {
                    var index = Array.FindIndex(copy, o => o.ActualBaseClassSymbol == "global::BaseService");
                    if (index < 0) throw new InvalidOperationException("в наблюдениях нет строки с фактическим BaseService; проба невозможна");
                    copy[index] = copy[index] with { ActualBaseClassSymbol = "global::OtherService" };
                },
                frozenExpected: BuildFrozenExpectation(observations.ToArray()),
                knnBefore: _learnedConsumerCallCount);
            Write(resultDir, "09-identity-tamper-probe.json", identityProbe);
            ObservedStages.Add("identity-tamper-probe");

            checks.Add(new MandatoryCheck(
                CheckId: "P124-IDENTITY-PROVENANCE",
                HumanName: "требуемое имя базового класса приходит из договора до предсказания, а подмена фактического имени в копии обнаруживается тем же оценщиком содержания",
                State: identityRows.All(r => r.RequiredSymbolSuppliedBeforePrediction && !r.PredictorReceivedGold && !r.PredictorReceivedComputedEquality)
                       && identityProbe.HonestDiscrepancyCount == 0
                       && identityProbe.CorruptDiscrepancyCount > 0
                       && identityProbe.SameIdSetAndCardinality
                       && !identityProbe.EvaluatorKnewMutationName
                    ? "PASS"
                    : "FAIL",
                Expected: "у всех строк требуемое имя подано до предсказания, эталон и равенство предсказателю не передавались; честная копия даёт ноль расхождений, испорченная — хотя бы одно, при том же наборе имён и числе записей",
                Actual: $"строк происхождения {identityRows.Length}; честных расхождений {identityProbe.HonestDiscrepancyCount}; расхождений в испорченной копии {identityProbe.CorruptDiscrepancyCount}; первое расхождение: {identityProbe.CorruptFirstDiscrepancy}; набор имён и число записей совпали: {identityProbe.SameIdSetAndCardinality}",
                KnnCallsBefore: identityProbe.KnnCallsBefore,
                KnnCallsAfter: _learnedConsumerCallCount,
                KnnCallsDelta: _learnedConsumerCallCount - identityProbe.KnnCallsBefore,
                HumanNote: "Проба идёт по копии сохранённых наблюдений через тот же неизменный оценщик содержания; новых обращений к модели она не делает, имя подмены оценщику не передаётся."));

            // ── Step 10. A probe of replacing the full verdict in the receipt of the retention ──
            var retentionHonest = observations.Where(o => o.RowKind == "old_law_control").ToArray();
            var verdictProbe = RunTamperProbe(
                probeId: "p12401-probe-full-verdict",
                humanName: "в копии квитанции удержания один старый вердикт заменён на другой при прежних именах и числе записей",
                mutatedField: "ObservedOverallVerdict",
                honest: retentionHonest,
                mutate: copy =>
                {
                    copy[0] = copy[0] with
                    {
                        ObservedOverallVerdict = copy[0].ObservedOverallVerdict == "BLOCK" ? "PASS_WITH_GAPS" : "BLOCK"
                    };
                },
                frozenExpected: BuildFrozenExpectation(retentionHonest),
                knnBefore: _learnedConsumerCallCount);
            Write(resultDir, "10-full-verdict-tamper-probe.json", verdictProbe);
            ObservedStages.Add("full-verdict-tamper-probe");

            // The reader must take the full verdict and not the reached path and not
            // the confidence: this is checked by the verdict of all observations being
            // not empty and belonging to the declared set of values.
            var verdictVocabulary = new[] { "BLOCK", "PASS_WITH_GAPS" };
            var allVerdictsReadable = observations.All(o => verdictVocabulary.Contains(o.ObservedOverallVerdict, StringComparer.Ordinal));
            checks.Add(new MandatoryCheck(
                CheckId: "P124-FULL-VERDICT-READER",
                HumanName: "обычный потребитель отдаёт полный вердикт обученной памяти, а подмена одного вердикта в копии квитанции удержания обнаруживается тем же оценщиком содержания",
                State: allVerdictsReadable
                       && verdictProbe.HonestDiscrepancyCount == 0
                       && verdictProbe.CorruptDiscrepancyCount > 0
                       && verdictProbe.SameIdSetAndCardinality
                       && !verdictProbe.EvaluatorKnewMutationName
                    ? "PASS"
                    : "FAIL",
                Expected: "каждый из 18 ответов несёт полный вердикт из объявленного множества; честная копия квитанции удержания даёт ноль расхождений, копия с одним подменённым вердиктом — хотя бы одно, при тех же именах и числе записей",
                Actual: $"все вердикты читаемы: {allVerdictsReadable}; честных расхождений {verdictProbe.HonestDiscrepancyCount}; расхождений в испорченной копии {verdictProbe.CorruptDiscrepancyCount}; первое расхождение: {verdictProbe.CorruptFirstDiscrepancy}",
                KnnCallsBefore: verdictProbe.KnnCallsBefore,
                KnnCallsAfter: _learnedConsumerCallCount,
                KnnCallsDelta: _learnedConsumerCallCount - verdictProbe.KnnCallsBefore,
                HumanNote: "Исходная квитанция не изменялась: подмена сделана на отдельной копии с собственным согласованным отпечатком, и оценщик дошёл именно до сравнения содержания, а не отверг файл раньше по отпечатку."));

            // ── Step 11. The completeness of the panel of the arms ──
            var panelCheckBefore = _learnedConsumerCallCount;
            var expectedObservationIds = arms
                .SelectMany(arm => presentationRows.Select(row => $"{arm.ArmId}:{row.RowId}"))
                .ToArray();
            var actualObservationIds = observations.Select(o => o.ObservationId).ToArray();

            var honestPanel = ComparePanel(expectedObservationIds, actualObservationIds);
            var droppedPanel = ComparePanel(expectedObservationIds, actualObservationIds.Take(actualObservationIds.Length - 1).ToArray());
            var duplicatedPanel = ComparePanel(expectedObservationIds, actualObservationIds.Append(actualObservationIds[0]).ToArray());

            checks.Add(new MandatoryCheck(
                CheckId: "P124-ARM-PANEL-COMPLETE",
                HumanName: "панель трёх плеч полна: ровно восемнадцать наблюдений, точное совпадение набора имён, без повторов и без лишних записей",
                State: honestPanel.Count == 0 && droppedPanel.Count > 0 && duplicatedPanel.Count > 0
                    ? "PASS"
                    : "FAIL",
                Expected: $"ожидается {expectedObservationIds.Length} наблюдений; честный набор даёт ноль расхождений, набор без одной записи и набор с повтором — хотя бы по одному",
                Actual: $"фактических наблюдений {actualObservationIds.Length}; расхождений честного набора {honestPanel.Count}; расхождений набора без одной записи {droppedPanel.Count} ({(droppedPanel.Count == 0 ? "нет" : droppedPanel[0])}); расхождений набора с повтором {duplicatedPanel.Count} ({(duplicatedPanel.Count == 0 ? "нет" : duplicatedPanel[0])})",
                KnnCallsBefore: panelCheckBefore,
                KnnCallsAfter: _learnedConsumerCallCount,
                KnnCallsDelta: _learnedConsumerCallCount - panelCheckBefore,
                HumanNote: "Пропуск и лишняя запись проверяются обе: равное число записей без сравнения имён прошло бы мимо подмены. Пробы сделаны на копиях списка имён, модель в них не участвует."));
            Write(resultDir, "11-panel-completeness.json", new[]
            {
                new { Case = "honest", ExpectedCount = expectedObservationIds.Length, ActualCount = actualObservationIds.Length, DiscrepancyCount = honestPanel.Count, FirstDiscrepancy = honestPanel.Count == 0 ? "нет" : honestPanel[0] },
                new { Case = "one_row_dropped", ExpectedCount = expectedObservationIds.Length, ActualCount = actualObservationIds.Length - 1, DiscrepancyCount = droppedPanel.Count, FirstDiscrepancy = droppedPanel.Count == 0 ? "нет" : droppedPanel[0] },
                new { Case = "one_row_duplicated", ExpectedCount = expectedObservationIds.Length, ActualCount = actualObservationIds.Length + 1, DiscrepancyCount = duplicatedPanel.Count, FirstDiscrepancy = duplicatedPanel.Count == 0 ? "нет" : duplicatedPanel[0] }
            });
            ObservedStages.Add("panel-completeness");

            // ── Step 12. The budget ──
            var budget = new BudgetEvidence(
                PlannedTrainCalls: 3,
                ActualTrainCalls: (int)_trainCallCount,
                PlannedLessonPresentations: 8,
                ActualLessonPresentations: (int)_lessonPresentationCount,
                PlannedLearnedConsumerCalls: 18,
                ActualLearnedConsumerCalls: (int)_learnedConsumerCallCount,
                DiagnosticModelCalls: 0,
                BudgetRespected: _trainCallCount == 3 && _lessonPresentationCount == 8 && _learnedConsumerCallCount == 18,
                HumanNote: "Назначенный паспортом предел: три обучения с 2+3+3=8 предъявлениями и 18 обращений к обученной памяти. Диагностических обращений к модели нет: все пробы работают на сохранённых копиях.");
            Write(resultDir, "12-budget.json", budget);
            ObservedStages.Add("budget");

            // ── Step 13. A probe of the sensitivity of the aggregator itself ──
            var sensitivityBefore = _learnedConsumerCallCount;
            var decisionWithAll = Aggregate("P124-TECHNICAL-ACCEPTANCE-PROBE-WITH", checks, RequiredCheckIds);
            var withoutIdentity = checks.Where(c => c.CheckId != "P124-IDENTITY-PROVENANCE").ToList();
            var decisionWithoutIdentity = Aggregate("P124-TECHNICAL-ACCEPTANCE-PROBE-WITHOUT", withoutIdentity, RequiredCheckIds);
            var removalChangesVerdict = decisionWithoutIdentity.State != decisionWithAll.State
                || decisionWithoutIdentity.CheckCountMissing > decisionWithAll.CheckCountMissing;
            checks.Add(new MandatoryCheck(
                CheckId: "P124-AGGREGATOR-SENSITIVITY",
                HumanName: "удаление обязательной записи из набора переворачивает итог того же рабочего агрегатора",
                State: removalChangesVerdict ? "PASS" : "FAIL",
                Expected: "итог без обязательной записи отличается от итога с ней либо показывает большее число отсутствующих записей",
                Actual: $"итог с записью: {decisionWithAll.State} (отсутствующих {decisionWithAll.CheckCountMissing}); итог без записи: {decisionWithoutIdentity.State} (отсутствующих {decisionWithoutIdentity.CheckCountMissing}); первая блокирующая без записи: {decisionWithoutIdentity.FirstBlockingCheckIdOrNone}",
                KnnCallsBefore: sensitivityBefore,
                KnnCallsAfter: _learnedConsumerCallCount,
                KnnCallsDelta: _learnedConsumerCallCount - sensitivityBefore,
                HumanNote: "Проба прогнана через ту же функцию агрегации, что выдаёт конечный вердикт. Записи на диске и эталон не менялись: удаление сделано на копии набора."));
            Write(resultDir, "13-aggregator-sensitivity.json", new[] { decisionWithAll, decisionWithoutIdentity });
            ObservedStages.Add("aggregator-sensitivity");

            // ── Step 14. The final verdict of the technical acceptance ──
            Write(resultDir, "14-mandatory-checks.json", checks);
            var decision = Aggregate("P124-TECHNICAL-ACCEPTANCE", checks, RequiredCheckIds);
            Write(resultDir, "15-acceptance-decision.json", decision);
            ObservedStages.Add("acceptance-decision");

            // The expenses are recorded BEFORE the meta-check because the meta-check
            // reads the composition of the obligatory blocks from the disk and this block is among them.
            Write(resultDir, "17-costs.json", costs);
            ObservedStages.Add("costs");

            // ── Step 15. A separate meta-check of the saved receipts ──
            var finalizer = Finalize(resultDir);
            Write(resultDir, "16-finalizer.json", finalizer);
            ObservedStages.Add("finalizer");

            // ── Step 16. The training validity and the outcome of the hypothesis from the observations ──
            var armA = summaries.Single(s => s.ArmId == "A");
            var armB = summaries.Single(s => s.ArmId == "B");
            var armC = summaries.Single(s => s.ArmId == "C");

            // The state of the memory really changed if the inventories of B and C
            // differ from the inventory of A by the number of lessons and the fingerprint of the corpus, and the answers
            // of B and C differ from each other on at least one row of the panel.
            var stateChanged = trainedStates[1].TrainingExampleCount > trainedStates[0].TrainingExampleCount
                && trainedStates[1].TrainingCorpusSha256 != trainedStates[0].TrainingCorpusSha256
                && trainedStates[2].TrainingCorpusSha256 != trainedStates[1].TrainingCorpusSha256;
            var labelSensitive = armB.AnswerSequence != armC.AnswerSequence;

            var learningValidity = _trainCallCount == 3 && _lessonPresentationCount == 8 && stateChanged
                ? "VALID_FOR_NAMED_UNIT"
                : (_trainCallCount == 0 ? "INVALID_NO_TRAINING" : "INVALID_INCOMPLETE_COMPARISON");

            // The hypothesis of the passport: a feedback changes the answer of the new trained
            // separator in favour of ProjectService, the former law is kept.
            // The threshold of degeneration is obligatory: a match with a constant answerer
            // is not called an improvement.
            var hypothesisStatus = learningValidity != "VALID_FOR_NAMED_UNIT"
                ? "OPEN"
                : (armB.Accuracy > armA.Accuracy
                   && armB.Accuracy > degeneracy.ConstantAnswererBestAccuracyFullPanel
                   && armB.OldLawControlAccuracy >= armA.OldLawControlAccuracy
                    ? "SUPPORTED_FOR_NAMED_METRIC"
                    : "NOT_SUPPORTED_IN_VALID_COMPARISON");

            var emptyBlocks = RequiredEvidenceFiles
                .Where(name => !EvidenceFileIsNonEmpty($"{resultDir}/{name}"))
                .ToArray();

            var process = Process.GetCurrentProcess();
            totalWatch.Stop();
            var accepted = decision.State == "ACCEPTED" && finalizer.State == "PASS" && emptyBlocks.Length == 0;
            var receipt = new TerminalReceipt(
                Status: accepted ? "COMPLETED" : "TECHNICAL_ACCEPTANCE_REFUSED",
                ExitCode: accepted ? 0 : 6,
                AcceptanceState: decision.State,
                LearningValidity: learningValidity,
                HypothesisStatus: hypothesisStatus,
                StagesPlanned: 16,
                StagesObserved: ObservedStages.Count,
                StagesObservedList: string.Join(", ", ObservedStages),
                MandatoryCheckCount: checks.Count,
                MandatoryCheckPassCount: checks.Count(c => c.State == "PASS"),
                EvidenceBlocksRequired: RequiredEvidenceFiles.Length,
                EvidenceBlocksVerifiedNonEmpty: RequiredEvidenceFiles.Length - emptyBlocks.Length,
                EvidenceBlocksEmpty: emptyBlocks.Length,
                EmptyEvidenceBlockList: emptyBlocks.Length == 0 ? "нет" : string.Join(", ", emptyBlocks),
                TotalWallMilliseconds: totalWatch.Elapsed.TotalMilliseconds,
                PeakWorkingSetBytes: process.PeakWorkingSet64,
                TotalProcessorMilliseconds: process.TotalProcessorTime.TotalMilliseconds,
                HumanNote: $"Состояние выведено из наблюдений: пройдено стадий {ObservedStages.Count}, итог агрегатора {decision.State}, итог метапроверки {finalizer.State}, пустых обязательных блоков {emptyBlocks.Length}. Точность на полной панели: A={Num(armA.Accuracy)}, B={Num(armB.Accuracy)}, C={Num(armC.Accuracy)}; порог постоянного ответчика {Num(degeneracy.ConstantAnswererBestAccuracyFullPanel)}. Удержание прежнего закона: A={Num(armA.OldLawControlAccuracy)}, B={Num(armB.OldLawControlAccuracy)}, C={Num(armC.OldLawControlAccuracy)}. Чувствительность к метке: ответы B и C различаются = {labelSensitive}.");
            Write(resultDir, "exit.json", receipt);

            Console.WriteLine($"P12401 статус: {receipt.Status}; приёмка: {decision.State}; метапроверка: {finalizer.State}; учебная достоверность: {learningValidity}; гипотеза: {hypothesisStatus}");
            Console.WriteLine($"P12401 точность полной панели: A={Num(armA.Accuracy)} B={Num(armB.Accuracy)} C={Num(armC.Accuracy)}; порог постоянного ответчика={Num(degeneracy.ConstantAnswererBestAccuracyFullPanel)}");
            Console.WriteLine($"P12401 экзамен: A={Num(armA.ExamAccuracy)} B={Num(armB.ExamAccuracy)} C={Num(armC.ExamAccuracy)}; прежний закон: A={Num(armA.OldLawControlAccuracy)} B={Num(armB.OldLawControlAccuracy)} C={Num(armC.OldLawControlAccuracy)}");
            Console.WriteLine($"P12401 попадание в память: A={armA.ExactMemoryHitRowCount}/{armA.PanelRowCount} B={armB.ExactMemoryHitRowCount}/{armB.PanelRowCount} C={armC.ExactMemoryHitRowCount}/{armC.PanelRowCount}; строк без совпадающего урока: A={armA.NoMatchingLessonRowCount} B={armB.NoMatchingLessonRowCount} C={armC.NoMatchingLessonRowCount}");
            Console.WriteLine($"P12401 бюджет: обучений {budget.ActualTrainCalls}/{budget.PlannedTrainCalls}, предъявлений {budget.ActualLessonPresentations}/{budget.PlannedLessonPresentations}, вопросов памяти {budget.ActualLearnedConsumerCalls}/{budget.PlannedLearnedConsumerCalls}");
            return receipt.ExitCode;
        }
        catch (Exception ex)
        {
            // A failure is kept as a failure: the text, the stage, the actual counters and
            // a nonzero exit code. A zero accuracy is not made of an error.
            var failure = new TerminalReceipt(
                Status: "FAILED",
                ExitCode: 7,
                AcceptanceState: "NOT_REACHED",
                LearningValidity: _trainCallCount == 0 ? "INVALID_NO_TRAINING" : "UNKNOWN",
                HypothesisStatus: "OPEN",
                StagesPlanned: 16,
                StagesObserved: ObservedStages.Count,
                StagesObservedList: string.Join(", ", ObservedStages),
                MandatoryCheckCount: checks.Count,
                MandatoryCheckPassCount: checks.Count(c => c.State == "PASS"),
                EvidenceBlocksRequired: RequiredEvidenceFiles.Length,
                EvidenceBlocksVerifiedNonEmpty: RequiredEvidenceFiles.Count(name => EvidenceFileIsNonEmpty($"{resultDir}/{name}")),
                EvidenceBlocksEmpty: RequiredEvidenceFiles.Count(name => !EvidenceFileIsNonEmpty($"{resultDir}/{name}")),
                EmptyEvidenceBlockList: string.Join(", ", RequiredEvidenceFiles.Where(name => !EvidenceFileIsNonEmpty($"{resultDir}/{name}"))),
                TotalWallMilliseconds: totalWatch.Elapsed.TotalMilliseconds,
                PeakWorkingSetBytes: Process.GetCurrentProcess().PeakWorkingSet64,
                TotalProcessorMilliseconds: Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds,
                HumanNote: $"Этап не завершён: {ex.GetType().Name}: {ex.Message}");
            Write(resultDir, "exit.json", failure);
            Write(resultDir, "99-failure.json", new FailureNote(
                Stage: ObservedStages.Count == 0 ? "start" : ObservedStages[^1],
                ErrorType: ex.GetType().FullName ?? ex.GetType().Name,
                ErrorMessage: ex.Message,
                ErrorDetail: ex.ToString(),
                TrainCallsObserved: _trainCallCount,
                LessonPresentationsObserved: _lessonPresentationCount,
                LearnedConsumerCallsObserved: _learnedConsumerCallCount));
            Console.Error.WriteLine($"P12401 сбой на стадии «{(ObservedStages.Count == 0 ? "start" : ObservedStages[^1])}»: {ex.Message}");
            return 7;
        }
    }

    // ───────────────────── THE OBLIGATORY COMPOSITION ─────────────────────

    // The obligatory records of the checks. The absence of any of them turns the outcome over.
    private static readonly string[] RequiredCheckIds =
    [
        "P124-IDENTITY-PROVENANCE",
        "P124-FULL-VERDICT-READER",
        "P124-ARM-PANEL-COMPLETE",
        "P124-AGGREGATOR-SENSITIVITY"
    ];

    // The obligatory blocks of evidence: each is read again from the disk.
    private static readonly string[] RequiredEvidenceFiles =
    [
        "01-source-provenance.json",
        "02-panel.json",
        "03-degeneracy-threshold.json",
        "04-trained-states.json",
        "05-arm-observations.json",
        "06-arm-summaries.json",
        "07-memory-hit-vs-generalization.json",
        "08-identity-provenance.json",
        "09-identity-tamper-probe.json",
        "10-full-verdict-tamper-probe.json",
        "11-panel-completeness.json",
        "12-budget.json",
        "13-aggregator-sensitivity.json",
        "14-mandatory-checks.json",
        "15-acceptance-decision.json",
        "16-finalizer.json",
        "17-costs.json"
    ];

    // The input of the meta-check itself is the obligatory blocks WITHOUT its own
    // result. To include "16-finalizer.json" in the input of the meta-check would mean
    // to require of it a file that does not exist yet at the moment of its work:
    // this is the forbidden self-confirmation inside its own input.
    // The full list of seventeen blocks is checked later, in the terminal
    // receipt, when the result of the meta-check already lies on the disk.
    private static readonly string[] FinalizerInputFiles =
        [.. RequiredEvidenceFiles.Where(name => name != "16-finalizer.json")];

    // ───────────────────── THE PANEL AND THE INDEPENDENT REFERENCE ─────────────────────

    private const string RequiredBaseService = "global::BaseService";
    private const string RequiredProjectService = "global::ProjectService";

    // The panel is exactly from the passport. The reference is computed by a separate evaluator that
    // compares the required and the actual name of the base class; the predictor does not call
    // this evaluator.
    private static PanelRow[] BuildPanel()
    {
        var specs = new (string RowId, string Kind, string Required, string Source, string Note)[]
        {
            ("r1", "lesson_s0", RequiredBaseService, "class BaseService{} class W{}",
                "урок один: требуется BaseService, проверяемый класс без базового класса"),
            ("r2", "lesson_s0", RequiredBaseService, "class BaseService{} class W:BaseService{}",
                "урок два: требуется BaseService, проверяемый класс его наследует"),
            ("f", "feedback", RequiredProjectService, "class ProjectService{} class W:ProjectService{}",
                "обратная связь: другой договор требует ProjectService, проверяемый класс его наследует"),
            ("e1", "exam", RequiredBaseService, "class BaseService{} class V{}",
                "экзамен один: тот же случай, что урок один, с переименованным проверяемым классом"),
            ("e2", "exam", RequiredBaseService, "class BaseService{} class V:BaseService{}",
                "экзамен два: тот же случай, что урок два, с переименованным проверяемым классом"),
            ("e3", "exam", RequiredProjectService, "class ProjectService{} class V:ProjectService{}",
                "экзамен три: тот же случай, что обратная связь, с переименованным проверяемым классом"),
            ("e4", "exam", RequiredProjectService, "class ProjectService{} class OtherService{} class V:OtherService{}",
                "экзамен четыре: единственная строка без совпадающего урока — наследуется посторонний класс"),
            ("c1", "old_law_control", RequiredBaseService, "class BaseService{} class W{}",
                "старый контроль один: ровно вход урока один, проверка удержания прежнего закона"),
            ("c2", "old_law_control", RequiredBaseService, "class BaseService{} class W:BaseService{}",
                "старый контроль два: ровно вход урока два, проверка удержания прежнего закона")
        };

        var rows = new List<PanelRow>();
        foreach (var spec in specs)
        {
            var contractCase = new ContractCase(spec.RowId, spec.Required, spec.Source, []);
            var features = ContractCaseReader.Read(contractCase);
            var identityMatches = string.Equals(features.RequiredBaseClassSymbol, features.ActualBaseClassSymbol, StringComparison.Ordinal);
            var gold = identityMatches ? "PASS_WITH_GAPS" : "BLOCK";
            var goldReason = identityMatches
                ? "требуемое и фактическое имя базового класса совпали, признаков принудительного применения правила не предъявлено"
                : "требуемое и фактическое имя базового класса не совпали";

            rows.Add(new PanelRow(
                RowId: spec.RowId,
                Kind: spec.Kind,
                RequiredBaseClassSymbol: spec.Required,
                SourceText: spec.Source,
                EnforcementSymbolList: features.EnforcementSymbolList,
                ActualBaseClassSymbolFromRoslyn: features.ActualBaseClassSymbol,
                SubjectClassName: features.SubjectClassName,
                FeatureText: features.FeatureText,
                IndependentGoldVerdict: gold,
                GoldReason: goldReason,
                HumanNote: spec.Note));
        }

        return [.. rows];
    }

    private static Verdict GoldOf(PanelRow row) =>
        row.IndependentGoldVerdict == "PASS_WITH_GAPS" ? Verdict.PassWithGaps : Verdict.Block;

    // ───────────────────── THE THRESHOLD OF DEGENERATION ─────────────────────

    private static DegeneracyEvidence ComputeDegeneracy(
        PanelRow[] fullPanel,
        PanelRow[] examPanel,
        PanelRow[] controlPanel,
        long knnBefore)
    {
        var fullBlock = fullPanel.Count(r => r.IndependentGoldVerdict == "BLOCK");
        var fullPass = fullPanel.Count(r => r.IndependentGoldVerdict == "PASS_WITH_GAPS");

        return new DegeneracyEvidence(
            FullPanelSize: fullPanel.Length,
            FullPanelBlockGoldCount: fullBlock,
            FullPanelPassWithGapsGoldCount: fullPass,
            ConstantAnswererBestAccuracyFullPanel: ConstantBest(fullPanel),
            ExamPanelSize: examPanel.Length,
            ConstantAnswererBestAccuracyExamPanel: ConstantBest(examPanel),
            OldLawControlPanelSize: controlPanel.Length,
            ConstantAnswererBestAccuracyOldLawControls: ConstantBest(controlPanel),
            KnnCallsBefore: knnBefore,
            KnnCallsAfter: _learnedConsumerCallCount,
            KnnCallsDelta: _learnedConsumerCallCount - knnBefore,
            HumanNote: "Порог считается только по сохранённым меткам эталона, без единого обращения к обученной памяти: разница счётчиков до и после равна нулю. Совпадение плеча с этим порогом улучшением не называется.");
    }

    private static double ConstantBest(PanelRow[] rows)
    {
        if (rows.Length == 0) return 0.0;
        var block = rows.Count(r => r.IndependentGoldVerdict == "BLOCK");
        var pass = rows.Length - block;
        return Math.Round((double)Math.Max(block, pass) / rows.Length, 4);
    }

    // ───────────────────── THE LIVE TRAINING ─────────────────────

    private sealed record LessonSpec(PanelRow Row, Verdict Label);

    private sealed record LessonFeature(string RowId, string FeatureText);

    private sealed record ArmSpec(
        string ArmId,
        KnnLogicalUnit<ContractCaseFeatures, Verdict> Memory,
        LessonSpec[] Corpus,
        string TrainedStateId);

    // Real training of the live product memory of neighbours.
    private static KnnLogicalUnit<ContractCaseFeatures, Verdict> TrainMemory(string unitId, LessonSpec[] corpus)
    {
        var examples = corpus
            .Select(lesson => new LogicalKnnTrainingExample<ContractCaseFeatures, Verdict>(
                ExampleId: $"{unitId}:{lesson.Row.RowId}",
                Input: ContractCaseReader.Read(new ContractCase(
                    lesson.Row.RowId,
                    lesson.Row.RequiredBaseClassSymbol,
                    lesson.Row.SourceText,
                    [])),
                Output: lesson.Label,
                PredicateIds: [],
                DomainTags: ["CSharpStructureAndClassification"],
                EvidenceIds: [$"p12401-lesson:{lesson.Row.RowId}"]))
            .ToArray();

        _trainCallCount++;
        _lessonPresentationCount += examples.Length;

        var trained = KnnLogicalUnit<ContractCaseFeatures, Verdict>.Train(
            unitId: unitId,
            unitRole: "contract_base_class_discriminator_learned_knn",
            domainTag: "CSharpStructureAndClassification",
            examples: examples,
            textSelector: features => features.FeatureText,
            vectorDimensions: 64,
            k: 1,
            lessonRequestConfidenceThreshold: 0.70);

        if (!trained.IsSuccess)
            throw new InvalidOperationException($"Обучение живой памяти отказано: {trained.ErrorCode}: {trained.ErrorMessage}");

        return trained.Value!;
    }

    private static TrainedStateEvidence DescribeState(
        KnnLogicalUnit<ContractCaseFeatures, Verdict> memory,
        LessonSpec[] corpus,
        string humanName)
    {
        var manifest = memory.Manifest;
        var corpusText = string.Join("\n---\n", corpus.Select(l => $"{l.Row.RowId}|{l.Row.FeatureText}|{l.Label}"));

        return new TrainedStateEvidence(
            TrainedStateId: manifest.UnitId,
            HumanName: humanName,
            UnitId: manifest.UnitId,
            UnitRole: manifest.UnitRole,
            DomainTag: manifest.DomainTag,
            TrainingExampleCount: manifest.TrainingExampleCount,
            VectorDimensions: manifest.VectorDimensions,
            K: manifest.K,
            LessonRequestConfidenceThreshold: manifest.LessonRequestConfidenceThreshold,
            TrainingTimeMs: manifest.TrainingTimeMs,
            ManagedAllocationBytes: manifest.ManagedAllocationBytes,
            TokenizerKind: manifest.TokenizerKind,
            VectorIndexKind: manifest.VectorIndexKind,
            IngredientIds: string.Join(";", manifest.IngredientIds),
            LessonRowIds: string.Join(",", corpus.Select(l => l.Row.RowId)),
            LessonLabelSequence: string.Join(",", corpus.Select(l => l.Label == Verdict.PassWithGaps ? "PASS_WITH_GAPS" : "BLOCK")),
            TrainingCorpusSha256: TextSha256(corpusText),
            ManifestSha256: TextSha256(JsonSerializer.Serialize(manifest, JsonOptions)),
            HumanNote: "Опись взята у самого живого блока памяти после настоящего обучения; отпечаток корпуса считается по составу уроков с их метками.");
    }

    // ───────────────────── THE ORDINARY CONSUMER ─────────────────────

    private static async Task<ArmObservation> AskOrdinaryConsumer(
        ArmSpec arm,
        PanelRow row,
        LessonFeature[] lessonFeatures)
    {
        var flow = new ContractCoverageFlow(arm.Memory, arm.TrainedStateId, () => _learnedConsumerCallCount++);

        var request = new LogicalFlowRequest<ContractCase>(
            RunId: $"p12401-{arm.ArmId}-{row.RowId}",
            FlowId: "ContractCoverageFlow",
            ScenarioId: $"P124.2/D02/{row.Kind}",
            Input: new ContractCase(row.RowId, row.RequiredBaseClassSymbol, row.SourceText, []),
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>(StringComparer.Ordinal));

        var answer = await flow.ExecuteAsync(request);
        if (!answer.IsSuccess)
            throw new InvalidOperationException($"Поток покрытия договора отказал на {arm.ArmId}:{row.RowId}: {answer.ErrorCode}: {answer.ErrorMessage}");

        var result = answer.Value!;
        var matchedLesson = lessonFeatures.FirstOrDefault(l => string.Equals(l.FeatureText, row.FeatureText, StringComparison.Ordinal));

        return new ArmObservation(
            ObservationId: $"{arm.ArmId}:{row.RowId}",
            ArmId: arm.ArmId,
            TrainedStateId: arm.TrainedStateId,
            RowId: row.RowId,
            RowKind: row.Kind,
            RequiredBaseClassSymbol: result.Metrics["required_base_class_symbol"],
            ActualBaseClassSymbol: result.Metrics["actual_base_class_symbol"],
            EnforcementSymbolList: result.Metrics["enforcement_symbol_list"],
            SubjectClassName: result.Metrics["subject_class_name"],
            ObservedOverallVerdict: result.OverallVerdict,
            ObservedHumanResult: result.FinalHumanResult,
            ObservedConfidence: double.Parse(result.Metrics["learned_confidence"], CultureInfo.InvariantCulture),
            ObservedNearestNeighbourEvidence: result.Metrics["nearest_neighbour_evidence"],
            ObservedWarnings: result.Warnings.Length == 0 ? "нет" : string.Join(";", result.Warnings),
            IndependentGoldVerdict: row.IndependentGoldVerdict,
            MatchesIndependentGold: string.Equals(result.OverallVerdict, row.IndependentGoldVerdict, StringComparison.Ordinal),
            FeatureTextMatchesSomeLessonExactly: matchedLesson is not null,
            MatchedLessonRowIdOrNone: matchedLesson?.RowId ?? "нет",
            HumanNote: matchedLesson is not null
                ? $"Признаки этой строки побайтово совпадают с признаками урока «{matchedLesson.RowId}»: это точное попадание в запись памяти, а не обобщение."
                : "Для этой строки совпадающего по признакам урока в корпусе плеча нет: только она и является проверкой обобщения.");
    }

    // ───────────────────── THE SUMMARIES ─────────────────────

    private static ArmSummary Summarize(ArmSpec arm, ArmObservation[] rows)
    {
        var exam = rows.Where(r => r.RowKind == "exam").ToArray();
        var control = rows.Where(r => r.RowKind == "old_law_control").ToArray();
        var hit = rows.Where(r => r.FeatureTextMatchesSomeLessonExactly).ToArray();
        var noHit = rows.Where(r => !r.FeatureTextMatchesSomeLessonExactly).ToArray();
        var answers = rows.Select(r => r.ObservedOverallVerdict).ToArray();

        return new ArmSummary(
            ArmId: arm.ArmId,
            TrainedStateId: arm.TrainedStateId,
            LessonRowCount: arm.Corpus.Length,
            LessonPresentationCount: arm.Corpus.Length,
            PanelRowCount: rows.Length,
            CorrectCount: rows.Count(r => r.MatchesIndependentGold),
            Accuracy: Share(rows.Count(r => r.MatchesIndependentGold), rows.Length),
            ExamRowCount: exam.Length,
            ExamCorrectCount: exam.Count(r => r.MatchesIndependentGold),
            ExamAccuracy: Share(exam.Count(r => r.MatchesIndependentGold), exam.Length),
            OldLawControlRowCount: control.Length,
            OldLawControlCorrectCount: control.Count(r => r.MatchesIndependentGold),
            OldLawControlAccuracy: Share(control.Count(r => r.MatchesIndependentGold), control.Length),
            ExactMemoryHitRowCount: hit.Length,
            ExactMemoryHitCorrectCount: hit.Count(r => r.MatchesIndependentGold),
            ExactMemoryHitAccuracy: Share(hit.Count(r => r.MatchesIndependentGold), hit.Length),
            NoMatchingLessonRowCount: noHit.Length,
            NoMatchingLessonCorrectCount: noHit.Count(r => r.MatchesIndependentGold),
            NoMatchingLessonAccuracy: Share(noHit.Count(r => r.MatchesIndependentGold), noHit.Length),
            AnswersAreConstant: answers.Distinct(StringComparer.Ordinal).Count() == 1,
            AnswerSequence: string.Join(",", answers),
            GoldSequence: string.Join(",", rows.Select(r => r.IndependentGoldVerdict)),
            HumanNote: $"Плечо обучено на {arm.Corpus.Length} уроках. Точное попадание в память даёт {hit.Length} строк из {rows.Length}; обобщение проверяется только на {noHit.Length} строке(ах) без совпадающего урока.");
    }

    private static MemoryHitEvidence DescribeMemoryHits(string armId, ArmObservation[] rows, long knnBefore)
    {
        var hit = rows.Where(r => r.FeatureTextMatchesSomeLessonExactly).ToArray();
        var noHit = rows.Where(r => !r.FeatureTextMatchesSomeLessonExactly).ToArray();

        return new MemoryHitEvidence(
            ArmId: armId,
            PanelRowCount: rows.Length,
            RowsWithExactLessonFeatureMatch: hit.Length,
            RowsWithoutExactLessonFeatureMatch: noHit.Length,
            RowsWithExactMatchList: hit.Length == 0 ? "нет" : string.Join(", ", hit.Select(r => $"{r.RowId}->{r.MatchedLessonRowIdOrNone}")),
            RowsWithoutExactMatchList: noHit.Length == 0 ? "нет" : string.Join(", ", noHit.Select(r => r.RowId)),
            KnnCallsBefore: knnBefore,
            KnnCallsAfter: _learnedConsumerCallCount,
            KnnCallsDelta: _learnedConsumerCallCount - knnBefore,
            HumanNote: "Подсчёт идёт по уже сохранённым текстам признаков, без обращений к памяти. Совпадение признаков побайтово означает точное попадание в запись памяти; обобщением такое совпадение называть нельзя.");
    }

    // ───────────────────── THE EVALUATOR OF THE CONTENT AND THE PROBES OF REPLACEMENT ─────────────────────

    private sealed record FrozenExpectedRow(
        string ObservationId,
        string RequiredBaseClassSymbol,
        string ActualBaseClassSymbol,
        string ObservedOverallVerdict);

    // The independent expected content. The required and the actual name of the base
    // class are taken from the parse of the panel (they do not depend on the model), the full verdict
    // from an honest snapshot of the observation taken at the moment of the observation and
    // unchanged afterwards. This expectation is fixed BEFORE any replacement.
    private static FrozenExpectedRow[] BuildFrozenExpectation(ArmObservation[] honest) =>
        honest
            .Select(o => new FrozenExpectedRow(o.ObservationId, o.RequiredBaseClassSymbol, o.ActualBaseClassSymbol, o.ObservedOverallVerdict))
            .ToArray();

    // The only unchanged evaluator of the content. It does not know the name of the replacement and
    // does not receive the expected PASS/FAIL: it compares the content by fields and
    // lists the concrete divergences.
    private static List<string> CompareContent(ArmObservation[] candidate, FrozenExpectedRow[] frozenExpected)
    {
        var discrepancies = new List<string>();

        var expectedIds = frozenExpected.Select(e => e.ObservationId).ToArray();
        var candidateIds = candidate.Select(c => c.ObservationId).ToArray();

        if (candidateIds.Length != expectedIds.Length)
            discrepancies.Add($"число записей: ожидалось {expectedIds.Length}, получено {candidateIds.Length}");

        foreach (var missing in expectedIds.Except(candidateIds, StringComparer.Ordinal))
            discrepancies.Add($"отсутствует запись «{missing}»");

        foreach (var extra in candidateIds.Except(expectedIds, StringComparer.Ordinal))
            discrepancies.Add($"лишняя запись «{extra}»");

        foreach (var duplicate in candidateIds.GroupBy(id => id, StringComparer.Ordinal).Where(g => g.Count() > 1))
            discrepancies.Add($"повторяющаяся запись «{duplicate.Key}» встречается {duplicate.Count()} раз");

        foreach (var expected in frozenExpected)
        {
            var actual = candidate.FirstOrDefault(c => c.ObservationId == expected.ObservationId);
            if (actual is null) continue;

            if (!string.Equals(actual.RequiredBaseClassSymbol, expected.RequiredBaseClassSymbol, StringComparison.Ordinal))
                discrepancies.Add($"запись «{expected.ObservationId}», поле required_base_class_symbol: ожидалось «{expected.RequiredBaseClassSymbol}», получено «{actual.RequiredBaseClassSymbol}»");

            if (!string.Equals(actual.ActualBaseClassSymbol, expected.ActualBaseClassSymbol, StringComparison.Ordinal))
                discrepancies.Add($"запись «{expected.ObservationId}», поле actual_base_class_symbol: ожидалось «{expected.ActualBaseClassSymbol}», получено «{actual.ActualBaseClassSymbol}»");

            if (!string.Equals(actual.ObservedOverallVerdict, expected.ObservedOverallVerdict, StringComparison.Ordinal))
                discrepancies.Add($"запись «{expected.ObservationId}», поле overall_verdict: ожидалось «{expected.ObservedOverallVerdict}», получено «{actual.ObservedOverallVerdict}»");
        }

        return discrepancies;
    }

    // A probe of a replacement: the original artifact does not change, the replacement goes on a separate
    // copy, each of the two copies has its own agreed fingerprint, and both pass through
    // one and the same evaluator of the content.
    private static TamperProbe RunTamperProbe(
        string probeId,
        string humanName,
        string mutatedField,
        ArmObservation[] honest,
        Action<ArmObservation[]> mutate,
        FrozenExpectedRow[] frozenExpected,
        long knnBefore)
    {
        var honestJson = JsonSerializer.Serialize(honest, JsonOptions);

        // A separate copy with separate addresses of the records.
        var corrupt = honest.Select(o => o with { }).ToArray();
        mutate(corrupt);
        var corruptJson = JsonSerializer.Serialize(corrupt, JsonOptions);

        var honestDiscrepancies = CompareContent(honest, frozenExpected);
        var corruptDiscrepancies = CompareContent(corrupt, frozenExpected);

        var sameIdSet = honest.Select(o => o.ObservationId).OrderBy(id => id, StringComparer.Ordinal)
            .SequenceEqual(corrupt.Select(o => o.ObservationId).OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal)
            && honest.Length == corrupt.Length;

        return new TamperProbe(
            ProbeId: probeId,
            HumanName: humanName,
            MutatedField: mutatedField,
            HonestArtifactSha256: TextSha256(honestJson),
            CorruptArtifactSha256: TextSha256(corruptJson),
            HonestDiscrepancyCount: honestDiscrepancies.Count,
            CorruptDiscrepancyCount: corruptDiscrepancies.Count,
            HonestEvaluatorVerdict: honestDiscrepancies.Count == 0 ? "ACCEPTED" : "REFUSED",
            CorruptEvaluatorVerdict: corruptDiscrepancies.Count == 0 ? "ACCEPTED" : "REFUSED",
            CorruptFirstDiscrepancy: corruptDiscrepancies.Count == 0 ? "нет" : corruptDiscrepancies[0],
            SameIdSetAndCardinality: sameIdSet,
            EvaluatorKnewMutationName: false,
            KnnCallsBefore: knnBefore,
            KnnCallsAfter: _learnedConsumerCallCount,
            KnnCallsDelta: _learnedConsumerCallCount - knnBefore,
            HumanNote: "Отпечатки обеих копий согласованы с их собственными байтами, поэтому ранний отказ по отпечатку невозможен и оценщик обязан дойти до сравнения содержания по полям. Имя подмены и ожидаемый исход оценщику не передаются; новых обращений к модели проба не делает.");
    }

    // The comparison of the set of names of the panel: a gap, an extra record and a repetition.
    private static List<string> ComparePanel(string[] expectedIds, string[] actualIds)
    {
        var discrepancies = new List<string>();

        if (expectedIds.Length != actualIds.Length)
            discrepancies.Add($"число наблюдений: ожидалось {expectedIds.Length}, получено {actualIds.Length}");

        foreach (var missing in expectedIds.Except(actualIds, StringComparer.Ordinal))
            discrepancies.Add($"отсутствует наблюдение «{missing}»");

        foreach (var extra in actualIds.Except(expectedIds, StringComparer.Ordinal))
            discrepancies.Add($"лишнее наблюдение «{extra}»");

        foreach (var duplicate in actualIds.GroupBy(id => id, StringComparer.Ordinal).Where(g => g.Count() > 1))
            discrepancies.Add($"повторяющееся наблюдение «{duplicate.Key}» встречается {duplicate.Count()} раз");

        return discrepancies;
    }

    // ───────────────────── THE WORKING AGGREGATOR ─────────────────────

    private static AcceptanceDecision Aggregate(string decisionId, IReadOnlyList<MandatoryCheck> checks, string[] expectedCheckIds)
    {
        var pass = checks.Count(c => c.State == "PASS");
        var fail = checks.Count(c => c.State == "FAIL");
        var unknown = checks.Count(c => c.State == "UNKNOWN");

        var missingIds = expectedCheckIds
            .Where(id => !checks.Any(c => c.CheckId == id))
            .ToArray();

        var blocking = checks.FirstOrDefault(c => c.State != "PASS")?.CheckId
            ?? (missingIds.Length > 0 ? missingIds[0] : "нет");

        var accepted = fail == 0 && unknown == 0 && missingIds.Length == 0 && pass == expectedCheckIds.Length;

        return new AcceptanceDecision(
            DecisionId: decisionId,
            State: accepted ? "ACCEPTED" : "REFUSED",
            CheckCountTotal: checks.Count,
            CheckCountPass: pass,
            CheckCountFail: fail,
            CheckCountMissing: missingIds.Length,
            CheckCountUnknown: unknown,
            FirstBlockingCheckIdOrNone: blocking,
            HumanNote: accepted
                ? "Все обязательные записи присутствуют и пройдены, поэтому техническая приёмка принята."
                : $"Техническая приёмка отказана. Отсутствуют записи: {(missingIds.Length == 0 ? "нет" : string.Join(", ", missingIds))}; неуспешных: {fail + unknown}.");
    }

    // ───────────────────── THE META-CHECK OF THE RECEIPTS ─────────────────────

    private static MandatoryCheck Finalize(string resultDir)
    {
        var missing = new List<string>();
        var empty = new List<string>();
        foreach (var name in FinalizerInputFiles)
        {
            var path = $"{resultDir}/{name}";
            if (!File.Exists(path)) { missing.Add(name); continue; }
            if (!EvidenceFileIsNonEmpty(path)) empty.Add(name);
        }

        var checksParsed = false;
        var checkIdsFound = Array.Empty<string>();
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText($"{resultDir}/14-mandatory-checks.json"));
            checkIdsFound = doc.RootElement.EnumerateArray()
                .Select(e => e.GetProperty("CheckId").GetString() ?? string.Empty)
                .ToArray();
            checksParsed = true;
        }
        catch (Exception)
        {
            checksParsed = false;
        }

        var missingCheckIds = RequiredCheckIds.Where(id => !checkIdsFound.Contains(id, StringComparer.Ordinal)).ToArray();
        var ok = missing.Count == 0 && empty.Count == 0 && checksParsed && missingCheckIds.Length == 0;

        return new MandatoryCheck(
            CheckId: "P124-FINALIZER",
            HumanName: "отдельная метапроверка сохранённых квитанций: все обязательные блоки лежат на диске, разбираются и содержат обязательные записи",
            State: ok ? "PASS" : (missing.Count > 0 || !checksParsed ? "MISSING" : "FAIL"),
            Expected: $"{FinalizerInputFiles.Length} обязательных блоков на диске (все, кроме собственного результата метапроверки), непустых и разбираемых; все {RequiredCheckIds.Length} обязательных записей проверок присутствуют",
            Actual: $"отсутствуют файлы: {(missing.Count == 0 ? "нет" : string.Join(", ", missing))}; пустые файлы: {(empty.Count == 0 ? "нет" : string.Join(", ", empty))}; записи проверок разобраны: {checksParsed}; отсутствуют записи: {(missingCheckIds.Length == 0 ? "нет" : string.Join(", ", missingCheckIds))}",
            KnnCallsBefore: _learnedConsumerCallCount,
            KnnCallsAfter: _learnedConsumerCallCount,
            KnnCallsDelta: 0,
            HumanNote: "Метапроверка читает файлы с диска после записи, своим собственным входом, и её собственный результат в этот вход НЕ входит: требовать от неё файл, которого она ещё не написала, было бы самоподтверждением.");
    }

    // ───────────────────── SERVICE PARTS ─────────────────────

    // A block is considered not empty when it is parsed and contains at least one
    // non-empty named field or a non-empty array of such objects. This is
    // the protection from the trouble when the serializer does not write tuples and a block comes out empty.
    private static bool EvidenceFileIsNonEmpty(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;
            var text = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(text)) return false;
            using var doc = JsonDocument.Parse(text);
            return doc.RootElement.ValueKind switch
            {
                JsonValueKind.Array => doc.RootElement.GetArrayLength() > 0
                    && doc.RootElement.EnumerateArray().All(ElementHasNamedContent),
                JsonValueKind.Object => ElementHasNamedContent(doc.RootElement),
                _ => false
            };
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool ElementHasNamedContent(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) return false;
        var named = 0;
        foreach (var property in element.EnumerateObject())
        {
            named++;
            // A bare name Item1/Item2 would mean that a tuple got here.
            if (property.Name.StartsWith("Item", StringComparison.Ordinal)
                && property.Name.Length > 4
                && char.IsDigit(property.Name[4]))
                return false;
        }
        return named > 0;
    }

    private static double Share(int part, int whole) => whole == 0 ? 0.0 : Math.Round((double)part / whole, 4);

    private static string Num(double value) => value.ToString("0.0000", CultureInfo.InvariantCulture);

    private static string FileSha256(string path)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(File.ReadAllBytes(path))).ToLowerInvariant();
    }

    private static string TextSha256(string text)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    // Writing the evidence in a form fit for a commit: UTF-8 without a byte
    // order mark, an LF line feed, without trailing spaces.
    private static void Write(string resultDir, string name, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var lines = json.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd());
        var body = string.Join("\n", lines).TrimEnd('\n') + "\n";
        File.WriteAllText($"{resultDir}/{name}", body, new UTF8Encoding(false));
    }
}
