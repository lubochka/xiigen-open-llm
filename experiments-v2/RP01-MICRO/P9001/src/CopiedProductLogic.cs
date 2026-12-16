// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment 90 (passport P90-PRIMARY-01, subcase P90.1, check profile D07).
// Here lies a VERBATIM COPY of the product logic of choosing the performer by the catalogue.
// The product files were not changed. The original file and lines are stated for every copy.
// The origin of the copy: the bytes of the working tree at the moment of taking it (see the inventory
// of the sources source-manifest.json; it also notes that one file of the trainable
// unit differs from the published tip by an unpublished edit).

using System.Text.RegularExpressions;

namespace P9001Experiment;

// One record of the catalogue: the human name of the class, its labels and the description.
// All three fields are assembled only from the training rows of the set R-CODE.
public sealed class CatalogEntry
{
    public string Label = string.Empty;
    public string[] Tags = [];
    public string Description = string.Empty;
}

// A VERBATIM COPY of the selection of stop words and of the truncation of endings.
// Source: 12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs, lines 116-137.
public static class CopiedSemanticTokenizerPipeline
{
    // The list of service words is copied without changes.
    private static readonly HashSet<string> Stopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a","an","the","of","in","on","at","by","for","with","about","from","to",
        "into","through","is","are","was","were","be","been","being",
        "have","has","had","do","does","did","can","could","will","would","shall","should",
        "may","might","must","need","used","let","get","got","i","we","it","its",
        "and","or","but","not","no","as","if","so","then","else","this","that",
    };

    // The check whether a word is a service one.
    public static bool IsStopword(string w) => Stopwords.Contains(w);

    // The truncation of endings without a dictionary: the same list of endings and the same condition on the length.
    public static string Stem(string word)
    {
        string[] suffixes = ["isation","ization","nesses","ments","tions","ings",
                             "ness","ment","tion","ing","ful","ous","ive","ed","er","ly"];
        foreach (var s in suffixes)
            if (word.Length > s.Length + 3 && word.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                return word[..^s.Length];
        return word;
    }
}

// A VERBATIM COPY of bringing a text to the list of significant words.
// Source: 12.SemanticCompiler/Compression/SemanticNormalizer.cs, lines 14-28.
public static class CopiedSemanticNormalizer
{
    // The same separator: everything that is not a Latin letter.
    private static readonly Regex SplitPattern = new(@"[^a-zA-Z]+", RegexOptions.Compiled);

    // The same order: lower case, a length of at least two, without service words, the truncation.
    public static List<string> Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        return SplitPattern.Split(text.ToLowerInvariant())
            .Where(w => w.Length >= 2)
            .Where(w => !CopiedSemanticTokenizerPipeline.IsStopword(w))
            .Select(CopiedSemanticTokenizerPipeline.Stem)
            .Where(w => w.Length >= 2)
            .ToList();
    }
}

// A VERBATIM COPY of the search by descriptions with word weights.
// Source: 35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs, lines 11-61.
public sealed class CopiedBm25EpisodeMatcher
{
    // The same two coefficients of the weight formula.
    private readonly float _k1 = 1.5f;
    private readonly float _b = 0.75f;

    // The same inverted index word -> document -> number of occurrences.
    private readonly Dictionary<string, Dictionary<int, int>> _index = new();
    private readonly Dictionary<int, int> _docLengths = new();
    private double _avgDocLen;

    // Building the index over the descriptions of the catalogue.
    public void Index(IReadOnlyList<(string Text, int EpisodeId)> examples)
    {
        _index.Clear(); _docLengths.Clear();
        foreach (var (text, epId) in examples)
        {
            var words = CopiedSemanticNormalizer.Normalize(text);
            _docLengths[epId] = _docLengths.GetValueOrDefault(epId, 0) + words.Count;
            foreach (var w in words)
            {
                if (!_index.TryGetValue(w, out var d)) _index[w] = d = new();
                d[epId] = d.GetValueOrDefault(epId, 0) + 1;
            }
        }
        _avgDocLen = _docLengths.Count > 0 ? _docLengths.Values.Average() : 1;
    }

    // The search: the same formula of the inverse frequency and of the normalization by the length of the description.
    public List<(int EpisodeId, double Score)> Search(string query, int topK = 3)
    {
        var qWords = CopiedSemanticNormalizer.Normalize(query).ToHashSet();
        var scores = new Dictionary<int, double>();
        int N = _docLengths.Count;
        if (N == 0) return [];

        foreach (var word in qWords)
        {
            if (!_index.TryGetValue(word, out var postings)) continue;
            int df = postings.Count;
            double idf = Math.Log((N - df + 0.5) / (df + 0.5) + 1.0);
            foreach (var (epId, tf) in postings)
            {
                int docLen = _docLengths.GetValueOrDefault(epId, 1);
                double tfNorm = (tf * (_k1 + 1)) /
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

// One answer of the router: what is chosen, with what score and whether there was a refusal.
public sealed class RouteDecision
{
    public int SelectedIndex = -1;
    public string SelectedLabel = "ABSTAIN";
    public double TopScore;
    public double SecondScore;
    public bool Abstained = true;
    public string Reason = string.Empty;
    public int[] Top3 = [];
}

// A VERBATIM COPY of the selection by exact labels (arm A, the original behaviour of the product).
// Source: 35.ExperimentsV2/Experiments/E47ModelHubSearcher.cs, lines 61-70.
public static class CopiedExactTagRouter
{
    // Splitting the request into words and counting the matching labels for every record of the catalogue.
    public static RouteDecision Route(string query, IReadOnlyList<CatalogEntry> catalog)
    {
        var words = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var ranked = Enumerable.Range(0, catalog.Count)
            .Select(i => (Idx: i, Score: catalog[i].Tags.Count(t => words.Contains(t))))
            .OrderByDescending(x => x.Score)
            .ToList();

        var decision = new RouteDecision
        {
            TopScore = ranked.Count > 0 ? ranked[0].Score : 0,
            SecondScore = ranked.Count > 1 ? ranked[1].Score : 0,
            Top3 = ranked.Take(3).Select(x => x.Idx).ToArray()
        };

        // The same acceptance condition as in the product: the top record must have a nonzero count.
        if (ranked.Count > 0 && ranked[0].Score > 0)
        {
            decision.SelectedIndex = ranked[0].Idx;
            decision.SelectedLabel = catalog[ranked[0].Idx].Label;
            decision.Abstained = false;
            decision.Reason = "exact_tag_hit";
        }
        else
        {
            decision.Reason = "exact_tag_no_hit";
        }
        return decision;
    }
}

// A VERBATIM COPY of accepting the result of the search by descriptions (arm B).
// Source: 35.ExperimentsV2/Experiments/E47ModelHubSearcher.cs, lines 81-83:
// the top result of the search is taken, without a threshold and without a refusal.
public static class CopiedBm25OnlyRouter
{
    // The choice of the top result of the search by descriptions.
    public static RouteDecision Route(string query, IReadOnlyList<CatalogEntry> catalog, CopiedBm25EpisodeMatcher bm25)
    {
        var results = bm25.Search(query, topK: 3);
        var decision = new RouteDecision
        {
            TopScore = results.Count > 0 ? results[0].Score : 0,
            SecondScore = results.Count > 1 ? results[1].Score : 0,
            Top3 = results.Select(r => r.EpisodeId).ToArray()
        };

        if (results.Count > 0)
        {
            decision.SelectedIndex = results[0].EpisodeId;
            decision.SelectedLabel = catalog[results[0].EpisodeId].Label;
            decision.Abstained = false;
            decision.Reason = "bm25_top1";
        }
        else
        {
            decision.Reason = "bm25_empty_index_match";
        }
        return decision;
    }
}

// THE ONLY CHANGE OF THE EXPERIMENTAL COPY (arm C, the proposed correction).
// This is not product code. The rule is taken verbatim from the card, subcase P90.2:
// "keep a unique exact winner; only at no-hit/tie call BM25 top3.
// Accept top1 if score>0 and strictly greater than top2; otherwise abstain."
// It is assembled from the two verbatim copies above without a change of their inner formulas.
public static class ExperimentalHybridRouter
{
    // First the exact labels; the search by descriptions is switched on only in the absence
    // of a single winner, and its top result is accepted only with
    // a strict superiority over the second.
    public static RouteDecision Route(string query, IReadOnlyList<CatalogEntry> catalog, CopiedBm25EpisodeMatcher bm25)
    {
        var exact = CopiedExactTagRouter.Route(query, catalog);

        // A single winner by exact labels is kept as it is.
        if (!exact.Abstained && exact.TopScore > exact.SecondScore)
        {
            exact.Reason = "hybrid_unique_exact_winner";
            return exact;
        }

        // Not a single match or a tie at the top: the search by descriptions is switched on.
        var fallback = bm25.Search(query, topK: 3);
        var decision = new RouteDecision
        {
            TopScore = fallback.Count > 0 ? fallback[0].Score : 0,
            SecondScore = fallback.Count > 1 ? fallback[1].Score : 0,
            Top3 = fallback.Select(r => r.EpisodeId).ToArray()
        };

        // An acceptance only with a nonzero score and a strict superiority over the second.
        if (fallback.Count > 0 && fallback[0].Score > 0
            && (fallback.Count == 1 || fallback[0].Score > fallback[1].Score))
        {
            decision.SelectedIndex = fallback[0].EpisodeId;
            decision.SelectedLabel = catalog[fallback[0].EpisodeId].Label;
            decision.Abstained = false;
            decision.Reason = exact.Abstained ? "hybrid_fallback_accepted_after_no_hit"
                                              : "hybrid_fallback_accepted_after_tie";
        }
        else
        {
            decision.Reason = fallback.Count == 0 ? "hybrid_abstain_no_fallback_match"
                                                  : "hybrid_abstain_fallback_not_strictly_better";
        }
        return decision;
    }
}
