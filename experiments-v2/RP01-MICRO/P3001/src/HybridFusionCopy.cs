// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// A NARROW COPY of mixing two scores from the product mechanism.
// The original: 35.ExperimentsV2/Experiments/E34HybridMatcher.cs, the private methods
// FusedRank (lines 80-113), TuneAlpha (lines 115-134) and JaccardSim
// (lines 136-142). The copy is needed because exactly inside these methods lies
// the only compared factor of the experiment, the mixing coefficient.
//
// Here are TWO forms of one and the same computation:
//   1) FusedRank_Verbatim is a line-by-line carry-over of the original: the features are computed
//      inside, anew for every call. It is used only as a reference
//      of equality;
//   2) ComputeComponents + Fuse is the same computation cut exactly at the
//      line of the original where the preparation of the features ends and the
//      mixing begins. The cut is needed because the passport of the experiment requires ONE common
//      set of precomputed features for both arms.
// The cut is lawful exactly because not a single line of the preparation of the features
// reads the mixing coefficient. This assertion is not left to reasoning: in
// the experiment a direct comparison of both forms on the same panel is performed.
namespace P3001Experiment;

// The features of one request: two components of the score for every episode.
// None of them depends on the mixing coefficient.
public sealed class QueryComponents
{
    public required string QueryText { get; init; }
    // The word component divided by its maximum (as in the original).
    public required Dictionary<int, double> Bm25Normalised { get; init; }
    // The component of the match of semantic labels (Jaccard over CollapsedTags).
    public required Dictionary<int, double> Knn { get; init; }
    // The maximum of the raw word score before the division, for the journal.
    public required double RawBm25Max { get; init; }
    // The semantic labels of the request itself, for the journal.
    public required List<string> QueryTags { get; init; }
    // The order in which the candidates appear: it resolves a tie at equal
    // scores because the sorting in the original is stable.
    public required List<int> CandidateOrder { get; init; }
}

public static class HybridFusionCopy
{
    // ── 1. A line-by-line carry-over of the original FusedRank (the reference of equality) ─────
    public static List<(int EpisodeId, double Score)> FusedRank_Verbatim(
        string query,
        List<(string Prompt, int Count, string Type)> train,
        Dictionary<string, int> typeToId,
        Bm25EpisodeMatcherCopy bm25,
        double alpha,
        int topK)
    {
        var bm25Results = bm25.Search(query, topK: typeToId.Count);
        double maxBm25  = bm25Results.Count > 0 ? bm25Results[0].Score : 1.0;
        var bm25Scores  = bm25Results.ToDictionary(
            r => r.EpisodeId,
            r => maxBm25 > 0 ? r.Score / maxBm25 : 0.0);

        var qTags     = SemanticCompiler.FamilyCollapser.CollapseString(query).ToHashSet();
        var knnScores = new Dictionary<int, double>();
        foreach (var (prompt, _, type) in train)
        {
            int    epId  = typeToId[type];
            var    tTags = SemanticCompiler.FamilyCollapser.CollapseString(prompt).ToHashSet();
            double sim   = JaccardSim(qTags, tTags);
            knnScores[epId] = Math.Max(knnScores.GetValueOrDefault(epId, 0), sim);
        }

        var allIds = bm25Scores.Keys.Union(knnScores.Keys).ToHashSet();
        return allIds
            .Select(id => (
                EpisodeId: id,
                Score: alpha       * bm25Scores.GetValueOrDefault(id, 0)
                     + (1 - alpha) * knnScores.GetValueOrDefault(id, 0)))
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .ToList();
    }

    // ── 2a. The preparation of the features: the first half of the original FusedRank ────
    // The mixing coefficient is not passed here at all: exactly therefore one and the
    // same set of features lawfully serves both arms.
    public static QueryComponents ComputeComponents(
        string query,
        List<(string Prompt, int Count, string Type)> train,
        Dictionary<string, int> typeToId,
        Bm25EpisodeMatcherCopy bm25)
    {
        var bm25Results = bm25.Search(query, topK: typeToId.Count);
        double maxBm25  = bm25Results.Count > 0 ? bm25Results[0].Score : 1.0;
        var bm25Scores  = bm25Results.ToDictionary(
            r => r.EpisodeId,
            r => maxBm25 > 0 ? r.Score / maxBm25 : 0.0);

        var qTags     = SemanticCompiler.FamilyCollapser.CollapseString(query).ToHashSet();
        var knnScores = new Dictionary<int, double>();
        foreach (var (prompt, _, type) in train)
        {
            int    epId  = typeToId[type];
            var    tTags = SemanticCompiler.FamilyCollapser.CollapseString(prompt).ToHashSet();
            double sim   = JaccardSim(qTags, tTags);
            knnScores[epId] = Math.Max(knnScores.GetValueOrDefault(epId, 0), sim);
        }

        var allIds = bm25Scores.Keys.Union(knnScores.Keys).ToHashSet();
        return new QueryComponents
        {
            QueryText       = query,
            Bm25Normalised  = bm25Scores,
            Knn             = knnScores,
            RawBm25Max      = bm25Results.Count > 0 ? bm25Results[0].Score : double.NaN,
            QueryTags       = qTags.ToList(),
            CandidateOrder  = allIds.ToList()
        };
    }

    // ── 2b. The mixing: the second half of the original FusedRank ──────────────
    // This is THE ONLY place that reads the mixing coefficient.
    public static List<(int EpisodeId, double Score)> Fuse(
        QueryComponents components,
        double alpha,
        int topK)
    {
        var bm25Scores = components.Bm25Normalised;
        var knnScores  = components.Knn;
        var allIds     = components.CandidateOrder;
        return allIds
            .Select(id => (
                EpisodeId: id,
                Score: alpha       * bm25Scores.GetValueOrDefault(id, 0)
                     + (1 - alpha) * knnScores.GetValueOrDefault(id, 0)))
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .ToList();
    }

    // ── 3. The fit of the mixing coefficient: a line-by-line carry-over of the original ───────────
    // Kept exactly: the initial value 0.5, the initial count 0, the loop step
    // "a += 0.1" with an accumulation in double and THE STRICT comparison "hits > bestHits".
    // The strict comparison is the tie rule "the smaller value is taken".
    // visitedAlphas and perAlphaHits are only a journal, they do not affect the choice.
    public static double TuneAlpha_Verbatim(
        IReadOnlyList<(QueryComponents Components, int GoldEpisode)> dev,
        List<double> visitedAlphas,
        List<int> perAlphaHits,
        ref int readoutCounter)
    {
        double bestAlpha = 0.5;
        int    bestHits  = 0;
        for (double a = 0.1; a <= 0.9; a += 0.1)
        {
            int hits = 0;
            foreach (var (components, gold) in dev)
            {
                var results = Fuse(components, a, topK: 1);
                readoutCounter++;
                if (results.Count > 0 && results[0].EpisodeId == gold) hits++;
            }
            visitedAlphas.Add(a);
            perAlphaHits.Add(hits);
            if (hits > bestHits) { bestHits = hits; bestAlpha = a; }
        }
        return bestAlpha;
    }

    // ── 4. The measure of the match of semantic labels: a line-by-line carry-over of the original ─────
    public static double JaccardSim(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 && b.Count == 0) return 1.0;
        int inter = a.Count(x => b.Contains(x));
        int union = a.Count + b.Count - inter;
        return union == 0 ? 0 : (double)inter / union;
    }
}
