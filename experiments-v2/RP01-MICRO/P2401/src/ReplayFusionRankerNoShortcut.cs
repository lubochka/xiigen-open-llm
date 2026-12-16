// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Arm B of experiment P24-PRIMARY-01: an exact copy of the product ranker of lessons
// 18.CapabilityTraining/ReplayFusionRanker.cs with ONE change.
//
// The only change (the whole A/B gap of this experiment):
//   it was (line 20 of the original):
//       if (string.IsNullOrWhiteSpace(compiledText) || manifests.Count <= topK)
//           return manifests.Take(topK).ToArray();
//   it became:
//       if (string.IsNullOrWhiteSpace(compiledText))
//           return manifests.Take(topK).ToArray();
//
// That is, the shortcut "there are not more candidates than the requested number,
// so there is no need to compute the summary score" is removed. Everything else is copied byte for byte:
// the same weights (vector .45, lexical .35, pattern .20), the same order of sorting,
// the same resolution of ties by the creation time, the same splitter into stems and
// the same lexical BM25 score. Not a single product check is switched off.
//
// The copy is needed because the auxiliary methods of the product ranker
// are private and cannot be called separately; the experiment is forbidden to replace
// a product file.

using AgentInfrastructure.Logical; // The real manifest of a trained unit is taken from here.
using SemanticCompilerAdapter; // The same product splitter of a text into stems is taken from here.

namespace P2401Experiment;

/// <summary>The ranker of lessons of arm B: the same summary score but without the shortcut by the number of candidates.</summary>
internal static class ReplayFusionRankerNoShortcut
{
    /// <summary>Selects not more than topK lessons computing the summary score for EVERY candidate.</summary>
    public static IReadOnlyList<GeneratedCapabilityCheckpointManifest> Rank(
        IReadOnlyList<GeneratedCapabilityCheckpointManifest> manifests,
        string? compiledText,
        int topK = 3)
    {
        if (topK <= 0)
            return [];
        // THE ONLY difference from the product file: the condition
        // "|| manifests.Count <= topK" is absent here.
        if (string.IsNullOrWhiteSpace(compiledText))
            return manifests.Take(topK).ToArray();

        var queryTokens = Tokenize(compiledText);
        return manifests
            .Select(manifest =>
            {
                var lexical = ComputeBm25Like(queryTokens, manifest.TrainingText, manifests);
                var vector = ComputePredicateOverlap(compiledText, manifest.TrainingText);
                var pattern = vector;
                var fused = (vector * 0.45) + (lexical * 0.35) + (pattern * 0.20);
                return new RankedManifest(manifest, fused);
            })
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Manifest.CreatedAtUtc)
            .Take(topK)
            .Select(item => item.Manifest)
            .ToArray();
    }

    /// <summary>The same summary score but opened by summands: it is needed only to record the evidence.</summary>
    public static ScoreTrace Explain(
        IReadOnlyList<GeneratedCapabilityCheckpointManifest> manifests,
        string compiledText,
        GeneratedCapabilityCheckpointManifest manifest)
    {
        var queryTokens = Tokenize(compiledText); // The same stems of the request as in Rank.
        var lexical = ComputeBm25Like(queryTokens, manifest.TrainingText, manifests); // The lexical part of the score.
        var vector = ComputePredicateOverlap(compiledText, manifest.TrainingText); // The vector part of the score.
        var pattern = vector; // The product puts into the pattern exactly the same value as into the vector.
        var fused = (vector * 0.45) + (lexical * 0.35) + (pattern * 0.20); // The summary score.
        return new ScoreTrace(
            Tokenize(manifest.TrainingText).Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
            queryTokens.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
            lexical,
            vector,
            pattern,
            fused);
    }

    /// <summary>The share of the common stems of the request and the lesson: a copy of the product method.</summary>
    private static double ComputePredicateOverlap(string a, string b)
    {
        var aTokens = Tokenize(a);
        var bTokens = Tokenize(b);
        if (aTokens.Count == 0 || bTokens.Count == 0)
            return 0.0;

        var intersection = aTokens.Keys.Count(bTokens.ContainsKey);
        var union = aTokens.Count + bTokens.Count - intersection;
        return union == 0 ? 0.0 : (double)intersection / union;
    }

    /// <summary>The lexical BM25 score over the corpus of lessons: a copy of the product method.</summary>
    private static double ComputeBm25Like(
        IReadOnlyDictionary<string, int> queryTokens,
        string document,
        IReadOnlyList<GeneratedCapabilityCheckpointManifest> corpus)
    {
        var documentTokens = Tokenize(document);
        if (queryTokens.Count == 0 || documentTokens.Count == 0)
            return 0.0;

        const double k1 = 1.2;
        const double b = 0.75;
        var documentLength = Math.Max(1, documentTokens.Values.Sum());
        var averageLength = Math.Max(1.0, corpus.Select(item => Tokenize(item.TrainingText).Values.Sum()).DefaultIfEmpty(1).Average());
        var score = 0.0;
        foreach (var token in queryTokens.Keys)
        {
            if (!documentTokens.TryGetValue(token, out var frequency))
                continue;

            var documentFrequency = Math.Max(1, corpus.Count(item => Tokenize(item.TrainingText).ContainsKey(token)));
            var idf = Math.Log(1.0 + ((corpus.Count - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    /// <summary>The split of a text into stems longer than one character: a copy of the product method.</summary>
    private static Dictionary<string, int> Tokenize(string text)
    {
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in TrainingVectorBuilder.NormalizeRoots(text ?? string.Empty).Where(token => token.Length > 1))
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        return tokens;
    }

    /// <summary>A lesson together with its summary score: a copy of the product private record.</summary>
    private sealed record RankedManifest(GeneratedCapabilityCheckpointManifest Manifest, double Score);

    /// <summary>The opened summary score of one lesson: only for the file of evidence.</summary>
    internal sealed record ScoreTrace(
        string[] ManifestRoots,
        string[] QueryRoots,
        double Lexical,
        double Vector,
        double Pattern,
        double Fused);
}
