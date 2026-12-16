// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Tracks "declared owner ↔ actual weights being modified" pairs at the mutation boundary.
//
// Purpose: the finding from experiment one hundred twenty-one (entry 117 in the unified transfer registry,
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md).
//
// EXACTLY WHAT WAS BROKEN. The weight-mutation boundary had no declared owner at all. The party
// supplying the model chose the recipient: by requesting training for one project but supplying another
// project's model, the caller updated the other project's weights without objection. The experiment
// measured this directly: correct recipient addressing was 0 out of 1 before the change and 1 out of 1 after; the weight
// fingerprints were identical in both cases, and the product measurement differed by exactly zero. ONLY
// the owner differed, and the fingerprint-based checker caught it, not the product.
//
// WHAT THIS LEDGER DOES. It remembers the "owner ↔ weight-set fingerprint" pair on the first
// declaration and rejects a contradictory pair: one owner over a different
// set of weights, or one set of weights under a different owner. Both forms of false addressing
// have their own named codes.
//
// WHAT IDENTITY RESTS ON, AND WHO CAN FORGE IT — answered directly because this is the central
// question of this repair. Identity rests on REFERENCE identity of the actual value objects:
// the fingerprint arrives here computed from the recipient binding keys and the frozen reference's
// identity, things the caller cannot merely CLAIM: it either supplied the same
// objects or different ones. A declaration therefore cannot forge the association.
//
// LEGITIMATE EXPLICIT SHARED OWNERSHIP — and why it did NOT become a bypass. One adapter
// can genuinely be shared by two projects. Previously, the reverse check bound a set
// of weights to exactly ONE owner forever, so a legitimate lesson from the second co-owner was rejected
// just like substitution. A second owner is now admitted, but only with MUTUAL explicit
// declarations from both parties. Here is why this cannot be used to admit oneself, since
// the declaration is part of the public server-admission record and the caller can technically set it:
//
//  1. To reach an ALREADY-BOUND weight set, the newcomer must be named in the existing
//     owner's declaration. That declaration was recorded here when the binding was made, from
//     THAT OWNER'S OWN admission, and an attacker cannot change it retroactively: the ledger stores
//     a snapshot, not a live reference to someone else's list.
//  2. The newcomer's own declaration is never sufficient. Otherwise it would admit
//     itself, precisely the false addressing closed by the preceding two repairs.
//  3. "Bind someone else's adapter FIRST in a fresh scope" is neither closed nor
//     worsened by this change: an empty ledger contains no possible contradiction, and only
//     a trusted "project → its model" list can catch that attempt, the named remainder from the previous card.
//  4. This change does not make an assembly name a verifiable identity. That is a separate
//     decision for the project owner, named in registry entry 117.
//  5. THE GRANTED RIGHT IS BROADER THAN THE DECLARATION, stated explicitly rather than omitted. Both
//     halves of reciprocity compare ONLY project names: the weight-set fingerprint is not
//     part of that decision, and cannot be, because the declaration lists project names, not
//     adapter references. Thus one mutual declaration that "project A and project B share an adapter"
//     grants each access to ALL weight sets the other has ever
//     bound in this ledger, not just one shared adapter. Step by step: A trains its
//     own adapter, which has never been declared shared, and its weight set is bound to A;
//     B takes a fresh lease, hence a new scope with an empty first half of the check, and
//     presents A's model object; both reciprocity checks are true by name, so B is admitted.
//     The threat model is exactly the same as in entries 116 and 119: the caller supplied someone else's
//     model object. In other words, this is a contract for shared ownership of PROJECTS, not an ADAPTER.
//     The declaration cannot be tied to a specific adapter here, and that is not an omission: the weight-set
//     fingerprint is the live identity of objects in memory, which server admission written in advance
//     cannot know. Such a binding needs a stable adapter identifier and a mapping
//     from "live identity → stable name", precisely the trusted "project → its model" list
//     named as the remainder in registry entry 119. It must not be invented here.
//  6. LEDGER MEMORY ONLY GROWS. Neither table is cleared: there is no cleanup or deletion
//     here, and the issuer lives as long as the model-server composition. Growth existed before
//     this change, but the change increases it: the reverse half now holds, per weight set,
//     a list of records with name sets rather than one string. This is a named limitation, not an
//     oversight; cleanup or record lifetime is separate work.
//
// What this ledger does NOT close, and is not claimed as closed. Internal access to the training
// assembly is granted by assembly NAME, so anyone using an allowed name can issue
// itself a mutation capability and declare any owner. This ledger catches CONTRADICTIONS between
// declarations over one weight set; it does not turn an assembly name into a verifiable identity.
// Renaming does not repair that hole: closing it is a product decision for the project owner
// (verifiable assembly identity or a narrow public way to obtain the capability), named
// in registry entry 117.
namespace DPO;

/// <summary>The result of checking the owner against the actual weights being modified.</summary>
internal sealed record DpoOwnerLedgerVerdict(
    bool Admitted,      // Whether the check passed or rejected.
    string ErrorCode,   // The named rejection code; an empty string on success.
    string Human);      // A human-readable explanation of the result.

/// <summary>
/// Tracks owners of mutable weight sets. It lives INSIDE the issued capability, so
/// it belongs to the issuer, not the caller: the caller cannot substitute its own ledger
/// because it receives the capability rather than creating it.
/// </summary>
internal sealed class DpoMutationOwnerLedger
{
    /// <summary>The declared owner arrived over a DIFFERENT weight set than before.</summary>
    internal const string OwnerWeightsChangedErrorCode =
        "DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS";

    /// <summary>The same weight set arrived under a DIFFERENT declared owner.</summary>
    internal const string WeightsOwnerChangedErrorCode =
        "DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER";

    /// <summary>The weight-set fingerprint is empty: nothing can be checked, and silent admission is forbidden.</summary>
    internal const string EmptyWeightsIdentityErrorCode =
        "DPO_TRAINER_EMPTY_WEIGHTS_IDENTITY";

    /// <summary>The step arrived without prior issuance: issuance binds the pair, not the first step.</summary>
    //
    // What this closes. Previously, the first step created the "owner ↔ weight set" record and
    // recorded the co-owner declaration later used to decide
    // reciprocity. Step order therefore determined whose declaration became binding. Now ISSUANCE
    // creates the record, and a step without a record is rejected for this reason.
    internal const string IssuanceReservationMissingErrorCode =
        "DPO_TRAINER_MUTATION_WITHOUT_ISSUANCE_RESERVATION";

    // Which weight set is bound to the declared owner WITHIN ONE SCOPE.
    //
    // Why the key combines "scope and owner" rather than just owner. The issuer is long-lived:
    // it is a field in the model-server composition and incremental trainer, while this ledger
    // is never cleared. Live identity is tied to objects in memory, so after
    // the same model is loaded again, the objects and fingerprint differ. With an
    // owner-only key, a second legitimate run for the same project with a reloaded model would
    // be rejected as "owner already bound to a different weight set": the boundary would reject
    // LEGITIMATE work. Scope limits this half to one admitted run.
    private readonly Dictionary<string, string> _weightsByOwner = new(StringComparer.Ordinal);

    // Which owners are ADMITTED to a weight set. The reverse mapping is needed specifically to
    // catch the reverse form of false addressing: the same set under another owner name.
    //
    // The key here is ONLY the live fingerprint, without scope, and this half stays shared across the
    // entire issuer instance. Legitimate code never supplies the same live weight object
    // under two different owners WITHOUT a declaration, while substitution does, so this check cannot be narrowed
    // by scope: doing so would let substitution through between two runs.
    //
    // Why the value is now a list rather than one name. Legitimate shared ownership means
    // several admitted owners for one weight set. Each owner has ITS OWN
    // co-owner declaration stored at binding time, because that is what is later
    // used to check reciprocity with a newcomer.
    private readonly Dictionary<string, List<AdmittedWeightsOwner>> _ownerByWeights =
        new(StringComparer.Ordinal);

    // The co-owner declaration recorded AT ISSUANCE, keyed by "scope and owner."
    //
    // Why a separate table? The pair record is needed BEFORE the first step: it changes
    // "who arrived first" into "who received issuance." A key here means that issuance
    // occurred; the value is a snapshot of that issuance's co-owner declaration, used
    // for reciprocity checks instead of the declaration presented by the step.
    //
    // Why later issuance does not overwrite the first. The declaration must remain
    // unchanged from issuance onward; otherwise, a second issuance in the same scope would expand
    // it retroactively and admit a co-owner not named by the first.
    private readonly Dictionary<string, HashSet<string>> _issuedDeclarationByOwnerInScope =
        new(StringComparer.Ordinal);

    // One lock for both tables.
    //
    // Why it was introduced. Previously, the ledger lived inside one issued capability and was observed by one
    // training path. Now the same ledger may be SHARED by several capabilities
    // from one issuer, so different training paths access it. Both tables change
    // ONLY together and describe one decision, so they must not be read or written separately: without
    // the lock, two threads could bind different pairs and see a partially assembled
    // ledger. The lock does not change behavior or rejection codes.
    private readonly object _gate = new();

    // ReserveIssuance creates a pair record AT CAPABILITY ISSUANCE using the issuer's data.
    //
    // What is bound here: the owner, scope, and co-owner declaration snapshot,
    // exactly what the issuer knows at issuance. The "weight set" side remains
    // empty until the first admitted step: live weight-object identity exists only with
    // the model holder and is not known to the issuer in advance.
    //
    // Why this differs from the previous first-step binding. The record exists before
    // any step, so the step finds it instead of creating it. Its co-owner declaration is
    // the ISSUANCE declaration; the step's declaration neither defines nor extends it.
    //
    // Repeated issuance in the same scope for the same owner does not overwrite the first record:
    // the declaration snapshot remains the one captured at first issuance.
    internal void ReserveIssuance(
        string declaredOwnerId,
        string? scopeId,
        IReadOnlyList<string>? declaredSharedOwnerIds)
    {
        // The owner as one value: issuance does not create an empty owner, but the ledger does not
        // assume that and treats an empty name as an ordinary string.
        var owner = declaredOwnerId ?? string.Empty;

        // Use the same composite "scope and owner" key as the check below, with the same
        // control-character separator: two distinct pairs cannot concatenate into one string.
        var ownerWithinScope = (scopeId ?? string.Empty) + '\u0001' + owner;

        // Convert the declaration into comparable form and DETACH it from its source here: after
        // issuance, nobody outside can append a new name to it.
        var declaredShared = ToComparableDeclaration(declaredSharedOwnerIds, owner);

        // Both ledger tables use one lock, so issuance is recorded under that lock as well.
        lock (_gate)
        {
            // The first issuance creates the record; repeated issuance leaves it untouched.
            if (!_issuedDeclarationByOwnerInScope.ContainsKey(ownerWithinScope))
                _issuedDeclarationByOwnerInScope[ownerWithinScope] = declaredShared;
        }
    }

    // RequireOwnerMatchesWeights checks the declared owner against the actual weight set being modified.
    //
    // The first declaration binds the pair and passes: nothing exists to compare against before it. Any later
    // contradiction is rejected with a named code. This order was chosen because the product
    // currently has no trusted "project → its model" list: until it does, what can honestly be
    // proven is a CONTRADICTION between declarations, not the authenticity of a name.
    //
    // The scope comes from above as the last optional argument, supplied by the
    // party issuing the capability. An empty scope means one shared scope, the
    // previous path, so this change breaks no existing two-argument callers.
    //
    // The co-owner declaration arrives the same way: a final optional argument from
    // the issuer. An empty declaration means exclusive ownership, exactly the previous
    // behavior, so this change also breaks no three-argument callers.
    //
    // > Note dated 24.11.2026 (executor): the two paragraphs above describe the state BEFORE this change.
    // > What changed. First, the first declaration NO LONGER creates the pair: capability issuance
    // > (`ReserveIssuance`) creates the pair record, and a step without it is rejected with
    // > `DPO_TRAINER_MUTATION_WITHOUT_ISSUANCE_RESERVATION`. Second, the co-owner declaration
    // > used to check reciprocity comes from the ISSUANCE record, not this step's argument;
    // > the argument remains in the signature so existing calls compile, but it no longer
    // > determines reciprocity. The previous text is retained as a description of the previous
    // > state.
    internal DpoOwnerLedgerVerdict RequireOwnerMatchesWeights(
        string declaredOwnerId,
        string actualWeightsIdentity,
        string? scopeId = null,
        IReadOnlyList<string>? declaredSharedOwnerIds = null)
    {
        if (string.IsNullOrWhiteSpace(actualWeightsIdentity))
            // An empty fingerprint is not a match: there is nothing to check.
            return new DpoOwnerLedgerVerdict(
                false,
                EmptyWeightsIdentityErrorCode,
                "отпечаток фактически изменяемого набора весов пуст: сверка владельца невозможна");

        var owner = declaredOwnerId ?? string.Empty; // The declared owner as one value.

        // The first half's composite key combines scope and owner. Its separator is a
        // control character that occurs in neither scope identifiers nor project names,
        // so two different pairs cannot concatenate to the same string.
        var ownerWithinScope = (scopeId ?? string.Empty) + '\u0001' + owner;

        // Both tables are read and written under one lock: the decision uses a
        // consistent ledger state, not half of it.
        lock (_gate)
        {
            // The ISSUANCE RECORD must exist before the step: issuance binds the pair, not the step.
            //
            // What this changes in substance. Previously, the step created the record, so whoever
            // arrived first became the recipient. Now a step without issuance is rejected for the named
            // reason, and the co-owner declaration comes FROM THE ISSUANCE RECORD, not this step's
            // argument: the step cannot expand the declaration after issuance.
            if (!_issuedDeclarationByOwnerInScope.TryGetValue(ownerWithinScope, out var declaredShared))
                return new DpoOwnerLedgerVerdict(
                    false,
                    IssuanceReservationMissingErrorCode,
                    "пара «владелец ↔ набор весов» не заведена выдачей возможности: " +
                    "закреплять её первым ходом запрещено, поэтому веса не меняются");

            if (_weightsByOwner.TryGetValue(ownerWithinScope, out var rememberedWeights) &&
                !string.Equals(rememberedWeights, actualWeightsIdentity, StringComparison.Ordinal))
                // The same owner arrived over a different weight set: the lesson targets someone else's weights.
                return new DpoOwnerLedgerVerdict(
                    false,
                    OwnerWeightsChangedErrorCode,
                    "владелец «" + owner + "» уже закреплён за другим набором весов: объявленный " +
                    "владелец не совпадает с тем, чьи веса меняются");

            if (_ownerByWeights.TryGetValue(actualWeightsIdentity, out var admittedOwners))
            {
                // A LEGITIMATE REPEAT IS CHECKED FIRST, before any reciprocity: is this owner
                // already among those admitted to the weight set?
                var ownerAlreadyAdmitted = false;
                foreach (var admitted in admittedOwners)
                {
                    if (string.Equals(admitted.OwnerId, owner, StringComparison.Ordinal))
                    {
                        // It is on the list: there is no one else to ask for a declaration and no reason to do so.
                        ownerAlreadyAdmitted = true;
                        break;
                    }
                }

                // Why immediate admission is safe. To enter this list, the owner
                // ALREADY passed the mutual check when it was added. It is a legitimate
                // co-owner, and its right is not revoked merely because admission in a later run
                // does not repeat the declaration: a second legitimate run may have a different lease
                // with an empty declaration. Without this early check, the reciprocity loop would reach
                // ANOTHER co-owner's record and reject legitimate work with the false reason
                // "one-sided declaration": no one-sided declaration exists there, only one that
                // has not been repeated.
                //
                // The limitation is explicit: this change does NOT introduce shared-ownership revocation.
                // An admitted owner remains admitted for the issuer instance's lifetime. Revocation
                // by default through an unrepeated declaration would be a new ownership policy,
                // a decision for the project owner, and is not introduced here.
                if (!ownerAlreadyAdmitted)
                {
                    // Reciprocity is checked with EVERY admitted owner, not merely the first
                    // one found: otherwise, two co-owners could admit a third whom neither
                    // had named.
                    foreach (var admitted in admittedOwners)
                    {
                        // Whether the ALREADY-BOUND owner named this newcomer as a co-owner.
                        // Its declaration was recorded at binding and cannot be changed retroactively.
                        var holderNamesNewcomer = admitted.DeclaredSharedOwnerIds.Contains(owner);

                        // And whether the newcomer itself named this bound owner as a co-owner.
                        var newcomerNamesHolder = declaredShared.Contains(admitted.OwnerId);

                        // Both parties named each other: this is legitimate shared ownership.
                        if (holderNamesNewcomer && newcomerNamesHolder)
                            continue;

                        // Otherwise, reject with the previous named code, but distinguish the reason
                        // in human terms: "shared ownership was not declared" and "the declaration
                        // is one-sided" are different errors, and the code maintainer needs to see exactly
                        // which half is missing.
                        var reason = holderNamesNewcomer
                            ? "объявление одностороннее: закреплённый владелец назвал «" + owner +
                              "» совладельцем, а «" + owner + "» его совладельцем не называл"
                            : newcomerNamesHolder
                                ? "объявление одностороннее: «" + owner + "» назвал закреплённого " +
                                  "владельца совладельцем, а тот его не называл — сам себя впустить " +
                                  "новый владелец не может"
                                : "совместное владение не объявлялось ни одной стороной";

                        // The same weight set under another owner without a mutual declaration.
                        return new DpoOwnerLedgerVerdict(
                            false,
                            WeightsOwnerChangedErrorCode,
                            "этот набор весов уже закреплён за владельцем «" + admitted.OwnerId +
                            "»: " + reason);
                    }

                    // A new legitimate co-owner is added to the admitted list with ITS OWN
                    // declaration recorded right now. Extending the declaration later does not
                    // retroactively admit anyone, a deliberate limitation.
                    admittedOwners.Add(new AdmittedWeightsOwner(owner, declaredShared));
                }
            }
            else
            {
                // The weight set is seen for the first time: bind it to its first owner
                // together with that owner's co-owner declaration.
                _ownerByWeights[actualWeightsIdentity] =
                    new List<AdmittedWeightsOwner> { new(owner, declaredShared) };
            }

            // The pair is bound on the first declaration within its scope.
            _weightsByOwner[ownerWithinScope] = actualWeightsIdentity;
        }

        // The declared owner and actual weights being modified do not contradict the ledger.
        return new DpoOwnerLedgerVerdict(true, string.Empty,
            "объявленный владелец совпадает с набором весов, которые фактически меняются");
    }

    // Converts the co-owner declaration into comparable form and DETACHES it from its source.
    //
    // What is discarded. Null, empty, and whitespace-only values: they name nobody.
    // The owner's own name: "I am my own co-owner" is not a declaration.
    //
    // Why a new set is built instead of storing the supplied list. The declaration is remembered at
    // binding time and must remain unchanged. A live reference to another party's list would allow
    // a new name to be appended AFTER binding and admit a co-owner whom
    // the bound owner had not named at that time.
    private static HashSet<string> ToComparableDeclaration(
        IReadOnlyList<string>? declaredSharedOwnerIds,
        string owner)
    {
        // The ledger's own set, with exact bytewise string comparison, as everywhere here.
        var declaration = new HashSet<string>(StringComparer.Ordinal);

        // No declaration at all means an empty set, that is, exclusive ownership.
        if (declaredSharedOwnerIds is null)
            return declaration;

        foreach (var candidate in declaredSharedOwnerIds)
        {
            // A null, empty, or whitespace-only co-owner name names nobody.
            if (string.IsNullOrWhiteSpace(candidate))
                continue;

            // Declaring oneself a co-owner does not extend ownership.
            if (string.Equals(candidate, owner, StringComparison.Ordinal))
                continue;

            // What remains is an actual declared co-owner name.
            declaration.Add(candidate);
        }

        // The completed declaration snapshot, owned by the ledger.
        return declaration;
    }

    /// <summary>
    /// One owner admitted to a weight set, together with ITS OWN co-owner
    /// declaration recorded at binding time. This very declaration is later used
    /// to check reciprocity with a new owner: one party's declaration does not open the boundary.
    /// </summary>
    private sealed record AdmittedWeightsOwner(
        string OwnerId,                         // The owner name bound to this set.
        HashSet<string> DeclaredSharedOwnerIds); // Whom THIS OWNER named as co-owners at binding time.
}
