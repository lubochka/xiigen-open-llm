using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;

namespace P2001;

internal static class Program
{
    private static readonly string Host = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
    private static readonly string Root = Path.Combine(Host, "results/attempt-0001");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IncludeFields = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly List<Arm> Arms = [];
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static string Stage = "ENTRY";
    private static int ColdObservations;

    private static int Main()
    {
        Directory.CreateDirectory(Root);
        using (var claim = new FileStream(Path.Combine(Root, "runtime.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            claim.Write(Encoding.UTF8.GetBytes($"P20-PRIMARY-01 PID={Environment.ProcessId}; {DateTimeOffset.UtcNow:O}"));
        try
        {
            var train = Lessons();
            var exam = Exam();
            var panel = train.Select(x => new Query(x.Id, "TRAIN", x.Input))
                .Concat(exam.Select(x => new Query(x.Id, "EXAM", x.Input))).ToArray();
            var gold = train.Concat(exam).ToDictionary(x => x.Id, x => x.Output, StringComparer.Ordinal);
            Require(train.Length == 8 && exam.Length == 4 && panel.Select(x => x.Id).Distinct().Count() == 12, "Exact fixture IDs");
            Require(!train.Select(x => x.Input).Intersect(exam.Select(x => x.Input)).Any(), "TRAIN/EXAM exact overlap");
            Write("fixture.json", new { Train = train, Exam = exam, Panel = panel,
                Families = "Near paraphrases of one action-order template; not family-disjoint",
                Source = "35-P-fixture-packs.md:50-67 + P20 PRIMARY" });
            Write("before.json", new { State = "NO_TRAINED_UNIT", NativeQueries = 0,
                Observations = panel.Select(x => new { x.Id, x.Split, x.Input, Status = "NO_TRAINED_UNIT", Output = (OutputCapture?)null }).ToArray() });
            ColdObservations = 12;
            RunArm("A", false, train, panel, gold);
            RunArm("B", true, train, panel, gold);
            Stage = "SCORE_SAVED_OUTPUTS";
            var a = Arms[0]; var b = Arms[1];
            var counts = Counts();
            Require(counts.TrainAttempts == 2 && counts.TrainsCompleted == 2 && counts.LessonPresentations == 16, "Two genuine fits");
            Require(counts.BpeFitAttempts == 2 && counts.BpeFitsCompleted == 2 && counts.BpeInputRows == 16 && counts.IndexAddsCompleted == 16, "Training dose");
            Require(counts.ExecuteRequests == 24 && counts.SearchAttempts == 24 && counts.SearchesCompleted == 24 && counts.Vectorizations == 40, "Readout dose");
            Require(a.Graph!.OracleScans == 12 && b.Graph!.OracleScans == 12 && a.Graph.OracleComparisons + b.Graph.OracleComparisons == 192, "Separate exact reference dose");
            var sameVectors = a.Vectors.Length == b.Vectors.Length && a.Vectors.Zip(b.Vectors).All(x => x.First.SequenceEqual(x.Second));
            var sameLevels = a.Graph.Levels.SequenceEqual(b.Graph.Levels);
            Require(sameVectors && sameLevels, "Common trained coordinates and RNG levels");
            var acquired = Arms.Select(arm => new { arm.Name, Ids = arm.After.Where(x => x.Correct).Select(x => x.Id).ToArray() }).ToArray();
            var gained = b.After.Where(x => x.Correct && !a.After.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            var lost = a.After.Where(x => x.Correct && !b.After.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            var learned = Arms.All(arm => arm.After.Any(x => x.Split == "TRAIN" && x.Correct)
                && arm.After.Where(x => x.Split == "TRAIN" && x.Correct).Select(x => x.Actual!.Route).Distinct().Count() == 2);
            Require(learned, "Nonzero learned behavior in both route classes");
            Write("metrics.json", new
            {
                Experiment = "P20-PRIMARY-01", ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT",
                HypothesisStatus = gained.Length > 0 ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                Factor = "B protects a reciprocal level0 edge to the nearest previously reachable parent; native Search unchanged",
                Counts = counts, ColdObservations, TotalObservations = ColdObservations + counts.ExecuteRequests, Arms,
                Acquired = acquired, Gained = gained, Lost = lost, SameTrainedVectors = sameVectors, SameGeneratedLevels = sameLevels,
                Controls = new { ConstantRoute = "review-first", TrainCorrect = 4, ExamCorrect = 2, ConstantRefusalCorrect = 0,
                    ExtraNativeQueries = 0, RestoreCalls = 0, ExactOracleScans = 24, ExactOracleComparisons = 192,
                    Oracle = "Independent full scan over actual trained vectors, same query, cosine and insertion-id tie order",
                    NoBridgePruningControl = "The assigned N8 corpus is retained even if protection never prevents a deletion" },
                Architecture = new { Dimensions = 64, K = 1, ConfidenceFloor = 0, RequestedBpeVocabulary = 320,
                    HnswM = 8, EfConstruction = 64, EfSearch = 32, Seed = 42, NeuralLayers = (int?)null,
                    NeuralParameters = (int?)null, UnitCountPerArm = 1, UnitDepth = 1, FlowLevels = 0, Gpu = "Not used" },
                IndexRng = "Shared experimental adaptation: separate Random(42) instances, unchanged RandomLevel; native static unseeded RNG not claimed reproducible",
                ResourceBoundary = "Fixed A then B; no warmup/repeats. Train window = native fit plus factor/counters. Execute window excludes oracle/evaluator/IO. Panel window includes exact oracle, captures and JSONL writes. Peak is cumulative.",
                RuntimeSeconds = Clock.Elapsed.TotalSeconds
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT", Stage, Counts = counts, Utc = DateTimeOffset.UtcNow });
            Console.WriteLine($"P20 terminal: A {a.After.Count(x => x.Correct)}/12, B {b.After.Count(x => x.Correct)}/12; gained={gained.Length}, lost={lost.Length}; pruning A/B={a.Graph.ReversePruneDecisions}/{b.Graph.ReversePruneDecisions}, protected={b.Graph.ProtectionRegistrations}, prevented={b.Graph.PreventedDirectedRemovals}; 16 lessons, 24 native queries, 24 oracle scans, 12 cold.");
            return 0;
        }
        catch (Exception e)
        {
            Write("failure.json", new { Stage, Error = e.ToString(), Counts = Counts(), Utc = DateTimeOffset.UtcNow });
            Write("status.json", new { ExecutionStatus = "FAILED", LearningValidity = "UNKNOWN", Stage, Counts = Counts() });
            Console.Error.WriteLine(e); return 1;
        }
        finally { Write("terminal-counters.json", new { Stage, Counts = Counts(), ColdObservations, Arms, RuntimeSeconds = Clock.Elapsed.TotalSeconds }); }
    }

    private static void RunArm(string name, bool protect, Lesson[] train, Query[] panel, IReadOnlyDictionary<string, OutputCapture> gold)
    {
        var arm = new Arm { Name = name };
        Arms.Add(arm);
        KnnLogicalUnit<string, OutputCapture>.ActiveProbe = arm.Probe;
        var examples = train.Select(x => new LogicalKnnTrainingExample<string, OutputCapture>(x.Id, x.Input,
            new OutputCapture(x.Output.Route, x.Output.Steps.ToImmutableArray()), [], ["code-work-orchestration"], [])).ToArray();
        KnnLogicalUnit<string, OutputCapture>? unit = null;
        try
        {
            Stage = name + "_FIT";
            var fit = new ResourceWindow();
            var trained = KnnLogicalUnit<string, OutputCapture>.Train("order-memory", "action-order", "code-work-orchestration",
                examples, x => x, 64, 1, 0, protect);
            arm.TrainingResources = fit.End();
            Require(trained.IsSuccess && trained.Value is not null, $"Train failed: {trained.ErrorCode}: {trained.ErrorMessage}");
            unit = trained.Value!;
            unit.SaveExperimentState(Path.Combine(Root, name + "-trained"));
            arm.TrainedStateSaved = true;
            arm.Vectors = unit.TrainedVectors();
            Stage = name + "_READOUT";
            var panelWindow = new ResourceWindow();
            foreach (var row in panel)
            {
                var callWindow = new ResourceWindow();
                var result = unit.ExecuteAsync(new LogicalUnitRequest<string>("P20-PRIMARY-01", "order-memory", "action-order", "code-work-orchestration",
                    row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false },
                    new Dictionary<string, object>())).GetAwaiter().GetResult();
                var resources = callWindow.End();
                var actual = result.IsSuccess ? result.Value!.Output : null;
                // Oracle and gold are used only AFTER the ordinary consumer has returned.
                var oracleWindow = new ResourceWindow();
                var oracle = unit.ExactOracle(arm.Probe.LastQuery);
                var oracleResources = oracleWindow.End();
                var expected = gold[row.Id];
                var observation = new Observation(row.Id, row.Split, row.Input, actual, expected, result.IsSuccess,
                    result.ErrorCode, result.ErrorMessage, actual?.Route == expected.Route,
                    actual is not null && actual.Steps.SequenceEqual(expected.Steps), SameOutput(actual, expected),
                    result.Value?.Confidence, arm.Probe.LastHits.ToArray(), arm.Probe.LastTokenIds.ToArray(),
                    arm.Probe.LastQuery.ToArray(), oracle, arm.Probe.LastHits.FirstOrDefault()?.Id == oracle.Id,
                    SameOutput(oracle.Output, expected), resources, oracleResources);
                arm.After.Add(observation);
                File.AppendAllText(Path.Combine(Root, name + ".outputs.jsonl"), JsonSerializer.Serialize(observation) + "\n", new UTF8Encoding(false));
            }
            arm.PanelResources = panelWindow.End();
            arm.Graph = unit.GraphEvidence();
            Write(name + ".after.json", arm.After);
        }
        finally
        {
            if (unit is not null)
            {
                arm.Graph = unit.GraphEvidence();
                unit.SaveExperimentState(Path.Combine(Root, name + "-after"));
                arm.FinalStateSaved = true;
                arm.ArtifactBytes = Directory.GetFiles(Path.Combine(Root, name + "-trained"))
                    .ToDictionary(p => Path.GetFileName(p)!, p => new FileInfo(p).Length);
            }
            Write(name + ".arm.json", arm);
        }
    }

    private static bool SameOutput(OutputCapture? x, OutputCapture? y) => x is not null && y is not null && x.Route == y.Route && x.Steps.SequenceEqual(y.Steps);
    private static Lesson[] Lessons() =>
    [
        new("u1", "review code then implement change", Review()), new("u2", "inspect code then implement change", Review()),
        new("u3", "review module before editing it", Review()), new("u4", "inspect module before editing it", Review()),
        new("u5", "implement change then review code", Build()), new("u6", "implement change then inspect code", Build()),
        new("u7", "edit module before reviewing it", Build()), new("u8", "edit module before inspecting it", Build())
    ];
    private static Lesson[] Exam() =>
    [
        new("e1", "review code before implementing change", Review()), new("e2", "inspect code before implementing change", Review()),
        new("e3", "implement change before reviewing code", Build()), new("e4", "implement change before inspecting code", Build())
    ];
    private static OutputCapture Review() => new("review-first", ["review", "implement"]);
    private static OutputCapture Build() => new("build-first", ["implement", "review"]);

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Write(string file, object value) => WritePath(Path.Combine(Root, file), value);
    public static void WritePath(string path, object value)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(file, value, Json); file.WriteByte((byte)'\n'); file.Flush(true);
    }
    private static ActualCounts Counts() => new(Arms.Sum(x => x.Probe.TrainAttempts), Arms.Sum(x => x.Probe.TrainsCompleted),
        Arms.Sum(x => x.Probe.LessonPresentations), Arms.Sum(x => x.Probe.BpeFitAttempts), Arms.Sum(x => x.Probe.BpeFitsCompleted),
        Arms.Sum(x => x.Probe.BpeInputRows), Arms.Sum(x => x.Probe.IndexAddsCompleted), Arms.Sum(x => x.Probe.ExecuteRequests),
        Arms.Sum(x => x.Probe.SearchAttempts), Arms.Sum(x => x.Probe.SearchesCompleted), Arms.Sum(x => x.Probe.Vectorizations));
}

public sealed record OutputCapture(string Route, ImmutableArray<string> Steps);
public sealed record Lesson(string Id, string Input, OutputCapture Output);
public sealed record Query(string Id, string Split, string Input);
public sealed record Hit(string Id, float Score);
public sealed record Observation(string Id, string Split, string Input, OutputCapture? Actual, OutputCapture Gold, bool Success,
    string ErrorCode, string ErrorMessage, bool RouteCorrect, bool StepsCorrect, bool Correct, double? Confidence,
    Hit[] Hits, int[] TokenIds, float[] QueryVector, OracleReceipt<OutputCapture> Exact, bool RecallAt1, bool ExactCorrect,
    ResourceResult Resources, ResourceResult OracleResources);
public sealed record ActualCounts(int TrainAttempts, int TrainsCompleted, int LessonPresentations, int BpeFitAttempts,
    int BpeFitsCompleted, int BpeInputRows, int IndexAddsCompleted, int ExecuteRequests, int SearchAttempts, int SearchesCompleted, int Vectorizations);
public sealed class ExperimentProbe
{
    public int TrainAttempts, TrainsCompleted, LessonPresentations, BpeFitAttempts, BpeFitsCompleted, BpeInputRows, IndexAddsCompleted;
    public int ExecuteRequests, SearchAttempts, SearchesCompleted, Vectorizations;
    public int[] LastTokenIds { get; set; } = [];
    public Hit[] LastHits { get; set; } = [];
    public float[] LastQuery { get; set; } = [];
}
public sealed class Arm
{
    public required string Name { get; init; }
    public ExperimentProbe Probe { get; } = new();
    public bool TrainedStateSaved { get; set; }
    public bool FinalStateSaved { get; set; }
    public float[][] Vectors { get; set; } = [];
    public GraphReceipt? Graph { get; set; }
    public Dictionary<string, long>? ArtifactBytes { get; set; }
    public List<Observation> After { get; } = [];
    public ResourceResult? TrainingResources { get; set; }
    public ResourceResult? PanelResources { get; set; }
}
public sealed record ResourceResult(double WallMilliseconds, double CpuMilliseconds, long AllocatedBytes, long HeapBeforeBytes,
    long HeapAfterBytes, long WorkingSetBeforeBytes, long WorkingSetAfterBytes, long CumulativeProcessPeakBytes);
public sealed class ResourceWindow
{
    private readonly long _allocated;
    private readonly long _heap = GC.GetTotalMemory(false);
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly double _cpu;
    private readonly long _working;
    private readonly Stopwatch _watch;
    public ResourceWindow()
    {
        _process.Refresh(); _cpu = _process.TotalProcessorTime.TotalMilliseconds; _working = _process.WorkingSet64;
        _allocated = GC.GetAllocatedBytesForCurrentThread(); _watch = Stopwatch.StartNew();
    }
    public ResourceResult End()
    {
        _watch.Stop(); var allocation = GC.GetAllocatedBytesForCurrentThread() - _allocated; var heap = GC.GetTotalMemory(false); _process.Refresh();
        return new(_watch.Elapsed.TotalMilliseconds, _process.TotalProcessorTime.TotalMilliseconds - _cpu, allocation, _heap, heap,
            _working, _process.WorkingSet64, _process.PeakWorkingSet64);
    }
}

