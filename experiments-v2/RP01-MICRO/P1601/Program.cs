using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using VectorSearch;

namespace P1601;

internal static class Program
{
    private static readonly string Host = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
    private static readonly string ResultRoot = Path.Combine(Host, "results/attempt-0001");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly List<Arm> Arms = [];
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static string Stage = "ENTRY";
    private static int ColdObservations;

    private static int Main()
    {
        Directory.CreateDirectory(ResultRoot);
        // An early exclusive claim does not allow repeating a paid fit.
        using (var claim = new FileStream(Path.Combine(ResultRoot, "runtime.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
        {
            claim.Write(Encoding.UTF8.GetBytes($"P16-PRIMARY-01; PID={Environment.ProcessId}; {DateTimeOffset.UtcNow:O}"));
        }
        try
        {
            var lessons = Lessons();
            var exam = Exam();
            var panel = lessons.Select(x => new Query(x.Id, "TRAIN", x.Input)).Concat(exam.Select(x => new Query(x.Id, "EXAM", x.Input))).ToArray();
            // The gold is stored separately: the query receives only the text, the same flags and empty metadata.
            var gold = lessons.Concat(exam).ToDictionary(x => x.Id, x => x.Output, StringComparer.Ordinal);
            Require(lessons.Length == 8 && exam.Length == 4 && panel.Select(x => x.Id).Distinct().Count() == 12, "Fixture cardinality");
            Require(!lessons.Select(x => x.Input).Intersect(exam.Select(x => x.Input), StringComparer.Ordinal).Any(), "Exact TRAIN/EXAM overlap");
            Write("fixture.json", new { Source = "35-P-fixture-packs.md:50-67 U-OR", Lessons = lessons, Exam = exam, QueryPanel = panel, Gold = gold, Families = "Same action-order template; EXAM is near paraphrase, not family-disjoint", NoMatchCase = "Not assigned" });
            Write("before.json", new { State = "NO_TRAINED_UNIT", MemoryEntries = 0, TokenizerFits = 0, NativeQueries = 0, ColdObservations = panel.Select(x => new { x.Id, x.Split, x.Input, Status = "NO_TRAINED_UNIT", Output = (PlanOutput?)null }).ToArray(), SharedByArms = true });
            ColdObservations = panel.Length;
            Stage = "A";
            RunArm("A", false, lessons, panel, gold);
            Stage = "B";
            RunArm("B", true, lessons, panel, gold);
            Stage = "COMPONENT_CONTROLS_AND_SCORING";

            // The control of only the new channel: spaces/tabs do not change the sequence of word pairs.
            // There is no BPE Encode, index Search, ExecuteAsync or additional lessons here.
            var whitespace = panel.Select(row =>
            {
                var varied = " \t" + string.Join("  \t", row.Input.Split(' ')) + "\n ";
                var original = KnnLogicalUnit<string, PlanOutput>.DirectedPairs(row.Input);
                var changed = KnnLogicalUnit<string, PlanOutput>.DirectedPairs(varied);
                return new { row.Id, Original = row.Input, Variant = varied, OriginalPairs = original, VariantPairs = changed, Equal = original.SequenceEqual(changed, StringComparer.Ordinal) };
            }).ToArray();
            Require(whitespace.All(x => x.Equal), "Directed-word-pair whitespace control");
            Write("whitespace-control.json", new { Scope = "Added pair channel only; whole-unit whitespace invariance NOT_TESTED", AdditionalNativeQueries = 0, AdditionalBpeEncodes = 0, Cases = whitespace });

            var a = Arms.Single(x => x.Name == "A");
            var b = Arms.Single(x => x.Name == "B");
            var constant = lessons[0].Output; // TRAIN majority tie resolves to u1, fixed before seeing EXAM.
            var controls = new
            {
                ConstantRoute = constant.Route,
                TrainCorrect = panel.Count(x => x.Split == "TRAIN" && Same(constant, gold[x.Id])),
                ExamCorrect = panel.Count(x => x.Split == "EXAM" && Same(constant, gold[x.Id])),
                ConstantRefusalCorrect = 0,
                ConstantRefusalCount = 12,
                AdditionalNativeQueries = 0
            };
            var geometry = Arms.Select(arm => new
            {
                arm.Name,
                Pairs = new[] { ("u1", "u5"), ("u2", "u6") }.Select(pair => new
                {
                    First = pair.Item1, Second = pair.Item2,
                    Identical = arm.Probe.TrainingVectors[pair.Item1].SequenceEqual(arm.Probe.TrainingVectors[pair.Item2]),
                    Cosine = Distances.CosineSimilarity(arm.Probe.TrainingVectors[pair.Item1], arm.Probe.TrainingVectors[pair.Item2]),
                    L2 = Distances.EuclideanDistance(arm.Probe.TrainingVectors[pair.Item1], arm.Probe.TrainingVectors[pair.Item2])
                }).ToArray()
            }).ToArray();
            var counters = Counters();
            Require(counters.FitsAttempted == 2 && counters.FitsCompleted == 2 && counters.TokenizerFitsCompleted == 2, "Two actual fits required");
            Require(counters.LessonPresentations == 16 && counters.IndexAddsCompleted == 16, "Exactly sixteen lessons");
            Require(counters.NativeQueriesAttempted == 24 && counters.NativeQueriesCompleted == 24, "Exactly twenty-four native queries");
            Require(Arms.All(x => x.Probe.QueryVectors.Count == 12 && x.Observations.Count == 12), "Complete paid panel");
            var acquired = b.TrainCorrect > controls.TrainCorrect && b.Observations.Where(x => x.Split == "TRAIN").Select(x => x.Actual?.Route).Distinct().Count() == 2;
            var validity = acquired ? "VALID_FOR_NAMED_UNIT" : "INVALID_NO_DISCRIMINATION_OVER_CONSTANT";
            Write("metrics.json", new
            {
                Experiment = "P16-PRIMARY-01", ExecutionStatus = "COMPLETED", LearningValidity = validity,
                HypothesisStatus = !acquired ? "OPEN" : b.Correct > a.Correct ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
                LearningUnit = "KNN memory of code-work order; TRAIN recall and near-paraphrase EXAM separate",
                Factor = "B adds directed adjacent-word pairs, StableHash(left + U+001F + right) modulo32, weight2, predicate half; A unmodified bag",
                CommonIndex = "Native BruteForceIndex cosine, stable insertion-order ties; no HNSW",
                Controls = controls, Geometry = geometry, Counters = counters, Arms,
                Gained = b.Observations.Where(x => x.Correct && !a.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray(),
                Lost = a.Observations.Where(x => x.Correct && !b.Observations.Single(y => y.Id == x.Id).Correct).Select(x => x.Id).ToArray(),
                AllocationDeltaTrainingBytes = b.TrainResources!.AllocatedBytes - a.TrainResources!.AllocatedBytes,
                AllocationDeltaTrainingPercent = 100.0 * (b.TrainResources.AllocatedBytes - a.TrainResources.AllocatedBytes) / a.TrainResources.AllocatedBytes,
                Architecture = new { NeuralLayers = (int?)null, NeuralParameters = (int?)null, Reason = "Non-neural BPE plus learned memory", LogicalUnitsPerArm = 1, FlowLevels = 0, ExecutedUnitDepth = 1, Gpu = "Not used" },
                RuntimeSeconds = Clock.Elapsed.TotalSeconds,
                ResourceLimits = "Single process, fixed A then B; no warmup/repeats; process peak cumulative; no causal speedup claim",
                Persistence = "Experimental tokenizer + actual vectors/id/output/config; product reload not exercised"
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", LearningValidity = validity, Stage, Counters = counters, Utc = DateTimeOffset.UtcNow });
            Console.WriteLine($"P16 terminal: A TRAIN={a.TrainCorrect}/8 EXAM={a.ExamCorrect}/4; B TRAIN={b.TrainCorrect}/8 EXAM={b.ExamCorrect}/4; 2 fits, 16 lessons, 24 queries, 12 cold observations.");
            return 0;
        }
        catch (Exception ex)
        {
            Write("failure.json", new { Stage, Error = ex.ToString(), Counters = Counters(), Utc = DateTimeOffset.UtcNow });
            Write("status.json", new { ExecutionStatus = "FAILED", LearningValidity = "UNKNOWN", Stage, Counters = Counters(), Utc = DateTimeOffset.UtcNow });
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            // We save the already performed lessons/requests even at a late error of the report.
            Write("terminal-counters.json", new { Stage, Counters = Counters(), Arms, RuntimeSeconds = Clock.Elapsed.TotalSeconds });
        }
    }

    private static void RunArm(string name, bool directed, Lesson[] lessons, Query[] panel, IReadOnlyDictionary<string, PlanOutput> gold)
    {
        var arm = new Arm { Name = name, DirectedBigrams = directed };
        Arms.Add(arm);
        var examples = lessons.Select(x => new LogicalKnnTrainingExample<string, PlanOutput>(x.Id, x.Input, x.Output with { Steps = x.Output.Steps.ToImmutableArray() }, [], ["code-work-orchestration"], [])).ToArray();
        var whole = new ResourceWindow();
        try
        {
            var fit = new ResourceWindow();
            arm.FitAttempts++;
            var trained = KnnLogicalUnit<string, PlanOutput>.Train("order-memory", "action-order", "code-work-orchestration", examples, x => x, 64, 1, 0, directed, arm.Probe);
            arm.TrainResources = fit.End();
            Require(trained.IsSuccess && trained.Value is not null, $"{name} fit failed: {trained.ErrorCode} {trained.ErrorMessage}");
            var unit = trained.Value!;
            arm.FitsCompleted++;
            arm.Manifest = unit.Manifest;
            // The native BruteForceIndex.Save throws: we save the real vectors, ids and outputs ourselves.
            unit.SaveTokenizer(Path.Combine(ResultRoot, $"{name}.tokenizer.json"));
            Write($"{name}.state.json", new { Configuration = new { Dimensions = 64, K = 1, ConfidenceFloor = 0, RequestedVocabulary = 320, unit.ActualVocabularySize, DirectedBigrams = directed, BigramWeight = directed ? 2 : 0, Index = "BruteForceIndex", Tie = "Insertion order" }, unit.Manifest, Examples = examples, Vectors = arm.Probe.TrainingVectors, RestoreClaimed = false });
            arm.TokenizerBytes = new FileInfo(Path.Combine(ResultRoot, $"{name}.tokenizer.json")).Length;
            arm.StateJsonBytes = new FileInfo(Path.Combine(ResultRoot, $"{name}.state.json")).Length;
            arm.VectorPayloadBytes = arm.Probe.TrainingVectors.Values.Sum(x => (long)x.Length * sizeof(float));

            var queryWindow = new ResourceWindow();
            foreach (var row in panel)
            {
                var request = new LogicalUnitRequest<string>("P16-PRIMARY-01", "order-memory", "action-order", "code-work-orchestration", row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false }, new Dictionary<string, object>());
                var response = unit.ExecuteAsync(request).GetAwaiter().GetResult();
                var actual = response.IsSuccess ? response.Value!.Output : null;
                var expected = gold[row.Id]; // Only the evaluator after the actual is returned.
                var observed = new Observation(row.Id, row.Split, row.Input, actual, expected, response.IsSuccess, response.ErrorCode, response.ErrorMessage, actual is not null && actual.Route == expected.Route, actual is not null && actual.Steps.SequenceEqual(expected.Steps), actual is not null && Same(actual, expected), response.Value?.Confidence, response.Value?.EvidenceIds ?? []);
                arm.Observations.Add(observed);
                Append($"{name}.outputs.jsonl", observed);
            }
            arm.QueryResources = queryWindow.End();
        }
        finally
        {
            arm.WholeResources = whole.End();
            Write($"{name}.arm.json", arm);
        }
    }

    private static Lesson[] Lessons() =>
    [
        new("u1", "review code then implement change", Review()),
        new("u2", "inspect code then implement change", Review()),
        new("u3", "review module before editing it", Review()),
        new("u4", "inspect module before editing it", Review()),
        new("u5", "implement change then review code", Build()),
        new("u6", "implement change then inspect code", Build()),
        new("u7", "edit module before reviewing it", Build()),
        new("u8", "edit module before inspecting it", Build())
    ];
    private static Lesson[] Exam() =>
    [
        new("e1", "review code before implementing change", Review()),
        new("e2", "inspect code before implementing change", Review()),
        new("e3", "implement change before reviewing code", Build()),
        new("e4", "implement change before inspecting code", Build())
    ];
    private static PlanOutput Review() => new("review-first", ["review", "implement"]);
    private static PlanOutput Build() => new("build-first", ["implement", "review"]);
    private static bool Same(PlanOutput first, PlanOutput second) => first.Route == second.Route && first.Steps.SequenceEqual(second.Steps);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Write(string file, object value)
    {
        using var stream = new FileStream(Path.Combine(ResultRoot, file), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(stream, value, Json);
        stream.WriteByte((byte)'\n');
        stream.Flush(true);
    }
    private static void Append(string file, object value) => File.AppendAllText(Path.Combine(ResultRoot, file), JsonSerializer.Serialize(value, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n", new UTF8Encoding(false));
    private static Counts Counters() => new(ColdObservations, Arms.Sum(x => x.FitAttempts), Arms.Sum(x => x.FitsCompleted), Arms.Sum(x => x.Probe.TokenizerFitAttempts), Arms.Sum(x => x.Probe.TokenizerFitsCompleted), Arms.Sum(x => x.Probe.LessonPresentations), Arms.Sum(x => x.Probe.IndexAddsCompleted), Arms.Sum(x => x.Probe.RetrievalAttempts), Arms.Sum(x => x.Probe.RetrievalCompleted), 0, 0);
}

public sealed record PlanOutput(string Route, ImmutableArray<string> Steps);
public sealed record Lesson(string Id, string Input, PlanOutput Output);
public sealed record Query(string Id, string Split, string Input);
public sealed record Hit(string Id, float Score);
public sealed record Observation(string Id, string Split, string Input, PlanOutput? Actual, PlanOutput Gold, bool IsSuccess, string ErrorCode, string ErrorMessage, bool RouteCorrect, bool StepsCorrect, bool Correct, double? Confidence, string[] EvidenceIds);
public sealed record Counts(int ColdObservations, int FitsAttempted, int FitsCompleted, int TokenizerFitAttempts, int TokenizerFitsCompleted, int LessonPresentations, int IndexAddsCompleted, int NativeQueriesAttempted, int NativeQueriesCompleted, int NeuralUpdates, int AdditionalNativeQueries);
public sealed class Probe
{
    public int TokenizerFitAttempts { get; set; }
    public int TokenizerFitsCompleted { get; set; }
    public int LessonPresentations { get; set; }
    public int IndexAddsCompleted { get; set; }
    public int RetrievalAttempts { get; set; }
    public int RetrievalCompleted { get; set; }
    public Dictionary<string, float[]> TrainingVectors { get; } = new(StringComparer.Ordinal);
    public List<float[]> QueryVectors { get; } = [];
    public List<Hit[]> Hits { get; } = [];
}
public sealed class Arm
{
    public required string Name { get; init; }
    public bool DirectedBigrams { get; init; }
    public int FitAttempts { get; set; }
    public int FitsCompleted { get; set; }
    public Probe Probe { get; } = new();
    public LogicalKnnModelManifest? Manifest { get; set; }
    public List<Observation> Observations { get; } = [];
    public ResourceResult? TrainResources { get; set; }
    public ResourceResult? QueryResources { get; set; }
    public ResourceResult? WholeResources { get; set; }
    public long TokenizerBytes { get; set; }
    public long StateJsonBytes { get; set; }
    public long VectorPayloadBytes { get; set; }
    public int Correct => Observations.Count(x => x.Correct);
    public int TrainCorrect => Observations.Count(x => x.Split == "TRAIN" && x.Correct);
    public int ExamCorrect => Observations.Count(x => x.Split == "EXAM" && x.Correct);
    public int Refusals => Observations.Count(x => !x.IsSuccess);
}
public sealed record ResourceResult(double WallMilliseconds, double CpuMilliseconds, long AllocatedBytes, long HeapBeforeBytes, long HeapAfterBytes, long WorkingSetBeforeBytes, long WorkingSetAfterBytes, long CumulativeProcessPeakBytes);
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
        _process.Refresh();
        _cpu = _process.TotalProcessorTime.TotalMilliseconds;
        _working = _process.WorkingSet64;
        _allocated = GC.GetAllocatedBytesForCurrentThread();
        _watch = Stopwatch.StartNew();
    }
    public ResourceResult End()
    {
        _watch.Stop();
        var allocation = GC.GetAllocatedBytesForCurrentThread() - _allocated;
        var heap = GC.GetTotalMemory(false);
        _process.Refresh();
        return new(_watch.Elapsed.TotalMilliseconds, _process.TotalProcessorTime.TotalMilliseconds - _cpu, allocation, _heap, heap, _working, _process.WorkingSet64, _process.PeakWorkingSet64);
    }
}
