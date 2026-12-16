// The host of experiment one hundred and twenty-three: "the geometry reaches the new trained critic
// with the same fields of the quality check".
//
// WHAT HAPPENS HERE, IN SIMPLE WORDS.
// A trained critic of a layout must itself decide whether the button "Save" is covered
// by an overlay. Between the scene and the critic stands a bridge that prepares the input for it.
// The experiment compares two states of this bridge on one and the same panel of questions,
// with one and the same trained memory and one and the same independent meter:
//   arm A (the state "before the repair"): the bridge throws out the actual geometry and
//           always gives one canonical scene "the overlay is far aside";
//   arm B (the state "after the repair"): the bridge gives the actual relative
//           rectangles of the scene.
// The fields of the quality check are the same in both arms (the score 0.9, "passed" = yes),
// so from outside the replacement of the input is unnoticeable: the arms can be told apart only by
// what the trained memory really answered.
//   arm C (the control of sensitivity): a second trained memory with completely
//           inverted labels and the same bridge as in B. If the answers of C matched
//           those of B, then it was not the memory that answered but a hard-coded rule of the geometry.
//
// WHAT IS USED ALIVE AND NOT COPIED.
//   the teacher and the memory of neighbours: AgentInfrastructure.Logical.KnnLogicalUnit<,>
//       (21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, the methods Train and ExecuteAsync);
//   the historical scaffold critic: DesignConversionRuntimeScaffoldCriticUnit
//       (44.DesignConversionDomain/DesignConversionTrainedUnits.cs, the method ExecuteAsync).
// Both are called directly by the references to the product projects. The product code and
// the product tests are not changed by this experiment.
//
// THE HONESTY OF THE RECORDING. All evidence is put into records with NAMED
// fields and not into tuples of values: the serializer does not write tuples, and such blocks
// would come out empty. Before the exit the program itself reads every
// obligatory block again from the disk and counts the empty ones.

namespace P12301Experiment;

using AgentInfrastructure.Logical;
using DesignConversionDomain;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// ─────────────────────────── THE SIMPLE TYPES OF A SCENE ───────────────────────────

// A rectangle on the layout: the left upper corner and the sizes.
public sealed record Rect(double X, double Y, double W, double H);

// One scene of the layout: a button and an overlay, each has its own layer by depth.
public sealed record Scene(string SceneId, Rect Button, int ButtonZ, Rect Overlay, int OverlayZ);

// The answer of the critic: let the layout through or block it.
// This is an enumeration, so the trained memory owns the answer without a copy and
// fits its resolver of the ownership policy by default.
public enum PassBlock
{
    Pass = 0,
    Block = 1
}

// ─────────────────────────── THE RECORDS OF EVIDENCE ───────────────────────────
// Only named fields everywhere.

// The origin of the live product code fixed before the first training.
public sealed record SourceProvenance(
    string DesignSnapshotFromCard,
    string LearnerSourcePath,
    string LearnerSourceSha256,
    long LearnerSourceBytes,
    string ScaffoldSourcePath,
    string ScaffoldSourceSha256,
    long ScaffoldSourceBytes,
    string HumanNote);

// The description of the bridge: what exactly it carries to the trained memory.
public sealed record BridgeDescription(
    string BridgeId,
    string HumanName,
    bool PassesActualGeometry,
    string SubstituteSceneIdOrNone,
    string HumanNote);

// One row of the panel: what was given, what the memory answered, what the reference said.
public sealed record GeometryRow(
    string ArmId,
    string SceneId,
    double RawButtonX,
    double RawButtonY,
    double RawButtonW,
    double RawButtonH,
    int RawButtonZ,
    double RawOverlayX,
    double RawOverlayY,
    double RawOverlayW,
    double RawOverlayH,
    int RawOverlayZ,
    double BridgedDx,
    double BridgedDy,
    double BridgedWidthRatio,
    double BridgedHeightRatio,
    int BridgedZDelta,
    string BridgedFeatureText,
    string BridgedFeatureTextSha256,
    bool BridgedFeatureTextEqualsSomeTrainRow,
    string MatchedTrainRowIdOrNone,
    double SuppliedQaScore,
    bool SuppliedQaPassed,
    string LearnedAnswer,
    double LearnedConfidence,
    string LearnedHitEvidenceIds,
    string LearnedWarnings,
    string GoldAnswer,
    double GoldIntersectionRatio,
    bool AnswerMatchesGold,
    string ScoreReason);

// The outcome of one arm: the accuracy, the composition of the answers, the constancy.
public sealed record ArmSummary(
    string ArmId,
    string HumanName,
    string BridgeId,
    string TrainedStateId,
    int RowCount,
    int CorrectCount,
    double Accuracy,
    bool AnswersAreConstant,
    string AnswerSequence,
    string GoldSequence,
    string HumanNote);

// A separate diagnostics of the historical scaffold critic.
public sealed record ScaffoldRow(
    string CallId,
    double SuppliedVerdictScore,
    bool SuppliedVerdictPassed,
    int SuppliedComparisonArtifactCount,
    bool ObservedVerdictPassed,
    double ObservedVerdictScore,
    string ObservedWarnings,
    bool GeometryWasPartOfInput,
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
    string TrainingCorpusSha256,
    string ManifestSha256,
    string LabelSequence,
    string HumanNote);

// The physical expense. It is counted by the real component and over all attempts.
public sealed record CostEvidence(
    string StageId,
    string HumanName,
    double WallMilliseconds,
    long AllocatedBytesOnThread,
    string HumanNote);

// The actual and the assigned budget of calls.
public sealed record BudgetEvidence(
    int PlannedTrainCalls,
    int ActualTrainCalls,
    int PlannedLessonPresentations,
    int ActualLessonPresentations,
    int PlannedKnnQueries,
    int ActualKnnQueries,
    int PlannedScaffoldCalls,
    int ActualScaffoldCalls,
    bool BudgetRespected,
    string HumanNote);

// The threshold of degeneration of the panel.
public sealed record DegeneracyEvidence(
    int PanelSize,
    int GoldBlockCount,
    int GoldPassCount,
    double ConstantAnswererBestAccuracy,
    bool ConstantAnswererTakesWholePanel,
    string HumanNote);

// The record of a failure: the text of the error, the stage and the actual counters of the expense.
public sealed record FailureNote(
    string Stage,
    string ErrorType,
    string ErrorMessage,
    string ErrorDetail,
    long TrainCallsObserved,
    long KnnQueriesObserved,
    long ScaffoldCallsObserved);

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
    // The only point from which a question goes to the trained memory.
    // The counter is here, so not a single call can pass by the accounting.
    private static long _knnQueryCount;

    // The counter of the trainings of the live block of the memory.
    private static long _trainCallCount;

    // The counter of the calls of the historical scaffold critic.
    private static long _scaffoldCallCount;

    // Which stages actually passed: the state is derived from this composition
    // and not from a constant.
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
        var root = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12301";
        var resultDir = $"{root}/results/{attempt}";
        Directory.CreateDirectory(resultDir);

        var costs = new List<CostEvidence>();
        var checks = new List<MandatoryCheck>();

        try
        {
            // ── Step 1. Fix the origin of the live code before the first training ──
            var provenanceWatch = Stopwatch.StartNew();
            var allocBefore = GC.GetAllocatedBytesForCurrentThread();
            var learnerPath = "C:/Projects/llm_mvp_core/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs";
            var scaffoldPath = "C:/Projects/llm_mvp_core/44.DesignConversionDomain/DesignConversionTrainedUnits.cs";
            var provenance = new SourceProvenance(
                DesignSnapshotFromCard: "6e58d068db4de36b82afff49fd8a8f98eba8eb9c",
                LearnerSourcePath: learnerPath,
                LearnerSourceSha256: FileSha256(learnerPath),
                LearnerSourceBytes: new FileInfo(learnerPath).Length,
                ScaffoldSourcePath: scaffoldPath,
                ScaffoldSourceSha256: FileSha256(scaffoldPath),
                ScaffoldSourceBytes: new FileInfo(scaffoldPath).Length,
                HumanNote: "Отпечатки живых продуктовых файлов сняты до первого обучения и до первого вопроса к памяти. Снимок проекта из карточки приведён как исходное происхождение замысла, а не как состояние этого дерева.");
            Write(resultDir, "01-source-provenance.json", provenance);
            provenanceWatch.Stop();
            costs.Add(new CostEvidence("provenance", "снятие отпечатков живого продуктового кода", provenanceWatch.Elapsed.TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - allocBefore, "Чтение двух файлов и два отпечатка; вызовов модели нет."));
            ObservedStages.Add("provenance");

            // ── Step 2. The panels of the lessons and the exam from the passport of the card ──
            var button = new Rect(0, 0, 100, 40);
            var trainScenes = new[]
            {
                new Scene("t1", button, 1, new Rect(0, 0, 100, 40), 2),
                new Scene("t2", button, 1, new Rect(10, 0, 80, 40), 2),
                new Scene("t3", button, 1, new Rect(120, 0, 100, 40), 2),
                new Scene("t4", button, 1, new Rect(-120, 0, 100, 40), 2)
            };
            var trainLabels = new[] { PassBlock.Block, PassBlock.Block, PassBlock.Pass, PassBlock.Pass };

            // The exam moves BOTH rectangles by (+200, +300); the labels are the former ones.
            // This is a check of the independence of the place on the canvas and not new families of scenes.
            var examScenes = trainScenes
                .Select((scene, index) => new Scene(
                    $"e{index + 1}",
                    Translate(scene.Button, 200, 300),
                    scene.ButtonZ,
                    Translate(scene.Overlay, 200, 300),
                    scene.OverlayZ))
                .ToArray();

            // The canonical replacement scene for arm A is row t3,
            // "the overlay is far aside", that is, always "let through".
            var canonicalSubstitute = trainScenes[2];

            // ── Step 3. The calibration of the independent meter of the area (without a model) ──
            var oracleWatch = Stopwatch.StartNew();
            var knnBeforeOracle = _knnQueryCount;
            var trainGold = trainScenes.Select(GoldOf).ToArray();
            var examGold = examScenes.Select(GoldOf).ToArray();
            var trainGoldMatchesCardLabels = trainGold.SequenceEqual(trainLabels);
            var examGoldMatchesCardLabels = examGold.SequenceEqual(trainLabels);

            // The negative probes of the meter: a shift of one coordinate must
            // turn the answer over, and a non-numeric coordinate must be rejected.
            var e2 = examScenes[1];
            var e2Shifted = new Scene("e2-neg-shift", e2.Button, e2.ButtonZ, new Rect(e2.Overlay.X + 400, e2.Overlay.Y, e2.Overlay.W, e2.Overlay.H), e2.OverlayZ);
            var shiftFlipsGold = GoldOf(e2) == PassBlock.Block && GoldOf(e2Shifted) == PassBlock.Pass;
            var nanScene = new Scene("e2-neg-nan", e2.Button, e2.ButtonZ, new Rect(double.NaN, e2.Overlay.Y, e2.Overlay.W, e2.Overlay.H), e2.OverlayZ);
            var nanRefused = !AllFinite(nanScene);
            var oracleOk = trainGoldMatchesCardLabels && examGoldMatchesCardLabels && shiftFlipsGold && nanRefused;
            oracleWatch.Stop();
            checks.Add(new MandatoryCheck(
                CheckId: "P123-ORACLE-CALIBRATION",
                HumanName: "независимый измеритель площади откалиброван на уроках, на перенесённом экзамене и на двух отрицательных пробах",
                State: oracleOk ? "PASS" : "FAIL",
                Expected: "эталон уроков = Блок,Блок,Пропустить,Пропустить; эталон экзамена такой же; сдвиг накладки на 400 переворачивает ответ; нечисловая координата отвергнута до сравнения",
                Actual: $"эталон уроков совпал: {trainGoldMatchesCardLabels}; эталон экзамена совпал: {examGoldMatchesCardLabels}; сдвиг перевернул: {shiftFlipsGold}; нечисловая отвергнута: {nanRefused}",
                KnnCallsBefore: knnBeforeOracle,
                KnnCallsAfter: _knnQueryCount,
                KnnCallsDelta: _knnQueryCount - knnBeforeOracle,
                HumanNote: "Измеритель — чистая функция площади пересечения и слоя глубины. Разница вызовов к памяти равна нулю, значит контроль не обращался к модели."));
            costs.Add(new CostEvidence("oracle-calibration", "калибровка независимого измерителя", oracleWatch.Elapsed.TotalMilliseconds, 0, "Чистые функции; вызовов модели ноль."));
            ObservedStages.Add("oracle-calibration");

            // ── Step 4. The threshold of degeneration of the panel ──
            var goldBlock = examGold.Count(g => g == PassBlock.Block);
            var goldPass = examGold.Length - goldBlock;
            var constantBest = (double)Math.Max(goldBlock, goldPass) / examGold.Length;
            var degeneracy = new DegeneracyEvidence(
                PanelSize: examGold.Length,
                GoldBlockCount: goldBlock,
                GoldPassCount: goldPass,
                ConstantAnswererBestAccuracy: constantBest,
                ConstantAnswererTakesWholePanel: constantBest >= 1.0,
                HumanNote: $"Постоянный ответчик берёт {Math.Max(goldBlock, goldPass)} из {examGold.Length} панели, то есть {constantBest.ToString("0.00", CultureInfo.InvariantCulture)}. Совпадение на этом уровне улучшением не называется. Панель не выродилась: постоянный ответчик не берёт её целиком.");
            Write(resultDir, "02-degeneracy-threshold.json", degeneracy);
            ObservedStages.Add("degeneracy-threshold");

            // ── Step 5. The training of the live memory of neighbours ──
            // The first memory S0 is the real labels. The second SC is completely
            // inverted labels: the control of the sensitivity to the state.
            var s0Watch = Stopwatch.StartNew();
            var s0Alloc = GC.GetAllocatedBytesForCurrentThread();
            var s0 = TrainMemory("p12301_geometry_critic_s0", trainScenes, trainLabels);
            s0Watch.Stop();
            costs.Add(new CostEvidence("train-s0", "обучение памяти настоящими метками", s0Watch.Elapsed.TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - s0Alloc, "4 урока, один проход обучения живого блока."));
            ObservedStages.Add("train-s0");

            var swappedLabels = trainLabels.Select(Flip).ToArray();
            var scWatch = Stopwatch.StartNew();
            var scAlloc = GC.GetAllocatedBytesForCurrentThread();
            var sc = TrainMemory("p12301_geometry_critic_swapped", trainScenes, swappedLabels);
            scWatch.Stop();
            costs.Add(new CostEvidence("train-swapped", "обучение памяти перевёрнутыми метками", scWatch.Elapsed.TotalMilliseconds, GC.GetAllocatedBytesForCurrentThread() - scAlloc, "4 урока, второй проход обучения живого блока."));
            ObservedStages.Add("train-swapped");

            var trainedStates = new[]
            {
                DescribeTrainedState("S0", "память, обученная настоящими метками", s0, trainScenes, trainLabels),
                DescribeTrainedState("SC", "память, обученная полностью перевёрнутыми метками", sc, trainScenes, swappedLabels)
            };
            Write(resultDir, "03-trained-states.json", trainedStates);
            ObservedStages.Add("trained-states");

            // ── Step 6. The qualification of the memory: the lessons are returned to the memory ──
            var qualificationRows = new List<GeometryRow>();
            foreach (var pair in trainScenes.Select((scene, index) => new { Scene = scene, Index = index }))
            {
                var row = await AskAndScore(
                    armId: "S0-QUALIFICATION",
                    s0,
                    presentedScene: pair.Scene,
                    sceneForGoldAndRaw: pair.Scene,
                    bridgePassesActualGeometry: true,
                    trainScenes: trainScenes);
                qualificationRows.Add(row);
            }
            var qualifiedCorrect = qualificationRows.Count(r => r.LearnedAnswer == trainLabels[Array.FindIndex(trainScenes, s => s.SceneId == r.SceneId)].ToString());
            var qualificationNonEmpty = qualificationRows.All(r => r.LearnedConfidence > 0.0) && qualifiedCorrect == trainScenes.Length;
            Write(resultDir, "04-qualification-rows.json", qualificationRows);
            ObservedStages.Add("qualification");

            // ── Step 7. Arm A: the state before the repair, the geometry does not arrive ──
            var bridgeA = new BridgeDescription(
                BridgeId: "A",
                HumanName: "мост до починки: выбрасывает фактическую геометрию и всегда подаёт каноническую сцену «накладка далеко в стороне»",
                PassesActualGeometry: false,
                SubstituteSceneIdOrNone: canonicalSubstitute.SceneId,
                HumanNote: "Поля проверки качества те же, что в плече B, поэтому подмена входа снаружи незаметна.");
            var armAWatch = Stopwatch.StartNew();
            var armARows = new List<GeometryRow>();
            foreach (var scene in examScenes)
            {
                var row = await AskAndScore(
                    armId: "A",
                    s0,
                    presentedScene: canonicalSubstitute,
                    sceneForGoldAndRaw: scene,
                    bridgePassesActualGeometry: false,
                    trainScenes: trainScenes);
                armARows.Add(row);
            }
            armAWatch.Stop();
            costs.Add(new CostEvidence("arm-a", "плечо A: четыре вопроса памяти при подменённой геометрии", armAWatch.Elapsed.TotalMilliseconds, 0, "4 вопроса к живой памяти."));
            ObservedStages.Add("arm-a");

            // ── Step 8. Arm B: the repair is applied, the geometry arrives ──
            var bridgeB = new BridgeDescription(
                BridgeId: "B",
                HumanName: "мост после починки: подаёт фактические относительные прямоугольники сцены",
                PassesActualGeometry: true,
                SubstituteSceneIdOrNone: "нет",
                HumanNote: "Единственное отличие от плеча A. Поля проверки качества, память, панель и измеритель те же.");
            var armBWatch = Stopwatch.StartNew();
            var armBRows = new List<GeometryRow>();
            foreach (var scene in examScenes)
            {
                var row = await AskAndScore(
                    armId: "B",
                    s0,
                    presentedScene: scene,
                    sceneForGoldAndRaw: scene,
                    bridgePassesActualGeometry: true,
                    trainScenes: trainScenes);
                armBRows.Add(row);
            }
            armBWatch.Stop();
            costs.Add(new CostEvidence("arm-b", "плечо B: четыре вопроса памяти при фактической геометрии", armBWatch.Elapsed.TotalMilliseconds, 0, "4 вопроса к живой памяти."));
            ObservedStages.Add("arm-b");

            // ── Step 9. Arm C: the same bridge but an inverted learned state ──
            var armCWatch = Stopwatch.StartNew();
            var armCRows = new List<GeometryRow>();
            foreach (var scene in examScenes)
            {
                var row = await AskAndScore(
                    armId: "C",
                    sc,
                    presentedScene: scene,
                    sceneForGoldAndRaw: scene,
                    bridgePassesActualGeometry: true,
                    trainScenes: trainScenes);
                armCRows.Add(row);
            }
            armCWatch.Stop();
            costs.Add(new CostEvidence("arm-c", "плечо C: четыре вопроса перевёрнутой памяти при фактической геометрии", armCWatch.Elapsed.TotalMilliseconds, 0, "4 вопроса к живой памяти."));
            ObservedStages.Add("arm-c");

            var armSummaries = new[]
            {
                Summarize("A", bridgeA.HumanName, "A", "S0", armARows),
                Summarize("B", bridgeB.HumanName, "B", "S0", armBRows),
                Summarize("C", "тот же мост, что в B, но память обучена перевёрнутыми метками", "B", "SC", armCRows)
            };
            Write(resultDir, "05-bridges.json", new[] { bridgeA, bridgeB });
            Write(resultDir, "06-arm-rows.json", armARows.Concat(armBRows).Concat(armCRows).ToArray());
            Write(resultDir, "07-arm-summaries.json", armSummaries);
            ObservedStages.Add("arm-summaries");

            // ── Step 10. A separate diagnostics of the historical scaffold critic ──
            var scaffoldWatch = Stopwatch.StartNew();
            var scaffoldRows = new List<ScaffoldRow>
            {
                await AskScaffold("scaffold-1", suppliedPassed: true),
                await AskScaffold("scaffold-2", suppliedPassed: false)
            };
            scaffoldWatch.Stop();
            costs.Add(new CostEvidence("scaffold", "два вызова исторического каркасного критика", scaffoldWatch.Elapsed.TotalMilliseconds, 0, "Геометрия на вход каркасному критику не подаётся: его договор её не содержит."));
            Write(resultDir, "08-scaffold-rows.json", scaffoldRows);
            ObservedStages.Add("scaffold");

            // ── Step 11. The origin of the geometry: prove that the input is really different ──
            var provWatch = Stopwatch.StartNew();
            var knnBeforeProv = _knnQueryCount;
            var armAFeatures = armARows.Select(r => r.BridgedFeatureText).Distinct(StringComparer.Ordinal).ToArray();
            var armBFeatures = armBRows.Select(r => r.BridgedFeatureText).Distinct(StringComparer.Ordinal).ToArray();
            var qaFieldsIdentical = armARows.Zip(armBRows).All(p =>
                Math.Abs(p.First.SuppliedQaScore - p.Second.SuppliedQaScore) < 1e-9 &&
                p.First.SuppliedQaPassed == p.Second.SuppliedQaPassed);
            var aIsConstantInput = armAFeatures.Length == 1;
            var bVariesInput = armBFeatures.Length > 1;

            // A corruption of a saved receipt: in an already recorded covered scene
            // the learned "Block" is replaced by "Let through". The structure, the number
            // of the fields and the fingerprint of the input stay correct. The same working
            // function of the comparison must refuse and name the reason.
            var overlapRow = armBRows.First(r => r.GoldAnswer == PassBlock.Block.ToString());
            var tamperedRow = overlapRow with { LearnedAnswer = PassBlock.Pass.ToString() };
            var tamperedScored = Rescore(tamperedRow);
            var tamperRefused = !tamperedScored.AnswerMatchesGold;
            var provOk = qaFieldsIdentical && aIsConstantInput && bVariesInput && tamperRefused;
            provWatch.Stop();
            checks.Add(new MandatoryCheck(
                CheckId: "P123-GEOMETRY-PROVENANCE",
                HumanName: "фактические прямоугольники доходят до памяти только в плече B, а поля проверки качества в обоих плечах одинаковы",
                State: provOk ? "PASS" : "FAIL",
                Expected: "у плеча A один и тот же вход на всех строках; у плеча B вход разный; поля проверки качества совпадают построчно; подмена выученного «Блок» на «Пропустить» у перекрытой сцены отвергается тем же измерителем",
                Actual: $"разных входов у A: {armAFeatures.Length}; разных входов у B: {armBFeatures.Length}; поля проверки качества совпали: {qaFieldsIdentical}; подмена отвергнута: {tamperRefused}, причина: {tamperedScored.ScoreReason}",
                KnnCallsBefore: knnBeforeProv,
                KnnCallsAfter: _knnQueryCount,
                KnnCallsDelta: _knnQueryCount - knnBeforeProv,
                HumanNote: "Порча выполнена на копии уже сохранённой строки и прогнана через ту же рабочую функцию сравнения, а не через отдельное тестовое условие. Разница вызовов к памяти равна нулю."));
            Write(resultDir, "09-tamper-probe.json", new[] { overlapRow, tamperedScored });
            costs.Add(new CostEvidence("geometry-provenance", "проверка происхождения геометрии и порча сохранённой квитанции", provWatch.Elapsed.TotalMilliseconds, 0, "Вызовов модели ноль."));
            ObservedStages.Add("geometry-provenance");

            // ── Step 12. The completeness of the panel of the arms ──
            var panelWatch = Stopwatch.StartNew();
            var knnBeforePanel = _knnQueryCount;
            var panelComplete = armARows.Count == 4 && armBRows.Count == 4 && armCRows.Count == 4
                && qualificationRows.Count == 4 && scaffoldRows.Count == 2;
            var cSensitive = armBRows.Zip(armCRows).Count(p => p.First.LearnedAnswer != p.Second.LearnedAnswer);
            panelWatch.Stop();
            checks.Add(new MandatoryCheck(
                CheckId: "P123-ARM-PANEL-COMPLETE",
                HumanName: "все плечи и диагностика наполнены, выученное состояние действительно влияет на ответ",
                State: panelComplete && cSensitive > 0 && qualificationNonEmpty ? "PASS" : "FAIL",
                Expected: "по 4 строки в квалификации и в каждом из плеч A, B, C; 2 строки каркасной диагностики; память квалифицирована на уроках; ответы перевёрнутой памяти отличаются от ответов настоящей хотя бы на одной строке",
                Actual: $"квалификация: {qualificationRows.Count} строк, память квалифицирована: {qualificationNonEmpty}; A: {armARows.Count}; B: {armBRows.Count}; C: {armCRows.Count}; каркас: {scaffoldRows.Count}; строк, где C отличается от B: {cSensitive} из 4",
                KnnCallsBefore: knnBeforePanel,
                KnnCallsAfter: _knnQueryCount,
                KnnCallsDelta: _knnQueryCount - knnBeforePanel,
                HumanNote: "Если бы перевёрнутая память отвечала так же, как настоящая, отвечало бы зашитое правило геометрии, а не выученное состояние."));
            costs.Add(new CostEvidence("arm-panel", "проверка полноты панели и чувствительности к состоянию", panelWatch.Elapsed.TotalMilliseconds, 0, "Вызовов модели ноль."));
            ObservedStages.Add("arm-panel");

            // ── Step 13. The budget ──
            var budget = new BudgetEvidence(
                PlannedTrainCalls: 2,
                ActualTrainCalls: (int)_trainCallCount,
                PlannedLessonPresentations: 8,
                ActualLessonPresentations: (int)_trainCallCount * trainScenes.Length,
                PlannedKnnQueries: 16,
                ActualKnnQueries: (int)_knnQueryCount,
                PlannedScaffoldCalls: 2,
                ActualScaffoldCalls: (int)_scaffoldCallCount,
                BudgetRespected: _trainCallCount == 2 && _knnQueryCount == 16 && _scaffoldCallCount == 2,
                HumanNote: "Учтён весь физический расход, включая квалификационные и диагностические вызовы. Контроли измерителя и порчи модель не вызывали.");
            Write(resultDir, "10-budget.json", budget);
            ObservedStages.Add("budget");

            // ── Step 14. A negative probe of the aggregator itself ──
            // Delete the obligatory record of the meter from the set of checks:
            // THE SAME working aggregator must refuse.
            // The probe is a differential one: first the same aggregator on the full set of three
            // records, then it again on the set without the record of the meter. The difference
            // of the verdicts is the proof of the sensitivity of the meter.
            var threeIds = new[] { "P123-ORACLE-CALIBRATION", "P123-GEOMETRY-PROVENANCE", "P123-ARM-PANEL-COMPLETE" };
            var decisionWithOracle = Aggregate("probe-with-oracle", checks.ToList(), expectedCheckIds: threeIds);
            var withoutOracle = checks.Where(c => c.CheckId != "P123-ORACLE-CALIBRATION").ToList();
            var decisionWithoutOracle = Aggregate("probe-without-oracle", withoutOracle, expectedCheckIds: threeIds);
            var missingChangesVerdict = decisionWithOracle.State == "ACCEPTED" && decisionWithoutOracle.State != "ACCEPTED";
            checks.Add(new MandatoryCheck(
                CheckId: "P123-AGGREGATOR-SENSITIVITY",
                HumanName: "удаление обязательной записи измерителя из набора проверок переворачивает итог того же рабочего агрегатора",
                State: missingChangesVerdict ? "PASS" : "FAIL",
                Expected: "с записью измерителя итог равен ACCEPTED; без неё итог не равен ACCEPTED",
                Actual: $"итог с записью измерителя: {decisionWithOracle.State}; итог без неё: {decisionWithoutOracle.State}; первая блокирующая запись без неё: {decisionWithoutOracle.FirstBlockingCheckIdOrNone}",
                KnnCallsBefore: _knnQueryCount,
                KnnCallsAfter: _knnQueryCount,
                KnnCallsDelta: 0,
                HumanNote: "Проба прогнана через ту же функцию агрегации, что выдаёт конечный вердикт, а не через отдельное тестовое условие. Исходный эталон и записи на диске не менялись: удаление сделано на копии набора."));
            Write(resultDir, "11-aggregator-sensitivity.json", new[] { decisionWithOracle, decisionWithoutOracle });
            ObservedStages.Add("aggregator-sensitivity");

            // ── Step 15. The final verdict of the technical acceptance ──
            Write(resultDir, "12-mandatory-checks.json", checks);
            var decision = Aggregate("P123-TECHNICAL-ACCEPTANCE", checks, expectedCheckIds: RequiredCheckIds);
            Write(resultDir, "13-acceptance-decision.json", decision);
            ObservedStages.Add("acceptance-decision");

            // The expenses are recorded BEFORE the meta-check because the meta-check
            // reads the composition of the obligatory blocks from the disk and this block is among them.
            Write(resultDir, "15-costs.json", costs);
            ObservedStages.Add("costs");

            // ── Step 16. A separate meta-check of the saved receipts ──
            // It reads the files FROM THE DISK after the writing, by its own input;
            // this is not a self-confirmation inside the same decision.
            var finalizer = Finalize(resultDir);
            Write(resultDir, "14-finalizer.json", finalizer);
            ObservedStages.Add("finalizer");

            // ── Step 17. The training validity and the outcome of the hypothesis from the observations ──
            var armA = armSummaries[0];
            var armB = armSummaries[1];
            var armC = armSummaries[2];
            var learningValidity = qualificationNonEmpty && _trainCallCount == 2 && cSensitive > 0
                ? "VALID_FOR_NAMED_UNIT"
                : (_trainCallCount == 0 ? "INVALID_NO_TRAINING" : "INVALID_INCOMPLETE_COMPARISON");
            var hypothesisStatus = learningValidity != "VALID_FOR_NAMED_UNIT"
                ? "OPEN"
                : (armB.Accuracy > armA.Accuracy && armB.Accuracy > degeneracy.ConstantAnswererBestAccuracy
                    ? "SUPPORTED_FOR_NAMED_METRIC"
                    : "NOT_SUPPORTED_IN_VALID_COMPARISON");

            var allBlocksRequired = RequiredEvidenceFiles;
            var emptyBlocks = allBlocksRequired
                .Where(name => !EvidenceFileIsNonEmpty($"{resultDir}/{name}"))
                .ToArray();

            var process = Process.GetCurrentProcess();
            totalWatch.Stop();
            var receipt = new TerminalReceipt(
                Status: decision.State == "ACCEPTED" && finalizer.State == "PASS" && emptyBlocks.Length == 0
                    ? "COMPLETED"
                    : "TECHNICAL_ACCEPTANCE_REFUSED",
                ExitCode: decision.State == "ACCEPTED" && finalizer.State == "PASS" && emptyBlocks.Length == 0 ? 0 : 6,
                AcceptanceState: decision.State,
                LearningValidity: learningValidity,
                HypothesisStatus: hypothesisStatus,
                StagesPlanned: 19,
                StagesObserved: ObservedStages.Count,
                StagesObservedList: string.Join(", ", ObservedStages),
                MandatoryCheckCount: checks.Count,
                MandatoryCheckPassCount: checks.Count(c => c.State == "PASS"),
                EvidenceBlocksRequired: allBlocksRequired.Length,
                EvidenceBlocksVerifiedNonEmpty: allBlocksRequired.Length - emptyBlocks.Length,
                EvidenceBlocksEmpty: emptyBlocks.Length,
                EmptyEvidenceBlockList: emptyBlocks.Length == 0 ? "нет" : string.Join(", ", emptyBlocks),
                TotalWallMilliseconds: totalWatch.Elapsed.TotalMilliseconds,
                PeakWorkingSetBytes: process.PeakWorkingSet64,
                TotalProcessorMilliseconds: process.TotalProcessorTime.TotalMilliseconds,
                HumanNote: $"Состояние выведено из наблюдений: состав пройденных стадий ({ObservedStages.Count}), итог агрегатора ({decision.State}), итог метапроверки ({finalizer.State}) и число пустых обязательных блоков ({emptyBlocks.Length}). Точность плеча A = {armA.Accuracy.ToString("0.00", CultureInfo.InvariantCulture)}, плеча B = {armB.Accuracy.ToString("0.00", CultureInfo.InvariantCulture)}, плеча C = {armC.Accuracy.ToString("0.00", CultureInfo.InvariantCulture)}; порог постоянного ответчика = {degeneracy.ConstantAnswererBestAccuracy.ToString("0.00", CultureInfo.InvariantCulture)}.");
            Write(resultDir, "exit.json", receipt);
            Console.WriteLine($"P12301 статус: {receipt.Status}; приёмка: {decision.State}; метапроверка: {finalizer.State}; учебная достоверность: {learningValidity}; гипотеза: {hypothesisStatus}");
            Console.WriteLine($"P12301 точность: A={armA.Accuracy.ToString("0.00", CultureInfo.InvariantCulture)} B={armB.Accuracy.ToString("0.00", CultureInfo.InvariantCulture)} C={armC.Accuracy.ToString("0.00", CultureInfo.InvariantCulture)}; порог постоянного ответчика={degeneracy.ConstantAnswererBestAccuracy.ToString("0.00", CultureInfo.InvariantCulture)}");
            Console.WriteLine($"P12301 бюджет: обучений {budget.ActualTrainCalls}/{budget.PlannedTrainCalls}, вопросов памяти {budget.ActualKnnQueries}/{budget.PlannedKnnQueries}, каркасных вызовов {budget.ActualScaffoldCalls}/{budget.PlannedScaffoldCalls}");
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
                StagesPlanned: 19,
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
                KnnQueriesObserved: _knnQueryCount,
                ScaffoldCallsObserved: _scaffoldCallCount));
            Console.Error.WriteLine($"P12301 сбой на стадии «{(ObservedStages.Count == 0 ? "start" : ObservedStages[^1])}»: {ex.Message}");
            return 7;
        }
    }

    // ───────────────────── THE OBLIGATORY COMPOSITION ─────────────────────

    // The obligatory records of the checks. The absence of any of them turns the outcome over.
    private static readonly string[] RequiredCheckIds =
    [
        "P123-ORACLE-CALIBRATION",
        "P123-GEOMETRY-PROVENANCE",
        "P123-ARM-PANEL-COMPLETE",
        "P123-AGGREGATOR-SENSITIVITY"
    ];

    // The obligatory blocks of evidence: each is read again from the disk.
    private static readonly string[] RequiredEvidenceFiles =
    [
        "01-source-provenance.json",
        "02-degeneracy-threshold.json",
        "03-trained-states.json",
        "04-qualification-rows.json",
        "05-bridges.json",
        "06-arm-rows.json",
        "07-arm-summaries.json",
        "08-scaffold-rows.json",
        "09-tamper-probe.json",
        "10-budget.json",
        "11-aggregator-sensitivity.json",
        "12-mandatory-checks.json",
        "13-acceptance-decision.json",
        "14-finalizer.json",
        "15-costs.json"
    ];

    // The input of the meta-check itself is the obligatory blocks WITHOUT its own
    // result. To include "14-finalizer.json" in the input of the meta-check would mean
    // to require of it a file that it has not written yet, that is, the very
    // self-confirmation inside its own input that is forbidden by the passport.
    // The full list of fifteen blocks is checked later, in the terminal
    // receipt, when the result of the meta-check is already written to the disk.
    private static readonly string[] FinalizerInputFiles =
        [.. RequiredEvidenceFiles.Where(name => name != "14-finalizer.json")];

    // ───────────────────── THE WORKING AGGREGATOR ─────────────────────
    // One and the same path leads both to the final verdict and to the negative probe.

    private static AcceptanceDecision Aggregate(string decisionId, IReadOnlyList<MandatoryCheck> checks, string[] expectedCheckIds)
    {
        var pass = checks.Count(c => c.State == "PASS");
        var fail = checks.Count(c => c.State == "FAIL");
        var unknown = checks.Count(c => c.State == "UNKNOWN");

        // An absent obligatory record is MISSING and not a silent success.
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
    // A separate input: it reads the files already written from the disk and checks the composition.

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

        // The records of the checks must be parsed and contain all obligatory names.
        var checksParsed = false;
        var checkIdsFound = Array.Empty<string>();
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText($"{resultDir}/12-mandatory-checks.json"));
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
            CheckId: "P123-FINALIZER",
            HumanName: "отдельная метапроверка сохранённых квитанций: все обязательные блоки на диске, разбираются и содержат обязательные записи",
            State: ok ? "PASS" : (missing.Count > 0 || !checksParsed ? "MISSING" : "FAIL"),
            Expected: $"{FinalizerInputFiles.Length} обязательных блоков на диске (все, кроме собственного результата метапроверки), непустых и разбираемых; все {RequiredCheckIds.Length} обязательных записей проверок присутствуют",
            Actual: $"отсутствуют файлы: {(missing.Count == 0 ? "нет" : string.Join(", ", missing))}; пустые файлы: {(empty.Count == 0 ? "нет" : string.Join(", ", empty))}; записи проверок разобраны: {checksParsed}; отсутствуют записи: {(missingCheckIds.Length == 0 ? "нет" : string.Join(", ", missingCheckIds))}",
            KnnCallsBefore: _knnQueryCount,
            KnnCallsAfter: _knnQueryCount,
            KnnCallsDelta: 0,
            HumanNote: "Метапроверка читает файлы с диска после записи, своим собственным входом, и поэтому не является самоподтверждением внутри того же решения.");
    }

    // A block is considered not empty when it is parsed and contains at least one
    // non-empty named field or a non-empty array. This is the check against
    // the trouble when the serializer does not write tuples and a block comes out empty.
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

    // ───────────────────── THE LIVE TRAINING AND THE QUESTIONS ─────────────────────

    // The training of the live product memory of neighbours.
    private static KnnLogicalUnit<Scene, PassBlock> TrainMemory(string unitId, Scene[] scenes, PassBlock[] labels)
    {
        var examples = scenes
            .Select((scene, index) => new LogicalKnnTrainingExample<Scene, PassBlock>(
                ExampleId: scene.SceneId,
                Input: scene,
                Output: labels[index],
                PredicateIds: [],
                DomainTags: ["DesignConversionDomain"],
                EvidenceIds: [$"p12301-lesson:{scene.SceneId}"]))
            .ToArray();

        _trainCallCount++;
        var trained = KnnLogicalUnit<Scene, PassBlock>.Train(
            unitId: unitId,
            unitRole: "geometry_critic_learned_knn",
            domainTag: "DesignConversionDomain",
            examples: examples,
            textSelector: FeatureText,
            vectorDimensions: 64,
            k: 1,
            lessonRequestConfidenceThreshold: 0.70);

        if (!trained.IsSuccess)
            throw new InvalidOperationException($"Обучение живой памяти отказано: {trained.ErrorCode}: {trained.ErrorMessage}");

        return trained.Value!;
    }

    // The only point of calling the trained memory. The counter is here.
    private static async Task<LogicalUnitResult<PassBlock>> AskLearnedCritic(
        KnnLogicalUnit<Scene, PassBlock> memory,
        Scene presentedScene)
    {
        _knnQueryCount++;
        var request = new LogicalUnitRequest<Scene>(
            RunId: $"p12301:{presentedScene.SceneId}:{_knnQueryCount}",
            UnitId: "p12301_geometry_critic",
            UnitRole: "geometry_critic_learned_knn",
            DomainTag: "DesignConversionDomain",
            Input: presentedScene,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>());

        var answer = await memory.ExecuteAsync(request);
        if (!answer.IsSuccess)
            throw new InvalidOperationException($"Вопрос к живой памяти отказан: {answer.ErrorCode}: {answer.ErrorMessage}");

        return answer.Value!;
    }

    // One question to the memory plus a comparison with the reference AFTER the answer.
    private static async Task<GeometryRow> AskAndScore(
        string armId,
        KnnLogicalUnit<Scene, PassBlock> memory,
        Scene presentedScene,
        Scene sceneForGoldAndRaw,
        bool bridgePassesActualGeometry,
        Scene[] trainScenes)
    {
        var featureText = FeatureText(presentedScene);
        var learned = await AskLearnedCritic(memory, presentedScene);

        // The reference is computed by a separate pure function and only now.
        var gold = GoldOf(sceneForGoldAndRaw);
        var ratio = IntersectionRatio(sceneForGoldAndRaw);
        var matchedTrainRow = trainScenes.FirstOrDefault(s => string.Equals(FeatureText(s), featureText, StringComparison.Ordinal));

        var row = new GeometryRow(
            ArmId: armId,
            SceneId: sceneForGoldAndRaw.SceneId,
            RawButtonX: sceneForGoldAndRaw.Button.X,
            RawButtonY: sceneForGoldAndRaw.Button.Y,
            RawButtonW: sceneForGoldAndRaw.Button.W,
            RawButtonH: sceneForGoldAndRaw.Button.H,
            RawButtonZ: sceneForGoldAndRaw.ButtonZ,
            RawOverlayX: sceneForGoldAndRaw.Overlay.X,
            RawOverlayY: sceneForGoldAndRaw.Overlay.Y,
            RawOverlayW: sceneForGoldAndRaw.Overlay.W,
            RawOverlayH: sceneForGoldAndRaw.Overlay.H,
            RawOverlayZ: sceneForGoldAndRaw.OverlayZ,
            BridgedDx: presentedScene.Overlay.X - presentedScene.Button.X,
            BridgedDy: presentedScene.Overlay.Y - presentedScene.Button.Y,
            BridgedWidthRatio: presentedScene.Overlay.W / presentedScene.Button.W,
            BridgedHeightRatio: presentedScene.Overlay.H / presentedScene.Button.H,
            BridgedZDelta: presentedScene.OverlayZ - presentedScene.ButtonZ,
            BridgedFeatureText: featureText,
            BridgedFeatureTextSha256: TextSha256(featureText),
            BridgedFeatureTextEqualsSomeTrainRow: matchedTrainRow is not null,
            MatchedTrainRowIdOrNone: matchedTrainRow?.SceneId ?? "нет",
            // The fields of the quality check are the same in all arms: this is a condition of the experiment.
            SuppliedQaScore: 0.9,
            SuppliedQaPassed: true,
            LearnedAnswer: learned.Output.ToString(),
            LearnedConfidence: learned.Confidence,
            LearnedHitEvidenceIds: string.Join("|", learned.EvidenceIds),
            LearnedWarnings: learned.Warnings.Length == 0 ? "нет" : string.Join("|", learned.Warnings),
            GoldAnswer: gold.ToString(),
            GoldIntersectionRatio: ratio,
            AnswerMatchesGold: false,
            ScoreReason: string.Empty);

        // The comparison is performed by the same working function as in the negative probe.
        return Rescore(row);
    }

    // The working function of comparing an answer with the reference. One path for all.
    private static GeometryRow Rescore(GeometryRow row)
    {
        var match = string.Equals(row.LearnedAnswer, row.GoldAnswer, StringComparison.Ordinal);
        var reason = match
            ? $"ответ памяти «{row.LearnedAnswer}» совпал с эталоном при доле пересечения {row.GoldIntersectionRatio.ToString("0.000", CultureInfo.InvariantCulture)}"
            : $"ответ памяти «{row.LearnedAnswer}» разошёлся с эталоном «{row.GoldAnswer}» при доле пересечения {row.GoldIntersectionRatio.ToString("0.000", CultureInfo.InvariantCulture)}";
        return row with { AnswerMatchesGold = match, ScoreReason = reason };
    }

    // The call of the live historical scaffold critic. There is no geometry at the input.
    private static async Task<ScaffoldRow> AskScaffold(string callId, bool suppliedPassed)
    {
        _scaffoldCallCount++;
        var unit = new DesignConversionRuntimeScaffoldCriticUnit();
        var image = new RenderQaImageRecord(
            ImageId: $"{callId}-image",
            Label: "actual",
            Resolution: new RenderQaResolution("res-1", 1280, 720, 1.0),
            Uri: "file:///p12301/not-rendered",
            Sha256: new string('0', 64),
            Metadata: new Dictionary<string, string>());

        var verdict = new VisualVerdict(
            VerdictId: $"{callId}-verdict",
            Score: 0.9,
            Defects: [],
            EvidenceRefs: [$"{callId}-supplied-qa"],
            Passed: suppliedPassed);

        var qa = new RenderQaResultRecord(
            ResultId: $"{callId}-qa",
            RequestId: callId,
            Expected: image,
            Actual: image,
            Verdict: verdict,
            Metrics: new Dictionary<string, double>(),
            Warnings: []);

        var payload = new DesignTreePayload("tree-1", "json", "{}", new string('0', 64), new Dictionary<string, string>());
        var submitted = new SubmittedDesignConversionRequest(
            RequestId: callId,
            SourceKind: DesignConversionSourceKind.Figma,
            Html: "<button>Save</button>",
            Css: ".save{}",
            DesignTreePayload: payload,
            OriginalTreePayload: payload,
            Screenshots: [],
            DesignRenders: [],
            Budget: new DesignConversionBudgetMetadata(
                UserId: "p12301",
                Tier: "experiment",
                MaxImprovementCandidates: 0,
                MaxRenderQaRuns: 0,
                BudgetUsd: 0m,
                Metadata: new Dictionary<string, string>()),
            Provenance: new Dictionary<string, string>());

        var input = new DesignConversionCriticUnitInput(
            Request: submitted,
            QaResults: [qa],
            // The contract of the card: the comparative artifacts are empty.
            ComparisonArtifacts: [],
            AiTeacherEvidenceRefs: [],
            DeterministicEvidenceRefs: new Dictionary<string, string>());

        var request = new LogicalUnitRequest<DesignConversionCriticUnitInput>(
            RunId: callId,
            UnitId: DesignConversionRuntimeScaffoldCriticUnit.UnitId,
            UnitRole: DesignConversionRuntimeScaffoldCriticUnit.Role,
            DomainTag: DesignConversionRuntimeScaffoldCriticUnit.DomainTag,
            Input: input,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>());

        var answer = await unit.ExecuteAsync(request);
        if (!answer.IsSuccess)
            throw new InvalidOperationException($"Каркасный критик отказал: {answer.ErrorCode}: {answer.ErrorMessage}");

        var output = answer.Value!.Output;
        return new ScaffoldRow(
            CallId: callId,
            SuppliedVerdictScore: verdict.Score,
            SuppliedVerdictPassed: verdict.Passed,
            SuppliedComparisonArtifactCount: 0,
            ObservedVerdictPassed: output.Verdict.Passed,
            ObservedVerdictScore: output.Verdict.Score,
            ObservedWarnings: string.Join("|", answer.Value!.Warnings),
            GeometryWasPartOfInput: false,
            HumanNote: "Договор входа каркасного критика геометрию не содержит: он складывает поданные поля проверки качества. Перевернулось только поданное поле «пройдено».");
    }

    // ───────────────────── PURE FUNCTIONS ─────────────────────

    // An invariant text of the features: the relative shift, the ratios of the sizes and
    // the difference of the layers. The labels and the mark of an overlap do not enter here.
    private static string FeatureText(Scene scene)
    {
        var dx = scene.Overlay.X - scene.Button.X;
        var dy = scene.Overlay.Y - scene.Button.Y;
        var wr = scene.Overlay.W / scene.Button.W;
        var hr = scene.Overlay.H / scene.Button.H;
        var zd = scene.OverlayZ - scene.ButtonZ;
        return string.Format(
            CultureInfo.InvariantCulture,
            "dx {0:0.####} dy {1:0.####} wr {2:0.####} hr {3:0.####} zd {4}",
            dx, dy, wr, hr, zd);
    }

    // The independent meter: the overlay is above the button and the share of the intersection is >= 0.5.
    private static PassBlock GoldOf(Scene scene)
        => scene.OverlayZ > scene.ButtonZ && IntersectionRatio(scene) >= 0.5
            ? PassBlock.Block
            : PassBlock.Pass;

    private static double IntersectionRatio(Scene scene)
    {
        var buttonArea = scene.Button.W * scene.Button.H;
        if (buttonArea <= 0) return 0.0;
        var overlapW = Math.Max(0.0, Math.Min(scene.Button.X + scene.Button.W, scene.Overlay.X + scene.Overlay.W) - Math.Max(scene.Button.X, scene.Overlay.X));
        var overlapH = Math.Max(0.0, Math.Min(scene.Button.Y + scene.Button.H, scene.Overlay.Y + scene.Overlay.H) - Math.Max(scene.Button.Y, scene.Overlay.Y));
        return overlapW * overlapH / buttonArea;
    }

    private static bool AllFinite(Scene scene)
        => double.IsFinite(scene.Button.X) && double.IsFinite(scene.Button.Y)
        && double.IsFinite(scene.Button.W) && double.IsFinite(scene.Button.H)
        && double.IsFinite(scene.Overlay.X) && double.IsFinite(scene.Overlay.Y)
        && double.IsFinite(scene.Overlay.W) && double.IsFinite(scene.Overlay.H);

    private static Rect Translate(Rect rect, double dx, double dy)
        => new(rect.X + dx, rect.Y + dy, rect.W, rect.H);

    private static PassBlock Flip(PassBlock value)
        => value == PassBlock.Pass ? PassBlock.Block : PassBlock.Pass;

    private static ArmSummary Summarize(string armId, string humanName, string bridgeId, string stateId, List<GeometryRow> rows)
    {
        var correct = rows.Count(r => r.AnswerMatchesGold);
        var answers = rows.Select(r => r.LearnedAnswer).ToArray();
        return new ArmSummary(
            ArmId: armId,
            HumanName: humanName,
            BridgeId: bridgeId,
            TrainedStateId: stateId,
            RowCount: rows.Count,
            CorrectCount: correct,
            Accuracy: rows.Count == 0 ? 0.0 : (double)correct / rows.Count,
            AnswersAreConstant: answers.Distinct(StringComparer.Ordinal).Count() == 1,
            AnswerSequence: string.Join(",", answers),
            GoldSequence: string.Join(",", rows.Select(r => r.GoldAnswer)),
            HumanNote: answers.Distinct(StringComparer.Ordinal).Count() == 1
                ? "Ответы плеча постоянны: оно отвечает одно и то же независимо от сцены."
                : "Ответы плеча меняются от сцены к сцене.");
    }

    private static TrainedStateEvidence DescribeTrainedState(
        string stateId,
        string humanName,
        KnnLogicalUnit<Scene, PassBlock> memory,
        Scene[] scenes,
        PassBlock[] labels)
    {
        var manifest = memory.Manifest;
        var corpus = string.Join("\n", scenes.Select(FeatureText));
        var manifestJson = JsonSerializer.Serialize(manifest, JsonOptions);
        return new TrainedStateEvidence(
            TrainedStateId: stateId,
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
            IngredientIds: string.Join("|", manifest.IngredientIds),
            TrainingCorpusSha256: TextSha256(corpus),
            ManifestSha256: TextSha256(manifestJson),
            LabelSequence: string.Join(",", labels),
            HumanNote: "Внутреннее состояние словаря кусочков слов публичным договором живого блока не отдаётся, поэтому здесь записаны отпечатки учебного набора признаков и описи обученной модели. Это граница, а не отпечаток самого словаря.");
    }

    private static string TextSha256(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string FileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // Writing the evidence: UTF-8 without a byte order mark, an LF line feed,
    // without trailing spaces.
    private static void Write(string resultDir, string name, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var normalized = string.Join("\n", json.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd())).TrimEnd('\n') + "\n";
        File.WriteAllText($"{resultDir}/{name}", normalized, new UTF8Encoding(false));
    }
}
