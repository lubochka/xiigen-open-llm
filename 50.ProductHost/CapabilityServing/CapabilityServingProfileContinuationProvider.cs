// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProductHost.CapabilityServing;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;

public sealed partial class CapabilityServingCompositionRoot
{
    // The product provider of the routing request for an ORDINARY teaching session.
    //
    // Why this is needed, in human terms. An ordinary session is already able to bring the next lesson to the
    // unit chosen by the trained router, but there was nothing in the product to switch this ability
    // on with: only the acceptance assembled a routing request. Here it is assembled from the same explicit
    // opt-in setting that serving already uses, and by the same admission rules.
    //
    // What this IS at the level of design. It is a DETERMINISTIC LINKAGE (deterministic
    // plumbing): it reads the permitted setting, compares it with the already validated snapshot and opens
    // an ordinary session. The profile bindings are assembled by the session itself on top of the owners IT restored.
    //
    // What this is NOT, stated directly:
    //   * this is NOT a second setting format and NOT a second parsing: the existing
    //     `--capability-profile-routes-json` and its parsed value are used;
    //   * this is NOT a second router, NOT a second output ledger and NOT a second address source:
    //     the session connects the address source exactly once, as before;
    //   * this is NOT a weakening of the admission: the scenario permission is taken from the same snapshot
    //     validation as in serving, and the signatures and the actual state are compared by the same verified
    //     binding factory inside the session;
    //   * there is NO training here and NO manifest writing, and not a single threshold is computed;
    //   * this is NOT the serving path: serving stays read-only, while here
    //     an ordinary teaching session is opened, for which training is permitted.

    // The setting is named, but it contains more than one route: an ordinary session has one address source.
    public const string SingleRouteRequiredErrorCode = "CAPABILITY_CONTINUATION_SINGLE_ROUTE_REQUIRED";

    // The routing setting did not pass the same admission rules as in serving.
    public const string RouteConfigurationInvalidErrorCode = "CAPABILITY_CONTINUATION_ROUTE_CONFIGURATION_INVALID";

    // A mandatory precondition of opening is missing.
    public const string ContinuationPreconditionRequiredErrorCode = "CAPABILITY_CONTINUATION_PRECONDITION_REQUIRED";

    // Open an ordinary teaching session; with a permitted setting, at once with trained routing.
    //
    // Without a routing setting the session is opened by the former line: neither a refusal nor a change
    // of behaviour. With the setting the routing request is formed here, in the product.
    public static OperationResult<TeachingSession> OpenOrdinaryContinuationSession(
        CapabilityServingHostConfiguration configuration,
        ISessionStorage storage,
        ILogicalCapabilityTrainingAdmissionAuthority admissionAuthority,
        LogicalCapabilityReplayVerificationCapability replayVerificationCapability)
    {
        // Without the configuration, the session storage, the admission provider or the verifier there is nothing to open.
        if (configuration is null || storage is null || admissionAuthority is null ||
            replayVerificationCapability is null)
            return OperationResult<TeachingSession>.Fail(
                "Для открытия обычного сеанса нужны настройка, хранилище, поставщик допуска и проверяющий.",
                ContinuationPreconditionRequiredErrorCode);

        // The snapshot is read by the regular registry loader and not by a file parser of our own.
        var loaded = TeachingRegistryPersistence.Load(configuration.SnapshotPath);

        // A load failure keeps ITS OWN code: the loader named it, and carrying the code over is honest.
        if (!loaded.IsSuccess)
            return loaded.MapError<TeachingSession>();

        // But "there is no snapshot yet" is a SUCCESS with the value null, a regular state of the first row.
        // A successful result has an empty message and an empty code, so it must not be carried over as a refusal:
        // that would give a refusal with an EMPTY code. This is a named precondition, not a read error.
        if (loaded.Value is null)
            return OperationResult<TeachingSession>.Fail(
                "Снимок реестра ещё не сохранён: продолжать обычный сеанс с маршрутизацией нечем.",
                ContinuationPreconditionRequiredErrorCode);

        // The same snapshot from which the session will be restored further on.
        var snapshot = loaded.Value;

        // The same admission of signed capabilities as in serving: the scenario permissions
        // are taken from it. The strict serving check of the units and the FLOWS must not be applied here:
        // an ordinary teaching session keeps base flows in its snapshot, whose phase,
        // substage and task kind fields are empty by design (for example, the phase transition flow), and
        // that check would legitimately reject the snapshot right after it was regularly saved. The admission
        // rules of the capabilities themselves stay the same and are not weakened in a single comparison.
        var validation = AdmitSignedCapabilities(configuration, snapshot);
        if (!validation.IsSuccess || validation.Value is null)
            return validation.MapError<TeachingSession>();

        // The permitted scenarios of this snapshot. Not a single name outside this table will become a route.
        var authorized = validation.Value;

        // The routing setting is not named: the former opening line without a change of behaviour.
        if (configuration.ProfileRoutes is null || configuration.ProfileRoutes.Count == 0)
            return TeachingSessionBuilder.Open(
                storage,
                snapshot.BundleId,
                configuration.CheckpointRoot,
                configuration.SnapshotPath,
                admissionAuthority,
                replayVerificationCapability);

        // An ordinary session has exactly one address source, so there is exactly one route too.
        if (configuration.ProfileRoutes.Count != 1)
            return OperationResult<TeachingSession>.Fail(
                "Обычный сеанс принимает ровно один маршрут обученного выбора профиля.",
                SingleRouteRequiredErrorCode);

        // The only named route of the setting.
        var route = configuration.ProfileRoutes[0];

        // The router's scenario must be an identity and must be permitted by this snapshot.
        if (route is null || !IsSafeIdentity(route.ScenarioId) ||
            !authorized.ContainsKey(route.ScenarioId) ||
            route.Profiles is null || route.Profiles.Count == 0 ||
            route.Profiles.Count > MaximumRegistryEntries)
            return InvalidContinuationRoute();

        // The profile assignments are carried over into the request one by one, with the same admission rules.
        var targets = new List<KnnProfileRouteTarget>(route.Profiles.Count);

        // A repeat of a profile in one route is forbidden: otherwise the output address would become ambiguous.
        var seenProfiles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var target in route.Profiles)
        {
            // An empty assignment, service names, a scenario that is not permitted, the scenario of the
            // router itself and a repeated profile are rejected BEFORE the session is opened.
            if (target is null || !IsSafeIdentity(target.Profile) ||
                target.Profile is "ROUTER" or KnnProfileRouter.Clarify ||
                !IsSafeIdentity(target.ScenarioId) ||
                !IsSafeIdentity(target.ModelKind) || !IsSafeIdentity(target.FeatureSchema) ||
                !authorized.ContainsKey(target.ScenarioId) ||
                target.ScenarioId == route.ScenarioId ||
                !seenProfiles.Add(target.Profile))
                return InvalidContinuationRoute();

            // The setting must agree with the SIGNED manifest: the scenario that
            // it names must be the very capability whose domain tag is this
            // profile. Otherwise the setting would sign one owner with the name of another.
            //
            // What this comparison closes and what it does not. It closes the agreement of the profile and
            // the scenario IN THE SETTING: we take the tag not from the setting but from the admitted manifest.
            // It does NOT close the unambiguity of the tag itself and must not: that comparison lives at the seam
            // of the routing assembly (`KnnProfileRoutedOwnerContinuation.Build`), because that
            // entry has two product callers, and the rule must apply to both.
            if (!authorized.TryGetValue(target.ScenarioId, out var boundCapability) ||
                boundCapability is null ||
                !string.Equals(boundCapability.DomainTag, target.Profile, StringComparison.Ordinal))
                return InvalidContinuationRoute();

            // The assignment is carried over one to one: the model kind and the input representation are not substituted.
            targets.Add(new KnnProfileRouteTarget(
                target.Profile,
                target.ScenarioId,
                target.ModelKind,
                target.FeatureSchema));
        }

        // The product routing request is assembled here, from the permitted setting.
        var request = new KnnProfileRouteRequest(route.ScenarioId, targets);

        // The session is opened by the product entry and itself assembles the bindings on top of ITS OWN owners.
        return TeachingSessionBuilder.OpenWithProfileRouting(
            storage,
            snapshot.BundleId,
            configuration.CheckpointRoot,
            configuration.SnapshotPath,
            admissionAuthority,
            replayVerificationCapability,
            request);
    }

    // An unusable routing setting is named by one code before the session is opened.
    private static OperationResult<TeachingSession> InvalidContinuationRoute()
        => OperationResult<TeachingSession>.Fail(
            "Настройка обученной маршрутизации не совпадает с разрешёнными способностями снимка.",
            RouteConfigurationInvalidErrorCode);
}
