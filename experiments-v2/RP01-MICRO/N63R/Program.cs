// The shell of experiment N63-AR-CAP. One process, one factor: the eviction from the common
// bounded replay memory. Arm A is the original common FIFO, arm B leaves
// one place to each domain. A real LoRA is trained through the native trainer.
//
// The order of the stages exactly by the card:
//   1. the common teacher CODE_Q: the panel on W0, then A01→A07 (2 updates), save
//      WA and the portable state of the optimizer, the panel on WA; this is the common A0=B0;
//   2. a separate teacher BUG from the same initial base: B01→B02 (2 updates);
//      after each successful group its two examples are added to BOTH copies of the buffer;
//   3. for A and B restore one WA and the moments, compare the identity automatically;
//   4. Sample([N01,N02]) once per arm and exactly one real training
//      step for each returned row: 2 for A, 3 for B; then the panel.
// In total 9 updates and 32 forward reading passes (16 EXAM + 16 TRAIN).
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using LoRA;
using N63R.Contracts;
using TransformerModel;
using TransformerModel.Config;
using TrainingLoop;
using TrainingLoop.Optimizers;

const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63R";

if (args.Length != 2 || args[0] != "--out")
    throw new ArgumentException("Usage: N63RRunner --out <fixed-root>");
var outDir = Path.GetFullPath(args[1]);
if (Directory.Exists(outDir))
    throw new IOException("EXISTS_OR_UNKNOWN: result root already present; it is preserved, no second attempt.");
Directory.CreateDirectory(outDir);

var readOptions = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
    NumberHandling = JsonNumberHandling.AllowReadingFromString
};
var fixturePath = HostRoot + "/fixtures/input.json";
var fixture = JsonSerializer.Deserialize<FixtureFile>(File.ReadAllText(fixturePath), readOptions)
    ?? throw new InvalidOperationException("Fixture did not parse.");

// ── The data ──────────────────────────────────────────────────────────────────
static Row ToRow(FixtureRow row) => new(
    row.Id,
    new TrainingExample(row.Prompt, row.Response, row.Domain, row.Weight, row.CapturedAt, row.SourceId));

var oldCohort = fixture.TrainOldCodeQ.Select(ToRow).ToArray();   // A01, A07
var bugCohort = fixture.TrainOtherBug.Select(ToRow).ToArray();   // B01, B02
var newRows = fixture.TrainNewCodeQ.Select(ToRow).ToArray();     // N01, N02
var examRows = fixture.Exam.Select(ToRow).ToArray();             // EO01, EO02, EN01, EN02
var diagTrainRows = oldCohort.Concat(newRows).ToArray();         // A01, A07, N01, N02

// The input contract: only CODE_Q and BUG, checked before the training.
foreach (var row in oldCohort.Concat(bugCohort).Concat(newRows).Concat(examRows))
{
    if (row.Example.Domain is not ("CODE_Q" or "BUG"))
        throw new InvalidOperationException($"Row {row.Id} has domain outside the CODE_Q/BUG contract.");
}

// ── The configuration ─────────────────────────────────────────────────────────
var modelConfig = new ModelConfig
{
    VocabSize = fixture.Model.VocabSize,
    ContextLen = fixture.Model.ContextLen,
    HiddenDim = fixture.Model.HiddenDim,
    NumLayers = fixture.Model.NumLayers,
    NumHeads = fixture.Model.NumHeads,
    NumKvHeads = fixture.Model.NumKvHeads,
    FfnHiddenDim = fixture.Model.FfnHiddenDim
};
var loraConfig = new LoraConfig
{
    Rank = fixture.Lora.Rank,
    Alpha = fixture.Lora.Alpha,
    Dropout = fixture.Lora.Dropout,
    TargetModules = fixture.Lora.TargetModules
};
var trainingConfig = new TrainingConfig
{
    BatchSize = fixture.Training.BatchSize,
    SeqLen = fixture.Training.SeqLen,
    WarmupSteps = fixture.Training.WarmupSteps,
    TotalSteps = fixture.Training.TotalSteps,
    MaxLr = fixture.Training.MaxLr,
    MinLr = fixture.Training.MinLr,
    GradAccumSteps = fixture.Training.GradAccumSteps,
    GradClipNorm = fixture.Training.GradClipNorm,
    WeightDecay = fixture.Training.WeightDecay
};

var learner = new NativeLearner(
    modelConfig, loraConfig, trainingConfig,
    fixture.Lora.Seed, fixture.Lora.StreamDomain,
    fixture.Optimizer.Beta1, fixture.Optimizer.Beta2,
    fixture.Optimizer.Eps, fixture.Optimizer.WeightDecay);

// The length check before the training: we truncate nothing.
var lengths = oldCohort.Concat(bugCohort).Concat(newRows).Concat(examRows)
    .ToDictionary(row => row.Id, row => learner.EncodeFull(row.Example).Count, StringComparer.Ordinal);

var process = Process.GetCurrentProcess();
var forwardCount = 0;

PanelResult Panel(string state, LlmModel model)
{
    var exam = examRows
        .Select(row => new RowReadout(row.Id, "EXAM", learner.Score(model, row.Example)))
        .ToArray();
    var train = diagTrainRows
        .Select(row => new RowReadout(row.Id, "TRAIN", learner.Score(model, row.Example)))
        .ToArray();
    forwardCount += exam.Length + train.Length;
    return new PanelResult(
        state,
        exam,
        train,
        exam.Average(r => r.Score.ResponseNllMean),
        train.Average(r => r.Score.ResponseNllMean),
        exam.Average(r => r.Score.ResponseGoldMeanRank),
        train.Average(r => r.Score.ResponseGoldMeanRank),
        exam.Sum(r => r.Score.ResponseTop1Correct),
        train.Sum(r => r.Score.ResponseTop1Correct),
        exam.Count(r => r.Score.TeacherForcedResponseExact),
        train.Count(r => r.Score.TeacherForcedResponseExact));
}

// ── Stage 0: one common base with adapters ────────────────────────────────────
const ulong BaseSeed = 20261020UL;
var w0Path = Path.Combine(outDir, "w0-base.bin");
var baseModel = learner.CreateBaseWithAdapters(BaseSeed);
baseModel.SaveCheckpoint(w0Path);
var hashW0 = NativeLearner.StateHash(baseModel);
var panelW0 = Panel("W0", baseModel);

// ── Stage 1: the common teacher CODE_Q, 2 updates ─────────────────────────────
var sharedModel = learner.RestoreFrom(w0Path, freshObjectSeed: 101UL);
if (NativeLearner.StateHash(sharedModel) != hashW0)
    throw new InvalidOperationException("Shared CODE_Q learner did not start from the saved base.");
var sharedTrainer = learner.CreateTrainer();
var sharedOptimizer = learner.CreateOptimizer();
var oldLosses = new List<StepReadout>();
foreach (var row in oldCohort)
{
    var ids = learner.EncodeFull(row.Example);
    oldLosses.Add(new StepReadout(row.Id, row.Example.Domain, ids.Count,
        NativeLearner.TrainOneStep(sharedTrainer, sharedModel, sharedOptimizer, ids)));
}

var waPath = Path.Combine(outDir, "wa-shared.bin");
sharedModel.SaveCheckpoint(waPath);
var waOptimizerPath = Path.Combine(outDir, "wa-shared-optimizer.bin");
var waPortable = sharedOptimizer.ExportPortableState(NativeLearner.Bindings(sharedModel));
File.WriteAllBytes(waOptimizerPath, waPortable.ToBytes());
var hashWa = NativeLearner.StateHash(sharedModel);
var waStep = waPortable.Step;
var panelWa = Panel("WA", sharedModel);

// The common bounded memory: two copies, one seed, a limit of two records.
var bufferA = new N63R.A.ReplayBuffer(fixture.Replay.Seed, fixture.Replay.MaxCapacity);
var bufferB = new N63R.B.ReplayBuffer(fixture.Replay.Seed, fixture.Replay.MaxCapacity);
foreach (var row in oldCohort)
{
    bufferA.Add(row.Example);
    bufferB.Add(row.Example);
}

var bufferAfterOld = new BufferSnapshot(
    bufferA.Count, Ids(bufferA.Snapshot()), bufferB.Count, Ids(bufferB.Snapshot()));

// ── Stage 2: a separate teacher BUG from the same initial base, 2 updates ─────
var bugModel = learner.RestoreFrom(w0Path, freshObjectSeed: 202UL);
if (NativeLearner.StateHash(bugModel) != hashW0)
    throw new InvalidOperationException("BUG learner did not start from the saved base.");
var bugTrainer = learner.CreateTrainer();
var bugOptimizer = learner.CreateOptimizer();
var bugLosses = new List<StepReadout>();
foreach (var row in bugCohort)
{
    var ids = learner.EncodeFull(row.Example);
    bugLosses.Add(new StepReadout(row.Id, row.Example.Domain, ids.Count,
        NativeLearner.TrainOneStep(bugTrainer, bugModel, bugOptimizer, ids)));
}

var hashBug = NativeLearner.StateHash(bugModel);
foreach (var row in bugCohort)
{
    bufferA.Add(row.Example);
    bufferB.Add(row.Example);
}

var bufferAfterBug = new BufferSnapshot(
    bufferA.Count, Ids(bufferA.Snapshot()), bufferB.Count, Ids(bufferB.Snapshot()));

// The gradients of BUG did not get into the teacher CODE_Q: the state WA did not change.
var codeQUntouchedByBug = NativeLearner.StateHash(sharedModel) == hashWa;

// ── Stage 3: restore one WA and the moments into both arms ────────────────────
var armAModel = learner.RestoreFrom(waPath, freshObjectSeed: 303UL);
var armBModel = learner.RestoreFrom(waPath, freshObjectSeed: 404UL);
var savedPortable = AdamWPortableState.FromBytes(File.ReadAllBytes(waOptimizerPath))
    ?? throw new InvalidOperationException("Saved optimizer state did not reopen.");
var armAOptimizer = learner.CreateOptimizer();
var armBOptimizer = learner.CreateOptimizer();
var armAImported = armAOptimizer.TryImportPortableState(NativeLearner.Bindings(armAModel), savedPortable);
var armBImported = armBOptimizer.TryImportPortableState(NativeLearner.Bindings(armBModel), savedPortable);
var armAStep = armAOptimizer.ExportPortableState(NativeLearner.Bindings(armAModel)).Step;
var armBStep = armBOptimizer.ExportPortableState(NativeLearner.Bindings(armBModel)).Step;
var identityGuard = new IdentityGuard(
    hashW0,
    hashWa,
    NativeLearner.StateHash(armAModel),
    NativeLearner.StateHash(armBModel),
    NativeLearner.StateHash(armAModel) == hashWa,
    NativeLearner.StateHash(armBModel) == hashWa,
    armAImported,
    armBImported,
    armAImported && armBImported,
    waStep,
    armAStep,
    armBStep,
    armAStep == waStep && armBStep == waStep,
    codeQUntouchedByBug,
    "Постоянная скорость обучения 0.001 исключает влияние собственного счётчика нового тренера");
if (!identityGuard.ArmARestoredExact || !identityGuard.ArmBRestoredExact ||
    !identityGuard.OptimizerImportedBoth || !identityGuard.OptimizerStepPreserved)
{
    throw new InvalidOperationException("Identity guard failed: arms did not start from one shared WA state.");
}

// ── Stage 4: one Sample per arm and one real step per row ─────────────────────
var newExamples = newRows.Select(row => row.Example).ToArray();
var sampledA = bufferA.Sample(newExamples);
var sampledB = bufferB.Sample(newExamples);

ArmResult RunArm(
    string arm, LlmModel model, AdamW optimizer, IReadOnlyList<TrainingExample> sampled)
{
    var trainer = learner.CreateTrainer();
    var sequences = sampled.Select(example => learner.EncodeFull(example)).ToArray();
    var ids = sampled.Select(IdOf).ToArray();

    var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
    var cpuBefore = process.TotalProcessorTime;
    var watch = Stopwatch.StartNew();
    var steps = new List<StepReadout>();
    for (var index = 0; index < sequences.Length; index++)
    {
        steps.Add(new StepReadout(ids[index], sampled[index].Domain, sequences[index].Count,
            NativeLearner.TrainOneStep(trainer, model, optimizer, sequences[index])));
    }

    watch.Stop();
    var cpuDelta = process.TotalProcessorTime - cpuBefore;
    var allocatedDelta = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;

    var finalPath = Path.Combine(outDir, $"{arm.ToLowerInvariant()}1-final.bin");
    model.SaveCheckpoint(finalPath);
    var optimizerPath = Path.Combine(outDir, $"{arm.ToLowerInvariant()}1-final-optimizer.bin");
    var portable = optimizer.ExportPortableState(NativeLearner.Bindings(model));
    File.WriteAllBytes(optimizerPath, portable.ToBytes());

    return new ArmResult(
        arm,
        ids,
        steps.ToArray(),
        steps.Count,
        sequences.Sum(sequence => sequence.Count),
        watch.Elapsed.TotalMilliseconds,
        cpuDelta.TotalMilliseconds,
        allocatedDelta,
        new FileInfo(finalPath).Length,
        new FileInfo(optimizerPath).Length,
        portable.Step,
        NativeLearner.StateHash(model));
}

var armA = RunArm("A", armAModel, armAOptimizer, sampledA);
var panelA1 = Panel("A1", armAModel);
var armB = RunArm("B", armBModel, armBOptimizer, sampledB);
var panelB1 = Panel("B1", armBModel);

// ── The final count and the honest limits ─────────────────────────────────────
var updates = oldLosses.Count + bugLosses.Count + armA.Updates + armB.Updates;
var anyCorrectExamBefore = panelW0.ExamResponseCorrectTokens + panelWa.ExamResponseCorrectTokens;
var anyCorrectExamAfter = panelA1.ExamResponseCorrectTokens + panelB1.ExamResponseCorrectTokens;
var anyCorrectTrainBefore = panelW0.TrainResponseCorrectTokens + panelWa.TrainResponseCorrectTokens;
var anyCorrectTrainAfter = panelA1.TrainResponseCorrectTokens + panelB1.TrainResponseCorrectTokens;

process.Refresh();
var peakWorkingSet = process.PeakWorkingSet64;
var managedHeap = GC.GetTotalMemory(forceFullCollection: false);

var writeOptions = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "n63-ar-cap.json"), JsonSerializer.Serialize(new
{
    experiment = "N63-AR-CAP",
    factor = "Только вытеснение в ReplayBuffer.Add: плечо A — исходный общий FIFO, плечо B оставляет по одному месту каждому домену",
    sourceOriginal = "16.AutonomousLearning/Training/ReplayBuffer.cs",
    copies = new[]
    {
        "35.ExperimentsV2/Experiments/Rp01Micro/N63R/ReplayBuffer.A.cs",
        "35.ExperimentsV2/Experiments/Rp01Micro/N63R/ReplayBuffer.B.cs"
    },
    learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
    reader = "TransformerModel.LlmModel.Forward(training:false) с NLL по токенам ответа",
    autonomousTrainerCalled = false,
    fixturePath,
    encodedLengths = lengths,
    maxFullTokenLength = learner.MaxFullTokenLength,
    configuration = new
    {
        model = modelConfig,
        lora = new { loraConfig.Rank, loraConfig.Alpha, loraConfig.Dropout, loraConfig.TargetModules, fixture.Lora.Seed, fixture.Lora.StreamDomain },
        training = trainingConfig,
        optimizer = fixture.Optimizer,
        replay = fixture.Replay,
        baseSeed = BaseSeed
    },
    buffers = new
    {
        afterCodeQCohort = bufferAfterOld,
        afterBugCohort = bufferAfterBug,
        expectedFromSource = new
        {
            a = new[] { "B01", "B02" },
            b = new[] { "A07", "B02" },
            note = "Ожидания выведены из исходного кода и приведены рядом с фактическими, а не вместо них"
        }
    },
    sampling = new
    {
        requested = newRows.Select(row => row.Id).ToArray(),
        actualA = armA.SampledIds,
        actualB = armB.SampledIds,
        expectedFromSource = new
        {
            a = new[] { "N01", "N02" },
            b = new[] { "N01", "N02", "A07" },
            formula = "Round(2*0.3/0.7)=1"
        }
    },
    identityGuard,
    updatesBudget = new
    {
        total = updates,
        sharedCodeQ = oldLosses.Count,
        separateBug = bugLosses.Count,
        armA = armA.Updates,
        armB = armB.Updates,
        declared = 9
    },
    scoringBudget = new
    {
        forwards = forwardCount,
        declared = 32,
        exam = 16,
        diagTrain = 16
    },
    losses = new
    {
        note = "Потеря возвращена тренером ДО его собственного обновления",
        sharedCodeQ = oldLosses,
        separateBug = bugLosses,
        armA = armA.Steps,
        armB = armB.Steps
    },
    panels = new { w0 = panelW0, wa = panelWa, a1 = panelA1, b1 = panelB1 },
    raw = new
    {
        learning_signal = new
        {
            note = "Точная панель TRAIN: A01/A07/N01/N02 на W0/WA/A1/B1, NLL, полный gold rank, per-token и teacher-forced exact",
            panelCostForwards = forwardCount,
            states = new[] { panelW0, panelWa, panelA1, panelB1 }
                .Select(panel => new
                {
                    panel.State,
                    trainResponseNllMean = panel.TrainResponseNllMean,
                    trainResponseGoldMeanRank = panel.TrainResponseGoldMeanRank,
                    trainResponseCorrectTokens = panel.TrainResponseCorrectTokens,
                    trainRowsTeacherForcedExact = panel.TrainRowsTeacherForcedExact,
                    rows = panel.Train
                })
        },
        exam_signal = new[] { panelW0, panelWa, panelA1, panelB1 }
            .Select(panel => new
            {
                panel.State,
                examResponseNllMean = panel.ExamResponseNllMean,
                examResponseGoldMeanRank = panel.ExamResponseGoldMeanRank,
                examResponseCorrectTokens = panel.ExamResponseCorrectTokens,
                examRowsTeacherForcedExact = panel.ExamRowsTeacherForcedExact,
                rows = panel.Exam
            })
    },
    resources = new
    {
        armA = new { armA.TrainWallMs, armA.TrainCpuMs, armA.TrainAllocatedBytes, armA.TrainedTokens, armA.StateBytes, armA.OptimizerBytes, armA.OptimizerStep, armA.FinalStateHash },
        armB = new { armB.TrainWallMs, armB.TrainCpuMs, armB.TrainAllocatedBytes, armB.TrainedTokens, armB.StateBytes, armB.OptimizerBytes, armB.OptimizerStep, armB.FinalStateHash },
        wholeProcessPeakWorkingSetBytes = peakWorkingSet,
        managedHeapBytes = managedHeap,
        axisHonesty = "Один процесс и фиксированный порядок A→B: время, процессорное время и пик памяти сохранены как наблюдения с неустановленной причинностью"
    },
    verdict = new
    {
        factorBehaviourMeasured = true,
        armAHolds = bufferAfterBug.ArmAIds,
        armBHolds = bufferAfterBug.ArmBIds,
        extraUpdatesCost = armB.Updates - armA.Updates,
        extraTokensCost = armB.TrainedTokens - armA.TrainedTokens,
        examCorrectResponseTokensBefore = anyCorrectExamBefore,
        examCorrectResponseTokensAfter = anyCorrectExamAfter,
        trainCorrectResponseTokensBefore = anyCorrectTrainBefore,
        trainCorrectResponseTokensAfter = anyCorrectTrainAfter,
        qualityVerdictValid = anyCorrectTrainBefore > 0 || anyCorrectTrainAfter > 0,
        qualityVerdictRule = "Правило Любы: если удачного обучения не было ни до, ни после, вердикт по качеству недействителен",
        bufferMembershipIsNotQuality = "Присутствие A07 в памяти B не выдаётся за качество модели"
    },
    limitations = new[]
    {
        "Малый условный сценарий публичного API; доказанный продуктовый lifetime не установлен",
        "AutonomousTrainer не вызывался, его порог MinExamples=5 не обойдён и не выполнен",
        "Контроль «равное число дополнительных новых уроков» не назначен, поэтому превосходство повтора не доказано",
        "Если W0→WA не улучшил старую потерю, результат — последующая адаптация, а не сохранение доказанно приобретённого навыка",
        "Близкие рекомбинации C#; обобщение корпусного масштаба не заявляется"
    }
}, writeOptions));

Console.WriteLine(
    $"N63R_OK updates={updates} forwards={forwardCount} " +
    $"A=[{string.Join(',', armA.SampledIds)}] B=[{string.Join(',', armB.SampledIds)}] " +
    $"bufA=[{string.Join(',', bufferAfterBug.ArmAIds)}] bufB=[{string.Join(',', bufferAfterBug.ArmBIds)}] " +
    $"examCorrect={anyCorrectExamBefore}->{anyCorrectExamAfter} trainCorrect={anyCorrectTrainBefore}->{anyCorrectTrainAfter}");

static string IdOf(TrainingExample example) =>
    example.SourceId is { } id && id.LastIndexOf(':') is var position && position >= 0
        ? id[(position + 1)..]
        : "unknown";

static string[] Ids(IReadOnlyList<TrainingExample> examples) =>
    examples.Select(IdOf).ToArray();

// ── The records ───────────────────────────────────────────────────────────────
internal sealed record Row(string Id, TrainingExample Example);

internal sealed record StepReadout(string Id, string Domain, int FullTokenLength, float LossBeforeUpdate);

internal sealed record BufferSnapshot(int ArmACount, string[] ArmAIds, int ArmBCount, string[] ArmBIds);

internal sealed record IdentityGuard(
    string HashW0,
    string HashWa,
    string HashArmAAfterRestore,
    string HashArmBAfterRestore,
    bool ArmARestoredExact,
    bool ArmBRestoredExact,
    bool ArmAOptimizerImported,
    bool ArmBOptimizerImported,
    bool OptimizerImportedBoth,
    int WaOptimizerStep,
    int ArmAOptimizerStep,
    int ArmBOptimizerStep,
    bool OptimizerStepPreserved,
    bool CodeQStateUntouchedByBugLearner,
    string SchedulerNote);

internal sealed record RowReadout(string Id, string Role, ScoreResult Score);

internal sealed record PanelResult(
    string State,
    RowReadout[] Exam,
    RowReadout[] Train,
    double ExamResponseNllMean,
    double TrainResponseNllMean,
    double ExamResponseGoldMeanRank,
    double TrainResponseGoldMeanRank,
    int ExamResponseCorrectTokens,
    int TrainResponseCorrectTokens,
    int ExamRowsTeacherForcedExact,
    int TrainRowsTeacherForcedExact);

internal sealed record ArmResult(
    string Arm,
    string[] SampledIds,
    StepReadout[] Steps,
    int Updates,
    int TrainedTokens,
    double TrainWallMs,
    double TrainCpuMs,
    long TrainAllocatedBytes,
    long StateBytes,
    long OptimizerBytes,
    int OptimizerStep,
    string FinalStateHash);

internal sealed record FixtureRow(
    string Id, string Domain, string Prompt, string Response,
    double Weight, DateTimeOffset CapturedAt, string SourceId, string? Slice = null);

internal sealed record FixtureModel(
    int VocabSize, int ContextLen, int HiddenDim,
    int NumLayers, int NumHeads, int NumKvHeads, int FfnHiddenDim);

internal sealed record FixtureLora(
    int Rank, float Alpha, float Dropout, string[] TargetModules, ulong Seed, string StreamDomain);

internal sealed record FixtureTraining(
    int BatchSize, int SeqLen, int WarmupSteps, int TotalSteps,
    float MaxLr, float MinLr, int GradAccumSteps, float GradClipNorm, float WeightDecay);

internal sealed record FixtureOptimizer(float Beta1, float Beta2, float Eps, float WeightDecay);

internal sealed record FixtureReplay(int Seed, int MaxCapacity, float ReplayRatio);

internal sealed record FixtureFile(
    string Id,
    FixtureReplay Replay,
    FixtureRow[] TrainOldCodeQ,
    FixtureRow[] TrainOtherBug,
    FixtureRow[] TrainNewCodeQ,
    FixtureRow[] Exam,
    FixtureModel Model,
    FixtureLora Lora,
    FixtureTraining Training,
    FixtureOptimizer Optimizer);
