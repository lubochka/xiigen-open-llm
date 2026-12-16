// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// Publishes the full model produced by an incremental-training session as the
/// next sealed checkpoint in the canonical repository-owned model tree.
/// </summary>
public static class RepositoryOwnedIncrementalTrainingCheckpointPublisher
{
    public const string InvalidErrorCode =
        "REPOSITORY_OWNED_INCREMENTAL_TRAINING_CHECKPOINT_INVALID";

    public static OperationResult<RepositoryOwnedModelCheckpointManifest>
        PublishNext(
            IncrementalTrainingSession session,
            RepositoryOwnedDpoDatasetManifestIdentity dpoDatasetManifest,
            DateTimeOffset createdAtUtc,
            IReadOnlyList<string> provenanceRefs)
    {
        if (session is null
            || dpoDatasetManifest is null
            || provenanceRefs is null
            || session.CheckpointStart is null
            || session.CheckpointStart.RepositoryStartRequest is null)
        {
            return Invalid<RepositoryOwnedModelCheckpointManifest>();
        }

        var startRequest = session.CheckpointStart.RepositoryStartRequest;
        if (!CurrentDpoDatasetManifestAllowsPublication(
                startRequest,
                dpoDatasetManifest))
        {
            return DpoDatasetManifestMismatch<
                RepositoryOwnedModelCheckpointManifest>();
        }

        var lineage = BuildLineage(session, startRequest);
        if (!lineage.IsSuccess || lineage.Value is null)
            return Invalid<RepositoryOwnedModelCheckpointManifest>();
        var publicationLineage = lineage.Value;

        RepositoryOwnedModelCheckpointAddress address;
        try
        {
            var addressResult =
                RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(
                    startRequest.RepositoryRoot,
                    startRequest.DomainSlug,
                    startRequest.DesignPatternSlug,
                    startRequest.ModelIdSlug,
                    startRequest.ModelVersion,
                    publicationLineage.Step);
            if (!addressResult.IsSuccess || addressResult.Value is null)
                return addressResult.MapError<
                    RepositoryOwnedModelCheckpointManifest>();
            address = addressResult.Value;
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return Invalid<RepositoryOwnedModelCheckpointManifest>();
        }

        var request = new RepositoryOwnedModelCheckpointManifestRequest(
            ParentCheckpoint: publicationLineage.ParentCheckpoint,
            ColdStartReason: publicationLineage.ColdStartReason,
            DpoDatasetManifest: dpoDatasetManifest,
            RuntimeCompatibility: startRequest.RuntimeCompatibility,
            CreatedAtUtc: createdAtUtc,
            ProvenanceRefs: provenanceRefs);

        // WHY: a resumed session writes parent.Step+1 and the authorized
        // repository-owned cold start writes step 000001. Without that first
        // full-model checkpoint, the next process has no sealed model to load
        // and will start from zero again instead of continuing the chain.
        return RepositoryOwnedModelCheckpointManifestSealer.PersistAndSeal(
            address,
            session.Model.SaveCheckpointToStream,
            request);
    }

    /// <summary>
    /// Publishes the accepted candidate of a supervised lesson as the real next
    /// checkpoint. This is a separate path next to the former publication: it
    /// independently checks the exact parent, the identity of the accepted candidate and
    /// the free child slot, and then asks the owner of the version 3 manifest to put
    /// the full model and the three accepted state files into the canonical leaf.
    /// </summary>
    /// <remarks>
    /// The former <see cref="PublishNext"/> keeps the mandatory real preference
    /// manifest and is not used here: for a supervised lesson a preference manifest is
    /// never fabricated, neither an empty nor an invented one.
    /// </remarks>
    public static OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
        PublishSupervisedNext(
            RepositoryOwnedSupervisedModelCheckpointPublicationRequest request,
            Action<Stream> writeFullModelBytes)
    {
        // Without a request and a weights writer there is nothing to publish, and this is a request error.
        if (request is null || writeFullModelBytes is null)
        {
            return OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
                .Fail(
                    "Публикация урока с учителем требует запроса публикации и писателя полной модели.",
                    RepositoryOwnedSupervisedModelCheckpointManifestSealer
                        .RequestInvalidCode);
        }

        // Only an accepted candidate is published: a reserved or partially
        // written candidate does not become a checkpoint.
        var leaf = request.AcceptedTransaction;
        if (leaf is null
            || leaf.AcceptedCandidate is null
            || leaf.Reservation.State
                != SupervisedTrainingTransactionState.CandidateAccepted)
        {
            return OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
                .Fail(
                    "Публикация точки сохранения требует уже принятого кандидата сделки обучения с учителем.",
                    RepositoryOwnedSupervisedModelCheckpointManifestSealer
                        .CandidateNotAcceptedCode);
        }

        // The exact parent is verified independently: by the transaction reservation and by
        // the continuation descriptor of the accepted candidate, not by the caller's word.
        var parentCheck = SupervisedParentBindingMatches(request, leaf);
        if (parentCheck is not null)
        {
            return parentCheck
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        // The mandatory manifest of the lesson set is compared with the one with which the candidate
        // was accepted: a foreign manifest does not replace the accepted candidate.
        var datasetCheck = SupervisedDatasetBindingMatches(request, leaf);
        if (datasetCheck is not null)
        {
            return datasetCheck
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        // The address of the canonical leaf of the step "parent plus one" is built by
        // the existing owner of the supervised training state addresses.
        var address = RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(
            leaf.Address.RepositoryRoot,
            leaf.Reservation.DomainSlug,
            leaf.Reservation.DesignPatternSlug,
            leaf.Reservation.ModelIdSlug,
            leaf.Reservation.ModelVersion,
            leaf.Reservation.ChildCheckpointStep);
        if (!address.IsSuccess || address.Value is null)
        {
            return address
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        // WHY: without this step the accepted lesson stays in its transaction branch, and
        // the next session opens the former checkpoint. It is the publication that
        // makes the accepted candidate the real next checkpoint with its own manifest.
        return RepositoryOwnedSupervisedModelCheckpointManifestSealer.PersistAndSeal(
            address.Value,
            writeFullModelBytes,
            request);
    }

    // Compares the exact parent of the publication request with the transaction reservation and
    // the continuation descriptor of the accepted candidate. No refusal means a match.
    private static OperationResult<bool>? SupervisedParentBindingMatches(
        RepositoryOwnedSupervisedModelCheckpointPublicationRequest request,
        SupervisedTrainingTransactionLeaf leaf)
    {
        // The parent's lineage in the request is mandatory.
        var parent = request.ParentCheckpoint;
        if (parent is null)
        {
            return SupervisedParentConflict(
                "Публикация требует родословной родителя принятого кандидата.");
        }

        // The transaction reservation and the continuation descriptor of the accepted candidate.
        var reservation = leaf.Reservation;
        var continuation = leaf.AcceptedCandidate!.Continuation;
        // The parent's step must match the parent step of the reservation.
        if (parent.Step != reservation.ParentCheckpointStep)
        {
            return SupervisedParentConflict(
                "Шаг родителя в запросе публикации не совпадает с шагом родителя брони сделки.");
        }

        // The parent's manifest fingerprint must match the fingerprint of the reservation.
        if (!StringComparer.Ordinal.Equals(
                request.ParentManifestSha256,
                reservation.ParentManifestSha256))
        {
            return SupervisedParentConflict(
                "Отпечаток описи родителя в запросе публикации не совпадает с отпечатком брони сделки.");
        }

        // The parent's weights fingerprint must match the weights identity from
        // which the continuation descriptor continues training.
        if (!StringComparer.Ordinal.Equals(
                parent.CheckpointSha256,
                continuation.WeightsSha256))
        {
            return SupervisedParentConflict(
                "Отпечаток весов родителя в запросе публикации не совпадает с опознанием весов продолжения.");
        }

        // The parent step in the continuation descriptor must be the same step.
        if (continuation.ParentCheckpointStep != reservation.ParentCheckpointStep)
        {
            return SupervisedParentConflict(
                "Шаг родителя в описании продолжения не совпадает со шагом родителя брони сделки.");
        }

        // The child slot equals "parent plus one" on the repository scale: the optimizer
        // step does not become this scale.
        if (reservation.ChildCheckpointStep != reservation.ParentCheckpointStep + 1
            || continuation.CheckpointStep != reservation.ChildCheckpointStep)
        {
            return SupervisedParentConflict(
                "Шаг дочерней точки сохранения не равен шагу родителя плюс один.");
        }

        // The parent and the child slot matched: no refusal.
        return null;
    }

    // Compares the mandatory manifest of the lesson set with the one with which the candidate was accepted.
    private static OperationResult<bool>? SupervisedDatasetBindingMatches(
        RepositoryOwnedSupervisedModelCheckpointPublicationRequest request,
        SupervisedTrainingTransactionLeaf leaf)
    {
        // A sealed lesson set in the request is mandatory.
        var sealedDataset = request.SealedDataset;
        if (sealedDataset is null || sealedDataset.Address is null)
        {
            return SupervisedDatasetConflict(
                "Публикация урока с учителем требует запечатанной описи набора уроков.");
        }

        // The continuation descriptor of the accepted candidate.
        var continuation = leaf.AcceptedCandidate!.Continuation;
        // The set's manifest fingerprint must match the fingerprint of the continuation.
        if (!StringComparer.Ordinal.Equals(
                sealedDataset.ManifestSha256,
                continuation.SealedDatasetManifestSha256))
        {
            return SupervisedDatasetConflict(
                "Отпечаток описи набора уроков не совпадает с отпечатком набора принятого кандидата.");
        }

        // The domain of the set must match the domain of the transaction reservation.
        if (!StringComparer.Ordinal.Equals(
                sealedDataset.Address.DomainSlug,
                leaf.Reservation.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                sealedDataset.Address.DesignPatternSlug,
                leaf.Reservation.DesignPatternSlug))
        {
            return SupervisedDatasetConflict(
                "Предмет или образец проектирования набора уроков не совпадает с бронью сделки.");
        }

        // The set manifest matched: no refusal.
        return null;
    }

    // Refusal of an inconsistent parent with its own named code.
    private static OperationResult<bool> SupervisedParentConflict(string message)
        => OperationResult<bool>.Fail(
            message,
            RepositoryOwnedSupervisedModelCheckpointManifestSealer
                .ParentConflictCode);

    // Refusal of an inconsistent lesson set manifest with its own named code.
    private static OperationResult<bool> SupervisedDatasetConflict(string message)
        => OperationResult<bool>.Fail(
            message,
            RepositoryOwnedSupervisedModelCheckpointManifestSealer
                .DatasetConflictCode);

    private static OperationResult<CheckpointPublicationLineage> BuildLineage(
        IncrementalTrainingSession session,
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest)
    {
        switch (session.CheckpointStart!.Source)
        {
            case IncrementalTrainingCheckpointStartSource
                .RepositoryOwnedModelCheckpoint:
            {
                var parent = session.ResumeParentCheckpoint;
                if (parent is null
                    || session.CheckpointStart.ColdStart is not null
                    || !StartRequestMatchesParent(startRequest, parent))
                {
                    return Invalid<CheckpointPublicationLineage>();
                }

                try
                {
                    return OperationResult<CheckpointPublicationLineage>.Ok(
                        new CheckpointPublicationLineage(
                            checked(parent.Step + 1),
                            new RepositoryOwnedModelCheckpointParentIdentity(
                                parent.RepositoryRelativeManifestPath,
                                parent.Step,
                                parent.WeightsSha256,
                                parent.WeightsByteLength),
                            string.Empty));
                }
                catch (Exception exception)
                    when (SnapshotExceptionGraphClassifier.IsNonFatal(
                        exception))
                {
                    return Invalid<CheckpointPublicationLineage>();
                }
            }

            case IncrementalTrainingCheckpointStartSource
                .RetainedBaseCheckpointColdStart:
            {
                var coldStart = session.CheckpointStart.ColdStart;
                if (session.ResumeParentCheckpoint is not null
                    || coldStart is null
                    || !ReferenceEquals(
                        coldStart.RepositoryStartRequest,
                        startRequest)
                    || !startRequest.ColdStartPolicy.IsAuthorized
                    || !StringComparer.Ordinal.Equals(
                        startRequest.ColdStartPolicy.HumanReason,
                        coldStart.HumanReason))
                {
                    return Invalid<CheckpointPublicationLineage>();
                }

                return OperationResult<CheckpointPublicationLineage>.Ok(
                    new CheckpointPublicationLineage(
                        Step: 1,
                        ParentCheckpoint: null,
                        ColdStartReason: coldStart.HumanReason));
            }

            default:
                return Invalid<CheckpointPublicationLineage>();
        }
    }

    private static bool StartRequestMatchesParent(
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest,
        RepositoryOwnedModelCheckpointManifest parent)
        => StringComparer.Ordinal.Equals(
               startRequest.DomainSlug,
               parent.Domain)
           && StringComparer.Ordinal.Equals(
               startRequest.DesignPatternSlug,
               parent.DesignPattern)
           && StringComparer.Ordinal.Equals(
               startRequest.ModelIdSlug,
               parent.ModelId)
           && StringComparer.Ordinal.Equals(
               startRequest.ModelVersion,
               parent.Version)
           && RuntimeCompatibilityEquals(
               startRequest.RuntimeCompatibility,
               parent.RuntimeCompatibility);

    private static bool CurrentDpoDatasetManifestAllowsPublication(
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest,
        RepositoryOwnedDpoDatasetManifestIdentity dpoDatasetManifest)
    {
        var currentDpoDatasetManifest =
            startRequest.CurrentDpoDatasetManifest;
        if (currentDpoDatasetManifest is null)
        {
            // WHY: a caller-only DPO identity is not session provenance. The
            // repository-owned checkpoint must prove which sealed dataset the
            // training session selected before any child bytes or owned staging
            // files can exist.
            return false;
        }

        // WHY: IncrementalTrainer already validates this binding on the normal
        // training path, but PublishNext is also a direct publication boundary.
        // A direct caller must not swap the session-bound current DPO dataset
        // between training and checkpoint sealing, so the publisher repeats the
        // same durable binding comparison (repository-relative manifest path
        // plus sealed manifest SHA-256) before any checkpoint writer can run.
        return DpoDatasetManifestIdentityEquals(
            currentDpoDatasetManifest,
            dpoDatasetManifest);
    }

    private static bool DpoDatasetManifestIdentityEquals(
        RepositoryOwnedDpoDatasetManifestIdentity left,
        RepositoryOwnedDpoDatasetManifestIdentity right)
        => left is not null
           && right is not null
           && StringComparer.Ordinal.Equals(
               left.RepositoryRelativeManifestPath,
               right.RepositoryRelativeManifestPath)
           && StringComparer.Ordinal.Equals(
               left.ManifestSha256,
               right.ManifestSha256);

    private static bool RuntimeCompatibilityEquals(
        RepositoryOwnedModelRuntimeCompatibility? left,
        RepositoryOwnedModelRuntimeCompatibility? right)
        => left is not null
           && right is not null
           && StringComparer.Ordinal.Equals(left.ConfigSha256, right.ConfigSha256)
           && StringComparer.Ordinal.Equals(
               left.TopologySha256,
               right.TopologySha256)
           && StringComparer.Ordinal.Equals(
               left.TokenizerSha256,
               right.TokenizerSha256)
           && StringComparer.Ordinal.Equals(
               left.TrainerSha256,
               right.TrainerSha256)
           && StringComparer.Ordinal.Equals(left.SchemaSha256, right.SchemaSha256)
           && StringComparer.Ordinal.Equals(
               left.CompatibilityKey,
               right.CompatibilityKey);

    private static OperationResult<T> Invalid<T>()
        => OperationResult<T>.Fail(
            "A repository-owned resumed or authorized cold-start training session is required before publishing the next checkpoint.",
            InvalidErrorCode);

    private static OperationResult<T> DpoDatasetManifestMismatch<T>()
        => OperationResult<T>.Fail(
            "The repository-owned checkpoint publisher cannot publish a child checkpoint without the exact sealed DPO dataset identity bound to the session start request.",
            InvalidErrorCode);

    private sealed record CheckpointPublicationLineage(
        int Step,
        RepositoryOwnedModelCheckpointParentIdentity? ParentCheckpoint,
        string ColdStartReason);
}
