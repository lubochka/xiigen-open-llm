// The shell of experiment N63-INGRESS-LENGTH.
//
// The only factor is the admission plan of the training sources BEFORE the unchanged
// IncrementalTrainer. Arm A feeds all three rows, arm B feeds the same data
// but explicitly defers the one that is too long. Nothing is truncated, the length check inside
// the trainer does not change, the library is copied without changes.
//
// One process, the order A -> B, the common base and the common tokenizer are created once.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

// The data is fixed by the card; only the result directory comes from the command line.
const string FixturePath =
    "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63I/fixtures/ingress-length.json";

if (args.Length != 2 || args[0] != "--out")
    throw new ArgumentException("Usage: N63IRunner --out <absolute result-root>");
if (!Path.IsPathFullyQualified(args[1]))
    throw new ArgumentException("--out must be an absolute path.");
var output = Path.GetFullPath(args[1]);
if (Directory.Exists(output) || File.Exists(output))
    throw new IOException("Output already exists; preserve it.");

var json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, WriteIndented = true };
var spec = JsonSerializer.Deserialize<ProbeSpec>(File.ReadAllText(FixturePath), json)!;

Directory.CreateDirectory(output);
var initial = Path.Combine(output, "initial");
Directory.CreateDirectory(initial);

// The common tokenizer: a byte BPE without merges, trained once before the arms.
var tokenizer = new BpeTokenizer();
tokenizer.Train(string.Join("\n", spec.Train.Select(r => r.Source)), 256);
var tokenizerPath = Path.Combine(initial, "tokenizer.json");
tokenizer.Save(tokenizerPath);

// The common base: one random research base, no seed is promised.
var basePath = Path.Combine(initial, "base.bin");
new LlmModel(spec.Model).SaveCheckpoint(basePath);
var baseSha = Hash(File.ReadAllBytes(basePath));
var tokenizerSha = Hash(File.ReadAllBytes(tokenizerPath));

string Text(ProbeRow r) => "// file: " + r.FileName + "\n" + r.Source;
int Length(ProbeRow r) => tokenizer.Encode(Text(r)).Count;
int PromptLength(ProbeRow r) => tokenizer.Encode("// file: " + r.FileName + "\n").Count;

// The role of a row on the training panel: two TRAIN, two EXAM, one control of another
// construction, one deferred by length.
static string Role(string split) => split switch
{
    "TRAIN" => "TRAIN",
    "TRAIN_DEFERRED" => "DEFERRED",
    "HELDOUT" => "EXAM",
    "OTHER_CONSTRUCTION_CONTROL" => "CONTROL",
    _ => "UNKNOWN"
};

// The admission plan: the only factor. The order of the rows is kept, nothing is truncated.
var active = spec.Train
    .Where(r => Length(r) >= 2 && Length(r) <= spec.Model.ContextLen + 1)
    .ToArray();
var deferred = spec.Train.Except(active).ToArray();
if (active.Length != 2 || deferred.Length != 1)
    throw new InvalidOperationException("Fixture must admit exactly two and defer exactly one row.");

File.WriteAllText(Path.Combine(output, "admission-plan.json"), JsonSerializer.Serialize(new
{
    baseSha,
    tokenizerSha,
    contextLen = spec.Model.ContextLen,
    admissionRule = "2 <= Encode(prompt + LF + source).Count <= ContextLen + 1; nothing is truncated",
    originalCount = spec.Train.Length,
    originalTokens = spec.Train.Sum(Length),
    admittedCount = active.Length,
    admittedTokens = active.Sum(Length),
    deferredCount = deferred.Length,
    deferredTokens = deferred.Sum(Length),
    rows = spec.Train.Select(r => new
    {
        r.Id,
        role = Role(r.Split),
        sourceSha = Hash(Encoding.UTF8.GetBytes(r.Source)),
        encodedLength = Length(r),
        disposition = active.Contains(r) ? "ACTIVE" : "DEFERRED_CONTEXT_LENGTH",
        r.Source
    })
}, json));

var results = new List<object>();
var scoreRows = new List<object>();
string? commonInitialHash = null;

foreach (var arm in new[] { "A-full", "B-bounded" })
{
    // A receives the original list in full, B only the admitted rows.
    var rows = arm == "A-full" ? spec.Train : active;
    var armDir = Path.Combine(output, arm);
    Directory.CreateDirectory(armDir);

    var sessionFactory = new FrozenFactory(spec, tokenizer, basePath, baseSha, tokenizerSha);
    var model = sessionFactory.Session.Model;

    var beforeHash = StateHash(model);
    commonInitialHash ??= beforeHash;
    if (beforeHash != commonInitialHash)
        throw new InvalidOperationException("A/B S0 mismatch.");

    // The training panel before the training. The diagnostics are taken from the same forward passes.
    var beforePanel = ScoreAll(arm, "S0-before", model);
    if (StateHash(model) != beforeHash)
        throw new InvalidOperationException("Scorer mutated state.");

    var examples = rows.Select(r => new TrainingExample(
        "// file: " + r.FileName,
        r.Source,
        spec.Domain,
        1.0,
        DateTimeOffset.Parse("2026-10-20T00:00:00Z"),
        TrainingSourceProvenance.CreateSourceId("fixture/" + r.FileName, r.Source))).ToArray();

    var trainer = new IncrementalTrainer(
        new UnusedStorage(), sessionFactory, Path.Combine(armDir, "adapters"), spec.Lora);

    // The measured interval is only the call of the trainer. The reading of the step and the panel are outside it.
    using var process = Process.GetCurrentProcess();
    var cpuBefore = process.TotalProcessorTime;
    var allocBefore = GC.GetTotalAllocatedBytes();
    var clock = Stopwatch.StartNew();
    var result = await trainer.TrainAsync(spec.Domain, examples, Array.Empty<DpoPair>());
    clock.Stop();
    var allocated = GC.GetTotalAllocatedBytes() - allocBefore;
    process.Refresh();
    var cpuMs = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;
    var managedHeap = GC.GetTotalMemory(false);
    var peakWorkingSet = process.PeakWorkingSet64;

    var afterHash = StateHash(model);
    var afterPanel = ScoreAll(arm, "S1-after", model);
    if (StateHash(model) != afterHash)
        throw new InvalidOperationException("Scorer mutated state.");

    // The step counter is read by the public portable export, outside the measured interval.
    var bindings = model.GetCheckpointParameterEntries()
        .Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray();
    var optimizerState = sessionFactory.Session.Optimizer.ExportPortableState(bindings);
    var steps = optimizerState.Step;
    File.WriteAllBytes(Path.Combine(armDir, "optimizer-after.bin"), optimizerState.ToBytes());

    // On a partial refusal the unknown quantities stay null and not zero.
    var refusedCleanly = steps == 0 && beforeHash == afterHash;
    results.Add(new
    {
        arm,
        result.IsSuccess,
        result.ErrorCode,
        submittedRows = rows.Length,
        actualOptimizerSteps = steps,
        actualTargets = result.IsSuccess
            ? (int?)rows.Sum(r => Length(r) - 1)
            : refusedCleanly ? 0 : null,
        rejectedBatchRows = result.IsSuccess ? (int?)0 : refusedCleanly ? rows.Length : null,
        notUpdatedOriginalRows = result.IsSuccess
            ? (int?)(spec.Train.Length - rows.Length)
            : refusedCleanly ? spec.Train.Length : null,
        executionStatus = result.IsSuccess
            ? "COMPLETED"
            : refusedCleanly ? "FAILED_NO_STATE_CHANGE" : "UNKNOWN_AFTER_PARTIAL_FAILURE",
        deferredRows = arm == "B-bounded" ? deferred.Length : 0,
        deferredIds = arm == "B-bounded" ? deferred.Select(r => r.Id).ToArray() : Array.Empty<string>(),
        stateChanged = beforeHash != afterHash,
        beforeHash,
        afterHash,
        cost = new
        {
            elapsedMs = clock.Elapsed.TotalMilliseconds,
            processCpuMs = cpuMs,
            allocatedBytes = allocated,
            managedHeapBytes = managedHeap,
            wholeProcessPeakWorkingSetBytes = peakWorkingSet,
            note = "Scoring, base/tokenizer creation and the optimizer export are outside this interval."
        },
        // The training signal: from the same 20 forward passes, without new calls of the model.
        learningSignal = new
        {
            diagForwardCount = 0,
            scoringForwardsPerState = beforePanel.Scored,
            notScoredRows = beforePanel.NotScored,
            panelCostMs = beforePanel.ElapsedMs + afterPanel.ElapsedMs,
            panelAllocatedBytes = beforePanel.AllocatedBytes + afterPanel.AllocatedBytes,
            note = "Diagnostic readout cost is reported separately and is not subtracted from the training interval."
        }
    });

    File.WriteAllText(Path.Combine(output, "per-row.json"), JsonSerializer.Serialize(scoreRows, json));
    File.WriteAllText(Path.Combine(output, "arms.json"), JsonSerializer.Serialize(results, json));

    // The refusal of A is a mandatory precondition of the experiment and not a successful training.
    if (arm == "A-full" && (result.ErrorCode != "TRAINING_EXAMPLE_CONTEXT_EXCEEDED"
                            || steps != 0 || beforeHash != afterHash))
        throw new InvalidOperationException(
            "A did not reproduce the specified admission failure: " + result.ErrorCode);
    // For B the success and the number of steps are checked. An idempotent update is permissible,
    // so an equality of the state hashes is not counted as an error here.
    if (arm == "B-bounded" && (!result.IsSuccess || steps != active.Length))
        throw new InvalidOperationException(
            "B did not perform the specified real updates: " + result.ErrorCode);
}

File.WriteAllText(Path.Combine(output, "status.json"), JsonSerializer.Serialize(new
{
    status = "MEASURED_REQUIRES_METRIC_REVIEW",
    experiment = "N63-INGRESS-LENGTH-01",
    baseSha,
    tokenizerSha,
    budget = new
    {
        trainAttempts = 2,
        scoringForwards = scoreRows.Count(r => r.GetType().GetProperty("status")!.GetValue(r) as string == "MEASURED"),
        diagTrainExtraForwards = 0,
        dpoPairs = 0,
        generateCalls = 0,
        teacherCalls = 0
    },
    note = "No metric success conclusion is inferred from nonzero updates alone."
}, json));

// The training panel: exactly five rows that fit per state. The long row
// does not receive a forward pass and is not recorded as a zero error.
PanelCost ScoreAll(string arm, string phase, LlmModel model)
{
    var scored = 0;
    var notScored = 0;
    var allocBefore = GC.GetTotalAllocatedBytes();
    var watch = Stopwatch.StartNew();
    foreach (var row in spec.Train.Concat(spec.Evaluation))
    {
        var ids = tokenizer.Encode(Text(row));
        if (ids.Count < 2 || ids.Count > spec.Model.ContextLen + 1)
        {
            notScored++;
            scoreRows.Add(new
            {
                arm, phase, row.Id, row.Split, role = Role(row.Split),
                status = "NOT_SCORED_OVER_CONTEXT",
                encodedLength = ids.Count, deferred = true,
                note = "Over context: not trained in B, not trained at all in A. This is not a zero loss."
            });
            continue;
        }
        scored++;
        var score = Score(model, ids, PromptLength(row));
        scoreRows.Add(new
        {
            arm, phase, row.Id, row.Split, role = Role(row.Split),
            status = "MEASURED",
            encodedLength = ids.Count,
            sourceSha = Hash(Encoding.UTF8.GetBytes(row.Source)),
            score
        });
    }
    watch.Stop();
    return new PanelCost(scored, notScored, watch.Elapsed.TotalMilliseconds,
        GC.GetTotalAllocatedBytes() - allocBefore);
}

// A teacher-forced score of one text. The former fields are kept literally: double,
// Math.Exp/Math.Log, a positive error, the same denominators. The place of the right
// token and the exactness of the answer are added from THE SAME forward pass.
static object Score(LlmModel model, IReadOnlyList<int> ids, int promptTokenCount)
{
    int n = ids.Count - 1, v = model.Config.VocabSize, correct = 0, responseCount = 0;
    double sum = 0, responseSum = 0;
    long rankSum = 0, responseRankSum = 0;
    var responseCorrect = 0;
    var predicted = new int[n];
    var goldRanks = new int[n];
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

        // The full place of the right token among the whole vocabulary, from the same logits.
        var goldLogit = logits[start + ids[t + 1]];
        var above = 0;
        for (int j = 0; j < v; j++) if (logits[start + j] > goldLogit) above++;
        var rank = above + 1;
        predicted[t] = best;
        goldRanks[t] = rank;
        rankSum += rank;

        if (t + 1 >= promptTokenCount)
        {
            responseSum += loss;
            responseCount++;
            responseRankSum += rank;
            if (best == ids[t + 1]) responseCorrect++;
        }
    }
    return new
    {
        targetCount = n, nllSum = sum, nllMean = sum / n,
        correctTokens = correct, tokenAccuracy = (double)correct / n,
        responseTargetCount = responseCount, responseNllSum = responseSum,
        responseNllMean = responseSum / responseCount,
        goldMeanRank = (double)rankSum / n,
        responseGoldMeanRank = responseCount == 0 ? (double?)null : (double)responseRankSum / responseCount,
        responseTop1Correct = responseCorrect,
        teacherForcedResponseExact = responseCount > 0 && responseCorrect == responseCount,
        goldRankByPosition = goldRanks,
        predictedIds = predicted
    };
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
    return Hash(stream.ToArray());
}

static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

public sealed record PanelCost(int Scored, int NotScored, double ElapsedMs, long AllocatedBytes);

public sealed record ProbeRow(string Id, string Split, string FileName, string Source);

public sealed record ProbeSpec(string Domain, ulong AdapterSeed, ModelConfig Model,
    LoraConfig Lora, TrainingConfig Training, ProbeRow[] Train, ProbeRow[] Evaluation);

// The real session factory: one session per arm, the same base and the same tokenizer.
public sealed class FrozenFactory : IIncrementalTrainingSessionFactory
{
    public IncrementalTrainingSession Session { get; }
    private bool used;

    public FrozenFactory(ProbeSpec spec, BpeTokenizer tokenizer, string basePath,
        string baseSha, string tokenizerSha)
    {
        var model = new LlmModel(spec.Model);
        model.LoadCheckpoint(basePath);
        LoraApplicator.ApplySeeded(model, spec.Lora, spec.AdapterSeed, "ingress-probe");
        Session = new IncrementalTrainingSession(model, tokenizer, new Trainer(spec.Training),
            new AdamW(weightDecay: spec.Training.WeightDecay), baseSha, tokenizerSha,
            TrainingSourceProvenance.Identify(spec.Model));
    }

    public OperationResult<IncrementalTrainingSession> Create(string domain)
    {
        if (used) throw new InvalidOperationException("One session per arm.");
        used = true;
        return OperationResult<IncrementalTrainingSession>.Ok(Session);
    }
}

// The chosen training path does not use the session store. An unexpected call is
// an error and not a successful stub.
public sealed class UnusedStorage : ISessionStorage
{
    public Task<OperationResult<bool>> SaveAsync(string id, AgentState state)
        => throw new NotSupportedException();
    public Task<OperationResult<AgentState>> LoadAsync(string id)
        => throw new NotSupportedException();
    public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
        => throw new NotSupportedException();
}
