// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TrainableRouter.Training;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;

/// <summary>
/// Evidence returned only after a CodeDocumentation checkpoint was written into
/// the canonical repository layout and reopened from disk.
/// </summary>
public sealed record CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence(
    int Step,
    string CheckpointRoot,
    string WeightsPath,
    string ManifestPath,
    string RepositoryRelativeCheckpointDirectory,
    string RepositoryRelativeWeightsPath,
    string RepositoryRelativeManifestPath,
    string ManifestSha256,
    string WeightsSha256,
    long WeightsByteLength,
    RepositoryOwnedModelCheckpointParentIdentity? ParentCheckpoint,
    string? ColdStartReason,
    RepositoryOwnedDpoDatasetManifestIdentity DpoDatasetManifest,
    RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility,
    IReadOnlyList<string> ProvenanceRefs,
    IReadOnlyList<string> EvidenceRefs);

internal abstract record CodeDocumentationInitialBaselinePublicationOutcome // We pass the command a typed effect boundary without a model or caller flags.
{ // All results are created by the same owner of the initial publication.
    internal sealed record Created(CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence Publication) : CodeDocumentationInitialBaselinePublicationOutcome; // The write and the reopen have already been confirmed by the existing owner.
    internal sealed record AlreadyPresent : CodeDocumentationInitialBaselinePublicationOutcome; // A compatible parent was found by the single START; we do not call a new publication.
    internal sealed record ReconciliationRequired(string ErrorCode) : CodeDocumentationInitialBaselinePublicationOutcome; // After a possible write an error requires reconciliation, not a repeated bootstrap.
} // No outcome carries a Model or a caller's right to relabel the weights.

/// <summary>
/// Publishes the already-started CodeDocumentation model as a sealed
/// repository-owned checkpoint. This is a narrow save boundary: it does not
/// train, call Qwen, create DPO rows, or wire a runner.
/// </summary>
public static class CodeDocumentationRepositoryOwnedModelCheckpointPublicationService
{
    // These evidence labels are intentionally plain: a report can say exactly
    // which disk boundaries ran without pretending that training happened here.
    public const string FullCheckpointWrittenEvidence =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_FULL_BYTES_WRITTEN";
    public const string ManifestSealedEvidence =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_MANIFEST_SEALED";
    public const string ReopenedAfterPublishEvidence =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_REOPENED_AFTER_PUBLISH";
    public const string PublicationOnlyEvidence =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_PUBLICATION_ONLY_NO_TRAINING";

    public const string InvalidErrorCode =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_PUBLICATION_INVALID";
    public const string PublishFailedErrorCode =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_PUBLICATION_FAILED";
    public const string VerifyFailedErrorCode =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_PUBLICATION_VERIFY_FAILED";
    public const string CancelledErrorCode =
        "CODE_DOCUMENTATION_REPOSITORY_OWNED_MODEL_CHECKPOINT_PUBLICATION_CANCELLED";

    internal static OperationResult<CodeDocumentationInitialBaselinePublicationOutcome> PublishInitialBaseline( // The single owner START returns the created state, a found parent or an unknown write outcome.
        CodeDocumentationRepositoryOwnedModelCheckpointStartRequest startRequest, // We use the former verified START and its explicit permission of a cold start.
        RepositoryOwnedDpoDatasetManifestIdentity dpoDatasetManifest, // The pair remains a genuine source of provenance but is not yet applied history.
        DateTimeOffset createdAtUtc, IReadOnlyList<string> provenanceRefs, // We keep the former time and evidence of the publication's provenance.
        CancellationToken cancellationToken = default) // Cancellation passes through the existing START and publication gates.
    { // We do not accept a Model or a public START result that the caller could have trained or substituted.
        var publicationAttempted = false; // Only the internal seal boundary changes a pre-write refusal to reconciliation.
        try // We keep the boundary of a possible write also on cancellation and on a non-critical exception.
        { // The caller does not receive a reference to the created or restored model.
            var started = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(startRequest, cancellationToken); // Only this START chooses an existing parent or clean missing and creates fresh weights.
            if (!started.IsSuccess || started.Value is null) // A corrupt, incompatible or cancelled START is not admitted to the sealer.
                return started.MapError<CodeDocumentationInitialBaselinePublicationOutcome>(); // A refusal before the checkpoint write stays an ordinary refusal, without a fallback.
            if (started.Value.ParentManifest is not null) // A found model does not become the initial baseline and does not give rise to Step 2.
                return OperationResult<CodeDocumentationInitialBaselinePublicationOutcome>.Ok(new CodeDocumentationInitialBaselinePublicationOutcome.AlreadyPresent()); // The typed result does not retain the parent Model in the command.
            var published = PublishCore(startRequest, started.Value, dpoDatasetManifest, createdAtUtc, provenanceRefs, cancellationToken, initialBaselineNoUpdate: true, // We reuse the former transaction only for an owner-created fresh model.
                beforeCheckpointWrite: () => publicationAttempted = true); // The private callback marks the exact entry into the sealer and is not passed to the caller.
            if (!published.IsSuccess || published.Value is null) // We tell apart an early validation failure and an unknown outcome of a possible write.
                return RefuseOrReconcile(published.ErrorMessage, string.IsNullOrEmpty(published.ErrorCode) ? PublishFailedErrorCode : published.ErrorCode); // We keep the owner error code and do not repeat the write.
            return OperationResult<CodeDocumentationInitialBaselinePublicationOutcome>.Ok(new CodeDocumentationInitialBaselinePublicationOutcome.Created(published.Value)); // We return only the actual sealed/reopened evidence without a Model.
        } // We finish the single initial START and its publication.
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) // Cancellation before the sealer and after a possible write has different results.
        { // We do not begin a second START and do not recover an unknown write by repeating it.
            return RefuseOrReconcile("Initial baseline publication was cancelled.", CancelledErrorCode); // Before the seal this is a refusal; after the seal a comparison with the disk is required.
        } // We finish the owner's safe cancellation outcome.
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception)) // We keep the same fail-closed contract for non-critical exceptions.
        { // An exception gives no right to mark the passed weights as a fresh baseline.
            return RefuseOrReconcile("Initial baseline publication is unavailable.", PublishFailedErrorCode); // After a possible write we leave only reconciliation.
        } // We finish the handling of unavailability without a hidden fallback.
        OperationResult<CodeDocumentationInitialBaselinePublicationOutcome> RefuseOrReconcile(string message, string code) // The internal boundary does not depend on the caller's bool or strings.
            => publicationAttempted // The flag is set only by the private seal boundary of this call.
                ? OperationResult<CodeDocumentationInitialBaselinePublicationOutcome>.Ok(new CodeDocumentationInitialBaselinePublicationOutcome.ReconciliationRequired(code)) // A possible write never becomes a safe repeat.
                : OperationResult<CodeDocumentationInitialBaselinePublicationOutcome>.Fail(message, code); // Before the sealer we return the former typed refusal.
    } // We finish the owner-created baseline before the first real lesson.

    /// <summary>
    /// Saves the model returned by the START service as the next sealed
    /// repository-owned checkpoint and proves the saved bytes by reopening them.
    /// </summary>
    public static OperationResult<
        CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>
        Publish(
            CodeDocumentationRepositoryOwnedModelCheckpointStartRequest startRequest,
            CodeDocumentationRepositoryOwnedModelCheckpointStart start,
            RepositoryOwnedDpoDatasetManifestIdentity dpoDatasetManifest,
            DateTimeOffset createdAtUtc,
            IReadOnlyList<string> provenanceRefs,
            CancellationToken cancellationToken = default)
        => PublishCore(startRequest, start, dpoDatasetManifest, createdAtUtc, provenanceRefs, cancellationToken, initialBaselineNoUpdate: false); // The ordinary path keeps the applied semantics for any passed models.

    private static OperationResult<CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence> PublishCore( // Both paths use one existing transaction and one sealer.
        CodeDocumentationRepositoryOwnedModelCheckpointStartRequest startRequest, // We fix the former identity of the model and the repository.
        CodeDocumentationRepositoryOwnedModelCheckpointStart start, // The initial path passes here only a locally created owner model.
        RepositoryOwnedDpoDatasetManifestIdentity dpoDatasetManifest, // We keep the full binding to the verified DPO set.
        DateTimeOffset createdAtUtc, IReadOnlyList<string> provenanceRefs, // We do not change the lineage and evidence rules.
        CancellationToken cancellationToken, bool initialBaselineNoUpdate, // The initial role stays a private flag of the owner, absent from the public request.
        Action? beforeCheckpointWrite = null) // Only the initial owner marks its effect boundary; the ordinary Publish does not change.
    { // We keep all existing validation, cancellation, seal and reopen gates.
        if (cancellationToken.IsCancellationRequested)
        {
            return OperationResult<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>.Fail(
                "CodeDocumentation repository-owned model checkpoint publication was cancelled before writing bytes.",
                CancelledErrorCode);
        }

        // WHY: the publication boundary starts by reusing START validation so a
        // caller cannot publish weights into a different repository, domain,
        // design pattern, model id, or runtime fingerprint than the model was
        // started for.
        var startRequestValidation =
            CodeDocumentationRepositoryOwnedModelCheckpointStartService
                .ValidateRequest(startRequest);
        if (!startRequestValidation.IsSuccess)
        {
            return startRequestValidation.MapError<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>();
        }

        var lineage = BuildLineage(
            startRequest,
            start,
            createdAtUtc,
            provenanceRefs);
        if (!lineage.IsSuccess || lineage.Value is null)
            return lineage.MapError<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>();

        // WHY: this address is derived from the checked lineage step, not from a
        // free-form path. Continuation can only write parent.Step + 1, and an
        // explicit first cold start can only write 000001.
        var address = RepositoryOwnedTrainingArtifactLayout
            .CreateModelCheckpointAddress(
                startRequest.RepositoryRoot,
                startRequest.DomainSlug,
                startRequest.DesignPatternSlug,
                startRequest.ModelIdSlug,
                startRequest.ModelVersion,
                lineage.Value.Step);
        if (!address.IsSuccess || address.Value is null)
        {
            return address.MapError<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>();
        }

        var manifestRequest = new RepositoryOwnedModelCheckpointManifestRequest(
            lineage.Value.ParentCheckpoint,
            lineage.Value.ColdStartReason ?? string.Empty,
            dpoDatasetManifest,
            startRequest.RuntimeCompatibility,
            createdAtUtc,
            lineage.Value.ProvenanceRefs) // We keep the public manifest request without new caller authority.
        { // The internal contract is already available to TrainableRouter through the existing InternalsVisibleTo.
            InitialBaselineNoUpdate = initialBaselineNoUpdate // Only an owner-created entry may seal the initial schema.
        }; // An ordinary publication always leaves this flag false.

        OperationResult<RepositoryOwnedModelCheckpointManifest> sealedManifest;
        try
        {
            // The LlmModel writes its complete checkpoint stream directly into
            // the shared sealer. There is no side cache, quarantine, temp repo,
            // or manifest-only shortcut: the repository tree receives the full
            // model bytes that the next START will load.
            beforeCheckpointWrite?.Invoke(); // We mark a possible checkpoint write after validation and immediately before the former sealer.
            sealedManifest =
                RepositoryOwnedModelCheckpointManifestSealer.PersistAndSeal(
                    address.Value,
                    start.Model.SaveCheckpointToStream,
                    manifestRequest);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return OperationResult<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>.Fail(
                "CodeDocumentation model checkpoint publication could not write the full model checkpoint stream.",
                PublishFailedErrorCode);
        }

        if (!sealedManifest.IsSuccess || sealedManifest.Value is null)
        {
            return OperationResult<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>.Fail(
                sealedManifest.ErrorMessage,
                string.IsNullOrWhiteSpace(sealedManifest.ErrorCode)
                    ? PublishFailedErrorCode
                    : sealedManifest.ErrorCode);
        }

        var reopened = RepositoryOwnedModelCheckpointManifestSealer
            .OpenSealed(address.Value);
        if (!PublicationReopenedSameBytes(
                sealedManifest.Value,
                reopened,
                address.Value))
        {
            return OperationResult<
                CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>.Fail(
                "CodeDocumentation repository-owned model checkpoint publication was not freshly reopened with the same manifest hash, weights hash, and byte length.",
                VerifyFailedErrorCode);
        }

        var manifest = reopened.Value!.Manifest;
        return OperationResult<
            CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence>.Ok(
            new CodeDocumentationRepositoryOwnedModelCheckpointPublicationEvidence(
                manifest.Step,
                address.Value.CheckpointRoot,
                address.Value.WeightsPath,
                address.Value.ManifestPath,
                manifest.RepositoryRelativeCheckpointDirectory,
                manifest.RepositoryRelativeWeightsPath,
                manifest.RepositoryRelativeManifestPath,
                manifest.ManifestSha256,
                reopened.Value.WeightsSha256,
                reopened.Value.WeightsByteLength,
                manifest.ParentCheckpoint,
                string.IsNullOrEmpty(manifest.ColdStartReason)
                    ? null
                    : manifest.ColdStartReason,
                manifest.DpoDatasetManifest,
                manifest.RuntimeCompatibility,
                manifest.ProvenanceRefs,
                [
                    FullCheckpointWrittenEvidence,
                    ManifestSealedEvidence,
                    ReopenedAfterPublishEvidence,
                    PublicationOnlyEvidence,
                    "repository_manifest:" +
                    manifest.RepositoryRelativeManifestPath,
                    "repository_weights:" +
                    manifest.RepositoryRelativeWeightsPath
                ]));
    }

    private static OperationResult<PublicationLineage> BuildLineage(
        CodeDocumentationRepositoryOwnedModelCheckpointStartRequest startRequest,
        CodeDocumentationRepositoryOwnedModelCheckpointStart? start,
        DateTimeOffset createdAtUtc,
        IReadOnlyList<string>? provenanceRefs)
    {
        if (start is null ||
            start.Model is null ||
            startRequest.RuntimeCompatibility is null ||
            createdAtUtc.Offset != TimeSpan.Zero ||
            provenanceRefs is null ||
            provenanceRefs.Count == 0)
        {
            return InvalidLineage();
        }

        // WHY: START returned a concrete model object. Before saving it, this
        // service proves the model still has the ModelConfig fingerprint named
        // by the repository-owned request, so another model shape cannot be
        // published under a compatible-looking manifest.
        var modelConfigSha256 =
            TrainingSourceProvenance.Identify(start.Model.Config).Sha256;
        if (!StringComparer.Ordinal.Equals(
                modelConfigSha256,
                startRequest.RuntimeCompatibility.ConfigSha256))
        {
            return InvalidLineage();
        }

        var hasParent = start.ParentManifest is not null;
        var hasColdReason = !string.IsNullOrWhiteSpace(start.ColdStartReason);
        if (hasParent == hasColdReason)
            return InvalidLineage();

        var refsSnapshot = Array.AsReadOnly(provenanceRefs.ToArray());
        if (hasParent)
        {
            var parent = start.ParentManifest!;
            if (!ParentManifestMatchesRequest(parent, startRequest))
                return InvalidLineage();

            int nextStep;
            try
            {
                // WHY: a repository-owned lineage cannot continue past the
                // largest representable checkpoint step. Overflow must be an
                // auditable fail-closed result, not an escaped exception that
                // leaves the caller unsure whether bytes were written.
                nextStep = checked(parent.Step + 1);
            }
            catch (OverflowException)
            {
                return InvalidLineage();
            }

            return OperationResult<PublicationLineage>.Ok(
                new PublicationLineage(
                    nextStep,
                    new RepositoryOwnedModelCheckpointParentIdentity(
                        parent.RepositoryRelativeManifestPath,
                        parent.Step,
                        parent.WeightsSha256,
                        parent.WeightsByteLength),
                    ColdStartReason: null,
                    refsSnapshot));
        }

        // WHY: a first checkpoint without parent is allowed only when it is the
        // exact cold-start decision returned by START and the original request
        // still carries that same human reason. This prevents a quiet empty
        // lineage from being published later as if it were trained continuation.
        if (!startRequest.ColdStartPolicy.IsAuthorized ||
            !StringComparer.Ordinal.Equals(
                startRequest.ColdStartPolicy.HumanReason,
                start.ColdStartReason))
        {
            return InvalidLineage();
        }

        return OperationResult<PublicationLineage>.Ok(
            new PublicationLineage(
                Step: 1,
                ParentCheckpoint: null,
                ColdStartReason: start.ColdStartReason,
                refsSnapshot));
    }

    private static bool ParentManifestMatchesRequest(
        RepositoryOwnedModelCheckpointManifest parent,
        CodeDocumentationRepositoryOwnedModelCheckpointStartRequest request)
        => parent.Step > 0 &&
           StringComparer.Ordinal.Equals(parent.Domain, request.DomainSlug) &&
           StringComparer.Ordinal.Equals(
               parent.DesignPattern,
               request.DesignPatternSlug) &&
           StringComparer.Ordinal.Equals(parent.ModelId, request.ModelIdSlug) &&
           StringComparer.Ordinal.Equals(parent.Version, request.ModelVersion) &&
           parent.WeightsByteLength > 0 &&
           parent.RuntimeCompatibility == request.RuntimeCompatibility;

    private static bool PublicationReopenedSameBytes(
        RepositoryOwnedModelCheckpointManifest sealedManifest,
        OperationResult<RepositoryOwnedModelCheckpointOpenResult> reopened,
        RepositoryOwnedModelCheckpointAddress address)
        => reopened.IsSuccess &&
           reopened.Value is not null &&
           StringComparer.Ordinal.Equals(
               reopened.Value.Manifest.ManifestSha256,
               sealedManifest.ManifestSha256) &&
           StringComparer.Ordinal.Equals(
               reopened.Value.Manifest.RepositoryRelativeManifestPath,
               address.ManifestRelativePath) &&
           StringComparer.Ordinal.Equals(
               reopened.Value.Manifest.RepositoryRelativeWeightsPath,
               address.WeightsRelativePath) &&
           StringComparer.Ordinal.Equals(
               reopened.Value.WeightsSha256,
               sealedManifest.WeightsSha256) &&
           reopened.Value.WeightsByteLength == sealedManifest.WeightsByteLength;

    private static OperationResult<PublicationLineage> InvalidLineage()
        => OperationResult<PublicationLineage>.Fail(
            "CodeDocumentation repository-owned model checkpoint publication needs one exact START lineage: either a sealed parent manifest for continuation or the exact authorized cold-start reason for step 000001.",
            InvalidErrorCode);

    private sealed record PublicationLineage(
        int Step,
        RepositoryOwnedModelCheckpointParentIdentity? ParentCheckpoint,
        string? ColdStartReason,
        IReadOnlyList<string> ProvenanceRefs);
}
