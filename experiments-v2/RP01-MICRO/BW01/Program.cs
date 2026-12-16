// The host of experiment BPE-WEIGHTED-CHUNKS-01.
//
// The card checks the cost of repetitions in training a vocabulary of byte merges.
// The original code makes a separate list of tokens for EACH occurrence of an identical
// piece of text and at each iteration counts the pairs anew over all the instances.
// Arm B stores one list per unique string of a piece plus its multiplicity
// and multiplies the contribution to the count of pairs by this multiplicity. The frequencies, the order and the choice
// of a merge must stay the former ones: the repetitions must not be simply thrown out.
//
// There is no neural model, no add-ons and no checkpoints here: a real
// vocabulary of merges is trained, and the encoding reads it too.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Tokenizer;

internal static class Program
{
    private const string ExperimentId = "BPE-WEIGHTED-CHUNKS-01";
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BW01";
    private const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BW01/results/attempt-0001";
    private const string FixturePath = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BW01/in/fixture.json";
    private const string CoreCommit = "ab583032562d6656de9dd5ca6fa0a325fd4b1f30";

    public const string CompiledVariant =
#if BW01_VARIANT_B
        "B";
#else
        "A";
#endif

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        if (args.Length == 7 && args[0] == "run-pair" && args[1] == "--peer" && args[3] == "--fixture" && args[5] == "--attempt")
            return RunPair(args[2], args[4], args[6]);
        if (args.Length == 9 && args[0] == "run-arm" && args[1] == "--arm" && args[3] == "--domain" &&
            args[5] == "--fixture" && args[7] == "--output")
            return RunArm(args[2], args[4], args[6], args[8]);
        if (args.Length == 1 && args[0] == "compare-only")
            return CompareOnly();

        Console.Error.WriteLine("BW01_USAGE: run-pair --peer <dll> --fixture <path> --attempt 0001 | " +
                                "run-arm --arm A|B --domain code-doc|en-ru --fixture <path> --output <json>");
        return 2;
    }

    // ── the controller: it trains nothing, launches four processes once each ────────────────────

    private static int RunPair(string peer, string fixture, string attempt)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            if (CompiledVariant != "A") throw new InvalidOperationException("BW01_RUN_PAIR_REQUIRES_VARIANT_A");
            if (attempt != "0001") throw new ArgumentException("BW01_ATTEMPT_NOT_ASSIGNED: expected 0001");
            if (Normalize(fixture) != FixturePath) throw new ArgumentException($"BW01_FIXTURE_NOT_ASSIGNED: expected {FixturePath}");
            if (!File.Exists(peer)) throw new FileNotFoundException("BW01_PEER_MISSING", peer);
            if (Directory.Exists(ResultRoot)) throw new IOException("ATTEMPT_EXISTS_NO_REPLAY");

            Directory.CreateDirectory(ResultRoot);
            var fixtureBytes = File.ReadAllBytes(FixturePath);
            var document = JsonDocument.Parse(fixtureBytes);
            var domains = document.RootElement.GetProperty("domains").EnumerateArray()
                .Select(domain => domain.GetProperty("id").GetString()!).ToArray();

            WriteNew($"{ResultRoot}/intent.json", new
            {
                experimentId = ExperimentId,
                attempt,
                coreCommit = CoreCommit,
                factor = "one representative list per identical regex chunk with its multiplicity, instead of one list per occurrence",
                fixture = new { path = FixturePath, sha256 = Sha(fixtureBytes) },
                initialVocab = document.RootElement.GetProperty("initial_vocab").GetInt32(),
                targetVocab = document.RootElement.GetProperty("target_vocab").GetInt32(),
                order = new[] { "A/code-doc", "B/code-doc", "A/en-ru", "B/en-ru" },
                budget = new { meaningfulTrains = 4, byteVocabularyInits = 4, examReadouts = 32, generate = 0 },
                noRetry = true,
                owner = new { pid = process.Id, startedUtc = DateTimeOffset.UtcNow }
            });

            var selfDll = Path.Combine(AppContext.BaseDirectory, "BpeWeightedRunner.dll").Replace('\\', '/');
            var records = new List<object>();
            foreach (var domain in domains)
            {
                foreach (var (arm, dll) in new[] { ("A", selfDll), ("B", peer.Replace('\\', '/')) })
                {
                    var output = $"{ResultRoot}/{arm}-{domain}.json";
                    Beat($"контроллер: плечо {arm}, профиль {domain}");
                    var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                    info.ArgumentList.Add(dll);
                    info.ArgumentList.Add("run-arm");
                    info.ArgumentList.Add("--arm");
                    info.ArgumentList.Add(arm);
                    info.ArgumentList.Add("--domain");
                    info.ArgumentList.Add(domain);
                    info.ArgumentList.Add("--fixture");
                    info.ArgumentList.Add(FixturePath);
                    info.ArgumentList.Add("--output");
                    info.ArgumentList.Add(output);
                    using var child = Process.Start(info) ?? throw new InvalidOperationException("BW01_CHILD_NOT_STARTED");
                    var stdout = child.StandardOutput.ReadToEnd();
                    var stderr = child.StandardError.ReadToEnd();
                    child.WaitForExit();
                    File.WriteAllText($"{ResultRoot}/{arm}-{domain}.stdout", stdout);
                    File.WriteAllText($"{ResultRoot}/{arm}-{domain}.stderr", stderr);
                    records.Add(new { arm, domain, exitCode = child.ExitCode, output });
                    if (child.ExitCode != 0)
                    {
                        WriteNew($"{ResultRoot}/status.json", new { stage = "ARM", status = "FAILED", records, noRetry = true });
                        Console.Error.WriteLine($"RUN_PAIR_STOPPED arm={arm} domain={domain} exit={child.ExitCode}");
                        return child.ExitCode;
                    }
                }
            }

            WriteComparison(records);
            Console.WriteLine($"RUN_PAIR_DONE arms={records.Count}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"RUN_PAIR_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    // ── one training of the vocabulary: before, one Train, after ────────────────────────────────

    private static int RunArm(string arm, string domain, string fixture, string output)
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;
            if (arm != CompiledVariant)
                throw new InvalidOperationException($"BW01_VARIANT_MISMATCH: binary is {CompiledVariant}, arm {arm} requested");
            if (Normalize(fixture) != FixturePath) throw new ArgumentException("BW01_FIXTURE_NOT_ASSIGNED");
            if (File.Exists(output)) throw new IOException("ATTEMPT_EXISTS_NO_REPLAY: arm record already exists");

            // The parsing of the data goes before the measurement.
            var fixtureBytes = File.ReadAllBytes(fixture);
            using var document = JsonDocument.Parse(fixtureBytes);
            var root = document.RootElement;
            var repeat = root.GetProperty("corpus_recipe").GetProperty("repeat_block").GetInt32();
            var initialVocab = root.GetProperty("initial_vocab").GetInt32();
            var targetVocab = root.GetProperty("target_vocab").GetInt32();
            var selected = root.GetProperty("domains").EnumerateArray()
                .First(item => item.GetProperty("id").GetString() == domain);
            var train = selected.GetProperty("train").EnumerateArray().Select(item => item.GetString()!).ToArray();
            var exam = selected.GetProperty("exam").EnumerateArray().Select(item => item.GetString()!).ToArray();

            // The corpus: a block of five lines is repeated eight times, with a line break between the lines,
            // there is no final line break.
            var lines = new List<string>(train.Length * repeat);
            for (var block = 0; block < repeat; block++) lines.AddRange(train);
            var corpus = string.Join("\n", lines);
            var corpusBytes = new UTF8Encoding(false).GetBytes(corpus);

            var tokenizer = new BpeTokenizer();
            tokenizer.Train(string.Empty, initialVocab);
            var before = Readout(tokenizer, exam);

            BpeTokenizer.ExperimentResetCounters();
            var gcBefore = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var cpuBefore = process.TotalProcessorTime;
            var watch = Stopwatch.StartNew();
            tokenizer.Train(corpus, targetVocab);
            watch.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
            process.Refresh();
            var cpuMs = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;
            var gcAfter = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            var work = new
            {
                inputChunks = BpeTokenizer.ExperimentInputChunks,
                distinctChunks = BpeTokenizer.ExperimentDistinctChunks,
                occurrenceSum = BpeTokenizer.ExperimentOccurrenceSum,
                pairPositions = BpeTokenizer.ExperimentPairPositions,
                mergeChunkCalls = BpeTokenizer.ExperimentMergeChunkCalls
            };

            var after = Readout(tokenizer, exam);

            process.Refresh();
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            WriteNew(output, new
            {
                experimentId = ExperimentId,
                arm,
                domain,
                compiledVariant = CompiledVariant,
                coreCommit = CoreCommit,
                factor = arm == "A"
                    ? "one token list per chunk occurrence (original training path)"
                    : "one representative list per identical chunk string plus its multiplicity",
                corpus = new
                {
                    sha256 = Sha(corpusBytes),
                    bytes = corpusBytes.Length,
                    lines = lines.Count,
                    repeatBlock = repeat,
                    trainRows = train.Length,
                    terminalLineFeed = false
                },
                before,
                after,
                learnedMergeTransition = after.VocabSize - before.VocabSize,
                work,
                costs = new
                {
                    allocatedBytes = allocated,
                    wallMs = watch.Elapsed.TotalMilliseconds,
                    cpuMs,
                    gcCollections = new { gen0 = gcAfter[0] - gcBefore[0], gen1 = gcAfter[1] - gcBefore[1], gen2 = gcAfter[2] - gcBefore[2] },
                    peakWorkingSetBytes = process.PeakWorkingSet64,
                    scope = "measured strictly around the single Train call; fixture parsing and readouts are outside"
                },
                budgetActual = new { meaningfulTrains = 1, byteVocabularyInits = 1, examReadouts = before.Exam.Length + after.Exam.Length },
                startedUtc, completedUtc = DateTimeOffset.UtcNow,
                limitation = "Tokenizer round-trip and token counts only; downstream search quality and translation accuracy are not measured."
            });

            Console.WriteLine($"ARM_{arm}_{domain}_DONE vocab={after.VocabSize} merges={after.VocabSize - 256} " +
                              $"allocated={allocated} wallMs={watch.Elapsed.TotalMilliseconds:F1}");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"ARM_{arm}_{domain}_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    // The comparison reads the already written receipts and makes no new trainings and encodings.
    private static int CompareOnly()
    {
        try
        {
            if (!File.Exists($"{ResultRoot}/intent.json"))
                throw new InvalidOperationException("BW01_INTENT_MISSING");
            WriteComparison(null);
            Console.WriteLine("COMPARE_ONLY_DONE");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"COMPARE_ONLY_FAILED {error.GetType().Name}: {error.Message}");
            return 5;
        }
    }

    private static void WriteComparison(object? records)
    {
        using var intent = JsonDocument.Parse(File.ReadAllText($"{ResultRoot}/intent.json"));
        var domains = intent.RootElement.GetProperty("order").EnumerateArray()
            .Select(item => item.GetString()!.Split('/')[1]).Distinct(StringComparer.Ordinal).ToArray();

        var comparison = domains.Select(domain =>
        {
            using var aDocument = JsonDocument.Parse(File.ReadAllText($"{ResultRoot}/A-{domain}.json"));
            using var bDocument = JsonDocument.Parse(File.ReadAllText($"{ResultRoot}/B-{domain}.json"));
            var a = aDocument.RootElement;
            var b = bDocument.RootElement;
            var aAfter = a.GetProperty("after");
            var bAfter = b.GetProperty("after");
            var aExam = aAfter.GetProperty("Exam").EnumerateArray().ToArray();
            var bExam = bAfter.GetProperty("Exam").EnumerateArray().ToArray();
            var identicalExam = aExam.Length == bExam.Length && aExam
                .Zip(bExam, (left, right) =>
                    left.GetProperty("TokenCount").GetInt32() == right.GetProperty("TokenCount").GetInt32() &&
                    left.GetProperty("Decoded").GetString() == right.GetProperty("Decoded").GetString() &&
                    left.GetProperty("Ids").EnumerateArray().Select(value => value.GetInt32())
                        .SequenceEqual(right.GetProperty("Ids").EnumerateArray().Select(value => value.GetInt32())))
                .All(equal => equal);

            return (object)new
            {
                domain,
                learnedStateEqual = aAfter.GetProperty("StateSha256").GetString() == bAfter.GetProperty("StateSha256").GetString(),
                examOutputIdentical = identicalExam,
                vocabularyA = aAfter.GetProperty("VocabSize").GetInt32(),
                vocabularyB = bAfter.GetProperty("VocabSize").GetInt32(),
                learnedMergesA = aAfter.GetProperty("LearnedMerges").GetInt32(),
                learnedMergesB = bAfter.GetProperty("LearnedMerges").GetInt32(),
                allocatedA = a.GetProperty("costs").GetProperty("allocatedBytes").GetInt64(),
                allocatedB = b.GetProperty("costs").GetProperty("allocatedBytes").GetInt64(),
                allocatedDelta = b.GetProperty("costs").GetProperty("allocatedBytes").GetInt64() -
                                 a.GetProperty("costs").GetProperty("allocatedBytes").GetInt64(),
                wallMsA = a.GetProperty("costs").GetProperty("wallMs").GetDouble(),
                wallMsB = b.GetProperty("costs").GetProperty("wallMs").GetDouble(),
                cpuMsA = a.GetProperty("costs").GetProperty("cpuMs").GetDouble(),
                cpuMsB = b.GetProperty("costs").GetProperty("cpuMs").GetDouble(),
                inputChunksA = a.GetProperty("work").GetProperty("inputChunks").GetInt64(),
                distinctChunksA = a.GetProperty("work").GetProperty("distinctChunks").GetInt64(),
                pairPositionsA = a.GetProperty("work").GetProperty("pairPositions").GetInt64(),
                pairPositionsB = b.GetProperty("work").GetProperty("pairPositions").GetInt64(),
                mergeChunkCallsA = a.GetProperty("work").GetProperty("mergeChunkCalls").GetInt64(),
                mergeChunkCallsB = b.GetProperty("work").GetProperty("mergeChunkCalls").GetInt64()
            };
        }).ToArray();

        WriteNew($"{ResultRoot}/comparison.json", new { experimentId = ExperimentId, attempt = "0001", domains = comparison });
        WriteNew($"{ResultRoot}/status.json", new { stage = "COMPLETED", status = "OK", records, noRetry = true });
    }

    // ── reading the state and the exam rows ──────────────────────────────────────────────────────

    private sealed record ExamRow(string Text, int[] Ids, int TokenCount, string Decoded, bool RoundTrip);

    private sealed record State(int VocabSize, int LearnedMerges, string StateSha256, ExamRow[] Exam);

    private static State Readout(BpeTokenizer tokenizer, string[] exam)
    {
        var rows = exam.Select(text =>
        {
            var ids = tokenizer.Encode(text);
            var decoded = tokenizer.Decode(ids);
            return new ExamRow(text, ids.ToArray(), ids.Count, decoded, string.Equals(decoded, text, StringComparison.Ordinal));
        }).ToArray();
        return new State(tokenizer.VocabSize, tokenizer.VocabSize - 256, tokenizer.ComputeStateSha256(), rows);
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string Normalize(string path) => Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static void Beat(string message) => Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss}] {message}");
}
