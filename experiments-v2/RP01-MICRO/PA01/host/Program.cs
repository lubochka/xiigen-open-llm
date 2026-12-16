// The program of the experiment "adoption of a trained parent" (PARENT-ADOPTION-01).
// The only factor: in arm A the checked candidate stays pending, and
// the search chooses the untrained base; in arm B the same candidate is accepted as the second
// bundle, and the same search chooses the already trained state.
// There are exactly four updates of training here, two per arm; the historical 1000
// are not repeated, they come inside the accepted snapshot.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ContinuousLearning;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop;
using TransformerModel;

var json = new JsonSerializerOptions { WriteIndented = true };

// ── Parsing the command ──────────────────────────────────────────────────────
string Argument(string name)
{
    var index = Array.IndexOf(args, name);
    if (index < 0 || index + 1 >= args.Length)
        throw new ArgumentException("Missing argument " + name);
    return args[index + 1];
}

var studyPath = Path.GetFullPath(Argument("--study"));
var ownerNonce = Argument("--owner-nonce");

// ── The check of ownership before any access to the model ────────────────────
using var studyDocument = JsonDocument.Parse(File.ReadAllBytes(studyPath));
var study = studyDocument.RootElement;
var hostRoot = study.GetProperty("hostRoot").GetString()!;
var resultsRoot = study.GetProperty("resultsRoot").GetString()!;
var donorDirectory = study.GetProperty("donorDirectory").GetString()!;
if (study.GetProperty("ownerNonce").GetString() != ownerNonce)
    throw new InvalidOperationException("OWNER_REQUIRED: study nonce mismatch.");

var claimPath = Path.Combine(hostRoot, "execution.claim");
using (var rootClaim = JsonDocument.Parse(File.ReadAllBytes(claimPath)))
{
    // The root claim of ownership is the only source of the right to this attempt.
    if (rootClaim.RootElement.GetProperty("ownerNonce").GetString() != ownerNonce
        || rootClaim.RootElement.GetProperty("hostRoot").GetString() != hostRoot
        || rootClaim.RootElement.GetProperty("resultsRoot").GetString() != resultsRoot)
        throw new InvalidOperationException("OWNER_REQUIRED: root claim mismatch.");
}

// The exclusive claim of the run is created before the first build of the model.
var studyClaimPath = Path.Combine(resultsRoot, "study.claim");
using (var studyClaim = new FileStream(
    studyClaimPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
{
    var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
    {
        ownerNonce,
        processId = Environment.ProcessId,
        utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
    }, json));
    studyClaim.Write(payload);
    studyClaim.Flush(flushToDisk: true);
}

// ── The data of the experiment ───────────────────────────────────────────────
var rows = new[]
{
    ("train-one", "TRAIN", "One.cs", "static int One()=>1;"),
    ("train-two", "TRAIN", "Two.cs", "static int Two()=>2;"),
    ("heldout-three", "EXAM", "Three.cs", "static int Three()=>3;"),
    ("heldout-four", "EXAM", "Four.cs", "static int Four()=>4;"),
    ("control-branch", "CONTROL", "Pos.cs", "static bool Pos(int n)=>n>0;")
};
string Text(string file, string source) => "// file: " + file + "\n" + source;

// ── Private roots similar to a repository ────────────────────────────────────
var solutionBytes = File.ReadAllBytes(study.GetProperty("solutionSentinel").GetString()!);
string PrepareRepositoryRoot(string arm)
{
    // The path is normalized: the native root check requires the canonical notation.
    var root = Path.GetFullPath(Path.Combine(hostRoot, "repos", arm));
    Directory.CreateDirectory(root);
    // The native root check requires exactly these three signs.
    Directory.CreateDirectory(Path.Combine(root, "14.ContinuousLearning"));
    Directory.CreateDirectory(Path.Combine(root, "11.DPO"));
    var sentinel = Path.Combine(root, "LlmFromScratch.sln");
    if (!File.Exists(sentinel))
    {
        using var stream = new FileStream(
            sentinel, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(solutionBytes);
        stream.Flush(flushToDisk: true);
    }
    return root;
}

var rootA = PrepareRepositoryRoot("A");
var rootB = PrepareRepositoryRoot("B");
Directory.CreateDirectory(Path.Combine(resultsRoot, "common"));
Directory.CreateDirectory(Path.Combine(resultsRoot, "A"));
Directory.CreateDirectory(Path.Combine(resultsRoot, "B"));

var statusPath = Path.Combine(resultsRoot, "status.json");
var handoffPath = Path.Combine(resultsRoot, "accepted-parent-handoff.json");

T Unwrap<T>(AgentInfrastructure.OperationResult<T> result, string stage)
{
    if (!result.IsSuccess || result.Value is null)
        throw new InvalidOperationException(stage + " failed: " + result.ErrorCode + " " + result.ErrorMessage);
    return result.Value;
}

// ── The common part: the base, then the checked candidate in both roots ──────
var baseline = SftBaselineSnapshot.CreateBaseline();
var baselineA = Unwrap(SftAcceptedParent.PublishInitialBaseline(rootA, baseline, default), "baseline A");
var baselineB = Unwrap(SftAcceptedParent.PublishInitialBaseline(rootB, baseline, default), "baseline B");
var candidateA = Unwrap(SftAcceptedParent.ImportReviewedCandidate(rootA, donorDirectory, default), "import A");
var candidateB = Unwrap(SftAcceptedParent.ImportReviewedCandidate(rootB, donorDirectory, default), "import B");

File.WriteAllBytes(Path.Combine(resultsRoot, "common", "baseline-and-candidate.json"),
    JsonSerializer.SerializeToUtf8Bytes(new
    {
        baselinePublishedIdentically =
            baselineA.WeightsSha256 == baselineB.WeightsSha256
            && baselineA.ModelStateSha256 == baselineB.ModelStateSha256,
        baselineOrdinal = baselineA.AcceptedOrdinal,
        baselineModelStateSha256 = baselineA.ModelStateSha256,
        baselineOptimizerStep = baselineA.OptimizerStep,
        candidateImportedIdentically =
            candidateA.ModelStateSha256 == candidateB.ModelStateSha256,
        candidateModelStateSha256 = candidateA.ModelStateSha256,
        candidateOptimizerStep = candidateA.OptimizerStep,
        candidateDirectoryA = candidateA.CandidateDirectory,
        candidateDirectoryB = candidateB.CandidateDirectory
    }, json));

// The panel of the candidate is computed exactly once and is not recomputed further on.
var preAcceptanceStart = Unwrap(
    SftAcceptedParent.PrepareStartLatest(rootB, null, default), "probe before acceptance");
if (preAcceptanceStart.AcceptedOrdinal != 1)
    throw new InvalidOperationException("Discovery must still select the baseline before acceptance.");
var preAcceptancePanel = Panel(preAcceptanceStart.Model, preAcceptanceStart.Tokenizer);
File.WriteAllBytes(Path.Combine(resultsRoot, "common", "pre-acceptance-discovery-panel.json"),
    JsonSerializer.SerializeToUtf8Bytes(preAcceptancePanel, json));

// ── Arm A: the candidate stays pending ───────────────────────────────────────
var armA = RunArm("A", rootA, acceptCandidate: false, candidateA);
// ── Arm B: the same candidate is accepted ────────────────────────────────────
var armB = RunArm("B", rootB, acceptCandidate: true, candidateB);

// ── The receipt for the next experiment and the final state ──────────────────
var technicalStatus = armA.SelectedOrdinal == 1 && armB.SelectedOrdinal == 2
    && armB.OptimizerStepAtStart == 1000 && armA.OptimizerStepAtStart == 0
    ? "COMPLETED" : "INCOMPLETE";
File.WriteAllBytes(statusPath, JsonSerializer.SerializeToUtf8Bytes(new
{
    experiment = "PARENT-ADOPTION-01",
    technicalStatus,
    handoffReady = technicalStatus == "COMPLETED" && File.Exists(handoffPath),
    ownerNonce,
    armA,
    armB,
    singleFactor = "B принял проверенного кандидата вторым комплектом; A оставил его ожидающим",
    discoverySelectedDifferentParents = armA.SelectedOrdinal != armB.SelectedOrdinal,
    utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
}, json));

Console.WriteLine(
    $"PA01_DONE status={technicalStatus} A.ordinal={armA.SelectedOrdinal} step={armA.OptimizerStepAtStart} " +
    $"B.ordinal={armB.SelectedOrdinal} step={armB.OptimizerStepAtStart}");

// ── One arm as a whole ───────────────────────────────────────────────────────
ArmResult RunArm(string arm, string repositoryRoot, bool acceptCandidate, VerifiedSftCandidate candidate)
{
    var armDirectory = Path.Combine(resultsRoot, arm);
    // A separate claim on the training of this arm comes before the model is built and the panel runs.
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

    SftAcceptedReceipt? accepted = null;
    if (acceptCandidate)
        accepted = Unwrap(
            SftAcceptedParent.PublishAccepted(repositoryRoot, candidate, default), arm + " accept");

    // The search does not receive a number assigned in advance: it chooses itself.
    var start = Unwrap(
        SftAcceptedParent.PrepareStartLatest(repositoryRoot, null, default), arm + " start");

    // The receipt for the next experiment is written before the training of arm B continues.
    if (acceptCandidate)
    {
        using var handoff = new FileStream(
            handoffPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            consumer = "N63-INGRESS-LENGTH-LEARNED-01",
            snapshotStatus = "FROZEN_BEFORE_PARENT_CONTINUATION",
            repositoryRoot,
            acceptedOrdinal = start.AcceptedOrdinal,
            manifestPath = start.ParentManifestPath,
            manifestSha256 = start.ParentManifestSha256,
            weightsSha256 = start.WeightsSha256,
            tokenizerSha256 = start.TokenizerSha256,
            modelStateSha256 = start.ModelStateSha256,
            optimizerStep = start.OptimizerStep,
            localUpdates = 0,
            moduleFileSha256 = Convert.ToHexString(SHA256.HashData(
                File.ReadAllBytes(Path.Combine(hostRoot, "host", "SftAcceptedParent.cs"))))
                .ToLowerInvariant(),
            utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        }, json);
        handoff.Write(payload);
        handoff.Flush(flushToDisk: true);
    }

    var before = Panel(start.Model, start.Tokenizer);
    var trainer = new Trainer(start.TrainingConfig);
    var losses = new List<float>();
    // Exactly two real updates: first the first row, then the second.
    foreach (var index in new[] { 0, 1 })
    {
        var ids = start.Tokenizer.Encode(Text(rows[index].Item3, rows[index].Item4)).ToArray();
        losses.Add(trainer.TrainSupervisedNextTokenStep(start.Model, start.Optimizer, ids, weight: 1f));
    }
    var after = Panel(start.Model, start.Tokenizer);
    var stepAfter = start.Optimizer.ExportPortableState(
        start.Model.GetCheckpointParameterEntries()
            .Select(e => new TrainingLoop.Optimizers.AdamWParameterBinding(e.Key, e.Parameter))
            .ToArray()).Step;

    var result = new ArmResult(
        arm, accepted?.AcceptedOrdinal, start.AcceptedOrdinal, start.OptimizerStep, stepAfter,
        start.ParentManifestSha256, start.ModelStateSha256, losses.ToArray(), before, after);
    File.WriteAllBytes(Path.Combine(armDirectory, "arm-result.json"),
        JsonSerializer.SerializeToUtf8Bytes(result, json));
    return result;
}

// ── Taking the readings: one forward pass per row, the mask only on the answer ──
PanelResult Panel(LlmModel model, BpeTokenizer tokenizer)
{
    var scored = new List<RowResult>();
    double trainNll = 0, trainRank = 0;
    int trainCount = 0, trainAnyCorrect = 0, trainExact = 0;
    foreach (var (id, role, file, source) in rows)
    {
        var ids = tokenizer.Encode(Text(file, source));
        var score = Score(model, ids, tokenizer.Encode("// file: " + file + "\n").Count);
        scored.Add(new RowResult(id, role, ids.Count, score));
        if (role != "TRAIN") continue;
        trainCount++;
        trainNll += score.ResponseNllMean;
        trainRank += score.ResponseGoldMeanRank;
        if (score.ResponseTop1Correct > 0) trainAnyCorrect++;
        if (score.TeacherForcedResponseExact) trainExact++;
    }
    return new PanelResult(trainNll / trainCount, trainRank / trainCount,
        trainAnyCorrect, trainExact, scored.ToArray());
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

public sealed record ArmResult(
    string Arm, int? PublishedOrdinal, int SelectedOrdinal, int OptimizerStepAtStart,
    int OptimizerStepAfter, string ParentManifestSha256, string ModelStateSha256,
    float[] OnlineLosses, PanelResult Before, PanelResult After);
