// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;

// Wire values are validated and copied before they become an executable catalogue.
public sealed record KnnTimeFrameConfiguration(
    string PrefixMarker, string[] Habitual, string[] Past, string[] Future, string[] Negations);

// Version one fixes these parsing parameters; none may be inferred from missing JSON.
public sealed record KnnPredecessorStageConfiguration(string CompletedField, string EmptyValue, int TailLength);

// Order and the admitted descriptor belong to the saved executable identity.
public sealed record KnnCandidatePrincipleConfiguration(
    int Order, KnnCandidatePrincipleDescriptor Descriptor, string Function,
    KnnTimeFrameConfiguration? TimeFrame, KnnPredecessorStageConfiguration? PredecessorStage);

// The digest covers the complete typed payload, including function parameters and order.
public sealed record KnnCandidateCatalogueConfiguration(
    int SchemaVersion, string Profile, KnnCandidatePrincipleConfiguration[] Principles, string Sha256);

// This resolver is deliberately closed: a custom callback cannot impersonate a built-in by ID.
internal static class KnnCandidateCatalogueCodec
{
    internal const string InvalidConfiguration = "INVALID_PRINCIPLE_CATALOGUE_CONFIGURATION";
    internal const string UnsupportedConfiguration = "UNSUPPORTED_PRINCIPLE_CATALOGUE_MODE";

    internal static OperationResult<KnnCandidateCatalogueConfiguration> Capture(KnnCandidatePrincipleCatalog catalog)
    {
        // Read the frozen descriptor beside the callback, never the callback's live Descriptor.
        var rows = new List<KnnCandidatePrincipleConfiguration>();
        foreach (var entry in catalog.Principles)
        {
            // Only sealed native implementations have a complete known parameter contract.
            var row = entry.Principle switch
            {
                KnnTimeFrameCandidatePrinciple time => new KnnCandidatePrincipleConfiguration(
                    rows.Count, entry.Descriptor, "time-frame", time.CaptureParameters(), null),
                KnnOrchestrationPredecessorStageCandidatePrinciple => new KnnCandidatePrincipleConfiguration(
                    rows.Count, entry.Descriptor, "predecessor-stage", null, new("completed", "пусто", 2)),
                _ => null
            };
            // A callback with unknown state is refused instead of silently disappearing at load.
            if (row is null)
                return OperationResult<KnnCandidateCatalogueConfiguration>.Fail(
                    "The candidate callback has no registered persistent configuration.", UnsupportedConfiguration);
            rows.Add(row);
        }
        // Hash a fixed schema with an empty digest field to avoid a self-referential identity.
        var configuration = new KnnCandidateCatalogueConfiguration(1, catalog.Profile, [.. rows], string.Empty);
        configuration = configuration with { Sha256 = Digest(configuration) };
        // Capture and restore use one validation contract.
        var checkedConfiguration = Restore(configuration);
        return checkedConfiguration.IsSuccess
            ? OperationResult<KnnCandidateCatalogueConfiguration>.Ok(configuration)
            : checkedConfiguration.MapError<KnnCandidateCatalogueConfiguration>();
    }

    internal static string Digest(KnnCandidateCatalogueConfiguration configuration)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            configuration with { Sha256 = string.Empty }))).ToLowerInvariant();

    internal static OperationResult<KnnCandidatePrincipleCatalog> Restore(KnnCandidateCatalogueConfiguration? configuration)
    {
        // Missing settings and unknown versions are never interpreted as defaults.
        if (configuration is null || configuration.SchemaVersion != 1 ||
            string.IsNullOrWhiteSpace(configuration.Profile) || configuration.Principles is null ||
            configuration.Principles.Length > 64 ||
            !string.Equals(configuration.Sha256, Digest(configuration), StringComparison.Ordinal))
            return Refuse("Catalogue settings are missing, unsupported or corrupt.");
        var entries = new List<KnnAdmittedPrinciple>();
        string? previousId = null;
        foreach (var row in configuration.Principles)
        {
            // Preserve the canonical admitted order and every bounded descriptor field.
            var descriptor = row?.Descriptor;
            if (row is null || row.Order != entries.Count || descriptor is null ||
                string.IsNullOrWhiteSpace(descriptor.Id) ||
                descriptor.Version != KnnCandidatePrincipleCatalog.SupportedVersion ||
                descriptor.Scope != KnnCandidatePrincipleCatalog.SupportedScope ||
                descriptor.Profile != configuration.Profile ||
                !double.IsFinite(descriptor.Weight) || descriptor.Weight < 0 || descriptor.Weight > 1 ||
                (previousId is not null && StringComparer.Ordinal.Compare(previousId, descriptor.Id) >= 0))
                return Refuse("The admitted descriptor or order is invalid.");
            IKnnCandidatePrinciple principle;
            if (row.Function == "time-frame" && row.PredecessorStage is null && row.TimeFrame is { } time &&
                time.PrefixMarker is not null && ValidWords(time.Habitual) && ValidWords(time.Past) &&
                ValidWords(time.Future) && ValidWords(time.Negations) &&
                descriptor.Id == configuration.Profile.ToLowerInvariant() + ".time-frame")
            {
                // The native constructor takes its own copies of all four stored tables.
                principle = new KnnTimeFrameCandidatePrinciple(configuration.Profile, time.PrefixMarker,
                    time.Habitual, time.Past, time.Future, time.Negations);
            }
            else if (row.Function == "predecessor-stage" && row.TimeFrame is null &&
                row.PredecessorStage is { CompletedField: "completed", EmptyValue: "пусто", TailLength: 2 } &&
                descriptor.Id == "or.predecessor-stage")
            {
                // The known v1 implementation owns exactly these explicit parsing constants.
                principle = new KnnOrchestrationPredecessorStageCandidatePrinciple(configuration.Profile);
            }
            else
                return Refuse("The function version or its complete parameters are not registered.");
            // Ranking uses the saved admitted weight, not the built-in constructor's default weight.
            entries.Add(new KnnAdmittedPrinciple(principle, descriptor with { }));
            previousId = descriptor.Id;
        }
        return OperationResult<KnnCandidatePrincipleCatalog>.Ok(
            KnnCandidatePrincipleCatalog.FromRestoredEntries(configuration.Profile, [.. entries]));
    }

    private static bool ValidWords(string[]? words)
        // Empty tables are explicit valid settings; absent tables are not.
        => words is not null && words.Length <= 1024 && words.All(word => word is not null && word.Length <= 16384);

    private static OperationResult<KnnCandidatePrincipleCatalog> Refuse(string message)
        => OperationResult<KnnCandidatePrincipleCatalog>.Fail(message, InvalidConfiguration);
}
