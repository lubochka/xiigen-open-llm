using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;

namespace P1901;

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
            claim.Write(Encoding.UTF8.GetBytes($"P19-PRIMARY-01 PID={Environment.ProcessId}; {DateTimeOffset.UtcNow:O}"));
        try
        {
            // Immutable evaluator fixtures are independent of every mutable training object.
            var train = Lessons();
            var exam = Exam();
            var panel = train.Select(x => new Query(x.Id, "TRAIN", x.Input))
                .Concat(exam.Select(x => new Query(x.Id, "EXAM", x.Input))).ToArray();
            var gold = train.Concat(exam).ToDictionary(x => x.Id, x => x.Output, StringComparer.Ordinal);
            Require(train.Length == 8 && exam.Length == 4 && panel.Select(x => x.Id).Distinct().Count() == 12, "Exact fixture IDs");
            Require(!train.Select(x => x.Input).Intersect(exam.Select(x => x.Input)).Any(), "TRAIN/EXAM exact overlap");
            Write("fixture.json", new { Train = train, Exam = exam, Panel = panel,
                Mutation = new { RowId = "u1", Route = "foreign", FirstStep = "delete" },
                Families = "Near paraphrases of the same action-order template; not family-disjoint",
                Source = "35-P-fixture-packs.md:50-67 + P19 PRIMARY" });
            Write("before.json", new { State = "NO_TRAINED_UNIT", NativeQueries = 0,
                Observations = panel.Select(x => new { x.Id, x.Split, x.Input, Status = "NO_TRAINED_UNIT", Output = (OutputCapture?)null }).ToArray() });
            ColdObservations = 12;

            RunArm("A", false, train, panel, gold);
            RunArm("B", true, train, panel, gold);
            Stage = "COMPONENT_STRING_CONTROL";
            string caller = "review-first";
            string stored = caller;
            caller = "foreign";
            var stringControl = new { Kind = "Component alias/reassignment control, not a trained string unit",
                CallerAfter = caller, StoredAfter = stored, Preserved = stored == "review-first", Fits = 0, Queries = 0 };
            Require(stringControl.Preserved, "Immutable string control");
            Write("string-control.json", stringControl);

            Stage = "SCORE_SAVED_OUTPUTS";
            var a = Arms.Single(x => x.Name == "A");
            var b = Arms.Single(x => x.Name == "B");
            var counts = Counts();
            Require(counts.TrainAttempts == 2 && counts.TrainsCompleted == 2 && counts.LessonPresentations == 16, "Two real fits/eight lessons each");
            Require(counts.BpeFitAttempts == 2 && counts.BpeFitsCompleted == 2 && counts.BpeInputRows == 16 && counts.IndexAddsCompleted == 16, "Native fit/index budget");
            Require(counts.ExecuteRequests == 48 && counts.SearchAttempts == 48 && counts.SearchesCompleted == 48 && counts.Vectorizations == 64, "Exact consumer budget");
            Require(counts.OutputSnapshots == 8 && !b.SharesOutput && !b.SharesSteps && a.SharesOutput && a.SharesSteps, "One factor: admission output ownership");
            Require(Arms.All(x => x.BeforeReceiptStable && x.CallerMutationObserved && x.OtherCallerLessonsUnchanged), "Caller mutation and immutable evaluator receipts");
            Require(b.After.Where(x => x.Split == "TRAIN").All(x => x.Correct), "B preserves all eight learned answers");
            var gained = b.After.Where(x => x.Correct && !a.After.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            var lost = a.After.Where(x => x.Correct && !b.After.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            Write("metrics.json", new
            {
                Experiment = "P19-PRIMARY-01", ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT",
                HypothesisStatus = gained.Length > 0 ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                Factor = "A stores caller output reference; B deeply copies route/List at Train only; ExecuteAsync unchanged",
                Counts = counts, ColdObservations, TotalObservations = ColdObservations + counts.ExecuteRequests, Arms,
                Gained = gained, Lost = lost,
                LostFromBefore = Arms.Select(arm => new { arm.Name, Ids = arm.Before.Where(x => x.Correct && !arm.After.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray() }).ToArray(),
                Controls = new { ConstantRoute = "review-first", TrainCorrect = 4, ExamCorrect = 2, ConstantRefusalCorrect = 0,
                    ExtraNativeQueries = 0, StringControl = stringControl, RestoreCalls = 0, TrainingAfterMutation = 0,
                    SameLiveUnitBeforeAndAfter = true, MutableObjectsPerArm = 8, MutableListsPerArm = 8 },
                Architecture = new { Dimensions = 64, K = 1, ConfidenceFloor = 0, RequestedBpeVocabulary = 320,
                    HnswM = 8, EfConstruction = 64, EfSearch = 32, NeuralLayers = (int?)null, NeuralParameters = (int?)null,
                    UnitCountPerArm = 1, UnitDepth = 1, FlowLevels = 0, Gpu = "Not used" },
                IndexRng = "Two native unseeded HNSW fits; graphs saved, RNG not controlled/restored. N=8, full layer0 and efSearch32>N; nearest-result ties use insertion ID",
                ResourceBoundary = "Fixed A then B, no repeats/warmups. Individual ExecuteAsync excludes evaluator capture/JSON; panel includes these. Training window includes native Train only; snapshots included. Peak is cumulative; no causal speedup claim",
                RuntimeSeconds = Clock.Elapsed.TotalSeconds
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT", Stage, Counts = counts, Utc = DateTimeOffset.UtcNow });
            Console.WriteLine($"P19 terminal: A {a.Before.Count(x => x.Correct)}/12 -> {a.After.Count(x => x.Correct)}/12; B {b.Before.Count(x => x.Correct)}/12 -> {b.After.Count(x => x.Correct)}/12; gained=[{string.Join(',', gained)}], lost=[{string.Join(',', lost)}]; 16 lessons, 48 queries, 12 cold.");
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

    private static void RunArm(string name, bool snapshot, Lesson[] train, Query[] panel, IReadOnlyDictionary<string, OutputCapture> gold)
    {
        var arm = new Arm { Name = name };
        Arms.Add(arm);
        KnnLogicalUnit<string, MutablePlan>.ActiveProbe = arm.Probe;
        // Each invocation constructs eight distinct objects AND eight distinct nested lists.
        var callerLessons = train.Select(x => new LogicalKnnTrainingExample<string, MutablePlan>(x.Id, x.Input,
            new MutablePlan { Route = x.Output.Route, Steps = x.Output.Steps.ToList() }, [], ["code-work-orchestration"], [])).ToArray();
        Require(callerLessons.Select(x => x.Output).Distinct(ReferenceEqualityComparer.Instance).Count() == 8, "Unique caller outputs");
        Require(callerLessons.Select(x => x.Output.Steps).Distinct(ReferenceEqualityComparer.Instance).Count() == 8, "Unique caller lists");
        var callerU1 = callerLessons[0].Output;
        KnnLogicalUnit<string, MutablePlan>? unit = null;
        try
        {
            Stage = name + "_FIT";
            var fit = new ResourceWindow();
            var result = KnnLogicalUnit<string, MutablePlan>.Train("order-memory", "action-order", "code-work-orchestration",
                callerLessons, x => x, 64, 1, 0,
                snapshot ? x => new MutablePlan { Route = x.Route, Steps = new List<string>(x.Steps) } : null);
            arm.TrainingResources = fit.End();
            Require(result.IsSuccess && result.Value is not null, $"Train failed: {result.ErrorCode}: {result.ErrorMessage}");
            unit = result.Value!;
            // Save paid learning immediately, but never load it back: that would erase A's alias.
            unit.SaveExperimentState(Path.Combine(Root, name + "-trained"));
            arm.TrainedStateSaved = true;
            arm.SharesOutput = unit.SharesOutputReference("u1", callerU1);
            arm.SharesSteps = ReferenceEquals(unit.StoredOutputForEvidence("u1").Steps, callerU1.Steps);
            Stage = name + "_BEFORE";
            ObservePanel(unit, arm, "before", panel, gold, arm.Before);
            Require(arm.Before.Count(x => x.Split == "TRAIN" && x.Correct) == 8 && arm.Before.Where(x => x.Split == "TRAIN").Select(x => x.Actual!.Route).Distinct().Count() == 2,
                "Retention requires all eight acquired lessons and both routes");
            var beforeReceipt = JsonSerializer.Serialize(arm.Before);
            Write(name + ".before.json", arm.Before);

            Stage = name + "_CALLER_MUTATION";
            var callerBefore = Capture(callerU1);
            callerU1.Route = "foreign";
            callerU1.Steps[0] = "delete";
            arm.CallerMutationObserved = callerU1.Route == "foreign" && callerU1.Steps.SequenceEqual(new[] { "delete", "implement" });
            arm.OtherCallerLessonsUnchanged = callerLessons.Skip(1).All(x => SameOutput(Capture(x.Output), gold[x.ExampleId]));
            Write(name + ".mutation.json", new { CallerBefore = callerBefore, CallerAfter = Capture(callerU1), arm.CallerMutationObserved,
                arm.OtherCallerLessonsUnchanged, arm.SharesOutput, arm.SharesSteps, FurtherTrain = 0, Restore = 0 });

            Stage = name + "_IMMEDIATE_RETENTION";
            ObservePanel(unit, arm, "after", panel, gold, arm.After);
            arm.BeforeReceiptStable = beforeReceipt == JsonSerializer.Serialize(arm.Before);
            Write(name + ".after.json", arm.After);
        }
        finally
        {
            // Preserve the same live learner even if a later assertion/report fails.
            if (unit is not null)
            {
                unit.SaveExperimentState(Path.Combine(Root, name + "-after"));
                arm.FinalStateSaved = true;
            }
            Write(name + ".arm.json", arm);
        }
    }

    private static void ObservePanel(KnnLogicalUnit<string, MutablePlan> unit, Arm arm, string phase, Query[] panel,
        IReadOnlyDictionary<string, OutputCapture> gold, List<Observation> observations)
    {
        var window = new ResourceWindow();
        foreach (var row in panel)
        {
            var callWindow = new ResourceWindow();
            var result = unit.ExecuteAsync(new LogicalUnitRequest<string>("P19-PRIMARY-01", "order-memory", "action-order", "code-work-orchestration",
                row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false }, new Dictionary<string, object>())).GetAwaiter().GetResult();
            var resources = callWindow.End();
            // Capture actual values immediately; no mutable output reference enters a receipt.
            var actual = result.IsSuccess ? Capture(result.Value!.Output) : null;
            var expected = gold[row.Id];
            var observation = new Observation(row.Id, row.Split, row.Input, actual, expected, result.IsSuccess, result.ErrorCode,
                result.ErrorMessage, actual?.Route == expected.Route, actual is not null && actual.Steps.SequenceEqual(expected.Steps),
                SameOutput(actual, expected), result.Value?.Confidence, arm.Probe.LastHits.ToArray(), arm.Probe.LastTokenIds.ToArray(), resources);
            observations.Add(observation);
            File.AppendAllText(Path.Combine(Root, arm.Name + "." + phase + ".outputs.jsonl"), JsonSerializer.Serialize(observation) + "\n", new UTF8Encoding(false));
        }
        if (phase == "before") arm.BeforeResources = window.End(); else arm.AfterResources = window.End();
    }

    private static OutputCapture Capture(MutablePlan x) => new(x.Route, x.Steps.ToImmutableArray());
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
        Arms.Sum(x => x.Probe.SearchAttempts), Arms.Sum(x => x.Probe.SearchesCompleted), Arms.Sum(x => x.Probe.Vectorizations), Arms.Sum(x => x.Probe.OutputSnapshots));
}

public sealed class MutablePlan
{
    public string Route { get; set; } = "";
    public List<string> Steps { get; set; } = [];
}
public sealed record OutputCapture(string Route, ImmutableArray<string> Steps);
public sealed record Lesson(string Id, string Input, OutputCapture Output);
public sealed record Query(string Id, string Split, string Input);
public sealed record Hit(string Id, float Score);
public sealed record Observation(string Id, string Split, string Input, OutputCapture? Actual, OutputCapture Gold, bool Success, string ErrorCode,
    string ErrorMessage, bool RouteCorrect, bool StepsCorrect, bool Correct, double? Confidence, Hit[] Hits, int[] TokenIds, ResourceResult Resources);
public sealed record ActualCounts(int TrainAttempts, int TrainsCompleted, int LessonPresentations, int BpeFitAttempts, int BpeFitsCompleted,
    int BpeInputRows, int IndexAddsCompleted, int ExecuteRequests, int SearchAttempts, int SearchesCompleted, int Vectorizations, int OutputSnapshots);
public sealed class ExperimentProbe
{
    public int TrainAttempts, TrainsCompleted, LessonPresentations, BpeFitAttempts, BpeFitsCompleted, BpeInputRows, IndexAddsCompleted;
    public int ExecuteRequests, SearchAttempts, SearchesCompleted, Vectorizations, OutputSnapshots;
    public int[] LastTokenIds { get; set; } = [];
    public Hit[] LastHits { get; set; } = [];
}
public sealed class Arm
{
    public required string Name { get; init; }
    public ExperimentProbe Probe { get; } = new();
    public bool TrainedStateSaved { get; set; }
    public bool FinalStateSaved { get; set; }
    public bool SharesOutput { get; set; }
    public bool SharesSteps { get; set; }
    public bool CallerMutationObserved { get; set; }
    public bool OtherCallerLessonsUnchanged { get; set; }
    public bool BeforeReceiptStable { get; set; }
    public List<Observation> Before { get; } = [];
    public List<Observation> After { get; } = [];
    public ResourceResult? TrainingResources { get; set; }
    public ResourceResult? BeforeResources { get; set; }
    public ResourceResult? AfterResources { get; set; }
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
