// Experiment KH-EXT-01: a thin shell over the copied native logic of the method memory.
// The only factor of the arms is the admission of the next training set before the destructive Train.

using System.Diagnostics;
using System.Text.Json;
using SemanticCompiler;
using SemanticCompiler.Prediction;

// One arm of the experiment: its own memory, its own admission, its own counters.
internal sealed class KhExtEntry(bool validatePairs)
{
    // A real trainable table of pairs; five neighbours by the card's contract.
    private readonly MethodKnnPredictor memory = new(k: 5);

    // The counters of actions that are compared with the planned budget of the card.
    public int LogicalQueries;
    public int GuardNulls;
    public int NativePredicts;
    public int TrainAttempts;
    public int NativeTrains;

    // The current size of the trained memory in pairs.
    public int TrainingSize => memory.TrainingSize;

    // One training input: the extraction, the diagnostic count of pairs, the admission and, if admitted, the native Train.
    public TrainStep Feed(string stageName, IReadOnlyList<string> sources)
    {
        var step = new TrainStep { Stage = stageName };
        var sizeBefore = memory.TrainingSize;

        // The measurement covers only Extract + admission + Train; writing JSON and the questions are outside the interval.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var cpuBefore = Process.GetCurrentProcess().TotalProcessorTime;
        var watch = Stopwatch.StartNew();

        var methods = new List<PackedMethod>();
        var errors = new List<string>();
        for (short fileId = 0; fileId < Math.Min(sources.Count, short.MaxValue); fileId++)
        {
            var extracted = MethodExtractor.Extract(sources[fileId], fileId);
            if (extracted.IsSuccess)
            {
                methods.AddRange(extracted.Value!);
            }
            else
            {
                // An error does not turn into a lesson: record the original ErrorCode/ErrorMessage.
                errors.Add($"{extracted.ErrorCode}: {extracted.ErrorMessage}");
            }
        }

        int eligible = 0;
        for (int i = 0; i < methods.Count - 1; i++)
        {
            if (methods[i].FileId == methods[i + 1].FileId
                && methods[i + 1].IndexInFile == methods[i].IndexInFile + 1)
            {
                eligible++;
            }
        }

        bool accepted = validatePairs ? eligible >= 4 : methods.Count >= 4;
        TrainAttempts++;
        if (accepted)
        {
            memory.Train(methods);
            NativeTrains++;
        }

        watch.Stop();
        var cpuMs = (Process.GetCurrentProcess().TotalProcessorTime - cpuBefore).TotalMilliseconds;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        // The prepared methods are saved from the same pass, a repeated Extract is not performed.
        step.SourceCount = sources.Count;
        step.Methods = methods
            .Select(m => new PreparedMethod
            {
                PackedString = m.PackedString,
                KindBag = m.KindBag.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                FileId = m.FileId,
                IndexInFile = m.IndexInFile
            })
            .ToArray();
        step.ExtractErrors = errors.ToArray();
        step.EligiblePairs = eligible;
        step.Accepted = accepted;
        step.TrainCalled = accepted;
        step.SizeBefore = sizeBefore;
        step.SizeAfter = memory.TrainingSize;
        step.WallMs = watch.Elapsed.TotalMilliseconds;
        step.CpuMs = cpuMs;
        step.AllocatedBytes = allocated;
        return step;
    }

    // The reader is exactly by the card: a closed guard, then the native Predict by the last method of the query.
    public string? Query(string source)
    {
        LogicalQueries++;
        if (memory.TrainingSize < 4) { GuardNulls++; return null; }
        var extracted = MethodExtractor.Extract(source);
        if (!extracted.IsSuccess || extracted.Value!.Count == 0) return null;
        NativePredicts++;
        return memory.Predict(extracted.Value[^1]);
    }

    // One panel of four exam queries.
    public QueryPanel Panel(string panelName, IReadOnlyList<string> queries, string gold)
    {
        var answers = queries.Select(Query).ToArray();
        return new QueryPanel
        {
            Panel = panelName,
            SizeAtPanel = memory.TrainingSize,
            Answers = answers,
            NonNull = answers.Count(a => a is not null),
            Correct = answers.Count(a => a == gold)
        };
    }
}

// One training input with its costs.
internal sealed class TrainStep
{
    public string Stage { get; set; } = "";
    public int SourceCount { get; set; }
    public PreparedMethod[] Methods { get; set; } = [];
    public string[] ExtractErrors { get; set; } = [];
    public int EligiblePairs { get; set; }
    public bool Accepted { get; set; }
    public bool TrainCalled { get; set; }
    public int SizeBefore { get; set; }
    public int SizeAfter { get; set; }
    public double WallMs { get; set; }
    public double CpuMs { get; set; }
    public long AllocatedBytes { get; set; }
}

// A prepared method in the form in which the training input received it.
internal sealed class PreparedMethod
{
    public string PackedString { get; set; } = "";
    public string[] KindBag { get; set; } = [];
    public short FileId { get; set; }
    public int IndexInFile { get; set; }
}

// One question panel and its raw answers.
internal sealed class QueryPanel
{
    public string Panel { get; set; } = "";
    public int SizeAtPanel { get; set; }
    public string?[] Answers { get; set; } = [];
    public int NonNull { get; set; }
    public int Correct { get; set; }
}

// The entry point: exactly one arm per launch.
internal static class Program
{
    // The training set T1: one file with five methods, the four next labels equal Loop.
    private const string T1Source =
        "class Seed { int Start(){return 1;} void Stage1(){for(int i=0;i<2;i++) {}} void Stage2(){for(int j=0;j<3;j++) {}} void Stage3(){for(int k=0;k<4;k++) {}} void Stage4(){for(int n=0;n<5;n++) {}} }";

    // The training set T2: four different files with one method each; it forms no adjacent pairs.
    private static readonly string[] T2Sources =
    [
        "class NewA { int OnlyA(){return 10;} }",
        "class NewB { int OnlyB(){return 20;} }",
        "class NewC { int OnlyC(){return 30;} }",
        "class NewD { int OnlyD(){return 40;} }"
    ];

    // The exam: four queries, they are not passed to Train.
    private static readonly string[] ExamSources =
    [
        "class QueryA { int BeforeStage(){return 7;} }",
        "class QueryB { void BeforeStage(){for(int x=0;x<7;x++) {}} }",
        "class QueryC { void BeforeStage(){for(int x=0;x<8;x++) {int y=x+1;}} }",
        "class QueryD { void BeforeStage(){foreach(int x in new int[]{1,2}) {}} }"
    ];

    // The expected next stage on all four queries.
    private const string Gold = "Loop";

    private static int Main(string[] args)
    {
        if (args.Length != 3 || args[0] != "--arm" || (args[1] != "A" && args[1] != "B"))
        {
            Console.Error.WriteLine("Usage: --arm A|B <absolute-result-directory>");
            return 2;
        }

        var arm = args[1];
        var resultRoot = args[2];
        Directory.CreateDirectory(resultRoot);

        // An early protection against a repeated launch of the same arm: the marker is created only once.
        var marker = Path.Combine(resultRoot, $"{arm}.started.json");
        try
        {
            using var markerStream = new FileStream(marker, FileMode.CreateNew, FileAccess.Write);
            using var markerWriter = new StreamWriter(markerStream);
            markerWriter.Write(JsonSerializer.Serialize(new
            {
                arm,
                startedUtc = DateTime.UtcNow.ToString("o"),
                processId = Environment.ProcessId
            }));
        }
        catch (IOException)
        {
            Console.Error.WriteLine($"Marker already exists: {marker}. Previous attempt preserved; no retry.");
            return 3;
        }

        var receiptPath = Path.Combine(resultRoot, $"arm-{arm}.json");
        var entry = new KhExtEntry(validatePairs: arm == "B");
        var receipt = new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["factor"] = arm == "B" ? "eligiblePairs>=4 before native Train" : "allMethods.Count>=4 (native admission)",
            ["useMethodKnn"] = true,
            ["stack"] = "CSharp",
            ["k"] = 5,
            ["gold"] = Gold,
            ["t1Source"] = T1Source,
            ["t2Sources"] = T2Sources,
            ["examSources"] = ExamSources
        };

        try
        {
            // The stages exactly by the card: Q0 -> T1 -> Q1 -> T2 -> Q2.
            receipt["q0"] = entry.Panel("Q0", ExamSources, Gold);
            receipt["t1"] = entry.Feed("T1", [T1Source]);
            receipt["q1"] = entry.Panel("Q1", ExamSources, Gold);
            receipt["t2"] = entry.Feed("T2", T2Sources);
            receipt["q2"] = entry.Panel("Q2", ExamSources, Gold);

            var q1 = (QueryPanel)receipt["q1"]!;
            var q2 = (QueryPanel)receipt["q2"]!;

            // The retention is counted relative to its own right answers at Q1 and not out of four.
            receipt["retainedFromQ1"] = Enumerable
                .Range(0, ExamSources.Length)
                .Count(i => q1.Answers[i] == Gold && q2.Answers[i] == Gold);
            receipt["q1CorrectDenominator"] = q1.Correct;

            receipt["logicalQueries"] = entry.LogicalQueries;
            receipt["guardNulls"] = entry.GuardNulls;
            receipt["nativePredicts"] = entry.NativePredicts;
            receipt["trainAttempts"] = entry.TrainAttempts;
            receipt["nativeTrains"] = entry.NativeTrains;
            receipt["finalTrainingSize"] = entry.TrainingSize;

            var self = Process.GetCurrentProcess();
            self.Refresh();
            receipt["wholeProcessPeakWorkingSetBytes"] = self.PeakWorkingSet64;
            receipt["completed"] = true;

            File.WriteAllText(receiptPath, JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception ex)
        {
            // An error means a partial receipt and a nonzero exit, without a repeated launch.
            receipt["completed"] = false;
            receipt["error"] = $"{ex.GetType().Name}: {ex.Message}";
            File.WriteAllText(Path.Combine(resultRoot, $"arm-{arm}.partial.json"),
                JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
