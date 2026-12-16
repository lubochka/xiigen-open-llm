using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DPO;
using DPO.Models;
using TensorCore.Core;
using TransformerModel;
using TransformerModel.Config;

var sourcePath = ReadArg(args, "--source",
    @"C:\Users\usr01\Documents\xiigen\llm mvp\internal learnin 2\model-led-run-20260508-v1\train-ready-v2\dpo-pairs-merged-v191.jsonl");
var outputRoot = ReadArg(args, "--result-root",
    @"C:\Projects\llm_mvp_core\experiments-v2\INTERNAL-TRAIN-READY-V191\results");
var runId = ReadArg(args, "--run-id", $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}");
var batchSize = ReadIntArg(args, "--batch-size", 16);
var contextLen = ReadIntArg(args, "--context", 128);
var maxRows = ReadIntArg(args, "--max-rows", 0);
var saveEvery = ReadIntArg(args, "--save-every", 25);

var runRoot = Path.Combine(outputRoot, runId);
var checkpointRoot = Path.Combine(runRoot, "checkpoints");
Directory.CreateDirectory(runRoot);
Directory.CreateDirectory(checkpointRoot);

var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
var sourceSha = Sha256File(sourcePath);
var pairs = LoadPairs(sourcePath, maxRows).ToArray();
if (pairs.Length == 0)
    throw new InvalidOperationException($"No trainable pairs loaded from {sourcePath}");

var transformedPath = Path.Combine(runRoot, "dpo-pairs-normalized.jsonl");
await File.WriteAllLinesAsync(
    transformedPath,
    pairs.Select(pair => JsonSerializer.Serialize(new DpoPair
    {
        Prompt = pair.Prompt,
        Chosen = pair.Chosen,
        Rejected = pair.Rejected
    })),
    Encoding.UTF8);

var cfg = new ModelConfig
{
    VocabSize = 2048,
    ContextLen = contextLen,
    HiddenDim = 64,
    NumLayers = 1,
    NumHeads = 4,
    NumKvHeads = 1,
    FfnHiddenDim = 128
};

var policy = new LlmModel(cfg);
var reference = new LlmModel(cfg);
var trainer = new DpoTrainer(policy, reference, checkpointRoot);
var progressPath = Path.Combine(runRoot, "progress.jsonl");
var batchSummaryPath = Path.Combine(runRoot, "batch-summary.jsonl");
var startedAt = DateTimeOffset.Now;
var stopwatch = Stopwatch.StartNew();
var batchSummaries = new List<BatchSummary>();
var process = Process.GetCurrentProcess();

await AppendJsonLineAsync(progressPath, new
{
    Event = "start",
    RunId = runId,
    SourcePath = sourcePath,
    SourceSha256 = sourceSha,
    PairCount = pairs.Length,
    BatchSize = batchSize,
    ContextLen = contextLen,
    StartedAt = startedAt
});

var batches = pairs
    .Select((pair, index) => new { pair, index })
    .GroupBy(item => item.index / batchSize)
    .Select(group => group.Select(item => item.pair).ToArray())
    .ToArray();

for (var batchIndex = 0; batchIndex < batches.Length; batchIndex++)
{
    process.Refresh();
    var batch = batches[batchIndex];
    var cpuBefore = process.TotalProcessorTime;
    var memoryBefore = process.WorkingSet64;
    var diskBefore = DirectorySize(checkpointRoot);
    var batchStopwatch = Stopwatch.StartNew();
    var dpoBatches = batch.Select(pair => ToBatch(pair, cfg.VocabSize, contextLen)).ToArray();
    var metrics = trainer.StepMany(dpoBatches, batchIndex + 1);
    batchStopwatch.Stop();
    process.Refresh();

    if ((batchIndex + 1) % saveEvery == 0 || batchIndex == batches.Length - 1)
        policy.SaveCheckpoint(Path.Combine(checkpointRoot, $"policy_step_{batchIndex + 1:D6}.bin"));

    var summary = new BatchSummary(
        BatchIndex: batchIndex + 1,
        FirstPairId: batch.First().Id,
        LastPairId: batch.Last().Id,
        PairCount: batch.Length,
        ElapsedMs: batchStopwatch.Elapsed.TotalMilliseconds,
        Loss: metrics.Loss,
        ChosenReward: metrics.ChosenReward,
        RejectedReward: metrics.RejectedReward,
        RewardMargin: metrics.RewardMargin,
        Accuracy: metrics.Accuracy,
        CpuPercent: ComputeCpuPercent(cpuBefore, process.TotalProcessorTime, batchStopwatch.Elapsed),
        WorkingSetDeltaMb: BytesToMb(process.WorkingSet64 - memoryBefore),
        CheckpointBytesDelta: DirectorySize(checkpointRoot) - diskBefore,
        CheckpointBytesTotal: DirectorySize(checkpointRoot));

    batchSummaries.Add(summary);
    await AppendJsonLineAsync(batchSummaryPath, summary);
    await AppendJsonLineAsync(progressPath, new
    {
        Event = "batch_complete",
        summary.BatchIndex,
        summary.PairCount,
        summary.FirstPairId,
        summary.LastPairId,
        summary.ElapsedMs,
        summary.Loss,
        summary.Accuracy,
        summary.RewardMargin,
        CompletedAt = DateTimeOffset.Now
    });
}

stopwatch.Stop();
var completedAt = DateTimeOffset.Now;
var runSummary = new RunSummary(
    RunId: runId,
    SourcePath: sourcePath,
    SourceSha256: sourceSha,
    TransformedDpoPath: transformedPath,
    ResultRoot: runRoot,
    CheckpointRoot: checkpointRoot,
    StartedAt: startedAt,
    CompletedAt: completedAt,
    PairCount: pairs.Length,
    BatchSize: batchSize,
    BatchCount: batches.Length,
    ContextLen: contextLen,
    VocabSize: cfg.VocabSize,
    TotalElapsedMs: stopwatch.Elapsed.TotalMilliseconds,
    AverageLoss: batchSummaries.Average(batch => batch.Loss),
    FinalLoss: batchSummaries.Last().Loss,
    AverageAccuracy: batchSummaries.Average(batch => batch.Accuracy),
    FinalAccuracy: batchSummaries.Last().Accuracy,
    AverageRewardMargin: batchSummaries.Average(batch => batch.RewardMargin),
    FinalRewardMargin: batchSummaries.Last().RewardMargin,
    CheckpointBytesTotal: DirectorySize(checkpointRoot));

await File.WriteAllTextAsync(Path.Combine(runRoot, "internal-train-ready-dpo-summary.json"), JsonSerializer.Serialize(runSummary, jsonOptions), Encoding.UTF8);
WriteMarkdownSummary(Path.Combine(runRoot, "internal-train-ready-dpo-summary.md"), runSummary, batchSummaries);
await AppendJsonLineAsync(progressPath, new { Event = "complete", runSummary.PairCount, runSummary.BatchCount, runSummary.TotalElapsedMs, CompletedAt = completedAt });

Console.WriteLine($"RunId: {runId}");
Console.WriteLine($"Pairs: {runSummary.PairCount}");
Console.WriteLine($"Batches: {runSummary.BatchCount}");
Console.WriteLine($"Final loss: {runSummary.FinalLoss:0.000000}");
Console.WriteLine($"Final accuracy: {runSummary.FinalAccuracy:0.000}");
Console.WriteLine($"Result root: {runRoot}");

static IEnumerable<SourcePair> LoadPairs(string path, int maxRows)
{
    var count = 0;
    foreach (var line in File.ReadLines(path))
    {
        if (string.IsNullOrWhiteSpace(line))
            continue;

        using var doc = JsonDocument.Parse(line);
        var root = doc.RootElement;
        var id = ReadString(root, "id", $"row-{count + 1:D6}");
        var prompt = ReadString(root, "prompt", ReadString(root, "a_side", ""));
        var chosen = ReadString(root, "chosen", "");
        var rejected = ReadString(root, "rejected", "");
        if (string.IsNullOrWhiteSpace(prompt) || string.IsNullOrWhiteSpace(chosen) || string.IsNullOrWhiteSpace(rejected))
            continue;

        yield return new SourcePair(id, prompt, chosen, rejected);
        count++;
        if (maxRows > 0 && count >= maxRows)
            yield break;
    }
}

static DpoBatch ToBatch(SourcePair pair, int vocabSize, int contextLen)
{
    var chosen = Tokenize($"{pair.Prompt}\n\nChosen:\n{pair.Chosen}", vocabSize, contextLen);
    var rejected = Tokenize($"{pair.Prompt}\n\nRejected:\n{pair.Rejected}", vocabSize, contextLen);
    return new DpoBatch
    {
        ChosenIds = new Tensor(chosen.Ids, new TensorShape(1, contextLen)),
        RejectedIds = new Tensor(rejected.Ids, new TensorShape(1, contextLen)),
        ChosenMask = new Tensor(chosen.Mask, new TensorShape(1, contextLen)),
        RejectedMask = new Tensor(rejected.Mask, new TensorShape(1, contextLen))
    };
}

static TokenizedText Tokenize(string text, int vocabSize, int contextLen)
{
    var tokens = RegexLikeWords(text)
        .Select(token => 1 + (StableHash(token) % (vocabSize - 1)))
        .Take(contextLen)
        .ToArray();
    if (tokens.Length < 2)
        tokens = [1, 2];

    var ids = new float[contextLen];
    var mask = new float[contextLen];
    var length = Math.Min(tokens.Length, contextLen);
    for (var i = 0; i < length; i++)
    {
        ids[i] = tokens[i];
        mask[i] = 1f;
    }

    return new TokenizedText(ids, mask);
}

static IEnumerable<string> RegexLikeWords(string text)
{
    var builder = new StringBuilder();
    foreach (var ch in text)
    {
        if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')
        {
            builder.Append(char.ToLowerInvariant(ch));
            continue;
        }

        if (builder.Length > 0)
        {
            yield return builder.ToString();
            builder.Clear();
        }
    }

    if (builder.Length > 0)
        yield return builder.ToString();
}

static int StableHash(string value)
{
    var hash = 2166136261u;
    foreach (var ch in value)
    {
        hash ^= ch;
        hash *= 16777619u;
    }

    return (int)(hash & 0x7fffffff);
}

static string ReadString(JsonElement root, string name, string fallback)
{
    return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString() ?? fallback
        : fallback;
}

static string ReadArg(string[] args, string name, string defaultValue)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : defaultValue;
}

static int ReadIntArg(string[] args, string name, int defaultValue)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var value)
        ? value
        : defaultValue;
}

static string Sha256File(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream));
}

static double ComputeCpuPercent(TimeSpan before, TimeSpan after, TimeSpan elapsed)
{
    if (elapsed.TotalMilliseconds <= 0)
        return 0;
    return Math.Max(0, (after - before).TotalMilliseconds / elapsed.TotalMilliseconds / Math.Max(1, Environment.ProcessorCount) * 100.0);
}

static double BytesToMb(long bytes) => bytes / 1024.0 / 1024.0;

static long DirectorySize(string path)
{
    if (!Directory.Exists(path))
        return 0;
    return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length);
}

static Task AppendJsonLineAsync(string path, object value)
{
    return File.AppendAllTextAsync(path, JsonSerializer.Serialize(value) + Environment.NewLine, Encoding.UTF8);
}

static void WriteMarkdownSummary(string path, RunSummary summary, IReadOnlyList<BatchSummary> batches)
{
    using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
    writer.WriteLine("# Internal Train Ready DPO Run");
    writer.WriteLine();
    writer.WriteLine($"- Run id: `{summary.RunId}`");
    writer.WriteLine($"- Source: `{summary.SourcePath}`");
    writer.WriteLine($"- Source SHA256: `{summary.SourceSha256}`");
    writer.WriteLine($"- Pairs: {summary.PairCount}");
    writer.WriteLine($"- Batches: {summary.BatchCount}");
    writer.WriteLine($"- Batch size: {summary.BatchSize}");
    writer.WriteLine($"- Context len: {summary.ContextLen}");
    writer.WriteLine($"- Result root: `{summary.ResultRoot}`");
    writer.WriteLine($"- Checkpoint root: `{summary.CheckpointRoot}`");
    writer.WriteLine($"- Total elapsed ms: {summary.TotalElapsedMs:0.0}");
    writer.WriteLine($"- Final loss: {summary.FinalLoss:0.000000}");
    writer.WriteLine($"- Final accuracy: {summary.FinalAccuracy:0.000}");
    writer.WriteLine($"- Final reward margin: {summary.FinalRewardMargin:0.000000}");
    writer.WriteLine();
    writer.WriteLine("## Batches");
    writer.WriteLine("| Batch | Pairs | Loss | Accuracy | Reward margin | Elapsed ms | First | Last |");
    writer.WriteLine("|---:|---:|---:|---:|---:|---:|---|---|");
    foreach (var batch in batches)
        writer.WriteLine($"| {batch.BatchIndex} | {batch.PairCount} | {batch.Loss:0.000000} | {batch.Accuracy:0.000} | {batch.RewardMargin:0.000000} | {batch.ElapsedMs:0.0} | {batch.FirstPairId} | {batch.LastPairId} |");
}

public sealed record SourcePair(string Id, string Prompt, string Chosen, string Rejected);
public sealed record TokenizedText(float[] Ids, float[] Mask);

public sealed record BatchSummary(
    int BatchIndex,
    string FirstPairId,
    string LastPairId,
    int PairCount,
    double ElapsedMs,
    double Loss,
    double ChosenReward,
    double RejectedReward,
    double RewardMargin,
    double Accuracy,
    double CpuPercent,
    double WorkingSetDeltaMb,
    long CheckpointBytesDelta,
    long CheckpointBytesTotal);

public sealed record RunSummary(
    string RunId,
    string SourcePath,
    string SourceSha256,
    string TransformedDpoPath,
    string ResultRoot,
    string CheckpointRoot,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    int PairCount,
    int BatchSize,
    int BatchCount,
    int ContextLen,
    int VocabSize,
    double TotalElapsedMs,
    double AverageLoss,
    double FinalLoss,
    double AverageAccuracy,
    double FinalAccuracy,
    double AverageRewardMargin,
    double FinalRewardMargin,
    long CheckpointBytesTotal);
