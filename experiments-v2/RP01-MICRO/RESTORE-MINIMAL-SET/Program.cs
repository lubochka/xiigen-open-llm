// The minimal set that shows the measurement of REAL training through
// the restoration of former training. This is a diagnostic tool and not an experiment of a card.
//
// Why it is needed. In the canonical tree training-artifacts/models every checkpoint
// has step=1 and parentCheckpoint=null: the only real one is the untrained base
// rp01-csharp-small/v1 (InitialBaselineNoUpdate), the others, s0304-*, are test
// blanks with stub hashes. A trained state exists only as private
// candidates inside the folders of the experiments and is never accepted as a parent. Therefore every
// run starts again from the untrained base, and the quality runs into 0 before and 0 after.
//
// What this tool shows, by stages:
//   1. accumulate former training on the minimal set;
//   2. save the weights and the state of the optimizer by the real mechanisms;
//   3. restore into a NEW model object and prove a byte-for-byte match;
//   4. continue the training from the restored state and measure the shift.
// Luba's rule: if there was no successful training either before or after, the test is invalid.
// Here "before" is an already trained restored state and not a random base.
using System.Text;
using System.Text.Json;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

var outDir = args.Length == 2 && args[0] == "--out"
    ? Path.GetFullPath(args[1])
    : throw new ArgumentException("Usage: RestoreMinimalSet --out <new-output-dir>");
if (Directory.Exists(outDir)) throw new IOException("Output already exists; preserve it.");
Directory.CreateDirectory(outDir);
var json = new JsonSerializerOptions { WriteIndented = true };

// The configuration and the data are exactly those of fixture N63I: the minimal set is already there.
var cfg = new ModelConfig
{
    VocabSize = 256, ContextLen = 64, HiddenDim = 16, NumLayers = 1,
    NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 32,
    RopeTheta = 10000f, RmsNormEps = 1e-5f
};
var lora = new LoraConfig { Rank = 2, Alpha = 4f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
var training = new TrainingConfig
{
    BatchSize = 1, SeqLen = 64, MaxLr = 3e-4f, MinLr = 3e-4f,
    WarmupSteps = 0, TotalSteps = 2000, GradAccumSteps = 1,
    GradClipNorm = 1f, WeightDecay = 0f
};

var lessons = new[]
{
    ("train-one", "TRAIN", "One.cs", "static int One()=>1;"),
    ("train-two", "TRAIN", "Two.cs", "static int Two()=>2;")
};
var exams = new[]
{
    ("heldout-three", "EXAM", "Three.cs", "static int Three()=>3;"),
    ("heldout-four", "EXAM", "Four.cs", "static int Four()=>4;"),
    ("control-branch", "CONTROL", "Pos.cs", "static bool Pos(int n)=>n>0;")
};
var longSource =
    "static class LongExample { static int One()=>1; static int Two()=>2; static int Three()=>3; static int Four()=>4; static int Five()=>5; static int Six()=>6; static int Seven()=>7; static int Eight()=>8; }";

var tokenizer = new BpeTokenizer();
tokenizer.Train(string.Join("\n",
    lessons.Select(l => l.Item4).Concat([longSource])), 256);

string Text(string f, string s) => "// file: " + f + "\n" + s;
int PromptLen(string f) => tokenizer.Encode("// file: " + f + "\n").Count;
var sequences = lessons.Select(l => tokenizer.Encode(Text(l.Item3, l.Item4)).ToArray()).ToArray();

// ── Stage 1: accumulate former training ────────────────────────────────────────
const int PriorUpdates = 1000;
const int ContinueUpdates = 200;

LlmModel model;
using (Initializers.UseDeterministicSeed(20261020UL)) model = new LlmModel(cfg);
LoraApplicator.ApplySeeded(model, lora, 20261020UL, "restore-minimal-set");
var trainer = new Trainer(training);
var optimizer = new AdamW(weightDecay: 0f);

var priorLosses = new List<float>();
for (var i = 0; i < PriorUpdates; i++)
    priorLosses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[i % 2], weight: 1f));

var panelAfterPrior = Panel(model);
var hashAfterPrior = StateHash(model);
var bindingsBefore = Bindings(model);
var optimizerBefore = optimizer.ExportPortableState(bindingsBefore);
var stepAfterPrior = optimizerBefore.Step;

// ── Stage 2: save by the real mechanisms ───────────────────────────────────────
var weightsPath = Path.Combine(outDir, "trained-weights.bin");
var optimizerPath = Path.Combine(outDir, "trained-optimizer.bin");
model.SaveCheckpoint(weightsPath);
File.WriteAllBytes(optimizerPath, optimizerBefore.ToBytes());

// ── Stage 3: restore into a NEW model object ───────────────────────────────────
// The adapters are installed before the load, because the saved checkpoint contains them too.
LlmModel restored;
using (Initializers.UseDeterministicSeed(777UL)) restored = new LlmModel(cfg);
LoraApplicator.ApplySeeded(restored, lora, 20261020UL, "restore-minimal-set");
var hashBeforeLoad = StateHash(restored);
restored.LoadCheckpoint(weightsPath);
var hashAfterLoad = StateHash(restored);

var restoredOptimizer = new AdamW(weightDecay: 0f);
var bindingsRestored = Bindings(restored);
var portable = AdamWPortableState.FromBytes(File.ReadAllBytes(optimizerPath))
    ?? throw new InvalidOperationException("Saved optimizer state did not reopen.");
var optimizerImported = restoredOptimizer.TryImportPortableState(bindingsRestored, portable);
var stepAfterRestore = restoredOptimizer.ExportPortableState(bindingsRestored).Step;
var panelAfterRestore = Panel(restored);

// The base of the new object is deliberately created with another seed: if the restoration
// did not work, the hash after the load would not match the saved one.
var weightsRestoredExact = hashAfterLoad == hashAfterPrior;
var panelRestoredIdentical =
    Math.Abs(panelAfterRestore.TrainResponseNllMean - panelAfterPrior.TrainResponseNllMean) == 0 &&
    panelAfterRestore.TrainRowsWithAnyCorrectResponseToken == panelAfterPrior.TrainRowsWithAnyCorrectResponseToken;

// ── Stage 4: continue the training from the restored state ─────────────────────
var continueTrainer = new Trainer(training);
var continueLosses = new List<float>();
for (var i = 0; i < ContinueUpdates; i++)
    continueLosses.Add(continueTrainer.TrainSupervisedNextTokenStep(
        restored, restoredOptimizer, sequences[i % 2], weight: 1f));
var panelAfterContinue = Panel(restored);
var stepAfterContinue = restoredOptimizer.ExportPortableState(Bindings(restored)).Step;

File.WriteAllText(Path.Combine(outDir, "restore-minimal-set.json"), JsonSerializer.Serialize(new
{
    instrument = "RESTORE-MINIMAL-SET",
    purpose = "Минимальный набор, показывающий измерение реального обучения через восстановление прежнего обучения",
    notACardExperiment = "Это не опыт очереди и не повтор; карточки не меняются",
    why = "В training-artifacts/models каждый чекпойнт имеет step=1 и parentCheckpoint=null; обученное состояние живёт только приватными кандидатами в папках опытов и в родители не принимается",
    learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
    restoreMechanisms = new[]
    {
        "TransformerModel.LlmModel.SaveCheckpoint / LoadCheckpoint — веса базы и адаптеров",
        "TrainingLoop.Optimizers.AdamW.ExportPortableState / TryImportPortableState — накопленные оценки градиентов и номер шага"
    },
    minimalSet = new
    {
        lessons = lessons.Select(l => new { id = l.Item1, file = l.Item3, source = l.Item4 }),
        evaluation = exams.Select(e => new { id = e.Item1, role = e.Item2, file = e.Item3, source = e.Item4 }),
        note = "Две короткие строки обучаются; две экзаменационные и контроль иной конструкции только измеряются"
    },
    modelConfig = cfg,
    loraConfig = new { lora.Rank, lora.Alpha, lora.Dropout, targetModules = lora.TargetModules },
    learningRate = 3e-4f,
    priorUpdates = PriorUpdates,
    continueUpdates = ContinueUpdates,
    restoreVerification = new
    {
        hashAfterPriorTraining = hashAfterPrior,
        hashOfFreshObjectBeforeLoad = hashBeforeLoad,
        hashAfterLoad = hashAfterLoad,
        weightsRestoredBitExact = weightsRestoredExact,
        freshObjectDifferedBeforeLoad = hashBeforeLoad != hashAfterPrior,
        optimizerImported,
        optimizerStepAfterPriorTraining = stepAfterPrior,
        optimizerStepAfterRestore = stepAfterRestore,
        optimizerStepPreserved = stepAfterRestore == stepAfterPrior,
        panelIdenticalAfterRestore = panelRestoredIdentical
    },
    measurement = new
    {
        afterPriorTraining = panelAfterPrior,
        afterRestore = panelAfterRestore,
        afterContinuedTraining = panelAfterContinue,
        optimizerStepAfterContinue = stepAfterContinue
    },
    losses = new
    {
        priorFirst = priorLosses[0],
        priorLast = priorLosses[^1],
        continueFirst = continueLosses[0],
        continueLast = continueLosses[^1],
        continueMin = continueLosses.Min()
    },
    verdict = new
    {
        restoreMechanismWorks = weightsRestoredExact && optimizerImported && stepAfterRestore == stepAfterPrior,
        learningPresentBeforeContinuation = panelAfterRestore.TrainRowsWithAnyCorrectResponseToken > 0,
        learningMeasurableAfterContinuation =
            panelAfterContinue.TrainResponseNllMean < panelAfterRestore.TrainResponseNllMean,
        note = "«До» здесь — восстановленное обученное состояние, а не случайная база; поэтому обучение измеримо и до, и после"
    },
    limitations = new[]
    {
        "Диагностический инструмент; продуктовый код не изменён и ничего не принято в каноническое дерево",
        "Исследовательская модель из фикстуры N63I, не производственный профиль",
        "Время и процессорное время здесь не измеряются и не сравниваются",
        "Обобщение на экзаменационные строки показывается отдельно и не выводится из учебных"
    }
}, json));

Console.WriteLine($"RESTORE_OK exact={weightsRestoredExact} optimizer={optimizerImported} " +
    $"step={stepAfterPrior}->{stepAfterRestore}->{stepAfterContinue} " +
    $"trainCorrectRows={panelAfterRestore.TrainRowsWithAnyCorrectResponseToken}->{panelAfterContinue.TrainRowsWithAnyCorrectResponseToken}");

AdamWParameterBinding[] Bindings(LlmModel m) => m.GetCheckpointParameterEntries()
    .Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray();

PanelResult Panel(LlmModel m)
{
    var rows = new List<RowResult>();
    double trainNll = 0, trainRank = 0;
    int trainCount = 0, trainAnyCorrect = 0, trainExact = 0;
    foreach (var (id, role, file, source) in lessons.Concat(exams))
    {
        var ids = tokenizer.Encode(Text(file, source));
        var s = Score(m, ids, PromptLen(file));
        rows.Add(new RowResult(id, role, ids.Count, s));
        if (role != "TRAIN") continue;
        trainCount++;
        trainNll += s.ResponseNllMean;
        trainRank += s.ResponseGoldMeanRank;
        if (s.ResponseTop1Correct > 0) trainAnyCorrect++;
        if (s.TeacherForcedResponseExact) trainExact++;
    }
    return new PanelResult(trainNll / trainCount, trainRank / trainCount,
        trainAnyCorrect, trainExact, rows.ToArray());
}

static ScoreResult Score(LlmModel model, IReadOnlyList<int> ids, int promptTokenCount)
{
    int n = ids.Count - 1, v = model.Config.VocabSize, correct = 0, responseCount = 0;
    double sum = 0, responseSum = 0;
    long rankSum = 0, responseRankSum = 0;
    var responseCorrect = 0;
    var tensor = new Tensor(ids.Take(n).Select(x => (float)x).ToArray(), new TensorShape(1, n));
    var logits = model.Forward(tensor, training: false).Data;
    for (int t = 0; t < n; t++)
    {
        int start = t * v, best = 0;
        for (int j = 1; j < v; j++) if (logits[start + j] > logits[start + best]) best = j;
        double maximum = logits[start + best], expSum = 0;
        for (int j = 0; j < v; j++) expSum += Math.Exp(logits[start + j] - maximum);
        double loss = maximum + Math.Log(expSum) - logits[start + ids[t + 1]];
        if (!double.IsFinite(loss)) throw new InvalidOperationException("Nonfinite score.");
        sum += loss;
        if (best == ids[t + 1]) correct++;
        var goldLogit = logits[start + ids[t + 1]];
        var above = 0;
        for (int j = 0; j < v; j++) if (logits[start + j] > goldLogit) above++;
        rankSum += above + 1;
        if (t + 1 >= promptTokenCount)
        {
            responseSum += loss;
            responseCount++;
            responseRankSum += above + 1;
            if (best == ids[t + 1]) responseCorrect++;
        }
    }
    return new ScoreResult(n, sum / n, correct, (double)correct / n,
        responseCount, responseSum / responseCount,
        (double)rankSum / n, (double)responseRankSum / responseCount,
        responseCorrect, responseCount > 0 && responseCorrect == responseCount);
}

static string StateHash(LlmModel model)
{
    using var stream = new MemoryStream();
    using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        foreach (var entry in model.GetCheckpointParameterEntries()
            .OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            writer.Write(entry.Key);
            writer.Write(entry.Parameter.Value.Data.Length);
            foreach (var value in entry.Parameter.Value.Data)
                writer.Write(BitConverter.SingleToInt32Bits(value));
        }
    return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream.ToArray()))
        .ToLowerInvariant();
}

public sealed record ScoreResult(
    int TargetCount, double NllMean, int CorrectTokens, double TokenAccuracy,
    int ResponseTargetCount, double ResponseNllMean,
    double GoldMeanRank, double ResponseGoldMeanRank,
    int ResponseTop1Correct, bool TeacherForcedResponseExact);

public sealed record RowResult(string Id, string Role, int EncodedLength, ScoreResult Score);

public sealed record PanelResult(
    double TrainResponseNllMean, double TrainResponseGoldMeanRank,
    int TrainRowsWithAnyCorrectResponseToken, int TrainRowsWithExactResponse,
    RowResult[] Rows);
