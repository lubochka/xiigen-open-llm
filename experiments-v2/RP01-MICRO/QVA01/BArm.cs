// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace Qva01;

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Qva01.B;

// The arm of the experiment "the apostrophe in the parsing": it performs the whole assigned order of one arm.
// The order is strictly this: the claim of the arm, the check of the sources and the input data, a fresh unit,
// the assembly of the training batch by the native builder, the checks before training, eight checks "before",
// exactly two real training calls, eight checks "after", writing the raw files, the count.
internal static class BArm
{
    // The name of the arm compiled into exactly this file; the caller compares it with the request.
    internal const string ArmName = "B";

    // The root of the experiment: the copies of the sources and the immutable input data are counted from it.
    private const string HostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/QVA01";

    // The encoding of all written files: UTF-8 without a byte order mark.
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    // The settings of writing JSON: Cyrillic stays readable, indentation is on.
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of reading the training outputs of the native unit in the checks before training.
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // Eight check rows of the experiment: the number, the source phrase and a ready translation candidate.
    // The candidates are not generated anew: this is the standard input of the unit being checked.
    private static readonly (string Id, string Source, string Candidate)[] ExamRows =
    {
        ("Q1", "Нежно положи книгу брата", "Gently put down your brother's book."),
        ("Q2", "Нежно положи книгу брата", "Gently put down your brother book."),
        ("Q3", "Нежно подними книгу брата", "Gently pick up your brother's book."),
        ("Q4", "Нежно подними книгу брата", "Gently pick up your brother book."),
        ("Q5", "Горестно повтори привет", "Repeat hello sadly."),
        ("Q6", "Горестно повтори привет", "Repeat sadly."),
        ("Q7", "Нежно положи книгу брата", "Gently put down the book of your brother."),
        ("Q8", "Нежно положи книгу брата", "Gently put down your brother’s book.")
    };

    // The expected source feature for every check row: the first adverb of the source phrase.
    private static readonly (string Id, string Marker)[] ExpectedExamMarkers =
    {
        ("Q1", "нежно"), ("Q2", "нежно"), ("Q3", "нежно"), ("Q4", "нежно"),
        ("Q5", "горестно"), ("Q6", "горестно"), ("Q7", "нежно"), ("Q8", "нежно")
    };

    // Six row numbers that the native batch builder must create, in this order.
    private static readonly string[] ExpectedGeneratedIds =
    {
        "qva01-possessive:semantic", "qva01-possessive:executor", "qva01-possessive:verifier",
        "qva01-control:semantic", "qva01-control:executor", "qva01-control:verifier"
    };

    // Two row numbers that are permitted to be trained, in the order first-second training pair.
    private static readonly string[] ExpectedSelectedIds =
    {
        "qva01-possessive:verifier", "qva01-control:verifier"
    };

    // Two texts of remarks that the native builder must give for these two rows.
    private static readonly string[] ExpectedIssues =
    {
        "expected 'brother's' for translated quality marker",
        "expected 'hello' for translated quality marker"
    };

    // Two training terms, the preservation of which is the measured exactness of the memory.
    private static readonly string[] ExpectedRequiredTerms = { "brother's", "hello" };

    // Two expected source features of the training rows, in the same order.
    private static readonly string[] ExpectedTrainMarkers = { "нежно", "горестно" };

    // Run performs one arm as a whole and returns the exit code of the process.
    internal static int Run(string outputDir)
    {
        // The start time of the arm is needed both for the claim and for the cost report.
        var startedUtc = DateTime.UtcNow;
        var process = Process.GetCurrentProcess();
        // The directory of the arm is created before the claim, the claim itself is created in the mode "only if absent".
        Directory.CreateDirectory(outputDir);
        var claimPath = Path.Combine(outputDir, "training.claim");
        using (var claimStream = new FileStream(claimPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var claimWriter = new StreamWriter(claimStream, Utf8NoBom))
        {
            // The claim fixes the owner of the arm: the name, the process and the start time.
            claimWriter.Write(JsonSerializer.Serialize(new
            {
                experiment = "VT-APOSTROPHE-01",
                arm = ArmName,
                pid = process.Id,
                processStartUtc = process.StartTime.ToUniversalTime().ToString("o"),
                claimedUtc = startedUtc.ToString("o")
            }, WriteOptions));
        }

        // The list of violations: any check not passed stops the arm before training.
        var failures = new List<string>();

        // The paths of the immutable input data and of the copies of the sources of exactly this arm.
        var armSourceDir = $"{HostRoot}/src/{ArmName}";
        var manifestPath = $"{HostRoot}/src/source-manifest.json";
        var trainPath = $"{HostRoot}/src/train.jsonl";
        var goldPath = $"{HostRoot}/src/gold.json";

        // The passport of the sources is read first: the bytes of all files of the arm are compared by it.
        var sourceChecks = new List<object>();
        using (var manifestDoc = JsonDocument.Parse(File.ReadAllBytes(manifestPath)))
        {
            var armSources = manifestDoc.RootElement.GetProperty("arm_sources").GetProperty(ArmName);
            foreach (var entry in armSources.EnumerateObject())
            {
                // For every file of the arm the actual fingerprint of the content is computed.
                var filePath = Path.Combine(armSourceDir, entry.Name);
                var expected = entry.Value.GetString() ?? string.Empty;
                var actual = File.Exists(filePath) ? Sha256OfFile(filePath) : "MISSING";
                sourceChecks.Add(new { file = entry.Name, expected, actual, match = expected == actual });
                if (expected != actual)
                    failures.Add($"SOURCE_MISMATCH {entry.Name} expected={expected} actual={actual}");
            }

            // The immutable input data are compared as raw bytes, without parsing the labels.
            var fixtures = manifestDoc.RootElement.GetProperty("fixtures");
            var expectedTrainSha = fixtures.GetProperty("train.jsonl").GetString() ?? string.Empty;
            var expectedGoldSha = fixtures.GetProperty("gold.json").GetString() ?? string.Empty;
            var actualTrainSha = Sha256OfFile(trainPath);
            var actualGoldSha = Sha256OfFile(goldPath);
            sourceChecks.Add(new { file = "train.jsonl", expected = expectedTrainSha, actual = actualTrainSha, match = expectedTrainSha == actualTrainSha });
            sourceChecks.Add(new { file = "gold.json", expected = expectedGoldSha, actual = actualGoldSha, match = expectedGoldSha == actualGoldSha });
            if (expectedTrainSha != actualTrainSha)
                failures.Add($"FIXTURE_MISMATCH train.jsonl expected={expectedTrainSha} actual={actualTrainSha}");
            if (expectedGoldSha != actualGoldSha)
                failures.Add($"FIXTURE_MISMATCH gold.json expected={expectedGoldSha} actual={actualGoldSha}");
        }

        // If the sources or the input data did not match, the training does not begin.
        if (failures.Count > 0)
            return WriteGuardFailure(outputDir, failures, sourceChecks, null);

        // The training file is read as bytes and parsed by the native row parser.
        var trainBytes = File.ReadAllBytes(trainPath);
        var trainText = new UTF8Encoding(false).GetString(trainBytes);
        var pairs = TranslationStructuredBatchBuilder.ParseJsonl(trainText);
        if (pairs.Count != 2)
            failures.Add($"TRAIN_PAIR_COUNT expected=2 actual={pairs.Count}");

        // The batch is built by the native builder in the structural mode of features.
        var batch = TranslationStructuredBatchBuilder.BuildGeneralBatch(
            "qva01-train", pairs, heldOut: false, signatureMode: TranslationSignatureMode.Structural);

        // The native builder must create exactly six rows with the expected numbers.
        var generatedIds = batch.Examples.Select(example => example.ExampleId).ToArray();
        if (!generatedIds.SequenceEqual(ExpectedGeneratedIds))
            failures.Add($"GENERATED_IDS actual=[{string.Join(", ", generatedIds)}]");

        // Only the rows of the quality check unit are permitted to be trained, in the order first-second.
        var selected = batch.Examples
            .Where(example => example.UnitId == TranslationUnitIds.QualityVerifier)
            .ToArray();
        var selectedIds = selected.Select(example => example.ExampleId).ToArray();
        if (!selectedIds.SequenceEqual(ExpectedSelectedIds))
            failures.Add($"SELECTED_IDS actual=[{string.Join(", ", selectedIds)}]");

        // Both training rows must be training ones and not held-out ones.
        if (selected.Any(example => example.HeldOut))
            failures.Add("SELECTED_HELD_OUT one of the two training rows is marked held out");

        // The preferred output of both rows must be a negative verdict with one remark.
        var selectedOutputs = new List<VerifierOutput?>();
        for (var index = 0; index < selected.Length; index++)
        {
            var chosen = JsonSerializer.Deserialize<VerifierOutput>(selected[index].ChosenOutputJson, ReadOptions);
            selectedOutputs.Add(chosen);
            if (chosen is null)
            {
                failures.Add($"SELECTED_CHOSEN_UNREADABLE index={index}");
                continue;
            }

            if (chosen.Pass)
                failures.Add($"SELECTED_CHOSEN_PASS index={index} expected Pass=false");
            var issues = chosen.Issues ?? Array.Empty<string>();
            if (issues.Count != 1 || index >= ExpectedIssues.Length || issues[0] != ExpectedIssues[index])
                failures.Add($"SELECTED_ISSUE index={index} actual=[{string.Join(" | ", issues)}]");
        }

        // The source feature of the training rows is taken from the first adverb of the source phrase.
        var tokenizer = new TranslationSemanticTokenizer();
        var trainMarkers = new List<string>();
        for (var index = 0; index < pairs.Count; index++)
        {
            var sequence = tokenizer.Tokenize(pairs[index].ASide, "ru");
            var marker = FirstAdverb(sequence);
            trainMarkers.Add(marker);
            if (index < ExpectedTrainMarkers.Length && marker != ExpectedTrainMarkers[index])
                failures.Add($"TRAIN_MARKER index={index} expected={ExpectedTrainMarkers[index]} actual={marker}");
        }

        // The two training features must differ, otherwise two requirements would mix into one set.
        if (trainMarkers.Distinct(StringComparer.Ordinal).Count() != trainMarkers.Count)
            failures.Add($"TRAIN_MARKERS_NOT_DISTINCT [{string.Join(", ", trainMarkers)}]");

        // Every check row is marked up once, and this same markup is used before and after.
        var examTokens = new List<(string Id, SemanticTokenSequence Sequence, string Marker)>();
        foreach (var row in ExamRows)
        {
            var sequence = tokenizer.Tokenize(row.Source, "ru");
            examTokens.Add((row.Id, sequence, FirstAdverb(sequence)));
        }

        // The source feature of the check rows must match the one assigned by the card.
        foreach (var expected in ExpectedExamMarkers)
        {
            var actual = examTokens.First(token => token.Id == expected.Id).Marker;
            if (actual != expected.Marker)
                failures.Add($"EXAM_MARKER {expected.Id} expected={expected.Marker} actual={actual}");
        }

        // A fresh quality check unit: its own for every arm, without loading a foreign state.
        var unit = new QualityVerifierUnit();
        var initialState = unit.ExportCheckpoint();

        // Before training all three sets of rules must be empty.
        if (initialState.ConceptRules.Count != 0 ||
            initialState.RequiredTermsBySignature.Count != 0 ||
            initialState.RequiredTermsBySourceMarker.Count != 0)
            failures.Add("INITIAL_STATE_NOT_EMPTY fresh unit already carries rules");

        // Any violation before training stops the arm: the training does not begin.
        if (failures.Count > 0)
            return WriteGuardFailure(outputDir, failures, sourceChecks, new
            {
                generatedIds,
                selectedIds,
                trainMarkers,
                examMarkers = examTokens.Select(token => new { token.Id, token.Marker })
            });

        // The raw evidence of the conversion: all six rows and the two chosen for training.
        WriteJson(outputDir, "generated-rows.json", new
        {
            arm = ArmName,
            batchId = batch.BatchId,
            domainTag = batch.DomainTag,
            sourceIds = batch.SourceIds,
            rows = batch.Examples.Select(example => new
            {
                example.ExampleId,
                example.UnitId,
                example.FlowId,
                example.RejectedType,
                example.SemanticSignature,
                example.SourceId,
                example.HeldOut,
                example.InputJson,
                example.ChosenOutputJson,
                example.RejectedOutputJson
            })
        });
        WriteJson(outputDir, "train-selected.json", new
        {
            arm = ArmName,
            order = selectedIds,
            rows = selected.Select((example, index) => new
            {
                position = index + 1,
                example.ExampleId,
                example.UnitId,
                example.SemanticSignature,
                example.HeldOut,
                example.InputJson,
                example.ChosenOutputJson,
                issue = selectedOutputs[index]?.Issues is { Count: > 0 } list ? list[0] : null,
                sourceMarker = index < trainMarkers.Count ? trainMarkers[index] : null
            })
        });

        // The immutable input of the check is saved together with a fingerprint so as to compare the arms with each other.
        var examInputsText = string.Join("\n", ExamRows.Select(row => $"{row.Id}\t{row.Source}\t{row.Candidate}"));
        WriteJson(outputDir, "exam-inputs.json", new
        {
            arm = ArmName,
            rowCount = ExamRows.Length,
            sha256 = Sha256OfText(examInputsText),
            rows = ExamRows.Select(row => new { row.Id, row.Source, row.Candidate })
        });
        WriteJson(outputDir, "exam-tokens.json", new
        {
            arm = ArmName,
            rows = examTokens.Select(token => new
            {
                token.Id,
                pattern = token.Sequence.Pattern.ToString(),
                signature = token.Sequence.Signature,
                prefixSignature = token.Sequence.PrefixSignature,
                structureSignature = token.Sequence.StructureSignature,
                ruleTags = token.Sequence.RuleTags,
                sourceMarker = token.Marker,
                tokens = token.Sequence.Tokens.Select(item => new
                {
                    item.Word,
                    item.Lemma,
                    pos = item.Pos.ToString(),
                    item.Role,
                    concept = item.Concept.ToString()
                })
            })
        });

        // Eight checks "before": the same unit, the same markup, the same set of candidates.
        var beforeOutputs = RunExam(unit, examTokens);
        WriteJson(outputDir, "before-outputs.json", new { arm = ArmName, stage = "before", rows = beforeOutputs });
        var beforeState = unit.ExportCheckpoint();
        WriteJson(outputDir, "before-state.json", new { arm = ArmName, stage = "before", state = beforeState });

        // The boundary of the cost measurement covers only the two real training calls.
        var gen0Before = GC.CollectionCount(0);
        var gen1Before = GC.CollectionCount(1);
        var gen2Before = GC.CollectionCount(2);
        var cpuBefore = process.TotalProcessorTime;
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var watch = Stopwatch.StartNew();

        // The counters of entry, success and refusal are kept separately: a success is counted after the call returns.
        var trainEntered = 0;
        var trainCompleted = 0;
        var trainFailed = 0;
        string? trainError = null;
        foreach (var example in selected)
        {
            trainEntered++;
            try
            {
                unit.TrainOnExample(example);
                trainCompleted++;
            }
            catch (Exception error)
            {
                trainFailed++;
                trainError = error.ToString();
                break;
            }
        }

        watch.Stop();
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        var cpuAfter = process.TotalProcessorTime;
        var gen0After = GC.CollectionCount(0);
        var gen1After = GC.CollectionCount(1);
        var gen2After = GC.CollectionCount(2);

        // Eight checks "after" on the same saved markup.
        var afterOutputs = RunExam(unit, examTokens);
        WriteJson(outputDir, "after-outputs.json", new { arm = ArmName, stage = "after", rows = afterOutputs });
        var afterState = unit.ExportCheckpoint();
        WriteJson(outputDir, "after-state.json", new { arm = ArmName, stage = "after", state = afterState });

        // The size of the state is measured by its serialized form, separately from the memory of the process.
        var afterStateBytes = Utf8NoBom.GetByteCount(JsonSerializer.Serialize(afterState, WriteOptions));
        process.Refresh();
        WriteJson(outputDir, "train-cost.json", new
        {
            arm = ArmName,
            trainEntered,
            trainCompleted,
            trainFailed,
            trainError,
            trainWallMs = watch.Elapsed.TotalMilliseconds,
            trainCpuMs = (cpuAfter - cpuBefore).TotalMilliseconds,
            trainAllocatedBytes = allocatedAfter - allocatedBefore,
            gcCollections = new
            {
                gen0 = gen0After - gen0Before,
                gen1 = gen1After - gen1Before,
                gen2 = gen2After - gen2Before
            },
            afterStateBytes,
            peakWorkingSetBytes = process.PeakWorkingSet64,
            armStartedUtc = startedUtc.ToString("o"),
            armFinishedUtc = DateTime.UtcNow.ToString("o")
        });

        // The labels of the right answer are read only now, after both sets of answers are written.
        var gold = ReadGold(goldPath);
        var score = new
        {
            arm = ArmName,
            termFidelity = new
            {
                denominator = ExpectedRequiredTerms.Length,
                before = CountPreservedTerms(beforeState),
                after = CountPreservedTerms(afterState)
            },
            falseAccept = new
            {
                denominator = 3,
                before = CountFalseAccept(beforeOutputs, gold),
                after = CountFalseAccept(afterOutputs, gold)
            },
            falseReject = new
            {
                denominator = 5,
                before = CountFalseReject(beforeOutputs, gold),
                after = CountFalseReject(afterOutputs, gold)
            },
            correctVerdicts = new
            {
                denominator = ExamRows.Length,
                before = CountCorrect(beforeOutputs, gold, null),
                after = CountCorrect(afterOutputs, gold, null),
                possessiveBefore = CountCorrect(beforeOutputs, gold, new[] { "Q1", "Q2", "Q3", "Q4" }),
                possessiveAfter = CountCorrect(afterOutputs, gold, new[] { "Q1", "Q2", "Q3", "Q4" }),
                plainBefore = CountCorrect(beforeOutputs, gold, new[] { "Q5", "Q6" }),
                plainAfter = CountCorrect(afterOutputs, gold, new[] { "Q5", "Q6" }),
                variantBefore = CountCorrect(beforeOutputs, gold, new[] { "Q7", "Q8" }),
                variantAfter = CountCorrect(afterOutputs, gold, new[] { "Q7", "Q8" })
            },
            learnedTermsAfter = afterState.RequiredTermsBySourceMarker
                .Select(entry => new { entry.Key, values = entry.Values })
        };
        WriteJson(outputDir, "score.json", score);

        // The arm is considered completed only when both training calls returned successfully.
        return trainCompleted == 2 && trainFailed == 0 ? 0 : 4;
    }

    // RunExam runs eight candidates through the native check and returns its answers as they are.
    private static List<ExamRecord> RunExam(
        QualityVerifierUnit unit,
        List<(string Id, SemanticTokenSequence Sequence, string Marker)> examTokens)
    {
        var records = new List<ExamRecord>(ExamRows.Length);
        foreach (var row in ExamRows)
        {
            // For a row its own saved markup of the source phrase is taken.
            var token = examTokens.First(item => item.Id == row.Id);
            var result = unit.Verify(row.Candidate, token.Sequence);
            records.Add(new ExamRecord(row.Id, row.Source, row.Candidate, token.Marker,
                result.Pass, result.Score, result.Issues.ToArray(), result.CorrectionHint));
        }

        return records;
    }

    // FirstAdverb returns the first adverb of the source phrase in lower case: this is the source feature.
    private static string FirstAdverb(SemanticTokenSequence sequence)
    {
        var token = sequence.Tokens.FirstOrDefault(item => item.Pos == TranslationPos.ADV);
        if (token is null)
            return string.Empty;

        var value = string.IsNullOrWhiteSpace(token.Lemma) ? token.Word : token.Lemma;
        return value.Trim().ToLowerInvariant();
    }

    // CountPreservedTerms counts how many of the two training terms were kept in the memory exactly.
    private static int CountPreservedTerms(QualityVerifierUnitCheckpoint state)
    {
        var stored = state.RequiredTermsBySourceMarker
            .SelectMany(entry => entry.Values)
            .ToHashSet(StringComparer.Ordinal);
        return ExpectedRequiredTerms.Count(term => stored.Contains(term));
    }

    // CountFalseAccept counts the accepted candidates among those that must not be accepted.
    private static int CountFalseAccept(List<ExamRecord> records, Dictionary<string, bool> gold)
        => records.Count(record => gold.TryGetValue(record.Id, out var expected) && !expected && record.Pass);

    // CountFalseReject counts the rejected candidates among those that must be accepted.
    private static int CountFalseReject(List<ExamRecord> records, Dictionary<string, bool> gold)
        => records.Count(record => gold.TryGetValue(record.Id, out var expected) && expected && !record.Pass);

    // CountCorrect counts the matches of the unit's verdict with the frozen label, on request in a subgroup.
    private static int CountCorrect(List<ExamRecord> records, Dictionary<string, bool> gold, string[]? subset)
        => records.Count(record =>
            (subset is null || subset.Contains(record.Id)) &&
            gold.TryGetValue(record.Id, out var expected) &&
            record.Pass == expected);

    // ReadGold parses the labels of the right answer; it is called only after the answers of the unit are written.
    private static Dictionary<string, bool> ReadGold(string goldPath)
    {
        var gold = new Dictionary<string, bool>(StringComparer.Ordinal);
        using var document = JsonDocument.Parse(File.ReadAllBytes(goldPath));
        foreach (var entry in document.RootElement.GetProperty("expectedPass").EnumerateObject())
            gold[entry.Name] = entry.Value.GetBoolean();
        return gold;
    }

    // WriteGuardFailure saves the reason of the stop before training and returns a nonzero exit code.
    private static int WriteGuardFailure(string outputDir, List<string> failures, List<object> sourceChecks, object? observed)
    {
        WriteJson(outputDir, "guard-failure.json", new
        {
            arm = ArmName,
            status = "PRECONDITION_FAILED",
            trainEntered = 0,
            trainCompleted = 0,
            failures,
            sourceChecks,
            observed
        });
        Console.Error.WriteLine($"ARM_{ArmName}_PRECONDITION_FAILED {failures.Count} failures");
        foreach (var failure in failures)
            Console.Error.WriteLine(failure);
        return 3;
    }

    // WriteJson writes one raw evidence file in the encoding UTF-8 without a byte order mark.
    private static void WriteJson(string outputDir, string fileName, object payload)
    {
        var path = Path.Combine(outputDir, fileName);
        var text = JsonSerializer.Serialize(payload, WriteOptions) + "\n";
        File.WriteAllText(path, text, Utf8NoBom);
    }

    // Sha256OfFile returns the fingerprint of the raw bytes of a file in lower case.
    private static string Sha256OfFile(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    // Sha256OfText returns the fingerprint of a text encoded in UTF-8 without a byte order mark.
    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(text))).ToLowerInvariant();

    // ExamRecord is one saved answer of the native unit to one candidate.
    private sealed record ExamRecord(
        string Id,
        string Source,
        string Candidate,
        string SourceMarker,
        bool Pass,
        double Score,
        string[] Issues,
        string? CorrectionHint);
}
