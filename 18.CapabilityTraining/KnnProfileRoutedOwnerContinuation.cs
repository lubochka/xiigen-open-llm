// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Collections.ObjectModel;
using AgentInfrastructure;

// A narrow named path from the trained profile choice to the ordinary address of the next lesson.
//
// Why this is needed, in human terms. The trained profile router already chooses the owner for
// READING: its answer goes to the user. But the ordinary training path addresses a lesson by the output
// record, and the output record took the recipient from the answer producer, not from the trained choice.
// Therefore the next lesson or a confirmed correction could not get exactly into the unit
// that the router chose, and after a regular load there was nothing that could read
// the corrected answer. This path gives the ordinary output ledger exactly the same verified owner object
// that the trained router chose.
//
// What this IS in terms of architecture level. This is a DETERMINISTIC LINKAGE (deterministic plumbing)
// inside the already permitted path of units: it reads the trained decision, finds the already verified
// binding and names the output address. Training is done by the native training of the retrieval memory beyond
// the boundary of the correction writer, publication by the regular version registration in the unit registry.
//
// What this is NOT, stated directly:
//   * this is NOT a second router and NOT a second profile selector: the decision comes entirely from
//     the trained memory through KnnProfileRouter, and not a single threshold is recomputed here;
//   * this is NOT an alternative artifact loader: the binding is created only by the verified
//     factory KnnDomainModelFactory, and here it is merely read; not a single signature and not a single
//     comparison of the actual state is weakened here or repeated by rules of its own;
//   * this is NOT a trainable link: this linkage learns not a single weight and not a single preference
//     counter;
//   * this is NOT training and NOT publication: neither Train nor a manifest write is called here;
//   * this is NOT a right of execution: scenario permission is checked by its own caller, and
//     a trained profile label does not become such permission.
//
// The limit of generality, stated directly. The owner's family does not change here: the binding yields the
// same ordinary transformer-based owner with which the verified factory created it. The general nearest-neighbour
// block is not passed off as a continuation of a transformer, and vice versa: further on the writer
// fork will itself send the transformer to its narrow writer, and a real nearest-neighbour
// block to the former general one. The model, the vocabulary, the input representation, the function set and the
// answer ownership policy stay the same, because the same owner object is continued.

// The address of an ordinary output for the owner chosen by the trained profile router.
//
// Why all the fields at once. The ordinary output ledger requires both the owner object itself and its three
// identities: the object tells apart two owners with the same role, while the ledger compares the identities with
// the live registry entry. The useful part of the request is given as a separate field: it is exactly what the owner
// saw as its input, and it is exactly what becomes the input of the former training example on a correction.
public sealed record KnnProfileRoutedOwner(
    // The router's trained decision in full: the top profile, its score, the second profile and the margin.
    KnnProfileRouteDecision Decision,
    // The verified binding of the chosen profile, created by the verified factory.
    KnnDomainProfileBinding Binding,
    // The same owner object that is registered in the unit registry.
    ILogicalUnit<string, string> SelectedUnit,
    // The unit identity of the chosen owner.
    string UnitId,
    // The role of the chosen owner: its place in the registry.
    string UnitRole,
    // The domain of the chosen owner. For a profile binding this is the same profile.
    string DomainTag,
    // The useful part of the request after the first literal separator, without trimming spaces.
    string DomainPayload);

// The assignment of one profile to one saved scenario. The same form that serving already
// uses: the profile name, its scenario, the model kind and the signed input representation.
public sealed record KnnProfileRouteTarget(string Profile, string ScenarioId, string ModelKind, string FeatureSchema);

// The request to assemble trained routing for ONE session: the router's scenario and its profiles.
//
// Why it is a separate record. The bindings must be created on top of the owner objects
// that EXACTLY THIS session restored: an ordinary output compares the object by reference, and a binding
// assembled over a foreign registry cannot become an output address. Therefore the session receives not a ready
// table but a request, and assembles its own table itself, with the verified factory, without a second loader.
public sealed record KnnProfileRouteRequest(string RouterScenarioId, IReadOnlyList<KnnProfileRouteTarget> Profiles);

// The linkage of the trained profile choice with the ordinary output address.
public sealed class KnnProfileRoutedOwnerContinuation
{
    // Refusal codes of this path. Each one names exactly one reason, and all of them fire BEFORE Train.
    //
    // A precondition is missing: there is no router, no binding table or no request.
    public const string PreconditionRequiredErrorCode = "KNN_PROFILE_ROUTED_CONTINUATION_PRECONDITION_REQUIRED";

    // The trained decision did not choose a profile: a low score, a small margin or a request for clarification.
    public const string ProfileNotSelectedErrorCode = "KNN_PROFILE_ROUTED_CONTINUATION_PROFILE_NOT_SELECTED";

    // The chosen profile has no verified binding in this table.
    public const string ProfileNotBoundErrorCode = "KNN_PROFILE_ROUTED_CONTINUATION_PROFILE_NOT_BOUND";

    // The binding did not yield an owner object: there is nothing to continue, and an address is not invented.
    public const string OwnerNotContinuableErrorCode = "KNN_PROFILE_ROUTED_CONTINUATION_OWNER_NOT_CONTINUABLE";

    // The routing assembly request is incomplete or names an inadmissible profile assignment.
    public const string RouteRequestInvalidErrorCode = "KNN_PROFILE_ROUTED_CONTINUATION_ROUTE_REQUEST_INVALID";

    // The named scenario was not restored by this session, so there is nothing to bind.
    public const string RouteScenarioNotRestoredErrorCode = "KNN_PROFILE_ROUTED_CONTINUATION_ROUTE_SCENARIO_NOT_RESTORED";

    // More than one signed capability of the snapshot carries the profile's domain tag: the trained choice
    // states the address BY THE TAG, so such a tag does not name the owner unambiguously.
    public const string ProfileDomainAmbiguousErrorCode =
        "KNN_PROFILE_ROUTED_CONTINUATION_PROFILE_DOMAIN_AMBIGUOUS";

    // Defence-in-depth guards transferred from the former path in the serving host.
    //
    // Why they are here. Today only acceptance tests form the routing request, and the strictness of identities
    // changes nothing. It will be needed exactly when the request starts coming from the product, from
    // an external provider: an identity with a control character, with an inner space or of unbounded
    // length, and an assignment list without a limit, are input that must be refused before any binding.
    //
    // The maximum length of one identity. The same as on the former path.
    public const int MaximumIdentityLength = 256;

    // The maximum number of profile assignments in one request. The same as on the former path.
    public const int MaximumProfileTargets = 256;

    // The trained profile router. A null value gives a named refusal, not an invented choice.
    private readonly KnnProfileRouter? _router;

    // An immutable table of verified bindings by profile name, assembled by a verified start.
    private readonly IReadOnlyDictionary<string, KnnDomainProfileBinding>? _bindings;

    // The linkage holds exactly what the verified start gave it, and creates nothing itself.
    //
    // Null inputs are NOT turned into an exception here: the card requires a named refusal before
    // native training, so a missing precondition is named by a code at the choice itself.
    public KnnProfileRoutedOwnerContinuation(
        KnnProfileRouter? router,
        IReadOnlyDictionary<string, KnnDomainProfileBinding>? bindings)
    {
        // The router is stored as is: it must not be replaced by a second selector.
        _router = router;

        // The binding table is stored as is: it must not be rebuilt by rules of our own.
        _bindings = bindings;
    }

    // Name the address of an ordinary output for the owner chosen by the trained router.
    public OperationResult<KnnProfileRoutedOwner> SelectOwnerForContinuation(string? request)
    {
        // Without a router, without a binding table and without a request there is nothing to choose: a refusal before Train.
        if (_router is null || _bindings is null || _bindings.Count == 0 || string.IsNullOrWhiteSpace(request))
            return OperationResult<KnnProfileRoutedOwner>.Fail(
                "Для обычного продолжения выбранного профиля нужны обученный маршрутизатор, " +
                "проверенные привязки и непустой запрос.",
                PreconditionRequiredErrorCode);

        // The decision comes entirely from the trained memory: not a single threshold is recomputed here.
        var predicted = _router.Predict(request!);

        // A refusal of the trained read goes out in the same envelope, without being replaced by a choice of our own.
        if (!predicted.IsSuccess || predicted.Value is null)
            return predicted.MapError<KnnProfileRoutedOwner>();

        // The trained decision is remembered in full: its scores and margin go into the address as evidence.
        var decision = predicted.Value;

        // Ambiguity and a request for clarification do not choose a lesson recipient: a refusal before Train.
        if (!decision.CanSelect)
            return OperationResult<KnnProfileRoutedOwner>.Fail(
                $"Обученный маршрут не выбрал профиль: верхний '{decision.TopProfile}', " +
                $"оценка {decision.TopScore}, зазор {decision.Margin}.",
                ProfileNotSelectedErrorCode);

        // The chosen profile must have a verified binding: a foreign profile does not become an address.
        if (!_bindings.TryGetValue(decision.TopProfile, out var binding) || binding is null)
            return OperationResult<KnnProfileRoutedOwner>.Fail(
                $"Выбранный профиль '{decision.TopProfile}' не имеет проверенной привязки.",
                ProfileNotBoundErrorCode);

        // The owner object is read from the binding itself, which the verified factory created.
        var selected = binding.OrdinaryDeliveryUnit;

        // A null owner object is a refusal before Train: the output address is not invented.
        if (selected is null)
            return OperationResult<KnnProfileRoutedOwner>.Fail(
                $"Привязка профиля '{binding.Profile}' не отдала объект владельца, поэтому " +
                "продолжать этого получателя нечем.",
                OwnerNotContinuableErrorCode);

        // The address names the trained decision, the verified binding, the same object and the three identities.
        return OperationResult<KnnProfileRoutedOwner>.Ok(new KnnProfileRoutedOwner(
            decision,
            binding,
            selected,
            binding.UnitId,
            binding.UnitRole,
            binding.Profile,
            decision.DomainPayload));
    }
    // Assemble trained routing on top of the owners restored by THIS session.
    //
    // This is the only assembler of this table outside serving. It does not load artifacts and does not
    // weaken the check: each binding is created by the same verified factory that compares
    // the signed manifest, the model kind, the input representation, the content identity of the model and
    // of the vocabulary, and the actual graph/catalog/corpus of the live owner. It computes not a single threshold
    // and calls not a single training.
    public static OperationResult<KnnProfileRoutedOwnerContinuation> Build(
        KnnProfileRouteRequest? request,
        TeachingRegistrySnapshot? snapshot,
        InMemoryLogicalUnitRegistry? units,
        LogicalCapabilityReplayVerificationCapability? verifier)
    {
        // Without a request, a snapshot, a registry or a verifier there is nothing to assemble: a refusal before any work.
        if (request is null || snapshot is null || units is null || verifier is null ||
            !IsSafeIdentity(request.RouterScenarioId) ||
            request.Profiles is null || request.Profiles.Count == 0 ||
            request.Profiles.Count > MaximumProfileTargets)
            return OperationResult<KnnProfileRoutedOwnerContinuation>.Fail(
                "Для сборки обученной маршрутизации нужны запрос, снимок, реестр единиц и проверяющий.",
                RouteRequestInvalidErrorCode);

        // The router's scenario must exist in the snapshot exactly once.
        var routerManifests = snapshot.GeneratedCapabilities
            .Where(item => item.ScenarioId == request.RouterScenarioId).ToArray();
        if (routerManifests.Length != 1)
            return RouteScenarioMissing(request.RouterScenarioId);

        // The router is taken from this session's registry, not restored anew.
        var routerManifest = routerManifests[0];
        var routerEntry = units.ResolveLatestById<string, string>(routerManifest.UnitId);
        if (!routerEntry.IsSuccess ||
            routerEntry.Value?.Unit is not TransformerEmbeddingKnnLogicalUnit<string> routerUnit ||
            routerUnit.CandidatePrincipleCount != 0)
            return RouteScenarioMissing(request.RouterScenarioId);

        // The router also goes through a verified binding: its state is compared, not merely named.
        var routerBinding = new KnnDomainModelFactory().BindVerifiedRestored("ROUTER",
            KnnDomainModelFactory.ModelKind, TransformerKnnStoredStateCodec.OriginalTextFeatureSchema,
            routerManifest, routerUnit, verifier);
        if (!routerBinding.IsSuccess)
            return routerBinding.MapError<KnnProfileRoutedOwnerContinuation>();

        // Its own factory per profile set: identical content reuses one binding.
        var factory = new KnnDomainModelFactory();
        var bindings = new Dictionary<string, KnnDomainProfileBinding>(StringComparer.Ordinal);
        foreach (var target in request.Profiles)
        {
            // An empty assignment, service names, a foreign router scenario and a repeated profile
            // are rejected before any binding.
            if (target is null || !IsSafeIdentity(target.Profile) ||
                target.Profile is "ROUTER" or KnnProfileRouter.Clarify ||
                !IsSafeIdentity(target.ScenarioId) ||
                !IsSafeIdentity(target.ModelKind) || !IsSafeIdentity(target.FeatureSchema) ||
                target.ScenarioId == request.RouterScenarioId ||
                bindings.ContainsKey(target.Profile))
                return OperationResult<KnnProfileRoutedOwnerContinuation>.Fail(
                    "Назначение профиля в обученной маршрутизации недопустимо.",
                    RouteRequestInvalidErrorCode);

            // The profile's scenario must exist in the snapshot exactly once.
            // The unambiguity of the domain tag is checked HERE, at the seam that itself addresses
            // the owner. This entry has two product callers, the request provider from configuration
            // and the acceptance of the previous slice, and the case "two capabilities of one domain" would silently
            // return the wrong owner at either of them if the comparison remained at only one.
            // The tag is taken from the SIGNED manifest, not from the request, so the comparison
            // cannot be bypassed by configuration.
            var sameDomain = snapshot.GeneratedCapabilities
                .Where(item => item is not null &&
                               string.Equals(item.DomainTag, target.Profile, StringComparison.Ordinal))
                .ToArray();
            if (sameDomain.Length != 1)
                return OperationResult<KnnProfileRoutedOwnerContinuation>.Fail(
                    "Доменную метку профиля носит не одна подписанная способность снимка.",
                    ProfileDomainAmbiguousErrorCode);

            var manifests = snapshot.GeneratedCapabilities
                .Where(item => item.ScenarioId == target.ScenarioId).ToArray();
            if (manifests.Length != 1)
                return RouteScenarioMissing(target.ScenarioId);

            // The profile owner is taken from this session's registry by the same ordinary read.
            var resolved = units.ResolveLatestById<string, string>(manifests[0].UnitId);
            if (!resolved.IsSuccess ||
                resolved.Value?.Unit is not TransformerEmbeddingKnnLogicalUnit<string> native)
                return RouteScenarioMissing(target.ScenarioId);

            // The same verified binding as in serving: not a single comparison is weakened.
            var bound = factory.BindVerifiedRestored(target.Profile, target.ModelKind,
                target.FeatureSchema, manifests[0], native, verifier);
            if (!bound.IsSuccess || bound.Value is null)
                return bound.MapError<KnnProfileRoutedOwnerContinuation>();

            // The profile binding becomes the address of its ordinary continuation.
            bindings.Add(target.Profile, bound.Value);
        }

        // One router and one immutable binding table for this session.
        return OperationResult<KnnProfileRoutedOwnerContinuation>.Ok(new KnnProfileRoutedOwnerContinuation(
            new KnnProfileRouter(routerUnit),
            new ReadOnlyDictionary<string, KnnDomainProfileBinding>(bindings)));
    }

    // An identity is suitable only if it is non-empty, within the length limit, without a null byte, without
    // control characters and without spaces inside. This is the same strictness as on the former path.
    private static bool IsSafeIdentity(string? value)
        => !string.IsNullOrWhiteSpace(value) &&
           value.Length <= MaximumIdentityLength &&
           value.IndexOf('\0') < 0 &&
           !value.Any(char.IsControl) &&
           value.All(character => !char.IsWhiteSpace(character));

    // The named scenario is absent from the snapshot or was not restored by the ordinary loader.
    private static OperationResult<KnnProfileRoutedOwnerContinuation> RouteScenarioMissing(string scenarioId)
        => OperationResult<KnnProfileRoutedOwnerContinuation>.Fail(
            $"Сценарий '{scenarioId}' обученной маршрутизации не восстановлен этим сеансом.",
            RouteScenarioNotRestoredErrorCode);
}
