// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The bridge of experiment P06-PRIMARY-01 to the product door of the training permit.
//
// Why it is needed. The real preference trainer does not issue a permit to itself:
// the right to change the weights is issued only by the server side of the admission, which lives in
// the continuous learning assembly. An external executable file cannot obtain this
// right, so this single file is compiled INTO the experimental
// copy of the same assembly and simply goes the same product path as a regular
// launch: the data governance decision -> the check -> the projection of the content ->
// the server side of the admission -> the lease by the domain name -> the issue of the permit
// to change the weights.
//
// What it does NOT do: it does not bypass a single check, does not forge the provenance
// of the teacher, does not create the permit itself and does not change a single product file.
//
// It repeats the checked bridge of experiment P05-PRIMARY-01
// (experiments-v2/RP01-MICRO/P0501/src/P0501AdmissionBridge.cs) without a change
// of the order of the checks: only the names of the types and the name of the run are changed.

namespace ContinuousLearning;

using DPO; // The trainer's permit to change the weights itself is taken from here.
using DPO.Models; // The author kind of a pair's side is taken from here.

/// <summary>One open training lease and the permit to change the weights issued by it.</summary>
public sealed class P0601AdmissionSession : IDisposable
{
    private readonly ServerOwnedLegalTrainingTeacherAdmissionLease _lease; // The live lease: while it is open, the permit is valid.
    private readonly Action _revoke; // The revocation of the admission: after the experiment the right must cease to be valid.
    private bool _disposed; // A repeated closing must not revoke a foreign admission.

    internal P0601AdmissionSession(
        ServerOwnedLegalTrainingTeacherAdmissionLease lease,
        DpoMutationAdmissionCapability capability,
        string requestNamespace,
        string contentSha256,
        Action revoke)
    {
        _lease = lease; // The lease is kept so as to close it exactly once.
        Capability = capability; // The permit is given to the training step of this experiment.
        RequestNamespace = requestNamespace; // The domain name of the door: this is not the domain topic of the training.
        ContentSha256 = contentSha256; // The fingerprint of the very rows for which the lease is issued.
        _revoke = revoke; // The liveness switch of the admission.
    }

    /// <summary>The permit that the preference training step accepts.</summary>
    public DpoMutationAdmissionCapability Capability { get; }

    /// <summary>The name of the product door through which this lease passed.</summary>
    public string RequestNamespace { get; }

    /// <summary>The fingerprint of the content of the first row to which the lease is bound.</summary>
    public string ContentSha256 { get; }

    /// <summary>Closes the lease and revokes the admission: after the experiment the right to change the weights is gone.</summary>
    public void Dispose()
    {
        if (_disposed) return; // The second call does nothing.
        _disposed = true; // The mark is set before the actions themselves, so as not to repeat them on an error.
        _revoke(); // First the admission is declared revoked.
        _lease.Dispose(); // Then the lease itself is closed.
    }
}

/// <summary>Takes the rows of the experiment through the product's admission door and gives out the permit to change the weights.</summary>
public static class P0601AdmissionBridge
{
    /// <summary>
    /// Opens one training lease for one arm of the experiment.
    /// The order repeats the regular product launch and skips nothing.
    /// </summary>
    /// <param name="rows">The very same triples "prompt / preferred / rejected" that will go into the training.</param>
    /// <param name="sourceDigestSha256">The fingerprint of the donor's bytes: it becomes the evidence reference of the data governance.</param>
    /// <param name="trainingRunId">The name of the run: only letters, digits and the characters "- _ . :".</param>
    /// <param name="auditSalt">The random salt of the audit journal, no shorter than 32 bytes.</param>
    public static P0601AdmissionSession Open(
        IReadOnlyList<(string Prompt, string Chosen, string Rejected)> rows,
        string sourceDigestSha256,
        string trainingRunId,
        byte[] auditSalt)
    {
        ArgumentNullException.ThrowIfNull(rows); // An empty input must not open a lease.
        if (rows.Count == 0) throw new ArgumentException("P0601_ADMISSION_NO_ROWS", nameof(rows)); // Without rows there is nothing to train.

        // The data governance decision: the licence is accepted, there is no quarantine, the evidence reference
        // points to the fingerprint of the donor's bytes. These are the same fields as in a regular launch.
        var governance = new TrainingDataGovernanceDecision(
            licenseAccepted: true, // The rows of the experiment are taken from the set's donor and were created inside the project.
            isQuarantined: false, // This material has no quarantine.
            evidenceRefs: new[] { "sha256:" + sourceDigestSha256 }); // Exactly one reference to the fingerprint of the original bytes.

        // The rich pairs: both sides are written by the project's deterministic generator,
        // there is no external paid model here.
        var rich = rows.Select(row => new DpoPair(
            row.Prompt,
            row.Chosen,
            row.Rejected,
            "code-documentation", // The name of the product's admission door and not the domain topic of the training.
            DateTimeOffset.UtcNow)
        {
            GovernanceDecision = governance, // The same data governance check as in the product.
            ChosenAuthorship = new DpoPairSideAuthorship(DpoPairSideAuthorKind.DeterministicGenerator), // The preferred side.
            RejectedAuthorship = new DpoPairSideAuthorship(DpoPairSideAuthorKind.DeterministicGenerator) // The rejected side.
        }).ToArray();

        var validated = TrainingDataGovernanceAdmission.Validate(rich); // The regular check of the licence, the quarantine and the evidence.
        if (!validated.IsSuccess) Fail("P0601_GOVERNANCE_REFUSED", validated.ErrorCode, validated.ErrorMessage); // The refusal is not hidden.

        var content = DpoPairTrainingContentAuthority.Project(rich); // The regular projection of the content with the fingerprints of the rows.
        if (!content.IsSuccess || content.Value is null)
            Fail("P0601_CONTENT_PROJECTION_REFUSED", content.ErrorCode, content.ErrorMessage); // Without the content a lease is impossible.

        var legal = LegalTrainingTeacherAdmissionAuthority.Create([], 0, auditSalt); // An empty list of external teachers and a zero budget of calls.
        if (!legal.IsSuccess || legal.Value is null)
            Fail("P0601_LEGAL_AUTHORITY_REFUSED", legal.ErrorCode, legal.ErrorMessage); // The admission side must be built.

        var live = true; // The liveness of the admission belongs to this experiment and is revoked at the closing.
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
            legal.Value!.ValidateBatch, // The real checker of the teachers' provenance.
            () => live, // The liveness: after the experiment the permit ceases to be valid.
            null, // The overlap observer is needed only by the tests.
            legal.Value.SealLogicalCapabilityReplay, // The real replay seal.
            legal.Value.VerifyLogicalCapabilityReplay, // The real replay verification.
            legal.Value.SealLogicalCapabilityExecutableManifest, // The real seal of the executable manifest.
            legal.Value.VerifyLogicalCapabilityExecutableManifest, // The real check of the executable manifest.
            legal.Value.ValidateBatch); // The same check bound to the content.

        var lease = ((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(content.Value!, trainingRunId); // The lease by the domain name, as in the product.
        if (!lease.IsSuccess || lease.Value is null)
            Fail("P0601_LEASE_REFUSED", lease.ErrorCode, lease.ErrorMessage); // Without a lease the training does not begin.

        var mutation = lease.Value!.IssueDpoTrainerMutationAdmissionCapability(); // Only a live lease issues this right.
        if (!mutation.IsSuccess || mutation.Value is null)
        {
            lease.Value.Dispose(); // An unfinished lease is closed before the refusal.
            Fail("P0601_MUTATION_CAPABILITY_REFUSED", mutation.ErrorCode, mutation.ErrorMessage); // The refusal is not hidden.
        }

        return new P0601AdmissionSession(
            lease.Value!,
            mutation.Value!,
            "code-documentation-dpo", // The name of the door through which the lease passed.
            content.Value!.Rows[0].Sha256, // The fingerprint of the content of the first row.
            () => live = false); // The revocation of the admission at the closing of the experiment.
    }

    /// <summary>The single form of a refusal: the stage, the machine code and the human explanation stay visible.</summary>
    private static void Fail(string stage, string code, string message)
        => throw new InvalidOperationException($"{stage}:{code}:{message}");
}
