// The program of the experiment "the admission of a row that is too long before an unchanged further training"
// (N63-INGRESS-LENGTH-LEARNED-01).
// Both arms start from ONE accepted trained parent, the one that
// the parent adoption experiment produced. The only difference between the arms: arm A feeds
// the trainer the whole list, including the row that does not fit into the model's window;
// arm B sifts it out before the call and honestly records it as deferred.
// The trainer itself, the optimizer, the vocabulary, the data and the order do not change.
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

var json = new JsonSerializerOptions { WriteIndented = true };

string Argument(string name)
{
    var index = Array.IndexOf(args, name);
    if (index < 0 || index + 1 >= args.Length)
        throw new ArgumentException("Missing argument " + name);
    return args[index + 1];
}

var arm = Argument("--arm");
if (arm != "A" && arm != "B") throw new ArgumentException("Arm must be A or B.");
var armOut = Path.GetFullPath(Argument("--out"));

// ── The ownership is checked before any access to the model and to the choice of the parent ──
var resultsRoot = Directory.GetParent(armOut)!.FullName;
var hostRoot = Directory.GetParent(resultsRoot)!.FullName;
var ownerNonce = Environment.GetEnvironmentVariable("N63IL_OWNER_NONCE");
if (string.IsNullOrWhiteSpace(ownerNonce))
    throw new InvalidOperationException("OWNER_REQUIRED: no inherited nonce.");
// The name of the claim file is passed by the shell: the second measurement after the correction
// works under its own claim and does not touch the claim of the first.
var claimName = Array.IndexOf(args, "--claim") >= 0 ? Argument("--claim") : "execution.claim";
using (var claim = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(hostRoot, claimName))))
{
    var root = claim.RootElement;
    if (root.GetProperty("ownerNonce").GetString() != ownerNonce)
        throw new InvalidOperationException("OWNER_REQUIRED: nonce mismatch.");
    using var owner = Process.GetProcessById(root.GetProperty("processId").GetInt32());
    if (owner.HasExited) throw new InvalidOperationException("OWNER_REQUIRED: owner is not running.");
}

Directory.CreateDirectory(armOut);
// The issue mark of the arm is created before the first access to the model and to the choice of the parent.
using (var trainingClaim = new FileStream(Path.Combine(armOut, "training.claim"),
    FileMode.CreateNew, FileAccess.Write, FileShare.None))
{
    var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
    {
        arm, ownerNonce, processId = Environment.ProcessId,
        utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
    }, json));
    trainingClaim.Write(payload);
    trainingClaim.Flush(flushToDisk: true);
}

static string Hash(byte[] bytes) =>
    Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

// ── The precondition: the repair of the choice of the accepted parent must be confirmed ──
const string ParentRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/repos/B";
const string ParentHandoff = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/accepted-parent-handoff.json";
const string ParentStatus = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/status.json";

void Fail(string code, string message, object? extra = null)
{
    File.WriteAllBytes(Path.Combine(armOut, "status.json"),
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            arm, execution_status = "STOPPED_BEFORE_TRAIN",
            learning_validity = "NOT_EVALUATED", hypothesis_status = "OPEN",
            code, message, extra
        }, json));
    Console.WriteLine($"N63IL_ARM_{arm}_STOPPED {code}");
    Environment.Exit(3);
}

if (!File.Exists(ParentStatus) || !File.Exists(ParentHandoff))
    Fail("PARENT_REPAIR_NOT_VERIFIED", "Parent status or handoff is missing.");
using (var status = JsonDocument.Parse(File.ReadAllBytes(ParentStatus)))
{
    if (status.RootElement.GetProperty("technicalStatus").GetString() != "COMPLETED"
        || !status.RootElement.GetProperty("handoffReady").GetBoolean())
        Fail("PARENT_REPAIR_NOT_VERIFIED", "Parent repair is not completed.");
}

// The bytes of the accepted bundle are compared with the assigned receipts before the loading.
var bundleRoot = Path.Combine(ParentRoot,
    "training-artifacts/models/code-documentation/sft/rp01-ingress-h16/v1/checkpoints/000002");
var bundleWeights = Path.Combine(bundleRoot, "weights.bin");
var bundleOptimizer = Path.Combine(bundleRoot, "optimizer.bin");
if (!File.Exists(bundleWeights) || !File.Exists(bundleOptimizer))
    Fail("PARENT_REPAIR_NOT_VERIFIED", "Accepted bundle payload is missing.");
var weightsBytes = File.ReadAllBytes(bundleWeights);
var optimizerBytes = File.ReadAllBytes(bundleOptimizer);
if (weightsBytes.Length != 43500
    || Hash(weightsBytes) != "ba8ec8c20250bc431da4bf9993ff22c508422cd7224b5c57cec33ce7b98c6e0e")
    Fail("SOURCE_OR_DEPENDENCY_DRIFT", "Accepted weights do not match the assigned receipt.");
if (optimizerBytes.Length != 1112
    || Hash(optimizerBytes) != "603cf13423f7c6ae5af073a4ea824f49009175b145ce551f6c1b5cf59b66842a")
    Fail("SOURCE_OR_DEPENDENCY_DRIFT", "Accepted optimizer does not match the assigned receipt.");

// ── The assigned trained start: chosen by the repaired finder ────────────────
var startResult = SftAcceptedParent.PrepareStartLatest(
    Path.GetFullPath(ParentRoot), Path.GetFullPath(ParentHandoff), default);
if (!startResult.IsSuccess || startResult.Value is null)
    Fail("PARENT_REPAIR_NOT_VERIFIED",
        startResult.ErrorCode + " " + startResult.ErrorMessage);
var start = startResult.Value!;
if (start.AcceptedOrdinal != 2 || start.OptimizerStep != 1000)
    Fail("PARENT_STATE_MISMATCH", $"ordinal {start.AcceptedOrdinal}, step {start.OptimizerStep}");

AdamWParameterBinding[] Bindings(LlmModel m) => m.GetCheckpointParameterEntries()
    .Select(e => new AdamWParameterBinding(e.Key, e.Parameter)).ToArray();

// The check of the transfer of the moments is not limited to the boolean "the import passed":
// the names, the dimensions, each bit of both moments and the step number are compared.
var importedState = AdamWPortableState.FromBytes(optimizerBytes);
var exportedState = start.Optimizer.ExportPortableState(Bindings(start.Model));
if (importedState is null || exportedState.Step != 1000
    || exportedState.Entries.Count != importedState.Entries.Count)
    Fail("PARENT_STATE_MISMATCH", "Optimizer shape or step differs from the accepted bundle.");
else
{
    var before = importedState.Entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
    var after = exportedState.Entries.OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
    for (var i = 0; i < before.Length; i++)
    {
        if (!StringComparer.Ordinal.Equals(before[i].Key, after[i].Key)
            || !before[i].Dimensions.SequenceEqual(after[i].Dimensions))
            Fail("PARENT_STATE_MISMATCH", "Optimizer keys or shapes differ.");
        for (var s = 0; s < before[i].FirstMoment.Count; s++)
            if (BitConverter.SingleToInt32Bits(before[i].FirstMoment[s])
                    != BitConverter.SingleToInt32Bits(after[i].FirstMoment[s])
                || BitConverter.SingleToInt32Bits(before[i].SecondMoment[s])
                    != BitConverter.SingleToInt32Bits(after[i].SecondMoment[s]))
                Fail("PARENT_STATE_MISMATCH", "Optimizer moment bits differ.");
    }
}

// ── The pinned input of the experiment ───────────────────────────────────────
var fixtureBytes = File.ReadAllBytes(Path.Combine(hostRoot, "fixtures/ingress-length.json"));
using var fixture = JsonDocument.Parse(fixtureBytes);
var domain = fixture.RootElement.GetProperty("Domain").GetString()!;
var fixtureRows = new List<(string Id, string Split, string FileName, string Source)>();
foreach (var section in new[] { "Train", "Evaluation" })
    foreach (var row in fixture.RootElement.GetProperty(section).EnumerateArray())
        fixtureRows.Add((
            row.GetProperty("Id").GetString()!,
            row.GetProperty("Split").GetString()!,
            row.GetProperty("FileName").GetString()!,
            row.GetProperty("Source").GetString()!));

string Text(string file, string source) => "// file: " + file + "\n" + source;
int PromptLength(string file) => start.Tokenizer.Encode("// file: " + file).Count;

var trainRows = fixtureRows.Where(r => r.Split.StartsWith("TRAIN", StringComparison.Ordinal)).ToArray();
var one = trainRows.Single(r => r.FileName == "One.cs");
var two = trainRows.Single(r => r.FileName == "Two.cs");
var longRow = trainRows.Single(r => r.FileName == "Long.cs");

// The lengths are checked before the training: the short ones must fit, the long one must not.
var contextLimit = start.Model.Config.ContextLen + 1;
var lengths = trainRows.ToDictionary(r => r.FileName,
    r => start.Tokenizer.Encode(Text(r.FileName, r.Source)).Count, StringComparer.Ordinal);
if (lengths["One.cs"] > contextLimit || lengths["Two.cs"] > contextLimit
    || lengths["Long.cs"] <= contextLimit)
    Fail("FIXTURE_TOKENIZATION_MISMATCH",
        $"One {lengths["One.cs"]}, Two {lengths["Two.cs"]}, Long {lengths["Long.cs"]}, limit {contextLimit}");

// ── The logical list of lessons is the same for both arms ───────────────────
// A hundred repetitions of the triple [One, Two, Long] in this order, three hundred records.
// The repetition number is kept next to the row: the native training passport
// requires the source identifier to be unique within one call,
// so the seventh presentation of the same text must differ from the first.
// The content of the lesson does not change in this; only the presentation number differs.
var schedule = new List<(string Id, string Split, string FileName, string Source, int Repetition)>();
for (var repetition = 0; repetition < 100; repetition++)
{
    schedule.Add((one.Id, one.Split, one.FileName, one.Source, repetition));
    schedule.Add((two.Id, two.Split, two.FileName, two.Source, repetition));
    schedule.Add((longRow.Id, longRow.Split, longRow.FileName, longRow.Source, repetition));
}

// The only difference between the arms: arm B applies the admission by length before the trainer.
var admitted = arm == "A"
    ? schedule
    : schedule.Where(r => {
        var n = start.Tokenizer.Encode(Text(r.FileName, r.Source)).Count;
        return n >= 2 && n <= 65;
    }).ToList();

var deferred = schedule.Count - admitted.Count;

var examples = admitted.Select(r => new TrainingExample(
    "// file: " + r.FileName,
    r.Source,
    domain,
    1.0,
    DateTimeOffset.Parse("2026-10-20T00:00:00Z", CultureInfo.InvariantCulture),
    TrainingSourceProvenance.CreateSourceId(
        "fixture/" + r.FileName + "#" + r.Repetition.ToString(CultureInfo.InvariantCulture),
        r.Source))).ToArray();

File.WriteAllBytes(Path.Combine(armOut, "admission-plan.json"),
    JsonSerializer.SerializeToUtf8Bytes(new
    {
        arm,
        scheduleEntries = schedule.Count,
        uniqueTexts = schedule.Select(r => r.Id).Distinct(StringComparer.Ordinal).Count(),
        uniqueSourceIds = examples.Select(e => e.SourceId!).Distinct(StringComparer.Ordinal).Count(),
        admittedEntries = admitted.Count,
        deferredEntries = deferred,
        deferredFile = arm == "A" ? null : "Long.cs",
        admissionRule = arm == "A"
            ? "нет: весь список подаётся обучателю целиком"
            : "2 <= длина в знаках <= 65, проверяется до вызова обучателя",
        encodedLengths = lengths
    }, json));

// ── The composition of the session: exactly the one assigned by the card ────
var factory = new AcceptedParentFactory(start);
var stateBefore = StateHash(start.Model);
var panelBefore = Panel("before");
if (StateHash(start.Model) != stateBefore)
    throw new InvalidOperationException("Scorer mutated state.");

var trainer = new IncrementalTrainer(new UnusedStorage(), factory,
    Path.Combine(armOut, "adapters"),
    new LoraConfig { Rank = 2, Alpha = 4f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] });

// The measured interval is only the call of the trainer.
using var process = Process.GetCurrentProcess();
process.Refresh();
var cpuBefore = process.TotalProcessorTime;
var allocBefore = GC.GetTotalAllocatedBytes();
var clock = Stopwatch.StartNew();
var trained = trainer.TrainAsync(domain, examples, Array.Empty<DpoPair>()).GetAwaiter().GetResult();
clock.Stop();
var allocated = GC.GetTotalAllocatedBytes() - allocBefore;
process.Refresh();
var cpuMs = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;

var stateAfter = StateHash(start.Model);
var panelAfter = Panel("after");
if (StateHash(start.Model) != stateAfter)
    throw new InvalidOperationException("Scorer mutated state.");
var stepAfter = start.Optimizer.ExportPortableState(Bindings(start.Model)).Step;

File.WriteAllBytes(Path.Combine(armOut, "arm-result.json"),
    JsonSerializer.SerializeToUtf8Bytes(new
    {
        arm,
        parent = new
        {
            acceptedOrdinal = start.AcceptedOrdinal,
            optimizerStepAtStart = start.OptimizerStep,
            manifestSha256 = start.ParentManifestSha256,
            weightsSha256 = start.WeightsSha256,
            tokenizerSha256 = start.TokenizerSha256,
            modelStateSha256 = start.ModelStateSha256
        },
        admission = new { scheduled = schedule.Count, admitted = admitted.Count, deferred },
        training = new
        {
            succeeded = trained.IsSuccess,
            errorCode = trained.ErrorCode,
            errorMessage = trained.ErrorMessage,
            adapterPath = trained.Value?.AdapterPath,
            optimizerStepBefore = 1000,
            optimizerStepAfter = stepAfter,
            updatesPerformed = stepAfter - 1000
        },
        state = new { before = stateBefore, after = stateAfter, changed = stateBefore != stateAfter },
        cost = new
        {
            trainElapsedMs = clock.Elapsed.TotalMilliseconds,
            trainCpuMs = cpuMs,
            trainAllocatedBytes = allocated,
            peakWorkingSetBytes = process.PeakWorkingSet64
        },
        panelBefore,
        panelAfter,
        optimizerAfter = Portable(start.Optimizer.ExportPortableState(Bindings(start.Model))),
        utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
    }, json));

Console.WriteLine(
    $"N63IL_ARM_{arm}_DONE admitted={admitted.Count} deferred={deferred} " +
    $"trainOk={trained.IsSuccess} code={trained.ErrorCode} step=1000->{stepAfter} " +
    $"stateChanged={stateBefore != stateAfter}");

object Portable(AdamWPortableState state) => new
{
    formatVersion = state.FormatVersion,
    step = state.Step,
    entries = state.Entries.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => new
    {
        key = e.Key,
        dimensions = e.Dimensions.ToArray(),
        firstMomentBits = e.FirstMoment.Select(BitConverter.SingleToInt32Bits).ToArray(),
        secondMomentBits = e.SecondMoment.Select(BitConverter.SingleToInt32Bits).ToArray()
    }).ToArray()
};

// ── The panel: five measured rows; the long one is not scored but marked ────
object Panel(string phase)
{
    var measured = new List<object>();
    var skipped = new List<object>();
    double trainNll = 0, trainRank = 0;
    int trainCount = 0, trainCorrect = 0, trainTargets = 0, trainExact = 0;
    foreach (var (id, split, file, source) in fixtureRows)
    {
        var ids = start.Tokenizer.Encode(Text(file, source));
        if (ids.Count < 2 || ids.Count > contextLimit)
        {
            // This is not a zero error: the row is simply not scored.
            skipped.Add(new
            {
                id, split, file, encodedLength = ids.Count,
                status = "NOT_SCORED_CONTEXT_EXCEEDED",
                note = "Строка не помещается в окно модели: её нельзя ни обучать, ни читать."
            });
            continue;
        }
        var score = Score(start.Model, ids, PromptLength(file));
        measured.Add(new { id, split, file, encodedLength = ids.Count, score });
        if (split != "TRAIN") continue;
        trainCount++;
        trainNll += score.ResponseNllMean;
        trainRank += score.ResponseGoldMeanRank;
        trainCorrect += score.ResponseTop1Correct;
        trainTargets += score.ResponseTargetCount;
        if (score.TeacherForcedResponseExact) trainExact++;
    }
    return new
    {
        phase,
        measuredRows = measured.Count,
        notScoredRows = skipped.Count,
        trainResponseNllMean = trainCount == 0 ? 0 : trainNll / trainCount,
        trainResponseGoldMeanRank = trainCount == 0 ? 0 : trainRank / trainCount,
        trainResponseCorrectTokens = trainCorrect,
        trainResponseTargets = trainTargets,
        trainRowsWithExactResponse = trainExact,
        rows = measured.ToArray(),
        notScored = skipped.ToArray()
    };
}

static ScoreResult Score(LlmModel model, IReadOnlyList<int> ids, int promptTokenCount)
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
        int offset = t * v, best = 0;
        for (int j = 1; j < v; j++) if (logits[offset + j] > logits[offset + best]) best = j;
        double maximum = logits[offset + best], expSum = 0;
        for (int j = 0; j < v; j++) expSum += Math.Exp(logits[offset + j] - maximum);
        double loss = maximum + Math.Log(expSum) - logits[offset + ids[t + 1]];
        if (!double.IsFinite(loss)) throw new InvalidOperationException("Nonfinite score.");
        sum += loss;
        if (best == ids[t + 1]) correct++;
        var goldLogit = logits[offset + ids[t + 1]];
        var above = 0;
        for (int j = 0; j < v; j++) if (logits[offset + j] > goldLogit) above++;
        predicted[t] = best;
        goldRanks[t] = above + 1;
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
        responseCorrect, responseCount > 0 && responseCorrect == responseCount,
        goldRanks, predicted);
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
    return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
}

public sealed record ScoreResult(
    int TargetCount, double NllMean, int CorrectTokens, double TokenAccuracy,
    int ResponseTargetCount, double ResponseNllMean,
    double GoldMeanRank, double ResponseGoldMeanRank,
    int ResponseTop1Correct, bool TeacherForcedResponseExact,
    int[] GoldRankByPosition, int[] PredictedIds);

// The real session factory: it gives out exactly the session assembled from the accepted
// parent, and exactly once. It does not create a new optimizer after the transfer.
public sealed class AcceptedParentFactory : IIncrementalTrainingSessionFactory
{
    public IncrementalTrainingSession Session { get; }
    private bool used;

    public AcceptedParentFactory(SftStartedState start)
    {
        Session = new IncrementalTrainingSession(
            start.Model, start.Tokenizer, new Trainer(start.TrainingConfig), start.Optimizer,
            start.WeightsSha256, start.TokenizerSha256,
            TrainingSourceProvenance.Identify(start.Model.Config));
    }

    public OperationResult<IncrementalTrainingSession> Create(string domain)
    {
        if (used) throw new InvalidOperationException("One session per arm.");
        used = true;
        return OperationResult<IncrementalTrainingSession>.Ok(Session);
    }
}

// The chosen training path does not use the session store. An unexpected call is
// an error and not a silent stub.
public sealed class UnusedStorage : ISessionStorage
{
    public Task<OperationResult<bool>> SaveAsync(string id, AgentState state)
        => throw new NotSupportedException();
    public Task<OperationResult<AgentState>> LoadAsync(string id)
        => throw new NotSupportedException();
    public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
        => throw new NotSupportedException();
}
