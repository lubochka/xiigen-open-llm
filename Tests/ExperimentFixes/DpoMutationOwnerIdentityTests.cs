// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using LoRA;
using TransformerModel;
using TransformerModel.Config;

// What is checked here, in human terms.
//
// This is a product piece based on the finding of experiment one hundred and twenty-one about admission to changing live weights
// (record 117 in the unified transfer register,
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md).
//
// What was broken. There was no declared owner at all at the weight change boundary. Who the
// recipient is was decided by whoever passed the model: by asking to train one project and passing the model
// of another, the caller got a weight update of the other project without a single objection. The experiment
// measured this directly: the right recipient address was 0 out of 1 before the repair and 1 out of 1 after it, the weight
// fingerprint is the same in both worlds, the divergence of the product meter is exactly zero: ONLY the owner
// differed, and it was caught by the reviewer from the fingerprints, not by the product.
//
// What it became. The owner is declared by THE SIDE that issues the change capability; the fingerprint
// of the weight set actually being changed is computed by the trainer itself from the recipient's bindings and the identity
// of the frozen reference; the ledger of pairs "owner ↔ weight set" lives inside the issued capability.
// A contradiction of declarations is refused with a named code through the same admission exception as
// before.
//
// About the former rule of the boundary. Before this repair the boundary accepted ANY pair "owner and weight
// set", because there was no owner on it at all. This behaviour is IN ITSELF a constant, and I
// say so directly: no input is invented for it, the reproduction is recorded as a constant answer and
// is compared with the observed answer of the current boundary. Inventing an input for it would mean
// pretending there was a dependence that the former rule did not have.
//
// What these checks do NOT prove, and I do not claim it. Internal access to the training assembly
// is granted by the NAME of the assembly, so under a permitted name one can issue a capability to oneself and
// declare any owner. The first check below reproduces exactly this bypass and shows
// that it is open. The owner comparison catches a contradiction of declarations over one weight set; it
// does NOT make the assembly name a verifiable identity, and that hole is not repaired by renaming. Closing it
// is a product decision of the project owner, named in record 117 of the register.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of this
// environment; I did not launch them and do not call them green.
//
// > Note 13.11.2026 (executor): the phrase above "the ledger of pairs 'owner ↔ weight set' lives
// > inside the issued capability" describes the state BEFORE this repair and is wrong from this date on.
// > What changed. First, the ledger became shared by all the capabilities of one issuer: it
// > lies in a field of the issuer and is passed into each lease it issues, and from there into each
// > capability. While the ledger was created inside each capability separately, the half of the comparison
// > "the same weight set came under another owner" could not trigger at all between two
// > issues of one server. Second, the fixing now has a SCOPE: the half
// > "owner → weight set" acts within one lease, while the half "weight set →
// > owner" stayed shared by the whole issuer instance. Without a scope, an eternal fixing in a
// > long-lived issuer would refuse an honest second entry of the same project with a
// > reloaded model. The former text is kept as a description of the former state.
//
// > Note 13.11.2026, the second one that day (executor): the phrase above "the fingerprint of the weight
// > set actually being changed is computed by the trainer itself from the recipient's bindings and the identity
// > of the frozen reference" from this date on describes only ONE of two ways. Now the
// > fingerprint is computed in two ways: with a project recipient, in the former way, from three
// > signed parts; without a recipient, from the live identities of those values of the trained model
// > that require a gradient, and from their names in the checkpoint. The order in the second branch is set
// > by sorting by the name of the value, so a repeated computation of the same set gives the same string.
// > Why the second way was needed: the main documentation training path goes through the branch without
// > a recipient, and a blanket refusal on it would be a ban on honest work. The named refusal
// > is kept and has narrowed: it triggers when the set being changed is empty or cannot be identified in full.
// > The former text is kept as a description of the former state.
public sealed class DpoMutationOwnerIdentityTests
{
    /// <summary>The fingerprint of the weight set of the first project: a string of the form "reference|binding keys".</summary>
    private const string WeightsOfProjectAlpha = "ref-alpha-0001|blocks.0.lora_a|blocks.0.lora_b";

    /// <summary>The fingerprint of the weight set of the second project.</summary>
    private const string WeightsOfProjectBeta = "ref-beta-0002|blocks.0.lora_a|blocks.0.lora_b";

    /// <summary>The name of the first project, declared by the issuing side.</summary>
    private const string OwnerAlpha = "projectAlpha";

    /// <summary>The name of the second project.</summary>
    private const string OwnerBeta = "projectBeta";

    /// <summary>
    /// The FORMER rule of the boundary: it accepted any pair "owner and weight set", because
    /// there was no declared owner on it at all. This behaviour is in itself a CONSTANT:
    /// what is bad about it is precisely that it depended on nothing, so no input is invented for it
    /// and no claim "on the same input" is made about it. It is reproduced only for comparison.
    /// </summary>
    private const bool PriorBoundaryAcceptedAnyOwnerOverAnyWeightsIsConstant = true;

    // ── Case 1: the live bypass, reproduced directly ────────────────────────────

    [Fact]
    public void AnyAssemblyWithAnAllowedName_CanStillIssueItselfTheCapability_AndThisTestIsTheProof()
    {
        // This test assembly is NOT the product's model server and is not any
        // of the three product parts at all. Nevertheless it issues itself a capability
        // to change weights and receives a permit, exactly because its NAME is in the list
        // of permitted assembly names in the preference training project file.
        var capability = DpoMutationAdmissionCapability.Issue(new SelfIssuedPermitSource());

        using var permit = capability.AcquireMutationPermit();
        Assert.NotNull(permit);

        // This is precisely the proof of the bypass: admission rests on the name, not on the identity. That is
        // what three lines of experiments in a row did. My owner comparison does NOT close this, and below
        // exactly what it does close is shown.
        //
        // > Note 24.11.2026 (executor): the line below used to assert
        // > `Assert.Null(capability.DeclaredOwnerId)`: "with such an issue the owner is not even
        // > declared". From this date on it is wrong by the requirement of card 2.2: issuing the right without
        // > a declared owner is closed, and when no destination is passed the owner is derived from
        // > the issuer itself. The named property of this case, "the bypass by assembly name is still
        // > open", is kept word for word and is checked above by obtaining the permit; only
        // > the mechanics of observing the owner changed.
        Assert.False(
            string.IsNullOrWhiteSpace(capability.DeclaredOwnerId),
            "выдача без объявленного владельца закрыта: владелец выводится из выдающего");

        // And with such an issue the owner was NOT named by the caller: this is the live identity of the issuer, not
        // a string that the caller could have chosen for itself.
        Assert.StartsWith("выдающий:", capability.DeclaredOwnerId, StringComparison.Ordinal);
    }

    // ── Case 2: two owners over one weight set ──────────────────────────────────

    [Fact]
    public void TwoDeclaredOwnersOverOneWeightSet_AreRefusedByTheNamedCode()
    {
        // The former rule would have accepted both pairs: it accepted any.
        Assert.True(PriorBoundaryAcceptedAnyOwnerOverAnyWeightsIsConstant);

        var ledger = new DpoMutationOwnerLedger();

        // Issuing opens a record of the pair for each owner: since 24.11.2026 the pair is fixed by
        // the issue, not by the first move, so a direct call of the ledger also starts with it. The named
        // property of the case did not change, only the mechanics of the preparation changed.
        ReserveIssuanceFor(ledger, OwnerAlpha);
        ReserveIssuanceFor(ledger, OwnerBeta);

        // The first declaration fixes the pair and passes: there is nothing to compare with yet.
        var first = ledger.RequireOwnerMatchesWeights(OwnerAlpha, WeightsOfProjectAlpha);
        Assert.True(first.Admitted, first.Human);

        // A second owner on THE SAME weights is a refusal with its own code. This is the measured defect: a lesson
        // declared for one project landed on the weights of another.
        var second = ledger.RequireOwnerMatchesWeights(OwnerBeta, WeightsOfProjectAlpha);
        Assert.False(second.Admitted);
        Assert.Equal(DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode, second.ErrorCode);

        // The answer of the current boundary is the opposite of the former rule's answer on the same material.
        Assert.NotEqual(PriorBoundaryAcceptedAnyOwnerOverAnyWeightsIsConstant, second.Admitted);
    }

    // ── Case 3: one owner over two different weight sets ────────────────────────

    [Fact]
    public void OneDeclaredOwnerOverTwoWeightSets_IsRefusedByTheNamedCode()
    {
        Assert.True(PriorBoundaryAcceptedAnyOwnerOverAnyWeightsIsConstant);

        var ledger = new DpoMutationOwnerLedger();
        // The record of the pair is opened by the issue (the same mechanics as in the case above).
        ReserveIssuanceFor(ledger, OwnerAlpha);
        Assert.True(ledger.RequireOwnerMatchesWeights(OwnerAlpha, WeightsOfProjectAlpha).Admitted);

        // The same owner, another weight set: the reverse half of the same lie about the address.
        var moved = ledger.RequireOwnerMatchesWeights(OwnerAlpha, WeightsOfProjectBeta);
        Assert.False(moved.Admitted);
        Assert.Equal(DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode, moved.ErrorCode);
        Assert.NotEqual(PriorBoundaryAcceptedAnyOwnerOverAnyWeightsIsConstant, moved.Admitted);
    }

    // ── Case 4: an honest repeat passes as many times as needed ─────────────────

    [Fact]
    public void HonestRepeatOfTheSameOwnerOverTheSameWeights_IsAdmittedEveryTime()
    {
        var ledger = new DpoMutationOwnerLedger();
        // The records of the pairs are opened by the issue (the same mechanics as in the cases above).
        ReserveIssuanceFor(ledger, OwnerAlpha);
        ReserveIssuanceFor(ledger, OwnerBeta);

        // A positive control: the ledger does not hinder ordinary training of one project.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var verdict = ledger.RequireOwnerMatchesWeights(OwnerAlpha, WeightsOfProjectAlpha);
            Assert.True(verdict.Admitted, verdict.Human);
            Assert.Equal(string.Empty, verdict.ErrorCode);
        }

        // And the second project on ITS OWN weights is legitimate too: the refusal is not a blanket one.
        var other = ledger.RequireOwnerMatchesWeights(OwnerBeta, WeightsOfProjectBeta);
        Assert.True(other.Admitted, other.Human);
    }

    // ── Case 5: an empty weight set fingerprint does not pass silently ──────────

    [Fact]
    public void EmptyWeightsIdentity_IsRefusedInsteadOfSilentlyPassing()
    {
        var ledger = new DpoMutationOwnerLedger();
        // The record of the pair is opened by the issue: otherwise the refusal would be about a missing issue, while this case
        // checks something else, an empty weight set fingerprint.
        ReserveIssuanceFor(ledger, OwnerAlpha);

        var refused = ledger.RequireOwnerMatchesWeights(OwnerAlpha, "   ");
        Assert.False(refused.Admitted);
        Assert.Equal(DpoMutationOwnerLedger.EmptyWeightsIdentityErrorCode, refused.ErrorCode);
    }

    // ── Case 6: the capability boundary refuses with the same admission exception ─

    [Fact]
    public void TheCapabilityBoundaryRefusesWithTheAdmissionException_AndKeepsTheUndeclaredPath()
    {
        // A capability issued WITH a declared owner: the comparison works.
        var declared = DpoMutationAdmissionCapability.Issue(new SelfIssuedPermitSource(), OwnerAlpha);
        Assert.Equal(OwnerAlpha, declared.DeclaredOwnerId);

        // The first call fixes the weight set of this owner.
        declared.RequireOwnerMatchesWeights(WeightsOfProjectAlpha);

        // Another weight set under the same declared owner is a refusal with the same admission
        // exception as before, but with a new named reason.
        var error = Assert.Throws<DpoMutationAdmissionException>(
            () => declared.RequireOwnerMatchesWeights(WeightsOfProjectBeta));
        Assert.Equal(DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode, error.ErrorCode);

        // > Note 24.11.2026 (executor): the four lines below used to assert the opposite:
        // > "a capability issued WITHOUT a declared owner: the former path is kept in full",
        // > `Assert.Null(undeclared.DeclaredOwnerId)` and the absence of a refusal on two different
        // > weight sets. From this date on this requirement is cancelled by card 2.2: issuing the right without
        // > a declared owner is closed, because it was exactly what gave a blanket right to
        // > any weights passed in. The former text is kept here as a description of the former
        // > state; the named property of the case, "the boundary refuses with the same admission
        // > exception", is kept word for word and is checked above.
        //
        // A capability issued without a NAMED destination: it has an owner all the same, one
        // derived from the issuer, so it does not give a blanket right to any weights.
        var withoutNamedDestination = DpoMutationAdmissionCapability.Issue(new SelfIssuedPermitSource());
        Assert.False(string.IsNullOrWhiteSpace(withoutNamedDestination.DeclaredOwnerId));

        // The first weight set is fixed to this derived owner.
        withoutNamedDestination.RequireOwnerMatchesWeights(WeightsOfProjectAlpha);

        // But another weight set under the same capability is now REFUSED with a named code:
        // before, there was no refusal here at all, and that is exactly how a lesson went to someone else's weights.
        var refusedOnForeignWeights = Assert.Throws<DpoMutationAdmissionException>(
            () => withoutNamedDestination.RequireOwnerMatchesWeights(WeightsOfProjectBeta));
        Assert.Equal(
            DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode,
            refusedOnForeignWeights.ErrorCode);
    }

    // ── Case 7: an honest repeat over a REAL recipient ──────────────────────────
    //
    // What is checked. One and the same declared owner over one and the same real
    // recipient passes as many times as needed, and passes through the product path
    // "recipient producer → trainer", not through a string invented by the test.
    //
    // Why this check is needed. The identity comparison must catch a substitution and must NOT hinder
    // the ordinary training of one project. Without this positive control the "repair" could
    // turn out to be a blanket refusal that simply breaks the product.
    //
    // What it does NOT prove. It does not measure the quality of training and says nothing about
    // whether the right weights are changed: it shows only that an honest repeat is admitted.
    [Fact]
    public void HonestRepeatOverOneRealRecipient_PassesTheTrainerBoundaryEveryTime()
    {
        // A real pair of models with installed overlays and a recipient captured from them.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // A weight change capability issued with a declared owner.
        var capability = DpoMutationAdmissionCapability.Issue(
            new SelfIssuedPermitSource(), DestinationOfProjectOne);

        // Three entries in a row by one owner over one recipient: there must be no refusal.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            // The trainer takes the permit right in the constructor, that is, the comparison has already passed.
            var trainer = AdmitTrainerOverProject(project, capability);
            Assert.NotNull(trainer);
        }

        // Capturing the recipient again OVER THE SAME model objects gives the same live identity:
        // continuing the training of one project with a new capture is not broken by this repair.
        var recaptured = DpoProjectLoraRecipient.Capture(
            project.Policy, project.Reference, project.Adapters, project.Lora);
        Assert.Equal(project.Recipient.LiveParameterIdentity, recaptured.LiveParameterIdentity);

        // And the trainer on the re-captured recipient passes too.
        Assert.NotNull(AdmitTrainerOverProject(project with { Recipient = recaptured }, capability));
    }

    // ── Case 8: THE DEFECT ITSELF, substituting the overlay of another project ──
    //
    // What exactly was broken. The fingerprint of the weight set being changed was assembled from the CONTENT of
    // the frozen reference and the NAMES of the binding keys. For two recipients captured from one
    // and the same checkpoint file both these parts match completely: the content of the
    // reference is the same, the key names are the same, the weight bytes are equal. What differed in them was
    // only the value objects themselves in memory. That is why the former fingerprint came out
    // THE SAME for them, and the holder of a capability issued for one project put in the overlay
    // of another: the boundary accepted the substitution silently, and the lesson went to someone else's weights.
    //
    // What it became. The live identity of the actual parameter objects was added to the fingerprint.
    // So two such recipients are now distinguishable, and the substitution is refused with a named code
    // BEFORE the weights are changed: right in the trainer's constructor, before the results directory is created and
    // before the first pass of the model.
    //
    // How this is measured here. The outcome of the substitution is observed as a VALUE: either a refusal code or the
    // string "подмена принята" ("substitution accepted"). So when the former formula is brought back, the check fails on
    // a comparison of two strings, within bounds, not with a crash.
    //
    // What it does NOT prove. It does not make the assembly name a verifiable identity: under a permitted
    // name one can still issue oneself a capability and declare any owner (case 1
    // above reproduces this). It catches a contradiction of declarations over one actual
    // weight set.
    [Fact]
    public void SubstitutingAnotherProjectsAdapterFromTheSameCheckpoint_IsRefusedBeforeAnyWeightChanges()
    {
        // Two REAL recipients captured from one and the same checkpoint
        // description: the same numbers, the same overlay settings, the same seeds.
        var projectOne = CaptureRealProjectFromTheSameCheckpoint();
        var projectTwo = CaptureRealProjectFromTheSameCheckpoint();

        // The content of their frozen references matches: this is exactly "from one checkpoint".
        Assert.Equal(projectOne.Recipient.ReferenceIdentity, projectTwo.Recipient.ReferenceIdentity);

        // The names of the binding keys match completely and in the same order.
        Assert.Equal(
            projectOne.Recipient.Bindings.Select(binding => binding.Key),
            projectTwo.Recipient.Bindings.Select(binding => binding.Key));

        // The bytes of the weights themselves are equal: nothing in the content can tell these sets apart.
        Assert.Equal(PolicyWeightsText(projectOne.Policy), PolicyWeightsText(projectTwo.Policy));

        // But the value objects are DIFFERENT: exactly this remains the only difference.
        Assert.False(ReferenceEquals(
            projectOne.Recipient.Bindings[0].Parameter,
            projectTwo.Recipient.Bindings[0].Parameter));

        // So their live identity is different: this is the part of the fingerprint that was missing.
        Assert.NotEqual(
            projectOne.Recipient.LiveParameterIdentity,
            projectTwo.Recipient.LiveParameterIdentity);

        // The capability of the first project: with its own ledger, as capabilities are issued one by one today.
        var capabilityOfProjectOne = DpoMutationAdmissionCapability.Issue(
            new SelfIssuedPermitSource(), DestinationOfProjectOne);

        // The capability of the second project: also with its own ledger. A shared ledger is deliberately NOT
        // used here: what is checked is the fingerprint formula, not joint accounting (that is in case 9).
        var capabilityOfProjectTwo = DpoMutationAdmissionCapability.Issue(
            new SelfIssuedPermitSource(), DestinationOfProjectTwo);

        // Legitimate training of the first project fixes its weight set to its owner.
        Assert.NotNull(AdmitTrainerOverProject(projectOne, capabilityOfProjectOne));

        // Legitimate training of the second project with its own capability: this is the one whose
        // optimizer step and moments we compare later.
        var trainerOfProjectTwo = AdmitTrainerOverProject(projectTwo, capabilityOfProjectTwo);

        // A snapshot of the second project's state BEFORE the substitution attempt: weights, optimizer, randomness.
        var weightsBefore = PolicyWeightsText(projectTwo.Policy);
        var optimizerBefore = OptimizerStateText(trainerOfProjectTwo);
        var randomBefore = RandomStateText(projectTwo);

        // THE SUBSTITUTION: a capability issued for the first project is presented over the overlay
        // of the second. The outcome is observed as a value, not as the fact of a failure.
        var observedOutcome = OutcomeOfAdmitting(projectTwo, capabilityOfProjectOne);

        // The boundary must name the reason for the refusal. With the former fingerprint formula
        // "подмена принята" ("substitution accepted") stands here, and the check fails exactly on this comparison of two strings.
        Assert.Equal(DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode, observedOutcome);

        // The refusal happened BEFORE the weights were changed: all the values of the second project are the same.
        Assert.Equal(weightsBefore, PolicyWeightsText(projectTwo.Policy));

        // The step and both optimizer moments of the second project did not move.
        Assert.Equal(optimizerBefore, OptimizerStateText(trainerOfProjectTwo));

        // The state of the second project's random stream did not change.
        //
        // The honest limit of this line: the training harness is created with zero dropout
        // probability, so the stream positions here are constant zeros. The comparison proves that
        // nothing moved and that not a single pass of the model happened; it does not prove
        // the reproducibility of a rich random trajectory: that is not its scope.
        Assert.Equal(randomBefore, RandomStateText(projectTwo));
    }

    // ── Case 9: the shared ledger of the issuer ─────────────────────────────────
    //
    // What was broken. The ledger of pairs "owner ↔ weight set" was created INSIDE each issued
    // capability, so each issue had its own, empty one. The reverse half of the comparison,
    // "the same weight set came under another owner", could not trigger at all between two different issues of
    // one and the same issuer.
    //
    // What it became. The issuer holds ONE ledger and passes it into each capability it issues.
    // So a second capability, of another owner, over an already fixed weight set
    // is refused, while over its own set it passes: the refusal is not a blanket one.
    //
    // What it does NOT prove. It does not check that the server creates exactly one ledger per
    // instance: here the shared ledger is passed into two leases directly, by the same argument by which
    // the server passes it.
    [Fact]
    public void ASecondCapabilityOfAnotherOwnerOverTheSameRecipient_IsRefusedByTheSharedLedger()
    {
        // One ledger for two: exactly how the issuer passes it into its leases.
        var sharedLedger = new DpoMutationOwnerLedger();

        // Two leases of one issuer with different project destinations and a shared ledger.
        var capabilityOfProjectOne = LeaseWithDestination(DestinationOfProjectOne, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();
        var capabilityOfProjectTwo = LeaseWithDestination(DestinationOfProjectTwo, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();

        // Both issues took place: the destination is named in both.
        Assert.True(capabilityOfProjectOne.IsSuccess, capabilityOfProjectOne.ErrorMessage);
        Assert.True(capabilityOfProjectTwo.IsSuccess, capabilityOfProjectTwo.ErrorMessage);

        // Two real recipients: each project has its own.
        var projectOne = CaptureRealProjectFromTheSameCheckpoint();
        var projectTwo = CaptureRealProjectFromTheSameCheckpoint();

        // The first project legitimately fixes its weight set to its owner.
        Assert.NotNull(AdmitTrainerOverProject(projectOne, capabilityOfProjectOne.Value!));

        // The second owner comes to SOMEONE ELSE'S, already fixed weight set: a refusal by name.
        Assert.Equal(
            DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode,
            OutcomeOfAdmitting(projectOne, capabilityOfProjectTwo.Value!));

        // But over ITS OWN weight set the same second owner passes: the refusal is not a blanket one.
        Assert.NotNull(AdmitTrainerOverProject(projectTwo, capabilityOfProjectTwo.Value!));
    }

    // ── Case 10: the ordinary training path ─────────────────────────────────────
    //
    // Which ordinary issuing method exactly switched the comparison on: the method that issues the trainer's capability
    // `ServerOwnedLegalTrainingTeacherAdmissionLease.IssueDpoTrainerMutationAdmissionCapability`
    // in the file 14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs.
    //
    // What was broken. This method issued a capability by a call without a declared owner, and
    // with an empty owner the comparison exits at once. That is, on the ordinary training path the comparison was
    // switched off entirely, and nothing on it caught the substitution described above.
    //
    // What it became. The project destination is taken FROM THE SERVER ADMISSION (the field of the admission record
    // that is filled with a hash reference to the policy), not from the caller, and becomes
    // the declared owner. If the destination is empty or consists of spaces only,
    // the capability is not issued at all: a named refusal instead of a silent issue that cannot be compared.
    //
    // What it does NOT prove. The lease is created directly here, so the check does not measure
    // that the server puts a non-empty destination into the admission; on the product path it is a hash reference,
    // which is never empty.
    [Fact]
    public void OrdinaryIssuer_IssueDpoTrainerMutationAdmissionCapability_CarriesTheServerDestination_AndRefusesAnUnknownOne()
    {
        // A lease with a named project destination in the server admission.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();

        // The capability is issued, and its declared owner is precisely the destination from the admission.
        Assert.True(issued.IsSuccess, issued.ErrorMessage);
        Assert.Equal(DestinationOfProjectOne, issued.Value!.DeclaredOwnerId);

        // A lease whose project destination consists of spaces only.
        var refused = LeaseWithDestination("   ", sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();

        // The capability is not issued, and the refusal is named by its own code, not by a silent issue.
        Assert.False(refused.IsSuccess);
        Assert.Null(refused.Value);
        Assert.Equal(
            ServerOwnedLegalTrainingTeacherAdmissionAuthority.UnknownProjectDestinationErrorCode,
            refused.ErrorCode);
    }

    // ── Case 11: a second honest entry after the model is reloaded ──────────────
    //
    // What this check protects. The issuer lives long: it lies in a composition field of the model server
    // and in a field of the incremental trainer. The shared owner ledger is not cleaned: it has neither
    // clearing nor removal, so the fixing of a pair is eternal while the issuer instance is alive. And the
    // live identity of a weight set is bound to OBJECTS in memory: after the very same model is loaded
    // again the objects are different, so the fingerprint is different too.
    //
    // What would follow from this without a scope. The very same project, a second admitted
    // entry on the same long-lived server, the model is reloaded, and the boundary would refuse it with
    // "the owner is already fixed to another weight set". This is a refusal of HONEST work, not protection.
    // Case 7 does not catch this breakage, because it captures the recipient again over THE SAME
    // model objects, that is, the fingerprint does not change there.
    //
    // What was done. The half of the comparison "owner → weight set" is narrowed to one lease: its key is
    // the scope and the owner together. The half "weight set → owner" stayed shared by the whole
    // issuer instance, because honest code never brings one live weight object
    // under two owners, while a substitution does.
    //
    // What this check does NOT close, and I do not pass it off as closed. A fresh lease plus a substitution
    // with the VERY FIRST move is not caught this way: nothing has been fixed in the new scope yet, and
    // if this weight set has not occurred in the shared half either, there is nowhere for a contradiction to come from.
    // Such an entry is caught only by a trusted list "project → its model", a separate work
    // named in record 117 of the unified transfer register.
    [Fact]
    public void ASecondHonestRunOfTheSameProjectAfterModelReload_PassesWhileSubstitutionInsideOneLeaseIsStillRefused()
    {
        // One shared ledger: exactly how the issuer holds it per instance.
        var sharedLedger = new DpoMutationOwnerLedger();

        // Two leases of one issuer with ONE AND THE SAME project destination: on the product
        // path the destination is the same for all the leases of one issuer; it is a hash reference to the policy.
        var firstRunCapability = LeaseWithDestination(DestinationOfProjectOne, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();
        var secondRunCapability = LeaseWithDestination(DestinationOfProjectOne, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();

        // Both issues took place and carry one and the same declared owner.
        Assert.True(firstRunCapability.IsSuccess, firstRunCapability.ErrorMessage);
        Assert.True(secondRunCapability.IsSuccess, secondRunCapability.ErrorMessage);
        Assert.Equal(
            firstRunCapability.Value!.DeclaredOwnerId,
            secondRunCapability.Value!.DeclaredOwnerId);

        // The first entry of the project: its own model objects.
        var firstRun = CaptureRealProjectFromTheSameCheckpoint();

        // The second entry of THE SAME project after the model is reloaded: the bytes are the same, the objects are NEW.
        var reloadedRun = CaptureRealProjectFromTheSameCheckpoint();

        // This is precisely a reload, not another project: the content of the reference matches...
        Assert.Equal(firstRun.Recipient.ReferenceIdentity, reloadedRun.Recipient.ReferenceIdentity);

        // ...while the live identity differs, because the value objects in memory are different.
        Assert.NotEqual(
            firstRun.Recipient.LiveParameterIdentity,
            reloadedRun.Recipient.LiveParameterIdentity);

        // The first entry legitimately fixes its pair in the scope of its lease.
        Assert.NotNull(AdmitTrainerOverProject(firstRun, firstRunCapability.Value!));

        // THE MAIN POINT: the second honest entry of the same project with a reloaded model passes.
        // Without a scope there would be a refusal of honest work here.
        Assert.NotNull(AdmitTrainerOverProject(reloadedRun, secondRunCapability.Value!));

        // And right here: inside ONE lease a substitution is still refused with a named code.
        // The capability of the first entry has already fixed its weight set in its scope, so
        // someone else's set does not pass under it.
        Assert.Equal(
            DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode,
            OutcomeOfAdmitting(reloadedRun, firstRunCapability.Value!));
    }

    // ── Case 12: one's own recipient passes TWO honest training steps ───────────
    //
    // Why this case is needed. Cases 7-11 check the boundary at the moment the trainer is CREATED: they
    // show that the pair "owner and weight set" is accepted or rejected. They do not show
    // that the accepted owner can actually train: the trainer could have been created and then refuse at
    // the very first step. Here one's own recipient makes two real steps in a row, and the weights REALLY
    // change from them.
    //
    // Why exactly two. One step would prove only that the first mutation is permitted. The pair
    // "owner → weight set" is fixed at the FIRST declaration, so the second step is needed
    // to see that an already fixed pair does not refuse itself.
    //
    // What it does NOT prove. It does not measure the quality of training and does not say that the model
    // learned anything. It shows that the permitted weight change path is open and can be walked twice.
    [Fact]
    public void OwnRecipient_PassesTwoHonestTrainingSteps_AndTheWeightsActuallyChange()
    {
        // A real project: a pair of models, installed overlays, a captured recipient.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // A capability from an ORDINARY issuer: the project destination is taken from the server admission.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        // Its own results directory for the duration of this check: the steps publish receipts into it.
        var checkpointDirectory = NewTemporaryCheckpointDirectory();
        try
        {
            // A trainer over ITS OWN recipient: the owner comparison passed right in the constructor.
            var trainer = TrainerOverProjectIn(project, issued.Value!, checkpointDirectory);

            // The state BEFORE training: the weight numbers and the optimizer step.
            var weightsBeforeTraining = PolicyWeightsText(project.Policy);
            var optimizerStepBeforeTraining = trainer.ExportOptimizerState().Step;

            // The first honest step of its own owner over its own weight set.
            var firstStep = trainer.Step(ExactTrainingPair(), 1);

            // The second honest step: the already fixed pair must pass again.
            var secondStep = trainer.Step(ExactTrainingPair(), 2);

            // Both steps took place and named their numbers: this is not a quiet skip.
            Assert.Equal(1, firstStep.Step);
            Assert.Equal(2, secondStep.Step);

            // The optimizer made exactly two steps: training really was performed.
            Assert.Equal(optimizerStepBeforeTraining + 2, trainer.ExportOptimizerState().Step);

            // The weights changed: the steps were not empty. Without this line "two steps passed" could
            // mean "nothing happened twice".
            Assert.NotEqual(weightsBeforeTraining, PolicyWeightsText(project.Policy));

            // The fingerprints contain REAL fields, not an empty record.
            //
            // Why this is here. An empty fingerprint looks like a match and quietly passes any
            // comparison of strings. So each of the three parts is checked for content
            // separately: the weights, that the string is not empty and there are numbers in it; the optimizer, that the
            // step is named and the bindings are listed with both moments; the random stream, that it is not
            // an empty record "{}".
            var weightsFingerprint = PolicyWeightsText(project.Policy);
            Assert.False(string.IsNullOrWhiteSpace(weightsFingerprint));
            Assert.Contains(",", weightsFingerprint, StringComparison.Ordinal);

            var optimizerFingerprint = OptimizerStateText(trainer);
            Assert.StartsWith("шаг=", optimizerFingerprint, StringComparison.Ordinal);
            Assert.Contains("/", optimizerFingerprint, StringComparison.Ordinal);
            Assert.Contains(project.Recipient.Bindings[0].Key, optimizerFingerprint, StringComparison.Ordinal);

            var randomFingerprint = RandomStateText(project);
            Assert.False(string.IsNullOrWhiteSpace(randomFingerprint));
            Assert.NotEqual("{}", randomFingerprint);
        }
        finally
        {
            // The directory of this check is deleted: no temporary surface remains on disk.
            DeleteTemporaryCheckpointDirectory(checkpointDirectory);
        }
    }

    // ── Case 13: THE DEFECT ITSELF, a declared owner without a project recipient ──
    //
    // What exactly is broken. The owner comparison in the trainer was performed ONLY when a project
    // recipient was passed. But the public admitted constructor does not accept a recipient at all,
    // so its recipient field stayed empty, the comparison was skipped entirely, and
    // the optimizer stepped over ALL the values of the passed model. The holder of a capability issued
    // for one project passed into this constructor the model of ANOTHER project and changed its weights
    // without a single objection.
    //
    // Why case 8 does not catch this. There both sides of the comparison exist: someone else's
    // overlay is presented, and the ledger sees a contradiction. Here the second side does not exist at all: there is
    // nothing to compare with, so the former comparison stayed silent. This is a different hole and a different refusal code.
    //
    // What it became. The second side of the comparison is computed WITHOUT a recipient too: from the live identity of those
    // very values of the trained model that require a gradient, that is, of the set over
    // which the optimizer goes on this branch. So one's own project REACHES THE ADDRESS and is trained,
    // while the model of ANOTHER project, raised from the same checkpoint description, is refused
    // with a named code of the owner ledger: in the constructor, before the results directory is created and before
    // the first pass of the model.
    //
    // Why the expectation of this case changed deliberately. Its former version required a
    // blanket refusal here: the branch had no address, and the only honest outcome was a refusal. The address
    // has appeared, so a blanket refusal would become a ban on HONEST work. The decision to change the outcome
    // was made by the architect; the check is not fitted to the code but rewritten for another requirement, and
    // its negative half stayed exactly as strict as it was.
    //
    // How this is measured. The outcome is observed as a VALUE: either a refusal code or the string
    // "мутация разрешена" ("mutation permitted"). So both a return of the former behaviour and a loss of the comparison fail on
    // a comparison of two strings, within bounds, not with a crash.
    [Fact]
    public void DeclaredOwnerThroughTheAdmittedConstructorWithoutRecipient_ReachesTheAddressAndRefusesAnotherProjectsModel()
    {
        // Two real projects from ONE checkpoint description: equal bytes, different
        // value objects, exactly the material of the defect being examined.
        var ownProject = CaptureRealProjectFromTheSameCheckpoint();
        var foreignProject = CaptureRealProjectFromTheSameCheckpoint();

        // They cannot be told apart by content: the weight numbers are equal.
        Assert.Equal(PolicyWeightsText(ownProject.Policy), PolicyWeightsText(foreignProject.Policy));

        // A capability of an ORDINARY issuer with the owner of the first project declared.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);
        Assert.Equal(DestinationOfProjectOne, issued.Value!.DeclaredOwnerId);

        // The paths of two results directories that are not on disk yet.
        var ownDirectory = TemporaryCheckpointDirectoryPath();
        var foreignDirectory = TemporaryCheckpointDirectoryPath();
        try
        {
            // POSITIVE: the public admitted constructor, an owner is declared, there is no
            // recipient: one's own model reaches the address. With the address lost, a refusal
            // code would stand here, and the check would fail on a comparison of two strings.
            Assert.Equal(
                MutationWasAdmitted,
                OutcomeOfAdmittedConstructionWithoutRecipient(
                    ownProject, issued.Value!, ownDirectory));

            // The state of the other project BEFORE the attempt: the weight numbers and the state of the random stream.
            var foreignWeightsBefore = PolicyWeightsText(foreignProject.Policy);
            var foreignRandomBefore = RandomStateText(foreignProject);

            // NEGATIVE: the same capability over the model of ANOTHER project. The owner is already
            // fixed to its own weight set, and the ledger must name the mismatch.
            Assert.Equal(
                DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode,
                OutcomeOfAdmittedConstructionWithoutRecipient(
                    foreignProject, issued.Value!, foreignDirectory));

            // The refusal happened BEFORE the results directory was created: it is not on disk.
            Assert.False(Directory.Exists(foreignDirectory));

            // The weight numbers of the other project did not change by a single digit.
            Assert.Equal(foreignWeightsBefore, PolicyWeightsText(foreignProject.Policy));

            // The state of the other project's random stream did not move: there was no pass.
            Assert.Equal(foreignRandomBefore, RandomStateText(foreignProject));
        }
        finally
        {
            // The directories are deleted if they appeared: the check leaves no traces.
            DeleteTemporaryCheckpointDirectory(ownDirectory);
            DeleteTemporaryCheckpointDirectory(foreignDirectory);
        }
    }

    // ── Case 13-b: the set of weights to change is empty, the named refusal is kept ────
    //
    // Why it is needed. The refusal "an owner is declared, but there is nothing to compare with" stayed in the boundary as
    // a separate named code, and it must have its own case. Without one this code would become
    // dead: not a single check would prove that with an unknown set the boundary does not
    // pass silently.
    //
    // When this honestly happens. If not a single value of the trained model requires a gradient,
    // there is nothing to change and nothing to compare the declared owner with. Silently creating a trainer in
    // such a form would mean accepting a claim about the address without checking it.
    //
    // What is NOT asserted here. The case does not say that such a form occurs in the product. It
    // says only that the boundary answers it with a named refusal, not with silence.
    [Fact]
    public void DeclaredOwnerOverAModelWhereNothingRequiresGradient_IsRefusedByTheNamedCode()
    {
        // A real project whose whole trained model is then frozen.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // Freezing: not a single value requires a gradient, so there is nothing to change.
        foreach (var parameter in project.Policy.Parameters())
            parameter.Value.RequiresGrad = false;

        // A separate capability with a declared owner: no other ledger takes part here.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        // The state BEFORE the attempt.
        var weightsBeforeAttempt = PolicyWeightsText(project.Policy);
        var randomBeforeAttempt = RandomStateText(project);

        var checkpointDirectory = TemporaryCheckpointDirectoryPath();
        try
        {
            // THE ATTEMPT: an owner is declared, there is no recipient, the set to change is empty.
            Assert.Equal(
                DpoTrainer.DeclaredOwnerWithoutProjectRecipientErrorCode,
                OutcomeOfAdmittedConstructionWithoutRecipient(
                    project, issued.Value!, checkpointDirectory));

            // The same named refusal also closes the second path without a recipient, the prepared
            // continuation. Otherwise the hole would have stayed open by exactly one entry.
            Assert.Equal(
                DpoTrainer.DeclaredOwnerWithoutProjectRecipientErrorCode,
                OutcomeOfPreparedContinuationWithoutRecipient(
                    project, issued.Value!, checkpointDirectory));

            // The refusal precedes the change: there is no directory, the weights and the random stream are in place.
            Assert.False(Directory.Exists(checkpointDirectory));
            Assert.Equal(weightsBeforeAttempt, PolicyWeightsText(project.Policy));
            Assert.Equal(randomBeforeAttempt, RandomStateText(project));
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(checkpointDirectory);
        }
    }

    // ── Case 14: an issue without a NAMED destination trains only its own model ─
    //
    // > Note 24.11.2026 (executor): the former version of this case was called
    // > `TheAdmittedConstructorWithoutDeclaredOwner_StillPassesAndStillTrains` and asserted
    // > literally: "the former path without a declared owner is kept… here the very same
    // > public admitted constructor without a recipient passes and really trains, because
    // > no owner was declared and there was nothing to compare from the start: the comparison stands entirely under
    // > the condition of a non-empty declaration". From this date on this requirement is CANCELLED by card 2.2
    // > ("close the issuing of the right without a declared owner"): that very "there was nothing to compare"
    // > was the door to a blanket right to any weights passed in. The former text is kept here as
    // > a description of the former state.
    //
    // What is checked now. The requirement "not a blanket ban" stayed in force word for word:
    // a missing project binding must not be replaced with a general ban. So the same public
    // admitted constructor without a recipient still passes and really trains ITS OWN
    // model, but its capability already has an owner, derived from the issuer, and so
    // a SECOND, foreign model under the same capability is refused with a named code.
    //
    // What it does NOT prove. It does not make the assembly name a verifiable identity: under a permitted
    // name one can still create one's own issuer object and obtain a capability over ONE'S OWN
    // model. It proves that such an issue no longer gives a right to SOMEONE ELSE'S weights.
    [Fact]
    public void TheAdmittedConstructorWithoutANamedDestination_StillTrainsItsOwnModel_ButNoLongerAnotherProjectsModel()
    {
        // A real project: its models are needed, the recipient is deliberately not passed here.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // A capability without a NAMED destination: exactly the former issuing path.
        var capabilityWithoutOwner = DpoMutationAdmissionCapability.Issue(new SelfIssuedPermitSource());

        // It has an owner now: issuing without a declared owner is closed.
        Assert.False(string.IsNullOrWhiteSpace(capabilityWithoutOwner.DeclaredOwnerId));

        var checkpointDirectory = NewTemporaryCheckpointDirectory();
        try
        {
            // The very same constructor that refuses in case 13-b must pass here.
            var trainer = new DpoTrainer(
                project.Policy,
                project.Reference,
                checkpointDirectory,
                capabilityWithoutOwner,
                learningRate: DpoTrainer.DefaultLearningRate);

            // The state BEFORE the step: the weight numbers and the optimizer step.
            var weightsBeforeTraining = PolicyWeightsText(project.Policy);
            var optimizerStepBeforeTraining = trainer.ExportOptimizerState().Step;

            // The former path is not merely constructed, it really makes a training step.
            var step = trainer.Step(ExactTrainingPair(), 1);

            // The step took place and named its number.
            Assert.Equal(1, step.Step);

            // The optimizer moved by one step: the mutation really is permitted.
            Assert.Equal(optimizerStepBeforeTraining + 1, trainer.ExportOptimizerState().Step);

            // And the weights changed: the former path stayed working, not just formally passable.
            Assert.NotEqual(weightsBeforeTraining, PolicyWeightsText(project.Policy));

            // But SOMEONE ELSE'S model under the same capability is now refused with a named code:
            // the owner of this issue is already fixed to its own weight set. Before, there was no refusal
            // here at all, and that is exactly how a lesson went to someone else's weights.
            var foreignProject = CaptureRealProjectFromTheSameCheckpoint();
            var foreignDirectory = TemporaryCheckpointDirectoryPath();
            try
            {
                Assert.Equal(
                    DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode,
                    OutcomeOfAdmittedConstructionWithoutRecipient(
                        foreignProject, capabilityWithoutOwner, foreignDirectory));

                // The refusal precedes the change: the other project's directory is not on disk.
                Assert.False(Directory.Exists(foreignDirectory));
            }
            finally
            {
                DeleteTemporaryCheckpointDirectory(foreignDirectory);
            }
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(checkpointDirectory);
        }
    }

    // ── Case 15: an ordinary issue without an owner does not reach live weights ─
    //
    // What is checked and why exactly this way. The server admission has a SECOND issuing method,
    // `IssueDpoMutationAdmissionCapability` in the file
    // 14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs, and it
    // issues a capability WITHOUT a declared owner. The question of the work order was direct: does this
    // capability reach a change of live weights. The answer: it does NOT, and this rests not on an opinion but
    // on a type.
    //
    // That issue returns ANOTHER type, `LogicalDpoMutationAdmissionCapability` from the assembly
    // 21.AgentInfrastructure. The only thing it can do is give a releasable pass; it has
    // neither weights nor a trainer. The trainer accepts only `DpoMutationAdmissionCapability`
    // from the preference training assembly, and only two places issue that one, and both take the owner from
    // the server admission and refuse when the destination is empty.
    //
    // So exactly this is checked here: no entry of the trainer accepts the logical type.
    // If such an entry appears one day, the check will turn red and the hole will have to be closed again.
    //
    // What it does NOT prove. It does not assert that the logical capability is useless or
    // superfluous: it proves only that a change of live weights cannot be reached through it.
    [Fact]
    public void TheOrdinaryOwnerlessCapability_HasNoWayIntoWeightMutation_BecauseTheTrainerNeverAcceptsItsType()
    {
        // The type of the logical capability: exactly the one issued by an ordinary issue without an owner.
        var logicalCapabilityType = typeof(LogicalDpoMutationAdmissionCapability);

        // All the entries of the trainer: public and non-public constructors and all its creation methods.
        var trainerEntryPoints = typeof(DpoTrainer)
            .GetConstructors(System.Reflection.BindingFlags.Public |
                             System.Reflection.BindingFlags.NonPublic |
                             System.Reflection.BindingFlags.Instance)
            .Cast<System.Reflection.MethodBase>()
            .Concat(typeof(DpoTrainer)
                .GetMethods(System.Reflection.BindingFlags.Public |
                            System.Reflection.BindingFlags.NonPublic |
                            System.Reflection.BindingFlags.Static))
            .ToArray();

        // The trainer does have entries: an empty list would mean that the check looks into emptiness.
        Assert.NotEmpty(trainerEntryPoints);

        // No entry accepts the logical capability with any of its arguments.
        var entryPointsAcceptingTheLogicalCapability = trainerEntryPoints
            .Where(entryPoint => entryPoint.GetParameters()
                .Any(parameter => parameter.ParameterType == logicalCapabilityType))
            .Select(entryPoint => entryPoint.Name)
            .ToArray();

        Assert.Empty(entryPointsAcceptingTheLogicalCapability);

        // But the trainer does accept the owner-carrying type: the comparison has not degenerated into "accepts nothing".
        Assert.Contains(
            trainerEntryPoints,
            entryPoint => entryPoint.GetParameters()
                .Any(parameter => parameter.ParameterType == typeof(DpoMutationAdmissionCapability)));
    }

    // ── Case 16: the ordinary branch delivers a lesson to a NAMED recipient ─────
    //
    // What was repaired. The ordinary branch of the trainer factory
    // (`18.CapabilityTraining/LlmIngredientLogicalUnits.cs`) held a weight change capability
    // with a declared owner but passed no recipient at all. So the lesson went not to an
    // address but over all the values of the PASSED model: whoever passed the model decided whose weights
    // would change. Now this branch captures a real recipient in the same way as
    // the exact material branch, and passes it to the trainer.
    //
    // An honest fact, established by measurement and not by assumption. The SET of values that
    // actually move does NOT change because of this repair: applying the overlays removes the gradient
    // from all the base values, so "all the values with a gradient" and "the recipient's bindings" are
    // one and the same set. I checked this directly and got 4 against 4. What was repaired is not
    // the mobility of the weights but the ABILITY TO CHECK whose weights they are: before, there was no address at all,
    // now there is one and it is compared.
    //
    // How this is visible here. The optimizer memory of the addressed trainer is bound exactly to the keys
    // of the named recipient, that is, the lesson now has an exact address. And this address works:
    // a capability of ANOTHER owner over the same recipient is refused with a named code.
    //
    // What this case does NOT prove. It does not measure the quality of training and does not say that the prepared
    // continuation branch is addressed too: that branch accepts no recipient, and its fate is
    // a separate decision of the architect.
    [Fact]
    public void TheOrdinaryBranchShape_AddressesTheNamedRecipientInsteadOfEveryParameterOfThePassedModel()
    {
        // A real project to which the lesson is addressed.
        var addressed = CaptureRealProjectFromTheSameCheckpoint();

        // One owner ledger for the whole issuer: exactly how the server holds it.
        var sharedLedger = new DpoMutationOwnerLedger();

        // A capability of an ordinary issuer with a declared owner, as on the product path.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        var addressedDirectory = NewTemporaryCheckpointDirectory();
        try
        {
            // The form that the ordinary branch builds NOW: a named recipient, a profile that is not
            // invented (empty), the reference answer memory switched off: exactly the arguments that
            // the branch passes in the product.
            var addressedTrainer = DpoTrainer.CreateForProjectLora(
                addressed.Policy, addressed.Reference, addressedDirectory, issued.Value!,
                addressed.Recipient, profile: null, proof: null, observer: null,
                captureRandomState: null, restoreRandomState: null,
                referenceScoreCacheCapacity: 0);

            // A real training step of the addressed trainer.
            addressedTrainer.Step(ExactTrainingPair(), 1);

            // The lesson has an exact address: the optimizer memory is bound EXACTLY to the keys of the named
            // recipient, not to an arbitrary set of values of the passed model.
            var addressedKeys = addressedTrainer.ExportOptimizerState().Entries
                .Select(entry => entry.Key).OrderBy(key => key, StringComparer.Ordinal).ToArray();
            Assert.Equal(
                addressed.Recipient.Bindings.Select(binding => binding.Key)
                    .OrderBy(key => key, StringComparer.Ordinal),
                addressedKeys);

            // And the address IS COMPARED: a capability of another owner over the same recipient
            // is refused with a named code of the owner ledger.
            var foreignOwner = LeaseWithDestination(DestinationOfProjectTwo, sharedLedger)
                .IssueDpoTrainerMutationAdmissionCapability();
            Assert.True(foreignOwner.IsSuccess, foreignOwner.ErrorMessage);
            Assert.Equal(
                DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode,
                OutcomeOfAdmitting(addressed, foreignOwner.Value!));
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(addressedDirectory);
        }
    }

    // ── Case 17: when the results directory is created on the ordinary branch ───
    //
    // What this check protects. The ordinary branch of the trainer factory used to be built with the public
    // admitted constructor, and that one created the results directory AT ONCE on construction. When
    // the branch was moved to the internal project overlay factory for the sake of the lesson's address, together
    // with the address it would silently have received another directory creation time as well: that factory
    // postpones the creation until the first publication. This is a behaviour change that nobody ordered.
    //
    // What is checked. The form of the ordinary branch creates the directory right on construction, while the form of the
    // exact material branch does not. Both outcomes are observed as the state of the disk, that is, as
    // a value, not as the fact of a failure.
    //
    // What it does NOT prove. It says nothing about the content of the directory or about publication: it
    // compares only the moment when it appears.
    [Fact]
    public void TheOrdinaryBranchShape_CreatesItsCheckpointDirectoryAtConstruction_WhileTheExactMaterialShapeDoesNot()
    {
        // Two real projects: one is built as the ordinary branch, the other as exact material.
        var ordinary = CaptureRealProjectFromTheSameCheckpoint();
        var exact = CaptureRealProjectFromTheSameCheckpoint();

        // Capabilities of an ordinary issuer with different project destinations.
        var issuedOrdinary = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        var issuedExact = LeaseWithDestination(DestinationOfProjectTwo, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issuedOrdinary.IsSuccess, issuedOrdinary.ErrorMessage);
        Assert.True(issuedExact.IsSuccess, issuedExact.ErrorMessage);

        // The paths of directories that are not on disk yet.
        var ordinaryDirectory = TemporaryCheckpointDirectoryPath();
        var exactDirectory = TemporaryCheckpointDirectoryPath();
        try
        {
            // The initial state: neither directory exists.
            Assert.False(Directory.Exists(ordinaryDirectory));
            Assert.False(Directory.Exists(exactDirectory));

            // The form of the ordinary branch: the directory must appear right on construction.
            _ = DpoTrainer.CreateForProjectLora(
                ordinary.Policy, ordinary.Reference, ordinaryDirectory, issuedOrdinary.Value!,
                ordinary.Recipient, profile: null, proof: null, observer: null,
                captureRandomState: null, restoreRandomState: null,
                referenceScoreCacheCapacity: 0,
                inputVersion: DpoExecutionProfile.FullSequenceInputVersion,
                deferCheckpointDirectory: false);
            Assert.True(
                Directory.Exists(ordinaryDirectory),
                "обычная ветвь обязана создавать каталог результатов при построении, как это " +
                "делал публичный допущенный конструктор до перевода ветви на адрес");

            // The form of the exact material branch: the creation of the directory is postponed until publication.
            _ = DpoTrainer.CreateForProjectLora(
                exact.Policy, exact.Reference, exactDirectory, issuedExact.Value!,
                exact.Recipient, exact.Profile, proof: null, observer: null,
                captureRandomState: null, restoreRandomState: null);
            Assert.False(
                Directory.Exists(exactDirectory),
                "ветвь точного материала каталог при построении не создаёт и не должна начать");
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(ordinaryDirectory);
            DeleteTemporaryCheckpointDirectory(exactDirectory);
        }
    }

    // ── Case 18: THE PRODUCT FORM of the prepared continuation branch ───────────
    //
    // Why this case exists. The family of prepared continuation tests
    // (`Tests/LlmIngredientLogicalUnitTests.cs`) builds a weight change capability WITHOUT
    // a declared owner: `DpoMutationAdmissionCapability.Issue(lease)` with one argument.
    // So it is structurally UNABLE to see an address error on this branch: with an empty declaration
    // the owner comparison exits at once, and any address miss there stays green.
    //
    // But the product is arranged differently. The server lease ALWAYS declares an owner and, with an empty
    // destination, does not issue a capability at all. So on the product path this branch receives
    // a capability WITH a declared owner, and it is exactly this form that we reproduce here:
    // a real issuer, a declared owner, the prepared topology flag.
    //
    // What is asserted now. This branch DOES have an address, and it does not require an overlay recipient:
    // the fingerprint of the set being changed is computed from the live identities of those values of the trained model
    // that require a gradient, that is, from the very set over which the optimizer steps.
    // So one's own model passes, while the model of ANOTHER project, raised from the same checkpoint
    // file, is refused with a named code of the owner ledger before the weights are changed.
    //
    // What it does NOT prove. It does not pass through the training unit itself: it reproduces the
    // form of the trainer that the prepared topology flag chooses, not the whole path from
    // the product executor.
    [Fact]
    public void ProductionFormOfThePreparedBranch_RealIssuerOwnerPlusPreparedFlag_ReachesTheAddressAndRefusesAnotherProjectsModel()
    {
        // Two real projects raised from ONE AND THE SAME checkpoint description:
        // the same numbers and names, different value objects.
        var ownProject = CaptureRealProjectFromTheSameCheckpoint();
        var foreignProject = CaptureRealProjectFromTheSameCheckpoint();

        // They cannot be told apart by content: the weight bytes are equal.
        Assert.Equal(PolicyWeightsText(ownProject.Policy), PolicyWeightsText(foreignProject.Policy));

        // A capability of a REAL issuer: exactly how the server lease issues it in the product.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        // The difference between the product form and the form of the test family: the owner is DECLARED.
        Assert.Equal(DestinationOfProjectOne, issued.Value!.DeclaredOwnerId);

        var ownDirectory = TemporaryCheckpointDirectoryPath();
        var foreignDirectory = TemporaryCheckpointDirectoryPath();
        try
        {
            // POSITIVE: one's own model in the product form REACHES THE ADDRESS and is admitted.
            Assert.Equal(
                MutationWasAdmitted,
                OutcomeOfPreparedContinuationWithoutRecipient(
                    ownProject, issued.Value!, ownDirectory));

            // The state of the other project BEFORE the corruption: the weight numbers and the state of the random stream.
            var foreignWeightsBefore = PolicyWeightsText(foreignProject.Policy);
            var foreignRandomBefore = RandomStateText(foreignProject);

            // NEGATIVE: the same capability over the model of ANOTHER project. The owner is already
            // fixed to its own weight set, so the ledger must name the mismatch.
            Assert.Equal(
                DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode,
                OutcomeOfPreparedContinuationWithoutRecipient(
                    foreignProject, issued.Value!, foreignDirectory));

            // The refusal precedes the change: the other project's directory is not created.
            Assert.False(Directory.Exists(foreignDirectory));

            // The weight numbers of the other project did not change by a single digit.
            Assert.Equal(foreignWeightsBefore, PolicyWeightsText(foreignProject.Policy));

            // The state of the other project's random stream did not move.
            Assert.Equal(foreignRandomBefore, RandomStateText(foreignProject));
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(ownDirectory);
            DeleteTemporaryCheckpointDirectory(foreignDirectory);
        }
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    /// <summary>
    /// A permit source that issues a permit to itself. It exists here not as an example
    /// of the right architecture but as a reproduction of the live bypass: the test assembly can
    /// do this only because its name is entered in the list of permitted assembly names.
    /// </summary>
    // ── Cases 19-24: legitimate explicit joint ownership of an overlay ──────────
    //
    // What exactly was broken. The second half of the comparison fixed a weight set to ONE declared
    // owner forever, for the whole issuer instance. This is the right default ban, since it
    // catches a substitution, but one overlay can be genuinely shared by two projects, and then
    // an honest lesson of the second co-owner was refused on a par with a substitution, with the code
    // `DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER`. There was no joint ownership contract in the product
    // at all.
    //
    // What it became. Joint ownership is admitted, but ONLY with a mutual explicit declaration by both
    // sides, and the declaration comes from the server admission, not from the caller. A one-sided
    // declaration does not open the door: otherwise a newcomer would let itself in.
    //
    // What these checks do NOT prove, and I do not claim it. Not a single product producer
    // of admissions fills the field of declared co-owners today, so on the product path the
    // list is empty and the behaviour of sole ownership does not change. Something else is proven here: the contract
    // exists, is reachable through the real capability issuing method and works on both
    // sides. The producer of the declarations is a separate work and the data of the project owner. The assembly
    // name does not become a verifiable identity from this repair either, and the entry "be the first to fix
    // someone else's overlay in a fresh scope" is still caught only by a trusted list
    // "project → its model", the named remainder of record 119 of the unified transfer register.

    // ── Case 19: LEGITIMATE joint ownership reaches a real training step ────────
    //
    // What is checked. Two projects declared each other co-owners of one overlay. The first
    // fixes the weight set to itself, the second comes to THE SAME live weight object with its own
    // lease, and it is not merely admitted but makes a real training step from which the weight numbers
    // really change.
    //
    // Why the second one needs its own lease. The scope of the fixing "owner → weight set"
    // is limited to one lease. Its own lease means its own scope, in which the second owner
    // has not fixed anything yet, that is, the first half of the comparison lets it through, and the decision is made
    // entirely by the second half, exactly the one that this repair changes.
    //
    // What it does NOT prove. It does not measure the quality of training and does not say that the model
    // learned anything: it shows that the weight change path is open to a legitimate co-owner.
    [Fact]
    public void LegalSharedOwnership_SecondDeclaredCoOwner_TrainsTheSameWeights_AndTheyActuallyChange()
    {
        // One ledger for two: exactly how the issuer passes it into its leases.
        var sharedLedger = new DpoMutationOwnerLedger();

        // The lease of the first project, which declared the second project a co-owner.
        var capabilityOfProjectOne = LeaseWithDestination(
                DestinationOfProjectOne, sharedLedger, new[] { DestinationOfProjectTwo })
            .IssueDpoTrainerMutationAdmissionCapability();

        // The lease of the second project, which declared the first one a co-owner: the declaration is MUTUAL.
        var capabilityOfProjectTwo = LeaseWithDestination(
                DestinationOfProjectTwo, sharedLedger, new[] { DestinationOfProjectOne })
            .IssueDpoTrainerMutationAdmissionCapability();

        // Both issues took place: the project destination is named in both.
        Assert.True(capabilityOfProjectOne.IsSuccess, capabilityOfProjectOne.ErrorMessage);
        Assert.True(capabilityOfProjectTwo.IsSuccess, capabilityOfProjectTwo.ErrorMessage);

        // ONE real project: it is its live weight objects that two owners share.
        var sharedProject = CaptureRealProjectFromTheSameCheckpoint();

        // The first owner legitimately fixes this weight set to itself.
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfProjectOne.Value!));

        // Its own results directory for the duration of this check: the step publishes a receipt into it.
        var checkpointDirectory = NewTemporaryCheckpointDirectory();
        try
        {
            // THE MAIN POINT: the second declared co-owner reaches THE SAME live weight object.
            var trainerOfProjectTwo = TrainerOverProjectIn(
                sharedProject, capabilityOfProjectTwo.Value!, checkpointDirectory);

            // The weight numbers before the training step of the second co-owner.
            var weightsBeforeTraining = PolicyWeightsText(sharedProject.Policy);

            // A real training step of the second co-owner over the shared overlay.
            var step = trainerOfProjectTwo.Step(ExactTrainingPair(), 1);

            // The step took place and named its number: this is not a quiet skip.
            Assert.Equal(1, step.Step);

            // And the weights REALLY changed: the admission was not an empty permission.
            Assert.NotEqual(weightsBeforeTraining, PolicyWeightsText(sharedProject.Policy));
        }
        finally
        {
            // The directory of this check is deleted: no temporary surface remains on disk.
            DeleteTemporaryCheckpointDirectory(checkpointDirectory);
        }
    }

    // ── Case 20: FOREIGN access to a shared overlay is refused before the weights are changed ──
    //
    // What is checked. Joint ownership is not an open door. Two projects declared each other
    // co-owners; a third project, which nobody named and which itself named nobody,
    // comes to the same weight set and receives a refusal with the former named code, before
    // anything at all has changed.
    //
    // How this is measured. The outcome is observed as a VALUE: either a refusal code or the acceptance string.
    // So a loss of the comparison fails on a comparison of two strings, within bounds, not with a crash.
    [Fact]
    public void AForeignOwnerOfSharedWeights_IsRefusedByTheNamedCode_BeforeAnythingChanges()
    {
        // One ledger for all three: that is how the issuer holds it per instance.
        var sharedLedger = new DpoMutationOwnerLedger();

        // Two legitimate co-owners with a mutual declaration.
        var capabilityOfProjectOne = LeaseWithDestination(
                DestinationOfProjectOne, sharedLedger, new[] { DestinationOfProjectTwo })
            .IssueDpoTrainerMutationAdmissionCapability();
        var capabilityOfProjectTwo = LeaseWithDestination(
                DestinationOfProjectTwo, sharedLedger, new[] { DestinationOfProjectOne })
            .IssueDpoTrainerMutationAdmissionCapability();

        // A third project without any declaration: it named nobody and nobody named it.
        var capabilityOfProjectThree = LeaseWithDestination(DestinationOfProjectThree, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();

        Assert.True(capabilityOfProjectOne.IsSuccess, capabilityOfProjectOne.ErrorMessage);
        Assert.True(capabilityOfProjectTwo.IsSuccess, capabilityOfProjectTwo.ErrorMessage);
        Assert.True(capabilityOfProjectThree.IsSuccess, capabilityOfProjectThree.ErrorMessage);

        // The shared overlay of the two legitimate co-owners.
        var sharedProject = CaptureRealProjectFromTheSameCheckpoint();

        // Both legitimate co-owners are admitted: this is exactly what makes the overlay shared.
        var trainerOfProjectOne = AdmitTrainerOverProject(sharedProject, capabilityOfProjectOne.Value!);
        Assert.NotNull(trainerOfProjectOne);
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfProjectTwo.Value!));

        // A snapshot of the state BEFORE the attempt at foreign access: weights, optimizer, random stream.
        var weightsBefore = PolicyWeightsText(sharedProject.Policy);
        var optimizerBefore = OptimizerStateText(trainerOfProjectOne);
        var randomBefore = RandomStateText(sharedProject);

        // FOREIGN ACCESS: the third project presents its capability over the shared overlay.
        var observedOutcome = OutcomeOfAdmitting(sharedProject, capabilityOfProjectThree.Value!);

        // The boundary must name the reason for the refusal with the former code: no new codes were introduced.
        Assert.Equal(DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode, observedOutcome);

        // The refusal happened BEFORE the weights were changed: all the values are the same.
        Assert.Equal(weightsBefore, PolicyWeightsText(sharedProject.Policy));

        // The step and both optimizer moments did not move.
        //
        // The honest limit of this line, named directly: in THIS case it is vacuous by
        // construction. The first owner's trainer does not step here even once, and the refused side
        // builds its own separate trainer object or builds none at all, so the comparison will be
        // green with any breakage of the product. The line is kept as a guard against a future edit
        // that starts stepping on this path; the proof "before the weights are changed" in this case
        // is carried by the line about the weight numbers above, not by this one.
        Assert.Equal(optimizerBefore, OptimizerStateText(trainerOfProjectOne));

        // The state of the random stream did not change.
        //
        // The honest limit of this line: the harness is created with zero dropout probability, so
        // the stream positions here are constant zeros. The comparison proves that nothing moved;
        // it does not measure the reproducibility of a rich random trajectory.
        Assert.Equal(randomBefore, RandomStateText(sharedProject));
    }

    // ── Case 21: only the HOLDER declared, and that is not enough ───────────────
    //
    // What is checked. The first project fixed the weight set, declaring the second one a co-owner. The second
    // comes WITHOUT a declaration. There is no reciprocity, so it is a refusal with the former named code.
    //
    // Why this case is needed. It proves that the condition is precisely MUTUAL. If the declaration
    // of one side were enough for the comparison, there would be a pass here.
    [Fact]
    public void OnlyTheHolderDeclaredSharing_AndTheNewcomerDeclaredNoOne_IsRefusedByTheNamedCode()
    {
        // The shared ledger of the issuer.
        var sharedLedger = new DpoMutationOwnerLedger();

        // The holder declares the second project a co-owner.
        var capabilityOfHolder = LeaseWithDestination(
                DestinationOfProjectOne, sharedLedger, new[] { DestinationOfProjectTwo })
            .IssueDpoTrainerMutationAdmissionCapability();

        // But the second project itself declares nobody.
        var capabilityOfNewcomer = LeaseWithDestination(DestinationOfProjectTwo, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();

        Assert.True(capabilityOfHolder.IsSuccess, capabilityOfHolder.ErrorMessage);
        Assert.True(capabilityOfNewcomer.IsSuccess, capabilityOfNewcomer.ErrorMessage);

        // One real weight set to which both will come.
        var sharedProject = CaptureRealProjectFromTheSameCheckpoint();

        // The holder legitimately fixes the weight set to itself.
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfHolder.Value!));

        // The second comes without its own declaration: half of the reciprocity is missing, so a refusal.
        Assert.Equal(
            DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode,
            OutcomeOfAdmitting(sharedProject, capabilityOfNewcomer.Value!));
    }

    // ── Case 22: only the NEWCOMER declared, and it does not let itself in ──────
    //
    // What is checked. The reverse half of case 21 and the more important of the two. The first project
    // fixed the weight set without declaring anybody. The second comes, declaring the first a co-owner.
    // A refusal with the former named code.
    //
    // Why this case is needed. The declaration lies in an OPEN record of the server admission, that is,
    // the caller can technically set it. If the newcomer's own declaration were enough,
    // this field would be a ready-made bypass lever: anyone would declare whomever they liked a co-owner and
    // reach someone else's weights. This case is precisely the proof that there is no such lever.
    [Fact]
    public void OnlyTheNewcomerDeclaredSharing_CannotLetItselfIn_AndIsRefusedByTheNamedCode()
    {
        // The shared ledger of the issuer.
        var sharedLedger = new DpoMutationOwnerLedger();

        // The holder declares nobody: ordinary sole ownership.
        var capabilityOfHolder = LeaseWithDestination(DestinationOfProjectOne, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();

        // But the newcomer declares the holder its co-owner, that is, ONE-SIDEDLY.
        var capabilityOfNewcomer = LeaseWithDestination(
                DestinationOfProjectTwo, sharedLedger, new[] { DestinationOfProjectOne })
            .IssueDpoTrainerMutationAdmissionCapability();

        Assert.True(capabilityOfHolder.IsSuccess, capabilityOfHolder.ErrorMessage);
        Assert.True(capabilityOfNewcomer.IsSuccess, capabilityOfNewcomer.ErrorMessage);

        // One real weight set.
        var sharedProject = CaptureRealProjectFromTheSameCheckpoint();

        // The holder legitimately fixes it to itself.
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfHolder.Value!));

        // The newcomer does not let itself in: the holder's declaration does not name it.
        Assert.Equal(
            DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode,
            OutcomeOfAdmitting(sharedProject, capabilityOfNewcomer.Value!));
    }

    // ── Case 23: the ordinary issuing path delivers the declaration from the admission ──
    //
    // What is checked. The declared co-owners reach the issued capability through the REAL
    // product method of issuing the trainer's capability, not only through a direct call of the ledger. And in
    // the reverse direction: without a declaration in the admission the capability's list is empty.
    //
    // What it does NOT prove, and this is the same limit as in case 10: the lease is created directly
    // here, so the check measures the ISSUE, not how the product fills the admission field.
    // Nobody can fill this field today: there is no producer of declarations in the product.
    [Fact]
    public void OrdinaryIssuer_CarriesTheDeclaredSharedOwnersFromTheServerAdmission()
    {
        // A lease in whose admission a co-owner is declared.
        var issuedWithSharing = LeaseWithDestination(
                DestinationOfProjectOne, sharedLedger: null, new[] { DestinationOfProjectTwo })
            .IssueDpoTrainerMutationAdmissionCapability();

        // The capability is issued, the owner is the destination from the admission, the co-owners are the very same ones.
        Assert.True(issuedWithSharing.IsSuccess, issuedWithSharing.ErrorMessage);
        Assert.Equal(DestinationOfProjectOne, issuedWithSharing.Value!.DeclaredOwnerId);
        Assert.Equal(
            new[] { DestinationOfProjectTwo },
            issuedWithSharing.Value!.DeclaredSharedOwnerIds);

        // A lease without a declaration of co-owners: the former path of sole ownership.
        var issuedWithoutSharing = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();

        // The capability is issued, and its list of declared co-owners is empty.
        Assert.True(issuedWithoutSharing.IsSuccess, issuedWithoutSharing.ErrorMessage);
        Assert.Empty(issuedWithoutSharing.Value!.DeclaredSharedOwnerIds);
    }

    // ── Case 24: a second honest entry of an ALREADY ADMITTED co-owner ──────────
    //
    // What this check protects, and this is a real defect found by the architect in the first
    // version of the repair. The weight set is fixed to two legitimate co-owners. The second one enters
    // once more, from another lease in whose admission the declaration is not repeated. Without the early check
    // "it is already admitted", the reciprocity loop would reach the record of the FIRST co-owner, would see that
    // the newcomer's current declaration is empty, and would refuse the legitimate co-owner on its own
    // weight set with the misleading reason "the declaration is one-sided". There is no one-sided
    // declaration there: there is simply one that was not repeated.
    //
    // Why admission without a repeated declaration is safe here. To get into the list of
    // the admitted, the owner already passed the mutual comparison at the time it was entered there.
    //
    // What it does NOT prove, and this is a named limit, not an omission: withdrawal of joint
    // ownership is not introduced by this repair at all. One that is admitted stays admitted while the
    // issuer instance is alive. Withdrawal by default through an unrepeated declaration would be a new
    // ownership policy, that is, a decision of the project owner.
    [Fact]
    public void AnAlreadyAdmittedCoOwner_PassesASecondHonestRun_EvenWithoutRepeatingTheDeclaration()
    {
        // The shared ledger of the issuer.
        var sharedLedger = new DpoMutationOwnerLedger();

        // Two legitimate co-owners with a mutual declaration.
        var capabilityOfProjectOne = LeaseWithDestination(
                DestinationOfProjectOne, sharedLedger, new[] { DestinationOfProjectTwo })
            .IssueDpoTrainerMutationAdmissionCapability();
        var capabilityOfProjectTwo = LeaseWithDestination(
                DestinationOfProjectTwo, sharedLedger, new[] { DestinationOfProjectOne })
            .IssueDpoTrainerMutationAdmissionCapability();

        Assert.True(capabilityOfProjectOne.IsSuccess, capabilityOfProjectOne.ErrorMessage);
        Assert.True(capabilityOfProjectTwo.IsSuccess, capabilityOfProjectTwo.ErrorMessage);

        // The shared overlay.
        var sharedProject = CaptureRealProjectFromTheSameCheckpoint();

        // Both legitimate co-owners are admitted to one weight set.
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfProjectOne.Value!));
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfProjectTwo.Value!));

        // A third lease of THE SAME second project, in whose admission no co-owners are declared.
        var repeatCapabilityOfProjectTwo =
            LeaseWithDestination(DestinationOfProjectTwo, sharedLedger)
                .IssueDpoTrainerMutationAdmissionCapability();

        // The issue took place, and it really has no declaration: this is exactly the material of the case.
        Assert.True(repeatCapabilityOfProjectTwo.IsSuccess, repeatCapabilityOfProjectTwo.ErrorMessage);
        Assert.Empty(repeatCapabilityOfProjectTwo.Value!.DeclaredSharedOwnerIds);

        // THE MAIN POINT: an already admitted co-owner passes again. The outcome is observed as a VALUE,
        // so a loss of the early check "it is already admitted" turns red by a comparison of two strings within
        // bounds, not by a crash. The harness calls the acceptance string "подмена принята" ("substitution accepted")
        // after the first case that introduced it; here it simply means "the boundary let it through".
        Assert.Equal(
            SubstitutionWasAdmitted,
            OutcomeOfAdmitting(sharedProject, repeatCapabilityOfProjectTwo.Value!));
    }

    // ── Case 25: reciprocity is needed with EVERY admitted owner, not with the first one found ──
    //
    // What this check protects. In the ledger, reciprocity is checked with ALL the already admitted
    // owners of the weight set. This is a strong safety claim, and before this case nothing
    // proved it: case 20 does not prove it, because there the third project is named
    // by NEITHER of the two, and the loop refuses on the very first record without reaching the second. The branch
    // "the first named it, the second did not" was not executed by any check at all.
    //
    // What is built here. The first and the second projects declared each other and both are admitted to one
    // overlay. On fixing, the first ALSO named the third project a co-owner, while the second did not.
    // The third declares both co-owners. So there is reciprocity with the first, and none with the second.
    //
    // What must happen. A refusal with the former named code, before the weights are changed. If the decision
    // were made by the first matching admitted owner, two co-owners would let in
    // a third that one of them did not name.
    //
    // How this is measured. The outcome is observed as a VALUE, so a decision by the first match
    // turns red by a comparison of two strings within bounds, not by a crash.
    [Fact]
    public void MutualDeclarationIsRequiredWithEveryAdmittedOwner_NotOnlyWithTheFirstMatch()
    {
        // The shared ledger of the issuer: all three leases look into one and the same ledger.
        var sharedLedger = new DpoMutationOwnerLedger();

        // The first owner declares both the second and the third projects co-owners.
        var capabilityOfProjectOne = LeaseWithDestination(
                DestinationOfProjectOne,
                sharedLedger,
                new[] { DestinationOfProjectTwo, DestinationOfProjectThree })
            .IssueDpoTrainerMutationAdmissionCapability();

        // The second owner declares ONLY the first a co-owner: it did not name the third project.
        var capabilityOfProjectTwo = LeaseWithDestination(
                DestinationOfProjectTwo, sharedLedger, new[] { DestinationOfProjectOne })
            .IssueDpoTrainerMutationAdmissionCapability();

        // The third owner declares both co-owners, but the declaration of one side is not enough.
        var capabilityOfProjectThree = LeaseWithDestination(
                DestinationOfProjectThree,
                sharedLedger,
                new[] { DestinationOfProjectOne, DestinationOfProjectTwo })
            .IssueDpoTrainerMutationAdmissionCapability();

        Assert.True(capabilityOfProjectOne.IsSuccess, capabilityOfProjectOne.ErrorMessage);
        Assert.True(capabilityOfProjectTwo.IsSuccess, capabilityOfProjectTwo.ErrorMessage);
        Assert.True(capabilityOfProjectThree.IsSuccess, capabilityOfProjectThree.ErrorMessage);

        // The shared overlay of the two legitimate co-owners.
        var sharedProject = CaptureRealProjectFromTheSameCheckpoint();

        // The first fixes the weight set to itself, with a declaration of two names.
        var trainerOfProjectOne = AdmitTrainerOverProject(sharedProject, capabilityOfProjectOne.Value!);
        Assert.NotNull(trainerOfProjectOne);

        // The second is legitimately admitted: with the first one the declaration is mutual.
        Assert.NotNull(AdmitTrainerOverProject(sharedProject, capabilityOfProjectTwo.Value!));

        // A snapshot of the state BEFORE the third one's attempt: weights, optimizer, random stream.
        var weightsBefore = PolicyWeightsText(sharedProject.Policy);
        var optimizerBefore = OptimizerStateText(trainerOfProjectOne);
        var randomBefore = RandomStateText(sharedProject);

        // The third comes to the shared overlay. With the FIRST admitted owner it has reciprocity,
        // so a decision by the first match would let it in. With the SECOND there is none.
        var observedOutcome = OutcomeOfAdmitting(sharedProject, capabilityOfProjectThree.Value!);

        // The boundary must get to the second admitted owner and refuse with the former code.
        Assert.Equal(DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode, observedOutcome);

        // The refusal happened BEFORE the weights were changed: all the values are the same.
        Assert.Equal(weightsBefore, PolicyWeightsText(sharedProject.Policy));

        // The step and both optimizer moments did not move.
        //
        // The honest limit of this line, named directly: in THIS case it is vacuous by
        // construction. The first owner's trainer does not step here even once, and the refused side
        // builds its own separate trainer object or builds none at all, so the comparison will be
        // green with any breakage of the product. The line is kept as a guard against a future edit
        // that starts stepping on this path; the proof "before the weights are changed" in this case
        // is carried by the line about the weight numbers above, not by this one.
        Assert.Equal(optimizerBefore, OptimizerStateText(trainerOfProjectOne));

        // The state of the random stream did not change. The honest limit of this line is the same as in
        // case 20: dropout is zero, the stream positions are constant zeros, and the comparison proves
        // only immobility, not the reproducibility of a rich random trajectory.
        Assert.Equal(randomBefore, RandomStateText(sharedProject));
    }

    // ── Case 26: the snapshot of a declaration is NOT widened after the fact ────
    //
    // What this check protects. An owner's declaration is written into the ledger as a snapshot at the moment
    // of fixing, and a later entry does not widen it: the guard "it is already admitted" bypasses
    // the adding of a record. The whole ban on letting oneself in rests on this snapshot: if a declaration can
    // be added to after the fact, an owner that has already fixed the weight set will widen its declaration
    // with a second entry and let in anyone.
    //
    // Why case 24 does not prove this. There the repeated entry takes a lease with an EMPTY
    // declaration, that is, what is proven is the PASSAGE of one already admitted, not the IMMUTABILITY of the snapshot. If
    // a future rework moves the adding of a record out from under the guard, widening after the fact
    // will open up, while all the former cases will stay green.
    //
    // What is built here. The first owner fixes the weight set with an EMPTY declaration. The same
    // first owner returns with a declaration that names the third project. The third project
    // comes with a declaration that names the first. A refusal is mandatory: the saved snapshot of the first
    // owner has stayed empty.
    [Fact]
    public void ARepeatWithAWiderDeclaration_DoesNotExtendTheStoredSnapshot_AndTheThirdProjectStaysRefused()
    {
        // The shared ledger of the issuer: all three leases look into one and the same ledger.
        var sharedLedger = new DpoMutationOwnerLedger();

        // The first lease of the first project: no co-owners are declared at all.
        var firstRunOfProjectOne = LeaseWithDestination(DestinationOfProjectOne, sharedLedger)
            .IssueDpoTrainerMutationAdmissionCapability();

        // The second lease of THE SAME first project, now with a declaration of the third project.
        var widenedRunOfProjectOne = LeaseWithDestination(
                DestinationOfProjectOne, sharedLedger, new[] { DestinationOfProjectThree })
            .IssueDpoTrainerMutationAdmissionCapability();

        // The third project declares the first a co-owner: the second half of an imaginary reciprocity.
        var capabilityOfProjectThree = LeaseWithDestination(
                DestinationOfProjectThree, sharedLedger, new[] { DestinationOfProjectOne })
            .IssueDpoTrainerMutationAdmissionCapability();

        Assert.True(firstRunOfProjectOne.IsSuccess, firstRunOfProjectOne.ErrorMessage);
        Assert.True(widenedRunOfProjectOne.IsSuccess, widenedRunOfProjectOne.ErrorMessage);
        Assert.True(capabilityOfProjectThree.IsSuccess, capabilityOfProjectThree.ErrorMessage);

        // The widened lease really carries the declaration: this is the material of the case, not a guess.
        Assert.Empty(firstRunOfProjectOne.Value!.DeclaredSharedOwnerIds);
        Assert.Equal(
            new[] { DestinationOfProjectThree },
            widenedRunOfProjectOne.Value!.DeclaredSharedOwnerIds);

        // One real weight set.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // The first entry fixes the weight set to the first owner with an EMPTY snapshot.
        Assert.NotNull(AdmitTrainerOverProject(project, firstRunOfProjectOne.Value!));

        // The second entry of the same owner with a wider declaration passes as an honest
        // repeat, but it must not widen the saved snapshot.
        Assert.NotNull(AdmitTrainerOverProject(project, widenedRunOfProjectOne.Value!));

        // THE MAIN POINT: the third project is refused all the same, because the first owner's snapshot is empty.
        // If the repeated entry overwrote the snapshot, the acceptance string would stand here.
        Assert.Equal(
            DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode,
            OutcomeOfAdmitting(project, capabilityOfProjectThree.Value!));
    }

    private sealed class SelfIssuedPermitSource : IDpoMutationAdmissionIssuer
    {
        /// <summary>Issues a dummy permit: for the owner comparison only the fact of issuing matters.</summary>
        public IDisposable AcquireDpoTrainerMutationPermit()
            => new CancellationTokenSource();
    }

    // ── The harness of real recipients (cases 7-10) ─────────────────────────────
    //
    // The former cases 2-5 use strings that are different in advance, "ref-alpha/ref-beta". Such
    // strings do NOT reproduce the defect: they differ already at the input, while the whole defect being examined
    // was that for two real recipients from one checkpoint file
    // the former fingerprint matched. That is why the real path "recipient producer →
    // trainer" is built below: a pair of models, installed overlays, a captured recipient.

    /// <summary>The destination of the first project: this is how the server admission declares it.</summary>
    private const string DestinationOfProjectOne = "sha256:политика-проекта-один";

    /// <summary>The destination of the second project.</summary>
    private const string DestinationOfProjectTwo = "sha256:политика-проекта-два";

    /// <summary>The destination of the third project: it has declared joint ownership with nobody.</summary>
    private const string DestinationOfProjectThree = "sha256:политика-проекта-три";

    /// <summary>The smallest usable model: a byte vocabulary, a short context, one layer.</summary>
    private static readonly ModelConfig TinyConfig = new()
    {
        VocabSize = 256, ContextLen = 8, HiddenDim = 8,
        NumLayers = 1, NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 16
    };

    /// <summary>The tokenizer for taking the execution profile: trained once for the whole harness.</summary>
    private static readonly Tokenizer.BpeTokenizer SharedTokenizer = TrainedTokenizer();

    /// <summary>One real project: its models, overlays, recipient and execution profile.</summary>
    private sealed record RealProject(
        LlmModel Policy,                        // The trained model of this project.
        LlmModel Reference,                     // The frozen reference of this project.
        IReadOnlyList<LoraLinear> Adapters,     // The installed overlays of the trained model.
        LoraConfig Lora,                        // The overlay settings.
        DpoProjectLoraRecipient Recipient,      // The training recipient captured from these objects.
        DpoExecutionProfile Profile,            // The execution profile taken from its bindings.
        string TopologySha256,                  // The fingerprint of the model shape for the randomness snapshot.
        string LoraConfigurationSha256);        // The fingerprint of the overlay settings for the same snapshot.

    // Captures a real project from ONE AND THE SAME checkpoint description: the same
    // numbers, the same overlay settings, the same seeds. Two calls give two projects with
    // equal bytes and different value objects, exactly the material of the defect being examined.
    private static RealProject CaptureRealProjectFromTheSameCheckpoint()
    {
        // The trained and the frozen models have the same size and a reproducible fill.
        var policy = DeterministicModel();
        var reference = DeterministicModel();

        // Overlay settings with zero dropout: there is no training here, no randomness is spent.
        var lora = new LoraConfig { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };

        // Fixed seeds: the pair of overlays is created reproducibly and identically in both calls.
        var seeds = new LoraPairRandomSeedAuthority(73, "tiny.policy", "tiny.reference");

        // Creating the pair of overlays is model preparation, not training.
        var applied = LoraApplicator.ApplyFreshSeededPair(
            policy, reference, lora, seeds.RootInitializationSeed,
            seeds.PolicyDropoutStreamDomain, seeds.ReferenceDropoutStreamDomain);

        // The reference is frozen: its values receive no gradient.
        foreach (var parameter in reference.Parameters())
            parameter.Value.RequiresGrad = false;

        // The training recipient is precisely the overlays of this project's trained model.
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, applied.FirstModelAdapters, lora);

        // The execution profile is taken from a real pair of exact material and from the recipient's bindings.
        var profile = DpoExecutionProfile.Capture(
            DpoExactPairMaterial.CreateBatch(
                SharedTokenizer, "a", "b", "cc",
                DpoTrainerPairCustoms.CreateAdmitted(
                    "a", "b", "cc",
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    DpoPairSideAuthorKind.DeterministicGenerator,
                    "simulation").Admission),
            recipient.Bindings);

        // A ready project with everything the trainer and the random state snapshot need.
        return new RealProject(
            policy, reference, applied.FirstModelAdapters, lora, recipient, profile,
            LoraRandomStateIdentity.ComputeTopologySha256(TinyConfig, lora, seeds),
            LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, seeds));
    }

    // A small model with a reproducible fill of numbers: two calls give equal bytes.
    private static LlmModel DeterministicModel()
    {
        // Creating a model of the given configuration.
        var model = new LlmModel(TinyConfig);

        // A fixed seed: the same numbers at each call and in each run.
        var random = new Random(73);

        // Bias vectors are filled with ones, matrices with small numbers around zero.
        foreach (var parameter in model.Parameters())
            for (var index = 0; index < parameter.Value.Data.Length; index++)
                parameter.Value.Data[index] = parameter.Value.Shape.Rank == 1
                    ? 1
                    : (float)(random.NextDouble() - .5) * .15f;
        return model;
    }

    // The tokenizer is trained on a tiny string: this is data preparation, not model training.
    private static Tokenizer.BpeTokenizer TrainedTokenizer()
    {
        var tokenizer = new Tokenizer.BpeTokenizer();
        tokenizer.Train("fixture", 256);
        return tokenizer;
    }

    // Creates a trainer over the project. The owner comparison triggers right in the trainer's
    // constructor, before the results directory is created and before the first pass of the model, so
    // a successful creation is itself the proof that the boundary let this pair through.
    private static DpoTrainer AdmitTrainerOverProject(
        RealProject project,
        DpoMutationAdmissionCapability capability)
        => DpoTrainer.CreateForProjectLora(
            project.Policy,
            project.Reference,
            // The results directory is not created on this path: its creation is postponed until publication,
            // and there is no publication here. The path exists only as the value of an argument.
            Path.Combine(Path.GetTempPath(), "dpo-owner-identity-" + Guid.NewGuid().ToString("N")),
            capability,
            project.Recipient,
            project.Profile,
            proof: null,
            observer: null,
            captureRandomState: null,
            restoreRandomState: null);

    /// <summary>The string that records the observed outcome of a substitution ACCEPTED by the boundary.</summary>
    private const string SubstitutionWasAdmitted = "подмена принята";

    // Observes the outcome of presenting a capability over a project as a VALUE: either a refusal code
    // or the string "подмена принята" ("substitution accepted"). This way the comparison goes by values within bounds, not by
    // the fact of a failure, and when the former fingerprint formula is brought back exactly the mismatch of the strings is visible.
    private static string OutcomeOfAdmitting(
        RealProject project,
        DpoMutationAdmissionCapability capability)
    {
        try
        {
            // An attempt to create a trainer: it is here that the boundary makes its decision.
            var admitted = AdmitTrainerOverProject(project, capability);

            // The trainer is created, so the boundary ACCEPTED this pair.
            return admitted is null ? "обучатель не создан" : SubstitutionWasAdmitted;
        }
        catch (DpoMutationAdmissionException refusal)
        {
            // The boundary refused: we return exactly the reason code it named.
            return refusal.ErrorCode;
        }
    }

    // All the numbers of the trained model in declaration order as one string: it is used to compare
    // the values before and after the substitution attempt.
    private static string PolicyWeightsText(LlmModel model)
        => string.Join(";", model.Parameters().Select(parameter => string.Join(",", parameter.Value.Data)));

    // The optimizer step and both its moments for each binding as one string: it shows that
    // no training step was performed and the accumulated gradient estimates did not change.
    private static string OptimizerStateText(DpoTrainer trainer)
    {
        // The portable optimizer state of this trainer.
        var state = trainer.ExportOptimizerState();

        // The step and the records for each parameter: the name, the first moment, the second moment.
        return "шаг=" + state.Step + ";" + string.Join(";", state.Entries.Select(entry =>
            entry.Key + "=" + string.Join(",", entry.FirstMoment) + "/" + string.Join(",", entry.SecondMoment)));
    }

    // A snapshot of the trained model's random stream state as one string.
    //
    // The honest limit: the harness is created with zero dropout probability, so the stream positions
    // here are constant zeros. The comparison proves that nothing moved and that not a single
    // pass of the model happened; it does not measure the reproducibility of a rich trajectory.
    private static string RandomStateText(RealProject project)
        => System.Text.Json.JsonSerializer.Serialize(
            project.Policy.CaptureRandomState(
                project.TopologySha256, project.LoraConfigurationSha256, 1));

    // Creates a REAL server lease with a named project destination in the admission and, when it is
    // passed, with the issuer's shared owner ledger, by the same argument by which the server itself
    // passes it. The sealing of a replay and of an executable manifest is not called here at all.
    private static ServerOwnedLegalTrainingTeacherAdmissionLease LeaseWithDestination(
        string destination,
        DpoMutationOwnerLedger? sharedLedger,
        // The declared co-owners of the same overlay in the server admission. The argument is optional and
        // stands last, so the former nineteen calls of this harness are not edited.
        IReadOnlyList<string>? declaredSharedOwners = null)
        => new(
            // The server admission: the project destination is the very field from which the owner is taken.
            new LegalTrainingTeacherAdmission(
                Array.Empty<LegalTrainingTeacherAdmissionReceipt>(),
                0,
                destination,
                Array.Empty<string>())
            {
                // The declaration of co-owners is put into exactly the admission field in which the
                // product carries it; without a declaration the list stays empty, that is, the former behaviour.
                SharedPolicyIdentityRefs = declaredSharedOwners ?? Array.Empty<string>()
            },
            // The permit to change is issued as an ordinary releasable object.
            () => OperationResult<IDisposable>.Ok(new CancellationTokenSource()),
            // The sealing of a training replay is not used by this check.
            _ => OperationResult<LogicalCapabilityTrainingReplayAttestation>.Fail(
                "Эта проверка не запечатывает повтор обучения.", "TEST_UNUSED"),
            // The sealing of an executable manifest is not used either.
            (_, _) => OperationResult<LogicalCapabilityExecutableManifestAttestation>.Fail(
                "Эта проверка не запечатывает паспорт исполняемого файла.", "TEST_UNUSED"),
            // The lease counts as live: the withdrawal of an admission is checked by other tests.
            () => true,
            // Releasing the lease does nothing: it has no resources of its own here.
            () => { },
            // The lifetime of a lease: each lease created here has its own.
            new ServerOwnedLegalTrainingTeacherAdmissionLease.Lifetime(),
            // This check does not need the training content.
            trainingContent: null,
            // The shared owner ledger of the issuer, when the check passes it.
            dpoMutationOwnerLedger: sharedLedger);

    // ── The harness of real training steps (cases 12-14) ────────────────────────

    /// <summary>The string that records the observed outcome of a mutation PERMITTED by the boundary.</summary>
    private const string MutationWasAdmitted = "мутация разрешена";

    // A real admitted preference pair of exact material: it is what the training step receives.
    // Each call builds its own pair, because the step takes the pair for itself.
    private static DpoBatch ExactTrainingPair()
        => DpoExactPairMaterial.CreateBatch(
            SharedTokenizer, "a", "b", "cc",
            DpoTrainerPairCustoms.CreateAdmitted(
                "a", "b", "cc",
                DpoPairSideAuthorKind.DeterministicGenerator,
                DpoPairSideAuthorKind.DeterministicGenerator,
                "simulation").Admission);

    // A trainer over the project in a NAMED results directory: the steps publish receipts there.
    private static DpoTrainer TrainerOverProjectIn(
        RealProject project,
        DpoMutationAdmissionCapability capability,
        string checkpointDirectory)
        => DpoTrainer.CreateForProjectLora(
            project.Policy,
            project.Reference,
            checkpointDirectory,
            capability,
            project.Recipient,
            project.Profile,
            proof: null,
            observer: null,
            captureRandomState: null,
            restoreRandomState: null);

    // The path of this check's own temporary directory. The directory is NOT created yet: case 13
    // proves exactly that the refusal happens before it appears on disk.
    private static string TemporaryCheckpointDirectoryPath()
        => Path.Combine(Path.GetTempPath(), "dpo-owner-recipient-" + Guid.NewGuid().ToString("N"));

    // The same path, but the directory is created at once: needed by the checks that really publish.
    private static string NewTemporaryCheckpointDirectory()
    {
        var path = TemporaryCheckpointDirectoryPath();
        Directory.CreateDirectory(path);
        return path;
    }

    // Deletes the temporary directory of the check together with its content, if it exists.
    private static void DeleteTemporaryCheckpointDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }

    // Observes the outcome of the PUBLIC admitted constructor WITHOUT a project recipient as a
    // VALUE: either a named refusal code or the string "мутация разрешена" ("mutation permitted"). This way the comparison goes
    // by values within bounds, and when the former behaviour is brought back the mismatch of the strings is visible.
    private static string OutcomeOfAdmittedConstructionWithoutRecipient(
        RealProject project,
        DpoMutationAdmissionCapability capability,
        string checkpointDirectory)
    {
        try
        {
            // There is no recipient here deliberately: this constructor does not accept one at all.
            var admitted = new DpoTrainer(
                project.Policy,
                project.Reference,
                checkpointDirectory,
                capability,
                learningRate: DpoTrainer.DefaultLearningRate);

            // The trainer is created, so the boundary let this pair through to changing the weights.
            return admitted is null ? "обучатель не создан" : MutationWasAdmitted;
        }
        catch (DpoMutationAdmissionException refusal)
        {
            // The boundary refused: we return exactly the reason code it named.
            return refusal.ErrorCode;
        }
    }

    // The same observation for the second admitted path without a recipient, the prepared
    // continuation. It is created by a separate method, so it is checked separately too.
    private static string OutcomeOfPreparedContinuationWithoutRecipient(
        RealProject project,
        DpoMutationAdmissionCapability capability,
        string checkpointDirectory)
    {
        try
        {
            // The prepared continuation does not accept a project recipient either.
            var admitted = DpoTrainer.CreateForPreparedContinuation(
                project.Policy,
                project.Reference,
                checkpointDirectory,
                capability,
                DpoTrainer.DefaultLearningRate,
                publicationObserver: null,
                captureRandomState: null,
                restoreRandomState: null);

            // The creation passed, so the path to changing the weights is open here too.
            return admitted is null ? "обучатель не создан" : MutationWasAdmitted;
        }
        catch (DpoMutationAdmissionException refusal)
        {
            // The named refusal code of this path.
            return refusal.ErrorCode;
        }
    }

    // ── The harness of card 2.2 (cases 25-28) ───────────────────────────────────

    // Opens a record of the pair in the ledger the way the ISSUE of a capability does it: with an owner, without
    // a scope and without declared co-owners. Needed by direct ledger calls: since 24.11.2026 the pair
    // is fixed by the issue, not by the first move.
    private static void ReserveIssuanceFor(DpoMutationOwnerLedger ledger, string owner)
        => ledger.ReserveIssuance(owner, scopeId: null, declaredSharedOwnerIds: null);

    // Observes the outcome of a TRAINING STEP as a VALUE: either a named refusal code or the string
    // "мутация разрешена" ("mutation permitted"). The comparison goes by values within bounds, not by the fact of a failure.
    private static string OutcomeOfStep(DpoTrainer trainer, int step)
    {
        try
        {
            // A real training step on an admitted pair of exact material.
            var metrics = trainer.Step(ExactTrainingPair(), step);

            // The step took place, so the boundary accepted the change of weights.
            return metrics is null ? "шаг не выполнен" : MutationWasAdmitted;
        }
        catch (DpoMutationAdmissionException refusal)
        {
            // The boundary refused: we return exactly the reason code it named.
            return refusal.ErrorCode;
        }
    }

    // The numbers of those values of the trained model that are NOT among the recipient's bindings, as one string:
    // it shows whether the change went beyond the issued address.
    private static string WeightsOutsideBindingsText(RealProject project)
    {
        // The names of the recipient's bindings: everything else was not issued to the owner.
        var ownerKeys = project.Recipient.Bindings
            .Select(binding => binding.Key)
            .ToHashSet(StringComparer.Ordinal);

        // The numbers of all the other values in the order of their names: the order is set by the name, not by walking the model.
        return string.Join(";", project.Policy.GetCheckpointParameterEntries()
            .Where(entry => !ownerKeys.Contains(entry.Key))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => entry.Key + "=" + string.Join(",", entry.Parameter.Value.Data)));
    }

    // ── Case 25: a foreign assembly with a suitable name gets no right to SOMEONE ELSE'S weights ──
    //
    // What exactly was broken. Issuing a capability to change live weights did not require a declared
    // owner, and with an empty declaration the owner comparison exited at once. So any assembly with
    // a permitted name issued itself a capability and changed the weights of ANY model passed to it: this
    // is exactly the measured defect of experiment one hundred and twenty-one, where the weight fingerprints in both worlds
    // matched, the product meter diverged by exactly zero, and only the owner differed.
    //
    // What it became. There is no longer any issue without a declared owner: when no destination is passed
    // the owner is derived from the ISSUER itself. So a self-issued capability is fixed to
    // its own weight set and is refused with a named code over the model of ANOTHER project, before
    // even one byte changes.
    //
    // What this case does NOT prove, and I do not claim it. It does not make the assembly name a verifiable
    // identity: obtaining a capability over ONE'S OWN model under a permitted name is still possible
    // (case 1 reproduces this). A strong name or an assembly signature requires a private key and
    // a decision of the project owner: this is the named remainder of card 2.2, and this repair does not need
    // it. Something else is proven here: such an issue no longer gives a right to SOMEONE ELSE'S live weights.
    //
    // How this is measured. The outcome is observed as a VALUE: either a refusal code or the string
    // "подмена принята" ("substitution accepted"). So bringing back the former issue without an owner turns this case red by
    // a comparison of two strings within bounds, not by a crash.
    [Fact]
    public void AForeignAssemblyWithAnAllowedName_GetsNoRightOverAnotherProjectsLiveWeights()
    {
        // Two real projects from ONE checkpoint description: equal bytes, different
        // value objects, exactly the material of the defect being examined.
        var ownProject = CaptureRealProjectFromTheSameCheckpoint();
        var foreignProject = CaptureRealProjectFromTheSameCheckpoint();

        // They cannot be told apart by content: the weight numbers are equal.
        Assert.Equal(PolicyWeightsText(ownProject.Policy), PolicyWeightsText(foreignProject.Policy));

        // A self-issued capability: this test assembly is not any of the product parts
        // and issues the right to itself only because its NAME is entered in the list of permitted names.
        var selfIssued = DpoMutationAdmissionCapability.Issue(new SelfIssuedPermitSource());

        // Such an issue has an owner, and it was not named by the caller: the former door "a right without
        // a declared owner" no longer exists.
        Assert.False(string.IsNullOrWhiteSpace(selfIssued.DeclaredOwnerId));
        Assert.StartsWith("выдающий:", selfIssued.DeclaredOwnerId, StringComparison.Ordinal);

        // The caller cannot name someone else's project destination as the owner: the derived owner
        // is not equal to any of the named destinations.
        Assert.NotEqual(DestinationOfProjectOne, selfIssued.DeclaredOwnerId);
        Assert.NotEqual(DestinationOfProjectTwo, selfIssued.DeclaredOwnerId);

        // ONE'S OWN model is admitted by this issue: the refusal is not a blanket one.
        Assert.NotNull(AdmitTrainerOverProject(ownProject, selfIssued));

        // The state of SOMEONE ELSE'S project before the attempt: the weight numbers and the state of the random stream.
        var foreignWeightsBefore = PolicyWeightsText(foreignProject.Policy);
        var foreignRandomBefore = RandomStateText(foreignProject);

        // THE MAIN POINT: the same self-issued capability over the model of ANOTHER project is refused.
        Assert.Equal(
            DpoMutationOwnerLedger.OwnerWeightsChangedErrorCode,
            OutcomeOfAdmitting(foreignProject, selfIssued));

        // The refusal happened BEFORE the weights were changed: the other project's numbers are the same.
        Assert.Equal(foreignWeightsBefore, PolicyWeightsText(foreignProject.Policy));

        // And the state of the other project's random stream did not move: there was no pass of the model.
        Assert.Equal(foreignRandomBefore, RandomStateText(foreignProject));
    }

    // ── Case 26: a legitimate recipient gets the right, and only its weights change ──
    //
    // Why this case is needed. The protection must be ADDRESSED, not a ban on work. The cases above
    // show refusals; here a permission is shown: a legitimate recipient from an ordinary server
    // issuer makes two real steps, its weights really change, the optimizer memory
    // is bound exactly to its keys.
    //
    // What is new here compared with the former positive control. A comparison of the
    // ACTUALLY changed bytes is added: the numbers of all the values OUTSIDE the recipient's bindings are the same after
    // two steps as before them. This is exactly the product claim of the card, "the changed
    // bytes are reconciled with the owner", observed from outside, by values.
    //
    // What it does NOT prove. It does not measure the quality of training and does not say that the model
    // learned anything: it shows that the permitted address is open, can be walked twice and does not leak.
    [Fact]
    public void TheLawfulRecipientGetsTheRight_AndOnlyItsOwnBindingsChange()
    {
        // A real project: a pair of models, installed overlays, a captured recipient.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // A capability of an ORDINARY issuer: the project destination is taken from the server admission.
        var issued = LeaseWithDestination(DestinationOfProjectOne, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);
        Assert.Equal(DestinationOfProjectOne, issued.Value!.DeclaredOwnerId);

        var checkpointDirectory = NewTemporaryCheckpointDirectory();
        try
        {
            // A trainer over ITS OWN recipient: the owner comparison passed right in the constructor.
            var trainer = TrainerOverProjectIn(project, issued.Value!, checkpointDirectory);

            // The state BEFORE training: the numbers of the owner's bindings, the numbers of everything else and the step.
            var ownWeightsBefore = PolicyWeightsText(project.Policy);
            var outsideBefore = WeightsOutsideBindingsText(project);
            var optimizerStepBefore = trainer.ExportOptimizerState().Step;

            // Two real steps of the legitimate recipient; the outcome of each is observed as a value.
            Assert.Equal(MutationWasAdmitted, OutcomeOfStep(trainer, 1));
            Assert.Equal(MutationWasAdmitted, OutcomeOfStep(trainer, 2));

            // The optimizer made exactly two steps: training really was performed.
            Assert.Equal(optimizerStepBefore + 2, trainer.ExportOptimizerState().Step);

            // The weights changed: the steps were not empty.
            Assert.NotEqual(ownWeightsBefore, PolicyWeightsText(project.Policy));

            // But outside the owner's bindings not a single byte changed.
            Assert.Equal(outsideBefore, WeightsOutsideBindingsText(project));

            // The "outside" string is not empty and contains numbers: otherwise the comparison above would be
            // a comparison of two voids and would pass with any breakage.
            Assert.False(string.IsNullOrWhiteSpace(outsideBefore));
            Assert.Contains(",", outsideBefore, StringComparison.Ordinal);

            // The optimizer memory is bound EXACTLY to the keys of the named recipient.
            Assert.Equal(
                project.Recipient.Bindings.Select(binding => binding.Key)
                    .OrderBy(key => key, StringComparer.Ordinal),
                trainer.ExportOptimizerState().Entries
                    .Select(entry => entry.Key).OrderBy(key => key, StringComparer.Ordinal));
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(checkpointDirectory);
        }
    }

    // ── Case 27: the changed bytes are reconciled with the owner's bindings ─────
    //
    // What is checked and why exactly this way. The owner comparison decides WHOSE lesson is admitted, and decides
    // it BEFORE the step, by the fingerprint of the weight set. It does not observe what actually changed.
    // So after the optimizer step the product reconciles the BYTES themselves: the names of the values whose numbers
    // changed must lie inside the bindings of the admitted owner.
    //
    // The two halves of this case.
    //   The first is the meter itself: the step snapshot compares the live numbers with the copy taken and must
    //   name EXACTLY the value whose number was changed within the data bounds. If the comparison
    //   is broken, for example made to always return an empty list, this half
    //   turns red on a comparison of two strings.
    //   The second is the product path: a legitimate step is observed as a value and must be permitted.
    //   If the product starts stepping wider than the issued address (for example, over all the values of the model
    //   instead of those that require a gradient), the observed value will become the named refusal code
    //   `DPO_TRAINER_MUTATED_WEIGHTS_OUTSIDE_OWNER_BINDINGS`, and this half turns red by the same
    //   comparison of two strings within bounds, without a crash.
    //
    // What it does NOT prove. It does not assert that the owner's weights must change: a step with
    // a zero gradient legitimately changes nothing. Only the reverse inclusion is asserted: not
    // a single changed byte lies outside the owner's bindings.
    [Fact]
    public void ChangedBytesAreCheckedAgainstTheOwnerBindings_AndTheMeasurerNamesExactlyTheChangedWeight()
    {
        // A real project: its models and recipient.
        var project = CaptureRealProjectFromTheSameCheckpoint();

        // ── The first half: the meter of changed bytes itself ──
        //
        // A snapshot of the trained model's state, as the publication wrapper takes it before a step.
        var snapshot = DpoTrainerStepSnapshot.Capture(
            project.Policy, new TrainingLoop.Optimizers.AdamW());

        // Right after it is taken nothing has changed: the meter must not invent changes.
        Assert.Empty(snapshot.KeysWhoseValueBytesChanged());

        // A value OUTSIDE the owner's bindings, which we will change within the data bounds.
        var ownerKeys = project.Recipient.Bindings
            .Select(binding => binding.Key).ToHashSet(StringComparer.Ordinal);
        var outsideEntry = project.Policy.GetCheckpointParameterEntries()
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .First(entry => !ownerKeys.Contains(entry.Key));

        // The original number is remembered EXACTLY: returning it by subtraction will not do, because adding
        // and subtracting one and the same small amount does not have to return the same bits, while the meter
        // compares exactly the bits. I observed this directly: after `+= 0.125f` and `-= 0.125f`
        // the meter still named the value as changed, and it was right.
        var originalValue = outsideEntry.Parameter.Value.Data[0];

        // A change WITHIN THE DATA BOUNDS: one ordinary number is replaced with another valid one. This is not
        // a crash and not an exception.
        outsideEntry.Parameter.Value.Data[0] = originalValue + 0.125f;

        // The meter must name EXACTLY this value and no other.
        Assert.Equal(new[] { outsideEntry.Key }, snapshot.KeysWhoseValueBytesChanged());

        // An exact return of the original number: the second half of the case trains a real model.
        outsideEntry.Parameter.Value.Data[0] = originalValue;
        Assert.Empty(snapshot.KeysWhoseValueBytesChanged());

        // ── The second half: the product path ──
        //
        // A capability of an ordinary issuer and a real step over its own recipient.
        var issued = LeaseWithDestination(DestinationOfProjectTwo, sharedLedger: null)
            .IssueDpoTrainerMutationAdmissionCapability();
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        var checkpointDirectory = NewTemporaryCheckpointDirectory();
        try
        {
            var trainer = TrainerOverProjectIn(project, issued.Value!, checkpointDirectory);

            // The numbers outside the owner's bindings BEFORE the step.
            var outsideBefore = WeightsOutsideBindingsText(project);

            // A legitimate step is permitted: the product does not step wider than the issued address.
            Assert.Equal(MutationWasAdmitted, OutcomeOfStep(trainer, 1));

            // And outside the owner's bindings still not a single byte has changed.
            Assert.Equal(outsideBefore, WeightsOutsideBindingsText(project));
        }
        finally
        {
            DeleteTemporaryCheckpointDirectory(checkpointDirectory);
        }
    }

    // ── Case 28: the pair is fixed by the ISSUE, not by the first move ──────────
    //
    // What exactly was broken. The record of the pair "owner ↔ weight set" was created by the FIRST MOVE: whoever
    // came to the ledger first with a declaration opened it, and together with this move
    // the co-owner declaration by which reciprocity is later decided got into the ledger. So "who the
    // recipient is" was determined by the order of moves, not by the issuing of the right.
    //
    // What it became. The record is opened by the ISSUE, with the issuer's data: the owner, the scope and a snapshot
    // of the co-owner declaration. A move without an opened record is refused with a named code, and
    // the declaration for the reciprocity comparison is taken from the record of the issue, not from the argument of the move.
    //
    // What it does NOT prove. The "weight set" side is still filled in by the first admitted
    // move: the live identity of the weight objects exists only for whoever holds the model, and
    // is not known to the issuer in advance. Full fixing of both sides requires a trusted list
    // "project → its model", the named remainder of the card.
    [Fact]
    public void TheOwnerWeightsPair_IsBoundByIssuance_AndAMoveWithoutIssuanceIsRefused()
    {
        var ledger = new DpoMutationOwnerLedger();

        // A move WITHOUT a preceding issue: formerly it fixed the pair and passed.
        var withoutIssuance = ledger.RequireOwnerMatchesWeights(OwnerAlpha, WeightsOfProjectAlpha);
        Assert.False(withoutIssuance.Admitted);
        Assert.Equal(
            DpoMutationOwnerLedger.IssuanceReservationMissingErrorCode,
            withoutIssuance.ErrorCode);

        // The issue opens a record of the pair, and the very same move now passes.
        ReserveIssuanceFor(ledger, OwnerAlpha);
        var afterIssuance = ledger.RequireOwnerMatchesWeights(OwnerAlpha, WeightsOfProjectAlpha);
        Assert.True(afterIssuance.Admitted, afterIssuance.Human);

        // The co-owner declaration is taken from the record of the ISSUE, not from the argument of the move. The second
        // owner declares reciprocity in its move, but its issue did not declare it, so
        // it does not get someone else's weight set.
        ledger.ReserveIssuance(OwnerBeta, scopeId: null, declaredSharedOwnerIds: null);
        var oneSided = ledger.RequireOwnerMatchesWeights(
            OwnerBeta, WeightsOfProjectAlpha, scopeId: null,
            declaredSharedOwnerIds: new[] { OwnerAlpha });
        Assert.False(oneSided.Admitted);
        Assert.Equal(
            DpoMutationOwnerLedger.WeightsOwnerChangedErrorCode,
            oneSided.ErrorCode);

        // And the issue of a capability opens the record itself: a direct ledger call is not needed here at all.
        var issuedCapability = DpoMutationAdmissionCapability.Issue(
            new SelfIssuedPermitSource(), OwnerBeta, new DpoMutationOwnerLedger());
        issuedCapability.RequireOwnerMatchesWeights(WeightsOfProjectBeta);
    }
}
