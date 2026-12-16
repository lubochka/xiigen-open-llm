// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Collections.ObjectModel;
using AgentInfrastructure;

// Learned outputs and native scores are copied out of the same retrieval pass.
internal sealed record TransformerKnnNativeCandidate<TOutput>(string ExampleId, TOutput Output, double NativeScore);

// A learned decision is evidence for selection; authorization is applied separately by its caller.
public sealed record KnnProfileRouteDecision(string TopProfile, double TopScore, string? SecondProfile,
    double SecondScore, double Margin, bool CanSelect, string DomainPayload,
    IReadOnlyDictionary<string, double> ProfileScores);

// Profile labels come only from the trained native memory, never from text rules or registry order.
public sealed class KnnProfileRouter
{
    public const double MinimumScore = 0.35;
    public const double MinimumMargin = 0.05;
    public const string Clarify = "CLARIFY";
    private readonly TransformerEmbeddingKnnLogicalUnit<string> _unit;

    internal KnnProfileRouter(TransformerEmbeddingKnnLogicalUnit<string> unit) => _unit = unit;

    public OperationResult<KnnProfileRouteDecision> Predict(string request)
    {
        var candidates = _unit.ReadNativeCandidates(request);
        return candidates.IsSuccess
            ? Decide(request, candidates.Value!)
            : candidates.MapError<KnnProfileRouteDecision>();
    }

    // A pure reduction over actual learned candidates also permits small numeric boundary tests.
    internal static OperationResult<KnnProfileRouteDecision> Decide(string request,
        IReadOnlyList<TransformerKnnNativeCandidate<string>> candidates)
    {
        if (candidates is null || candidates.Any(row => row is null || string.IsNullOrWhiteSpace(row.Output) ||
                string.IsNullOrWhiteSpace(row.ExampleId) || !double.IsFinite(row.NativeScore)))
            return OperationResult<KnnProfileRouteDecision>.Fail("Invalid native profile candidates.", "KNN_PROFILE_CANDIDATES_INVALID");
        // Sorting first gives exact score maxima and deterministic ExampleId ties within and across profiles.
        var ordered = candidates.OrderByDescending(row => row.NativeScore)
            .ThenBy(row => row.ExampleId, StringComparer.Ordinal)
            .DistinctBy(row => row.Output, StringComparer.Ordinal).ToArray();
        var top = ordered.FirstOrDefault();
        var second = ordered.Skip(1).FirstOrDefault();
        var score = top?.NativeScore ?? 0;
        var margin = score - (second?.NativeScore ?? 0);
        var profile = top?.Output ?? Clarify;
        var scores = new ReadOnlyDictionary<string, double>(ordered.ToDictionary(row => row.Output,
            row => row.NativeScore, StringComparer.Ordinal));
        return OperationResult<KnnProfileRouteDecision>.Ok(new(profile, score, second?.Output,
            second?.NativeScore ?? 0, margin, top is not null && profile != Clarify &&
            score >= MinimumScore && margin >= MinimumMargin, ExtractPayload(request), scores));
    }

    // Preserve every payload byte after the first literal delimiter, including whitespace.
    public static string ExtractPayload(string request)
    {
        var text = request ?? string.Empty;
        var delimiter = text.IndexOf(": ", StringComparison.Ordinal);
        return delimiter < 0 ? text : text[(delimiter + 2)..];
    }
}
