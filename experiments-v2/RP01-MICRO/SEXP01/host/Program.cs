// The program of the experiment "keep the exponent between the two loops of the backward
// pass of real supervised training" (SFT-EXP-REUSE-01).
// The only factor lives in a private method of the backward pass of the training
// loop and is substituted by the build of the arm itself and not by this shell.
// The start of both arms is one and the same accepted trained parent; the shell does not
// look for it and does not load it directly but asks the module of the accepted parent.
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
if (arm != "A" && arm != "B")
    throw new ArgumentException("Only A or B are allowed.");
var studyPath = Path.GetFullPath(Argument("--study"));
var ownerNonce = Argument("--owner-nonce");

// ── Ownership is checked before the first access to the model ─────────────────────
using var studyDocument = JsonDocument.Parse(File.ReadAllBytes(studyPath));
var study = studyDocument.RootElement;
var hostRoot = study.GetProperty("hostRoot").GetString()!;
var resultsRoot = study.GetProperty("resultsRoot").GetString()!;
// The path is normalized: the native root check accepts only the canonical notation.
var parentRepository = Path.GetFullPath(study.GetProperty("parentRepository").GetString()!);
var parentHandoff = Path.GetFullPath(study.GetProperty("parentHandoff").GetString()!);
if (study.GetProperty("ownerNonce").GetString() != ownerNonce)
    throw new InvalidOperationException("OWNER_REQUIRED: study nonce mismatch.");
using (var rootClaim = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(hostRoot, "execution.claim"))))
{
    if (rootClaim.RootElement.GetProperty("ownerNonce").GetString() != ownerNonce
        || rootClaim.RootElement.GetProperty("resultsRoot").GetString() != resultsRoot)
        throw new InvalidOperationException("OWNER_REQUIRED: root claim mismatch.");
    // The owning shell must be alive: the arm does not appoint itself its own owner.
    var ownerProcessId = rootClaim.RootElement.GetProperty("processId").GetInt32();
    using var owner = Process.GetProcessById(ownerProcessId);
    if (owner.HasExited)
        throw new InvalidOperationException("OWNER_REQUIRED: wrapper is not running.");
}

var armDirectory = Path.Combine(resultsRoot, arm);
Directory.CreateDirectory(armDirectory);

// The claim of the arm is created before the start is requested, the model is built and any panel runs.
using (var trainingClaim = new FileStream(
    Path.Combine(armDirectory, "training.claim"),
    FileMode.CreateNew, FileAccess.Write, FileShare.None))
{
    var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
    {
        ownerNonce, arm, processId = Environment.ProcessId,
        utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
    }, json));
    trainingClaim.Write(payload);
    trainingClaim.Flush(flushToDisk: true);
}

// ── The data of the experiment: two training rows, two examination rows and a control ──
var rows = new[]
{
    ("train-one", "TRAIN", "One.cs", "static int One()=>1;"),
    ("train-two", "TRAIN", "Two.cs", "static int Two()=>2;"),
    ("heldout-three", "EXAM", "Three.cs", "static int Three()=>3;"),
    ("heldout-four", "EXAM", "Four.cs", "static int Four()=>4;"),
    ("control-branch", "CONTROL", "Pos.cs", "static bool Pos(int n)=>n>0;")
};
string Text(string file, string source) => "// file: " + file + "\n" + source;

var process = Process.GetCurrentProcess();
var loadWatch = Stopwatch.StartNew();
var loadCpuBefore = process.TotalProcessorTime;
var loadAllocBefore = GC.GetTotalAllocatedBytes(false);

// ── The start: the accepted trained parent found by the module itself ─────────────
var startResult = SftAcceptedParent.PrepareStartLatest(parentRepository, parentHandoff, default);
if (!startResult.IsSuccess || startResult.Value is null)
    throw new InvalidOperationException(
        "START failed: " + startResult.ErrorCode + " " + startResult.ErrorMessage);
var start = startResult.Value;

loadWatch.Stop();
var loadCpuMs = (process.TotalProcessorTime - loadCpuBefore).TotalMilliseconds;
var loadAllocBytes = GC.GetTotalAllocatedBytes(false) - loadAllocBefore;

// The marks of the start assigned by the card are checked before any training.
if (start.AcceptedOrdinal != 2 || start.OptimizerStep != 1000)
    throw new InvalidOperationException("START_RECEIPT_MISMATCH: ordinal or step.");
if (start.ModelStateSha256 != "db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386")
    throw new InvalidOperationException("START_RECEIPT_MISMATCH: model state hash.");

// The snapshot of the randomness cursors is taken by the shell itself: the internal helper
// of the accepted parent's module is private, and the module must not be changed: it is a byte-for-byte
// copy of the prerequisite experiment that was actually performed.
byte[] CaptureRng(int randomStateStep)
{
    var lora = new LoraConfig { Rank = 2, Alpha = 4f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
    var authority = new LoraPairRandomSeedAuthority(
        20261020UL, "restore-minimal-set", "restore-minimal-set");
    var topology = LoraRandomStateIdentity.ComputeTopologySha256(start.Model.Config, lora, authority);
    var loraSha = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, authority);
    var snapshot = start.Model.CaptureRandomState(topology, loraSha, randomStateStep);
    return JsonSerializer.SerializeToUtf8Bytes(new
    {
        formatVersion = snapshot.FormatVersion,
        algorithm = snapshot.Algorithm,
        topologySha256 = snapshot.TopologySha256,
        loraConfigurationSha256 = snapshot.LoraConfigurationSha256,
        randomStateStep = snapshot.RandomStateStep,
        entries = snapshot.Entries.Select(e => new
        {
            adapterKey = e.AdapterKey,
            streamDomain = e.StreamDomain,
            initializationSeed = e.InitializationSeed.ToString(CultureInfo.InvariantCulture),
            dropoutSeed = e.DropoutSeed.ToString(CultureInfo.InvariantCulture),
            consumedCursor = e.ConsumedCursor.ToString(CultureInfo.InvariantCulture)
        }).ToArray()
    }, json);
}

AdamWParameterBinding[] Bindings() => start.Model.GetCheckpointParameterEntries()
    .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter)).ToArray();

string StateHash()
{
    using var stream = new MemoryStream();
    using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        foreach (var entry in start.Model.GetCheckpointParameterEntries()
            .OrderBy(e => e.Key, StringComparer.Ordinal))
        {
            writer.Write(entry.Key);
            writer.Write(entry.Parameter.Value.Data.Length);
            foreach (var value in entry.Parameter.Value.Data)
                writer.Write(BitConverter.SingleToInt32Bits(value));
        }
    return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
}

// ── Saving the state: an independent write of every file, then a check ────────────
var saveWatch = Stopwatch.StartNew();
var writeReceipts = new List<object>();

void SaveState(string stage)
{
    // The weights are written into a stream owned by the caller: replacing the file is forbidden.
    var weightsPath = Path.Combine(armDirectory, stage + ".weights.bin");
    try
    {
        using (var stream = new FileStream(
            weightsPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        {
            stream.SetLength(0);
            stream.Position = 0;
            start.Model.SaveCheckpointToStream(stream);
            stream.Flush(flushToDisk: true);
            // The check of the format and the shape goes over the same stream, from the beginning.
            stream.Position = 0;
            var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(
                stream, start.Model.Config,
                new FullCheckpointLoraTopology(2, ["q_proj", "v_proj"]),
                maximumArtifactBytes: 1048576);
            writeReceipts.Add(new
            {
                stage, file = Path.GetFileName(weightsPath), written = true,
                validated = checkedArtifact.IsSuccess && checkedArtifact.Value == true,
                bytes = stream.Length
            });
        }
    }
    catch (Exception exception)
    {
        writeReceipts.Add(new { stage, file = Path.GetFileName(weightsPath), written = false, error = exception.Message });
    }

    var optimizerPath = Path.Combine(armDirectory, stage + ".optimizer.bin");
    try
    {
        var bytes = start.Optimizer.ExportPortableState(Bindings()).ToBytes();
        using var stream = new FileStream(
            optimizerPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
        writeReceipts.Add(new { stage, file = Path.GetFileName(optimizerPath), written = true, bytes = bytes.Length });
    }
    catch (Exception exception)
    {
        writeReceipts.Add(new { stage, file = Path.GetFileName(optimizerPath), written = false, error = exception.Message });
    }

    var rngPath = Path.Combine(armDirectory, stage + ".rng.json");
    try
    {
        var bytes = CaptureRng(start.Optimizer.ExportPortableState(Bindings()).Step);
        using var stream = new FileStream(
            rngPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
        writeReceipts.Add(new { stage, file = Path.GetFileName(rngPath), written = true, bytes = bytes.Length });
    }
    catch (Exception exception)
    {
        writeReceipts.Add(new { stage, file = Path.GetFileName(rngPath), written = false, error = exception.Message });
    }
}

// ── Readings before training ──────────────────────────────────────────────────────
SaveState("before");
var optimizerBefore = start.Optimizer.ExportPortableState(Bindings());
var stateHashBefore = StateHash();
var panelBefore = Panel();
saveWatch.Stop();

// ── Four real updates: One, Two, One, Two ─────────────────────────────────────────
var sequences = new[]
{
    start.Tokenizer.Encode(Text(rows[0].Item3, rows[0].Item4)).ToArray(),
    start.Tokenizer.Encode(Text(rows[1].Item3, rows[1].Item4)).ToArray()
};
var trainer = new Trainer(start.TrainingConfig);
var losses = new List<float>();
var steps = new List<object>();

var trainWatch = Stopwatch.StartNew();
var trainCpuBefore = process.TotalProcessorTime;
var trainAllocBefore = GC.GetTotalAllocatedBytes(false);
var trainGcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };

foreach (var index in new[] { 0, 1, 0, 1 })
{
    // Every update is measured as a whole; nested intervals are not added up.
    var stepWatch = Stopwatch.StartNew();
    var stepCpuBefore = process.TotalProcessorTime;
    var stepAllocBefore = GC.GetTotalAllocatedBytes(false);
    var loss = trainer.TrainSupervisedNextTokenStep(
        start.Model, start.Optimizer, sequences[index], weight: 1f);
    stepWatch.Stop();
    losses.Add(loss);
    steps.Add(new
    {
        lesson = rows[index].Item1,
        loss,
        elapsedMs = stepWatch.Elapsed.TotalMilliseconds,
        cpuMs = (process.TotalProcessorTime - stepCpuBefore).TotalMilliseconds,
        allocatedBytes = GC.GetTotalAllocatedBytes(false) - stepAllocBefore
    });
}

trainWatch.Stop();
var trainCpuMs = (process.TotalProcessorTime - trainCpuBefore).TotalMilliseconds;
var trainAllocBytes = GC.GetTotalAllocatedBytes(false) - trainAllocBefore;
var trainGcAfter = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };

// ── Readings after training ───────────────────────────────────────────────────────
var readWatch = Stopwatch.StartNew();
var panelAfter = Panel();
SaveState("after");
var optimizerAfter = start.Optimizer.ExportPortableState(Bindings());
var stateHashAfter = StateHash();
readWatch.Stop();
process.Refresh();

// ── Saving the raw readings of the arm ────────────────────────────────────────────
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

var trainerAssembly = typeof(Trainer).Assembly;
var result = new
{
    arm,
    ownerNonce,
    factorAssembly = new
    {
        location = trainerAssembly.Location,
        moduleVersionId = trainerAssembly.ManifestModule.ModuleVersionId.ToString(),
        assemblyName = trainerAssembly.GetName().FullName
    },
    start = new
    {
        acceptedOrdinal = start.AcceptedOrdinal,
        optimizerStep = start.OptimizerStep,
        parentManifestPath = start.ParentManifestPath,
        parentManifestSha256 = start.ParentManifestSha256,
        weightsSha256 = start.WeightsSha256,
        tokenizerSha256 = start.TokenizerSha256,
        modelStateSha256 = start.ModelStateSha256
    },
    stateHashBefore,
    stateHashAfter,
    optimizerStepBefore = optimizerBefore.Step,
    optimizerStepAfter = optimizerAfter.Step,
    onlineLosses = losses.ToArray(),
    onlineLossBits = losses.Select(BitConverter.SingleToInt32Bits).ToArray(),
    panelBefore,
    panelAfter,
    optimizerBefore = Portable(optimizerBefore),
    optimizerAfter = Portable(optimizerAfter),
    cost = new
    {
        trainElapsedMs = trainWatch.Elapsed.TotalMilliseconds,
        trainCpuMs,
        trainAllocatedBytes = trainAllocBytes,
        trainGcCollections = new[]
        {
            trainGcAfter[0] - trainGcBefore[0],
            trainGcAfter[1] - trainGcBefore[1],
            trainGcAfter[2] - trainGcBefore[2]
        },
        steps = steps.ToArray(),
        loadElapsedMs = loadWatch.Elapsed.TotalMilliseconds,
        loadCpuMs,
        loadAllocatedBytes = loadAllocBytes,
        saveBeforeElapsedMs = saveWatch.Elapsed.TotalMilliseconds,
        readoutAfterElapsedMs = readWatch.Elapsed.TotalMilliseconds,
        peakWorkingSetBytes = process.PeakWorkingSet64,
        privateMemoryBytes = process.PrivateMemorySize64
    },
    writeReceipts = writeReceipts.ToArray(),
    budget = new
    {
        updates = 4, trainingForward = 4, backward = 4, scoringForward = 10
    },
    utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
};

File.WriteAllBytes(Path.Combine(armDirectory, "arm-result.json"),
    JsonSerializer.SerializeToUtf8Bytes(result, json));

Console.WriteLine(
    $"SEXP01_ARM_{arm}_DONE ordinal={start.AcceptedOrdinal} step={optimizerBefore.Step}->{optimizerAfter.Step} " +
    $"trainMs={trainWatch.Elapsed.TotalMilliseconds:F3} alloc={trainAllocBytes}");

// ── Taking the readings: one forward pass per row, the mask only on the answer ────
object Panel()
{
    var scored = new List<object>();
    double trainNll = 0, trainRank = 0;
    int trainCount = 0, trainAnyCorrect = 0, trainExact = 0, trainCorrectTokens = 0, trainTargets = 0;
    foreach (var (id, role, file, source) in rows)
    {
        var ids = start.Tokenizer.Encode(Text(file, source));
        var prefix = start.Tokenizer.Encode("// file: " + file + "\n").Count;
        var score = Score(start.Model, ids, prefix);
        scored.Add(new
        {
            id, role, encodedLength = ids.Count, prefixLength = prefix,
            score.TargetCount, score.NllMean, score.CorrectTokens, score.TokenAccuracy,
            score.ResponseTargetCount, score.ResponseNllMean, score.GoldMeanRank,
            score.ResponseGoldMeanRank, score.ResponseTop1Correct,
            score.TeacherForcedResponseExact, score.ResponseRanks, score.ResponseTop1Ids
        });
        if (role != "TRAIN") continue;
        trainCount++;
        trainNll += score.ResponseNllMean;
        trainRank += score.ResponseGoldMeanRank;
        trainCorrectTokens += score.ResponseTop1Correct;
        trainTargets += score.ResponseTargetCount;
        if (score.ResponseTop1Correct > 0) trainAnyCorrect++;
        if (score.TeacherForcedResponseExact) trainExact++;
    }
    return new
    {
        trainResponseNllMean = trainNll / trainCount,
        trainResponseGoldMeanRank = trainRank / trainCount,
        trainRowsWithAnyCorrectResponseToken = trainAnyCorrect,
        trainRowsWithExactResponse = trainExact,
        trainResponseCorrectTokens = trainCorrectTokens,
        trainResponseTargets = trainTargets,
        rows = scored.ToArray()
    };
}

static ScoreResult Score(LlmModel model, IReadOnlyList<int> ids, int promptTokenCount)
{
    int n = ids.Count - 1, v = model.Config.VocabSize, correct = 0, responseCount = 0;
    double sum = 0, responseSum = 0;
    long rankSum = 0, responseRankSum = 0;
    var responseCorrect = 0;
    var responseRanks = new List<int>();
    var responseTop1 = new List<int>();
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
            responseRanks.Add(above + 1);
            responseTop1.Add(best);
            if (best == ids[t + 1]) responseCorrect++;
        }
    }
    return new ScoreResult(n, sum / n, correct, (double)correct / n,
        responseCount, responseSum / responseCount,
        (double)rankSum / n, (double)responseRankSum / responseCount,
        responseCorrect, responseCount > 0 && responseCorrect == responseCount,
        responseRanks.ToArray(), responseTop1.ToArray());
}

public sealed record ScoreResult(
    int TargetCount, double NllMean, int CorrectTokens, double TokenAccuracy,
    int ResponseTargetCount, double ResponseNllMean,
    double GoldMeanRank, double ResponseGoldMeanRank,
    int ResponseTop1Correct, bool TeacherForcedResponseExact,
    int[] ResponseRanks, int[] ResponseTop1Ids);
