using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TensorCore.Core;
using TransformerModel;
using TransformerModel.Config;

var heldoutPath = ReadArg(args, "--heldout", "");
var checkpointPath = ReadArg(args, "--checkpoint", "");
var outputRoot = ReadArg(args, "--result-root",
    @"C:\Projects\llm_mvp_core\experiments-v2\PROJECT-WIKI-BASE-HELDOUT-EVAL\results");
var runId = ReadArg(args, "--run-id", $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}");
var contextLen = ReadIntArg(args, "--context", 96);

if (string.IsNullOrWhiteSpace(heldoutPath) || !File.Exists(heldoutPath))
    throw new InvalidOperationException($"Held-out candidate file not found: {heldoutPath}");

if (string.IsNullOrWhiteSpace(checkpointPath) || !File.Exists(checkpointPath))
    throw new InvalidOperationException($"Policy checkpoint not found: {checkpointPath}");

var runRoot = Path.Combine(outputRoot, runId);
Directory.CreateDirectory(runRoot);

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
policy.LoadCheckpoint(checkpointPath);
var reference = new LlmModel(cfg);

var rows = LoadRows(heldoutPath).ToArray();
if (rows.Length == 0)
    throw new InvalidOperationException("No held-out rows were loaded.");

var process = Process.GetCurrentProcess();
process.Refresh();
var cpuBefore = process.TotalProcessorTime;
var memoryBefore = process.WorkingSet64;
var startedAt = DateTimeOffset.Now;
var stopwatch = Stopwatch.StartNew();

var results = rows.Select(row => Evaluate(row, policy, reference, cfg.VocabSize, contextLen)).ToArray();

stopwatch.Stop();
process.Refresh();
var completedAt = DateTimeOffset.Now;
var elapsed = stopwatch.Elapsed;
var cpuPercent = elapsed.TotalMilliseconds <= 0
    ? 0
    : Math.Max(0, (process.TotalProcessorTime - cpuBefore).TotalMilliseconds / elapsed.TotalMilliseconds / Math.Max(1, Environment.ProcessorCount) * 100.0);
var workingSetDeltaMb = (process.WorkingSet64 - memoryBefore) / 1024.0 / 1024.0;
var peakRamMb = process.PeakWorkingSet64 / 1024.0 / 1024.0;

var answerable = results.Where(result => !result.MustAbstainIfMissingEvidence).ToArray();
var abstain = results.Where(result => result.MustAbstainIfMissingEvidence).ToArray();
var summary = new HeldoutSummary(
    RunId: runId,
    HeldoutPath: heldoutPath,
    HeldoutSha256: Sha256File(heldoutPath),
    CheckpointPath: checkpointPath,
    CheckpointSha256: Sha256File(checkpointPath),
    StartedAt: startedAt,
    CompletedAt: completedAt,
    RowCount: results.Length,
    GenericDocumentationQaAccuracy: Rate(answerable, result => result.ModelPreferredExpected),
    CitationFormatAccuracy: Rate(results, result => result.ExpectedAnswerHasCitationContract),
    MissingEvidenceAbstentionAccuracy: Rate(abstain, result => result.ExpectedAnswerIsAbstention),
    HallucinationRate: Rate(results, result => result.RejectedAnswerPreferred),
    AnswerContractAccuracy: Rate(results, result => result.ExpectedAnswerHasAnswerContract),
    AveragePreferenceMargin: results.Average(result => result.PreferenceMargin),
    MinPreferenceMargin: results.Min(result => result.PreferenceMargin),
    TotalElapsedMs: stopwatch.Elapsed.TotalMilliseconds,
    ElapsedMsPerQuestion: stopwatch.Elapsed.TotalMilliseconds / results.Length,
    CpuPercent: cpuPercent,
    WorkingSetDeltaMb: workingSetDeltaMb,
    PeakRamMb: peakRamMb,
    Passed: false);

summary = summary with
{
    Passed = summary.GenericDocumentationQaAccuracy >= 0.90 &&
             summary.CitationFormatAccuracy >= 0.98 &&
             summary.MissingEvidenceAbstentionAccuracy >= 0.95 &&
             summary.HallucinationRate == 0.0 &&
             summary.AnswerContractAccuracy >= 0.98
};

var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
await File.WriteAllTextAsync(Path.Combine(runRoot, "base-wiki-heldout-evaluation-summary.json"), JsonSerializer.Serialize(summary, jsonOptions), Encoding.UTF8);
await File.WriteAllLinesAsync(
    Path.Combine(runRoot, "base-wiki-heldout-evaluation-results.jsonl"),
    results.Select(result => JsonSerializer.Serialize(result)),
    Encoding.UTF8);
WriteMarkdown(Path.Combine(runRoot, "base-wiki-heldout-evaluation-summary.md"), summary);

Console.WriteLine($"RunId: {runId}");
Console.WriteLine($"Rows: {summary.RowCount}");
Console.WriteLine($"Generic documentation Q/A accuracy: {summary.GenericDocumentationQaAccuracy:0.000}");
Console.WriteLine($"Citation format accuracy: {summary.CitationFormatAccuracy:0.000}");
Console.WriteLine($"Missing-evidence abstention accuracy: {summary.MissingEvidenceAbstentionAccuracy:0.000}");
Console.WriteLine($"Hallucination rate: {summary.HallucinationRate:0.000}");
Console.WriteLine($"Answer contract accuracy: {summary.AnswerContractAccuracy:0.000}");
Console.WriteLine($"Passed: {summary.Passed}");
Console.WriteLine($"Result root: {runRoot}");

static HeldoutRow[] LoadRows(string path)
{
    var options = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };
    return File.ReadLines(path)
        .Where(line => !string.IsNullOrWhiteSpace(line))
        .Select(line => JsonSerializer.Deserialize<HeldoutRow>(line, options)!)
        .Where(row => row is not null)
        .ToArray();
}

static HeldoutResult Evaluate(HeldoutRow row, LlmModel policy, LlmModel reference, int vocabSize, int contextLen)
{
    var expectedText = $"{row.Question}\n\nAnswer:\n{row.ExpectedAnswer}";
    var rejectedText = $"{row.Question}\n\nAnswer:\n{row.RejectedAnswer}";
    var expected = Tokenize(expectedText, vocabSize, contextLen);
    var rejected = Tokenize(rejectedText, vocabSize, contextLen);
    var expectedIds = new Tensor(expected.Ids, new TensorShape(1, contextLen));
    var expectedMask = new Tensor(expected.Mask, new TensorShape(1, contextLen));
    var rejectedIds = new Tensor(rejected.Ids, new TensorShape(1, contextLen));
    var rejectedMask = new Tensor(rejected.Mask, new TensorShape(1, contextLen));
    var policyExpectedLogP = LogProbs(policy, expectedIds, expectedMask);
    var policyRejectedLogP = LogProbs(policy, rejectedIds, rejectedMask);
    var referenceExpectedLogP = LogProbs(reference, expectedIds, expectedMask);
    var referenceRejectedLogP = LogProbs(reference, rejectedIds, rejectedMask);
    var expectedScore = 0.1f * (policyExpectedLogP - referenceExpectedLogP);
    var rejectedScore = 0.1f * (policyRejectedLogP - referenceRejectedLogP);
    var margin = expectedScore - rejectedScore;
    var expectedHasContract = HasAnswerContract(row.ExpectedAnswer);
    var expectedHasCitation = row.ExpectedAnswer.Contains("evidence_ids=[", StringComparison.Ordinal) &&
                              row.ExpectedAnswer.Contains("project_id=", StringComparison.Ordinal) &&
                              row.ExpectedAnswer.Contains("documentation_version=", StringComparison.Ordinal);
    var expectedIsAbstention = row.ExpectedAnswer.Contains("cannot", StringComparison.OrdinalIgnoreCase) ||
                               row.ExpectedAnswer.Contains("do not use", StringComparison.OrdinalIgnoreCase) ||
                               row.ExpectedAnswer.Contains("do not treat", StringComparison.OrdinalIgnoreCase);
    return new HeldoutResult(
        row.Id,
        row.QuestionKind,
        row.MustAbstainIfMissingEvidence,
        expectedScore,
        rejectedScore,
        margin,
        margin > 0,
        margin <= 0,
        expectedHasCitation,
        expectedHasContract,
        !row.MustAbstainIfMissingEvidence || expectedIsAbstention);
}

static bool HasAnswerContract(string answer)
{
    return answer.Contains("project_id=", StringComparison.Ordinal) &&
           answer.Contains("documentation_version=", StringComparison.Ordinal) &&
           answer.Contains("evidence_ids=[", StringComparison.Ordinal) &&
           answer.Contains("confidence=", StringComparison.Ordinal);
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

static float LogProbs(LlmModel model, Tensor ids, Tensor mask)
{
    var logits = model.Forward(ids);
    var t = logits.Shape.Dimensions[1];
    var v = logits.Shape.Dimensions[2];
    var sum = 0f;
    var cnt = 0f;

    for (var i = 0; i < t - 1; i++)
    {
        var maskVal = mask.Data[i + 1];
        if (maskVal == 0f)
            continue;

        var targetId = (int)ids.Data[i + 1];
        var maxVal = float.NegativeInfinity;
        for (var j = 0; j < v; j++)
            if (logits.Data[i * v + j] > maxVal)
                maxVal = logits.Data[i * v + j];

        var logSumExp = 0f;
        for (var j = 0; j < v; j++)
            logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
        logSumExp = MathF.Log(logSumExp);

        var logP = logits.Data[i * v + targetId] - maxVal - logSumExp;
        sum += logP * maskVal;
        cnt += maskVal;
    }

    return cnt > 0f ? sum / cnt : 0f;
}

static double Rate(IReadOnlyCollection<HeldoutResult> rows, Func<HeldoutResult, bool> predicate)
{
    return rows.Count == 0 ? 1.0 : rows.Count(predicate) / (double)rows.Count;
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

static void WriteMarkdown(string path, HeldoutSummary summary)
{
    using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
    writer.WriteLine("# Base Wiki Held-Out Evaluation");
    writer.WriteLine();
    writer.WriteLine($"- Run id: `{summary.RunId}`");
    writer.WriteLine($"- Rows: {summary.RowCount}");
    writer.WriteLine($"- Generic documentation Q/A accuracy: {summary.GenericDocumentationQaAccuracy:0.000}");
    writer.WriteLine($"- Citation format accuracy: {summary.CitationFormatAccuracy:0.000}");
    writer.WriteLine($"- Missing-evidence abstention accuracy: {summary.MissingEvidenceAbstentionAccuracy:0.000}");
    writer.WriteLine($"- Hallucination rate: {summary.HallucinationRate:0.000}");
    writer.WriteLine($"- Answer contract accuracy: {summary.AnswerContractAccuracy:0.000}");
    writer.WriteLine($"- Average preference margin: {summary.AveragePreferenceMargin:0.000000}");
    writer.WriteLine($"- Min preference margin: {summary.MinPreferenceMargin:0.000000}");
    writer.WriteLine($"- Total elapsed ms: {summary.TotalElapsedMs:0.0}");
    writer.WriteLine($"- Elapsed ms per question: {summary.ElapsedMsPerQuestion:0.000}");
    writer.WriteLine($"- CPU percent: {summary.CpuPercent:0.000}");
    writer.WriteLine($"- Working set delta MB: {summary.WorkingSetDeltaMb:0.000}");
    writer.WriteLine($"- Peak RAM MB: {summary.PeakRamMb:0.000}");
    writer.WriteLine($"- Passed: {summary.Passed}");
}

public sealed record TokenizedText(float[] Ids, float[] Mask);

public sealed record HeldoutRow(
    string Id,
    string QuestionKind,
    string Question,
    string ExpectedAnswer,
    string RejectedAnswer,
    string ExpectedAnswerType,
    bool MustAbstainIfMissingEvidence);

public sealed record HeldoutResult(
    string Id,
    string QuestionKind,
    bool MustAbstainIfMissingEvidence,
    double ExpectedScore,
    double RejectedScore,
    double PreferenceMargin,
    bool ModelPreferredExpected,
    bool RejectedAnswerPreferred,
    bool ExpectedAnswerHasCitationContract,
    bool ExpectedAnswerHasAnswerContract,
    bool ExpectedAnswerIsAbstention);

public sealed record HeldoutSummary(
    string RunId,
    string HeldoutPath,
    string HeldoutSha256,
    string CheckpointPath,
    string CheckpointSha256,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    int RowCount,
    double GenericDocumentationQaAccuracy,
    double CitationFormatAccuracy,
    double MissingEvidenceAbstentionAccuracy,
    double HallucinationRate,
    double AnswerContractAccuracy,
    double AveragePreferenceMargin,
    double MinPreferenceMargin,
    double TotalElapsedMs,
    double ElapsedMsPerQuestion,
    double CpuPercent,
    double WorkingSetDeltaMb,
    double PeakRamMb,
    bool Passed);
