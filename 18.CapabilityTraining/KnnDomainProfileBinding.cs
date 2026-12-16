// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;

// Only the verified factory can create this immutable connection to a restored native owner.
public sealed class KnnDomainProfileBinding
{
    internal KnnDomainProfileBinding(string profile, string scenarioId, string unitId,
        string unitRole, string contentIdentity, TransformerEmbeddingKnnLogicalUnit<string> unit)
    {
        Profile = profile;
        ScenarioId = scenarioId;
        UnitId = unitId;
        // The role comes from the same signature-verified manifest as every other identity here.
        UnitRole = unitRole;
        ContentIdentity = contentIdentity;
        Unit = unit;
    }

    public string Profile { get; }
    public string ScenarioId { get; }
    public string UnitId { get; }
    // The ordinary delivery ledger compares this role against the live registry record itself.
    public string UnitRole { get; }
    public string ContentIdentity { get; }
    internal TransformerEmbeddingKnnLogicalUnit<string> Unit { get; }

    // The ordinary lesson/correction path receives the same verified owner object, not a copy.
    //
    // Why this accessor exists. Ordinary continuation addresses its lesson by the OBJECT that
    // answered: the delivery ledger refuses any object that is not the one registered under this
    // identity. Without this accessor no product caller could hand the router-selected owner to
    // that ordinary path, so a learned profile choice could never receive its next lesson.
    //
    // What it does NOT do. It does not re-verify, relabel, or widen anything: this binding can be
    // created only by the verified factory below, so exposing its owner cannot bypass the signed
    // manifest, the model/tokenizer content identity, or the live graph/catalogue/corpus match.
    // It also grants no authorization: the caller's own scenario permission check still applies.
    public ILogicalUnit<string, string> OrdinaryDeliveryUnit => Unit;
}

// This factory is used after the ordinary verified loader, never as an alternative artifact loader.
internal sealed class KnnDomainModelFactory
{
    internal const string ModelKind = TeachingRegistrySnapshotKinds.GeneratedCapabilityUnit;
    internal const string InvalidBinding = "KNN_DOMAIN_PROFILE_BINDING_INVALID";
    private readonly Dictionary<string, KnnDomainProfileBinding> _cache = new(StringComparer.Ordinal);

    internal OperationResult<KnnDomainProfileBinding> BindVerifiedRestored(string profile,
        string modelKind, string featureSchema, GeneratedCapabilityCheckpointManifest manifest,
        TransformerEmbeddingKnnLogicalUnit<string> unit,
        LogicalCapabilityReplayVerificationCapability verifier)
    {
        // Neither a binding label nor a path is allowed to relabel the state loaded from its signed manifest.
        if (manifest is null || unit is null || verifier is null || modelKind != ModelKind ||
            profile != manifest.DomainTag || profile != unit.DomainProfile ||
            manifest.SchemaVersion != GeneratedCapabilityCheckpointManifest.ConfiguredSchemaVersion ||
            manifest.StoredKnnState is not { } state || state.Catalogue.Profile != profile ||
            featureSchema != state.FeatureSchema || featureSchema != unit.FeatureSchema ||
            featureSchema != TransformerKnnStoredStateCodec.OriginalTextFeatureSchema ||
            manifest.ExecutableManifestAttestation is null || manifest.ReplayAttestation is null)
            return Refuse();
        var digest = GeneratedCapabilityExecutableManifestProjector.ProjectSha256(manifest,
            manifest.TokenizerSha256, manifest.PolicyCheckpointSha256);
        if (!digest.IsSuccess || digest.Value is null)
            return Refuse();
        var verified = verifier.VerifyExecutableManifest(digest.Value, manifest.ReplayAttestation,
            manifest.ExecutableManifestAttestation);
        if (!verified.IsSuccess || !verified.Value)
            return Refuse();
        // Compare the actual restored graph/catalogue and ordered owned corpus, not only metadata names.
        var liveState = unit.CaptureStoredState();
        var liveCorpus = GeneratedCapabilityKnnCorpusProjector.Project(unit.CaptureServingCorpus());
        if (!liveState.IsSuccess || liveState.Value?.Sha256 != state.Sha256 ||
            !liveCorpus.IsSuccess || liveCorpus.Value?.Sha256 != manifest.KnnCorpusSha256)
            return Refuse();
        var identity = ContentKey(manifest, modelKind);
        // Include execution identity to avoid reusing a different unit/flow even for identical content.
        var cacheKey = identity + ":" + manifest.UnitId + ":" + manifest.ScenarioId;
        if (_cache.TryGetValue(cacheKey, out var cached))
            return OperationResult<KnnDomainProfileBinding>.Ok(cached);
        // The role is carried from the verified manifest so ordinary continuation can address it.
        var binding = new KnnDomainProfileBinding(profile, manifest.ScenarioId, manifest.UnitId,
            manifest.UnitRole, identity, unit);
        _cache.Add(cacheKey, binding);
        return OperationResult<KnnDomainProfileBinding>.Ok(binding);
    }

    // State digest binds graph and every principle ID/version/weight/order/settings; paths are not content.
    internal static string ContentKey(GeneratedCapabilityCheckpointManifest manifest, string modelKind)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            manifest.DomainTag, ModelKind = modelKind, manifest.SchemaVersion,
            manifest.PolicyCheckpointSha256, manifest.TokenizerSha256, manifest.KnnCorpusSha256,
            State = manifest.StoredKnnState?.Sha256, manifest.VocabSize, manifest.ContextLen,
            manifest.HiddenDim, manifest.NumLayers, manifest.NumHeads, manifest.NumKvHeads,
            manifest.FfnHiddenDim, manifest.RopeTheta, manifest.RmsNormEps,
            manifest.LoraRank, manifest.LoraAlpha, manifest.LoraDropout, manifest.LoraTargetModules
        }))).ToLowerInvariant();

    private static OperationResult<KnnDomainProfileBinding> Refuse()
        => OperationResult<KnnDomainProfileBinding>.Fail("Profile does not match its verified restored state.", InvalidBinding);
}
