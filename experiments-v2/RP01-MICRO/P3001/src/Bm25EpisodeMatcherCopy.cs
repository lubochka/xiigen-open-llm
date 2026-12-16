// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// A NARROW COPY of the product word search over episodes.
// The original: 35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs, the class
// BM25EpisodeMatcher. The bodies of the methods Index and Search are carried over line by line without
// a single change of the formula, of the coefficients k1/b and of the order of actions.
//
// There are exactly three differences from the original, and none concerns the computation:
//   1) the namespace of the experiment instead of ExperimentsV2;
//   2) the name of the class with the suffix Copy so that the copy cannot be confused with
//      the product type in the report;
//   3) the call of the product normalization of words is written by the full name
//      SemanticCompiler.SemanticNormalizer because there is no alias at the level
//      of the assembly (global using) in the host of the experiment.
// The normalization of words itself is executed as the REAL product one, by a reference to
// the project 12.SemanticCompiler, it has no copy.
namespace P3001Experiment;

public sealed class Bm25EpisodeMatcherCopy
{
    // The coefficients of BM25 are carried over from the original without a change.
    private readonly float _k1 = 1.5f;
    private readonly float _b  = 0.75f;

    // The learned state of the word search: the inverted index "word ->
    // (episode -> how many times it occurred)".
    private readonly Dictionary<string, Dictionary<int, int>> _index = new();
    // The learned length of the text of every episode in words.
    private readonly Dictionary<int, int> _docLengths = new();
    // The learned mean length of the text of an episode: the penalty for the length depends on it.
    private double _avgDocLen;

    // The reading of the learned state for writing into the artifacts of the experiment.
    public IReadOnlyDictionary<string, Dictionary<int, int>> Index_ReadOnly => _index;
    public IReadOnlyDictionary<int, int> DocLengths_ReadOnly => _docLengths;
    public double AvgDocLen_ReadOnly => _avgDocLen;
    public int IndexedEpisodeCount => _docLengths.Count;

    // ── The trainer of the word search: the only place where the state is written ──
    public void Index(IReadOnlyList<(string Text, int EpisodeId)> examples)
    {
        _index.Clear(); _docLengths.Clear();
        foreach (var (text, epId) in examples)
        {
            var words = SemanticCompiler.SemanticNormalizer.Normalize(text);
            _docLengths[epId] = _docLengths.GetValueOrDefault(epId, 0) + words.Count;
            foreach (var w in words)
            {
                if (!_index.TryGetValue(w, out var d)) _index[w] = d = new();
                d[epId] = d.GetValueOrDefault(epId, 0) + 1;
            }
        }
        _avgDocLen = _docLengths.Count > 0 ? _docLengths.Values.Average() : 1;
    }

    // ── The ordinary consumer of the word part of the score ───────────────────────────
    public List<(int EpisodeId, double Score)> Search(string query, int topK = 3)
    {
        var qWords = SemanticCompiler.SemanticNormalizer.Normalize(query).ToHashSet();
        var scores = new Dictionary<int, double>();
        int N      = _docLengths.Count;
        if (N == 0) return [];

        foreach (var word in qWords)
        {
            if (!_index.TryGetValue(word, out var postings)) continue;
            int    df  = postings.Count;
            double idf = Math.Log((N - df + 0.5) / (df + 0.5) + 1.0);
            foreach (var (epId, tf) in postings)
            {
                int    docLen  = _docLengths.GetValueOrDefault(epId, 1);
                double tfNorm  = (tf * (_k1 + 1)) /
                    (tf + _k1 * (1 - _b + _b * docLen / _avgDocLen));
                scores[epId] = scores.GetValueOrDefault(epId, 0) + idf * tfNorm;
            }
        }
        return scores.OrderByDescending(kv => kv.Value)
            .Take(topK)
            .Select(kv => (kv.Key, kv.Value))
            .ToList();
    }
}
