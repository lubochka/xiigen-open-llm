// The common node of experiment POS-QUERY-SET-ONCE-01: one and the same file is compiled into both arms.
// The only difference between the arms lies in their own copy of Native/PatternClassifier.cs,
// so this file must be byte for byte the same for the arm "control" and the arm "change".

using System.Diagnostics;                 // access to the processor time and the peak working set of the process
using System.Reflection;                  // reading the private memory field of the classifier without extra calls
using System.Security.Cryptography;       // stable fingerprints of the input and output data
using System.Text;                        // encoding strings before hashing
using System.Text.Json;                   // writing the raw readings into JSON
using SemanticCompiler;                   // the trained classifier of the order of parts of speech itself

internal static class Program
{
    private const int Seed = 42;          // the seed of the example generator assigned by the card
    private const int PerPattern = 20;    // the number of examples per template assigned by the card
    private const int TotalRows = 160;    // the expected size of the full sample
    private const int TrainRows = 128;    // the first rows go into the training
    private const int ExamRows = 32;      // the last rows go into the exam
    private const int NeighbourK = 3;     // the number of neighbours in the vote

    // The common settings of writing JSON: a readable indentation so that the raw data can be looked through by eye.
    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0) throw new ArgumentException("MODE_MISSING");
            string mode = args[0];                                   // the first argument chooses the mode
            if (mode == "prepare-fixture") return PrepareFixture(args);
            if (mode == "run") return RunArm(args);
            throw new ArgumentException("MODE_UNKNOWN:" + mode);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());                  // the reason of a refusal is saved in the launch journal
            return 2;
        }
    }

    // A named command-line argument; the absence of an obligatory name is a refusal and not a default.
    private static string Arg(string[] args, string name)
    {
        for (int i = 1; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.Ordinal)) return args[i + 1];
        throw new ArgumentException("ARG_MISSING:" + name);
    }

    // The root of the experiment is determined by the claim file already created by the wrapper and not by an argument.
    private static string FindRootWithClaim()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int depth = 0; depth < 8 && dir is not null; depth++)
        {
            if (File.Exists(Path.Combine(dir.FullName, "execution.claim"))) return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("ROOT_CLAIM_NOT_FOUND");
    }

    // The one-time pass of the owner: without a match with the claim of the root the process does nothing.
    private static void VerifyOwner(string root, string owner)
    {
        string claim = File.ReadAllText(Path.Combine(root, "execution.claim"));
        if (!claim.Contains("nonce=" + owner, StringComparison.Ordinal))
            throw new InvalidOperationException("OWNER_NONCE_MISMATCH");
    }

    // The claim is created in the CreateNew mode: a repeated entry by the same path is rejected by the file system.
    private static void CreateClaim(string path, string body)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(body);
    }

    private static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // ---------- the mode of preparing the sample ----------

    private static int PrepareFixture(string[] args)
    {
        string outPath = Arg(args, "--out");
        string owner = Arg(args, "--owner");
        string root = FindRootWithClaim();
        VerifyOwner(root, owner);

        // A separate one-time claim of the preparation: a repeated preparation by the same pass is rejected.
        CreateClaim(Path.Combine(root, "prepare.claim"),
            $"mode=prepare-fixture\nnonce={owner}\npid={Environment.ProcessId}\nutc={DateTime.UtcNow:O}\n");

        // Exactly one call of the native example generator; not a single training and not a single answer.
        var items = PatternClassifier.GenerateExamples(Seed, PerPattern);
        if (items.Count != TotalRows) throw new InvalidOperationException("FIXTURE_ROWS_" + items.Count);

        var doc = new FixtureDoc { Seed = Seed, PerPattern = PerPattern, Split = TrainRows };
        foreach (var (posSeq, pattern) in items)                     // the order of the rows is kept as it is
            doc.Rows.Add(new FixtureRow { PosSeq = posSeq, Pattern = pattern });

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(doc, JsonOut);
        using (var stream = new FileStream(outPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            stream.Write(bytes, 0, bytes.Length);                    // writing only in CreateNew, without overwriting

        Console.WriteLine("fixture_rows=" + doc.Rows.Count);
        Console.WriteLine("fixture_sha256=" + Sha256(bytes));
        Console.WriteLine("generate_calls=1 train_calls=0 predict_calls=0");
        return 0;
    }

    // ---------- the mode of a measuring arm ----------

    private static int RunArm(string[] args)
    {
        string arm = Arg(args, "--arm");
        string fixturePath = Arg(args, "--fixture");
        string outDir = Arg(args, "--out");
        string owner = Arg(args, "--owner");
        if (arm != "A" && arm != "B") throw new ArgumentException("ARM_UNKNOWN:" + arm);

        string root = FindRootWithClaim();
        VerifyOwner(root, owner);

        // Only this process creates the directory of its arm and the training claim, and only before any calls.
        Directory.CreateDirectory(outDir);
        CreateClaim(Path.Combine(outDir, "training.claim"),
            $"arm={arm}\nnonce={owner}\npid={Environment.ProcessId}\nutc={DateTime.UtcNow:O}\n");

        byte[] fixtureBytes = File.ReadAllBytes(fixturePath);        // both arms read the same bytes
        var doc = JsonSerializer.Deserialize<FixtureDoc>(fixtureBytes) ?? throw new InvalidOperationException("FIXTURE_NULL");
        if (doc.Rows.Count != TotalRows || doc.Split != TrainRows) throw new InvalidOperationException("FIXTURE_SHAPE");

        var train = new List<(int[] PosSeq, int Pattern)>(TrainRows);
        for (int i = 0; i < TrainRows; i++) train.Add((doc.Rows[i].PosSeq, doc.Rows[i].Pattern));
        var exam = new List<(int[] PosSeq, int Pattern)>(ExamRows);
        for (int i = TrainRows; i < TotalRows; i++) exam.Add((doc.Rows[i].PosSeq, doc.Rows[i].Pattern));

        // The analysis of the composition of the sample goes before the training and outside the measured sections; it does not touch the answers of the classifier.
        var composition = DescribeComposition(train, exam);

        var classifier = new PatternClassifier(NeighbourK);
        var memoryBefore = ObserveMemory(classifier);                // an empty memory is expected

        // The panel before training: this is the native fallback to rules and not a trained state.
        var beforeAnswers = new int[ExamRows];
        var beforeCost = Measure(() =>
        {
            for (int i = 0; i < ExamRows; i++) beforeAnswers[i] = classifier.Predict(exam[i].PosSeq);
        });

        // Exactly one training on 128 rows; the cost is taken separately from the answer panels.
        var trainCost = Measure(() => classifier.Train(train));

        var memoryAfter = ObserveMemory(classifier);                 // exactly 128 rows in the same order are expected

        // The panel after training: the same 32 examination rows, the same order.
        var afterAnswers = new int[ExamRows];
        var afterCost = Measure(() =>
        {
            for (int i = 0; i < ExamRows; i++) afterAnswers[i] = classifier.Predict(exam[i].PosSeq);
        });

        // The correctness is computed by the answers already received; there are no additional calls.
        var rows = new List<Dictionary<string, object?>>(ExamRows);
        int beforeCorrect = 0, afterCorrect = 0, wrongToCorrect = 0, correctToWrong = 0, changed = 0;
        for (int i = 0; i < ExamRows; i++)
        {
            bool okBefore = beforeAnswers[i] == exam[i].Pattern;
            bool okAfter = afterAnswers[i] == exam[i].Pattern;
            if (okBefore) beforeCorrect++;
            if (okAfter) afterCorrect++;
            if (!okBefore && okAfter) wrongToCorrect++;
            if (okBefore && !okAfter) correctToWrong++;
            if (beforeAnswers[i] != afterAnswers[i]) changed++;
            rows.Add(new Dictionary<string, object?>
            {
                ["index"] = i,
                ["pos_sequence"] = exam[i].PosSeq,
                ["gold"] = exam[i].Pattern,
                ["before"] = beforeAnswers[i],
                ["after"] = afterAnswers[i],
                ["correct_before"] = okBefore,
                ["correct_after"] = okAfter,
            });
        }

        // The difficult subset is the rows where the answer before training was wrong; it is computed by the answers already received.
        var hardIndexes = new List<int>();
        for (int i = 0; i < ExamRows; i++) if (beforeAnswers[i] != exam[i].Pattern) hardIndexes.Add(i);
        int hardCorrectAfter = hardIndexes.Count(i => afterAnswers[i] == exam[i].Pattern);

        var process = Process.GetCurrentProcess();
        process.Refresh();                                            // the peak working set is taken at the very end

        var packet = new Dictionary<string, object?>
        {
            ["arm"] = arm,
            ["utc"] = DateTime.UtcNow.ToString("O"),
            ["pid"] = Environment.ProcessId,
            ["dotnet_version"] = Environment.Version.ToString(),
            ["framework_description"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["fixture_path"] = Path.GetFullPath(fixturePath),
            ["fixture_sha256"] = Sha256(fixtureBytes),
            ["train_ordered_sha256"] = OrderedHash(train),
            ["exam_ordered_sha256"] = OrderedHash(exam),
            ["k"] = NeighbourK,
            ["composition"] = composition,
            ["memory_before_train"] = memoryBefore,
            ["memory_after_train"] = memoryAfter,
            ["answers_before"] = beforeAnswers,
            ["answers_after"] = afterAnswers,
            ["rows"] = rows,
            ["correct_before"] = beforeCorrect,
            ["correct_after"] = afterCorrect,
            ["wrong_before_correct_after"] = wrongToCorrect,
            ["correct_before_wrong_after"] = correctToWrong,
            ["changed_answers"] = changed,
            ["hard_indexes_from_before_panel"] = hardIndexes,
            ["hard_count"] = hardIndexes.Count,
            ["hard_correct_after"] = hardCorrectAfter,
            ["distinct_correct_classes_after"] = rows.Where(r => (bool)r["correct_after"]!).Select(r => (int)r["gold"]!).Distinct().OrderBy(x => x).ToArray(),
            ["cost_before_panel"] = beforeCost,
            ["cost_train"] = trainCost,
            ["cost_after_panel"] = afterCost,
            ["peak_working_set_bytes"] = process.PeakWorkingSet64,
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["generate_calls"] = 0,
                ["train_calls"] = 1,
                ["predict_calls"] = ExamRows * 2,
                ["warmup_calls"] = 0,
                ["retry_calls"] = 0,
                ["extra_hard_panel_calls"] = 0,
            },
        };

        byte[] outBytes = JsonSerializer.SerializeToUtf8Bytes(packet, JsonOut);
        using (var stream = new FileStream(Path.Combine(outDir, "arm.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
            stream.Write(outBytes, 0, outBytes.Length);

        Console.WriteLine($"arm={arm} before={beforeCorrect}/{ExamRows} after={afterCorrect}/{ExamRows}");
        Console.WriteLine($"memory={memoryBefore["count"]}->{memoryAfter["count"]}");
        Console.WriteLine($"alloc_after_panel={afterCost["allocated_bytes"]}");
        return 0;
    }

    // ---------- auxiliary measurements and observations ----------

    // One measurement: the time by a monotonic clock, the allocations of the current thread, the processor time and garbage collections.
    private static Dictionary<string, object?> Measure(Action body)
    {
        var process = Process.GetCurrentProcess();
        var watch = new Stopwatch();
        process.Refresh();
        TimeSpan cpuStart = process.TotalProcessorTime;
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        long allocStart = GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        body();                                                      // only the measured work inside the window
        watch.Stop();
        long allocEnd = GC.GetAllocatedBytesForCurrentThread();
        process.Refresh();
        TimeSpan cpuEnd = process.TotalProcessorTime;
        return new Dictionary<string, object?>
        {
            ["wall_ms"] = watch.Elapsed.TotalMilliseconds,
            ["allocated_bytes"] = allocEnd - allocStart,
            ["cpu_ms"] = (cpuEnd - cpuStart).TotalMilliseconds,
            ["gc0"] = GC.CollectionCount(0) - gen0,
            ["gc1"] = GC.CollectionCount(1) - gen1,
            ["gc2"] = GC.CollectionCount(2) - gen2,
        };
    }

    // Reading the private memory field directly: not only the hash of the input is checked but also the rows and the labels themselves.
    private static Dictionary<string, object?> ObserveMemory(PatternClassifier classifier)
    {
        var field = typeof(PatternClassifier).GetField("_train", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("FIELD__train_NOT_FOUND");
        var memory = (List<(int[] PosSeq, int Pattern)>)field.GetValue(classifier)!;
        var sequences = memory.Select(m => string.Join(".", m.PosSeq)).ToArray();
        var labels = memory.Select(m => m.Pattern).ToArray();
        return new Dictionary<string, object?>
        {
            ["count"] = memory.Count,
            ["ordered_sequences"] = sequences,
            ["ordered_labels"] = labels,
            ["ordered_sha256"] = Sha256(Encoding.UTF8.GetBytes(string.Join("|", sequences.Zip(labels, (s, l) => s + "#" + l)))),
        };
    }

    private static string OrderedHash(List<(int[] PosSeq, int Pattern)> rows) =>
        Sha256(Encoding.UTF8.GetBytes(string.Join("|", rows.Select(r => string.Join(".", r.PosSeq) + "#" + r.Pattern))));

    private static HashSet<(int, int)> Bigrams(int[] sequence)
    {
        var set = new HashSet<(int, int)>();
        for (int i = 0; i < sequence.Length - 1; i++) set.Add((sequence[i], sequence[i + 1]));
        return set;
    }

    private static string BigramKey(int[] sequence) =>
        string.Join(",", Bigrams(sequence).Select(p => p.Item1 + "-" + p.Item2).OrderBy(s => s, StringComparer.Ordinal));

    // The composition of the sample: what exactly limits the conclusion and what a constant answer without any training would give.
    private static Dictionary<string, object?> DescribeComposition(
        List<(int[] PosSeq, int Pattern)> train,
        List<(int[] PosSeq, int Pattern)> exam)
    {
        var trainLabels = new Dictionary<string, int>();
        foreach (var row in train) trainLabels[row.Pattern.ToString()] = trainLabels.GetValueOrDefault(row.Pattern.ToString()) + 1;
        var examLabels = new Dictionary<string, int>();
        foreach (var row in exam) examLabels[row.Pattern.ToString()] = examLabels.GetValueOrDefault(row.Pattern.ToString()) + 1;

        string Key(int[] s) => string.Join(".", s);
        var trainSeqs = train.Select(r => Key(r.PosSeq)).ToList();
        var examSeqs = exam.Select(r => Key(r.PosSeq)).ToList();
        var trainSeqSet = trainSeqs.ToHashSet(StringComparer.Ordinal);
        var trainPairSet = train.Select(r => Key(r.PosSeq) + "#" + r.Pattern).ToHashSet(StringComparer.Ordinal);

        // Contradicting labels: one and the same sequence is trained under different classes.
        var seqToLabels = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
        foreach (var row in train)
        {
            string key = Key(row.PosSeq);
            if (!seqToLabels.TryGetValue(key, out var set)) seqToLabels[key] = set = new HashSet<int>();
            set.Add(row.Pattern);
        }

        var trainBigramKeys = train.Select(r => BigramKey(r.PosSeq)).ToHashSet(StringComparer.Ordinal);
        var examBigramKeys = exam.Select(r => BigramKey(r.PosSeq)).ToList();

        // The constant label is chosen before the exam: the majority of the training rows, at a tie the smaller class number.
        int constantLabel = trainLabels
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => int.Parse(kv.Key))
            .Select(kv => int.Parse(kv.Key))
            .First();
        int constantCorrect = exam.Count(r => r.Pattern == constantLabel);
        var constantByClass = new Dictionary<string, int>();
        foreach (var row in exam)
        {
            string key = row.Pattern.ToString();
            constantByClass[key] = constantByClass.GetValueOrDefault(key) + (row.Pattern == constantLabel ? 1 : 0);
        }

        var classesInExam = exam.Select(r => r.Pattern).Distinct().OrderBy(x => x).ToArray();
        var unsupported = classesInExam.Where(c => !train.Any(r => r.Pattern == c)).ToArray();

        return new Dictionary<string, object?>
        {
            ["train_rows"] = train.Count,
            ["exam_rows"] = exam.Count,
            ["train_label_counts"] = trainLabels,
            ["exam_label_counts"] = examLabels,
            ["train_unique_sequences"] = trainSeqSet.Count,
            ["exam_unique_sequences"] = examSeqs.ToHashSet(StringComparer.Ordinal).Count,
            ["exam_rows_with_sequence_also_in_train"] = examSeqs.Count(s => trainSeqSet.Contains(s)),
            ["exam_rows_with_same_sequence_and_label_in_train"] = exam.Count(r => trainPairSet.Contains(Key(r.PosSeq) + "#" + r.Pattern)),
            ["train_sequences_with_contradicting_labels"] = seqToLabels.Count(kv => kv.Value.Count > 1),
            ["train_duplicate_sequence_rows"] = train.Count - trainSeqSet.Count,
            ["train_unique_bigram_sets"] = trainBigramKeys.Count,
            ["exam_unique_bigram_sets"] = examBigramKeys.ToHashSet(StringComparer.Ordinal).Count,
            ["exam_rows_with_bigram_set_also_in_train"] = examBigramKeys.Count(k => trainBigramKeys.Contains(k)),
            ["classes_in_exam"] = classesInExam,
            ["unsupported_classes_absent_from_train"] = unsupported,
            ["constant_label_train_majority"] = constantLabel,
            ["constant_label_correct_over_exam"] = constantCorrect,
            ["constant_label_correct_by_gold_class"] = constantByClass,
        };
    }
}

// A row of the sample: explicit properties instead of a tuple so as not to depend on the serialization of ValueTuple fields.
internal sealed class FixtureRow
{
    public int[] PosSeq { get; set; } = [];
    public int Pattern { get; set; }
}

// The document of the sample: the seed, the number of examples per template, the boundary of the split and 160 ordered rows.
internal sealed class FixtureDoc
{
    public int Seed { get; set; }
    public int PerPattern { get; set; }
    public int Split { get; set; }
    public List<FixtureRow> Rows { get; set; } = new();
}
