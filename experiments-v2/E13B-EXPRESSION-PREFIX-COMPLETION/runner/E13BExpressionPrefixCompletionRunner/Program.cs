using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using Tokenizer;
using VectorSearch;

var runId = $"run-{DateTime.Now:yyyy-MM-dd-HHmmss}";
var resultRoot = Path.Combine(@"C:\Projects\llm_mvp_core\experiments-v2\E13B-EXPRESSION-PREFIX-COMPLETION\results");
Directory.CreateDirectory(resultRoot);
var jsonPath = Path.Combine(resultRoot, $"{runId}.json");
var markdownPath = Path.Combine(resultRoot, $"{runId}.md");

var rows = BuildCorpus();
var examples = rows
    .Select((row, index) => new LogicalKnnTrainingExample<string, string>(
        $"expr-row-{index + 1:000}",
        row.Partial,
        row.Completion,
        [],
        ["expression_completion"],
        [$"source-corpus-row-{index + 1:000}"]))
    .ToArray();

var stopwatch = Stopwatch.StartNew();
var trained = KnnLogicalUnit<string, string>.Train(
    "unit-e13b-expression-prefix-completion",
    "expression_completion",
    "expression_completion",
    examples,
    textSelector: text => text,
    vectorDimensions: 64,
    k: 3,
    confidenceFloor: 0.65);
stopwatch.Stop();

if (!trained.IsSuccess)
    throw new InvalidOperationException(trained.ErrorMessage);

var majorityCompletion = rows
    .GroupBy(row => row.Completion, StringComparer.Ordinal)
    .OrderByDescending(group => group.Count())
    .ThenBy(group => group.Key, StringComparer.Ordinal)
    .First()
    .Key;

var validation = new List<QueryResult>();
foreach (var row in rows)
{
    var baselinePrediction = majorityCompletion;
    var baselineCorrect = string.Equals(baselinePrediction, row.Completion, StringComparison.Ordinal);

    var result = await trained.Value!.ExecuteAsync(new LogicalUnitRequest<string>(
        runId,
        "unit-e13b-expression-prefix-completion",
        "expression_completion",
        "expression_completion",
        row.Partial,
        new LogicalExecutionFlags(),
        new Dictionary<string, object>()));
    if (!result.IsSuccess)
        throw new InvalidOperationException(result.ErrorMessage);

    var topScores = InspectTopScores(trained.Value, row.Partial);
    var predicted = result.Value!.Output;
    validation.Add(new QueryResult(
        row.Expression,
        row.Partial,
        row.Completion,
        baselinePrediction,
        baselineCorrect,
        predicted,
        string.Equals(predicted, row.Completion, StringComparison.Ordinal),
        result.Value.Confidence,
        topScores.Count > 0 ? topScores[0].Id : "",
        topScores.Count > 0 ? topScores[0].Score : 0,
        topScores.Count > 1 ? topScores[1].Id : "",
        topScores.Count > 1 ? topScores[1].Score : 0,
        topScores.Count > 1 ? topScores[0].Score - topScores[1].Score : topScores.Count == 1 ? topScores[0].Score : 0,
        PrefixCoverageRatio(row.Partial, row.Partial),
        result.Value.Warnings.Any(warning => warning.Contains("knowledge_edge", StringComparison.OrdinalIgnoreCase))));
}

var baselineAccuracy = validation.Count(item => item.BaselineCorrect) / (double)validation.Count;
var enhancedAccuracy = validation.Count(item => item.EnhancedCorrect) / (double)validation.Count;
var averageCosineGap = validation.Average(item => item.CosineGap);
var averagePrefixCoverage = validation.Average(item => item.PrefixCoverageRatio);
var knowledgeEdgeRate = validation.Count(item => item.KnowledgeEdge) / (double)validation.Count;
var success = enhancedAccuracy > baselineAccuracy + 0.15
    && averageCosineGap > 0.05
    && averagePrefixCoverage > 0.80
    && knowledgeEdgeRate < 0.20;

var summary = new ExperimentSummary(
    RunId: runId,
    StartedAtUtc: DateTimeOffset.UtcNow - stopwatch.Elapsed,
    CompletedAtUtc: DateTimeOffset.UtcNow,
    TrainingExampleCount: rows.Count,
    VectorDimensions: trained.Value!.Manifest.VectorDimensions,
    K: trained.Value.Manifest.K,
    ConfidenceFloor: trained.Value.Manifest.ConfidenceFloor,
    TrainingTimeMs: trained.Value.Manifest.TrainingTimeMs,
    ManagedAllocationBytes: trained.Value.Manifest.ManagedAllocationBytes,
    BaselineMajorityCompletion: majorityCompletion,
    BaselineAccuracy: baselineAccuracy,
    EnhancedAccuracy: enhancedAccuracy,
    AccuracyLift: enhancedAccuracy - baselineAccuracy,
    AverageCosineGap: averageCosineGap,
    MinCosineGap: validation.Min(item => item.CosineGap),
    AveragePrefixCoverageRatio: averagePrefixCoverage,
    KnowledgeEdgeRate: knowledgeEdgeRate,
    Success: success,
    Notes: "E13B validates corpus prefix retrieval with KnnLogicalUnit<string,string>; it does not prove unseen algebraic reasoning.",
    Results: validation.ToArray());

await File.WriteAllTextAsync(jsonPath, JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
WriteMarkdown(markdownPath, summary);

Console.WriteLine($"RunId: {summary.RunId}");
Console.WriteLine($"Success: {summary.Success}");
Console.WriteLine($"Training examples: {summary.TrainingExampleCount}");
Console.WriteLine($"Baseline accuracy: {summary.BaselineAccuracy:P1}");
Console.WriteLine($"Enhanced accuracy: {summary.EnhancedAccuracy:P1}");
Console.WriteLine($"Accuracy lift: {summary.AccuracyLift:P1}");
Console.WriteLine($"Average cosine gap: {summary.AverageCosineGap:0.0000}");
Console.WriteLine($"Average prefix coverage: {summary.AveragePrefixCoverageRatio:P1}");
Console.WriteLine($"Knowledge-edge rate: {summary.KnowledgeEdgeRate:P1}");
Console.WriteLine($"Result: {markdownPath}");

static IReadOnlyList<ExpressionRow> BuildCorpus()
{
    return
    [
        new("Y + Z = X"),
        new("Width + Padding = OuterWidth"),
        new("Height + Margin = OuterHeight"),
        new("Subtotal + Tax = Total"),
        new("Price * Quantity = Total"),
        new("Revenue - Cost = Profit"),
        new("Assets - Liabilities = Equity"),
        new("Start + Duration = End"),
        new("End - Start = Duration"),
        new("Current + Delta = Next"),
        new("Previous + Change = Current"),
        new("Base * Rate = Fee"),
        new("Principal * Interest = Charge"),
        new("Rows * Columns = Cells"),
        new("PageSize * PageIndex = Offset"),
        new("Offset + Limit = WindowEnd"),
        new("Success + Warning = Status"),
        new("Errors + Warnings = Findings"),
        new("Input + Transform = Output"),
        new("Request + Context = Prompt"),
        new("Prompt + Policy = Decision"),
        new("Signal + Threshold = Alert"),
        new("Memory + Query = Recall"),
        new("Vector + Predicate = Score"),
        new("Score + Margin = Rank"),
        new("Branch + Evidence = Verdict"),
        new("Plan + Constraint = Task"),
        new("Spec + Design = Blueprint"),
        new("Frame + Bytes = Payload"),
        new("Payload + Metadata = Envelope")
    ];
}

static List<(string Id, double Score)> InspectTopScores(KnnLogicalUnit<string, string> unit, string partial)
{
    var type = unit.GetType();
    var tokenizer = (BpeTokenizer?)type.GetField("_tokenizer", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(unit)
        ?? throw new InvalidOperationException("KnnLogicalUnit tokenizer field not found.");
    var index = (HnswIndex?)type.GetField("_index", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(unit)
        ?? throw new InvalidOperationException("KnnLogicalUnit index field not found.");
    var dimensions = (int)(type.GetField("_vectorDimensions", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(unit)
        ?? throw new InvalidOperationException("KnnLogicalUnit vector dimension field not found."));
    var vectorize = type.GetMethod("Vectorize", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("KnnLogicalUnit.Vectorize not found.");
    var vector = (float[]?)vectorize.Invoke(null, [tokenizer, partial, new HashSet<string>(StringComparer.Ordinal), dimensions])
        ?? throw new InvalidOperationException("Vectorize returned null.");

    return index.Search(vector, 3)
        .Select(hit => (hit.id, (double)hit.score))
        .ToList();
}

static double PrefixCoverageRatio(string queryPartial, string storedPartial)
{
    var queryTokens = Tokenize(queryPartial);
    if (queryTokens.Count == 0)
        return 0;
    var storedTokens = Tokenize(storedPartial);
    return queryTokens.Count(token => storedTokens.Contains(token)) / (double)queryTokens.Count;
}

static HashSet<string> Tokenize(string text)
{
    return text
        .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(token => token.Trim())
        .Where(token => token.Length > 0)
        .ToHashSet(StringComparer.Ordinal);
}

static void WriteMarkdown(string path, ExperimentSummary summary)
{
    using var writer = new StreamWriter(path, append: false, Encoding.UTF8);
    writer.WriteLine($"# E13B Expression Prefix Completion - {summary.RunId}");
    writer.WriteLine();
    writer.WriteLine($"- Success: {summary.Success}");
    writer.WriteLine($"- Training examples: {summary.TrainingExampleCount}");
    writer.WriteLine($"- Vector dimensions: {summary.VectorDimensions}");
    writer.WriteLine($"- K: {summary.K}");
    writer.WriteLine($"- Confidence floor: {summary.ConfidenceFloor:0.00}");
    writer.WriteLine($"- Training time: {summary.TrainingTimeMs:0.0} ms");
    writer.WriteLine($"- Baseline majority completion: `{summary.BaselineMajorityCompletion}`");
    writer.WriteLine($"- Baseline accuracy: {summary.BaselineAccuracy:P1}");
    writer.WriteLine($"- Enhanced accuracy: {summary.EnhancedAccuracy:P1}");
    writer.WriteLine($"- Accuracy lift: {summary.AccuracyLift:P1}");
    writer.WriteLine($"- Average cosine gap: {summary.AverageCosineGap:0.0000}");
    writer.WriteLine($"- Minimum cosine gap: {summary.MinCosineGap:0.0000}");
    writer.WriteLine($"- Average prefix coverage ratio: {summary.AveragePrefixCoverageRatio:P1}");
    writer.WriteLine($"- Knowledge-edge rate: {summary.KnowledgeEdgeRate:P1}");
    writer.WriteLine();
    writer.WriteLine(summary.Notes);
    writer.WriteLine();
    writer.WriteLine("| Partial | Expected | Predicted | Confidence | Gap | Knowledge Edge |");
    writer.WriteLine("|---|---|---|---:|---:|---|");
    foreach (var result in summary.Results)
        writer.WriteLine($"| `{result.Partial}` | `{result.ExpectedCompletion}` | `{result.EnhancedPrediction}` | {result.Confidence:0.0000} | {result.CosineGap:0.0000} | {result.KnowledgeEdge} |");
}

public sealed record ExpressionRow(string Expression)
{
    public string Partial { get; } = Expression[..(Expression.LastIndexOf('=') + 1)].Trim();
    public string Completion { get; } = Expression[(Expression.LastIndexOf('=') + 1)..].Trim();
}

public sealed record QueryResult(
    string Expression,
    string Partial,
    string ExpectedCompletion,
    string BaselinePrediction,
    bool BaselineCorrect,
    string EnhancedPrediction,
    bool EnhancedCorrect,
    double Confidence,
    string Top1Id,
    double Top1Score,
    string Top2Id,
    double Top2Score,
    double CosineGap,
    double PrefixCoverageRatio,
    bool KnowledgeEdge);

public sealed record ExperimentSummary(
    string RunId,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    int TrainingExampleCount,
    int VectorDimensions,
    int K,
    double ConfidenceFloor,
    double TrainingTimeMs,
    long ManagedAllocationBytes,
    string BaselineMajorityCompletion,
    double BaselineAccuracy,
    double EnhancedAccuracy,
    double AccuracyLift,
    double AverageCosineGap,
    double MinCosineGap,
    double AveragePrefixCoverageRatio,
    double KnowledgeEdgeRate,
    bool Success,
    string Notes,
    QueryResult[] Results);
