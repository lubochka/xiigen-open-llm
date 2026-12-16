using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;

namespace P1701;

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
            claim.Write(Encoding.UTF8.GetBytes($"P17-PRIMARY-01 PID={Environment.ProcessId}; {DateTimeOffset.UtcNow:O}"));
        try
        {
            var train = Lessons();
            var exam = Exam();
            var added = new Lesson("u9", "inspect change then implement code", Review());
            var panel = train.Select(x => new Query(x.Id, "TRAIN", x.Input))
                .Concat(exam.Select(x => new Query(x.Id, "EXAM", x.Input))).ToArray();
            var afterPanel = panel.Append(new Query(added.Id, "NEW", added.Input)).ToArray();
            var gold = train.Concat(exam).Append(added).ToDictionary(x => x.Id, x => x.Output, StringComparer.Ordinal);
            Require(train.Length == 8 && exam.Length == 4 && afterPanel.Select(x => x.Id).Distinct().Count() == 13, "Fixture cardinality");
            Require(!train.Append(added).Select(x => x.Input).Intersect(exam.Select(x => x.Input)).Any(), "TRAIN/EXAM exact overlap");
            Write("fixture.json", new { Train = train, Exam = exam, Added = added, Panel = panel, AfterPanel = afterPanel,
                Families = "Near paraphrases of the same order template; not family-disjoint", Source = "35-P-fixture-packs.md:50-67 + P17 PRIMARY u9" });
            Write("before.json", new { State = "NO_TRAINED_UNIT", NativeQueries = 0,
                Observations = panel.Select(x => new { x.Id, x.Split, x.Input, Status = "NO_TRAINED_UNIT", Output = (PlanOutput?)null }).ToArray() });
            ColdObservations = 12;

            Stage = "S0_FIT";
            var s0 = NewArm("S0");
            var fitWindow = new ResourceWindow();
            var trained = KnnLogicalUnit<string, PlanOutput>.Train("order-memory", "action-order", "code-work-orchestration",
                train.Select(ToExample).ToArray(), x => x, 64, 1, 0);
            s0.TrainingResources = fitWindow.End();
            Require(trained.IsSuccess && trained.Value is not null, $"S0 Train failed: {trained.ErrorCode}: {trained.ErrorMessage}");
            var unit = trained.Value!;
            unit.SaveExperimentState(Path.Combine(Root, "S0"));
            s0.StateSaved = true;
            Stage = "S0_QUALIFICATION";
            Observe(unit, s0, panel, gold);
            Write("S0.arm.json", s0);
            Require(s0.TrainCorrect == 8 && s0.Observations.Where(x => x.Split == "TRAIN").Select(x => x.Actual!.Route).Distinct().Count() == 2,
                "Retention requires all eight original lessons acquired before intervention");

            Stage = "NO_REFIT_CONTROL";
            Write("no-refit-control.json", unit.NoRefitControl(Path.Combine(Root, "S0")));
            RunArm("A", false, added, afterPanel, gold);
            RunArm("B", true, added, afterPanel, gold);
            Stage = "SCORE_SAVED_OUTPUTS";
            var a = Arms.Single(x => x.Name == "A");
            var b = Arms.Single(x => x.Name == "B");
            var counts = Counts();
            Require(counts.NewLessons == 10 && counts.BpeFitAttempts == 3 && counts.BpeFitsCompleted == 3, "Exact lesson/fit budget");
            Require(counts.InitialIndexBuilds == 1 && counts.RebuildAttempts == 2 && counts.RebuildsCompleted == 2 && counts.IndexAddsCompleted == 26, "Index budget");
            Require(counts.QueryAttempts == 38 && counts.QueriesCompleted == 38 && ColdObservations == 12, "Query/observation budget");
            Require(counts.NoRefitControlEncodes == 8 && counts.BpeInputRows == 26 && counts.Vectorizations == 64, "Encoding and reprocessed-row budget");
            var gained = b.Observations.Where(x => x.Correct && !a.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            var lost = a.Observations.Where(x => x.Correct && !b.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray();
            Write("metrics.json", new
            {
                Experiment = "P17-PRIMARY-01", ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT",
                HypothesisStatus = gained.Length > 0 ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                Factor = "After same BPE refit: A reuses eight stale vectors, B reencodes all nine; native HNSW on both",
                ProductBoundary = "Native Train already refits and reencodes whole corpus; A is an experimental counterfactual, not current product behavior",
                Counts = counts, ColdObservations, TotalObservations = ColdObservations + counts.QueriesCompleted, Arms, Gained = gained, Lost = lost,
                LostFromS0 = new[] { a, b }.Select(arm => new { arm.Name, Ids = s0.Observations.Where(x => x.Correct && !arm.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray() }).ToArray(),
                Controls = new { ConstantRoute = "review-first", S0TrainCorrect = 4, AfterTrainCorrect = 5, ExamCorrect = 2,
                    ConstantRefusalCorrect = 0, ExtraNativeQueries = 0, NoRefitControl = "8/8 bitwise vector equality; zero fits/rebuilds/queries" },
                Architecture = new { Dimensions = 64, K = 1, ConfidenceFloor = 0, RequestedBpeVocabulary = 320,
                    HnswM = 8, EfConstruction = 64, EfSearch = 32, NeuralLayers = (int?)null, NeuralParameters = (int?)null,
                    UnitCount = 1, UnitDepth = 1, FlowLevels = 0, Gpu = "Not used" },
                IndexRng = "Native static Random has no exposed seed/state. Saved native graph retained. With N<=9, m8 and ef32/64, layer0 contains all neighbors and ranking tie is insertion ID; no RNG-restoration claim",
                ResourceBoundary = "Fixed S0 then A then B; no repetitions or warmups. Process peak cumulative. Query window includes JSONL output writes; train-total includes restore/persistence. BPE fit and vector-encode/index-rebuild measured separately",
                RuntimeSeconds = Clock.Elapsed.TotalSeconds
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", LearningValidity = "VALID_FOR_NAMED_UNIT", Stage, Counts = counts, Utc = DateTimeOffset.UtcNow });
            Console.WriteLine($"P17 terminal: S0={s0.Correct}/12; A old={a.TrainCorrect}/8 exam={a.ExamCorrect}/4 new={a.NewCorrect}/1; B old={b.TrainCorrect}/8 exam={b.ExamCorrect}/4 new={b.NewCorrect}/1; gained={gained.Length}, lost={lost.Length}; 10 lessons, 3 BPE fits, 2 rebuilds, 38 queries + 12 cold.");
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

    private static void RunArm(string name, bool reencodeOld, Lesson added, Query[] panel, IReadOnlyDictionary<string, PlanOutput> gold)
    {
        Stage = name + "_RESTORE_REFIT_REBUILD";
        var arm = NewArm(name);
        var window = new ResourceWindow();
        try
        {
            var restored = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(Path.Combine(Root, "S0"), x => x);
            var after = restored.AddWithRefit(ToExample(added), reencodeOld, Path.Combine(Root, "S0"), Path.Combine(Root, name), out var refit, out var rebuild);
            arm.BpeResources = refit;
            arm.RebuildResources = rebuild;
            after.SaveExperimentState(Path.Combine(Root, name));
            arm.StateSaved = true;
            arm.TrainingResources = window.End();
            var saved = JsonSerializer.Deserialize<SavedIndex>(File.ReadAllText(Path.Combine(Root, name, "index.json")))!;
            arm.IndexIds = saved.Ids;
            Require(saved.Ids.Length == 9 && saved.Ids.Distinct().Count() == 9 && saved.Ids.SequenceEqual(Lessons().Select(x => x.Id).Append("u9")), "Exact nine stored IDs");
            // Immediate retention readout; there is no repair fit before or after it.
            Stage = name + "_IMMEDIATE_RETENTION";
            Observe(after, arm, panel, gold);
        }
        finally { Write(name + ".arm.json", arm); }
    }

    private static void Observe(KnnLogicalUnit<string, PlanOutput> unit, Arm arm, Query[] panel, IReadOnlyDictionary<string, PlanOutput> gold)
    {
        var window = new ResourceWindow();
        foreach (var row in panel)
        {
            var result = unit.ExecuteAsync(new LogicalUnitRequest<string>("P17-PRIMARY-01", "order-memory", "action-order", "code-work-orchestration",
                row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false }, new Dictionary<string, object>())).GetAwaiter().GetResult();
            var actual = result.IsSuccess ? result.Value!.Output : null;
            var expected = gold[row.Id]; // evaluator sees gold only after native consumer returns.
            var observed = new Observation(row.Id, row.Split, row.Input, actual, expected, result.IsSuccess,
                result.ErrorCode, result.ErrorMessage, actual?.Route == expected.Route,
                actual is not null && actual.Steps.SequenceEqual(expected.Steps),
                actual is not null && actual.Route == expected.Route && actual.Steps.SequenceEqual(expected.Steps),
                result.Value?.Confidence, arm.Probe.LastHits.ToArray(), arm.Probe.LastTokenIds.ToArray());
            arm.Observations.Add(observed);
            File.AppendAllText(Path.Combine(Root, arm.Name + ".outputs.jsonl"), JsonSerializer.Serialize(observed) + "\n", new UTF8Encoding(false));
        }
        arm.QueryResources = window.End();
    }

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
    private static ActualCounts Counts() => new(Arms.Sum(x => x.Probe.NewLessons), Arms.Sum(x => x.Probe.BpeFitAttempts),
        Arms.Sum(x => x.Probe.BpeFitsCompleted), Arms.Sum(x => x.Probe.BpeInputRows), Arms.Sum(x => x.Probe.InitialIndexBuilds),
        Arms.Sum(x => x.Probe.RebuildAttempts), Arms.Sum(x => x.Probe.RebuildsCompleted), Arms.Sum(x => x.Probe.IndexAddsCompleted),
        Arms.Sum(x => x.Probe.QueryAttempts), Arms.Sum(x => x.Probe.QueriesCompleted), Arms.Sum(x => x.Probe.Vectorizations),
        Arms.Sum(x => x.Probe.NoRefitControlEncodes), Arms.Sum(x => x.Probe.RestoresCompleted));
}

public sealed record PlanOutput(string Route, ImmutableArray<string> Steps);
public sealed record Lesson(string Id, string Input, PlanOutput Output);
public sealed record Query(string Id, string Split, string Input);
public sealed record Hit(string Id, float Score);
public sealed record Observation(string Id, string Split, string Input, PlanOutput? Actual, PlanOutput Gold, bool Success, string ErrorCode,
    string ErrorMessage, bool RouteCorrect, bool StepsCorrect, bool Correct, double? Confidence, Hit[] Hits, int[] TokenIds);
public sealed record ActualCounts(int NewLessons, int BpeFitAttempts, int BpeFitsCompleted, int BpeInputRows, int InitialIndexBuilds,
    int RebuildAttempts, int RebuildsCompleted, int IndexAddsCompleted, int QueryAttempts, int QueriesCompleted, int Vectorizations,
    int NoRefitControlEncodes, int RestoresCompleted);
public sealed class ExperimentProbe
{
    public int NewLessons, BpeFitAttempts, BpeFitsCompleted, BpeInputRows, InitialIndexBuilds, RebuildAttempts, RebuildsCompleted;
    public int IndexAddsCompleted, QueryAttempts, QueriesCompleted, Vectorizations, NoRefitControlEncodes, RestoresCompleted;
    public int ReusedOldVectors, RebuildEncodedRows;
    public Dictionary<string, int[]> TrainingTokens { get; } = new(StringComparer.Ordinal);
    public int[] LastTokenIds { get; set; } = [];
    public Hit[] LastHits { get; set; } = [];
}
public sealed class Arm
{
    public required string Name { get; init; }
    public ExperimentProbe Probe { get; } = new();
    public bool StateSaved { get; set; }
    public string[] IndexIds { get; set; } = [];
    public List<Observation> Observations { get; } = [];
    public ResourceResult? TrainingResources { get; set; }
    public ResourceResult? BpeResources { get; set; }
    public ResourceResult? RebuildResources { get; set; }
    public ResourceResult? QueryResources { get; set; }
    public int Correct => Observations.Count(x => x.Correct);
    public int TrainCorrect => Observations.Count(x => x.Split == "TRAIN" && x.Correct);
    public int ExamCorrect => Observations.Count(x => x.Split == "EXAM" && x.Correct);
    public int NewCorrect => Observations.Count(x => x.Split == "NEW" && x.Correct);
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
