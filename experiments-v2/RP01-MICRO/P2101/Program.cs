using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;

namespace P2101;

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
            claim.Write(Encoding.UTF8.GetBytes($"P21-PRIMARY-01 PID={Environment.ProcessId}; {DateTimeOffset.UtcNow:O}"));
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
                Invalid = new { SourceRowId = "u1", OriginalDimensions = 64, TruncatedDimensions = 63, NewIndexId = "bad",
                    Position = "One Add before all 12 ordinary observations, no intervening Restore/Train" },
                Families = "Near paraphrases; not family-disjoint", Source = "35-P-fixture-packs.md:50-67 + P21 PRIMARY" });
            Write("before.json", new { State = "NO_TRAINED_UNIT", NativeQueries = 0,
                Observations = panel.Select(x => new { x.Id, x.Split, x.Input, Status = "NO_TRAINED_UNIT", Output = (PlanOutput?)null }).ToArray() });
            ColdObservations = 12;

            Stage = "S0_FIT";
            var s0 = NewArm("S0");
            var fit = new ResourceWindow();
            var trained = KnnLogicalUnit<string, PlanOutput>.Train("order-memory", "action-order", "code-work-orchestration",
                train.Select(ToExample).ToArray(), x => x, 64, 1, 0);
            s0.TrainingResources = fit.End();
            Require(trained.IsSuccess && trained.Value is not null, $"Train failed: {trained.ErrorCode}: {trained.ErrorMessage}");
            var unit = trained.Value!;
            unit.SaveExperimentState(Path.Combine(Root, "S0"));
            s0.StateSaved = true;
            s0.BeforeIndex = unit.InspectIndex();
            Stage = "S0_QUALIFICATION";
            ObservePanel(unit, s0, panel, gold);
            Write("S0.arm.json", s0);
            Require(s0.TrainCorrect == 8 && s0.Observations.Where(x => x.Split == "TRAIN").Select(x => x.Actual!.Route).Distinct().Count() == 2,
                "Retention requires eight acquired lessons, both routes");

            RunArm("A", false, panel, gold);
            RunArm("B", true, panel, gold);
            Stage = "SCORE_SAVED_OUTPUTS";
            var a = Arms.Single(x => x.Name == "A");
            var b = Arms.Single(x => x.Name == "B");
            var counts = Counts();
            Require(counts.TrainAttempts == 1 && counts.TrainsCompleted == 1 && counts.LessonPresentations == 8, "Single fit/eight lessons");
            Require(counts.BpeFitsCompleted == 1 && counts.BpeInputRows == 8 && counts.TrainingAddAttempts == 8 && counts.TrainingAddsCompleted == 8, "Native training budget");
            Require(counts.ExecuteRequests == 36 && counts.SearchAttempts == 36 && counts.Vectorizations == 44, "Ordinary consumer budget");
            Require(counts.InvalidAddAttempts == 2 && counts.RestoresCompleted == 2, "Two faults/two restored readers");
            Require(b.Invalid is { Completed: false, ExceptionType: "System.ArgumentException" }
                && b.AfterIndex!.ShapeRejections == 1 && b.StateBytesUnchanged == true, "B must reject before stored-state mutation");
            Require(b.Observations.All(x => SameOutput(x.Actual, s0.Observations.Single(y => y.Id == x.Id).Actual)), "B preserves S0 outputs");
            // A may accept or throw. Its measured outcome is never replaced by an expected failure.
            var gained = b.Observations.Where(x => x.Correct && !a.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            var lost = a.Observations.Where(x => x.Correct && !b.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            Write("metrics.json", new
            {
                Experiment = "P21-PRIMARY-01", ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT",
                HypothesisStatus = gained.Length > 0 || a.AfterIndex!.Count != b.AfterIndex!.Count ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                Factor = "B shape/finite preflight before Add mutation; exercised malformed input is only 64-to-63 truncation",
                Counts = counts, ColdObservations, TotalObservations = ColdObservations + counts.ExecuteRequests, Arms,
                Gained = gained, Lost = lost,
                LostFromS0 = new[] { a, b }.Select(arm => new { arm.Name, Ids = s0.Observations.Where(x => x.Correct && !arm.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray() }).ToArray(),
                Controls = new { ConstantRoute = "review-first", TrainCorrect = 4, ExamCorrect = 2, ConstantRefusalCorrect = 0,
                    FullSizeVectors = "8 successful native training Adds, 12 S0 reads and 12 post-fault requests per arm",
                    ExtraNativeQueries = 0, SameLiveReaderAfterInvalid = true, RestoreOrRepairAfterInvalid = false,
                    FiniteNaNAliasCasesTested = false, GeneralRollbackClaimed = false, BadIsSuccessfulLesson = false },
                Architecture = new { Dimensions = 64, K = 1, ConfidenceFloor = 0, RequestedBpeVocabulary = 320,
                    HnswM = 8, EfConstruction = 64, EfSearch = 32, NeuralLayers = (int?)null, NeuralParameters = (int?)null,
                    UnitCount = 1, UnitDepth = 1, FlowLevels = 0, Gpu = "Not used" },
                IndexRng = "Native static Random new(); one unseeded fit, graph restored identically before intervention. A consumes random level for bad; B refuses before RNG. No RNG restore claim.",
                ResourceBoundary = "Fixed S0,A,B without warmups/repeats. Per-operation excludes evaluator/JSON; panel includes them. Peak cumulative. Failing and successful requests are unequal work; no causal speedup.",
                RuntimeSeconds = Clock.Elapsed.TotalSeconds
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT", Stage, Counts = counts, Utc = DateTimeOffset.UtcNow });
            Console.WriteLine($"P21 terminal: S0={s0.Correct}/12; A={a.Correct}/12 AddCompleted={a.Invalid!.Completed} failures={a.Refusals}; B={b.Correct}/12 AddCompleted={b.Invalid!.Completed}; 8 lessons,36 Execute,12 cold.");
            return 0;
        }
        catch (Exception e)
        {
            Write("failure.json", new { Stage, Error = e.ToString(), Counts = Counts(), Utc = DateTimeOffset.UtcNow });
            Write("status.json", new { ExecutionStatus = "FAILED", LearningValidity = "UNKNOWN", Stage, Counts = Counts() });
            Console.Error.WriteLine(e);
            return 1;
        }
        finally
        {
            Write("terminal-counters.json", new { Stage, Counts = Counts(), ColdObservations, Arms, RuntimeSeconds = Clock.Elapsed.TotalSeconds });
        }
    }

    private static Arm NewArm(string name)
    {
        var arm = new Arm { Name = name };
        Arms.Add(arm);
        KnnLogicalUnit<string, PlanOutput>.ActiveProbe = arm.Probe;
        return arm;
    }

    private static void RunArm(string name, bool guard, Query[] panel, IReadOnlyDictionary<string, PlanOutput> gold)
    {
        Stage = name + "_RESTORE";
        var arm = NewArm(name);
        KnnLogicalUnit<string, PlanOutput>? restored = null;
        try
        {
            var window = new ResourceWindow();
            restored = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(Path.Combine(Root, "S0"), x => x);
            arm.RestoreResources = window.End();
            arm.BeforeIndex = restored.InspectIndex();
            restored.ConfigureIngressGuard(guard);
            var original = restored.CopyStoredVector(0);
            var invalid = original[..63];
            Require(original.Length == 64 && invalid.Length == 63, "Exact fault shape");
            Stage = name + "_INVALID_ADD";
            arm.Probe.InvalidAddAttempts++;
            string? errorType = null, error = null;
            bool completed = false;
            window = new ResourceWindow();
            try
            {
                restored.AddExperimentalVector(invalid, "bad");
                completed = true;
                arm.Probe.InvalidAddsCompleted++;
            }
            catch (Exception e) { errorType = e.GetType().FullName; error = e.Message; }
            var faultResources = window.End();
            arm.AfterIndex = restored.InspectIndex();
            arm.Invalid = new(original, invalid, "bad", completed, errorType, error, faultResources);
            Write(name + ".invalid-add.json", new { arm.Invalid, arm.BeforeIndex, arm.AfterIndex });
            // The first ordinary readout uses this live state. No repair or restore intervenes.
            Stage = name + "_IMMEDIATE_RETENTION";
            ObservePanel(restored, arm, panel, gold);
        }
        finally
        {
            if (restored is not null)
            {
                try
                {
                    restored.SaveExperimentState(Path.Combine(Root, name + "-after"));
                    arm.StateSaved = true;
                    arm.StateBytesUnchanged = new[] { "tokenizer.json", "index.json", "state.json" }.All(file =>
                        File.ReadAllBytes(Path.Combine(Root, "S0", file)).SequenceEqual(File.ReadAllBytes(Path.Combine(Root, name + "-after", file))));
                }
                catch (Exception e) { arm.SaveError = e.ToString(); }
            }
            Write(name + ".arm.json", arm);
        }
    }

    private static void ObservePanel(KnnLogicalUnit<string, PlanOutput> unit, Arm arm, Query[] panel, IReadOnlyDictionary<string, PlanOutput> gold)
    {
        var window = new ResourceWindow();
        foreach (var row in panel)
        {
            var observation = Observe(unit, arm, row, () => gold[row.Id]);
            arm.Observations.Add(observation);
            File.AppendAllText(Path.Combine(Root, arm.Name + ".outputs.jsonl"), JsonSerializer.Serialize(observation) + "\n", new UTF8Encoding(false));
        }
        arm.PanelResources = window.End();
    }

    private static Observation Observe(KnnLogicalUnit<string, PlanOutput> unit, Arm arm, Query row, Func<PlanOutput> readGold)
    {
        var attempts = arm.Probe.SearchAttempts;
        var completions = arm.Probe.SearchesCompleted;
        var window = new ResourceWindow();
        var result = unit.ExecuteAsync(new LogicalUnitRequest<string>("P21-PRIMARY-01", "order-memory", "action-order", "code-work-orchestration",
            row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false }, new Dictionary<string, object>())).GetAwaiter().GetResult();
        var resources = window.End();
        var actual = result.IsSuccess ? result.Value!.Output : null;
        var expected = readGold();
        return new(row.Id, row.Split, row.Input, actual, expected, result.IsSuccess, result.ErrorCode, result.ErrorMessage,
            actual?.Route == expected.Route, actual is not null && actual.Steps.SequenceEqual(expected.Steps), SameOutput(actual, expected),
            result.Value?.Confidence, arm.Probe.LastHits.ToArray(), arm.Probe.LastTokenIds.ToArray(), arm.Probe.LastQuery.ToArray(),
            arm.Probe.LastError, arm.Probe.SearchAttempts - attempts, arm.Probe.SearchesCompleted - completions, resources);
    }
    private static bool SameOutput(PlanOutput? x, PlanOutput? y) => x is not null && y is not null && x.Route == y.Route && x.Steps.SequenceEqual(y.Steps);
    private static LogicalKnnTrainingExample<string, PlanOutput> ToExample(Lesson x) => new(x.Id, x.Input, x.Output, [], ["code-work-orchestration"], []);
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
    private static PlanOutput Review() => new("review-first", ["review", "implement"]);
    private static PlanOutput Build() => new("build-first", ["implement", "review"]);
    public static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Write(string file, object value) => WritePath(Path.Combine(Root, file), value);
    public static void WritePath(string path, object value)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(file, value, Json); file.WriteByte((byte)'\n'); file.Flush(true);
    }
    private static ActualCounts Counts() => new(Arms.Sum(x => x.Probe.TrainAttempts), Arms.Sum(x => x.Probe.TrainsCompleted),
        Arms.Sum(x => x.Probe.LessonPresentations), Arms.Sum(x => x.Probe.BpeFitAttempts), Arms.Sum(x => x.Probe.BpeFitsCompleted),
        Arms.Sum(x => x.Probe.BpeInputRows), Arms.Sum(x => x.Probe.TrainingAddAttempts), Arms.Sum(x => x.Probe.TrainingAddsCompleted),
        Arms.Sum(x => x.Probe.InvalidAddAttempts), Arms.Sum(x => x.Probe.InvalidAddsCompleted),
        Arms.Sum(x => x.Probe.ExecuteRequests), Arms.Sum(x => x.Probe.SearchAttempts), Arms.Sum(x => x.Probe.SearchesCompleted),
        Arms.Sum(x => x.Probe.InferenceFailures), Arms.Sum(x => x.Probe.Vectorizations), Arms.Sum(x => x.Probe.RestoresCompleted));
}

public sealed record PlanOutput(string Route, ImmutableArray<string> Steps);
public sealed record Lesson(string Id, string Input, PlanOutput Output);
public sealed record Query(string Id, string Split, string Input);
public sealed record Hit(string Id, float Score);
public sealed record IndexEvidence(int Count, string[] Ids, int[] Dimensions, float[][] Vectors, int[][][] Graph,
    int EntryPoint, int MaxLevel, string[] ReachableIds, int Level0DirectedEdges, int ShapeRejections, int FiniteRejections);
public sealed record InvalidAdd(float[] OriginalVector, float[] ConsumedVector, string Id, bool Completed,
    string? ExceptionType, string? Error, ResourceResult Resources);
public sealed record Observation(string Id, string Split, string Input, PlanOutput? Actual, PlanOutput Gold, bool Success,
    string ErrorCode, string ErrorMessage, bool RouteCorrect, bool StepsCorrect, bool Correct, double? Confidence,
    Hit[] Hits, int[] TokenIds, float[] QueryVector, string? DiagnosticError, int SearchAttempts, int SearchesCompleted, ResourceResult Resources);
public sealed record ActualCounts(int TrainAttempts, int TrainsCompleted, int LessonPresentations, int BpeFitAttempts, int BpeFitsCompleted,
    int BpeInputRows, int TrainingAddAttempts, int TrainingAddsCompleted, int InvalidAddAttempts, int InvalidAddsCompleted,
    int ExecuteRequests, int SearchAttempts, int SearchesCompleted, int InferenceFailures, int Vectorizations, int RestoresCompleted);
public sealed class ExperimentProbe
{
    public int TrainAttempts, TrainsCompleted, LessonPresentations, BpeFitAttempts, BpeFitsCompleted, BpeInputRows, TrainingAddAttempts, TrainingAddsCompleted;
    public int InvalidAddAttempts, InvalidAddsCompleted, ExecuteRequests, SearchAttempts, SearchesCompleted, InferenceFailures, Vectorizations, RestoresCompleted;
    public int[] LastTokenIds { get; set; } = [];
    public Hit[] LastHits { get; set; } = [];
    public float[] LastQuery { get; set; } = [];
    public string? LastError { get; set; }
}
public sealed class Arm
{
    public required string Name { get; init; }
    public ExperimentProbe Probe { get; } = new();
    public bool StateSaved { get; set; }
    public string? SaveError { get; set; }
    public bool? StateBytesUnchanged { get; set; }
    public IndexEvidence? BeforeIndex { get; set; }
    public IndexEvidence? AfterIndex { get; set; }
    public InvalidAdd? Invalid { get; set; }
    public List<Observation> Observations { get; } = [];
    public ResourceResult? TrainingResources { get; set; }
    public ResourceResult? RestoreResources { get; set; }
    public ResourceResult? PanelResources { get; set; }
    public int Correct => Observations.Count(x => x.Correct);
    public int TrainCorrect => Observations.Count(x => x.Split == "TRAIN" && x.Correct);
    public int ExamCorrect => Observations.Count(x => x.Split == "EXAM" && x.Correct);
    public int Refusals => Observations.Count(x => !x.Success);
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

