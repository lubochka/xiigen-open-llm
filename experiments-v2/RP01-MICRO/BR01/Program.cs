// Host for BPE-REALIZED-MERGE-COUNT-01.
// One child process per arm performs the native byte-vocabulary initialization,
// the no-update control clone, the before/after EXAM readouts and exactly one
// content Train. The controller only reads the two raw result files.
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tokenizer;

#if VARIANT_A
// The compiled arm label is baked in at build time by -p:Variant=A.
const string BuiltVariant = "A";
#elif VARIANT_B
// The compiled arm label is baked in at build time by -p:Variant=B.
const string BuiltVariant = "B";
#else
#error Build this host with -p:Variant=A or -p:Variant=B.
#endif

// Every artifact this host writes is UTF-8 without a byte-order mark.
var utf8NoBom = new UTF8Encoding(false);
// Raw journals stay readable: indented, and punctuation is not escaped away.
var jsonOut = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};
// The fixture is read with the snake_case names written in the card.
var jsonIn = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

if (args.Length == 0)
{
    Console.Error.WriteLine("USAGE: run-pair --peer <dll> --fixture <path> --attempt <id> | run-arm --arm A|B --fixture <path> --output <path>");
    return 2;
}

try
{
    // Two finite verbs only; there is no interactive or looping mode.
    return args[0] switch
    {
        "run-arm" => RunArm(),
        "run-pair" => RunPair(),
        _ => Unknown(args[0])
    };
}
catch (Exception ex)
{
    // Any unexpected failure keeps a non-zero exit code and the stage text.
    Console.Error.WriteLine("HOST_FAILURE: " + ex);
    return 9;
}

// Reports an unsupported verb without guessing what the caller meant.
int Unknown(string verb)
{
    Console.Error.WriteLine("UNKNOWN_VERB: " + verb);
    return 2;
}

// Reads one required named argument; a missing one is a hard preparation error.
string Arg(string name)
{
    for (int i = 1; i < args.Length - 1; i++)
        if (args[i] == name)
            return args[i + 1];
    throw new ArgumentException("MISSING_ARGUMENT: " + name);
}

// ── Arm child ─────────────────────────────────────────────────────────────

// Executes one measured arm end to end and writes its raw JSON result.
int RunArm()
{
    var arm = Arg("--arm");
    var fixturePath = Path.GetFullPath(Arg("--fixture"));
    var outputPath = Path.GetFullPath(Arg("--output"));

    // A mislabelled call would silently compare an arm against itself.
    if (arm != BuiltVariant)
    {
        Console.Error.WriteLine($"VARIANT_MISMATCH: binary is {BuiltVariant}, call asked for {arm}");
        return 3;
    }

    var resultDir = Path.GetDirectoryName(outputPath)!;
    var hostRoot = Directory.GetParent(fixturePath)!.Parent!.FullName;
    var stage = "claim";

    try
    {
        // Exclusive per-arm training claim, taken before any native vocabulary work.
        using (new FileStream(Path.Combine(resultDir, $"training-{arm}.claim"),
                              FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
        }

        stage = "read-fixture";
        var fixtureBytes = File.ReadAllBytes(fixturePath);
        var fixture = JsonSerializer.Deserialize<Fixture>(fixtureBytes, jsonIn)
                      ?? throw new InvalidOperationException("FIXTURE_PARSE_FAILED");
        // TRAIN is the fixture lines joined by LF with no trailing LF.
        var corpus = string.Join("\n", fixture.TrainLines);
        var corpusBytes = Encoding.UTF8.GetBytes(corpus);

        // Source identity of exactly the two files this arm compiled.
        var armSourcePath = Path.Combine(hostRoot, arm, "BpeTokenizer.cs");
        var splitterPath = Path.Combine(hostRoot, "common", "RegexSplitter.cs");

        var process = Process.GetCurrentProcess();

        stage = "init-train";
        // Step 1: byte-vocabulary initialization, separate from content training.
        var tokenizer = new BpeTokenizer();
        var initIssued = DateTime.UtcNow;
        tokenizer.Train("", 256);
        var initCompleted = DateTime.UtcNow;

        var initialState = CanonicalState(tokenizer);
        var initialHash = tokenizer.ComputeStateSha256();
        var initialVocab = tokenizer.VocabSize;
        var initialMerges = ReadMerges(tokenizer);

        stage = "control-clone";
        // Step 2: no-update control built by native Save then rewind then Load.
        using var controlStream = new MemoryStream();
        tokenizer.Save(controlStream);
        controlStream.Position = 0;
        var control = BpeTokenizer.Load(controlStream);
        var controlHashBefore = control.ComputeStateSha256();

        stage = "before-readout";
        // Step 3: five EXAM readouts on the trainable tokenizer and on the control.
        var examBefore = fixture.Exam.Select(item => Readout(tokenizer, item)).ToList();
        var controlBefore = fixture.Exam.Select(item => Readout(control, item)).ToList();
        // One TRAIN encode for the baseline token count only.
        var trainTokensBefore = tokenizer.Encode(corpus).Count;

        stage = "content-train";
        // Step 4: counters taken immediately around the single content Train.
        process.Refresh();
        var cpuBefore = process.TotalProcessorTime;
        var gc0Before = GC.CollectionCount(0);
        var gc1Before = GC.CollectionCount(1);
        var gc2Before = GC.CollectionCount(2);
        var allocBefore = GC.GetAllocatedBytesForCurrentThread();
        var contentIssued = DateTime.UtcNow;
        var watch = Stopwatch.StartNew();
        tokenizer.Train(corpus, fixture.TargetVocab);
        watch.Stop();
        var contentCompleted = DateTime.UtcNow;
        var allocAfter = GC.GetAllocatedBytesForCurrentThread();
        var gc0After = GC.CollectionCount(0);
        var gc1After = GC.CollectionCount(1);
        var gc2After = GC.CollectionCount(2);
        process.Refresh();
        var cpuAfter = process.TotalProcessorTime;

        stage = "after-readout";
        // Step 5: learned state, then the same readouts on both tokenizers.
        var finalState = CanonicalState(tokenizer);
        var finalHash = tokenizer.ComputeStateSha256();
        var finalVocab = tokenizer.VocabSize;
        var finalMerges = ReadMerges(tokenizer);
        var examAfter = fixture.Exam.Select(item => Readout(tokenizer, item)).ToList();
        var controlAfter = fixture.Exam.Select(item => Readout(control, item)).ToList();
        var trainTokensAfter = tokenizer.Encode(corpus).Count;
        var controlHashAfter = control.ComputeStateSha256();

        stage = "write-raw";
        // Step 6: persist the canonical states beside the raw measurement file.
        File.WriteAllText(Path.Combine(resultDir, $"{arm}-initial-state.json"), initialState, utf8NoBom);
        File.WriteAllText(Path.Combine(resultDir, $"{arm}-final-state.json"), finalState, utf8NoBom);

        var result = new ArmResult(
            Id: fixture.Id,
            Arm: arm,
            BuiltVariant: BuiltVariant,
            Domain: fixture.Domain,
            TargetVocab: fixture.TargetVocab,
            DotnetVersion: Environment.Version.ToString(),
            ArmSourcePath: armSourcePath.Replace('\\', '/'),
            ArmSourceSha256: Sha256File(armSourcePath),
            SplitterSourcePath: splitterPath.Replace('\\', '/'),
            SplitterSourceSha256: Sha256File(splitterPath),
            FixtureSha256: Sha256(fixtureBytes),
            FixtureBytes: fixtureBytes.Length,
            CorpusSha256: Sha256(corpusBytes),
            CorpusBytes: corpusBytes.Length,
            InitTrainIssuedUtc: initIssued.ToString("O"),
            InitTrainCompletedUtc: initCompleted.ToString("O"),
            ContentTrainIssuedUtc: contentIssued.ToString("O"),
            ContentTrainCompletedUtc: contentCompleted.ToString("O"),
            NativeTrainCalls: 2,
            InitialStateSha256: initialHash,
            InitialVocabSize: initialVocab,
            InitialMerges: initialMerges,
            FinalStateSha256: finalHash,
            FinalVocabSize: finalVocab,
            FinalMerges: finalMerges,
            ControlStateSha256Before: controlHashBefore,
            ControlStateSha256After: controlHashAfter,
            ExamBefore: examBefore,
            ExamAfter: examAfter,
            ControlExamBefore: controlBefore,
            ControlExamAfter: controlAfter,
            TrainTokenCountBefore: trainTokensBefore,
            TrainTokenCountAfter: trainTokensAfter,
            TrainElapsedMs: watch.Elapsed.TotalMilliseconds,
            TrainCpuMs: (cpuAfter - cpuBefore).TotalMilliseconds,
            TrainAllocatedBytes: allocAfter - allocBefore,
            TrainGc0: gc0After - gc0Before,
            TrainGc1: gc1After - gc1Before,
            TrainGc2: gc2After - gc2Before,
            Stage: "completed",
            Error: null,
            TimedOut: false);

        File.WriteAllText(outputPath, JsonSerializer.Serialize(result, jsonOut), utf8NoBom);
        Console.Out.WriteLine($"ARM_{arm}_COMPLETED merges={finalMerges.Count} vocab={finalVocab}");
        return 0;
    }
    catch (Exception ex)
    {
        // A failed stage is preserved with its name; nothing is retried here.
        var failure = new { arm, stage, error = ex.ToString(), timedOut = false };
        File.WriteAllText(outputPath, JsonSerializer.Serialize(failure, jsonOut), utf8NoBom);
        Console.Error.WriteLine($"ARM_{arm}_FAILED stage={stage}: {ex.Message}");
        return 5;
    }
}

// ── Controller ────────────────────────────────────────────────────────────

// Creates the attempt exclusively, runs both arms once, then compares raw files.
int RunPair()
{
    var peer = Path.GetFullPath(Arg("--peer"));
    var fixturePath = Path.GetFullPath(Arg("--fixture"));
    var attempt = Arg("--attempt");
    var hostRoot = Directory.GetParent(fixturePath)!.Parent!.FullName;
    var resultDir = Path.Combine(hostRoot, "r", attempt);

    // The same guard as the wrapper: an existing attempt is never replayed.
    if (Directory.Exists(resultDir))
    {
        Console.Error.WriteLine("ATTEMPT_EXISTS_NO_REPLAY: " + resultDir);
        return 4;
    }

    Directory.CreateDirectory(resultDir);
    var journal = Path.Combine(resultDir, "intent.jsonl");
    // Exclusive creation of the append-only journal reserves this attempt.
    using (new FileStream(journal, FileMode.CreateNew, FileAccess.Write, FileShare.None))
    {
    }

    var ownDll = Assembly.GetEntryAssembly()!.Location;
    Append(journal, new { stage = "intent", utc = DateTime.UtcNow.ToString("O"), attempt, fixture = fixturePath.Replace('\\', '/'), armA = ownDll.Replace('\\', '/'), armB = peer.Replace('\\', '/') });

    var overall = Stopwatch.StartNew();
    var exitA = RunChild("A", ownDll, fixturePath, resultDir, journal);
    var exitB = RunChild("B", peer, fixturePath, resultDir, journal);
    overall.Stop();

    // The controller itself performs no native call; it only reads raw files.
    var rawA = File.ReadAllText(Path.Combine(resultDir, "A.json"));
    var rawB = File.ReadAllText(Path.Combine(resultDir, "B.json"));
    var a = JsonSerializer.Deserialize<ArmResult>(rawA, jsonIn);
    var b = JsonSerializer.Deserialize<ArmResult>(rawB, jsonIn);

    if (exitA != 0 || exitB != 0 || a is null || b is null || a.Stage != "completed" || b.Stage != "completed")
    {
        Append(journal, new { stage = "status", utc = DateTime.UtcNow.ToString("O"), execution_status = "INCOMPLETE", exitA, exitB, note = "raw artifacts preserved; no retry" });
        Console.Error.WriteLine($"ATTEMPT_INCOMPLETE exitA={exitA} exitB={exitB}");
        return 6;
    }

    var comparison = BuildComparison(a, b, attempt, overall.Elapsed.TotalMilliseconds);
    File.WriteAllText(Path.Combine(resultDir, "comparison.json"), JsonSerializer.Serialize(comparison, jsonOut), utf8NoBom);
    Append(journal, new { stage = "status", utc = DateTime.UtcNow.ToString("O"), execution_status = "A-and-B-completed", controller_elapsed_ms = overall.Elapsed.TotalMilliseconds });
    Console.Out.WriteLine("PAIR_COMPLETED");
    return 0;
}

// Runs one arm child with its own timeout and captured streams.
int RunChild(string arm, string dll, string fixturePath, string resultDir, string journal)
{
    var outputPath = Path.Combine(resultDir, $"{arm}.json");
    var info = new ProcessStartInfo("dotnet")
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        WorkingDirectory = resultDir
    };
    info.ArgumentList.Add(dll);
    info.ArgumentList.Add("run-arm");
    info.ArgumentList.Add("--arm");
    info.ArgumentList.Add(arm);
    info.ArgumentList.Add("--fixture");
    info.ArgumentList.Add(fixturePath);
    info.ArgumentList.Add("--output");
    info.ArgumentList.Add(outputPath);

    Append(journal, new { stage = "child-issued", utc = DateTime.UtcNow.ToString("O"), arm, dll = dll.Replace('\\', '/') });

    using var child = Process.Start(info)!;
    var stdout = child.StandardOutput.ReadToEndAsync();
    var stderr = child.StandardError.ReadToEndAsync();
    // Each child gets at most thirty seconds, as the card budget states.
    var finished = child.WaitForExit(30000);
    if (!finished)
    {
        // Only this host's own child tree is stopped; nothing is repeated.
        try { child.Kill(entireProcessTree: true); } catch { }
    }
    child.WaitForExit();
    Task.WaitAll(new Task[] { stdout, stderr }, 5000);

    File.WriteAllText(Path.Combine(resultDir, $"{arm}.stdout.log"), stdout.IsCompletedSuccessfully ? stdout.Result : "", utf8NoBom);
    File.WriteAllText(Path.Combine(resultDir, $"{arm}.stderr.log"), stderr.IsCompletedSuccessfully ? stderr.Result : "", utf8NoBom);

    var code = finished ? child.ExitCode : -1;
    Append(journal, new { stage = "child-completed", utc = DateTime.UtcNow.ToString("O"), arm, exitCode = code, timedOut = !finished });
    return code;
}

// Appends one JSON line to the append-only intent/status journal.
void Append(string path, object row)
{
    File.AppendAllText(path, JsonSerializer.Serialize(row, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n", utf8NoBom);
}

// Builds the arm-to-arm comparison from the two raw files only.
object BuildComparison(ArmResult a, ArmResult b, string attempt, double controllerMs)
{
    // Inputs must be identical for the single factor to explain any difference.
    var sameInputs = a.FixtureSha256 == b.FixtureSha256
                     && a.CorpusSha256 == b.CorpusSha256
                     && a.InitialStateSha256 == b.InitialStateSha256
                     && a.TargetVocab == b.TargetVocab
                     && a.SplitterSourceSha256 == b.SplitterSourceSha256;
    // The control tokenizer must be untouched in both arms.
    var controlUnchanged = a.ControlStateSha256Before == a.ControlStateSha256After
                           && b.ControlStateSha256Before == b.ControlStateSha256After
                           && a.ControlStateSha256Before == a.InitialStateSha256
                           && b.ControlStateSha256Before == b.InitialStateSha256;
    // The learned merge decides whether the factor changed the training objective.
    var mergeA = a.FinalMerges.Count == 1 ? $"{a.FinalMerges[0].A},{a.FinalMerges[0].B}->{a.FinalMerges[0].Result}" : "none";
    var mergeB = b.FinalMerges.Count == 1 ? $"{b.FinalMerges[0].A},{b.FinalMerges[0].B}->{b.FinalMerges[0].Result}" : "none";
    var factorDistinguished = mergeA != mergeB;

    // Per-EXAM token counts before and after each arm's single training step.
    var rows = a.ExamBefore.Select((before, index) => new
    {
        id = before.Id,
        profile = before.Profile,
        text = before.Text,
        before_tokens = before.TokenCount,
        a_after_tokens = a.ExamAfter[index].TokenCount,
        b_after_tokens = b.ExamAfter[index].TokenCount,
        delta_a = a.ExamAfter[index].TokenCount - before.TokenCount,
        delta_b = b.ExamAfter[index].TokenCount - before.TokenCount,
        delta_b_minus_delta_a = (b.ExamAfter[index].TokenCount - before.TokenCount) - (a.ExamAfter[index].TokenCount - before.TokenCount),
        a_roundtrip = a.ExamAfter[index].RoundTrip,
        b_roundtrip = b.ExamAfter[index].RoundTrip,
        control_a_after_tokens = a.ControlExamAfter[index].TokenCount,
        control_b_after_tokens = b.ControlExamAfter[index].TokenCount
    }).ToList();

    // Profile sums keep the lambda gain and the comment cost visible side by side.
    var profiles = rows.GroupBy(r => r.profile).Select(g => new
    {
        profile = g.Key,
        before_tokens = g.Sum(r => r.before_tokens),
        a_after_tokens = g.Sum(r => r.a_after_tokens),
        b_after_tokens = g.Sum(r => r.b_after_tokens),
        delta_b_minus_delta_a = g.Sum(r => r.delta_b_minus_delta_a)
    }).OrderBy(p => p.profile).ToList();

    return new
    {
        experiment = a.Id,
        attempt,
        generated_utc = DateTime.UtcNow.ToString("O"),
        controller_elapsed_ms = controllerMs,
        preconditions = new
        {
            same_inputs = sameInputs,
            control_unchanged = controlUnchanged,
            arm_a_source_sha256 = a.ArmSourceSha256,
            arm_b_source_sha256 = b.ArmSourceSha256,
            splitter_sha256 = a.SplitterSourceSha256,
            fixture_sha256 = a.FixtureSha256,
            corpus_sha256 = a.CorpusSha256,
            initial_state_sha256 = a.InitialStateSha256,
            native_train_calls_total = a.NativeTrainCalls + b.NativeTrainCalls
        },
        verdict = new
        {
            factor_distinguished = factorDistinguished,
            invalid_comparison = !sameInputs || !controlUnchanged,
            learned_merge_a = mergeA,
            learned_merge_b = mergeB,
            final_vocab_a = a.FinalVocabSize,
            final_vocab_b = b.FinalVocabSize,
            final_state_sha256_a = a.FinalStateSha256,
            final_state_sha256_b = b.FinalStateSha256,
            all_roundtrips_ok = a.ExamAfter.All(e => e.RoundTrip) && b.ExamAfter.All(e => e.RoundTrip)
                                && a.ExamBefore.All(e => e.RoundTrip) && b.ExamBefore.All(e => e.RoundTrip)
        },
        exam = rows,
        profiles,
        panel = new
        {
            before_tokens = rows.Sum(r => r.before_tokens),
            a_after_tokens = rows.Sum(r => r.a_after_tokens),
            b_after_tokens = rows.Sum(r => r.b_after_tokens),
            delta_b_minus_delta_a = rows.Sum(r => r.delta_b_minus_delta_a)
        },
        train_corpus = new
        {
            before_tokens_a = a.TrainTokenCountBefore,
            after_tokens_a = a.TrainTokenCountAfter,
            before_tokens_b = b.TrainTokenCountBefore,
            after_tokens_b = b.TrainTokenCountAfter,
            delta_a = a.TrainTokenCountAfter - a.TrainTokenCountBefore,
            delta_b = b.TrainTokenCountAfter - b.TrainTokenCountBefore
        },
        train_cost = new
        {
            elapsed_ms_a = a.TrainElapsedMs,
            elapsed_ms_b = b.TrainElapsedMs,
            elapsed_ms_b_minus_a = b.TrainElapsedMs - a.TrainElapsedMs,
            cpu_ms_a = a.TrainCpuMs,
            cpu_ms_b = b.TrainCpuMs,
            cpu_ms_b_minus_a = b.TrainCpuMs - a.TrainCpuMs,
            allocated_bytes_a = a.TrainAllocatedBytes,
            allocated_bytes_b = b.TrainAllocatedBytes,
            allocated_bytes_b_minus_a = b.TrainAllocatedBytes - a.TrainAllocatedBytes,
            gc0_a = a.TrainGc0,
            gc0_b = b.TrainGc0,
            gc1_a = a.TrainGc1,
            gc1_b = b.TrainGc1,
            gc2_a = a.TrainGc2,
            gc2_b = b.TrainGc2
        }
    };
}

// ── Shared helpers ────────────────────────────────────────────────────────

// Encodes and decodes one EXAM string and records exact ordinal round-trip.
static ExamReadout Readout(BpeTokenizer tokenizer, ExamItem item)
{
    var ids = tokenizer.Encode(item.Text);
    var decoded = tokenizer.Decode(ids);
    return new ExamReadout(item.Id, item.Profile, item.Text, ids.ToArray(), ids.Count, decoded,
        string.Equals(decoded, item.Text, StringComparison.Ordinal));
}

// Returns the canonical save payload as text without writing a file.
static string CanonicalState(BpeTokenizer tokenizer)
{
    using var stream = new MemoryStream();
    tokenizer.Save(stream);
    return Encoding.UTF8.GetString(stream.ToArray());
}

// Reads the private learned merge table so the actual decision is visible.
static List<MergeRow> ReadMerges(BpeTokenizer tokenizer)
{
    var field = typeof(BpeTokenizer).GetField("_merges", BindingFlags.NonPublic | BindingFlags.Instance)
                ?? throw new InvalidOperationException("MERGES_FIELD_NOT_FOUND");
    var table = (Dictionary<(int, int), int>)field.GetValue(tokenizer)!;
    return table.Select(entry => new MergeRow(entry.Key.Item1, entry.Key.Item2, entry.Value)).ToList();
}

// Hashes a file's exact bytes for source identity.
static string Sha256File(string path) => Sha256(File.ReadAllBytes(path));

// Hashes an exact byte sequence.
static string Sha256(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

// ── Data shapes ───────────────────────────────────────────────────────────

// The literal fixture from the card.
record Fixture(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("domain")] string Domain,
    [property: JsonPropertyName("target_vocab")] int TargetVocab,
    [property: JsonPropertyName("train_lines")] List<string> TrainLines,
    [property: JsonPropertyName("exam")] List<ExamItem> Exam);

// One EXAM string with its profile label.
record ExamItem(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("profile")] string Profile,
    [property: JsonPropertyName("text")] string Text);

// One actual encode/decode observation.
record ExamReadout(string Id, string Profile, string Text, int[] Ids, int TokenCount, string Decoded, bool RoundTrip);

// One learned merge entry.
record MergeRow(int A, int B, int Result);

// The complete raw result of one arm.
record ArmResult(
    string Id,
    string Arm,
    string BuiltVariant,
    string Domain,
    int TargetVocab,
    string DotnetVersion,
    string ArmSourcePath,
    string ArmSourceSha256,
    string SplitterSourcePath,
    string SplitterSourceSha256,
    string FixtureSha256,
    int FixtureBytes,
    string CorpusSha256,
    int CorpusBytes,
    string InitTrainIssuedUtc,
    string InitTrainCompletedUtc,
    string ContentTrainIssuedUtc,
    string ContentTrainCompletedUtc,
    int NativeTrainCalls,
    string InitialStateSha256,
    int InitialVocabSize,
    List<MergeRow> InitialMerges,
    string FinalStateSha256,
    int FinalVocabSize,
    List<MergeRow> FinalMerges,
    string ControlStateSha256Before,
    string ControlStateSha256After,
    List<ExamReadout> ExamBefore,
    List<ExamReadout> ExamAfter,
    List<ExamReadout> ControlExamBefore,
    List<ExamReadout> ControlExamAfter,
    int TrainTokenCountBefore,
    int TrainTokenCountAfter,
    double TrainElapsedMs,
    double TrainCpuMs,
    long TrainAllocatedBytes,
    int TrainGc0,
    int TrainGc1,
    int TrainGc2,
    string Stage,
    string? Error,
    bool TimedOut);
