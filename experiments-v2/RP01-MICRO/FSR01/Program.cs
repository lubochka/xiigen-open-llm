// Experiment FILE-STATIC-RECEIVER-01: a false label "add a null check" from a static field.
// One common trained start, two arms with the same reader and the only difference in
// how the lessons are labelled. The card:
// docs/plans/replanning-possible-diffs/experimets/cards/FILE-STATIC-RECEIVER-01.md

using System.Diagnostics;                 // a monotonic clock and the processor time of the process
using System.Reflection;                  // the reading of the predictor's actual trainable memory
using System.Security.Cryptography;       // the fingerprints of the set, the memory and the states
using System.Text;                        // the exact bytes for the fingerprints
using System.Text.Json;                   // the reading of the set and the writing of all the states
using Microsoft.CodeAnalysis;             // the check of the binding of the access receiver
using Microsoft.CodeAnalysis.CSharp;      // the parsing of the set's sources
using Microsoft.CodeAnalysis.CSharp.Syntax; // the member access nodes
using ArmA = Fsr01.NativeA;               // a copy of the pinned source without changes
using ArmB = Fsr01.NativeB;               // the same copy with the only factor

internal static class Program
{
    private const string CardId = "FILE-STATIC-RECEIVER-01";
    private const string PinnedCommit = "43e2337d68dad0e4ab8d7fbb0cea38406b592b61";
    private const string PinnedBlob = "ef7a88a3c4c2540569b9ce6f204d8e4750875501";
    private const string FixtureSha256 = "bc4a70298103d95728c0aa69211cbf5d93ac0dcc3babd7d36b163c43a27d1c69";
    private const int K = 3;

    private static readonly JsonSerializerOptions JsonOut = new() { WriteIndented = true };
    private static readonly JsonSerializerOptions JsonIn = new() { PropertyNameCaseInsensitive = true };
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    // One row of the assigned set.
    private sealed record Row(string Id, string Family, string Gold, string Source);

    private sealed record Fixture(
        string Schema, string ExperimentId, string Topic, string Model,
        Row[] CommonTrain, Row[] NewTrain, string[] ReadoutOrder,
        Row[] UntrainedCollisionProbes, string ConstantBaseline, string Interpretation);

    // The accumulator of the cost of one kind of work.
    private sealed class Meter
    {
        private readonly Stopwatch _watch = new();
        private long _alloc;
        private TimeSpan _cpu;
        private readonly Process _process = Process.GetCurrentProcess();
        public int Segments { get; private set; }

        public T Measure<T>(Func<T> action)
        {
            Segments++;
            _process.Refresh();
            var cpuStart = _process.TotalProcessorTime;
            long allocStart = GC.GetAllocatedBytesForCurrentThread();
            _watch.Start();
            var value = action();
            _watch.Stop();
            _alloc += GC.GetAllocatedBytesForCurrentThread() - allocStart;
            _process.Refresh();
            _cpu += _process.TotalProcessorTime - cpuStart;
            return value;
        }

        public void Measure(Action action) => Measure<object?>(() => { action(); return null; });

        public object Snapshot() => new Dictionary<string, object?>
        {
            ["segments"] = Segments,
            ["wall_ms"] = _watch.Elapsed.TotalMilliseconds,
            ["allocated_bytes_current_thread"] = _alloc,
            ["process_cpu_ms"] = _cpu.TotalMilliseconds,
        };
    }

    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 2;
        }
    }

    private static string Sha256Hex(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Sha256Hex(string text) => Sha256Hex(Utf8NoBom.GetBytes(text));
    private static string Norm(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static void WriteCreateNew(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        var bytes = Utf8NoBom.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static void WriteJson(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOut), Utf8NoBom);
    }

    private static string Arg(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        throw new ArgumentException("MISSING_ARGUMENT:" + name);
    }

    // The predictor's actual trainable memory, read from its private field.
    private static List<(float[] Features, int Label)> ReadMemory(ArmA.FileActionKnnPredictor predictor)
    {
        var field = typeof(ArmA.FileActionKnnPredictor)
            .GetField("_train", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("MEMORY_FIELD_NOT_FOUND");
        return (List<(float[] Features, int Label)>)field.GetValue(predictor)!;
    }

    private static string MemoryHash(IReadOnlyList<(float[] Features, int Label)> memory)
    {
        var buffer = new List<byte>();
        foreach (var (features, label) in memory)
        {
            foreach (float value in features)
                buffer.AddRange(BitConverter.GetBytes(value));
            buffer.AddRange(BitConverter.GetBytes(label));
        }
        return Sha256Hex(buffer.ToArray());
    }

    private static object MemoryJson(IReadOnlyList<(float[] Features, int Label)> memory, IReadOnlyList<Row> rows) =>
        new Dictionary<string, object?>
        {
            ["lesson_count"] = memory.Count,
            ["combined_sha256"] = MemoryHash(memory),
            ["lessons"] = memory.Select((pair, index) => new Dictionary<string, object?>
            {
                ["order"] = index,
                ["id"] = index < rows.Count ? rows[index].Id : null,
                ["family"] = index < rows.Count ? rows[index].Family : null,
                ["gold"] = index < rows.Count ? rows[index].Gold : null,
                ["label_index"] = pair.Label,
                ["label_name"] = ArmA.ActionLabelGenerator.Labels[pair.Label],
                ["features"] = pair.Features,
                ["features_sha256"] = Sha256Hex(pair.Features.SelectMany(BitConverter.GetBytes).ToArray()),
            }).ToArray(),
        };

    private static int Run(string[] args)
    {
        string attempt = Arg(args, "--attempt");
        string fixturePath = Arg(args, "--fixture");
        string nonce = Arg(args, "--nonce");
        if (attempt != "a001") throw new ArgumentException("ATTEMPT_UNEXPECTED:" + attempt);

        string hostRoot = Norm(Directory.GetCurrentDirectory());
        string attemptRoot = Norm(Path.Combine(hostRoot, attempt));
        string resultRoot = Norm(Path.Combine(attemptRoot, "results"));
        string claimPath = Path.Combine(attemptRoot, "execution.claim");
        string studyClaimPath = Path.Combine(attemptRoot, "study.claim");

        // ── The check of the launch claim before any work with the set and the memory ──
        if (!File.Exists(claimPath)) throw new InvalidOperationException("EXECUTION_CLAIM_MISSING:" + claimPath);
        var claim = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllBytes(claimPath))!;
        if (claim["ownerNonce"].GetString() != nonce) throw new InvalidOperationException("NONCE_MISMATCH");
        if (Norm(claim["host"].GetString()!) != hostRoot) throw new InvalidOperationException("HOST_PATH_MISMATCH");
        if (Norm(claim["resultRoot"].GetString()!) != resultRoot) throw new InvalidOperationException("RESULT_ROOT_MISMATCH");
        if (Norm(claim["fixture"].GetString()!) != Norm(fixturePath)) throw new InvalidOperationException("FIXTURE_PATH_MISMATCH");

        int launcherPid = claim["launcherPid"].GetInt32();
        var launcherStartClaimed = DateTimeOffset.Parse(claim["launcherStartUtc"].GetString()!).UtcDateTime;
        DateTime launcherStartActual;
        try
        {
            launcherStartActual = Process.GetProcessById(launcherPid).StartTime.ToUniversalTime();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("LAUNCHER_PROCESS_NOT_ALIVE:" + launcherPid + ":" + ex.GetType().Name);
        }
        double startDeltaSeconds = Math.Abs((launcherStartActual - launcherStartClaimed).TotalSeconds);
        if (startDeltaSeconds > 2.0)
            throw new InvalidOperationException($"LAUNCHER_START_TIME_MISMATCH:{startDeltaSeconds:F3}s");

        // ── The claim of the experiment itself: created once before the first extraction and Train ──
        if (File.Exists(studyClaimPath))
        {
            Console.WriteLine("EXISTING_ATTEMPT: заявка опыта уже существует — попытка считается выданной: " + studyClaimPath);
            return 0;
        }
        var childProcess = Process.GetCurrentProcess();
        WriteCreateNew(studyClaimPath, JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["attempt"] = attempt,
            ["ownerNonce"] = nonce,
            ["childPid"] = Environment.ProcessId,
            ["childStartUtc"] = childProcess.StartTime.ToUniversalTime().ToString("o"),
            ["launcherPid"] = launcherPid,
            ["startedUtc"] = DateTimeOffset.UtcNow.ToString("o"),
            ["noRetry"] = true,
        }, JsonOut));

        // ── The assigned set: the bytes do not change, the fingerprint is compared ──
        byte[] fixtureBytes = File.ReadAllBytes(fixturePath);
        string fixtureSha = Sha256Hex(fixtureBytes);
        if (fixtureSha != FixtureSha256) throw new InvalidOperationException("FIXTURE_SHA_MISMATCH:" + fixtureSha);
        var fixture = JsonSerializer.Deserialize<Fixture>(fixtureBytes, JsonIn)!;

        var byId = fixture.CommonTrain.Concat(fixture.NewTrain).Concat(fixture.UntrainedCollisionProbes)
            .ToDictionary(r => r.Id, r => r);
        var readout = fixture.ReadoutOrder.Select(id => byId[id]).ToArray();   // 11 rows in the assigned order
        var commonRows = fixture.CommonTrain;                                   // 6 common lessons
        var newRows = fixture.NewTrain;                                         // 3 new lessons
        var trainRows = commonRows.Concat(newRows).ToArray();                   // 9 lessons in the assigned order

        var startedUtc = DateTimeOffset.UtcNow;

        // ── The preparation of labels and features: accounted for separately from Train and the readings ──
        var featureMeter = new Meter();
        var labelMeterA = new Meter();
        var labelMeterB = new Meter();

        var featuresA = readout.Select(r => featureMeter.Measure(() => ArmA.ActionLabelGenerator.FeatureVector(r.Source))).ToArray();
        var featuresB = readout.Select(r => ArmB.ActionLabelGenerator.FeatureVector(r.Source)).ToArray();
        bool featureVectorsIdentical = featuresA.Zip(featuresB).All(p => p.First.SequenceEqual(p.Second));

        var labelsA = trainRows.Select(r => labelMeterA.Measure(() => ArmA.ActionLabelGenerator.Label(r.Source))).ToArray();
        var labelsB = trainRows.Select(r => labelMeterB.Measure(() => ArmB.ActionLabelGenerator.Label(r.Source))).ToArray();

        // The labels of the control queries are only diagnostics; they are never trained.
        var probeLabels = fixture.UntrainedCollisionProbes.Select(r => new Dictionary<string, object?>
        {
            ["id"] = r.Id,
            ["gold"] = r.Gold,
            ["label_arm_a"] = ArmA.ActionLabelGenerator.Labels[ArmA.ActionLabelGenerator.Label(r.Source)],
            ["label_arm_b"] = ArmB.ActionLabelGenerator.Labels[ArmB.ActionLabelGenerator.Label(r.Source)],
        }).ToArray();

        bool commonLabelsAgree = labelsA.Take(commonRows.Length).SequenceEqual(labelsB.Take(commonRows.Length));

        // ── The check of the receiver's binding on the three new lessons ────
        var binding = readout.Select(r => BindingReport(r)).ToArray();
        var staticBinding = binding.Where(b => newRows.Any(n => n.Id == (string)b["id"]!)).ToArray();
        bool bindingOk = staticBinding.All(b => (int)b["member_access_count"]! >= 1
                                             && (int)b["static_field_receiver_count"]! == (int)b["member_access_count"]!);

        var featureIndex = readout.Select((r, i) => (r.Id, i)).ToDictionary(x => x.Id, x => x.i);
        float[] F(string id) => featuresA[featureIndex[id]];

        var commonPairsA = commonRows.Select((r, i) => (F(r.Id), labelsA[i])).ToList();
        var commonPairsB = commonRows.Select((r, i) => (F(r.Id), labelsB[i])).ToList();
        var fullPairsA = trainRows.Select((r, i) => (F(r.Id), labelsA[i])).ToList();
        var fullPairsB = trainRows.Select((r, i) => (F(r.Id), labelsB[i])).ToList();

        var trainMeter = new Meter();
        var readoutMeter = new Meter();
        int trainCalls = 0, predictCalls = 0;

        int[] Readout(ArmA.FileActionKnnPredictor predictor)
        {
            var answers = new int[readout.Length];
            for (int i = 0; i < readout.Length; i++)
            {
                int index = i;
                answers[i] = readoutMeter.Measure(() => predictor.Predict(featuresA[index]));
                predictCalls++;
            }
            return answers;
        }

        // ── Step 1: the common trained start S0 ─────────────────────────────
        var common = new ArmA.FileActionKnnPredictor(K);
        int sizeBeforeCommon = common.TrainingSize;
        trainMeter.Measure(() => common.Train(commonPairsA)); trainCalls++;
        int sizeAfterCommon = common.TrainingSize;
        var commonMemory = ReadMemory(common).Select(p => (p.Features, p.Label)).ToList();
        var commonAnswers = Readout(common);

        // ── Step 2: the qualification of S0 ─────────────────────────────────
        var groups = new Dictionary<string, string[]>
        {
            ["plain"] = ["C-M1", "C-M2", "C-M3"],
            ["instance"] = ["C-N1", "C-N2", "C-N3"],
            ["static"] = ["S1", "S2", "S3"],
            ["collision"] = ["Q-CS", "Q-CI"],
        };
        int CorrectIn(string group, int[] answers) => groups[group]
            .Count(id => ArmA.ActionLabelGenerator.Labels[answers[featureIndex[id]]] == byId[id].Gold);

        bool qualified = sizeBeforeCommon == 0 && sizeAfterCommon == commonRows.Length
                         && CorrectIn("plain", commonAnswers) == 3 && CorrectIn("instance", commonAnswers) == 3;

        // ── Step 3: restoring the same S0 in two independent instances ──────
        var armA = new ArmA.FileActionKnnPredictor(K);
        trainMeter.Measure(() => armA.Train(commonPairsA)); trainCalls++;
        string hashA0 = MemoryHash(ReadMemory(armA));
        var answersA0 = Readout(armA);

        var armB = new ArmA.FileActionKnnPredictor(K);
        trainMeter.Measure(() => armB.Train(commonPairsA)); trainCalls++;
        string hashB0 = MemoryHash(ReadMemory(armB));
        var answersB0 = Readout(armB);

        bool restoreParity = hashA0 == hashB0 && hashA0 == MemoryHash(commonMemory)
                             && answersA0.SequenceEqual(answersB0) && answersA0.SequenceEqual(commonAnswers);

        // ── Step 4: updating the memory with the same set and different labels ──
        trainMeter.Measure(() => armA.Train(fullPairsA)); trainCalls++;
        var memoryA1 = ReadMemory(armA).Select(p => (p.Features, p.Label)).ToList();
        var answersA1 = Readout(armA);

        trainMeter.Measure(() => armB.Train(fullPairsB)); trainCalls++;
        var memoryB1 = ReadMemory(armB).Select(p => (p.Features, p.Label)).ToList();
        var answersB1 = Readout(armB);

        // ── The metrics of the panel ────────────────────────────────────────
        object Panel(string name, int[] answers) => new Dictionary<string, object?>
        {
            ["panel"] = name,
            ["rows"] = readout.Select((r, i) => new Dictionary<string, object?>
            {
                ["id"] = r.Id,
                ["family"] = r.Family,
                ["gold"] = r.Gold,
                ["predicted"] = ArmA.ActionLabelGenerator.Labels[answers[i]],
                ["correct"] = ArmA.ActionLabelGenerator.Labels[answers[i]] == r.Gold,
                ["false_null_check"] = ArmA.ActionLabelGenerator.Labels[answers[i]] == "ADD_NULL_CHECK" && r.Gold != "ADD_NULL_CHECK",
            }).ToArray(),
            ["correct_by_group"] = groups.ToDictionary(g => g.Key, g => $"{CorrectIn(g.Key, answers)}/{g.Value.Length}"),
            ["false_null_check_by_group"] = groups.ToDictionary(
                g => g.Key,
                g => g.Value.Count(id => ArmA.ActionLabelGenerator.Labels[answers[featureIndex[id]]] == "ADD_NULL_CHECK"
                                         && byId[id].Gold != "ADD_NULL_CHECK")),
            ["false_null_check_total"] = readout.Count((r) =>
                ArmA.ActionLabelGenerator.Labels[answers[featureIndex[r.Id]]] == "ADD_NULL_CHECK" && r.Gold != "ADD_NULL_CHECK"),
            ["whole_panel_correct"] = readout.Count(r =>
                ArmA.ActionLabelGenerator.Labels[answers[featureIndex[r.Id]]] == r.Gold),
            ["whole_panel_total"] = readout.Length,
        };

        int constantBaselineCorrect = readout.Count(r => r.Gold == fixture.ConstantBaseline);

        // ── Saving the states ───────────────────────────────────────────────
        WriteJson(Path.Combine(resultRoot, "common/memory.json"), MemoryJson(commonMemory, commonRows));
        WriteJson(Path.Combine(resultRoot, "common/preparation.json"), new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["startedUtc"] = startedUtc.ToString("o"),
            ["pinned_core_commit"] = PinnedCommit,
            ["pinned_blob_sha1"] = PinnedBlob,
            ["fixture_path"] = Norm(fixturePath),
            ["fixture_sha256"] = fixtureSha,
            ["model"] = fixture.Model,
            ["k"] = K,
            ["training_size_before_common_train"] = sizeBeforeCommon,
            ["training_size_after_common_train"] = sizeAfterCommon,
            ["empty_reader_note"] = "Пустой читатель по исходнику всегда отвечает ADD_METHOD; пустое чтение не выполнялось и за измерение не выдаётся.",
            ["common_labels_arm_a"] = labelsA.Take(commonRows.Length).Select(l => ArmA.ActionLabelGenerator.Labels[l]).ToArray(),
            ["common_labels_arm_b"] = labelsB.Take(commonRows.Length).Select(l => ArmA.ActionLabelGenerator.Labels[l]).ToArray(),
            ["common_labels_agree"] = commonLabelsAgree,
            ["common_panel"] = Panel("S0", commonAnswers),
            ["qualified"] = qualified,
            ["qualification_rule"] = "TrainingSize=6, plain 3/3, instance 3/3",
        });

        foreach (var (arm, hash0, a0, memory1, a1, labels) in new[]
                 {
                     ("A", hashA0, answersA0, memoryA1, answersA1, labelsA),
                     ("B", hashB0, answersB0, memoryB1, answersB1, labelsB),
                 })
        {
            WriteJson(Path.Combine(resultRoot, arm, "state-before.json"), new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["restored_from"] = "S0 (6 уроков общего старта)",
                ["memory_sha256"] = hash0,
                ["lesson_count"] = commonRows.Length,
            });
            WriteJson(Path.Combine(resultRoot, arm, "state-after.json"), new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["memory"] = MemoryJson(memory1, trainRows),
                ["train_labels"] = labels.Select(l => ArmA.ActionLabelGenerator.Labels[l]).ToArray(),
                ["train_label_indices"] = labels,
            });
            WriteJson(Path.Combine(resultRoot, arm, "readouts.json"), new Dictionary<string, object?>
            {
                ["arm"] = arm,
                ["before"] = Panel(arm + "0", a0),
                ["after"] = Panel(arm + "1", a1),
            });
        }

        var result = new Dictionary<string, object?>
        {
            ["card"] = CardId,
            ["attempt"] = attempt,
            ["startedUtc"] = startedUtc.ToString("o"),
            ["completedUtc"] = DateTimeOffset.UtcNow.ToString("o"),
            ["childPid"] = Environment.ProcessId,
            ["launcherPid"] = launcherPid,
            ["framework"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["source"] = new Dictionary<string, object?>
            {
                ["pinned_core_commit"] = PinnedCommit,
                ["pinned_blob_sha1"] = PinnedBlob,
                ["fixture_sha256"] = fixtureSha,
                ["fixture_path"] = Norm(fixturePath),
            },
            ["execution_status"] = !bindingOk ? "BLOCKED_SEMANTIC_BINDING"
                                 : !qualified ? "INVALID_LEARNING_BASELINE"
                                 : !restoreParity ? "BLOCKED_STATE_PARITY"
                                 : "COMPLETED",
            ["qualification"] = new Dictionary<string, object?>
            {
                ["training_size_before"] = sizeBeforeCommon,
                ["training_size_after"] = sizeAfterCommon,
                ["plain_correct"] = $"{CorrectIn("plain", commonAnswers)}/3",
                ["instance_correct"] = $"{CorrectIn("instance", commonAnswers)}/3",
                ["qualified"] = qualified,
            },
            ["restore_parity"] = new Dictionary<string, object?>
            {
                ["memory_sha256_A0"] = hashA0,
                ["memory_sha256_B0"] = hashB0,
                ["memory_sha256_S0"] = MemoryHash(commonMemory),
                ["readouts_identical"] = answersA0.SequenceEqual(answersB0),
                ["parity"] = restoreParity,
            },
            ["semantic_binding"] = new Dictionary<string, object?>
            {
                ["ok_on_new_lessons"] = bindingOk,
                ["per_row"] = binding,
            },
            ["labels"] = new Dictionary<string, object?>
            {
                ["train_order"] = trainRows.Select(r => r.Id).ToArray(),
                ["arm_a"] = labelsA.Select(l => ArmA.ActionLabelGenerator.Labels[l]).ToArray(),
                ["arm_b"] = labelsB.Select(l => ArmA.ActionLabelGenerator.Labels[l]).ToArray(),
                ["common_labels_agree"] = commonLabelsAgree,
                ["changed_rows"] = trainRows.Where((r, i) => labelsA[i] != labelsB[i]).Select(r => r.Id).ToArray(),
                ["untrained_probe_labels"] = probeLabels,
            },
            ["feature_vectors_identical_between_copies"] = featureVectorsIdentical,
            ["panels"] = new Dictionary<string, object?>
            {
                ["S0"] = Panel("S0", commonAnswers),
                ["A0"] = Panel("A0", answersA0),
                ["B0"] = Panel("B0", answersB0),
                ["A1"] = Panel("A1", answersA1),
                ["B1"] = Panel("B1", answersB1),
            },
            ["constant_baseline"] = new Dictionary<string, object?>
            {
                ["label"] = fixture.ConstantBaseline,
                ["correct_on_panel"] = $"{constantBaselineCorrect}/{readout.Length}",
            },
            ["memory_sizes"] = new Dictionary<string, object?>
            {
                ["S0"] = commonMemory.Count,
                ["A1"] = memoryA1.Count,
                ["B1"] = memoryB1.Count,
                ["new_unique_lessons"] = newRows.Length,
            },
            ["state_hashes"] = new Dictionary<string, object?>
            {
                ["A0"] = hashA0, ["B0"] = hashB0,
                ["A1"] = MemoryHash(memoryA1), ["B1"] = MemoryHash(memoryB1),
            },
            ["budget_actual"] = new Dictionary<string, object?>
            {
                ["native_train_calls"] = trainCalls,
                ["native_predict_calls"] = predictCalls,
                ["memory_pairs_passed_total"] = commonPairsA.Count * 3 + fullPairsA.Count * 2,
                ["new_unique_lessons"] = newRows.Length,
                ["generate_calls"] = 0,
                ["external_teacher_calls"] = 0,
            },
            ["cost"] = new Dictionary<string, object?>
            {
                ["feature_extraction"] = featureMeter.Snapshot(),
                ["label_preparation_arm_a"] = labelMeterA.Snapshot(),
                ["label_preparation_arm_b_includes_semantic_model"] = labelMeterB.Snapshot(),
                ["train_all_five_calls"] = trainMeter.Snapshot(),
                ["readout_all_fifty_five_calls"] = readoutMeter.Snapshot(),
                ["note"] = "Общий расход S0 учтён один раз и не приписан ни одному плечу; " +
                           "процессорное время Windows квантовано шагом около 15,625 мс.",
            },
            ["process_peak_working_set_bytes_context_only"] = Process.GetCurrentProcess().PeakWorkingSet64,
            ["limitation"] = "Девять чтений обученных семейств измеряют подогнанную память, а не независимое " +
                             "структурное обобщение. Два контрольных запроса никогда не обучаются и намеренно " +
                             "сталкиваются по вектору признаков.",
        };
        WriteJson(Path.Combine(resultRoot, "result.json"), result);

        Console.WriteLine($"status={result["execution_status"]} qualified={qualified} parity={restoreParity} binding={bindingOk}");
        Console.WriteLine($"labels changed on: [{string.Join(",", trainRows.Where((r, i) => labelsA[i] != labelsB[i]).Select(r => r.Id))}]");
        Console.WriteLine($"A1 correct={((Dictionary<string, object?>)Panel("A1", answersA1))["whole_panel_correct"]}/11 " +
                          $"B1 correct={((Dictionary<string, object?>)Panel("B1", answersB1))["whole_panel_correct"]}/11");
        Console.WriteLine($"A1 false null-checks={((Dictionary<string, object?>)Panel("A1", answersA1))["false_null_check_total"]} " +
                          $"B1 false null-checks={((Dictionary<string, object?>)Panel("B1", answersB1))["false_null_check_total"]}");
        Console.WriteLine($"train={trainCalls} predict={predictCalls}");
        return result["execution_status"]!.ToString() == "COMPLETED" ? 0 : 3;
    }

    // The report on the binding of the access receivers for one row of the set.
    private static Dictionary<string, object?> BindingReport(Row row)
    {
        var tree = CSharpSyntaxTree.ParseText(row.Source);
        var compilation = CSharpCompilation.Create(
            "Fsr01BindingProbe",
            [tree],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var model = compilation.GetSemanticModel(tree);
        var accesses = tree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
            .Where(node => node.Kind() == SyntaxKind.SimpleMemberAccessExpression).ToArray();

        int staticField = 0, instanceField = 0, unresolved = 0, other = 0;
        foreach (var access in accesses)
        {
            var symbol = model.GetSymbolInfo(access).Symbol;
            if (symbol is IFieldSymbol { IsStatic: true }) staticField++;
            else if (symbol is IFieldSymbol) instanceField++;
            else if (symbol is null) unresolved++;
            else other++;
        }

        var diagnostics = compilation.GetDiagnostics();
        return new Dictionary<string, object?>
        {
            ["id"] = row.Id,
            ["family"] = row.Family,
            ["member_access_count"] = accesses.Length,
            ["static_field_receiver_count"] = staticField,
            ["instance_field_receiver_count"] = instanceField,
            ["unresolved_symbol_count"] = unresolved,
            ["other_symbol_count"] = other,
            ["diagnostic_error_count"] = diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error),
            ["diagnostic_warning_count"] = diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning),
            ["diagnostics"] = diagnostics.Select(d => d.ToString()).ToArray(),
        };
    }
}
