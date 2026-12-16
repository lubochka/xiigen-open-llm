using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;

namespace P1801;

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
            claim.Write(Encoding.UTF8.GetBytes($"P18-PRIMARY-01 PID={Environment.ProcessId}; {DateTimeOffset.UtcNow:O}"));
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
                Invalid = new { SourceRowId = "u1", Input = train[0].Input, OriginalDimensions = 64, TruncatedDimensions = 63, Position = "Before all 12 valid observations in each reader" },
                Families = "Near paraphrases of the same action-order template; not family-disjoint", Source = "35-P-fixture-packs.md:50-67 + P18 PRIMARY" });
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
            // Persist the paid learner before evaluation/reporting can fail.
            unit.SaveExperimentState(Path.Combine(Root, "S0"));
            s0.StateSaved = true;
            Stage = "S0_QUALIFICATION";
            ObservePanel(unit, s0, panel, gold);
            Write("S0.arm.json", s0);
            Require(s0.TrainCorrect == 8 && s0.Observations.Where(x => x.Split == "TRAIN").Select(x => x.Actual!.Route).Distinct().Count() == 2,
                "Retention requires eight acquired lessons, including both routes");

            RunArm("A", false, panel, gold);
            RunArm("B", true, panel, gold);
            Stage = "SCORE_SAVED_OUTPUTS";
            var a = Arms.Single(x => x.Name == "A");
            var b = Arms.Single(x => x.Name == "B");
            var counts = Counts();
            Require(counts.TrainAttempts == 1 && counts.TrainsCompleted == 1 && counts.LessonPresentations == 8, "Single fit/eight lessons");
            Require(counts.BpeFitAttempts == 1 && counts.BpeFitsCompleted == 1 && counts.BpeInputRows == 8 && counts.IndexAddsCompleted == 8, "Native fit/index budget");
            Require(counts.ExecuteRequests == 38 && counts.SearchAttempts == 37 && counts.SearchesCompleted == 37, "Request/search counters");
            Require(counts.DimensionRefusals == 1 && counts.TruncatedQueries == 2 && counts.RestoresCompleted == 2 && counts.Vectorizations == 46, "Fault/restore/vectorization budget");
            Require(b.Invalid is { Success: false, ErrorCode: "QUERY_DIMENSION_MISMATCH", SearchAttempts: 0 }, "B must refuse before Search");
            Require(a.StateBytesUnchanged == true && b.StateBytesUnchanged == true, "Trained state unchanged after invalid and valid reads");
            Require(new[] { a, b }.All(arm => arm.Observations.All(x => SameOutput(x.Actual, s0.Observations.Single(y => y.Id == x.Id).Actual))), "Valid outputs retained after invalid request");
            var gained = b.Observations.Where(x => x.Correct && !a.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            var lost = a.Observations.Where(x => x.Correct && !b.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            Write("metrics.json", new
            {
                Experiment = "P18-PRIMARY-01", ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT",
                HypothesisStatus = a.Invalid!.Success && !b.Invalid!.Success ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                Factor = "Guard rejects 63-dimensional query before native HNSW Search; all other vectorization/consumer behavior unchanged",
                Counts = counts, ColdObservations, TotalObservations = ColdObservations + counts.ExecuteRequests, Arms,
                Gained = gained, Lost = lost,
                LostFromS0 = new[] { a, b }.Select(arm => new { arm.Name, Ids = s0.Observations.Where(x => x.Correct && !arm.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray() }).ToArray(),
                Controls = new { ConstantRoute = "review-first", TrainCorrect = 4, ExamCorrect = 2, ConstantRefusalCorrect = 0,
                    ExtraNativeQueries = 0, ValidSameReaderAfterInvalid = true, RestoreOrRepairBetweenInvalidAndValid = false },
                Architecture = new { Dimensions = 64, K = 1, ConfidenceFloor = 0, RequestedBpeVocabulary = 320,
                    HnswM = 8, EfConstruction = 64, EfSearch = 32, NeuralLayers = (int?)null, NeuralParameters = (int?)null,
                    UnitCount = 1, UnitDepth = 1, FlowLevels = 0, Gpu = "Not used" },
                IndexRng = "One native unseeded HNSW fit; saved graph restored independently into A/B, no index rebuild or RNG-restoration claim",
                ResourceBoundary = "Fixed S0 then A then B, no repeats/warmups. Individual calls exclude evaluator/JSON writes; panel window includes them. Process peak cumulative; no causal speedup claim",
                RuntimeSeconds = Clock.Elapsed.TotalSeconds
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT", Stage, Counts = counts, Utc = DateTimeOffset.UtcNow });
            Console.WriteLine($"P18 terminal: S0={s0.Correct}/12; A={a.Correct}/12 invalid={a.Invalid!.ErrorCode} success={a.Invalid.Success}; B={b.Correct}/12 invalid={b.Invalid!.ErrorCode}; 8 lessons, 38 ExecuteAsync, 37 Search, 1 pre-search refusal, 12 cold.");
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
            var restoreWindow = new ResourceWindow();
            restored = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(Path.Combine(Root, "S0"), x => x);
            arm.RestoreResources = restoreWindow.End();
            restored.GuardDimensions = guard;
            restored.TruncateNextQuery = true;
            Stage = name + "_INVALID_REQUEST";
            arm.Invalid = Observe(restored, arm, new Query("invalid-u1", "INVALID", panel[0].Input), null);
            Write(name + ".invalid.json", arm.Invalid);
            // Same live instance: no load, fit or repair between fault and retention panel.
            Stage = name + "_IMMEDIATE_RETENTION";
            ObservePanel(restored, arm, panel, gold);
        }
        finally
        {
            if (restored is not null)
            {
                restored.SaveExperimentState(Path.Combine(Root, name + "-after"));
                arm.StateSaved = true;
                arm.StateBytesUnchanged = new[] { "tokenizer.json", "index.json", "state.json" }.All(file =>
                    File.ReadAllBytes(Path.Combine(Root, "S0", file)).SequenceEqual(File.ReadAllBytes(Path.Combine(Root, name + "-after", file))));
            }
            Write(name + ".arm.json", arm);
        }
    }

    private static void ObservePanel(KnnLogicalUnit<string, PlanOutput> unit, Arm arm, Query[] panel, IReadOnlyDictionary<string, PlanOutput> gold)
    {
        var window = new ResourceWindow();
        foreach (var row in panel)
        {
            // The query carrier contains only the input. Gold is consumed after ExecuteAsync.
            var observation = Observe(unit, arm, row, () => gold[row.Id]);
            arm.Observations.Add(observation);
            File.AppendAllText(Path.Combine(Root, arm.Name + ".outputs.jsonl"), JsonSerializer.Serialize(observation) + "\n", new UTF8Encoding(false));
        }
        arm.PanelResources = window.End();
    }

    private static Observation Observe(KnnLogicalUnit<string, PlanOutput> unit, Arm arm, Query row, Func<PlanOutput>? readGold)
    {
        var attemptsBefore = arm.Probe.SearchAttempts;
        var completedBefore = arm.Probe.SearchesCompleted;
        var window = new ResourceWindow();
        var result = unit.ExecuteAsync(new LogicalUnitRequest<string>("P18-PRIMARY-01", "order-memory", "action-order", "code-work-orchestration",
            row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false }, new Dictionary<string, object>())).GetAwaiter().GetResult();
        var resources = window.End();
        var actual = result.IsSuccess ? result.Value!.Output : null;
        var expected = readGold?.Invoke();
        return new(row.Id, row.Split, row.Input, actual, expected, result.IsSuccess, result.ErrorCode, result.ErrorMessage,
            expected is not null && actual?.Route == expected.Route,
            expected is not null && actual is not null && actual.Steps.SequenceEqual(expected.Steps),
            expected is not null && SameOutput(actual, expected), result.Value?.Confidence,
            arm.Probe.LastHits.ToArray(), arm.Probe.LastTokenIds.ToArray(), arm.Probe.LastOriginalQuery.ToArray(), arm.Probe.LastQuery.ToArray(),
            arm.Probe.SearchAttempts - attemptsBefore, arm.Probe.SearchesCompleted - completedBefore, resources);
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
        Arms.Sum(x => x.Probe.BpeInputRows), Arms.Sum(x => x.Probe.IndexAddsCompleted), Arms.Sum(x => x.Probe.ExecuteRequests),
        Arms.Sum(x => x.Probe.SearchAttempts), Arms.Sum(x => x.Probe.SearchesCompleted), Arms.Sum(x => x.Probe.DimensionRefusals),
        Arms.Sum(x => x.Probe.TruncatedQueries), Arms.Sum(x => x.Probe.Vectorizations), Arms.Sum(x => x.Probe.RestoresCompleted));
}

public sealed record PlanOutput(string Route, ImmutableArray<string> Steps);
public sealed record Lesson(string Id, string Input, PlanOutput Output);
public sealed record Query(string Id, string Split, string Input);
public sealed record Hit(string Id, float Score);
public sealed record Observation(string Id, string Split, string Input, PlanOutput? Actual, PlanOutput? Gold, bool Success, string ErrorCode,
    string ErrorMessage, bool RouteCorrect, bool StepsCorrect, bool Correct, double? Confidence, Hit[] Hits, int[] TokenIds,
    float[] OriginalQuery, float[] ConsumedQuery, int SearchAttempts, int SearchesCompleted, ResourceResult Resources);
public sealed record ActualCounts(int TrainAttempts, int TrainsCompleted, int LessonPresentations, int BpeFitAttempts, int BpeFitsCompleted,
    int BpeInputRows, int IndexAddsCompleted, int ExecuteRequests, int SearchAttempts, int SearchesCompleted,
    int DimensionRefusals, int TruncatedQueries, int Vectorizations, int RestoresCompleted);
public sealed class ExperimentProbe
{
    public int TrainAttempts, TrainsCompleted, LessonPresentations, BpeFitAttempts, BpeFitsCompleted, BpeInputRows, IndexAddsCompleted;
    public int ExecuteRequests, SearchAttempts, SearchesCompleted, DimensionRefusals, TruncatedQueries, Vectorizations, RestoresCompleted;
    public int[] LastTokenIds { get; set; } = [];
    public Hit[] LastHits { get; set; } = [];
    public float[] LastOriginalQuery { get; set; } = [];
    public float[] LastQuery { get; set; } = [];
}
public sealed class Arm
{
    public required string Name { get; init; }
    public ExperimentProbe Probe { get; } = new();
    public bool StateSaved { get; set; }
    public bool? StateBytesUnchanged { get; set; }
    public List<Observation> Observations { get; } = [];
    public Observation? Invalid { get; set; }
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
