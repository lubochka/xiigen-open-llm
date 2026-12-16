using System.Diagnostics;
using System.Text.Json;
using ALabel = Ng01.SourceA.ActionLabelGenerator;
using BLabel = Ng01.SourceB.ActionLabelGenerator;

internal sealed record Sample(string Id, string Source, string Expected, string Group);
internal sealed record Answer(string Id, string Expected, string? Actual, bool Correct);

internal static class Program
{
    private static readonly string[] Names =
        ["ADD_NULL_CHECK", "ADD_LOOP", "REFACTOR_EXTRACT", "ADD_METHOD"];
    private static readonly Sample[] Lessons =
    [
        new("T01", "class L1{int F(string? x,int n){if(n is >0)return x.Length;return 0;}}", "ADD_NULL_CHECK", "unrelated-int"),
        new("T02", "class L2{int G(string? a,int count){if(count is >1)return a.Length;return 1;}}", "ADD_NULL_CHECK", "unrelated-int"),
        new("T03", "class L3{int H(string? text,int size){if(size is >2)return text.Length;return 2;}}", "ADD_NULL_CHECK", "unrelated-int"),
        new("T04", "class L4{int F(string? x){if(x==null)return 0;return x.Length;}}", "ADD_METHOD", "null-literal"),
        new("T05", "class L5{int G(string? a){if(a==null)return 1;return a.Length;}}", "ADD_METHOD", "null-literal"),
        new("T06", "class L6{int H(string? text){if(text==null)return 2;return text.Length;}}", "ADD_METHOD", "null-literal"),
        new("T07", "class L7{int F(object? x){if(x is string s)return s.Length;return 0;}}", "ADD_METHOD", "type-pattern"),
        new("T08", "class L8{int G(object? a){if(a is string b)return b.Length;return 1;}}", "ADD_METHOD", "type-pattern"),
        new("T09", "class L9{int H(object? value){if(value is string text)return text.Length;return 2;}}", "ADD_METHOD", "type-pattern"),
        new("T10", "class L10{int F(int? x){if(x is >0)return x.Value;return 0;}}", "ADD_METHOD", "nullable-int"),
        new("T11", "class L11{int G(int? a){if(a is >1)return a.Value;return 1;}}", "ADD_METHOD", "nullable-int"),
        new("T12", "class L12{int H(int? value){if(value is >2)return value.Value;return 2;}}", "ADD_METHOD", "nullable-int")
    ];
    private static readonly Sample[] Queries =
    [
        new("Q1", "class Q1{int Read(string? item,int limit){if(limit is >3)return item.Length;return 3;}}", "ADD_NULL_CHECK", "unrelated-int"),
        new("Q2", "class Q2{int Read(string? item){if(item==null)return 3;return item.Length;}}", "ADD_METHOD", "null-literal"),
        new("Q3", "class Q3{int Read(object? item){if(item is string content)return content.Length;return 3;}}", "ADD_METHOD", "type-pattern"),
        new("Q4", "class Q4{int Read(int? item){if(item is >3)return item.Value;return 3;}}", "ADD_METHOD", "nullable-int")
    ];

    private static int Main(string[] args)
    {
        if (args.Length != 2 || (args[0] != "A" && args[0] != "B"))
        {
            Console.Error.WriteLine("Usage: Ng01Runner A|B C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/NG01/r/attempt-0001");
            return 2;
        }
        var arm = args[0];
        var output = Path.GetFullPath(args[1]);
        if (!Directory.Exists(output))
        {
            Console.Error.WriteLine("The assigned result directory must already exist.");
            return 2;
        }
        var rawPath = Path.Combine(output, "arm-" + arm + ".json");
        var failurePath = Path.Combine(output, "failure-" + arm + ".json");
        if (File.Exists(rawPath) || File.Exists(failurePath))
        {
            Console.Error.WriteLine("Existing arm artifacts must not be overwritten.");
            return 2;
        }

        var stage = "initialize";
        var featureIssued = 0; var featureCompleted = 0;
        var labelIssued = 0; var labelCompleted = 0;
        var trainIssued = 0; var trainCompleted = 0;
        var predictIssued = 0; var predictCompleted = 0;
        var logicalQueries = 0; var guardBlocked = 0;
        try
        {
            using var trainingClaim = new FileStream(Path.Combine(output, "training-" + arm + ".claim"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var a = arm == "A" ? new Ng01.SourceA.FileActionKnnPredictor(3) : null;
            var b = arm == "B" ? new Ng01.SourceB.FileActionKnnPredictor(3) : null;
            Func<string, float[]> feature = arm == "A" ? ALabel.FeatureVector : BLabel.FeatureVector;
            Func<string, int> label = arm == "A" ? ALabel.Label : BLabel.Label;
            Func<int> count = arm == "A" ? () => a!.TrainingSize : () => b!.TrainingSize;
            Action<IReadOnlyList<(float[] Features, int Label)>> train =
                arm == "A" ? a!.Train : b!.Train;
            Func<float[], int> predict = arm == "A" ? a!.Predict : b!.Predict;

            float[] Features(string source)
            {
                featureIssued++;
                var value = feature(source);
                featureCompleted++;
                return value;
            }
            string? Read(float[] vector)
            {
                logicalQueries++;
                if (count() < 4) { guardBlocked++; return null; }
                predictIssued++;
                var value = predict(vector);
                predictCompleted++;
                return Names[value];
            }

            stage = "exam-features";
            var queryVectors = Queries.Select(query => Features(query.Source)).ToArray();
            stage = "before";
            var rowsBefore = count();
            var before = new List<Answer>();
            for (var i = 0; i < Queries.Length; i++)
            {
                var actual = Read(queryVectors[i]);
                before.Add(new(Queries[i].Id, Queries[i].Expected, actual,
                    actual == Queries[i].Expected));
            }

            stage = "training";
            using var process = Process.GetCurrentProcess();
            var stopwatch = new Stopwatch();
            process.Refresh();
            var cpuBefore = process.TotalProcessorTime.TotalMilliseconds;
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var collectionsBefore = GC.CollectionCount(0);
            stopwatch.Start();
            var rows = new (float[] Features, int Label)[Lessons.Length];
            for (var i = 0; i < Lessons.Length; i++)
            {
                var vector = Features(Lessons[i].Source);
                labelIssued++;
                var target = label(Lessons[i].Source);
                labelCompleted++;
                rows[i] = (vector, target);
            }
            trainIssued++;
            train(rows);
            trainCompleted++;
            stopwatch.Stop();
            var allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            var gen0Collections = GC.CollectionCount(0) - collectionsBefore;
            process.Refresh();
            var cpuMilliseconds = process.TotalProcessorTime.TotalMilliseconds - cpuBefore;
            var rowsAfter = count();

            stage = "after";
            var after = new List<Answer>();
            for (var i = 0; i < Queries.Length; i++)
            {
                var actual = Read(queryVectors[i]);
                after.Add(new(Queries[i].Id, Queries[i].Expected, actual,
                    actual == Queries[i].Expected));
            }

            stage = "record";
            var result = new
            {
                experiment = "NG01", arm,
                sourceCommit = "0b76ab950d82534f5904005dda096545505ae307",
                domain = "C# programming; nullable receiver guard",
                learner = "native source-copy FileActionKnnPredictor",
                model = new { k = 3, expectedFeatureDimensions = 30,
                    neuralLayers = 0, trainableNeuralLayers = 0, optimizerSteps = 0 },
                rowsBefore, rowsAfter,
                training = Lessons.Select((sample, i) => new
                {
                    sample.Id, sample.Source, sample.Group, sample.Expected,
                    actualLabel = Names[rows[i].Label],
                    labelCorrect = Names[rows[i].Label] == sample.Expected,
                    features = rows[i].Features
                }).ToArray(),
                queryData = Queries, queryVectors, before, after,
                correctBefore = before.Count(value => value.Correct),
                correctAfter = after.Count(value => value.Correct),
                cost = new
                {
                    measuredRegion = "12 native FeatureVector + 12 native Label + 1 native Train",
                    wallMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
                    cpuMilliseconds, allocatedBytes, gen0Collections,
                    storedFeatureAndLabelPayloadBytes =
                        rows.Sum(row => (long)row.Features.Length * sizeof(float) + sizeof(int)),
                    retainedHeapBytes = (long?)null,
                    processPeakBytes = (long?)null,
                    vramBytes = (long?)null
                },
                calls = new
                {
                    featureIssued, featureCompleted, labelIssued, labelCompleted,
                    trainIssued, trainCompleted, predictIssued, predictCompleted,
                    logicalQueries, guardBlocked, generateCalls = 0,
                    compileFacadeCalls = 0, warmupCalls = 0, retryCalls = 0
                },
                scope = "family recall, not unseen-family generalization; full facade not run"
            };
            WriteNew(rawPath, result);
            return 0;
        }
        catch (Exception error)
        {
            WriteNew(failurePath, new
            {
                experiment = "NG01", arm, stage, error = error.ToString(),
                featureIssued, featureCompleted, labelIssued, labelCompleted,
                trainIssued, trainCompleted, predictIssued, predictCompleted,
                logicalQueries, guardBlocked
            });
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void WriteNew(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }
}
