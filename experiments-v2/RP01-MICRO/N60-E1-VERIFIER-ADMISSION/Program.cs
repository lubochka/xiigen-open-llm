// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// N60-E1 host. One fresh process per arm; only the selected arm is instantiated.
// The host observes the real extracted units; it never replaces a unit and never feeds gold into training.

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

internal static class Program
{
    internal const string ExperimentId = "N60-E1-VERIFIER-ADMISSION";
    internal const string BatchId = "N60-E1-VERIFIER-ADMISSION-01";
    internal const string SourceRoot = "C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N60E1VerifierAdmission";
    internal const string ResultRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N60-E1-VERIFIER-ADMISSION/results";

    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static int Main(string[] args)
    {
        if (args.Length != 4 || args[0] != "--arm" || args[2] != "--output" || args[1] is not ("A" or "B"))
            throw new ArgumentException("Usage: --arm A|B --output <assigned-result-root>/A|B");

        var arm = args[1];
        var output = Path.GetFullPath(args[3]).Replace('\\', '/');
        var expected = $"{ResultRoot}/{arm}";
        if (!string.Equals(output.TrimEnd('/'), expected, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Output must be exactly {expected}; another id or path is not chosen here.");
        if (Directory.Exists(output))
            throw new IOException("Append-only execution: an issued arm directory already exists and is preserved.");

        var trainPath = $"{SourceRoot}/fixtures/N60-E1-TRAIN.jsonl";
        var examPath = $"{SourceRoot}/fixtures/N60-E1-EXAM.json";

        var code = arm == "A"
            ? AArm.Run(arm, output, trainPath, examPath)
            : BArm.Run(arm, output, trainPath, examPath);

        // Reporting only: after the B panel, read the stored A receipt and join the pre-set gold.
        // No A call is repeated and no training is involved.
        if (arm == "B" && code == 0)
            WritePairSummary();

        return code;
    }

    // ── shared host records: observation carriers, never a substitute unit ──

    internal sealed record ExamRow(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("candidate")] string Candidate,
        [property: JsonPropertyName("gold_pass")] bool GoldPass);

    internal sealed record VerifyRecord(
        string Id,
        string Phase,
        string Source,
        string Candidate,
        string Pattern,
        string Signature,
        string PrefixSignature,
        string StructureSignature,
        IReadOnlyList<string> RuleTags,
        object Tokens,
        double Score,
        bool Pass,
        IReadOnlyList<string> Issues,
        string? CorrectionHint,
        bool GoldPass,
        bool CorrectVerdict,
        bool FalseReject,
        bool FalseAccept);

    internal sealed record ProjectedRow(
        string ExampleId,
        string UnitId,
        string FlowId,
        string RejectedType,
        string SemanticSignature,
        string SourceId,
        bool HeldOut,
        string InputJson,
        string ChosenOutputJson,
        string RejectedOutputJson);

    internal sealed record MissingRow(string ExampleId, string UnitId, string Reason);

    internal sealed record Interval(
        string Name,
        double WallMs,
        double CpuMs,
        long AllocatedBytes,
        int Gen0Collections,
        int Gen1Collections,
        int Gen2Collections,
        long ManagedLiveBytesAfter);

    // Measure brackets one named boundary. Wall is Stopwatch, CPU is a TotalProcessorTime delta,
    // allocations are a GC.GetTotalAllocatedBytes delta. No forced collection is performed.
    internal sealed class Measure
    {
        private readonly string _name;
        private readonly Process _process;
        private readonly Stopwatch _watch;
        private readonly TimeSpan _cpu;
        private readonly long _allocated;
        private readonly int _gen0;
        private readonly int _gen1;
        private readonly int _gen2;

        private Measure(string name, Process process)
        {
            _name = name;
            _process = process;
            process.Refresh();
            _cpu = process.TotalProcessorTime;
            _allocated = GC.GetTotalAllocatedBytes(precise: false);
            _gen0 = GC.CollectionCount(0);
            _gen1 = GC.CollectionCount(1);
            _gen2 = GC.CollectionCount(2);
            _watch = Stopwatch.StartNew();
        }

        internal static Measure Start(string name, Process process) => new(name, process);

        internal Interval Stop()
        {
            _watch.Stop();
            _process.Refresh();
            return new Interval(
                _name,
                _watch.Elapsed.TotalMilliseconds,
                (_process.TotalProcessorTime - _cpu).TotalMilliseconds,
                GC.GetTotalAllocatedBytes(precise: false) - _allocated,
                GC.CollectionCount(0) - _gen0,
                GC.CollectionCount(1) - _gen1,
                GC.CollectionCount(2) - _gen2,
                GC.GetTotalMemory(forceFullCollection: false));
        }
    }

    // ── reporting: gold join and the A/B pair summary ──

    internal static VerifyRecord Join(VerifyRecord record)
    {
        var correct = record.Pass == record.GoldPass;
        return record with
        {
            CorrectVerdict = correct,
            FalseReject = !record.Pass && record.GoldPass,
            FalseAccept = record.Pass && !record.GoldPass
        };
    }

    private static void WritePairSummary()
    {
        var aPath = $"{ResultRoot}/A/arm-result.json";
        var bPath = $"{ResultRoot}/B/arm-result.json";
        var summaryPath = $"{ResultRoot}/pair-summary.json";
        if (File.Exists(summaryPath))
            throw new IOException("Append-only: pair-summary.json already exists and is preserved.");

        using var a = JsonDocument.Parse(File.ReadAllText(aPath));
        using var b = JsonDocument.Parse(File.ReadAllText(bPath));

        static object Panel(JsonElement arm, string phase)
        {
            var rows = arm.GetProperty("verifyRecords").EnumerateArray()
                .Where(row => row.GetProperty("phase").GetString() == phase)
                .ToArray();
            return new
            {
                rows = rows.Length,
                correct = rows.Count(row => row.GetProperty("correctVerdict").GetBoolean()),
                falseReject = rows.Count(row => row.GetProperty("falseReject").GetBoolean()),
                falseAccept = rows.Count(row => row.GetProperty("falseAccept").GetBoolean()),
                verdicts = rows.Select(row => new
                {
                    id = row.GetProperty("id").GetString(),
                    pass = row.GetProperty("pass").GetBoolean(),
                    gold = row.GetProperty("goldPass").GetBoolean(),
                    issues = row.GetProperty("issues").EnumerateArray().Select(issue => issue.GetString()).ToArray()
                }).ToArray()
            };
        }

        static object Cost(JsonElement arm, string name)
        {
            var interval = arm.GetProperty("intervals").EnumerateArray()
                .First(row => row.GetProperty("name").GetString() == name);
            return new
            {
                wallMs = interval.GetProperty("wallMs").GetDouble(),
                cpuMs = interval.GetProperty("cpuMs").GetDouble(),
                allocatedBytes = interval.GetProperty("allocatedBytes").GetInt64()
            };
        }

        var summary = new
        {
            experimentId = ExperimentId,
            status = "MEASURED_PAIR_SUMMARY",
            note = "Reporting join only. No arm was re-run, no training happened here, gold never entered training.",
            arms = new
            {
                a = new
                {
                    before = Panel(a.RootElement, "before"),
                    after = Panel(a.RootElement, "after"),
                    projectedRows = a.RootElement.GetProperty("projectedRows").GetArrayLength(),
                    missingRows = a.RootElement.GetProperty("missingRows"),
                    unitCallsAttempted = a.RootElement.GetProperty("counterTotals").GetProperty("attempted").GetInt32(),
                    unitCallsCompleted = a.RootElement.GetProperty("counterTotals").GetProperty("completed").GetInt32(),
                    verifierAttempted = a.RootElement.GetProperty("counterTotals").GetProperty("verifierAttempted").GetInt32(),
                    stateBytesBefore = a.RootElement.GetProperty("stateBytesBefore").GetInt32(),
                    stateBytesAfter = a.RootElement.GetProperty("stateBytesAfter").GetInt32(),
                    nativeTrainResult = a.RootElement.GetProperty("nativeTrainResult"),
                    prepare = Cost(a.RootElement, "prepare_parse_and_machine"),
                    buildBatch = Cost(a.RootElement, "build_batch"),
                    train = Cost(a.RootElement, "train_structured_batch"),
                    panelBefore = Cost(a.RootElement, "verify_panel_before"),
                    panelAfter = Cost(a.RootElement, "verify_panel_after"),
                    peakWorkingSetBytes = a.RootElement.GetProperty("wholeProcessPeakWorkingSetBytes").GetInt64()
                },
                b = new
                {
                    before = Panel(b.RootElement, "before"),
                    after = Panel(b.RootElement, "after"),
                    projectedRows = b.RootElement.GetProperty("projectedRows").GetArrayLength(),
                    missingRows = b.RootElement.GetProperty("missingRows"),
                    unitCallsAttempted = b.RootElement.GetProperty("counterTotals").GetProperty("attempted").GetInt32(),
                    unitCallsCompleted = b.RootElement.GetProperty("counterTotals").GetProperty("completed").GetInt32(),
                    verifierAttempted = b.RootElement.GetProperty("counterTotals").GetProperty("verifierAttempted").GetInt32(),
                    stateBytesBefore = b.RootElement.GetProperty("stateBytesBefore").GetInt32(),
                    stateBytesAfter = b.RootElement.GetProperty("stateBytesAfter").GetInt32(),
                    nativeTrainResult = b.RootElement.GetProperty("nativeTrainResult"),
                    prepare = Cost(b.RootElement, "prepare_parse_and_machine"),
                    buildBatch = Cost(b.RootElement, "build_batch"),
                    train = Cost(b.RootElement, "train_structured_batch"),
                    panelBefore = Cost(b.RootElement, "verify_panel_before"),
                    panelAfter = Cost(b.RootElement, "verify_panel_after"),
                    peakWorkingSetBytes = b.RootElement.GetProperty("wholeProcessPeakWorkingSetBytes").GetInt64()
                }
            },
            nativeFieldMeaning = new
            {
                cpuMs = "native LearningBatchResult.CpuMs is an elapsed TickCount difference, not processor time",
                peakRamMb = "native LearningBatchResult.PeakRamMb is an integer managed-heap snapshot, not process peak",
                accuracyAfter = "native AccuracyAfter is unit coverage over the three required unit ids, not answer quality",
                rowsTrained = "native RowsTrained counts projected non-held-out rows",
                promotedUnitIds = "native PromotedUnitIds lists touched unit ids; nothing is published"
            },
            limitation = "One A/B, one process per arm, no warmup, no repetition, no order swap. A stable speedup is not established."
        };

        File.WriteAllText(summaryPath, JsonSerializer.Serialize(summary, Json));
        Console.WriteLine(summaryPath);
    }
}
