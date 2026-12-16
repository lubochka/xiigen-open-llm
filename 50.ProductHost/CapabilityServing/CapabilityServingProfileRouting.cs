// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProductHost.CapabilityServing;

using System.Collections.ObjectModel;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// Server configuration authorizes identities; the request supplies neither profile nor expected answer.
public sealed record CapabilityServingProfileTarget(string Profile, string ScenarioId, string ModelKind, string FeatureSchema);
public sealed record CapabilityServingProfileRouteConfiguration(string ScenarioId, IReadOnlyList<CapabilityServingProfileTarget> Profiles);

public sealed partial class CapabilityServingCompositionRoot
{
    private sealed record ProfileRoute(KnnProfileRouter Router,
        IReadOnlyDictionary<string, KnnDomainProfileBinding> Bindings);

    // Capture the opt-in table once against the already verified ordinary session and signed manifests.
    private static OperationResult<IReadOnlyDictionary<string, ProfileRoute>> BuildProfileRoutes(
        CapabilityServingHostConfiguration configuration, TeachingRegistrySnapshot snapshot,
        InMemoryLogicalUnitRegistry units, IReadOnlyDictionary<string, CapabilityServingAuthorizedBinding> authorized,
        LogicalCapabilityReplayVerificationCapability? verifier)
    {
        var routes = new Dictionary<string, ProfileRoute>(StringComparer.Ordinal);
        if (configuration.ProfileRoutes is null || configuration.ProfileRoutes.Count == 0)
            return OperationResult<IReadOnlyDictionary<string, ProfileRoute>>.Ok(routes);
        if (verifier is null || configuration.ProfileRoutes.Count > MaximumRegistryEntries)
            return InvalidProfileRoutes();
        var factory = new KnnDomainModelFactory();
        foreach (var route in configuration.ProfileRoutes)
        {
            if (route is null || !IsSafeIdentity(route.ScenarioId) || !authorized.ContainsKey(route.ScenarioId) ||
                route.Profiles is null || route.Profiles.Count == 0 || route.Profiles.Count > MaximumRegistryEntries ||
                routes.ContainsKey(route.ScenarioId))
                return InvalidProfileRoutes();
            var routerManifest = snapshot.GeneratedCapabilities.Single(item => item.ScenarioId == route.ScenarioId);
            var routerUnit = units.ResolveLatestById<string, string>(routerManifest.UnitId);
            if (!routerUnit.IsSuccess || routerUnit.Value?.Unit is not TransformerEmbeddingKnnLogicalUnit<string> nativeRouter ||
                nativeRouter.CandidatePrincipleCount != 0)
                return InvalidProfileRoutes();
            var routerBinding = factory.BindVerifiedRestored("ROUTER", KnnDomainModelFactory.ModelKind,
                TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, routerManifest, nativeRouter, verifier);
            if (!routerBinding.IsSuccess)
                return routerBinding.MapError<IReadOnlyDictionary<string, ProfileRoute>>();
            var bindings = new Dictionary<string, KnnDomainProfileBinding>(StringComparer.Ordinal);
            foreach (var target in route.Profiles)
            {
                if (target is null || !IsSafeIdentity(target.Profile) || target.Profile is "ROUTER" or KnnProfileRouter.Clarify ||
                    !IsSafeIdentity(target.ScenarioId) || !authorized.ContainsKey(target.ScenarioId) ||
                    target.ScenarioId == route.ScenarioId || bindings.ContainsKey(target.Profile))
                    return InvalidProfileRoutes();
                var manifest = snapshot.GeneratedCapabilities.Single(item => item.ScenarioId == target.ScenarioId);
                var resolved = units.ResolveLatestById<string, string>(manifest.UnitId);
                if (!resolved.IsSuccess || resolved.Value?.Unit is not TransformerEmbeddingKnnLogicalUnit<string> native)
                    return InvalidProfileRoutes();
                var bound = factory.BindVerifiedRestored(target.Profile, target.ModelKind, target.FeatureSchema, manifest, native, verifier);
                if (!bound.IsSuccess || bound.Value is null)
                    return bound.MapError<IReadOnlyDictionary<string, ProfileRoute>>();
                bindings.Add(target.Profile, bound.Value);
            }
            routes.Add(route.ScenarioId, new(new KnnProfileRouter(nativeRouter),
                new ReadOnlyDictionary<string, KnnDomainProfileBinding>(bindings)));
        }
        return OperationResult<IReadOnlyDictionary<string, ProfileRoute>>.Ok(
            new ReadOnlyDictionary<string, ProfileRoute>(routes));
    }

    private static OperationResult<IReadOnlyDictionary<string, ProfileRoute>> InvalidProfileRoutes()
        => OperationResult<IReadOnlyDictionary<string, ProfileRoute>>.Fail(
            "Profile routing configuration does not match authorized capabilities.", "CAPABILITY_SERVING_PROFILE_CONFIGURATION_INVALID");
}
