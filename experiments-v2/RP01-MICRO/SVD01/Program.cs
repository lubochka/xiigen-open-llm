// Experiment SVD-DIRECTED-TARGET-01: keep the candidate's side in a directed factorization.
// Four trainings of the factorization (control/change × before/after), two trainings of the common counting
// baseline, 20 queries of the factorization and 10 queries of the baseline.
// The card: docs/plans/replanning-possible-diffs/experimets/cards/SVD-DIRECTED-TARGET-01.md

using System.Diagnostics;                 // monotonic clocks for the time of training and reading
using System.Security.Cryptography;       // fingerprints of the trained sides and the assigned sets
using System.Text;                        // encoding before hashing
using System.Text.Json;                   // writing the raw readings
using Experiments;                        // the extracted kernel of the factorization and the counting baseline

internal static class Program
{
    private const int Vocab = E10FactorProbe.VocabSize;   // 500, as in the pinned source
    private const int Rank = E10FactorProbe.SvdRank;      // 30
    private const int ActiveEvents = 5;                   // the active block of the topic: five events

    // The human names of the stages of the task; a number by itself explains nothing.
    private static readonly string[] EventNames =
        ["receive_task", "validate_task", "persist_task", "wait_for_input", "wait_for_result"];

    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };

    // The assigned row "before": two waiting states, three hundred observations of each.
    private static List<int> TrainBefore()
    {
        var tokens = new List<int>();
        tokens.AddRange(Enumerable.Repeat(3, 300));
        tokens.AddRange(Enumerable.Repeat(4, 300));
        return tokens;
    }

    // The assigned row "after": the same row plus four hundred repeats of the working cycle and the waits again.
    private static List<int> TrainAfter()
    {
        var tokens = TrainBefore();
        for (int repeat = 0; repeat < 400; repeat++) tokens.AddRange([0, 1, 2]);
        tokens.AddRange(Enumerable.Repeat(3, 300));
        tokens.AddRange(Enumerable.Repeat(4, 300));
        return tokens;
    }

    // The assigned exam: three directed transitions of the working cycle and two trained controls of the waiting.
    private sealed record Query(string Id, int Observed, int Gold, string Group);

    private static Query[] Exam() =>
    [
        new("dir-01", 0, 1, "направленный цикл"),
        new("dir-12", 1, 2, "направленный цикл"),
        new("dir-20", 2, 0, "направленный цикл"),
        new("self-33", 3, 3, "обученный контроль ожидания"),
        new("self-44", 4, 4, "обученный контроль ожидания"),
    ];

    private static string Sha256(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static string Sha256(double[] values) =>
        Sha256(string.Join(",", values.Select(v => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture))));

    private static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex.ToString()); return 2; }
    }

    private static int Run(string[] args)
    {
        string runId = "attempt-0001";
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "--run-id") runId = args[i + 1];

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DirectedPpmiProbe.csproj")))
            dir = dir.Parent;
        if (dir is null) throw new InvalidOperationException("HOST_ROOT_NOT_FOUND");
        string root = dir.FullName;
        string resultDir = Path.Combine(root, "results", runId);

        // An existing attempt is not restarted and not deleted.
        if (File.Exists(Path.Combine(resultDir, "execution.claim")) || File.Exists(Path.Combine(resultDir, "metrics.json")))
        {
            Console.WriteLine("EXISTING_ATTEMPT: " + resultDir + " — повторный запуск не выполняется.");
            return 0;
        }

        Directory.CreateDirectory(resultDir);
        using (var claim = new FileStream(Path.Combine(resultDir, "execution.claim"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(claim, new UTF8Encoding(false)))
            writer.Write($"card=SVD-DIRECTED-TARGET-01\nrun_id={runId}\npid={Environment.ProcessId}\nutc={DateTime.UtcNow:O}\n");

        var trainBefore = TrainBefore();
        var trainAfter = TrainAfter();
        if (trainBefore.Count != 600) throw new InvalidOperationException("TRAIN_BEFORE_LEN_" + trainBefore.Count);
        if (trainAfter.Count != 2400) throw new InvalidOperationException("TRAIN_AFTER_LEN_" + trainAfter.Count);
        var exam = Exam();

        WriteIfAbsent(Path.Combine(root, "train.json"), JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["event_names"] = EventNames,
            ["train_before"] = trainBefore,
            ["train_after"] = trainAfter,
            ["train_before_length"] = trainBefore.Count,
            ["train_after_length"] = trainAfter.Count,
        }, JsonOut));
        WriteIfAbsent(Path.Combine(root, "exam.json"), JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["queries"] = exam.Select(q => new Dictionary<string, object?>
            {
                ["id"] = q.Id, ["observed"] = q.Observed, ["gold"] = q.Gold, ["group"] = q.Group,
            }).ToArray(),
        }, JsonOut));

        // The analytical lower control: a constant answer "receive_task" without any training.
        int constantZeroCorrect = exam.Count(q => q.Gold == 0);
        int constantZeroDirected = exam.Count(q => q.Group.StartsWith("направленный") && q.Gold == 0);

        var predictions = new List<Dictionary<string, object?>>();
        var conditions = new List<Dictionary<string, object?>>();
        var fits = new Dictionary<string, FactorFit>();

        // Four trainings of the factorization: two arms by two states of training.
        foreach (string arm in new[] { "A", "B" })
            foreach (string stage in new[] { "before", "after" })
            {
                bool keepTarget = arm == "B";
                var train = stage == "before" ? trainBefore : trainAfter;

                long fitAlloc0 = GC.GetAllocatedBytesForCurrentThread();
                var fitWatch = Stopwatch.StartNew();
                var fit = E10FactorProbe.FitForProbe(train, keepTarget);
                fitWatch.Stop();
                long fitAlloc = GC.GetAllocatedBytesForCurrentThread() - fitAlloc0;
                fits[arm + "/" + stage] = fit;

                double[] candidateSide = keepTarget ? fit.Target! : fit.Source;

                // The measured reading: exactly five choices of the best candidate.
                var chosen = new int[exam.Length];
                long evalAlloc0 = GC.GetAllocatedBytesForCurrentThread();
                var evalWatch = Stopwatch.StartNew();
                for (int i = 0; i < exam.Length; i++)
                    chosen[i] = E10FactorProbe.ArgmaxDot(fit.Source, candidateSide, exam[i].Observed, Vocab, Rank);
                evalWatch.Stop();
                long evalAlloc = GC.GetAllocatedBytesForCurrentThread() - evalAlloc0;

                // The diagnostics of every query come after the measured reading, from the saved sides.
                int correct = 0, directedCorrect = 0, selfCorrect = 0, zeroTies = 0;
                for (int i = 0; i < exam.Length; i++)
                {
                    var query = exam[i];
                    double chosenScore = E10FactorProbe.Dot(fit.Source, candidateSide, query.Observed, chosen[i], Rank);
                    double goldScore = E10FactorProbe.Dot(fit.Source, candidateSide, query.Observed, query.Gold, Rank);
                    int ppmiRowNonZero = 0;
                    double ppmiRowMax = 0;
                    for (int b = 0; b < Vocab; b++)
                    {
                        double value = fit.Ppmi[query.Observed * Vocab + b];
                        if (value > 0) { ppmiRowNonZero++; if (value > ppmiRowMax) ppmiRowMax = value; }
                    }
                    bool ok = chosen[i] == query.Gold;
                    bool zeroTie = chosenScore <= 0;        // the first candidate is chosen at zero scores
                    if (ok) correct++;
                    if (ok && query.Group.StartsWith("направленный")) directedCorrect++;
                    if (ok && query.Group.StartsWith("обученный")) selfCorrect++;
                    if (zeroTie) zeroTies++;

                    predictions.Add(new Dictionary<string, object?>
                    {
                        ["learner"] = "directed_factorization",
                        ["condition"] = arm + "/" + stage,
                        ["arm"] = arm,
                        ["stage"] = stage,
                        ["query_id"] = query.Id,
                        ["group"] = query.Group,
                        ["observed_id"] = query.Observed,
                        ["observed_event"] = EventNames[query.Observed],
                        ["gold_id"] = query.Gold,
                        ["gold_event"] = EventNames[query.Gold],
                        ["predicted_id"] = chosen[i],
                        ["predicted_event"] = chosen[i] < ActiveEvents ? EventNames[chosen[i]] : "вне активного блока",
                        ["correct"] = ok,
                        ["chosen_score"] = chosenScore,
                        ["gold_score"] = goldScore,
                        ["zero_tie"] = zeroTie,
                        ["trained_row_nonzero_cells"] = ppmiRowNonZero,
                        ["trained_row_max_ppmi"] = ppmiRowMax,
                        ["train_row_sum"] = fit.RowSums[query.Observed],
                    });
                }

                // The retained trained state: what the consumer reads, without the intermediate matrix.
                long retained = fit.Source.Length * 8L + (fit.Target?.Length ?? 0) * 8L;

                conditions.Add(new Dictionary<string, object?>
                {
                    ["learner"] = "directed_factorization",
                    ["condition"] = arm + "/" + stage,
                    ["arm"] = arm,
                    ["stage"] = stage,
                    ["candidate_side"] = keepTarget ? "target" : "source",
                    ["correct_total"] = correct,
                    ["total_queries"] = exam.Length,
                    ["correct_directed"] = directedCorrect,
                    ["directed_total"] = exam.Count(q => q.Group.StartsWith("направленный")),
                    ["correct_self_control"] = selfCorrect,
                    ["self_control_total"] = exam.Count(q => q.Group.StartsWith("обученный")),
                    ["zero_tie_queries"] = zeroTies,
                    ["fit_ms"] = fitWatch.Elapsed.TotalMilliseconds,
                    ["eval_ms"] = evalWatch.Elapsed.TotalMilliseconds,
                    ["fit_allocated_bytes_current_thread"] = fitAlloc,
                    ["eval_allocated_bytes_current_thread"] = evalAlloc,
                    ["retained_factor_bytes"] = retained,
                    ["source_sha256"] = Sha256(fit.Source),
                    ["target_sha256"] = fit.Target is null ? null : Sha256(fit.Target),
                    ["sigma_top5"] = fit.Sigma.Take(5).ToArray(),
                    ["train_pairs"] = fit.TotalPairs,
                });
            }

        // The common counting baseline on the same sets and the same exam; it is not substituted for the arms.
        foreach (string stage in new[] { "before", "after" })
        {
            var train = stage == "before" ? trainBefore : trainAfter;
            var markov = new BigramMarkov();
            long fitAlloc0 = GC.GetAllocatedBytesForCurrentThread();
            var fitWatch = Stopwatch.StartNew();
            markov.Train(train);
            fitWatch.Stop();
            long fitAlloc = GC.GetAllocatedBytesForCurrentThread() - fitAlloc0;

            int correct = 0, directed = 0, self = 0;
            var evalWatch = Stopwatch.StartNew();
            foreach (var query in exam)
            {
                var result = markov.Predict(query.Observed);
                int predicted = result.IsSuccess ? result.Value : -1;
                bool ok = predicted == query.Gold;
                if (ok) correct++;
                if (ok && query.Group.StartsWith("направленный")) directed++;
                if (ok && query.Group.StartsWith("обученный")) self++;
                predictions.Add(new Dictionary<string, object?>
                {
                    ["learner"] = "reference_bigram",
                    ["condition"] = "reference/" + stage,
                    ["arm"] = "reference",
                    ["stage"] = stage,
                    ["query_id"] = query.Id,
                    ["group"] = query.Group,
                    ["observed_id"] = query.Observed,
                    ["observed_event"] = EventNames[query.Observed],
                    ["gold_id"] = query.Gold,
                    ["gold_event"] = EventNames[query.Gold],
                    ["predicted_id"] = predicted,
                    ["predicted_event"] = predicted >= 0 && predicted < ActiveEvents ? EventNames[predicted] : "вне активного блока",
                    ["correct"] = ok,
                });
            }
            evalWatch.Stop();

            conditions.Add(new Dictionary<string, object?>
            {
                ["learner"] = "reference_bigram",
                ["condition"] = "reference/" + stage,
                ["arm"] = "reference",
                ["stage"] = stage,
                ["correct_total"] = correct,
                ["total_queries"] = exam.Length,
                ["correct_directed"] = directed,
                ["correct_self_control"] = self,
                ["fit_ms"] = fitWatch.Elapsed.TotalMilliseconds,
                ["eval_ms"] = evalWatch.Elapsed.TotalMilliseconds,
                ["fit_allocated_bytes_current_thread"] = fitAlloc,
            });
        }

        // ── The diagnostics of the mechanism: after training and reading, from the saved sides ──
        var diagnosticsWatch = Stopwatch.StartNew();
        var diagnostics = new Dictionary<string, object?>();
        foreach (string stage in new[] { "before", "after" })
        {
            var fitA = fits["A/" + stage];
            var fitB = fits["B/" + stage];

            // The match of the left sides of the arms: saving the right side must not change what was computed.
            double maxSourceDiff = 0;
            for (int i = 0; i < fitA.Source.Length; i++)
                maxSourceDiff = Math.Max(maxSourceDiff, Math.Abs(fitA.Source[i] - fitB.Source[i]));

            // The active block of the directed matrix and its asymmetry.
            var block = new double[ActiveEvents][];
            double maxAsymmetry = 0, asymmetryFrobenius = 0;
            for (int a = 0; a < ActiveEvents; a++)
            {
                block[a] = new double[ActiveEvents];
                for (int b = 0; b < ActiveEvents; b++)
                {
                    block[a][b] = fitA.Ppmi[a * Vocab + b];
                    double difference = fitA.Ppmi[a * Vocab + b] - fitA.Ppmi[b * Vocab + a];
                    maxAsymmetry = Math.Max(maxAsymmetry, Math.Abs(difference));
                    asymmetryFrobenius += difference * difference;
                }
            }

            // The Frobenius norms of the reconstruction error: the symmetric and the directed assemblies.
            double errSourceSource = 0, errSourceTarget = 0;
            for (int a = 0; a < Vocab; a++)
                for (int b = 0; b < Vocab; b++)
                {
                    double expected = fitA.Ppmi[a * Vocab + b];
                    double symmetric = E10FactorProbe.Dot(fitA.Source, fitA.Source, a, b, Rank);
                    double directed = E10FactorProbe.Dot(fitB.Source, fitB.Target!, a, b, Rank);
                    errSourceSource += (expected - symmetric) * (expected - symmetric);
                    errSourceTarget += (expected - directed) * (expected - directed);
                }

            diagnostics[stage] = new Dictionary<string, object?>
            {
                ["source_factors_identical_between_arms"] = maxSourceDiff == 0.0,
                ["max_abs_source_difference"] = maxSourceDiff,
                ["active_ppmi_block"] = block,
                ["active_block_max_asymmetry"] = maxAsymmetry,
                ["active_block_asymmetry_frobenius"] = Math.Sqrt(asymmetryFrobenius),
                ["frobenius_error_ppmi_minus_source_source"] = Math.Sqrt(errSourceSource),
                ["frobenius_error_ppmi_minus_source_target"] = Math.Sqrt(errSourceTarget),
                ["ppmi_frobenius_norm"] = Math.Sqrt(SumSquares(fitA.Ppmi)),
            };
        }
        diagnosticsWatch.Stop();

        using (var stream = new FileStream(Path.Combine(resultDir, "predictions.jsonl"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            foreach (var record in predictions)
                writer.Write(JsonSerializer.Serialize(record) + "\n");

        var metrics = new Dictionary<string, object?>
        {
            ["card"] = "SVD-DIRECTED-TARGET-01",
            ["run_id"] = runId,
            ["utc"] = DateTime.UtcNow.ToString("O"),
            ["pid"] = Environment.ProcessId,
            ["framework_description"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["pinned_core_commit"] = "26332500f76ea8345256c73ecfd44c0023b7e883",
            ["pinned_e10_blob"] = "bc1d6b1733a615ce8c3b455867e2622fd0eabc29",
            ["parameters"] = new Dictionary<string, object?>
            {
                ["vocab_size"] = Vocab, ["svd_rank"] = Rank,
                ["power_iterations"] = E10FactorProbe.PowerIters, ["rng_seed"] = 42,
            },
            ["train_before_sha256"] = Sha256(string.Join(",", trainBefore)),
            ["train_after_sha256"] = Sha256(string.Join(",", trainAfter)),
            ["exam_sha256"] = Sha256(string.Join("|", exam.Select(q => $"{q.Id}:{q.Observed}->{q.Gold}"))),
            ["conditions"] = conditions,
            ["diagnostics"] = diagnostics,
            ["diagnostics_ms_outside_measured_regions"] = diagnosticsWatch.Elapsed.TotalMilliseconds,
            ["constant_zero_control"] = new Dictionary<string, object?>
            {
                ["correct_total"] = constantZeroCorrect,
                ["total_queries"] = exam.Length,
                ["correct_directed"] = constantZeroDirected,
                ["correct_self_control"] = 0,
                ["note"] = "аналитический нижний контроль, не запуск и не обучение",
            },
            ["counters_actual"] = new Dictionary<string, object?>
            {
                ["factor_fits"] = 4,
                ["reference_bigram_fits"] = 2,
                ["factor_queries"] = predictions.Count(p => (string)p["learner"]! == "directed_factorization"),
                ["reference_queries"] = predictions.Count(p => (string)p["learner"]! == "reference_bigram"),
            },
            ["counters_expected_by_card"] = new Dictionary<string, object?>
            {
                ["factor_fits"] = 4, ["reference_bigram_fits"] = 2,
                ["factor_queries"] = 20, ["reference_queries"] = 10,
            },
        };

        using (var stream = new FileStream(Path.Combine(resultDir, "metrics.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            writer.Write(JsonSerializer.Serialize(metrics, JsonOut));

        foreach (var condition in conditions)
            Console.WriteLine($"{condition["condition"],-18} correct={condition["correct_total"]}/5 directed={condition["correct_directed"]} self={condition["correct_self_control"]} fit={condition["fit_ms"]}");
        Console.WriteLine($"constant zero control = {constantZeroCorrect}/{exam.Length} (directed {constantZeroDirected}/3, self 0/2)");
        foreach (var (stage, value) in diagnostics)
        {
            var d = (Dictionary<string, object?>)value!;
            Console.WriteLine($"{stage}: sourcesIdentical={d["source_factors_identical_between_arms"]} " +
                              $"asym={d["active_block_max_asymmetry"]} errSS={d["frobenius_error_ppmi_minus_source_source"]} " +
                              $"errST={d["frobenius_error_ppmi_minus_source_target"]}");
        }
        return 0;
    }

    private static double SumSquares(double[] values)
    {
        double sum = 0;
        foreach (double value in values) sum += value * value;
        return sum;
    }

    // The assigned sets are written once; on a repeat the content is compared and not overwritten.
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
}
