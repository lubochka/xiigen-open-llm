using System.Diagnostics;
using System.Text;
using System.Text.Json;
using SemanticCompiler;

string? createdDirectory = null;
string stage = "arguments";
int addIssued = 0, addCompleted = 0, queryIssued = 0, queryCompleted = 0;
try
{
    if (args.Length != 3 || args[0] != "--arm" || (args[1] != "A" && args[1] != "B"))
        throw new ArgumentException("Expected --arm A|B absolute-output-directory");
    var arm = args[1];
    var expected = Path.GetFullPath(
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/" + arm);
    var output = Path.GetFullPath(args[2]);
    if (!string.Equals(output, expected, StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("Output differs from the card");
    if (Directory.Exists(output) || File.Exists(output))
        throw new IOException("Existing result is preserved; no retry or overwrite");
    Directory.CreateDirectory(output);
    createdDirectory = output;

    var train = new[]
    {
        new Lesson("T1", "book", new[]{0}, new[]{8}, "книга", 1),
        new Lesson("T2", "book", new[]{3}, new[]{7}, "бронировать", 1)
    };
    var exam = new[]
    {
        new Query("Q1", "book", new[]{0,9}, new[]{8}),
        new Query("Q2", "book", new[]{3,4}, new[]{7}),
        new Query("Q3", "book", new[]{0,9}, new[]{8}),
        new Query("Q4", "book", new[]{3,4}, new[]{9,7})
    };
    var submitted = train.Select(x => arm == "A"
        ? x with { Before = Array.Empty<int>(), After = Array.Empty<int>() }
        : x).ToArray();
    var entries = submitted.Select(x => new ContextualDictionary.DictionaryEntry(
        x.Word, x.Before, x.After, x.Translation, x.Priority)).ToArray();
    var learner = new ContextualDictionary();
    var answers = new List<Answer>();
    var observations = new List<Cost>();
    void ReadExam(string phaseName)
    {
        foreach (var q in exam)
        {
            queryIssued++;
            var actual = learner.TranslateWithContext(q.Word, q.Before, q.After);
            queryCompleted++;
            answers.Add(new Answer(phaseName, q.Id, actual));
        }
    }
    stage = "before-query";
    observations.Add(Measure(stage, () => ReadExam("before")));
    stage = "AddEntry-two-lessons";
    observations.Add(Measure(stage, () =>
    {
        foreach (var entry in entries)
        {
            addIssued++;
            learner.AddEntry(entry);
            addCompleted++;
        }
    }));
    stage = "after-query";
    observations.Add(Measure(stage, () => ReadExam("after")));

    stage = "write-report";
    SaveNew(Path.Combine(output, "raw.json"), new
    {
        arm,
        binding = typeof(ContextualDictionary).AssemblyQualifiedName,
        train, submitted, exam, answers, observations,
        counts = new { addIssued, addCompleted, queryIssued, queryCompleted },
        suppliedPosInts = submitted.Sum(x => x.Before.Length + x.After.Length),
        observationPayloadBytes = JsonSerializer.SerializeToUtf8Bytes(submitted).Length,
        stateEvidence = "submitted AddEntry arguments and successful calls; not a private-state export or checkpoint",
        neuralModelLayers = (int?)null,
        unitFlowLevels = (int?)null
    });
    return 0;
}
catch (Exception error)
{
    if (createdDirectory is not null)
        SaveNew(Path.Combine(createdDirectory, "failure.json"),
            new { error = error.ToString(), stage, status = "INCOMPLETE",
                addIssued, addCompleted, queryIssued, queryCompleted, accuracy = (double?)null });
    Console.Error.WriteLine(error);
    return 1;
}

static Cost Measure(string stage, Action action)
{
    using var process = Process.GetCurrentProcess();
    var gc0 = GC.CollectionCount(0);
    var gc1 = GC.CollectionCount(1);
    var gc2 = GC.CollectionCount(2);
    var allocated0 = GC.GetTotalAllocatedBytes(true);
    var cpu0 = process.TotalProcessorTime.TotalMilliseconds;
    var timer = Stopwatch.StartNew();
    action();
    timer.Stop();
    var cpu = process.TotalProcessorTime.TotalMilliseconds - cpu0;
    var allocated = GC.GetTotalAllocatedBytes(true) - allocated0;
    process.Refresh();
    return new Cost(stage, timer.Elapsed.TotalMilliseconds, cpu, allocated,
        GC.CollectionCount(0)-gc0, GC.CollectionCount(1)-gc1, GC.CollectionCount(2)-gc2,
        GC.GetTotalMemory(false), process.WorkingSet64, process.PeakWorkingSet64,
        Stopwatch.Frequency);
}
static void SaveNew(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
}
record Lesson(string Id, string Word, int[] Before, int[] After, string Translation, int Priority);
record Query(string Id, string Word, int[] Before, int[] After);
record Answer(string Stage, string Id, string Actual);
record Cost(string Stage, double WallMs, double CpuMs, long AllocatedBytes,
    int Gen0, int Gen1, int Gen2, long ManagedHeapBytes, long WorkingSetBytes,
    long WholeProcessPeakBytes, long StopwatchFrequency);
