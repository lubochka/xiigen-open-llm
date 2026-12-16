// A diagnostic tool for experiment N63-AR-CAP. This is NOT an experiment of the queue, not a repetition
// and not a replacement of the card: the card is limited to nine updates, and with such an amount
// the model has not one right answer token either before or after. By Luba's rule
// such a verdict on the training is invalid.
//
// The tool makes the "before" really trained and only then measures the same
// only factor, the eviction policy of the common bounded replay memory:
//   1. the common teacher CODE_Q is trained on A01/A07 until right answers appear;
//   2. the state is saved by the real mechanisms (the weights + the optimizer moments);
//   3. a separate teacher BUG is trained on B01/B02, after which both groups are added
//      to both unchanged copies of the buffer: A loses A07, B leaves it a place;
//   4. both arms are restored from one trained state and go through
//      a LONG phase of new lessons: only in it can the forgetting of the old lesson
//      show itself at all;
//   5. a control arm C is added: the data as in A (without the replay) but as many
//      updates as in B. It separates "more updates" from "the content
//      of the replay". Such an arm is forbidden in the card; here it is needed for honesty.
using System.Diagnostics;
using System.Text.Json;
using LoRA;
using N63R.Contracts;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using TrainingLoop;

const string FixturePath = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63R/fixtures/input.json";
const int PriorUpdates = 1000;      // the old lesson CODE_Q until right answers appear
const int BugUpdates = 400;         // the foreign teacher BUG, its weights do not affect the measurement
const int NewLessonEpochs = 400;    // passes over the Sample selection in the returned order

if (args.Length != 2 || args[0] != "--out")
    throw new ArgumentException("Usage: N63RProbe --out <new-output-dir>");
var outDir = Path.GetFullPath(args[1]);
if (Directory.Exists(outDir)) throw new IOException("Output already exists; preserve it.");
Directory.CreateDirectory(outDir);

using var fixture = JsonDocument.Parse(File.ReadAllText(FixturePath));
var root = fixture.RootElement;
var oldCohort = ReadRows(root, "trainOldCodeQ");   // A01, A07
var bugCohort = ReadRows(root, "trainOtherBug");   // B01, B02
var newRows = ReadRows(root, "trainNewCodeQ");     // N01, N02
var examRows = ReadRows(root, "exam");             // EO01, EO02, EN01, EN02
var allRows = oldCohort.Concat(newRows).Concat(examRows).ToArray();

var modelConfig = new ModelConfig
{
    VocabSize = 256, ContextLen = 256, HiddenDim = 32,
    NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 64
};
var loraConfig = new LoraConfig
{
    Rank = 8, Alpha = 16f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"]
};
var trainingConfig = new TrainingConfig
{
    BatchSize = 1, SeqLen = 256, WarmupSteps = 0, TotalSteps = 1000,
    MaxLr = 0.001f, MinLr = 0.001f, GradAccumSteps = 1, GradClipNorm = 1f, WeightDecay = 0f
};
var learner = new NativeLearner(
    modelConfig, loraConfig, trainingConfig, 42UL, "n63-ar-cap",
    beta1: 0.9f, beta2: 0.95f, eps: 1e-8f, optimizerWeightDecay: 0f);

var forwards = 0;

ProbePanel Panel(string state, LlmModel model)
{
    var rows = allRows
        .Select(row => new ProbeRowReadout(row.Id, Role(row.Id), learner.Score(model, row.Example)))
        .ToArray();
    forwards += rows.Length;
    return new ProbePanel(state, rows);
}

// ── 1. The common base and the trained "before" ───────────────────────────────
var w0Path = Path.Combine(outDir, "w0-base.bin");
var baseModel = learner.CreateBaseWithAdapters(20261020UL);
baseModel.SaveCheckpoint(w0Path);
var panelW0 = Panel("W0", baseModel);

var shared = learner.RestoreFrom(w0Path, 101UL);
var sharedTrainer = learner.CreateTrainer();
var sharedOptimizer = learner.CreateOptimizer();
var priorLosses = new List<float>();
var oldSequences = oldCohort.Select(row => learner.EncodeFull(row.Example)).ToArray();
for (var i = 0; i < PriorUpdates; i++)
{
    priorLosses.Add(NativeLearner.TrainOneStep(
        sharedTrainer, shared, sharedOptimizer, oldSequences[i % oldSequences.Length]));
}

var waPath = Path.Combine(outDir, "wa-trained.bin");
shared.SaveCheckpoint(waPath);
var waOptimizerPath = Path.Combine(outDir, "wa-trained-optimizer.bin");
var waPortable = sharedOptimizer.ExportPortableState(NativeLearner.Bindings(shared));
File.WriteAllBytes(waOptimizerPath, waPortable.ToBytes());
var hashWa = NativeLearner.StateHash(shared);
var panelWa = Panel("WA_trained", shared);

// ── 2. The foreign teacher BUG and the filling of both copies of the buffer ───
var bugModel = learner.RestoreFrom(w0Path, 202UL);
var bugTrainer = learner.CreateTrainer();
var bugOptimizer = learner.CreateOptimizer();
var bugSequences = bugCohort.Select(row => learner.EncodeFull(row.Example)).ToArray();
var bugLosses = new List<float>();
for (var i = 0; i < BugUpdates; i++)
{
    bugLosses.Add(NativeLearner.TrainOneStep(
        bugTrainer, bugModel, bugOptimizer, bugSequences[i % bugSequences.Length]));
}

var bufferA = new N63R.A.ReplayBuffer(42, 2);
var bufferB = new N63R.B.ReplayBuffer(42, 2);
foreach (var row in oldCohort) { bufferA.Add(row.Example); bufferB.Add(row.Example); }
foreach (var row in bugCohort) { bufferA.Add(row.Example); bufferB.Add(row.Example); }

var newExamples = newRows.Select(row => row.Example).ToArray();
var sampledA = bufferA.Sample(newExamples);
var sampledB = bufferB.Sample(newExamples);

// ── 3. The long phase of new lessons from one trained state ───────────────────
var process = Process.GetCurrentProcess();

ProbeArm RunArm(string arm, IReadOnlyList<TrainingExample> lessons, int totalUpdates, ulong freshSeed)
{
    var model = learner.RestoreFrom(waPath, freshSeed);
    if (NativeLearner.StateHash(model) != hashWa)
        throw new InvalidOperationException($"Arm {arm} did not restore the trained state.");
    var optimizer = learner.CreateOptimizer();
    var saved = AdamWPortableState.FromBytes(File.ReadAllBytes(waOptimizerPath))
        ?? throw new InvalidOperationException("Saved optimizer state did not reopen.");
    if (!optimizer.TryImportPortableState(NativeLearner.Bindings(model), saved))
        throw new InvalidOperationException($"Arm {arm} did not import the saved moments.");

    var trainer = learner.CreateTrainer();
    var sequences = lessons.Select(lesson => learner.EncodeFull(lesson)).ToArray();
    var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
    var cpuBefore = process.TotalProcessorTime;
    var watch = Stopwatch.StartNew();
    var losses = new List<float>();
    var tokens = 0L;
    for (var i = 0; i < totalUpdates; i++)
    {
        var sequence = sequences[i % sequences.Length];
        tokens += sequence.Count;
        losses.Add(NativeLearner.TrainOneStep(trainer, model, optimizer, sequence));
    }

    watch.Stop();
    var cpu = process.TotalProcessorTime - cpuBefore;
    var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
    var panel = Panel(arm, model);
    return new ProbeArm(
        arm,
        lessons.Select(IdOf).ToArray(),
        totalUpdates,
        tokens,
        watch.Elapsed.TotalMilliseconds,
        cpu.TotalMilliseconds,
        allocated,
        losses[0],
        losses[^1],
        panel);
}

var armA = RunArm("A_fifo_no_replay", sampledA, NewLessonEpochs * sampledA.Count, 303UL);
var armB = RunArm("B_reserved_slot_replay", sampledB, NewLessonEpochs * sampledB.Count, 404UL);
var armC = RunArm("C_control_equal_updates_no_replay", sampledA, NewLessonEpochs * sampledB.Count, 505UL);

// ── 4. The conclusion ─────────────────────────────────────────────────────────
double Nll(ProbePanel panel, string id) =>
    panel.Rows.Single(row => row.Id == id).Score.ResponseNllMean;
int Correct(ProbePanel panel, string id) =>
    panel.Rows.Single(row => row.Id == id).Score.ResponseTop1Correct;
bool Exact(ProbePanel panel, string id) =>
    panel.Rows.Single(row => row.Id == id).Score.TeacherForcedResponseExact;

var learningBefore = new[] { "A01", "A07" }.Sum(id => Correct(panelWa, id));
var exactBefore = new[] { "A01", "A07" }.Count(id => Exact(panelWa, id));

process.Refresh();
var writeOptions = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "n63r-probe.json"), JsonSerializer.Serialize(new
{
    instrument = "N63R-PROBE",
    purpose = "Измерить тот же фактор вытеснения на действительно обученном «до»",
    notACardExperiment = "Карточка N63-AR-CAP не менялась и не повторялась; её девять обновлений выполнены отдельно",
    factor = "ReplayBuffer.Add: плечо A — исходный общий FIFO, плечо B оставляет домену одно место",
    copies = new[]
    {
        "35.ExperimentsV2/Experiments/Rp01Micro/N63R/ReplayBuffer.A.cs",
        "35.ExperimentsV2/Experiments/Rp01Micro/N63R/ReplayBuffer.B.cs"
    },
    schedule = new { PriorUpdates, BugUpdates, NewLessonEpochs, forwards },
    buffers = new
    {
        armA = Ids(bufferA.Snapshot()),
        armB = Ids(bufferB.Snapshot()),
        sampledA = sampledA.Select(IdOf).ToArray(),
        sampledB = sampledB.Select(IdOf).ToArray()
    },
    trainedBefore = new
    {
        priorFirstLoss = priorLosses[0],
        priorLastLoss = priorLosses[^1],
        bugFirstLoss = bugLosses[0],
        bugLastLoss = bugLosses[^1],
        correctResponseTokensOnOldLessons = learningBefore,
        rowsWithExactResponseBefore = exactBefore,
        note = "Если здесь ноль, инструмент не достиг обученного «до» и вывод о забывании делать нельзя"
    },
    arms = new[] { armA, armB, armC },
    oldLessonA07 = new
    {
        w0 = new { nll = Nll(panelW0, "A07"), correct = Correct(panelW0, "A07"), exact = Exact(panelW0, "A07") },
        trained = new { nll = Nll(panelWa, "A07"), correct = Correct(panelWa, "A07"), exact = Exact(panelWa, "A07") },
        afterA = new { nll = Nll(armA.Panel, "A07"), correct = Correct(armA.Panel, "A07"), exact = Exact(armA.Panel, "A07") },
        afterB = new { nll = Nll(armB.Panel, "A07"), correct = Correct(armB.Panel, "A07"), exact = Exact(armB.Panel, "A07") },
        afterC = new { nll = Nll(armC.Panel, "A07"), correct = Correct(armC.Panel, "A07"), exact = Exact(armC.Panel, "A07") }
    },
    keptLessonA01 = new
    {
        trained = new { nll = Nll(panelWa, "A01"), correct = Correct(panelWa, "A01"), exact = Exact(panelWa, "A01") },
        afterA = new { nll = Nll(armA.Panel, "A01"), correct = Correct(armA.Panel, "A01"), exact = Exact(armA.Panel, "A01") },
        afterB = new { nll = Nll(armB.Panel, "A01"), correct = Correct(armB.Panel, "A01"), exact = Exact(armB.Panel, "A01") },
        afterC = new { nll = Nll(armC.Panel, "A01"), correct = Correct(armC.Panel, "A01"), exact = Exact(armC.Panel, "A01") },
        note = "A01 не попал ни в один буфер; это вторая старая строка, никем не повторяемая"
    },
    newLessons = new[] { "N01", "N02" }.Select(id => new
    {
        id,
        trained = new { nll = Nll(panelWa, id), correct = Correct(panelWa, id), exact = Exact(panelWa, id) },
        afterA = new { nll = Nll(armA.Panel, id), correct = Correct(armA.Panel, id), exact = Exact(armA.Panel, id) },
        afterB = new { nll = Nll(armB.Panel, id), correct = Correct(armB.Panel, id), exact = Exact(armB.Panel, id) },
        afterC = new { nll = Nll(armC.Panel, id), correct = Correct(armC.Panel, id), exact = Exact(armC.Panel, id) }
    }),
    exams = new[] { "EO01", "EO02", "EN01", "EN02" }.Select(id => new
    {
        id,
        w0 = Nll(panelW0, id),
        trained = Nll(panelWa, id),
        afterA = Nll(armA.Panel, id),
        afterB = Nll(armB.Panel, id),
        afterC = Nll(armC.Panel, id),
        correctTrained = Correct(panelWa, id),
        correctAfterA = Correct(armA.Panel, id),
        correctAfterB = Correct(armB.Panel, id),
        correctAfterC = Correct(armC.Panel, id)
    }),
    panels = new[] { panelW0, panelWa, armA.Panel, armB.Panel, armC.Panel },
    resources = new
    {
        wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
        managedHeapBytes = GC.GetTotalMemory(false),
        axisHonesty = "Один процесс и фиксированный порядок A→B→C: время и память — наблюдения с неустановленной причинностью"
    },
    limitations = new[]
    {
        "Диагностический инструмент; продуктовый код не изменён и ничего не принято в каноническое дерево",
        "Плечи A и B различаются и числом обновлений, и содержимым; плечо C отделяет только число обновлений",
        "Исследовательская модель и близкие рекомбинации C#; обобщение корпусного масштаба не заявляется",
        "AutonomousTrainer не вызывался"
    }
}, writeOptions));

Console.WriteLine(
    $"PROBE_OK beforeCorrect={learningBefore} beforeExact={exactBefore} " +
    $"A07 trained={Nll(panelWa, "A07"):F4} A={Nll(armA.Panel, "A07"):F4} B={Nll(armB.Panel, "A07"):F4} C={Nll(armC.Panel, "A07"):F4} " +
    $"A07correct trained={Correct(panelWa, "A07")} A={Correct(armA.Panel, "A07")} B={Correct(armB.Panel, "A07")} C={Correct(armC.Panel, "A07")} " +
    $"forwards={forwards}");

static List<(string Id, TrainingExample Example)> ReadRows(JsonElement root, string property)
{
    var rows = new List<(string, TrainingExample)>();
    foreach (var element in root.GetProperty(property).EnumerateArray())
    {
        rows.Add((element.GetProperty("id").GetString()!, new TrainingExample(
            element.GetProperty("prompt").GetString()!,
            element.GetProperty("response").GetString()!,
            element.GetProperty("domain").GetString()!,
            element.GetProperty("weight").GetDouble(),
            element.GetProperty("capturedAt").GetDateTimeOffset(),
            element.GetProperty("sourceId").GetString())));
    }

    return rows;
}

static string Role(string id) => id[0] switch
{
    'A' => "OLD_LESSON",
    'N' => "NEW_LESSON",
    _ => "EXAM"
};

static string IdOf(TrainingExample example) =>
    example.SourceId is { } id && id.LastIndexOf(':') is var position && position >= 0
        ? id[(position + 1)..]
        : "unknown";

static string[] Ids(IReadOnlyList<TrainingExample> examples) => examples.Select(IdOf).ToArray();

internal sealed record ProbeRowReadout(string Id, string Role, ScoreResult Score);

internal sealed record ProbePanel(string State, ProbeRowReadout[] Rows);

internal sealed record ProbeArm(
    string Arm,
    string[] Lessons,
    int Updates,
    long TrainedTokens,
    double WallMs,
    double CpuMs,
    long AllocatedBytes,
    float FirstLoss,
    float LastLoss,
    ProbePanel Panel);
