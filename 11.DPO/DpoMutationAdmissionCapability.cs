// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace DPO;

/// <summary>
/// Internal proof that a DPO mutation capability was issued by a trusted
/// admission boundary. Public callers cannot implement this marker.
/// </summary>
internal interface IDpoMutationAdmissionIssuer
{
    IDisposable AcquireDpoTrainerMutationPermit();
}

/// <summary>
/// Opaque, revocable authority required by the low-level DPO trainer.
/// </summary>
public sealed class DpoMutationAdmissionCapability
{
    public const string RequiredErrorCode =
        "DPO_TRAINER_MUTATION_ADMISSION_CAPABILITY_REQUIRED";

    // A capability to change live weights without a declared owner no longer exists.
    //
    // What was broken. The declared owner was optional, and with an empty declaration the whole
    // owner reconciliation exited at once: the holder of such a capability changed the weights of ANY
    // model handed to it without a single objection. This is exactly the "blanket right of a capability
    // without a declared owner", the measured defect of experiment one hundred twenty-one.
    //
    // What it became. The capability ALWAYS has an owner, and it is taken from the ISSUER: either the
    // project assignment named by the issuer or, when the issuer names no assignment, the issuer's own
    // live identity. In neither of the two cases does the caller choose the owner.
    //
    // Why the code stays named although an empty owner no longer occurs. It closes off the very
    // possibility of bringing the former bypass back: if the declaration ever turns out to be empty again,
    // the boundary will refuse with a named reason rather than let it through silently.
    public const string DeclaredOwnerRequiredErrorCode =
        "DPO_TRAINER_MUTATION_ADMISSION_WITHOUT_DECLARED_OWNER";

    private readonly IDpoMutationAdmissionIssuer _issuer;

    // _declaredOwnerId is the owner declared by THE PARTY that issues the capability.
    //
    // Why it is here and not with the caller. The owner declaration must come from a trusted
    // party: the caller does not create the capability but receives it, so it cannot replace
    // the declaration with its own.
    //
    // Why the value is no longer empty. An empty declaration used to mean the former path without
    // an owner, and that path granted a blanket right to any weights. Now, when there is no
    // named assignment, the owner is derived from the issuer itself, so the field is
    // always non-empty, and the type shows this.
    private readonly string _declaredOwnerId;

    // _ownerLedger tracks pairs of "owner ↔ actual set of weights being modified".
    //
    // It may be SHARED by several capabilities from one issuer. That is how it should work:
    // while the ledger lived only inside a single issued capability, each issuance had its own
    // empty ledger, so the reverse half of the check — "the same weights under another owner" —
    // could never work across two different issuances by one issuer. An issuer
    // that passes its own shared ledger here closes that gap.
    //
    // When no shared ledger is supplied, the capability creates its own: this is the previous path, preserved
    // in full, so this change breaks no current callers.
    private readonly DpoMutationOwnerLedger _ownerLedger;

    // _scopeId is the SCOPE of the "owner → set of weights" binding.
    //
    // Why it is needed. The shared issuer ledger lives as long as the issuer itself, which
    // is a field in the model-server composition and in the incremental trainer, so it is long-lived.
    // Its bindings are permanent: the ledger is not cleared. Live weight identity is tied to objects in
    // memory, so loading the same model again yields a different fingerprint. Without a scope,
    // a second legitimate run for the same project would be rejected: the boundary would break legitimate
    // work. The scope limits the binding to one admitted run.
    //
    // Where it comes from. The party issuing the capability sets it: the lease passes
    // ITS OWN stable scope. When a capability is issued without a lease, through the previous direct path,
    // it creates a scope itself, based on itself, and then behaves exactly as it does today: per
    // capability.
    private readonly string _scopeId;

    // _declaredSharedOwnerIds are the EXPLICITLY DECLARED co-owners of the same weights.
    //
    // Why they are here. The "weights → owner" binding is exclusive by default, which is
    // the correct restriction: it detects substitution. But two projects may legitimately share one
    // adapter, and then a legitimate lesson from the second project would be rejected just like substitution.
    // The declaration names those with whom ownership is actually shared.
    //
    // They come from exactly the same source as the declared owner: THE PARTY
    // issuing the capability, that is, the server-side lease admission. The caller receives the capability
    // rather than creating it, so it cannot substitute its own declaration.
    //
    // An empty list means the previous behavior: exclusive ownership with no co-owners.
    private readonly IReadOnlyList<string> _declaredSharedOwnerIds;

    private DpoMutationAdmissionCapability(
        IDpoMutationAdmissionIssuer issuer,
        string? declaredOwnerId,
        DpoMutationOwnerLedger? ownerLedger,
        string? scopeId,
        IReadOnlyList<string>? declaredSharedOwnerIds)
    {
        _issuer = issuer;

        // The owner is fixed at the moment of issue. A project assignment named by the issuer is taken
        // as is; when the issuer names no assignment, the issuer's own live identity becomes
        // the owner. After this line there is never an empty owner, so the former
        // blanket right to any weights no longer exists either.
        _declaredOwnerId = string.IsNullOrWhiteSpace(declaredOwnerId)
            ? IssuerDerivedOwnerId(issuer)
            : declaredOwnerId!;
        _ownerLedger = ownerLedger ?? new DpoMutationOwnerLedger(); // A shared ledger or its own ledger.

        // The co-owner declaration is fixed at issuance alongside the owner; its absence
        // means an empty list, that is, the previous exclusive ownership.
        //
        // Why it keeps ITS OWN copy rather than another party's reference. The issuer returns a fresh snapshot, and the ledger
        // builds its own set when binding: both neighbors copy, so the middle must copy
        // too. A read-only list type does not provide immutability: underneath it is an ordinary
        // list, and whoever supplied it can append a name between capability issuance and
        // the first binding. An owned copy closes that gap.
        _declaredSharedOwnerIds = declaredSharedOwnerIds is null
            ? Array.Empty<string>()
            : declaredSharedOwnerIds.ToArray();

        // The supplied scope, or its own: the identifier of this very capability from
        // the same live-identifier table. No separate scope counter is introduced.
        _scopeId = string.IsNullOrWhiteSpace(scopeId)
            ? DpoLiveParameterHandles.Handle(this)
            : scopeId!;

        // The pair "project and weight set" IS FIXED HERE, at the moment of issue, with the issuer's data.
        //
        // What was broken. The pair entry was created by the FIRST MOVE: whoever came to the ledger first with
        // a declaration was the one who opened it, and the declaration of co-owners, which later decides
        // reciprocity, got into the ledger only together with this first move. So "who is the recipient"
        // was decided by the order of moves, not by the issue.
        //
        // What it became. The issue itself opens in the ledger the entry "this owner, in this scope, with this
        // declaration of co-owners". The first move no longer creates the entry: it only writes the actual
        // weight set into the entry ALREADY OPENED by the issue, and after that the set is immutable.
        // A move without a preceding issue is refused by the ledger with a named reason.
        //
        // What this does not close, and I do not claim that it does. The issuer does not know the live identity
        // of the weight objects in advance (it exists only in the memory of whoever holds the model), so
        // the "weight set" side is still written in by the first admitted move. Full fixing of
        // both sides at the moment of issue requires a trusted list "project → its model",
        // the named remainder of entry 117 of the unified transfer registry.
        _ownerLedger.ReserveIssuance(_declaredOwnerId, _scopeId, _declaredSharedOwnerIds);
    }

    // The owner derived from the ISSUER itself when it names no project assignment.
    //
    // Why this is an honest owner and not a placeholder. The live identity of the issuer object is taken
    // from the same table of live identifiers by which weight sets are identified: the caller does not
    // choose it and cannot replace it with a string. One and the same issuing party gets one and the same
    // owner, different parties get different ones, so the "one owner over two weight sets" reconciliation
    // works on this path too, and the former blanket right disappears.
    //
    // What it does not give. It does not make the assembly name a verifiable identity: under an allowed
    // name one can still create one's own issuer object. It deprives such an issue of the right to SOMEONE
    // ELSE'S weights, not of the right to exist.
    private static string IssuerDerivedOwnerId(IDpoMutationAdmissionIssuer issuer)
        => "выдающий:" + DpoLiveParameterHandles.Handle(issuer);

    // Issue issues the capability. The arguments "declared owner", "ready shared ledger", "scope"
    // and "declared co-owners" are optional and stand last, so the earlier issue
    // calls compile without edits.
    //
    // What changed in substance. An owner that was not passed NO longer means a capability without
    // an owner: it is derived from the issuer itself, and issuing without a declared owner
    // disappears as a phenomenon. Therefore no issued capability grants a blanket right to whatever
    // weights are passed to it.
    internal static DpoMutationAdmissionCapability Issue(
        IDpoMutationAdmissionIssuer issuer,
        string? declaredOwnerId = null,
        DpoMutationOwnerLedger? ownerLedger = null,
        string? scopeId = null,
        IReadOnlyList<string>? declaredSharedOwnerIds = null)
    {
        ArgumentNullException.ThrowIfNull(issuer);
        return new DpoMutationAdmissionCapability(
            issuer, declaredOwnerId, ownerLedger, scopeId, declaredSharedOwnerIds);
    }

    // DeclaredOwnerId is the declared owner of this capability. It is never empty: when there is
    // no named assignment, the owner is derived from the issuer. So the trainer no longer
    // needs to tell the "former path without an owner" from the "checked path": it is always checked.
    internal string DeclaredOwnerId => _declaredOwnerId;

    // DeclaredSharedOwnerIds are the declared co-owners of the same adapter, as recorded
    // by the issuing party. An empty list means exclusive ownership. Checks read it to
    // see that the normal issuance path actually carries the declaration to the capability.
    internal IReadOnlyList<string> DeclaredSharedOwnerIds => _declaredSharedOwnerIds;

    // RequireOwnerMatchesWeights checks the owner declared at issuance against the ACTUAL
    // weights being modified. The trainer computes the weight-set fingerprint from the project
    // recipient bindings when a recipient is named, and from the live identities of trainable-model
    // values requiring gradients when no recipient is present. In both cases this is reference identity
    // of real objects, not a caller's statement about itself.
    //
    // Rejection uses the same admission exception as today: boundary behavior does not
    // change; a named rejection reason is added. When no owner was declared, the check is not
    // performed: this is the previous path, explicitly identified.
    internal void RequireOwnerMatchesWeights(string actualWeightsIdentity)
    {
        // An empty owner no longer means "skip the reconciliation": it means REFUSAL.
        //
        // What was broken exactly here. The former line returned control without reconciliation, and
        // the holder of a capability without a declared owner changed the weights of any model passed to it.
        // Issuing now guarantees an owner, so an empty value is impossible here; if
        // it does appear anyway, the boundary closes with a named reason rather than opens.
        if (string.IsNullOrWhiteSpace(_declaredOwnerId))
            throw new DpoMutationAdmissionException(
                "Возможность изменения живых весов пришла без объявленного владельца: сверять " +
                "адрес урока не с чем, поэтому веса не меняются.",
                DeclaredOwnerRequiredErrorCode);

        // The scope is passed to the ledger with the owner: the first half of the check applies
        // within one admitted run, while the second remains shared across the entire ledger instance.
        // The co-owner declaration is passed with them: without it, the second legitimate owner of
        // the same adapter would be rejected just like substitution.
        var verdict = _ownerLedger.RequireOwnerMatchesWeights(
            _declaredOwnerId, actualWeightsIdentity, _scopeId, _declaredSharedOwnerIds);
        if (!verdict.Admitted)
            throw new DpoMutationAdmissionException(verdict.Human, verdict.ErrorCode); // Rejection with a named code.
    }

    internal IDisposable AcquireMutationPermit()
        => _issuer.AcquireDpoTrainerMutationPermit()
           ?? throw new DpoMutationAdmissionException(
               "A live DPO trainer mutation permit is required.",
               RequiredErrorCode);
}

/// <summary>
/// Stable fail-closed exception emitted when low-level DPO mutation authority
/// is absent, revoked, or otherwise unavailable.
/// </summary>
public sealed class DpoMutationAdmissionException : InvalidOperationException
{
    internal DpoMutationAdmissionException(
        string message,
        string errorCode)
        : base($"{errorCode}: {message}")
    {
        ErrorCode = string.IsNullOrWhiteSpace(errorCode)
            ? DpoMutationAdmissionCapability.RequiredErrorCode
            : errorCode;
    }

    public string ErrorCode { get; }
}
