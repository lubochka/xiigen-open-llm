// Experiment HIERARCHICAL-LOCAL-HISTORY-01: address the trained state inside the right cluster.
// Eight trainings of the hierarchy (reader A/B × order canonical/permuted × state before/after),
// 24 native calls of Train, 16 assigned queries in each condition.
// The card: docs/plans/replanning-possible-diffs/experimets/cards/HIERARCHICAL-LOCAL-HISTORY-01.md

using System.Diagnostics;                 // a monotonic clock for the time of training and reading
using System.Reflection;                  // the diagnostic reading of the trained model's counters without editing the copy
using System.Security.Cryptography;       // the fingerprints of the trained tables and the source sets
using System.Text;                        // the encoding before hashing
using System.Text.Json;                   // the recording of the raw readings
using Experiments;                        // the native counting mechanism and the extracted local part of E05

internal static class Program
{
    private const int ClusterCount = 3;                       // there are exactly three clusters: check, save, heartbeat

    // The human names of the events: an event number by itself explains nothing.
    private static readonly string[] EventNames =
    [
        "validate_input", "validate_schema", "validate_policy",
        "persist_input", "persist_schema", "persist_policy",
        "heartbeat",
    ];

    // The clustering given in advance: the outer kMeans is not run in this experiment.
    private static Dictionary<int, int> TokenToCluster() => new()
    {
        [0] = 0, [1] = 0, [2] = 0,
        [3] = 1, [4] = 1, [5] = 1,
        [6] = 2,
    };

    // The canonical composition of the clusters sets the local numbers 0,1,2 inside each.
    private static Dictionary<int, List<int>> MembersCanonical() => new()
    {
        [0] = [0, 1, 2],
        [1] = [3, 4, 5],
        [2] = [6],
    };

    // The permuted composition: the prescribed distinguishing control changes only the order of the members of the save cluster.
    private static Dictionary<int, List<int>> MembersPermuted() => new()
    {
        [0] = [0, 1, 2],
        [1] = [5, 3, 4],
        [2] = [6],
    };

    // The training string of the state "before": only the heartbeat, sixteen times.
    private static List<int> TrainBefore() => Enumerable.Repeat(6, 16).ToList();

    // The training string of the state "after": the heartbeat, twenty cycles of check and save, the heartbeat again.
    private static List<int> TrainAfter()
    {
        var tokens = new List<int>();
        tokens.AddRange(Enumerable.Repeat(6, 16));
        for (int repeat = 0; repeat < 20; repeat++) tokens.AddRange([0, 3, 1, 4, 2, 5]);
        tokens.AddRange(Enumerable.Repeat(6, 16));
        return tokens;
    }

    // The exam sequence: its tokens are observed, some of them give rise to a query.
    private sealed record ExamSequence(string Name, int[] Tokens, int FirstQueryIndex, int QueryCount);

    // Two independent sequences; the reader's history is reset between them.
    private static ExamSequence[] ExamSequences() =>
    [
        new("cross_cluster", [2, 5, 0, 3, 1, 4, 2, 5, 0, 3, 1, 4, 2, 5], 1, 12),
        new("same_cluster_control", [6, 6, 6, 6, 6], 0, 4),
    ];

    // The counters of the actual native calls: it is they that go into the report and not the calculation from the card.
    private sealed class Counters
    {
        public int NativeTrainCalls;
        public int ClusterPredictCalls;
        public int WithinPredictCalls;
        public int NoTargetHistoryCount;
    }

    private static readonly FieldInfo CountsField =
        typeof(BigramMarkov).GetField("_counts", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("FIELD__counts_NOT_FOUND");

    // The diagnostic reading of the trained model's counters; it does not affect the decisions.
    private static int[][]? CountsOf(BigramMarkov? model) =>
        model is null ? null : (int[][]?)CountsField.GetValue(model);

    private static string Sha256(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string TableText(int[][]? counts) =>
        counts is null ? "null" : string.Join(";", counts.Select(row => string.Join(",", row)));

    private static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex.ToString()); return 2; }
    }

    private static int Run(string[] args)
    {
        // The only allowed attempt identifier comes as an argument; no free suffix is searched for.
        string runId = "attempt-0001";
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "--run-id") runId = args[i + 1];

        string host = AppContext.BaseDirectory;
        var dir = new DirectoryInfo(host);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "HierarchicalLocalHistoryProbe.csproj")))
            dir = dir.Parent;
        if (dir is null) throw new InvalidOperationException("HOST_ROOT_NOT_FOUND");
        string root = dir.FullName;
        string resultDir = Path.Combine(root, "results", runId);

        // An existing attempt is not restarted: it is reported, and the work ends.
        if (File.Exists(Path.Combine(resultDir, "execution.claim")) || File.Exists(Path.Combine(resultDir, "metrics.json")))
        {
            Console.WriteLine("EXISTING_ATTEMPT: " + resultDir + " — повторный запуск не выполняется.");
            return 0;
        }

        Directory.CreateDirectory(resultDir);
        using (var claim = new FileStream(Path.Combine(resultDir, "execution.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(claim, new UTF8Encoding(false)))
            writer.Write($"card=HIERARCHICAL-LOCAL-HISTORY-01\nrun_id={runId}\npid={Environment.ProcessId}\nutc={DateTime.UtcNow:O}\n");

        // The assigned sets are recorded as the node's source data before the first training.
        var trainBefore = TrainBefore();
        var trainAfter = TrainAfter();
        if (trainBefore.Count != 16) throw new InvalidOperationException("TRAIN_BEFORE_LEN_" + trainBefore.Count);
        if (trainAfter.Count != 152) throw new InvalidOperationException("TRAIN_AFTER_LEN_" + trainAfter.Count);

        var examSeqs = ExamSequences();
        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

        var trainDoc = new Dictionary<string, object?>
        {
            ["event_names"] = EventNames,
            ["token_to_cluster"] = TokenToCluster().ToDictionary(p => p.Key.ToString(), p => p.Value),
            ["train_before"] = trainBefore,
            ["train_after"] = trainAfter,
            ["train_before_length"] = trainBefore.Count,
            ["train_after_length"] = trainAfter.Count,
        };
        var examDoc = new Dictionary<string, object?>
        {
            ["sequences"] = examSeqs.Select(s => new Dictionary<string, object?>
            {
                ["name"] = s.Name,
                ["tokens"] = s.Tokens,
                ["first_query_index"] = s.FirstQueryIndex,
                ["query_count"] = s.QueryCount,
            }).ToArray(),
            ["total_queries"] = examSeqs.Sum(s => s.QueryCount),
        };
        WriteIfAbsent(Path.Combine(root, "train.json"), JsonSerializer.Serialize(trainDoc, jsonOptions));
        WriteIfAbsent(Path.Combine(root, "exam.json"), JsonSerializer.Serialize(examDoc, jsonOptions));

        // The analytic lower control: the constant answer "heartbeat" without any training.
        var golds = new List<int>();
        foreach (var seq in examSeqs)
            for (int q = 0; q < seq.QueryCount; q++)
                golds.Add(seq.Tokens[seq.FirstQueryIndex + q + 1]);
        int constantSixCorrect = golds.Count(g => g == 6);

        var counters = new Counters();
        var allRecords = new List<Dictionary<string, object?>>();
        var conditionSummaries = new List<Dictionary<string, object?>>();

        // Eight trainings of the hierarchy: two orders of composition × two readers × two training states.
        foreach (string order in new[] { "canonical", "permuted" })
            foreach (string arm in new[] { "A", "B" })
                foreach (string stage in new[] { "before", "after" })
                {
                    var members = order == "canonical" ? MembersCanonical() : MembersPermuted();
                    var train = stage == "before" ? trainBefore : trainAfter;

                    long fitAlloc0 = GC.GetAllocatedBytesForCurrentThread();
                    var fitWatch = Stopwatch.StartNew();
                    var fit = E05LocalTraining.Fit(train, TokenToCluster(), members, ClusterCount);
                    fitWatch.Stop();
                    long fitAlloc = GC.GetAllocatedBytesForCurrentThread() - fitAlloc0;
                    counters.NativeTrainCalls += fit.NativeTrainCalls;

                    long evalAlloc0 = GC.GetAllocatedBytesForCurrentThread();
                    var evalWatch = Stopwatch.StartNew();
                    var records = Evaluate(fit, arm, order, stage, examSeqs, counters);
                    evalWatch.Stop();
                    long evalAlloc = GC.GetAllocatedBytesForCurrentThread() - evalAlloc0;

                    allRecords.AddRange(records);

                    int correct = records.Count(r => (bool)r["correct"]!);
                    int crossCorrect = records.Count(r => (string)r["sequence"]! == "cross_cluster" && (bool)r["correct"]!);
                    int sameCorrect = records.Count(r => (string)r["sequence"]! == "same_cluster_control" && (bool)r["correct"]!);
                    int aToB = records.Count(r => (int)r["source_cluster"]! == 0 && (int)r["predicted_cluster"]! == 1);
                    int aToBCorrect = records.Count(r => (int)r["source_cluster"]! == 0 && (int)r["predicted_cluster"]! == 1 && (bool)r["correct"]!);
                    int bToA = records.Count(r => (int)r["source_cluster"]! == 1 && (int)r["predicted_cluster"]! == 0);
                    int bToACorrect = records.Count(r => (int)r["source_cluster"]! == 1 && (int)r["predicted_cluster"]! == 0 && (bool)r["correct"]!);

                    // The estimate of the retained trained state: the size of the counting tables, not the memory peak of the process.
                    long retained = RetainedCountsBytes(fit);

                    conditionSummaries.Add(new Dictionary<string, object?>
                    {
                        ["condition"] = $"{arm}/{order}",
                        ["reader_arm"] = arm,
                        ["member_order"] = order,
                        ["stage"] = stage,
                        ["native_train_calls_in_fit"] = fit.NativeTrainCalls,
                        ["trained_clusters"] = fit.TrainedClusters,
                        ["local_sequence_lengths"] = fit.LocalSequenceLengths.ToDictionary(p => p.Key.ToString(), p => p.Value),
                        ["correct_total"] = correct,
                        ["total_queries"] = records.Count,
                        ["correct_cross_cluster"] = crossCorrect,
                        ["correct_heartbeat"] = sameCorrect,
                        ["a_to_b_queries"] = aToB,
                        ["a_to_b_correct"] = aToBCorrect,
                        ["b_to_a_queries"] = bToA,
                        ["b_to_a_correct"] = bToACorrect,
                        ["fit_ms"] = fitWatch.Elapsed.TotalMilliseconds,
                        ["eval_ms"] = evalWatch.Elapsed.TotalMilliseconds,
                        ["fit_allocated_bytes_current_thread"] = fitAlloc,
                        ["eval_allocated_bytes_current_thread"] = evalAlloc,
                        ["retained_counts_bytes_estimate"] = retained,
                        ["cluster_table_sha256"] = Sha256(TableText(CountsOf(fit.ClusterBigram))),
                        ["within_tables_sha256"] = Sha256(string.Join("|", Enumerable.Range(0, ClusterCount).Select(c => TableText(CountsOf(fit.WithinBigrams[c]))))),
                        ["heartbeat_row_counts"] = CountsOf(fit.WithinBigrams[2])?.FirstOrDefault(),
                    });
                }

        // The raw decisions: one row per query of each condition.
        using (var stream = new FileStream(Path.Combine(resultDir, "predictions.jsonl"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            foreach (var record in allRecords)
                writer.Write(JsonSerializer.Serialize(record) + "\n");

        // The comparison of the predictions of the canonical and the permuted order by meaning, not by the local number.
        var semantic = new List<Dictionary<string, object?>>();
        foreach (string arm in new[] { "A", "B" })
            foreach (string stage in new[] { "before", "after" })
            {
                var canon = allRecords.Where(r => (string)r["reader_arm"]! == arm && (string)r["stage"]! == stage && (string)r["member_order"]! == "canonical").ToList();
                var perm = allRecords.Where(r => (string)r["reader_arm"]! == arm && (string)r["stage"]! == stage && (string)r["member_order"]! == "permuted").ToList();
                int same = 0;
                var differing = new List<string>();
                for (int i = 0; i < canon.Count; i++)
                {
                    if ((int)canon[i]["predicted_global_id"]! == (int)perm[i]["predicted_global_id"]!) same++;
                    else differing.Add((string)canon[i]["query_id"]!);
                }
                semantic.Add(new Dictionary<string, object?>
                {
                    ["reader_arm"] = arm,
                    ["stage"] = stage,
                    ["semantically_identical_queries"] = same,
                    ["total_queries"] = canon.Count,
                    ["differing_query_ids"] = differing,
                });
            }

        var metrics = new Dictionary<string, object?>
        {
            ["card"] = "HIERARCHICAL-LOCAL-HISTORY-01",
            ["run_id"] = runId,
            ["utc"] = DateTime.UtcNow.ToString("O"),
            ["pid"] = Environment.ProcessId,
            ["framework_description"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["train_before_sha256"] = Sha256(string.Join(",", trainBefore)),
            ["train_after_sha256"] = Sha256(string.Join(",", trainAfter)),
            ["exam_sha256"] = Sha256(string.Join("|", examSeqs.Select(s => s.Name + ":" + string.Join(",", s.Tokens)))),
            ["conditions"] = conditionSummaries,
            ["semantic_permutation_comparison"] = semantic,
            ["constant_heartbeat_control_correct"] = constantSixCorrect,
            ["constant_heartbeat_control_total"] = golds.Count,
            ["counters_actual"] = new Dictionary<string, object?>
            {
                ["native_train_calls"] = counters.NativeTrainCalls,
                ["cluster_predict_calls"] = counters.ClusterPredictCalls,
                ["within_predict_calls"] = counters.WithinPredictCalls,
                ["total_native_predict_calls"] = counters.ClusterPredictCalls + counters.WithinPredictCalls,
                ["no_target_history_count"] = counters.NoTargetHistoryCount,
                ["exam_queries"] = allRecords.Count,
            },
            ["counters_expected_by_card"] = new Dictionary<string, object?>
            {
                ["native_train_calls"] = 24,
                ["cluster_predict_calls"] = 128,
                ["within_predict_calls"] = 80,
                ["total_native_predict_calls"] = 208,
                ["no_target_history_count"] = 0,
                ["exam_queries"] = 128,
            },
        };

        using (var stream = new FileStream(Path.Combine(resultDir, "metrics.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            writer.Write(JsonSerializer.Serialize(metrics, jsonOptions));

        Console.WriteLine($"train={counters.NativeTrainCalls} clusterPredict={counters.ClusterPredictCalls} withinPredict={counters.WithinPredictCalls} noTargetHistory={counters.NoTargetHistoryCount}");
        foreach (var summary in conditionSummaries)
            Console.WriteLine($"{summary["condition"]} {summary["stage"],-6} correct={summary["correct_total"]}/16 cross={summary["correct_cross_cluster"]}/12 heartbeat={summary["correct_heartbeat"]}/4");
        Console.WriteLine($"constant heartbeat control = {constantSixCorrect}/{golds.Count}");
        return 0;
    }

    // The node's source sets are written once; on a repeat the content is compared and not overwritten.
    private static void WriteIfAbsent(string path, string content)
    {
        if (File.Exists(path))
        {
            if (File.ReadAllText(path) != content) throw new InvalidOperationException("HOST_SOURCE_DRIFT:" + path);
            return;
        }
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    // The estimate of the retained trained state by the size of the counting tables.
    private static long RetainedCountsBytes(HierarchyFit fit)
    {
        long total = 0;
        foreach (var counts in new[] { CountsOf(fit.ClusterBigram) }.Concat(fit.WithinBigrams.Select(CountsOf)))
        {
            if (counts is null) continue;
            total += 24;                                            // the header of the outer array of rows
            foreach (var row in counts) total += 24 + row.Length * 4L;
        }
        return total;
    }

    // Reading the trained hierarchy in one of two ways: A as in the original, B by the history of the target cluster.
    private static List<Dictionary<string, object?>> Evaluate(
        HierarchyFit fit, string arm, string order, string stage, ExamSequence[] sequences, Counters counters)
    {
        var records = new List<Dictionary<string, object?>>();
        int queryNumber = 0;

        foreach (var seq in sequences)
        {
            // The reader's history is reset between the independent sequences; the trained table stays.
            var lastObservedLocal = new Dictionary<int, int>();

            for (int i = 0; i < seq.Tokens.Length; i++)
            {
                int curToken = seq.Tokens[i];
                int curCluster = fit.TokenToCluster.GetValueOrDefault(curToken, 0);
                int curLocal = fit.TokenToLocal.GetValueOrDefault(curToken, 0);

                // Observing the current token updates the history before the next one is predicted.
                lastObservedLocal[curCluster] = curLocal;

                bool isQuery = i >= seq.FirstQueryIndex && i < seq.FirstQueryIndex + seq.QueryCount;
                if (!isQuery) continue;

                queryNumber++;
                int gold = seq.Tokens[i + 1];

                var clusterPred = fit.ClusterBigram.Predict(curCluster);
                counters.ClusterPredictCalls++;
                if (!clusterPred.IsSuccess)
                {
                    records.Add(Record(arm, order, stage, seq.Name, queryNumber, curToken, curCluster, curLocal,
                        -1, -1, null, gold, -1, false, "cluster_predict_failed"));
                    continue;
                }

                int predCluster = clusterPred.Value;
                var within = predCluster >= 0 && predCluster < fit.WithinBigrams.Length ? fit.WithinBigrams[predCluster] : null;

                int predLocal = 0;
                int readerInput = -1;
                int[]? rowUsed = null;
                string fallback = "none";

                if (within is null)
                {
                    // The original behaviour: without a model of the target cluster the local number stays zero.
                    fallback = "no_within_model";
                }
                else
                {
                    if (arm == "A")
                    {
                        // The "control" arm: the local number of the current token is fed into the model of the target cluster.
                        readerInput = curLocal;
                    }
                    else if (lastObservedLocal.TryGetValue(predCluster, out int history))
                    {
                        // The "change" arm: the last observed state of the same target cluster is fed.
                        readerInput = history;
                    }
                    else
                    {
                        // The laboratory control for a missing history; on the assigned data it must not fire.
                        counters.NoTargetHistoryCount++;
                        fallback = "no_target_history";
                    }

                    if (readerInput >= 0)
                    {
                        var localPred = within.Predict(readerInput);
                        counters.WithinPredictCalls++;
                        if (localPred.IsSuccess) predLocal = localPred.Value;
                        var counts = CountsOf(within);
                        if (counts is not null && readerInput < counts.Length) rowUsed = counts[readerInput];
                    }
                }

                if (!fit.ClusterMembers.TryGetValue(predCluster, out var members))
                {
                    records.Add(Record(arm, order, stage, seq.Name, queryNumber, curToken, curCluster, curLocal,
                        predCluster, readerInput, rowUsed, gold, -1, false, "unknown_cluster"));
                    continue;
                }

                // The local number is decoded back into the global event identifier.
                int predictedGlobal = predLocal >= 0 && predLocal < members.Count ? members[predLocal] : -1;
                if (predictedGlobal < 0) fallback = "undecodable_local";

                records.Add(Record(arm, order, stage, seq.Name, queryNumber, curToken, curCluster, curLocal,
                    predCluster, readerInput, rowUsed, gold, predictedGlobal, predictedGlobal == gold, fallback));
            }
        }

        return records;
    }

    // One row of the raw decisions with all the fields that the card requires.
    private static Dictionary<string, object?> Record(
        string arm, string order, string stage, string sequence, int queryNumber,
        int sourceGlobal, int sourceCluster, int sourceLocal,
        int predictedCluster, int readerInput, int[]? rowUsed,
        int gold, int predicted, bool correct, string fallback) => new()
    {
        ["condition"] = $"{arm}/{order}",
        ["reader_arm"] = arm,
        ["member_order"] = order,
        ["stage"] = stage,
        ["sequence"] = sequence,
        ["query_id"] = $"q{queryNumber:D2}",
        ["source_global_id"] = sourceGlobal,
        ["source_event"] = sourceGlobal >= 0 && sourceGlobal < EventNames.Length ? EventNames[sourceGlobal] : "unknown",
        ["source_cluster"] = sourceCluster,
        ["source_local_id"] = sourceLocal,
        ["predicted_cluster"] = predictedCluster,
        ["target_learner_input_local_id"] = readerInput,
        ["target_learner_row_counts"] = rowUsed,
        ["gold_global_id"] = gold,
        ["gold_event"] = gold >= 0 && gold < EventNames.Length ? EventNames[gold] : "unknown",
        ["predicted_global_id"] = predicted,
        ["predicted_event"] = predicted >= 0 && predicted < EventNames.Length ? EventNames[predicted] : "undecoded",
        ["correct"] = correct,
        ["fallback"] = fallback,
    };
}
