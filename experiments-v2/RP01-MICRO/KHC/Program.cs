// The host of the experiment "one C# tree when preparing a training row" (the card KH-COST-01).
//
// What is checked. Before the table of nearest examples is trained, each training row
// is parsed into a syntax tree twice: separately for the features and separately for the label.
// Arm A leaves this as it is, arm B parses the row once and passes the ready
// tree to both functions. Everything else is the same: the same six lessons, the same admission
// threshold, the same number of neighbours, the same four control queries.
//
// The exam labels are taken from the card's rubric; the labelling function is not called on the exam.

using System.Diagnostics;
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using AGenerator = ExperimentsV2.Rp01Micro.KHC.A.ActionLabelGenerator;
using APredictor = ExperimentsV2.Rp01Micro.KHC.A.FileActionKnnPredictor;
using BGenerator = ExperimentsV2.Rp01Micro.KHC.B.ActionLabelGenerator;
using BPredictor = ExperimentsV2.Rp01Micro.KHC.B.FileActionKnnPredictor;

const string AllowedResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KHC/results";
const string ExecutorModel = "Claude Opus 5 (модель сессии по умолчанию, без override)";

var json = new JsonSerializerOptions { WriteIndented = true };

if (args.Length != 3 || args[0] != "--arm" || (args[1] != "A" && args[1] != "B"))
{
    Console.Error.WriteLine("KHC_USAGE: --arm A|B <absolute-result-directory>");
    return 2;
}

var arm = args[1];
var resultRoot = Path.GetFullPath(args[2]).Replace('\\', '/').TrimEnd('/');
if (!string.Equals(resultRoot, AllowedResultRoot, StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine($"KHC_RESULT_ROOT_NOT_ASSIGNED: expected {AllowedResultRoot}, got {resultRoot}");
    return 2;
}

// The six training rows of the card: three with a loop over an array and three without a loop.
string[] train =
[
    "class L1 { static int Sum(int[] xs,int n){int s=0;for(int i=0;i<n;i++){s+=xs[i];}return s;} }",
    "class L2 { static int Total(int[] items,int count){int total=1;for(int j=0;j<count;j++){total+=items[j];}return total;} }",
    "class L3 { static int Accumulate(int[] values,int size){int result=2;for(int k=0;k<size;k++){result+=values[k];}return result;} }",
    "class N1 { static int Sum(int[] xs,int n){int s=0;return s;} }",
    "class N2 { static int Total(int[] items,int count){int total=1;return total;} }",
    "class N3 { static int Accumulate(int[] values,int size){int result=2;return result;} }"
];

// Four control queries: two rows with a loop and two without, with other words and numbers.
string[] exam =
[
    "class QL1 { static int Collect(int[] input,int length){int accumulator=3;for(int p=0;p<length;p++){accumulator+=input[p];}return accumulator;} }",
    "class QL2 { static int Combine(int[] data,int limit){int value=4;for(int q=0;q<limit;q++){value+=data[q];}return value;} }",
    "class QN1 { static int Collect(int[] input,int length){int accumulator=3;return accumulator;} }",
    "class QN2 { static int Combine(int[] data,int limit){int value=4;return value;} }"
];

string[] examIds = ["KQ1", "KQ2", "KQ3", "KQ4"];
// The reference from the card's rubric: rows with a loop expect a method to be added, rows without a loop expect a loop.
string[] examGold = ["ADD_METHOD", "ADD_METHOD", "ADD_LOOP", "ADD_LOOP"];

Directory.CreateDirectory(resultRoot);
var startedPath = Path.Combine(resultRoot, $"{arm}.started.json");
var armPath = Path.Combine(resultRoot, $"arm-{arm}.json");

try
{
    using var marker = new FileStream(startedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(marker, new
    {
        experimentId = "KH-COST-01",
        arm,
        factor = arm == "A" ? "two parse points per training source" : "one shared syntax tree per training source",
        startedUtc = DateTimeOffset.UtcNow,
        pid = Environment.ProcessId,
        executorModel = ExecutorModel
    }, json);
}
catch (Exception error)
{
    Console.Error.WriteLine($"KHC_START_MARKER_FAILED {error.GetType().Name}: {error.Message}");
    return 1;
}

using var process = Process.GetCurrentProcess();
var labels = arm == "A" ? AGenerator.Labels : BGenerator.Labels;
var predictorA = arm == "A" ? new APredictor(k: 3) : null;
var predictorB = arm == "B" ? new BPredictor(k: 3) : null;

int TrainingSize() => arm == "A" ? predictorA!.TrainingSize : predictorB!.TrainingSize;

var logicalQueries = 0;
var guardNulls = 0;
var predictCalls = 0;

// One query of the reader: below the admission threshold it returns an empty answer, otherwise one
// computation of the features and one prediction. This is the same order as in the real facade.
string? Query(string source)
{
    logicalQueries++;
    if (TrainingSize() < 4)
    {
        guardNulls++;
        return null;
    }

    predictCalls++;
    if (arm == "A")
    {
        var features = AGenerator.FeatureVector(source);
        return labels[predictorA!.Predict(features)];
    }
    else
    {
        var features = BGenerator.FeatureVector(source);
        return labels[predictorB!.Predict(features)];
    }
}

try
{
    // Four queries before the training: the table is empty, an empty answer is expected.
    var beforeAnswers = exam.Select(Query).ToArray();
    var sizeBefore = TrainingSize();

    // The meter covers only the preparation of the six rows and the training itself.
    var allocated0 = GC.GetAllocatedBytesForCurrentThread();
    var cpu0 = process.TotalProcessorTime;
    var watch = Stopwatch.StartNew();

    (float[] Features, int Label)[] rows;
    if (arm == "A")
    {
        rows = train
            .Where(source => !string.IsNullOrWhiteSpace(source))
            .Select(source => (Features: AGenerator.FeatureVector(source), Label: AGenerator.Label(source)))
            .ToArray();
    }
    else
    {
        rows = train
            .Where(source => !string.IsNullOrWhiteSpace(source))
            .Select(source =>
            {
                var root = CSharpSyntaxTree.ParseText(source).GetRoot();
                return (Features: BGenerator.FeatureVector(root), Label: BGenerator.Label(root));
            })
            .ToArray();
    }

    var actualTrainCalls = 0;
    if (rows.Length >= 4)
    {
        if (arm == "A") predictorA!.Train(rows); else predictorB!.Train(rows);
        actualTrainCalls = 1;
    }

    watch.Stop();
    var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
    var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocated0;

    // The same four queries after the training.
    var afterAnswers = exam.Select(Query).ToArray();
    var sizeAfter = TrainingSize();

    var correct = afterAnswers.Where((answer, index) => answer == examGold[index]).Count();
    var loopGroupCorrect = afterAnswers.Take(2).Where((answer, index) => answer == examGold[index]).Count();
    var noLoopGroupCorrect = afterAnswers.Skip(2).Where((answer, index) => answer == examGold[index + 2]).Count();
    var falseAddLoopOnLoopRows = afterAnswers.Take(2).Count(answer => answer == "ADD_LOOP");

    process.Refresh();
    using (var stream = new FileStream(armPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        JsonSerializer.Serialize(stream, new
        {
            experimentId = "KH-COST-01",
            arm,
            factor = arm == "A"
                ? "the original two parse points: the feature vector and the label each parse the source"
                : "one shared syntax tree per training source, passed to both root overloads",
            executorModel = ExecutorModel,
            inputs = new
            {
                train = train.Select((source, index) => new { id = $"K{index + 1}", source }).ToArray(),
                exam = exam.Select((source, index) => new { id = examIds[index], source, gold = examGold[index] }).ToArray()
            },
            prepared = rows.Select((row, index) => new
            {
                id = $"K{index + 1}",
                label = row.Label,
                labelName = labels[row.Label],
                features = row.Features
            }).ToArray(),
            memory = new { sizeBeforeTraining = sizeBefore, sizeAfterTraining = sizeAfter, actualTrainCalls, neighbours = 3, guardThreshold = 4 },
            answers = new
            {
                beforeTraining = examIds.Select((id, index) => new { id, answer = beforeAnswers[index], gold = examGold[index] }).ToArray(),
                afterTraining = examIds.Select((id, index) => new { id, answer = afterAnswers[index], gold = examGold[index] }).ToArray()
            },
            rubric = new
            {
                correctAfterTraining = correct,
                totalQuestions = exam.Length,
                loopFamilyCorrect = loopGroupCorrect,
                noLoopFamilyCorrect = noLoopGroupCorrect,
                falseAddLoopOnLoopFamily = falseAddLoopOnLoopRows,
                constantAddLoopBaseline = 2,
                constantAddMethodBaseline = 2,
                refusalBaseline = 0
            },
            counters = new { logicalQueries, guardNulls, predictCalls, trainingRowsPrepared = rows.Length, trainingSourcesPresented = train.Length },
            costs = new
            {
                preparationAndTrainWallMs = watch.Elapsed.TotalMilliseconds,
                preparationAndTrainCpuMs = cpuMs,
                preparationAndTrainAllocatedBytes = allocatedBytes,
                wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64
            },
            parseSitesExpectedFromSource = arm == "A" ? 12 : 6,
            parseSitesNote = "expectation read from the source, not an instrumented Roslyn counter; exam parsing is not included",
            completedUtc = DateTimeOffset.UtcNow,
            exitCode = 0
        }, json);

    Console.WriteLine($"ARM_{arm}_DONE correct={correct}/{exam.Length} loopFamily={loopGroupCorrect}/2 noLoopFamily={noLoopGroupCorrect}/2 " +
                      $"rows={rows.Length} train={actualTrainCalls} queries={logicalQueries} guardNulls={guardNulls} " +
                      $"wallMs={watch.Elapsed.TotalMilliseconds:F3} cpuMs={cpuMs:F3} allocated={allocatedBytes}");
    return 0;
}
catch (Exception error)
{
    var failurePath = Path.Combine(resultRoot, $"{arm}.failed.json");
    try
    {
        using var stream = new FileStream(failurePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, new
        {
            experimentId = "KH-COST-01", arm,
            error = error.GetType().Name + ": " + error.Message,
            logicalQueries, guardNulls, predictCalls,
            failedUtc = DateTimeOffset.UtcNow, exitCode = 1
        }, json);
    }
    catch
    {
        // A failed write of the error report must not hide the error itself.
    }

    Console.Error.WriteLine($"ARM_{arm}_FAILED {error.GetType().Name}: {error.Message}");
    return 1;
}
