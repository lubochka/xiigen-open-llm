// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

// E43: ReplayBuffer — 70/30 mixing prevents catastrophic forgetting.
// Baseline:  train only on new data (100% SECURITY in round 2)
// Enhanced:  70% SECURITY + 30% from the Replay Buffer (CODE_Q from round 1)
// Metric:    retention_accuracy on CODE_Q after training on SECURITY
public sealed class E43ReplayBuffer
{
    private const float ReplayRatio = 0.3f;

    // projectId is the project to which the given files belong. The argument is optional and stands
    // last, so all the former callers work without edits. It is needed because the key
    // of a stream's provenance is the project AND the file: without the project the same file label in two
    // projects would look like one and the same material.
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1,
        string projectId = DefaultProjectId)
    {
        if (files.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Need >= 4 files");

        var rng       = new Random(42);
        int split     = (int)(files.Count * 0.5);
        var oldDomain = files.Take(split).ToList();
        var newDomain = files.Skip(split).ToList();

        // The pairs are sliced BY FILES with a checked provenance and not from one concatenated
        // list. A provenance refusal is returned with its named code and is not thrown outside.
        var oldExtracted = ExtractPairs(oldDomain, projectId);
        if (!oldExtracted.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail(oldExtracted.ErrorMessage, oldExtracted.ErrorCode);
        var newExtracted = ExtractPairs(newDomain, projectId);
        if (!newExtracted.IsSuccess)
            return OperationResult<ExperimentV2Result>.Fail(newExtracted.ErrorMessage, newExtracted.ErrorCode);

        // The model itself needs only the values of the pair's ends; the provenance stays with
        // the checked pairs and is used for the count of seams below.
        var oldPairs = oldExtracted.Value!.Select(pair => (pair.Current, pair.Next)).ToList();
        var newPairs = newExtracted.Value!.Select(pair => (pair.Current, pair.Next)).ToList();

        // How many pairs the former concatenation of all files into one list would give. The difference from the current
        // number is exactly the seam pairs that are not in the material: one for each file
        // boundary that gave a non-empty stream.
        var seamsRemoved = SeamCount(oldDomain) + SeamCount(newDomain);

        if (oldPairs.Count < 5 || newPairs.Count < 5)
            return OperationResult<ExperimentV2Result>.Fail("Too few pairs");

        int valSplit = (int)(oldPairs.Count * 0.8);
        var oldTrain = oldPairs.Take(valSplit).ToList();
        var oldVal   = oldPairs.Skip(valSplit).ToList();

        var baseModel    = BuildBigram(oldTrain);
        double baseAccOnOld = Evaluate(baseModel, oldVal);

        // ── Baseline: new data only (no replay) ────────────────────────
        var t0 = Stopwatch();
        var noReplayModel   = BuildBigram(newPairs);
        double noReplayAcc  = Evaluate(noReplayModel, oldVal);
        double forgetting   = baseAccOnOld - noReplayAcc;
        double baselineMs   = ElapsedMs(t0);

        // ── Enhanced: 70% new + 30% Replay Buffer ───────────────────────────
        var t1 = Stopwatch();
        int replayCount  = (int)(newPairs.Count * ReplayRatio / (1 - ReplayRatio));
        var replayBuffer = oldTrain.OrderBy(_ => rng.Next()).Take(replayCount).ToList();
        var mixedPairs   = newPairs.Concat(replayBuffer).OrderBy(_ => rng.Next()).ToList();
        var replayModel  = BuildBigram(mixedPairs);
        double replayAcc = Evaluate(replayModel, oldVal);
        double retention = baseAccOnOld > 0 ? replayAcc / baseAccOnOld : 0;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E43-REPLAY-BUFFER",
            Tier              = tier,
            BaselinePrimary   = noReplayAcc,
            EnhancedPrimary   = replayAcc,
            PrimaryMetricName = "retention_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = retention,
            ScalingSignalNote = "retention_rate (1.0 = полное сохранение, < 0.7 = плохо)",
            ShouldScaleUp     = oldVal.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"oldPairs={oldPairs.Count}, newPairs={newPairs.Count}, " +
                    $"replay={replayBuffer.Count}, baseOnOld={baseAccOnOld:P1}, " +
                    $"noReplay={noReplayAcc:P1}(forgot={forgetting:+.1%}), " +
                    $"withReplay={replayAcc:P1}(retained={retention:P1}), " +
                    $"seamsRemoved={seamsRemoved}, project={projectId}"
        });
    }

    // DefaultProjectId is the default project for the former callers that do not name a project.
    // It is named by an explicit constant and not by an empty string: the key of the provenance must not be empty,
    // and the substituted value must be visible in the report and not look like a real project.
    public const string DefaultProjectId = "experiments-v2-local";

    // ExtractPairs slices pairs BY FILES with a checked provenance.
    //
    // What was wrong. The former slicing put the predicates of all files into one list and
    // took neighbouring elements. At each file boundary this gave a seam pair: the last predicate
    // of one file became "previous" for the first predicate of the next one. There is no such pair in
    // the material: the concatenation invented it, while the training considered it a legitimate transition.
    // The pair had no provenance at all: neither a project, nor a file, nor a position.
    //
    // What it became. Each file is declared a trusted stream with its own project and file key and
    // a fingerprint recomputed from the actual identifiers; pairs are taken only inside a stream.
    // Seams do not arise by construction, and each pair has a checkable provenance.
    private static OperationResult<IReadOnlyList<E43TrustedPair>> ExtractPairs(
        IReadOnlyList<(string Path, string Text)> files,
        string projectId)
    {
        var streams = new List<E43TrustedStream>();   // The trusted streams, one per file.
        foreach (var (path, text) in files)
        {
            var extracted = LogicExtractor.Extract(text); // The predicates of one file.
            if (!extracted.IsSuccess) continue;           // An unreadable file does not become a stream.

            var stream = E43PairProvenance.BuildStream(projectId, path, extracted.Value!);
            // A stream without a key is a named refusal and not a silent skip of the material.
            if (!stream.IsSuccess)
                return OperationResult<IReadOnlyList<E43TrustedPair>>.Fail(
                    stream.ErrorMessage, stream.ErrorCode);

            streams.Add(stream.Value!); // The stream is accepted together with its provenance.
        }

        // The slicing inside streams: the check of the provenance goes before it and a refusal is given outside.
        return E43PairProvenance.ExtractPairsWithinStreams(streams);
    }

    // SeamCount counts how many seam pairs the former concatenation of all files into one list would give:
    // one for each boundary between two non-empty streams of predicates.
    private static int SeamCount(IReadOnlyList<(string Path, string Text)> files)
    {
        var nonEmpty = 0; // How many files gave a non-empty stream of predicates.
        foreach (var (_, text) in files)
        {
            var extracted = LogicExtractor.Extract(text); // The predicates of one file.
            if (extracted.IsSuccess && extracted.Value!.Count > 0) nonEmpty++; // A non-empty stream.
        }

        // There is one boundary fewer between non-empty streams than there are streams themselves.
        return nonEmpty > 1 ? nonEmpty - 1 : 0;
    }

    private static Dictionary<int, Dictionary<int, int>> BuildBigram(
        IEnumerable<(int, int)> pairs)
    {
        var m = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (c, n) in pairs)
        {
            if (!m.TryGetValue(c, out var d)) m[c] = d = new();
            d[n] = d.GetValueOrDefault(n, 0) + 1;
        }
        return m;
    }

    private static double Evaluate(Dictionary<int, Dictionary<int, int>> model,
        List<(int, int)> val)
    {
        if (val.Count == 0) return 0;
        return val.Count(p =>
        {
            if (!model.TryGetValue(p.Item1, out var d) || d.Count == 0) return false;
            return d.MaxBy(kv => kv.Value).Key == p.Item2;
        }) / (double)val.Count;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
