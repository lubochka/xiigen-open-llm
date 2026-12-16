// A learnability probe of the N63I configuration. This is NOT the experiment of card No. 08 and not a repeat of it:
// the card forbids changing the number of steps, and it has already proven the blocking of the admission.
//
// The probe has one question: is the right answer reachable on this fixture at least with some
// budget, that is, is it possible at all to measure the training before and after. Luba's rule:
// if there was no successful training either before or after, the test must not be considered valid.
//
// The teacher is the same: Trainer.TrainSupervisedNextTokenStep, the very update rule
// that ProductionSupervisedTrainingStepExecutor calls inside IncrementalTrainer.
// The probe stands one layer below the admission plan and does not check it again.
//
// One factor, the number of updates. The model, the tokenizer, the adapters, the optimizer,
// the learning rate and the training rows match arm B of experiment N63I.
using System.Globalization;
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

var outPath = args.Length == 2 && args[0] == "--out"
    ? Path.GetFullPath(args[1])
    : throw new ArgumentException("Usage: N63ILearnabilityProbe --out <new-result-file.json>");
if (File.Exists(outPath)) throw new IOException("Output already exists; preserve it.");

var json = new JsonSerializerOptions { WriteIndented = true };

// The configuration is exactly from the N63I fixture.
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
    WarmupSteps = 0, TotalSteps = 1000, GradAccumSteps = 1,
    GradClipNorm = 1f, WeightDecay = 0f
};

// The rows are exactly from the N63I fixture.
var trainRows = new[]
{
    ("train-one", "TRAIN", "One.cs", "static int One()=>1;"),
    ("train-two", "TRAIN", "Two.cs", "static int Two()=>2;"),
    ("train-long", "DEFERRED", "Long.cs",
        "static class LongExample { static int One()=>1; static int Two()=>2; static int Three()=>3; static int Four()=>4; static int Five()=>5; static int Six()=>6; static int Seven()=>7; static int Eight()=>8; }")
};
var evalRows = new[]
{
    ("heldout-three", "EXAM", "Three.cs", "static int Three()=>3;"),
    ("heldout-four", "EXAM", "Four.cs", "static int Four()=>4;"),
    ("control-branch", "CONTROL", "Pos.cs", "static bool Pos(int n)=>n>0;")
};

// A byte BPE without merges, trained on the same three sources as in N63I.
var tokenizer = new BpeTokenizer();
tokenizer.Train(string.Join("\n", trainRows.Select(r => r.Item4)), 256);

// The base is deterministic, so that the probe itself can be reproduced. In N63I the base
// was not seeded, so no byte-for-byte match with it is claimed.
LlmModel model;
using (Initializers.UseDeterministicSeed(20261020UL)) model = new LlmModel(cfg);
LoraApplicator.ApplySeeded(model, lora, 20261020UL, "ingress-probe");

var trainer = new Trainer(training);
var optimizer = new AdamW(weightDecay: 0f);

string Text(string fileName, string source) => "// file: " + fileName + "\n" + source;
int PromptLen(string fileName) => tokenizer.Encode("// file: " + fileName + "\n").Count;

// Only the two admitted short rows are trained, the same as in arm B.
var admitted = trainRows
    .Where(r => { var n = tokenizer.Encode(Text(r.Item3, r.Item4)).Count; return n >= 2 && n <= cfg.ContextLen + 1; })
    .ToArray();
if (admitted.Length != 2) throw new InvalidOperationException("Expected exactly two admitted rows.");
var sequences = admitted.Select(r => tokenizer.Encode(Text(r.Item3, r.Item4)).ToArray()).ToArray();

// The checkpoints by the accumulated number of updates. 2 is the point of card No. 08.
int[] checkpoints = [0, 2, 10, 50, 200, 1000];
var losses = new List<float>();
var points = new List<object>();
var done = 0;
int? firstCheckpointWithAnyCorrectResponseToken = null;
int? firstCheckpointWithExactResponse = null;

foreach (var target in checkpoints)
{
    for (; done < target; done++)
        losses.Add(trainer.TrainSupervisedNextTokenStep(model, optimizer, sequences[done % 2], weight: 1f));

    var rows = new List<object>();
    var trainExact = 0;
    var trainAnyCorrect = 0;
    double trainResponseNll = 0;
    double trainResponseRank = 0;
    var trainCount = 0;

    foreach (var (id, role, fileName, source) in trainRows.Concat(evalRows))
    {
        var ids = tokenizer.Encode(Text(fileName, source));
        if (ids.Count < 2 || ids.Count > cfg.ContextLen + 1)
        {
            rows.Add(new { id, role, status = "NOT_SCORED_OVER_CONTEXT", encodedLength = ids.Count });
            continue;
        }
        var s = Score(model, ids, PromptLen(fileName));
        rows.Add(new { id, role, status = "MEASURED", encodedLength = ids.Count, score = s });
        if (role == "TRAIN")
        {
            trainCount++;
            trainResponseNll += s.ResponseNllMean;
            trainResponseRank += s.ResponseGoldMeanRank;
            if (s.TeacherForcedResponseExact) trainExact++;
            if (s.ResponseTop1Correct > 0) trainAnyCorrect++;
        }
    }

    if (trainAnyCorrect > 0 && firstCheckpointWithAnyCorrectResponseToken is null)
        firstCheckpointWithAnyCorrectResponseToken = target;
    if (trainExact == trainCount && trainCount > 0 && firstCheckpointWithExactResponse is null)
        firstCheckpointWithExactResponse = target;

    points.Add(new
    {
        updates = target,
        trainResponseNllMean = trainResponseNll / trainCount,
        trainResponseGoldMeanRank = trainResponseRank / trainCount,
        trainRowsWithAnyCorrectResponseToken = trainAnyCorrect,
        trainRowsWithExactResponse = trainExact,
        rows
    });
}

File.WriteAllText(outPath, JsonSerializer.Serialize(new
{
    probe = "N63I-LEARNABILITY-PROBE",
    purpose = "Можно ли на фикстуре N63I измерить обучение до и после: достижим ли правильный ответ хоть при каком-то бюджете",
    notTheCardExperiment = "Это не опыт карточки N63-INGRESS-LENGTH и не его повтор; план допуска здесь не проверяется",
    measuredLearner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep — то же правило обновления, что внутри IncrementalTrainer",
    singleFactor = "число обновлений; модель, токенизатор, адаптеры, оптимизатор, скорость и учебные строки как в плече B N63I",
    modelConfig = cfg,
    loraConfig = new { lora.Rank, lora.Alpha, lora.Dropout, targetModules = lora.TargetModules },
    learningRate = 3e-4f,
    adapterSeed = 20261020UL,
    baseSeed = 20261020UL,
    baseSeededNote = "База пробы детерминирована для воспроизводимости; в N63I база не была seeded, побайтного совпадения не заявляется",
    trainedRows = admitted.Select(r => r.Item1),
    checkpoints,
    verdict = new
    {
        firstCheckpointWithAnyCorrectResponseToken,
        firstCheckpointWithExactResponse,
        learningMeasurableBeforeAndAfter = firstCheckpointWithAnyCorrectResponseToken is not null,
        note = "Если правильный ответный токен не появился ни на одной контрольной точке, валидный учебный тест на этой фикстуре недостижим и этим бюджетом"
    },
    lossFirst = losses.Count > 0 ? losses[0] : (float?)null,
    lossLast = losses.Count > 0 ? losses[^1] : (float?)null,
    lossMin = losses.Count > 0 ? losses.Min() : (float?)null,
    points,
    limitations = new[]
    {
        "Диагностическая проба, не A/B опыт и не заявление об успехе продукта",
        "Один прогон; время и процессорное время здесь не измеряются и не сравниваются",
        "Длинная строка не обучается и не оценивается, как и в плече B"
    }
}, json));

Console.WriteLine("PROBE_OK first_correct=" +
    (firstCheckpointWithAnyCorrectResponseToken?.ToString(CultureInfo.InvariantCulture) ?? "none") +
    " first_exact=" +
    (firstCheckpointWithExactResponse?.ToString(CultureInfo.InvariantCulture) ?? "none"));

// The same scoring contract as in the N63I panel: teacher-forced, a positive error,
// the full vocabulary, the place of the right token and the exactness of the answer from the same pass.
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
    return new ScoreResult(n, sum, sum / n, correct, (double)correct / n,
        responseCount, responseSum, responseSum / responseCount,
        (double)rankSum / n, (double)responseRankSum / responseCount,
        responseCorrect, responseCount > 0 && responseCorrect == responseCount);
}

public sealed record ScoreResult(
    int TargetCount, double NllSum, double NllMean, int CorrectTokens, double TokenAccuracy,
    int ResponseTargetCount, double ResponseNllSum, double ResponseNllMean,
    double GoldMeanRank, double ResponseGoldMeanRank,
    int ResponseTop1Correct, bool TeacherForcedResponseExact);
