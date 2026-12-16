// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

using System.Text.RegularExpressions;

public sealed class OrchestrationKnnStore
{
    private readonly List<OrchestrationTrainingPair> _pairs = [];

    public int Count => _pairs.Count;

    public void Add(OrchestrationTrainingPair pair)
    {
        if (_pairs.Any(existing => existing.PairId.Equals(pair.PairId, StringComparison.Ordinal)))
            return;

        _pairs.Add(pair);
    }

    public IReadOnlyList<OrchestrationTrainingPair> ExportPairs()
        => _pairs.OrderBy(pair => pair.PairId, StringComparer.Ordinal).ToArray();

    public void ImportPairs(IEnumerable<OrchestrationTrainingPair> pairs)
    {
        _pairs.Clear();
        foreach (var pair in pairs)
            Add(pair);
    }

    public OrchestrationTrainingPair? FindNearest(string prompt, PairMode? mode = null)
        => FindNearest(prompt, mode, flowRef: null);

    // FIX-IM: the same search, optionally confined to one route that has already been
    // chosen. A null flowRef is the historical global search. Any string — the empty
    // one included — is an exact restriction, never permission to answer from another
    // route: when the chosen route has no pair, the caller gets null and falls back
    // through its own existing path.
    public OrchestrationTrainingPair? FindNearest(string prompt, PairMode? mode, string? flowRef)
        => FindNearest(prompt, mode, flowRef, allowedPairIds: null);

    // FIX-RET-ACTIVE-REVISION: the same search, additionally limited to the members of the active
    // revision of the target. A null list reference means the former behaviour without a membership limit.
    public OrchestrationTrainingPair? FindNearest(
        string prompt,
        PairMode? mode,
        string? flowRef,
        IReadOnlyCollection<string>? allowedPairIds)
        => FindNearestWithScore(prompt, mode, flowRef, allowedPairIds)?.Pair;

    public OrchestrationNearestPair? FindNearestWithScore(string prompt, PairMode? mode = null)
        => FindNearestWithScore(prompt, mode, flowRef: null);

    public OrchestrationNearestPair? FindNearestWithScore(string prompt, PairMode? mode, string? flowRef)
        => FindNearestWithScore(prompt, mode, flowRef, allowedPairIds: null);

    // FIX-RET-ACTIVE-REVISION: the membership limit stands here, NEXT TO the similarity measure, and not at
    // the caller. The reason is verifiable: the best candidate is selected below, in the ordering
    // by score, so filtering out the already returned single best one would turn the output into
    // "no body" every time a historical lesson with another target gets a higher score,
    // that is, it would lose a body that the active revision does have. A second instance of the similarity
    // measure must not be started in the model either: the Jaccard measure is private and would drift apart from this one.
    public OrchestrationNearestPair? FindNearestWithScore(
        string prompt,
        PairMode? mode,
        string? flowRef,
        IReadOnlyCollection<string>? allowedPairIds)
    {
        var promptTokens = Tokenize(prompt).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // The list of admitted identities is carried into a set once, before the pairs are iterated: the comparison
        // is exact, an identity is never case-insensitive, just as in the duplicate guard above.
        var allowed = allowedPairIds is null
            ? null
            : allowedPairIds.ToHashSet(StringComparer.Ordinal);

        return _pairs
            .Where(pair => (mode is null || pair.Mode == mode)
                && (flowRef is null || string.Equals(pair.FlowRef, flowRef, StringComparison.Ordinal))
                // A null set reference means the former search without a membership limit; a non-null set
                // lets through only the lessons of the active revision of the target.
                && (allowed is null || allowed.Contains(pair.PairId)))
            .Select(pair => new OrchestrationNearestPair(
                pair,
                Jaccard(promptTokens, Tokenize(pair.Prompt).ToHashSet(StringComparer.OrdinalIgnoreCase))))
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Pair.PairId, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    public static IReadOnlyList<string> Tokenize(string text)
        => Regex.Matches(text ?? string.Empty, @"[\p{L}\p{N}]+")
            .Select(match => match.Value.ToLowerInvariant())
            .Where(token => token.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static double Jaccard(IReadOnlySet<string> left, IReadOnlySet<string> right)
    {
        if (left.Count == 0 && right.Count == 0)
            return 1.0;
        if (left.Count == 0 || right.Count == 0)
            return 0.0;

        var intersection = left.Intersect(right, StringComparer.OrdinalIgnoreCase).Count();
        var union = left.Union(right, StringComparer.OrdinalIgnoreCase).Count();
        return union == 0 ? 0.0 : intersection / (double)union;
    }
}

public sealed record OrchestrationNearestPair(
    OrchestrationTrainingPair Pair,
    double Score);
