// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

// E28: ProjectAdaptor — project-specific specialization improves accuracy.
// Baseline:  bigram model trained on all files (generic)
// Enhanced:  bigram model trained only on project-A files (adapted)
// Hypothesis: project-specific patterns (OperationResult.Fail, etc.) are learned better
//             even with fewer training examples.
// Metric:    top1_accuracy on project-A test files
public sealed class E28ProjectAdaptor
{
    // The name of the project to which the memory is adapted. This experiment calls the first
    // 60 % of the file list project A: the input has no other sign of a project.
    private const string AdaptedProjectId = "project-A";

    // The name of the second project: the other files of the same list. The memory must answer
    // its queries by its own law and not by the law of the first project.
    private const string OtherProjectId = "project-B";

    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> allFiles,
        int tier = 1)
    {
        if (allFiles.Count < 6)
            return OperationResult<ExperimentV2Result>.Fail("Need >= 6 files");

        int adaptSplit = (int)(allFiles.Count * 0.6);
        // Each file receives the name of its project right at the split: further on
        // the membership in a project travels together with the file and is not lost before the memory.
        var projectA   = allFiles.Take(adaptSplit)
                                 .Select(f => (f.Path, f.Text, Project: AdaptedProjectId)).ToList();
        // The other files are the second project; it is precisely its pairs that serve as the exam.
        var testFiles  = allFiles.Skip(adaptSplit)
                                 .Select(f => (f.Path, f.Text, Project: OtherProjectId)).ToList();
        // The common corpus is the same files in the same order as allFiles, only with
        // the projects filled in: the number of pairs of the common training does not change.
        var allLabeledFiles = projectA.Concat(testFiles).ToList();

        // The pairs now carry the project of their file: without this the membership of a file
        // in a project was lost before the memory was built.
        var genericPairs = ExtractPredPairs(allLabeledFiles);
        var adaptedPairs = ExtractPredPairs(projectA);
        var testPairs    = ExtractPredPairs(testFiles);

        if (testPairs.Count < 5)
            return OperationResult<ExperimentV2Result>.Fail("Too few test pairs");

        // Build bigram models.
        var genericModel = BuildBigram(genericPairs);
        var adaptedModel = BuildBigram(adaptedPairs);

        // A prediction reads the memory by the same composite key "project plus
        // current predicate" and separately reports whether a record was found.
        static bool TryPredict(
            Dictionary<(string Project, int Current), Dictionary<int, int>> model,
            string project,
            int current,
            Dictionary<(string Project, int Current), Dictionary<int, int>> fallback,
            out int next)
        {
            // The project's own memory: the answer is the most frequent continuation of this key.
            if (model.TryGetValue((project, current), out var d) && d.Count > 0)
            {
                // The choice of the winner did not change: the same MaxBy by the counter.
                next = d.MaxBy(kv => kv.Value).Key;
                // A record was found, so the answer is meaningful.
                return true;
            }
            // The fallback path: the same composite key, the same order of choice.
            if (fallback.TryGetValue((project, current), out var df) && df.Count > 0)
            {
                // The same choice of the winner as above.
                next = df.MaxBy(kv => kv.Value).Key;
                // An answer from the fallback path is also a found record and not a refusal.
                return true;
            }
            // There is no record anywhere. Zero stays the former numeric value, so that
            // a caller that does not look at the flag sees the former behaviour.
            next = 0;
            // A refusal is told from a prediction precisely by this flag and not by the number:
            // 0 is a legitimate label "a check for empty", and formerly a refusal and this
            // prediction were one and the same answer.
            return false;
        }

        // ── Baseline: generic model ───────────────────────────────────────────
        var t0 = Stopwatch();
        // Only a found answer counts as right: the former comparison "== p.Next"
        // counted a refusal as right when the label 0 was expected.
        int baseOk = testPairs.Count(p =>
            TryPredict(genericModel, p.Project, p.Current, genericModel, out int next)
            && next == p.Next);
        double baselineAcc = baseOk / (double)testPairs.Count;
        double baselineMs  = ElapsedMs(t0);

        // ── Enhanced: adapted model (with generic fallback) ───────────────────
        var t1 = Stopwatch();
        // The memory of project A does not contain the keys of project B, so the query goes to
        // the fallback path and receives the law of its own project and not the law of project A.
        int enhOk = testPairs.Count(p =>
            TryPredict(adaptedModel, p.Project, p.Current, genericModel, out int next)
            && next == p.Next);
        double enhancedAcc = enhOk / (double)testPairs.Count;
        double enhancedMs  = ElapsedMs(t1);

        double overlap = ComputePredicateOverlap(adaptedPairs, testPairs);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E28-PROJECT-ADAPTOR",
            Tier              = tier,
            BaselinePrimary   = baselineAcc,
            EnhancedPrimary   = enhancedAcc,
            PrimaryMetricName = "top1_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = overlap,
            ScalingSignalNote = "predicate_overlap (higher = more gain from adaptation)",
            ShouldScaleUp     = testPairs.Count < 20,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            Notes = $"allFiles={allFiles.Count}, adaptFiles={projectA.Count}, " +
                    $"testPairs={testPairs.Count}, genericPairs={genericPairs.Count}, " +
                    $"adaptedPairs={adaptedPairs.Count}, overlap={overlap:F2}, " +
                    $"baseAcc={baselineAcc:P1}, enhAcc={enhancedAcc:P1}"
        });
    }

    private static List<(string Project, int Current, int Next)> ExtractPredPairs(
        IReadOnlyList<(string Path, string Text, string Project)> files)
    {
        // The project of its file is remembered next to each predicate: without this
        // the membership of the file in a project was lost before the memory was built.
        var preds = new List<(string Project, int Pred)>();
        // The project is read from the same file tuple as its text.
        foreach (var (_, text, project) in files)
        {
            var r = LogicExtractor.Extract(text);
            // The predicates of a file are added with the name of its project.
            if (r.IsSuccess) preds.AddRange(r.Value!.Select(p => (Project: project, Pred: p)));
        }
        // A pair belongs to the project of its CURRENT predicate: it is precisely by this project
        // that it keys the observation in the memory. The order and the number of pairs are the former ones.
        return preds.Zip(preds.Skip(1))
                    .Select(p => (Project: p.First.Project, Current: p.First.Pred, Next: p.Second.Pred))
                    .ToList();
    }

    private static Dictionary<(string Project, int Current), Dictionary<int, int>> BuildBigram(
        IEnumerable<(string Project, int Current, int Next)> pairs)
    {
        // The key is composite: the project plus the current predicate. The former key without the project
        // put the observations of two projects into one record, and for a query of one
        // project the memory chose the most frequent continuation out of two legitimate ones,
        // that is, it returned verbatim the law of another project.
        var model = new Dictionary<(string Project, int Current), Dictionary<int, int>>();
        // The triple is split into the project, the current and the next predicate.
        foreach (var (prj, cur, nxt) in pairs)
        {
            // A record is created for the pair "project plus current predicate".
            if (!model.TryGetValue((prj, cur), out var d)) model[(prj, cur)] = d = new();
            // The counter of a continuation inside the record is computed as before.
            d[nxt] = d.GetValueOrDefault(nxt, 0) + 1;
        }
        return model;
    }

    private static double ComputePredicateOverlap(
        IEnumerable<(string Project, int Current, int Next)> a,
        IEnumerable<(string Project, int Current, int Next)> b)
    {
        // The meaning is the former one: the intersection of the sets of CURRENT predicates. Formerly p.Item1
        // stood here; after the project was added, its name became the first field, and
        // without this change the intersection of project names would be computed and not of predicates.
        var setA = a.Select(p => p.Current).ToHashSet();
        var setB = b.Select(p => p.Current).ToHashSet();
        int inter = setA.Count(x => setB.Contains(x));
        int union  = setA.Count + setB.Count - inter;
        return union == 0 ? 0 : (double)inter / union;
    }

    private static long   Stopwatch()     => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
