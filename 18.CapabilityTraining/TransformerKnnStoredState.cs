// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using VectorSearch;

// The graph is the native HNSW representation, not a recipe for rebuilding it.
public sealed record TransformerKnnStoredState(
    int SchemaVersion, string FeatureSchema, string AnswerPolicy, int EmbeddingMaximumLength,
    int VectorDimensions, int TokenizerVocabularySize, KnnCandidateCatalogueConfiguration Catalogue,
    string IndexJson, string IndexSha256, string Sha256);

// Publication and loading share the same complete state validation.
internal static class TransformerKnnStoredStateCodec
{
    internal const string InvalidState = "TRANSFORMER_KNN_STORED_STATE_INVALID";
    internal const string FeatureSchema = "transformer-embedding-bm25-pattern/v1";
    internal const string OriginalTextFeatureSchema = "transformer-embedding-bm25-pattern/original-text/v1";

    // The saved input contract is explicit; missing or future values never choose a default.
    internal static bool IsKnownFeatureSchema(string? schema)
        => schema is FeatureSchema or OriginalTextFeatureSchema;

    internal static string Digest(TransformerKnnStoredState state)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            state with { Sha256 = string.Empty }))).ToLowerInvariant();

    internal static string IndexDigest(string json)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();

    // Snapshot the typed wire arrays whenever a manifest crosses an ownership boundary.
    internal static TransformerKnnStoredState? Snapshot(TransformerKnnStoredState? state)
        => state is null ? null : JsonSerializer.Deserialize<TransformerKnnStoredState>(JsonSerializer.Serialize(state));

    internal static OperationResult<(HnswIndex Index, KnnCandidatePrincipleCatalog Catalogue)> Load(
        TransformerKnnStoredState? state, string profile, int dimensions, int contextLength,
        IReadOnlyList<string> exampleIds)
    {
        try
        {
            // Every effective setting is explicit; older empty manifests take their separate legacy path.
            if (state is null || state.SchemaVersion != 1 || !IsKnownFeatureSchema(state.FeatureSchema) ||
                state.AnswerPolicy != "known-immutable" || state.EmbeddingMaximumLength != Math.Min(64, contextLength) ||
                state.VectorDimensions != dimensions || state.TokenizerVocabularySize <= 0 ||
                state.Catalogue is null || state.Catalogue.Profile != profile ||
                state.IndexJson is null || state.IndexJson.Length > TeachingRegistryPersistence.MaximumManifestBytes ||
                !string.Equals(state.IndexSha256, IndexDigest(state.IndexJson), StringComparison.Ordinal) ||
                !string.Equals(state.Sha256, Digest(state), StringComparison.Ordinal))
                return Refuse("The stored retrieval settings or digest are invalid.");
            var catalogue = KnnCandidateCatalogueCodec.Restore(state.Catalogue);
            if (!catalogue.IsSuccess || catalogue.Value is null)
                return catalogue.MapError<(HnswIndex, KnnCandidatePrincipleCatalog)>();
            // Native LoadJson checks the graph; no Add, embedding, or Train is called.
            var index = HnswIndex.LoadJson(state.IndexJson);
            if (!index.MatchesCorpus(exampleIds, dimensions))
                return Refuse("The stored graph does not belong to this ordered corpus and encoder.");
            return OperationResult<(HnswIndex, KnnCandidatePrincipleCatalog)>.Ok((index, catalogue.Value));
        }
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return Refuse("The stored native graph or catalogue could not be loaded.");
        }
    }

    private static OperationResult<(HnswIndex, KnnCandidatePrincipleCatalog)> Refuse(string message)
        => OperationResult<(HnswIndex, KnnCandidatePrincipleCatalog)>.Fail(message, InvalidState);

    // Called by real publication producers before executable hashing and sealing.
    internal static OperationResult<GeneratedCapabilityCheckpointManifest> BindForPublication(
        GeneratedCapabilityCheckpointManifest manifest, TransformerEmbeddingKnnLogicalUnit<string> unit)
    {
        // Legacy empty mode retains its schema and exact executable bytes.
        if (unit.CandidatePrincipleCount == 0 && manifest.StoredKnnState is null &&
            unit.FeatureSchema == FeatureSchema)
            return OperationResult<GeneratedCapabilityCheckpointManifest>.Ok(manifest);
        var captured = unit.CaptureStoredState();
        if (!captured.IsSuccess || captured.Value is null)
            return captured.MapError<GeneratedCapabilityCheckpointManifest>();
        return OperationResult<GeneratedCapabilityCheckpointManifest>.Ok(manifest with
        {
            SchemaVersion = GeneratedCapabilityCheckpointManifest.ConfiguredSchemaVersion,
            StoredKnnState = captured.Value,
            ExecutableManifestAttestation = null
        });
    }
}
