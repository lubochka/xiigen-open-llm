// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// A request to publish an accepted supervised-lesson candidate as the next
/// checkpoint. The request computes nothing by itself: it only binds the accepted
/// transaction leaf, the sealed lesson dataset, the parent and the runtime identity.
/// The owner of the publication checks that binding, not this request.
/// </summary>
/// <remarks>
/// This is the own request of the supervised-only path. The publication request of
/// preference training stays its own: its mandatory preference manifest is neither
/// reused nor fabricated here.
/// </remarks>
public sealed class RepositoryOwnedSupervisedModelCheckpointPublicationRequest
{
    /// <summary>Creates a publication request from already prepared parts.</summary>
    public RepositoryOwnedSupervisedModelCheckpointPublicationRequest(
        SupervisedTrainingTransactionLeaf? acceptedTransaction,
        RepositoryOwnedSupervisedSealedDataset? sealedDataset,
        RepositoryOwnedModelCheckpointParentIdentity? parentCheckpoint,
        string? parentManifestSha256,
        RepositoryOwnedModelRuntimeCompatibility? runtimeCompatibility,
        DateTimeOffset createdAtUtc,
        IReadOnlyList<string>? provenanceRefs)
    {
        // The accepted transaction leaf: it owns the accepted candidate bytes.
        AcceptedTransaction = acceptedTransaction;
        // The sealed lesson dataset: its manifest is mandatory for this checkpoint.
        SealedDataset = sealedDataset;
        // The parent lineage: its step and the hash of its weights.
        ParentCheckpoint = parentCheckpoint;
        // A separate hash of the parent manifest: it is checked against the transaction reservation.
        ParentManifestSha256 = parentManifestSha256;
        // The runtime identity of this checkpoint.
        RuntimeCompatibility = runtimeCompatibility;
        // The manifest creation time is set by the caller, not by a clock inside the write.
        CreatedAtUtc = createdAtUtc;
        // The provenance references of this publication in human-readable form.
        ProvenanceRefs = provenanceRefs;
    }

    /// <summary>The accepted transaction leaf of supervised-only training.</summary>
    public SupervisedTrainingTransactionLeaf? AcceptedTransaction { get; }

    /// <summary>The sealed lesson dataset of this checkpoint.</summary>
    public RepositoryOwnedSupervisedSealedDataset? SealedDataset { get; }

    /// <summary>The parent lineage: manifest path, step, hash and weight length.</summary>
    public RepositoryOwnedModelCheckpointParentIdentity? ParentCheckpoint { get; }

    /// <summary>The hash of the parent manifest as a separate field.</summary>
    public string? ParentManifestSha256 { get; }

    /// <summary>The runtime identity of this checkpoint.</summary>
    public RepositoryOwnedModelRuntimeCompatibility? RuntimeCompatibility { get; }

    /// <summary>The manifest creation time in the UTC time zone.</summary>
    public DateTimeOffset CreatedAtUtc { get; }

    /// <summary>The provenance references of this publication.</summary>
    public IReadOnlyList<string>? ProvenanceRefs { get; }
}

/// <summary>
/// The manifest of one published supervised-only training checkpoint, schema
/// version 3. It differs from the version 1 and 2 manifests in three things: the
/// training kind is named directly, the lesson dataset manifest is mandatory, and
/// there is no preference manifest in it at all. The top-level manifest binds the
/// hashes and lengths of the three continuation state files in the same canonical directory.
/// </summary>
public sealed class RepositoryOwnedSupervisedModelCheckpointManifest
{
    /// <summary>Assembles the manifest from already verified parts.</summary>
    internal RepositoryOwnedSupervisedModelCheckpointManifest(
        string schema,
        string context,
        string trainingKind,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        int step,
        string repositoryRelativeCheckpointDirectory,
        string repositoryRelativeWeightsPath,
        string repositoryRelativeManifestPath,
        string publishedWeightsSha256,
        long publishedWeightsByteLength,
        string candidateAdapterSha256,
        long candidateAdapterByteLength,
        string transactionId,
        string repositoryRelativeTransactionLeafPath,
        RepositoryOwnedModelCheckpointParentIdentity parentCheckpoint,
        string parentManifestSha256,
        string supervisedDatasetManifestRelativePath,
        string supervisedDatasetManifestSha256,
        RepositoryOwnedSupervisedStateFileSet stateFiles,
        RepositoryOwnedSupervisedContinuationDescriptor continuation,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        string createdAtUtc,
        IReadOnlyList<string> provenanceRefs,
        string manifestSha256)
    {
        // The manifest schema name: it is exactly what lets a strict reader recognize version 3.
        Schema = schema;
        // The common context of the checkpoint tree stays as it was.
        Context = context;
        // The training kind of this checkpoint is named by a separate field.
        TrainingKind = trainingKind;
        // The domain of the checkpoint as a part of the path.
        DomainSlug = domainSlug;
        // The design pattern as a part of the path.
        DesignPatternSlug = designPatternSlug;
        // The model identity as a part of the path.
        ModelIdSlug = modelIdSlug;
        // The model version as a part of the path.
        ModelVersion = modelVersion;
        // The step on the scale of the checkpoint store.
        Step = step;
        // The canonical directory of this checkpoint relative to the repository.
        RepositoryRelativeCheckpointDirectory = repositoryRelativeCheckpointDirectory;
        // The full model of this checkpoint relative to the repository.
        RepositoryRelativeWeightsPath = repositoryRelativeWeightsPath;
        // The manifest itself relative to the repository.
        RepositoryRelativeManifestPath = repositoryRelativeManifestPath;
        // The hash of the published full-model weights.
        PublishedWeightsSha256 = publishedWeightsSha256;
        // The byte count of the published full-model weights.
        PublishedWeightsByteLength = publishedWeightsByteLength;
        // The hash of the accepted adapter snapshot: this is a different field.
        CandidateAdapterSha256 = candidateAdapterSha256;
        // The byte count of the accepted adapter snapshot.
        CandidateAdapterByteLength = candidateAdapterByteLength;
        // The identity of the transaction whose candidate became this checkpoint.
        TransactionId = transactionId;
        // The leaf path of this transaction relative to the repository.
        RepositoryRelativeTransactionLeafPath = repositoryRelativeTransactionLeafPath;
        // The parent lineage.
        ParentCheckpoint = parentCheckpoint;
        // The hash of the parent manifest as a separate field.
        ParentManifestSha256 = parentManifestSha256;
        // The lesson dataset manifest relative to the repository.
        SupervisedDatasetManifestRelativePath = supervisedDatasetManifestRelativePath;
        // The hash of the lesson dataset manifest.
        SupervisedDatasetManifestSha256 = supervisedDatasetManifestSha256;
        // The bindings of the three continuation state files in this same directory.
        StateFiles = stateFiles;
        // The typed supervised training continuation.
        Continuation = continuation;
        // The runtime identity.
        RuntimeCompatibility = runtimeCompatibility;
        // The manifest creation time in canonical form.
        CreatedAtUtc = createdAtUtc;
        // The provenance references of this publication.
        ProvenanceRefs = provenanceRefs;
        // The hash of the manifest itself: it is computed over the manifest without its own value.
        ManifestSha256 = manifestSha256;
    }

    /// <summary>The manifest schema name.</summary>
    public string Schema { get; }

    /// <summary>The common context of the checkpoint tree.</summary>
    public string Context { get; }

    /// <summary>The training kind of this checkpoint.</summary>
    public string TrainingKind { get; }

    /// <summary>The domain of the checkpoint.</summary>
    public string DomainSlug { get; }

    /// <summary>The design pattern.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The model identity.</summary>
    public string ModelIdSlug { get; }

    /// <summary>The model version.</summary>
    public string ModelVersion { get; }

    /// <summary>The step on the scale of the checkpoint store.</summary>
    public int Step { get; }

    /// <summary>The canonical directory of the checkpoint relative to the repository.</summary>
    public string RepositoryRelativeCheckpointDirectory { get; }

    /// <summary>The full model relative to the repository.</summary>
    public string RepositoryRelativeWeightsPath { get; }

    /// <summary>The manifest itself relative to the repository.</summary>
    public string RepositoryRelativeManifestPath { get; }

    /// <summary>The hash of the published full-model weights.</summary>
    public string PublishedWeightsSha256 { get; }

    /// <summary>The byte count of the published full-model weights.</summary>
    public long PublishedWeightsByteLength { get; }

    /// <summary>The hash of the accepted adapter snapshot.</summary>
    public string CandidateAdapterSha256 { get; }

    /// <summary>The byte count of the accepted adapter snapshot.</summary>
    public long CandidateAdapterByteLength { get; }

    /// <summary>The identity of the transaction whose candidate became this checkpoint.</summary>
    public string TransactionId { get; }

    /// <summary>The leaf path of the transaction relative to the repository.</summary>
    public string RepositoryRelativeTransactionLeafPath { get; }

    /// <summary>The parent lineage.</summary>
    public RepositoryOwnedModelCheckpointParentIdentity ParentCheckpoint { get; }

    /// <summary>The hash of the parent manifest.</summary>
    public string ParentManifestSha256 { get; }

    /// <summary>The lesson dataset manifest relative to the repository.</summary>
    public string SupervisedDatasetManifestRelativePath { get; }

    /// <summary>The hash of the lesson dataset manifest.</summary>
    public string SupervisedDatasetManifestSha256 { get; }

    /// <summary>The bindings of the three continuation state files.</summary>
    public RepositoryOwnedSupervisedStateFileSet StateFiles { get; }

    /// <summary>The typed supervised training continuation.</summary>
    public RepositoryOwnedSupervisedContinuationDescriptor Continuation { get; }

    /// <summary>The runtime identity.</summary>
    public RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility { get; }

    /// <summary>The manifest creation time.</summary>
    public string CreatedAtUtc { get; }

    /// <summary>The provenance references of the publication.</summary>
    public IReadOnlyList<string> ProvenanceRefs { get; }

    /// <summary>The hash of the manifest itself.</summary>
    public string ManifestSha256 { get; }
}

/// <summary>
/// The typed supervised training continuation, in the extent that the checkpoint
/// manifest itself carries. This is the identity of the continuation before its own
/// file is opened: the hashes and lengths of the two states, the hashes of the
/// tokenizer, the runtime config, the topology and the adapter, the cursor of the next
/// lesson, the target mode, the material framing and the scheduler policy.
/// </summary>
/// <remarks>
/// The full description of the continuation — its optimizer settings, the key names
/// of its bindings and the topology with the adapter in full — lives in its own
/// sibling file <c>sft-continuation.json</c> and stays in the ownership of
/// <see cref="RepositoryOwnedSupervisedContinuationState"/>. This set does not
/// replace it and does not introduce a second continuation manifest.
/// </remarks>
public sealed class RepositoryOwnedSupervisedContinuationSummary
{
    /// <summary>Assembles the continuation identity from already verified manifest fields.</summary>
    internal RepositoryOwnedSupervisedContinuationSummary(
        string schemaVersion,
        int parentCheckpointStep,
        int checkpointStep,
        int optimizerStep,
        string optimizerStateSha256,
        long optimizerStateByteLength,
        string randomStateSha256,
        long randomStateByteLength,
        string tokenizerSha256,
        string runtimeConfigSha256,
        string topologySha256,
        string loraSha256,
        string sealedDatasetManifestSha256,
        int cursor,
        SupervisedTargetMode targetMode,
        RepositoryOwnedSupervisedMaterialFraming materialFraming,
        RepositoryOwnedSupervisedSchedulerPolicy schedulerPolicy)
    {
        // The schema version name of the continuation description.
        SchemaVersion = schemaVersion;
        // The parent step on the scale of the checkpoint store.
        ParentCheckpointStep = parentCheckpointStep;
        // The step of this checkpoint on the same store scale.
        CheckpointStep = checkpointStep;
        // The optimizer step: its own separate scale of its own updates.
        OptimizerStep = optimizerStep;
        // The hash of the optimizer state bytes.
        OptimizerStateSha256 = optimizerStateSha256;
        // The byte count of the optimizer state.
        OptimizerStateByteLength = optimizerStateByteLength;
        // The hash of the random number generator state bytes.
        RandomStateSha256 = randomStateSha256;
        // The byte count of the random number generator state.
        RandomStateByteLength = randomStateByteLength;
        // The hash of the tokenizer of this continuation.
        TokenizerSha256 = tokenizerSha256;
        // The hash of the runtime configuration.
        RuntimeConfigSha256 = runtimeConfigSha256;
        // The hash of the model topology.
        TopologySha256 = topologySha256;
        // The hash of the low-rank adapter settings.
        LoraSha256 = loraSha256;
        // The hash of the sealed lesson dataset manifest.
        SealedDatasetManifestSha256 = sealedDatasetManifestSha256;
        // The cursor of the next lesson in the pinned row order.
        Cursor = cursor;
        // The target mode of supervised training.
        TargetMode = targetMode;
        // The material framing.
        MaterialFraming = materialFraming;
        // The scheduler policy: a new session starts it from the beginning.
        SchedulerPolicy = schedulerPolicy;
    }

    /// <summary>The schema version name of the continuation description.</summary>
    public string SchemaVersion { get; }

    /// <summary>The parent step on the store scale.</summary>
    public int ParentCheckpointStep { get; }

    /// <summary>The step of this checkpoint on the store scale.</summary>
    public int CheckpointStep { get; }

    /// <summary>The optimizer step: its own separate scale.</summary>
    public int OptimizerStep { get; }

    /// <summary>The hash of the optimizer state bytes.</summary>
    public string OptimizerStateSha256 { get; }

    /// <summary>The byte count of the optimizer state.</summary>
    public long OptimizerStateByteLength { get; }

    /// <summary>The hash of the random number generator state bytes.</summary>
    public string RandomStateSha256 { get; }

    /// <summary>The byte count of the random number generator state.</summary>
    public long RandomStateByteLength { get; }

    /// <summary>The hash of the tokenizer.</summary>
    public string TokenizerSha256 { get; }

    /// <summary>The hash of the runtime configuration.</summary>
    public string RuntimeConfigSha256 { get; }

    /// <summary>The hash of the model topology.</summary>
    public string TopologySha256 { get; }

    /// <summary>The hash of the low-rank adapter settings.</summary>
    public string LoraSha256 { get; }

    /// <summary>The hash of the sealed lesson dataset manifest.</summary>
    public string SealedDatasetManifestSha256 { get; }

    /// <summary>The cursor of the next lesson.</summary>
    public int Cursor { get; }

    /// <summary>The target mode of supervised training.</summary>
    public SupervisedTargetMode TargetMode { get; }

    /// <summary>The material framing.</summary>
    public RepositoryOwnedSupervisedMaterialFraming MaterialFraming { get; }

    /// <summary>The scheduler policy.</summary>
    public RepositoryOwnedSupervisedSchedulerPolicy SchedulerPolicy { get; }
}

/// <summary>
/// A read and strictly verified manifest of one published checkpoint of schema
/// version 3. This is the result of a read, not of a write request: all of its fields
/// are already checked against their own canonical document, against their own
/// directory and against their own state files.
/// </summary>
public sealed class RepositoryOwnedSupervisedModelCheckpointDocument
{
    /// <summary>Assembles the read manifest from already verified fields.</summary>
    internal RepositoryOwnedSupervisedModelCheckpointDocument(
        string schema,
        string context,
        string trainingKind,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        int step,
        string repositoryRelativeCheckpointDirectory,
        string repositoryRelativeWeightsPath,
        string repositoryRelativeManifestPath,
        string publishedWeightsSha256,
        long publishedWeightsByteLength,
        string candidateAdapterSha256,
        long candidateAdapterByteLength,
        string transactionId,
        string repositoryRelativeTransactionLeafPath,
        RepositoryOwnedModelCheckpointParentIdentity parentCheckpoint,
        string parentManifestSha256,
        string supervisedDatasetManifestRelativePath,
        string supervisedDatasetManifestSha256,
        RepositoryOwnedSupervisedStateFileSet stateFiles,
        RepositoryOwnedSupervisedContinuationSummary continuation,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        string createdAtUtc,
        IReadOnlyList<string> provenanceRefs,
        string manifestSha256)
    {
        // The manifest schema name: it is exactly what recognized this manifest as version 3.
        Schema = schema;
        // The common context of the checkpoint tree.
        Context = context;
        // The training kind of this checkpoint.
        TrainingKind = trainingKind;
        // The domain of the checkpoint.
        DomainSlug = domainSlug;
        // The design pattern.
        DesignPatternSlug = designPatternSlug;
        // The model identity.
        ModelIdSlug = modelIdSlug;
        // The model version.
        ModelVersion = modelVersion;
        // The step on the scale of the checkpoint store.
        Step = step;
        // The canonical directory of this checkpoint relative to the repository.
        RepositoryRelativeCheckpointDirectory = repositoryRelativeCheckpointDirectory;
        // The full model of this checkpoint relative to the repository.
        RepositoryRelativeWeightsPath = repositoryRelativeWeightsPath;
        // The manifest itself relative to the repository.
        RepositoryRelativeManifestPath = repositoryRelativeManifestPath;
        // The hash of the published full-model weights.
        PublishedWeightsSha256 = publishedWeightsSha256;
        // The byte count of the published full-model weights.
        PublishedWeightsByteLength = publishedWeightsByteLength;
        // The hash of the accepted adapter snapshot: this is a different field.
        CandidateAdapterSha256 = candidateAdapterSha256;
        // The byte count of the accepted adapter snapshot.
        CandidateAdapterByteLength = candidateAdapterByteLength;
        // The identity of the transaction whose candidate became this checkpoint.
        TransactionId = transactionId;
        // The leaf path of this transaction relative to the repository.
        RepositoryRelativeTransactionLeafPath = repositoryRelativeTransactionLeafPath;
        // The parent lineage.
        ParentCheckpoint = parentCheckpoint;
        // The hash of the parent manifest as a separate field.
        ParentManifestSha256 = parentManifestSha256;
        // The lesson dataset manifest relative to the repository.
        SupervisedDatasetManifestRelativePath = supervisedDatasetManifestRelativePath;
        // The hash of the lesson dataset manifest.
        SupervisedDatasetManifestSha256 = supervisedDatasetManifestSha256;
        // The bindings of the three state files declared by this manifest.
        StateFiles = stateFiles;
        // The typed continuation in the extent of the manifest itself.
        Continuation = continuation;
        // The runtime identity.
        RuntimeCompatibility = runtimeCompatibility;
        // The manifest creation time in canonical form.
        CreatedAtUtc = createdAtUtc;
        // The provenance references of this publication.
        ProvenanceRefs = provenanceRefs;
        // The hash of the manifest itself.
        ManifestSha256 = manifestSha256;
    }

    /// <summary>The manifest schema name.</summary>
    public string Schema { get; }

    /// <summary>The common context of the checkpoint tree.</summary>
    public string Context { get; }

    /// <summary>The training kind of this checkpoint.</summary>
    public string TrainingKind { get; }

    /// <summary>The domain of the checkpoint.</summary>
    public string DomainSlug { get; }

    /// <summary>The design pattern.</summary>
    public string DesignPatternSlug { get; }

    /// <summary>The model identity.</summary>
    public string ModelIdSlug { get; }

    /// <summary>The model version.</summary>
    public string ModelVersion { get; }

    /// <summary>The step on the scale of the checkpoint store.</summary>
    public int Step { get; }

    /// <summary>The canonical directory of the checkpoint relative to the repository.</summary>
    public string RepositoryRelativeCheckpointDirectory { get; }

    /// <summary>The full model relative to the repository.</summary>
    public string RepositoryRelativeWeightsPath { get; }

    /// <summary>The manifest itself relative to the repository.</summary>
    public string RepositoryRelativeManifestPath { get; }

    /// <summary>The hash of the published full-model weights.</summary>
    public string PublishedWeightsSha256 { get; }

    /// <summary>The byte count of the published full-model weights.</summary>
    public long PublishedWeightsByteLength { get; }

    /// <summary>The hash of the accepted adapter snapshot.</summary>
    public string CandidateAdapterSha256 { get; }

    /// <summary>The byte count of the accepted adapter snapshot.</summary>
    public long CandidateAdapterByteLength { get; }

    /// <summary>The identity of the transaction whose candidate became this checkpoint.</summary>
    public string TransactionId { get; }

    /// <summary>The leaf path of the transaction relative to the repository.</summary>
    public string RepositoryRelativeTransactionLeafPath { get; }

    /// <summary>The parent lineage.</summary>
    public RepositoryOwnedModelCheckpointParentIdentity ParentCheckpoint { get; }

    /// <summary>The hash of the parent manifest.</summary>
    public string ParentManifestSha256 { get; }

    /// <summary>The lesson dataset manifest relative to the repository.</summary>
    public string SupervisedDatasetManifestRelativePath { get; }

    /// <summary>The hash of the lesson dataset manifest.</summary>
    public string SupervisedDatasetManifestSha256 { get; }

    /// <summary>The bindings of the three state files declared by the manifest.</summary>
    public RepositoryOwnedSupervisedStateFileSet StateFiles { get; }

    /// <summary>The typed continuation in the extent of the manifest.</summary>
    public RepositoryOwnedSupervisedContinuationSummary Continuation { get; }

    /// <summary>The runtime identity.</summary>
    public RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility { get; }

    /// <summary>The manifest creation time.</summary>
    public string CreatedAtUtc { get; }

    /// <summary>The provenance references of the publication.</summary>
    public IReadOnlyList<string> ProvenanceRefs { get; }

    /// <summary>The hash of the manifest itself.</summary>
    public string ManifestSha256 { get; }
}

/// <summary>
/// The outcome of a strict read of one published version 3 checkpoint: the verified
/// manifest, the bindings of the three state files verified against their real bytes,
/// and the measure of the full model taken by that same read.
/// </summary>
public sealed class RepositoryOwnedSupervisedModelCheckpointOpenResult
{
    /// <summary>Assembles the read outcome from already verified parts.</summary>
    internal RepositoryOwnedSupervisedModelCheckpointOpenResult(
        RepositoryOwnedSupervisedModelCheckpointDocument manifest,
        RepositoryOwnedSupervisedStateFileSet verifiedStateFiles,
        string weightsSha256,
        long weightsByteLength)
    {
        // The verified manifest of this checkpoint.
        Manifest = manifest;
        // The bindings of the three state files, computed over their real bytes.
        VerifiedStateFiles = verifiedStateFiles;
        // The hash of the full model, taken by this same read.
        WeightsSha256 = weightsSha256;
        // The byte count of the full model, taken by this same read.
        WeightsByteLength = weightsByteLength;
    }

    /// <summary>The verified manifest of the checkpoint.</summary>
    public RepositoryOwnedSupervisedModelCheckpointDocument Manifest { get; }

    /// <summary>The bindings of the three state files over their real bytes.</summary>
    public RepositoryOwnedSupervisedStateFileSet VerifiedStateFiles { get; }

    /// <summary>The hash of the full model.</summary>
    public string WeightsSha256 { get; }

    /// <summary>The byte count of the full model.</summary>
    public long WeightsByteLength { get; }
}

/// <summary>
/// The owner of the version 3 manifest write: it puts the full model and the three
/// continuation state files into the canonical checkpoint directory and seals them
/// with its own manifest. This is a separate assembly path beside the former manifest
/// write: it does not touch the bytes, the field order or the version 1 and 2 constructors.
/// </summary>
/// <remarks>
/// This same owner reads its manifest strictly: <see cref="ReadManifestSchemaName"/>
/// names the schema of the candidate, and <see cref="OpenSealedSupervised"/> opens it
/// by the version 3 rules. The read does not invoke the preference dataset manifest check.
/// </remarks>
public static class RepositoryOwnedSupervisedModelCheckpointManifestSealer
{
    /// <summary>The schema name of the version 3 supervised-only training manifest.</summary>
    public const string CurrentSchema =
        "repository-owned-model-checkpoint-manifest-v3-sft-continuation";

    /// <summary>The training kind name of this manifest.</summary>
    public const string SupervisedOnlyTrainingKindName = "SupervisedOnly";

    /// <summary>Rejection of an unfit publication request.</summary>
    public const string RequestInvalidCode = "SFT_CHECKPOINT_REQUEST_INVALID";

    /// <summary>Rejection when the transaction candidate is not accepted yet.</summary>
    public const string CandidateNotAcceptedCode =
        "SFT_CHECKPOINT_CANDIDATE_NOT_ACCEPTED";

    /// <summary>Rejection of a shifted or inconsistent parent.</summary>
    public const string ParentConflictCode = "SFT_CHECKPOINT_PARENT_CONFLICT";

    /// <summary>Rejection of a foreign or inconsistent lesson dataset manifest.</summary>
    public const string DatasetConflictCode = "SFT_CHECKPOINT_DATASET_CONFLICT";

    /// <summary>Rejection of a child slot occupied by foreign bytes.</summary>
    public const string ChildSlotConflictCode =
        "SFT_CHECKPOINT_CHILD_SLOT_CONFLICT";

    /// <summary>Rejection of an unrecognized scheduler policy.</summary>
    public const string SchedulerPolicyInvalidCode =
        "SFT_CHECKPOINT_SCHEDULER_POLICY_INVALID";

    /// <summary>Rejection of unfit accepted state bytes.</summary>
    public const string StateBytesInvalidCode =
        "SFT_CHECKPOINT_STATE_BYTES_INVALID";

    /// <summary>Rejection of a write to the canonical directory that is not durable.</summary>
    public const string WriteNotDurableCode = "SFT_CHECKPOINT_WRITE_NOT_DURABLE";

    /// <summary>Rejection of an unavailable file boundary.</summary>
    public const string UnavailableCode = "SFT_CHECKPOINT_UNAVAILABLE";

    /// <summary>Rejection of a platform without verifiable file boundaries.</summary>
    public const string PlatformUnsupportedCode =
        "SFT_CHECKPOINT_PLATFORM_UNSUPPORTED";

    /// <summary>Rejection of reading a manifest whose schema is not the one this owner reads.</summary>
    public const string ManifestSchemaNotSupervisedCode =
        "SFT_CHECKPOINT_MANIFEST_SCHEMA_NOT_SUPERVISED";

    /// <summary>Rejection of an unfit or incomplete manifest document.</summary>
    public const string ManifestDocumentInvalidCode =
        "SFT_CHECKPOINT_MANIFEST_DOCUMENT_INVALID";

    /// <summary>Rejection of a foreign, missing or reordered manifest field.</summary>
    public const string ManifestFieldOrderInvalidCode =
        "SFT_CHECKPOINT_MANIFEST_FIELD_ORDER_INVALID";

    /// <summary>Rejection of a mismatched hash of the manifest itself.</summary>
    public const string ManifestSelfHashMismatchCode =
        "SFT_CHECKPOINT_MANIFEST_SELF_HASH_MISMATCH";

    /// <summary>Rejection of a state file binding that mismatches its bytes on disk.</summary>
    public const string ManifestStateBindingMismatchCode =
        "SFT_CHECKPOINT_MANIFEST_STATE_BINDING_MISMATCH";

    /// <summary>Rejection of mismatched full-model weights of this checkpoint.</summary>
    public const string ManifestWeightsMismatchCode =
        "SFT_CHECKPOINT_MANIFEST_WEIGHTS_MISMATCH";

    /// <summary>Rejection of a broken "parent plus one" step scale.</summary>
    public const string ManifestStepScaleInvalidCode =
        "SFT_CHECKPOINT_MANIFEST_STEP_SCALE_INVALID";

    // The read and write buffer size for the files of this publication.
    private const int FileBufferSize = 81920;

    // The length of a canonical hash in lowercase hexadecimal digits.
    private const int HashHexLength = 64;

    // The limit on the number of provenance references: the same as in the former manifest.
    private const int MaximumProvenanceRefCount = 32;

    // The length limit of one provenance reference.
    private const int MaximumProvenanceRefLength = 256;

    // The byte limit of the manifest itself, both when writing and when checking a retry.
    private const long MaximumManifestBytes = 2L * 1024L * 1024L;

    // The name prefix of the staging file of this publication.
    private const string TempPrefix = ".sft-publish.";

    // The name suffix of the staging file of this publication.
    private const string TempSuffix = ".tmp";

    // The manifest field names in canonical order: the write follows them.
    private const string SchemaProperty = "schema";
    private const string ContextProperty = "context";
    private const string TrainingKindProperty = "trainingKind";
    private const string DomainProperty = "domain";
    private const string DesignPatternProperty = "designPattern";
    private const string ModelIdProperty = "modelId";
    private const string VersionProperty = "version";
    private const string StepProperty = "step";
    private const string RepositoryRelativeCheckpointDirectoryProperty =
        "repositoryRelativeCheckpointDirectory";
    private const string RepositoryRelativeWeightsPathProperty =
        "repositoryRelativeWeightsPath";
    private const string RepositoryRelativeManifestPathProperty =
        "repositoryRelativeManifestPath";
    private const string PublishedWeightsSha256Property = "publishedWeightsSha256";
    private const string PublishedWeightsByteLengthProperty =
        "publishedWeightsByteLength";
    private const string CandidateAdapterSha256Property = "candidateAdapterSha256";
    private const string CandidateAdapterByteLengthProperty =
        "candidateAdapterByteLength";
    private const string SupervisedTransactionProperty = "supervisedTransaction";
    private const string TransactionIdProperty = "transactionId";
    private const string RepositoryRelativeLeafPathProperty =
        "repositoryRelativeLeafPath";
    private const string ParentCheckpointProperty = "parentCheckpoint";
    private const string ParentManifestSha256Property = "parentManifestSha256";
    private const string SupervisedDatasetManifestProperty =
        "supervisedDatasetManifest";
    private const string ManifestSha256Property = "manifestSha256";
    private const string SupervisedStateFilesProperty = "supervisedStateFiles";
    private const string ContinuationDescriptorProperty = "continuationDescriptor";
    private const string OptimizerStateProperty = "optimizerState";
    private const string RandomStateProperty = "randomState";
    private const string FileNameProperty = "fileName";
    private const string Sha256Property = "sha256";
    private const string ByteLengthProperty = "byteLength";
    private const string SupervisedContinuationProperty = "supervisedContinuation";
    private const string SchemaVersionProperty = "schemaVersion";
    private const string ParentCheckpointStepProperty = "parentCheckpointStep";
    private const string CheckpointStepProperty = "checkpointStep";
    private const string OptimizerStepProperty = "optimizerStep";
    private const string OptimizerStateSha256Property = "optimizerStateSha256";
    private const string OptimizerStateByteLengthProperty =
        "optimizerStateByteLength";
    private const string RandomStateSha256Property = "randomStateSha256";
    private const string RandomStateByteLengthProperty = "randomStateByteLength";
    private const string TokenizerSha256Property = "tokenizerSha256";
    private const string RuntimeConfigSha256Property = "runtimeConfigSha256";
    private const string TopologySha256Property = "topologySha256";
    private const string LoraSha256Property = "loraSha256";
    private const string SealedDatasetManifestSha256Property =
        "sealedDatasetManifestSha256";
    private const string CursorProperty = "cursor";
    private const string TargetModeProperty = "targetMode";
    private const string MaterialFramingProperty = "materialFraming";
    private const string SchedulerPolicyProperty = "schedulerPolicy";
    private const string RuntimeCompatibilityProperty = "runtimeCompatibility";
    private const string ConfigSha256Property = "configSha256";
    private const string TrainerSha256Property = "trainerSha256";
    private const string SchemaSha256Property = "schemaSha256";
    private const string CompatibilityKeyProperty = "compatibilityKey";
    private const string CreatedAtUtcProperty = "createdAtUtc";
    private const string ProvenanceRefsProperty = "provenanceRefs";
    private const string StepSha256Property = "checkpointSha256";
    private const string ParentStepProperty = "step";
    private const string ParentByteLengthProperty = "checkpointByteLength";
    private const string ParentManifestPathProperty =
        "repositoryRelativeManifestPath";

    /// <summary>
    /// Puts the full model and the three accepted state files into the canonical
    /// checkpoint directory and seals them with a version 3 manifest. The manifest is
    /// written last: its presence is exactly what means that the publication happened in full.
    /// A retry of the same publication returns the same manifest and writes nothing anew.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
        PersistAndSeal(
            RepositoryOwnedSupervisedPublishedStateAddress? address,
            Action<Stream>? writeFullModelBytes,
            RepositoryOwnedSupervisedModelCheckpointPublicationRequest? request)
    {
        // Without an address, a weight writer and a request there is nothing to publish,
        // and that is a request error.
        if (address is null || writeFullModelBytes is null || request is null)
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                "Публикация требует адреса, писателя весов и запроса публикации.",
                RequestInvalidCode);
        }

        // The platform must support the check of an open handle.
        if (!SecureLocalFileBoundary.IsSupportedPlatform())
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                "Платформа не поддерживает проверяемые файловые границы публикации.",
                PlatformUnsupportedCode);
        }

        // The composition of the request is checked before the first write, not after it.
        var requestCheck = ValidateRequest(request);
        if (requestCheck is not null)
        {
            return requestCheck
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        try
        {
            // The canonical checkpoint directory.
            var checkpoint = address.Checkpoint;
            // The accepted transaction leaf: its composition is already checked above.
            var leaf = request.AcceptedTransaction!;
            // The bytes of the three accepted parts are read from the transaction leaf and
            // checked against its own bindings: the publication does not trust the caller's memory.
            var acceptedBytes = ReadAcceptedStateBytes(leaf);
            if (!acceptedBytes.IsSuccess || acceptedBytes.Value is null)
            {
                return acceptedBytes
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The same bytes receive the names of the canonical branch: in the published
            // directory the three parts carry names with the supervised-training prefix.
            var publishedStateFiles = RepositoryOwnedSupervisedStateFiles
                .BindStateFiles(
                    RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
                    acceptedBytes.Value.ContinuationDescriptor,
                    acceptedBytes.Value.OptimizerState,
                    acceptedBytes.Value.RandomState);
            if (!publishedStateFiles.IsSuccess || publishedStateFiles.Value is null)
            {
                return publishedStateFiles
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The checkpoint directory is created for the owner of this process only.
            var rootReady = EnsureCheckpointRoot(checkpoint.CheckpointRoot);
            if (!rootReady.IsSuccess)
            {
                return rootReady
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // An already written manifest means a publication that happened: a retry checks it
            // byte for byte and writes nothing anew.
            if (File.Exists(checkpoint.ManifestPath))
            {
                return RepeatAlreadyPublished(
                    address,
                    request,
                    leaf,
                    publishedStateFiles.Value);
            }

            // The full model is put first: it is the largest and its hash goes into the
            // manifest.
            var weights = PublishFullModel(checkpoint, writeFullModelBytes);
            if (!weights.IsSuccess || weights.Value is null)
            {
                return weights
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The three continuation state files are put with those same accepted bytes.
            var stateWritten = PublishStateFiles(
                address,
                publishedStateFiles.Value,
                acceptedBytes.Value);
            if (!stateWritten.IsSuccess)
            {
                return stateWritten
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The manifest is assembled from the already written bytes and already verified bindings.
            var manifest = BuildManifest(
                address,
                request,
                leaf,
                publishedStateFiles.Value,
                weights.Value);
            if (!manifest.IsSuccess || manifest.Value is null)
            {
                return manifest
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The canonical bytes of the manifest.
            var canonical = WriteCanonicalManifestBytes(manifest.Value);
            if (!canonical.IsSuccess || canonical.Value is null)
            {
                return canonical
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The manifest is put last: before that step the checkpoint is incomplete.
            var sealed_ = PublishBytes(
                checkpoint.CheckpointRoot,
                checkpoint.ManifestPath,
                canonical.Value,
                Sha256Hex(canonical.Value));
            if (!sealed_.IsSuccess)
            {
                return sealed_
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // The written manifest is read back from disk in full and must match its own
            // canonical bytes.
            var readBack = ReadBoundedBytes(
                checkpoint.ManifestPath,
                MaximumManifestBytes);
            if (!readBack.IsSuccess || readBack.Value is null)
            {
                return readBack
                    .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
            }

            // A divergence between the written and the assembled bytes does not count as a publication.
            if (!readBack.Value.AsSpan().SequenceEqual(canonical.Value))
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                    "Записанная опись точки сохранения не совпала со своими каноническими байтами.",
                    WriteNotDurableCode);
            }

            // The checkpoint is published in full.
            return OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
                .Ok(manifest.Value);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of a file operation is a rejection of the request, not an exception.
            return Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                "Файловая граница публикации точки сохранения недоступна.",
                UnavailableCode);
        }
    }

    // A retry of an already published checkpoint: the manifest is checked byte for byte,
    // there is no new write. So a retry of the same accepted candidate returns the same manifest.
    private static OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
        RepeatAlreadyPublished(
            RepositoryOwnedSupervisedPublishedStateAddress address,
            RepositoryOwnedSupervisedModelCheckpointPublicationRequest request,
            SupervisedTrainingTransactionLeaf acceptedTransaction,
            RepositoryOwnedSupervisedStateFileSet publishedStateFiles)
    {
        // The canonical directory of this checkpoint.
        var checkpoint = address.Checkpoint;
        // A retry must check the whole published set, including all three state files:
        // a match of the manifest with the accepted transaction is not enough.
        var opened = OpenSealedSupervised(checkpoint);
        if (!opened.IsSuccess || opened.Value is null)
            return opened.MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();

        // Without the full model the presence of a manifest does not count as a publication.
        if (!File.Exists(checkpoint.WeightsPath))
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                "Опись точки сохранения есть, а её полной модели нет: это не опубликованная точка.",
                ChildSlotConflictCode);
        }

        // The hash and length of the already stored full model are computed over its bytes.
        var weights = MeasureFile(checkpoint.WeightsPath);
        if (!weights.IsSuccess || weights.Value is null)
            return weights.MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();

        // The manifest is reassembled from the same parts as during the first write.
        var manifest = BuildManifest(
            address,
            request,
            acceptedTransaction,
            publishedStateFiles,
            weights.Value);
        if (!manifest.IsSuccess || manifest.Value is null)
            return manifest;

        // The canonical bytes of the reassembled manifest.
        var canonical = WriteCanonicalManifestBytes(manifest.Value);
        if (!canonical.IsSuccess || canonical.Value is null)
        {
            return canonical
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        // The bytes of the already stored manifest are read from disk in full.
        var stored = ReadBoundedBytes(checkpoint.ManifestPath, MaximumManifestBytes);
        if (!stored.IsSuccess || stored.Value is null)
        {
            return stored
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        // The same bytes are the same retry; other bytes are a child slot occupied by a
        // stranger, and no new checkpoint name is chosen in that case.
        return stored.Value.AsSpan().SequenceEqual(canonical.Value)
            ? OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>.Ok(
                manifest.Value)
            : Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                "Дочернее место этой точки сохранения занято описью с другими байтами.",
                ChildSlotConflictCode);
    }

    // Checks the composition of the publication request before the first write.
    private static OperationResult<bool>? ValidateRequest(
        RepositoryOwnedSupervisedModelCheckpointPublicationRequest request)
    {
        // Only an accepted candidate is published: a reserved, partially written or absent
        // candidate does not become a checkpoint.
        if (request.AcceptedTransaction is null
            || request.AcceptedTransaction.AcceptedCandidate is null
            || request.AcceptedTransaction.Reservation.State
                != SupervisedTrainingTransactionState.CandidateAccepted)
        {
            return OperationResult<bool>.Fail(
                "Публикация точки сохранения требует уже принятого кандидата сделки обучения с учителем.",
                CandidateNotAcceptedCode);
        }

        // The parent lineage is mandatory: a supervised lesson always has a parent from
        // which the weights were read.
        var parent = request.ParentCheckpoint;
        if (parent is null
            || parent.Step <= 0
            || !IsCanonicalSha256Hex(parent.CheckpointSha256)
            || parent.CheckpointByteLength <= 0
            || string.IsNullOrWhiteSpace(parent.RepositoryRelativeManifestPath))
        {
            return OperationResult<bool>.Fail(
                "Публикация требует полной родословной родителя: путь описи, шаг, отпечаток и длину его весов.",
                RequestInvalidCode);
        }

        // The hash of the parent manifest is mandatory as a separate field.
        if (!IsCanonicalSha256Hex(request.ParentManifestSha256))
        {
            return OperationResult<bool>.Fail(
                "Публикация требует канонического отпечатка описи родителя.",
                RequestInvalidCode);
        }

        // The lesson dataset manifest is mandatory and is not fabricated.
        if (request.SealedDataset is null
            || request.SealedDataset.Address is null
            || !IsCanonicalSha256Hex(request.SealedDataset.ManifestSha256))
        {
            return OperationResult<bool>.Fail(
                "Публикация урока с учителем требует запечатанной описи набора уроков.",
                DatasetConflictCode);
        }

        // The runtime identity must be complete.
        if (!IsWellFormedRuntimeCompatibility(request.RuntimeCompatibility))
        {
            return OperationResult<bool>.Fail(
                "Публикация требует полного опознания среды выполнения.",
                RequestInvalidCode);
        }

        // The provenance references must stay within their own count and length limits.
        var refs = request.ProvenanceRefs;
        if (refs is null || refs.Count > MaximumProvenanceRefCount)
        {
            return OperationResult<bool>.Fail(
                "Ссылки на происхождение публикации выходят за свой предел числа.",
                RequestInvalidCode);
        }

        // Every reference must be non-empty and no longer than its own limit.
        foreach (var reference in refs)
        {
            // An empty or overly long reference is not written by the manifest.
            if (string.IsNullOrWhiteSpace(reference)
                || reference.Length > MaximumProvenanceRefLength)
            {
                return OperationResult<bool>.Fail(
                    "Ссылка на происхождение публикации пуста или длиннее своего предела.",
                    RequestInvalidCode);
            }
        }

        // The composition of the request is fit: there is no rejection.
        return null;
    }

    // Reads the three accepted parts from the transaction leaf and checks them against its bindings.
    private static OperationResult<AcceptedStateBytes> ReadAcceptedStateBytes(
        SupervisedTrainingTransactionLeaf acceptedTransaction)
    {
        // The accepted candidate envelope of this leaf.
        var acceptedCandidate = acceptedTransaction.AcceptedCandidate!;
        // The address of the transaction leaf: the names of the four parts belong to it.
        var leafAddress = acceptedTransaction.Address;
        // The continuation description is read by its own name in the transaction leaf,
        // within the byte count that its own binding recorded.
        var continuation = ReadBoundedBytes(
            leafAddress.ContinuationDescriptorPath,
            acceptedCandidate.StateFiles.ContinuationDescriptor.ByteLength);
        if (!continuation.IsSuccess || continuation.Value is null)
            return continuation.MapError<AcceptedStateBytes>();

        // The optimizer state is read by its own name in the same leaf.
        var optimizer = ReadBoundedBytes(
            leafAddress.OptimizerStatePath,
            acceptedCandidate.StateFiles.OptimizerState.ByteLength);
        if (!optimizer.IsSuccess || optimizer.Value is null)
            return optimizer.MapError<AcceptedStateBytes>();

        // The random number generator state is read by its own name.
        var random = ReadBoundedBytes(
            leafAddress.RandomStatePath,
            acceptedCandidate.StateFiles.RandomState.ByteLength);
        if (!random.IsSuccess || random.Value is null)
            return random.MapError<AcceptedStateBytes>();

        // The read bytes are checked against the bindings of the accepted set: first the
        // byte count, then the hash, each with its own named code.
        var verified = RepositoryOwnedSupervisedStateFiles.VerifyPresentedBytes(
            acceptedCandidate.StateFiles,
            continuation.Value,
            optimizer.Value,
            random.Value);
        if (!verified.IsSuccess)
            return verified.MapError<AcceptedStateBytes>();

        // The three accepted parts are read and checked.
        return OperationResult<AcceptedStateBytes>.Ok(
            new AcceptedStateBytes(
                continuation.Value,
                optimizer.Value,
                random.Value));
    }

    // Puts the full model into the canonical directory and measures its hash and length.
    private static OperationResult<FileObservation> PublishFullModel(
        RepositoryOwnedModelCheckpointAddress checkpoint,
        Action<Stream> writeFullModelBytes)
    {
        // The name of the weight staging file is unique and matches no permanent name of
        // the directory.
        var temporary = Path.Combine(
            checkpoint.CheckpointRoot,
            TempPrefix + Guid.NewGuid().ToString("N") + TempSuffix);
        try
        {
            // The staging file is created as new only and is written through.
            using (var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                       temporary,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       FileOptions.WriteThrough,
                       FileBufferSize))
            {
                // The model writes its bytes directly into the staging file: this write does
                // not hold the weights in memory in full.
                writeFullModelBytes(stream);
                // The buffers are flushed to disk, not only into the process cache.
                stream.Flush(flushToDisk: true);
                // The open handle must lead to the requested path.
                if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                        stream.SafeFileHandle,
                        temporary))
                {
                    return Fail<FileObservation>(
                        "Подготовительный файл полной модели сменил путь.",
                        WriteNotDurableCode);
                }
            }

            // The hash and length are computed over the bytes from disk, not over memory.
            var staged = MeasureFile(temporary);
            if (!staged.IsSuccess || staged.Value is null)
            {
                DeleteTemporaryFile(temporary);
                return staged;
            }

            // An unfinished publication does not prove the ownership of the weights.
            // The writer restores the full model from the accepted candidate without
            // training; continuation is possible only with those same bytes on disk.
            if (File.Exists(checkpoint.WeightsPath))
            {
                var existing = MeasureFile(checkpoint.WeightsPath);
                DeleteTemporaryFile(temporary);
                if (!existing.IsSuccess || existing.Value is null)
                    return existing;
                return existing.Value == staged.Value
                    ? existing
                    : Fail<FileObservation>(
                        "Незапечатанное дочернее место содержит веса другого кандидата.",
                        ChildSlotConflictCode);
            }

            // The permanent name receives the bytes by one rename. The rename here is the
            // same one with which versions 1 and 2 write the canonical checkpoint directory:
            // the files of this directory carry no custody rights that a custody-checked rename
            // requires, and permissions must not be written differently within one directory.
            File.Move(temporary, checkpoint.WeightsPath);
            // The renamed full model is measured once more under its own name.
            return MeasureFile(checkpoint.WeightsPath);
        }
        catch (IOException) when (File.Exists(checkpoint.WeightsPath))
        {
            // The permanent name was taken while this write was running: the staging file is
            // removed, and the occupied child slot rejects with its own code.
            DeleteTemporaryFile(temporary);
            return Fail<FileObservation>(
                "Полная модель этого листа точки сохранения записана другой записью.",
                ChildSlotConflictCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure: the staging file does not stay behind as garbage.
            DeleteTemporaryFile(temporary);
            return Fail<FileObservation>(
                "Файловая граница записи полной модели недоступна.",
                UnavailableCode);
        }
    }

    // Puts the three continuation state files with those same accepted bytes.
    private static OperationResult<bool> PublishStateFiles(
        RepositoryOwnedSupervisedPublishedStateAddress address,
        RepositoryOwnedSupervisedStateFileSet publishedStateFiles,
        AcceptedStateBytes acceptedBytes)
    {
        // The continuation description.
        var continuation = PublishBytes(
            address.Checkpoint.CheckpointRoot,
            address.ContinuationDescriptorPath,
            acceptedBytes.ContinuationDescriptor,
            publishedStateFiles.ContinuationDescriptor.Sha256);
        if (!continuation.IsSuccess)
            return continuation;

        // The optimizer state: exactly the same bytes that the candidate accepted.
        var optimizer = PublishBytes(
            address.Checkpoint.CheckpointRoot,
            address.OptimizerStatePath,
            acceptedBytes.OptimizerState,
            publishedStateFiles.OptimizerState.Sha256);
        if (!optimizer.IsSuccess)
            return optimizer;

        // The random number generator state: the same bytes as well.
        return PublishBytes(
            address.Checkpoint.CheckpointRoot,
            address.RandomStatePath,
            acceptedBytes.RandomState,
            publishedStateFiles.RandomState.Sha256);
    }

    // Durably puts the given bytes under a permanent name in the canonical directory.
    private static OperationResult<bool> PublishBytes(
        string checkpointRoot,
        string path,
        ReadOnlyMemory<byte> bytes,
        string expectedSha256)
    {
        // An already stored file is checked against its own bytes: an interrupted
        // publication of our own continues, foreign bytes reject with their own code.
        if (File.Exists(path))
        {
            // The bytes of the already stored file are read from disk in full.
            var stored = ReadBoundedBytes(path, bytes.Length);
            if (!stored.IsSuccess || stored.Value is null)
                return stored.MapError<bool>();

            // The same bytes are the continuation of our own write, other bytes are an occupied slot.
            return stored.Value.AsSpan().SequenceEqual(bytes.Span)
                ? OperationResult<bool>.Ok(true)
                : Fail<bool>(
                    $"Файл «{Path.GetFileName(path)}» в листе точки сохранения занят другими байтами.",
                    ChildSlotConflictCode);
        }

        // The name of the staging file of this write is unique.
        var temporary = Path.Combine(
            checkpointRoot,
            TempPrefix + Guid.NewGuid().ToString("N") + TempSuffix);
        try
        {
            // The staging file is created as new only and is written through.
            using (var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                       temporary,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       FileOptions.WriteThrough,
                       FileBufferSize))
            {
                // The bytes are written in full in one pass.
                stream.Write(bytes.Span);
                // The buffers are flushed to disk, not only into the process cache.
                stream.Flush(flushToDisk: true);
                // The open handle must lead to the requested path.
                if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                        stream.SafeFileHandle,
                        temporary))
                {
                    return Fail<bool>(
                        "Подготовительный файл листа точки сохранения сменил путь.",
                        WriteNotDurableCode);
                }
            }

            // The hash of the staging file is computed over its bytes from disk.
            var staged = MeasureFile(temporary);
            if (!staged.IsSuccess || staged.Value is null)
            {
                DeleteTemporaryFile(temporary);
                return staged.MapError<bool>();
            }

            // The hash and length must match the ones presented before the rename.
            if (staged.Value.ByteLength != bytes.Length
                || !StringComparer.Ordinal.Equals(expectedSha256, staged.Value.Sha256))
            {
                DeleteTemporaryFile(temporary);
                return Fail<bool>(
                    "Подготовительный файл листа точки сохранения не совпал со своими байтами.",
                    WriteNotDurableCode);
            }

            // The permanent name receives the bytes by one rename: by the same technique with
            // which versions 1 and 2 write the canonical checkpoint directory.
            File.Move(temporary, path);
            // The file is durably put under its own permanent name.
            return File.Exists(path)
                ? OperationResult<bool>.Ok(true)
                : Fail<bool>(
                    "Перенос файла листа точки сохранения на постоянное имя не состоялся.",
                    WriteNotDurableCode);
        }
        catch (IOException) when (File.Exists(path))
        {
            // The permanent name was taken while this write was running: the staging file is
            // removed, and the occupied child slot rejects with its own code.
            DeleteTemporaryFile(temporary);
            return Fail<bool>(
                $"Файл «{Path.GetFileName(path)}» этого листа точки сохранения записан другой записью.",
                ChildSlotConflictCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal write failure: the staging file does not stay behind as garbage.
            DeleteTemporaryFile(temporary);
            return Fail<bool>(
                "Файловая граница записи файла листа точки сохранения недоступна.",
                UnavailableCode);
        }
    }

    // Assembles the version 3 manifest from the already written bytes and verified bindings.
    private static OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>
        BuildManifest(
            RepositoryOwnedSupervisedPublishedStateAddress address,
            RepositoryOwnedSupervisedModelCheckpointPublicationRequest request,
            SupervisedTrainingTransactionLeaf acceptedTransaction,
            RepositoryOwnedSupervisedStateFileSet publishedStateFiles,
            FileObservation weights)
    {
        // The canonical directory of this checkpoint.
        var checkpoint = address.Checkpoint;
        // The accepted candidate envelope of this leaf.
        var acceptedCandidate = acceptedTransaction.AcceptedCandidate!;
        // The typed continuation of the accepted candidate.
        var continuation = acceptedCandidate.Continuation;
        // The scheduler policy must start the session from the beginning: this path has no
        // other policy, and it is not substituted silently.
        if (continuation.SchedulerPolicy
            != RepositoryOwnedSupervisedSchedulerPolicy.NewSession)
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointManifest>(
                "Продолжение обучения с учителем публикуется только с политикой планировщика «новая сессия».",
                SchedulerPolicyInvalidCode);
        }

        // The manifest is assembled without its own hash: the hash is computed over these bytes.
        var unsigned = new RepositoryOwnedSupervisedModelCheckpointManifest(
            CurrentSchema,
            RepositoryOwnedModelCheckpointManifestSealer.CurrentContext,
            SupervisedOnlyTrainingKindName,
            checkpoint.DomainSlug,
            checkpoint.DesignPatternSlug,
            checkpoint.ModelIdSlug,
            checkpoint.ModelVersion,
            checkpoint.Step,
            checkpoint.CheckpointRootRelativePath,
            checkpoint.WeightsRelativePath,
            checkpoint.ManifestRelativePath,
            weights.Sha256,
            weights.ByteLength,
            acceptedCandidate.AdapterSnapshot.Sha256,
            acceptedCandidate.AdapterSnapshot.ByteLength,
            acceptedCandidate.Reservation.TransactionId,
            acceptedTransaction.Address.TransactionLeafRootRelativePath,
            request.ParentCheckpoint!,
            request.ParentManifestSha256!,
            request.SealedDataset!.Address.ManifestRelativePath,
            request.SealedDataset!.ManifestSha256,
            publishedStateFiles,
            continuation,
            request.RuntimeCompatibility!,
            request.CreatedAtUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
            Array.AsReadOnly(request.ProvenanceRefs!.ToArray()),
            string.Empty);

        // The canonical bytes of the manifest without its hash.
        var unsignedBytes = WriteCanonicalManifestBytes(unsigned);
        if (!unsignedBytes.IsSuccess || unsignedBytes.Value is null)
        {
            return unsignedBytes
                .MapError<RepositoryOwnedSupervisedModelCheckpointManifest>();
        }

        // The manifest hash is computed over the manifest without its own value: there is no recursion.
        var manifestSha256 = Sha256Hex(unsignedBytes.Value);
        // The signed manifest: the same content plus its own hash.
        return OperationResult<RepositoryOwnedSupervisedModelCheckpointManifest>.Ok(
            new RepositoryOwnedSupervisedModelCheckpointManifest(
                unsigned.Schema,
                unsigned.Context,
                unsigned.TrainingKind,
                unsigned.DomainSlug,
                unsigned.DesignPatternSlug,
                unsigned.ModelIdSlug,
                unsigned.ModelVersion,
                unsigned.Step,
                unsigned.RepositoryRelativeCheckpointDirectory,
                unsigned.RepositoryRelativeWeightsPath,
                unsigned.RepositoryRelativeManifestPath,
                unsigned.PublishedWeightsSha256,
                unsigned.PublishedWeightsByteLength,
                unsigned.CandidateAdapterSha256,
                unsigned.CandidateAdapterByteLength,
                unsigned.TransactionId,
                unsigned.RepositoryRelativeTransactionLeafPath,
                unsigned.ParentCheckpoint,
                unsigned.ParentManifestSha256,
                unsigned.SupervisedDatasetManifestRelativePath,
                unsigned.SupervisedDatasetManifestSha256,
                unsigned.StateFiles,
                unsigned.Continuation,
                unsigned.RuntimeCompatibility,
                unsigned.CreatedAtUtc,
                unsigned.ProvenanceRefs,
                manifestSha256));
    }

    /// <summary>
    /// Reads only the schema name of the checkpoint manifest, without parsing and
    /// without verifying the whole manifest. By this name the discovery of the latest
    /// checkpoint chooses which strict reader opens the candidate: the former reader of
    /// the version 1 and 2 schemas or this own reader of version 3.
    /// </summary>
    /// <remarks>
    /// The probe is deliberately cheap and asserts nothing about the fitness of the
    /// remaining fields: fitness itself is proven by the strict read already.
    /// </remarks>
    public static OperationResult<string> ReadManifestSchemaName(
        RepositoryOwnedModelCheckpointAddress? address)
    {
        // Without the directory address there is nothing to read, and that is a request error.
        if (address is null)
        {
            return Fail<string>(
                "Проба имени договора описи требует адреса листа точки сохранения.",
                RequestInvalidCode);
        }

        // The manifest bytes are read in full within the manifest's own limit.
        var bytes = ReadBoundedBytes(address.ManifestPath, MaximumManifestBytes);
        if (!bytes.IsSuccess || bytes.Value is null)
            return bytes.MapError<string>();

        try
        {
            // The manifest document is parsed strictly, without comments and trailing commas.
            using var document = JsonDocument.Parse(
                bytes.Value,
                ManifestJsonDocumentOptions);
            // The manifest must be an object, otherwise there is no schema name in it.
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Fail<string>(
                    "Документ описи точки сохранения не является объектом.",
                    ManifestDocumentInvalidCode);
            }

            // The schema name stands as the first field and must be a non-empty string.
            if (!document.RootElement.TryGetProperty(SchemaProperty, out var schema)
                || schema.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(schema.GetString()))
            {
                return Fail<string>(
                    "Документ описи точки сохранения не называет своего договора.",
                    ManifestDocumentInvalidCode);
            }

            // Only the schema name has been read.
            return OperationResult<string>.Ok(schema.GetString()!);
        }
        catch (JsonException)
        {
            // An unfit document is a named rejection, not an exception.
            return Fail<string>(
                "Документ описи точки сохранения не разбирается как JSON.",
                ManifestDocumentInvalidCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal read failure is a rejection, not an exception.
            return Fail<string>(
                "Опись точки сохранения недоступна для чтения.",
                UnavailableCode);
        }
    }

    /// <summary>
    /// Strictly opens one published checkpoint of schema version 3 by its own rules.
    /// This is a separate read branch: it does not invoke the preference dataset manifest
    /// check and does not expect a preference manifest.
    /// </summary>
    /// <remarks>
    /// What exactly this read proves, in human words: the manifest names exactly
    /// the version 3 schema and the supervised-only training kind; it carries
    /// exactly its own fields, exactly in their own order, with none foreign and
    /// none missing; its hash agrees with its own bytes by that very rule by which
    /// the writer computed it; the three state files lie in this same canonical
    /// directory under their own published names, and their real bytes agree with
    /// the declared hashes and lengths twice — both with the bindings of the
    /// top-level manifest and with the fields of the continuation; the full model
    /// agrees with its declared hash and length; the store step equals the parent
    /// step plus one, while the optimizer step stays on its own scale. The full
    /// description of the continuation lives in its own sibling file: here it is
    /// identified by hash and length, while its own detailed read belongs to its
    /// own owner and to a separate resumption step.
    /// </remarks>
    public static OperationResult<RepositoryOwnedSupervisedModelCheckpointOpenResult>
        OpenSealedSupervised(RepositoryOwnedModelCheckpointAddress? address)
    {
        // Without the directory address there is nothing to open, and that is a request error.
        if (address is null)
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Строгое чтение точки сохранения требует адреса её листа.",
                RequestInvalidCode);
        }

        // A platform without verifiable file boundaries does not use this read.
        if (!SecureLocalFileBoundary.IsSupportedPlatform())
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Платформа без проверяемых файловых границ не читает точку сохранения.",
                PlatformUnsupportedCode);
        }

        // A reparse point anywhere in the directory path is forbidden by this same general prohibition.
        if (SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(
                address.CheckpointRoot))
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Путь листа точки сохранения содержит точку перехода.",
                UnavailableCode);
        }

        // The manifest bytes are read in full within the manifest's own limit.
        var manifestBytes = ReadBoundedBytes(
            address.ManifestPath,
            MaximumManifestBytes);
        if (!manifestBytes.IsSuccess || manifestBytes.Value is null)
        {
            return manifestBytes
                .MapError<RepositoryOwnedSupervisedModelCheckpointOpenResult>();
        }

        // The parsed manifest fields in the manifest's canonical order.
        var parsed = ParseSupervisedManifestDocument(manifestBytes.Value);
        if (!parsed.IsSuccess || parsed.Value is null)
        {
            return parsed
                .MapError<RepositoryOwnedSupervisedModelCheckpointOpenResult>();
        }

        // The hash of the manifest itself is checked by the same rule as the writer's.
        var selfHash = VerifyManifestSelfHash(
            manifestBytes.Value,
            parsed.Value.ManifestSha256);
        if (!selfHash.IsSuccess)
        {
            return selfHash
                .MapError<RepositoryOwnedSupervisedModelCheckpointOpenResult>();
        }

        // The manifest must speak about the same directory in which it lies.
        if (parsed.Value.Step != address.Step
            || !StringComparer.Ordinal.Equals(parsed.Value.DomainSlug, address.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                parsed.Value.DesignPatternSlug,
                address.DesignPatternSlug)
            || !StringComparer.Ordinal.Equals(parsed.Value.ModelIdSlug, address.ModelIdSlug)
            || !StringComparer.Ordinal.Equals(parsed.Value.ModelVersion, address.ModelVersion)
            || !StringComparer.Ordinal.Equals(
                parsed.Value.RepositoryRelativeManifestPath,
                address.ManifestRelativePath)
            || !StringComparer.Ordinal.Equals(
                parsed.Value.RepositoryRelativeWeightsPath,
                address.WeightsRelativePath)
            || !StringComparer.Ordinal.Equals(
                parsed.Value.RepositoryRelativeCheckpointDirectory,
                address.CheckpointRootRelativePath))
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Опись точки сохранения называет не тот лист, в котором она лежит.",
                ManifestDocumentInvalidCode);
        }

        // The store scale: the step of this checkpoint equals the parent step plus one.
        if (parsed.Value.Step != parsed.Value.ParentCheckpoint.Step + 1
            || parsed.Value.Continuation.CheckpointStep != parsed.Value.Step
            || parsed.Value.Continuation.ParentCheckpointStep
                != parsed.Value.ParentCheckpoint.Step)
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Шкала шагов точки сохранения нарушена: шаг хранилища не равен шагу родителя плюс один.",
                ManifestStepScaleInvalidCode);
        }

        // The mandatory lesson dataset manifest must stand in the continuation as well.
        if (!StringComparer.Ordinal.Equals(
                parsed.Value.SupervisedDatasetManifestSha256,
                parsed.Value.Continuation.SealedDatasetManifestSha256))
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Отпечаток описи набора уроков в верхней описи и в продолжении не совпал.",
                DatasetConflictCode);
        }

        // The three state files are read from this same directory by their own names.
        var stateFiles = VerifyPublishedStateFiles(address, parsed.Value);
        if (!stateFiles.IsSuccess || stateFiles.Value is null)
        {
            return stateFiles
                .MapError<RepositoryOwnedSupervisedModelCheckpointOpenResult>();
        }

        // The full model of this checkpoint is checked against its declared hash.
        var weights = MeasureFile(address.WeightsPath);
        if (!weights.IsSuccess || weights.Value is null)
        {
            return weights
                .MapError<RepositoryOwnedSupervisedModelCheckpointOpenResult>();
        }

        // Mismatched full-model weights are a named rejection of this checkpoint.
        if (!StringComparer.Ordinal.Equals(
                weights.Value.Sha256,
                parsed.Value.PublishedWeightsSha256)
            || weights.Value.ByteLength != parsed.Value.PublishedWeightsByteLength)
        {
            return Fail<RepositoryOwnedSupervisedModelCheckpointOpenResult>(
                "Полная модель точки сохранения не сошлась с объявленным отпечатком или числом байтов.",
                ManifestWeightsMismatchCode);
        }

        // The checkpoint is read strictly and in full by the version 3 rules.
        return OperationResult<RepositoryOwnedSupervisedModelCheckpointOpenResult>.Ok(
            new RepositoryOwnedSupervisedModelCheckpointOpenResult(
                parsed.Value,
                stateFiles.Value,
                weights.Value.Sha256,
                weights.Value.ByteLength));
    }

    /// <summary>
    /// Writes the canonical bytes of the version 3 manifest in a fixed field order.
    /// There is no preference manifest among these fields at all.
    /// </summary>
    public static OperationResult<byte[]> WriteCanonicalManifestBytes(
        RepositoryOwnedSupervisedModelCheckpointManifest? manifest)
    {
        // Without a manifest there is nothing to write, and that is a request error.
        if (manifest is null)
        {
            return OperationResult<byte[]>.Fail(
                "Канонические байты требуют самой описи точки сохранения.",
                RequestInvalidCode);
        }

        // The target mode must be a recognized name.
        var targetModeName = ToTargetModeName(manifest.Continuation.TargetMode);
        // The material framing must be recognized as well.
        var framingName = ToMaterialFramingName(manifest.Continuation.MaterialFraming);
        // The scheduler policy must be recognized as well.
        var schedulerPolicyName = ToSchedulerPolicyName(
            manifest.Continuation.SchedulerPolicy);
        // An unrecognized name of any of the three is not written by the manifest.
        if (targetModeName is null
            || framingName is null
            || schedulerPolicyName is null)
        {
            return OperationResult<byte[]>.Fail(
                "Опись требует распознанных режима целей, рамки подачи и политики планировщика.",
                SchedulerPolicyInvalidCode);
        }

        try
        {
            // The stream collects the manifest bytes.
            using var buffer = new MemoryStream();
            // The manifest is written without indentation, with document validity checking.
            using (var writer = new Utf8JsonWriter(
                buffer,
                new JsonWriterOptions { Indented = false, SkipValidation = false }))
            {
                // The manifest object opens.
                writer.WriteStartObject();
                // The manifest schema name stands as the first field.
                writer.WriteString(SchemaProperty, manifest.Schema);
                // The common context of the checkpoint tree.
                writer.WriteString(ContextProperty, manifest.Context);
                // The training kind of this checkpoint is named directly.
                writer.WriteString(TrainingKindProperty, manifest.TrainingKind);
                // The domain of the checkpoint.
                writer.WriteString(DomainProperty, manifest.DomainSlug);
                // The design pattern.
                writer.WriteString(DesignPatternProperty, manifest.DesignPatternSlug);
                // The model identity.
                writer.WriteString(ModelIdProperty, manifest.ModelIdSlug);
                // The model version.
                writer.WriteString(VersionProperty, manifest.ModelVersion);
                // The step on the scale of the checkpoint store.
                writer.WriteNumber(StepProperty, manifest.Step);
                // The canonical directory of the checkpoint relative to the repository.
                writer.WriteString(
                    RepositoryRelativeCheckpointDirectoryProperty,
                    manifest.RepositoryRelativeCheckpointDirectory);
                // The full model relative to the repository.
                writer.WriteString(
                    RepositoryRelativeWeightsPathProperty,
                    manifest.RepositoryRelativeWeightsPath);
                // The manifest itself relative to the repository.
                writer.WriteString(
                    RepositoryRelativeManifestPathProperty,
                    manifest.RepositoryRelativeManifestPath);
                // The hash of the published full-model weights.
                writer.WriteString(
                    PublishedWeightsSha256Property,
                    manifest.PublishedWeightsSha256);
                // The byte count of the published full-model weights.
                writer.WriteNumber(
                    PublishedWeightsByteLengthProperty,
                    manifest.PublishedWeightsByteLength);
                // The hash of the accepted adapter snapshot: this is a different field.
                writer.WriteString(
                    CandidateAdapterSha256Property,
                    manifest.CandidateAdapterSha256);
                // The byte count of the accepted adapter snapshot.
                writer.WriteNumber(
                    CandidateAdapterByteLengthProperty,
                    manifest.CandidateAdapterByteLength);
                // The transaction whose candidate became this checkpoint, as its own object.
                writer.WriteStartObject(SupervisedTransactionProperty);
                // The transaction identity.
                writer.WriteString(TransactionIdProperty, manifest.TransactionId);
                // The leaf path of the transaction relative to the repository.
                writer.WriteString(
                    RepositoryRelativeLeafPathProperty,
                    manifest.RepositoryRelativeTransactionLeafPath);
                // The transaction object closes.
                writer.WriteEndObject();
                // The parent lineage as its own nested object.
                writer.WriteStartObject(ParentCheckpointProperty);
                // The parent manifest relative to the repository.
                writer.WriteString(
                    ParentManifestPathProperty,
                    manifest.ParentCheckpoint.RepositoryRelativeManifestPath);
                // The parent step on the store scale.
                writer.WriteNumber(ParentStepProperty, manifest.ParentCheckpoint.Step);
                // The hash of the parent weights.
                writer.WriteString(
                    StepSha256Property,
                    manifest.ParentCheckpoint.CheckpointSha256);
                // The byte count of the parent weights.
                writer.WriteNumber(
                    ParentByteLengthProperty,
                    manifest.ParentCheckpoint.CheckpointByteLength);
                // The parent lineage closes.
                writer.WriteEndObject();
                // The hash of the parent manifest as a separate field.
                writer.WriteString(
                    ParentManifestSha256Property,
                    manifest.ParentManifestSha256);
                // The mandatory lesson dataset manifest as its own nested object.
                writer.WriteStartObject(SupervisedDatasetManifestProperty);
                // The lesson dataset manifest relative to the repository.
                writer.WriteString(
                    RepositoryRelativeManifestPathProperty,
                    manifest.SupervisedDatasetManifestRelativePath);
                // The hash of the lesson dataset manifest.
                writer.WriteString(
                    ManifestSha256Property,
                    manifest.SupervisedDatasetManifestSha256);
                // The lesson dataset manifest closes.
                writer.WriteEndObject();
                // The bindings of the three state files as their own nested object.
                writer.WriteStartObject(SupervisedStateFilesProperty);
                // The continuation description.
                WriteStateFileBinding(
                    writer,
                    ContinuationDescriptorProperty,
                    manifest.StateFiles.ContinuationDescriptor);
                // The optimizer state.
                WriteStateFileBinding(
                    writer,
                    OptimizerStateProperty,
                    manifest.StateFiles.OptimizerState);
                // The random number generator state.
                WriteStateFileBinding(
                    writer,
                    RandomStateProperty,
                    manifest.StateFiles.RandomState);
                // The bindings of the three files close.
                writer.WriteEndObject();
                // The typed continuation as its own nested object. The full description of the
                // continuation lives in its own sibling file and is bound here by hash and
                // length; these fields let a strict reader identify the continuation before that
                // file is opened.
                writer.WriteStartObject(SupervisedContinuationProperty);
                // The schema version name of the continuation description.
                writer.WriteString(
                    SchemaVersionProperty,
                    manifest.Continuation.SchemaVersion);
                // The parent step on the store scale.
                writer.WriteNumber(
                    ParentCheckpointStepProperty,
                    manifest.Continuation.ParentCheckpointStep);
                // The step of this checkpoint on the same store scale.
                writer.WriteNumber(
                    CheckpointStepProperty,
                    manifest.Continuation.CheckpointStep);
                // The optimizer step stays its own separate scale.
                writer.WriteNumber(
                    OptimizerStepProperty,
                    manifest.Continuation.OptimizerStep);
                // The hash of the optimizer state bytes.
                writer.WriteString(
                    OptimizerStateSha256Property,
                    manifest.Continuation.OptimizerStateSha256);
                // The byte count of the optimizer state.
                writer.WriteNumber(
                    OptimizerStateByteLengthProperty,
                    manifest.Continuation.OptimizerStateByteLength);
                // The hash of the random number generator state bytes.
                writer.WriteString(
                    RandomStateSha256Property,
                    manifest.Continuation.RandomStateSha256);
                // The byte count of the random number generator state.
                writer.WriteNumber(
                    RandomStateByteLengthProperty,
                    manifest.Continuation.RandomStateByteLength);
                // The hash of the tokenizer.
                writer.WriteString(
                    TokenizerSha256Property,
                    manifest.Continuation.TokenizerSha256);
                // The hash of the runtime configuration.
                writer.WriteString(
                    RuntimeConfigSha256Property,
                    manifest.Continuation.RuntimeConfigSha256);
                // The hash of the model topology.
                writer.WriteString(
                    TopologySha256Property,
                    manifest.Continuation.Topology.Sha256);
                // The hash of the low-rank adapter settings.
                writer.WriteString(
                    LoraSha256Property,
                    manifest.Continuation.Lora.Sha256);
                // The hash of the sealed lesson dataset manifest.
                writer.WriteString(
                    SealedDatasetManifestSha256Property,
                    manifest.Continuation.SealedDatasetManifestSha256);
                // The cursor of the next lesson in the pinned row order.
                writer.WriteNumber(CursorProperty, manifest.Continuation.Cursor);
                // The target mode of supervised training.
                writer.WriteString(TargetModeProperty, targetModeName);
                // The material framing.
                writer.WriteString(MaterialFramingProperty, framingName);
                // The scheduler policy: a new session starts it from the beginning.
                writer.WriteString(SchedulerPolicyProperty, schedulerPolicyName);
                // The typed continuation closes.
                writer.WriteEndObject();
                // The runtime identity as its own nested object.
                writer.WriteStartObject(RuntimeCompatibilityProperty);
                // The hash of the configuration.
                writer.WriteString(
                    ConfigSha256Property,
                    manifest.RuntimeCompatibility.ConfigSha256);
                // The hash of the topology.
                writer.WriteString(
                    TopologySha256Property,
                    manifest.RuntimeCompatibility.TopologySha256);
                // The hash of the tokenizer.
                writer.WriteString(
                    TokenizerSha256Property,
                    manifest.RuntimeCompatibility.TokenizerSha256);
                // The hash of the trainer.
                writer.WriteString(
                    TrainerSha256Property,
                    manifest.RuntimeCompatibility.TrainerSha256);
                // The hash of the schema.
                writer.WriteString(
                    SchemaSha256Property,
                    manifest.RuntimeCompatibility.SchemaSha256);
                // The compatibility key.
                writer.WriteString(
                    CompatibilityKeyProperty,
                    manifest.RuntimeCompatibility.CompatibilityKey);
                // The runtime identity closes.
                writer.WriteEndObject();
                // The manifest creation time in canonical form.
                writer.WriteString(CreatedAtUtcProperty, manifest.CreatedAtUtc);
                // The provenance references of the publication in their order.
                writer.WriteStartArray(ProvenanceRefsProperty);
                // Every reference is written in full and in its own place in the order.
                foreach (var reference in manifest.ProvenanceRefs)
                    writer.WriteStringValue(reference);
                // The reference list closes.
                writer.WriteEndArray();
                // The hash of the manifest itself stands as the last field.
                writer.WriteString(ManifestSha256Property, manifest.ManifestSha256);
                // The manifest object closes.
                writer.WriteEndObject();
            }

            // The canonical bytes of the manifest are ready.
            return OperationResult<byte[]>.Ok(buffer.ToArray());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal document write failure is a rejection, not an exception.
            return OperationResult<byte[]>.Fail(
                "Канонические байты описи точки сохранения не собрались.",
                RequestInvalidCode);
        }
    }

    // Writes one state file binding: the file name, the hash and the byte count.
    private static void WriteStateFileBinding(
        Utf8JsonWriter writer,
        string propertyName,
        RepositoryOwnedSupervisedStateFileBinding binding)
    {
        // The binding of this part opens under its own field name.
        writer.WriteStartObject(propertyName);
        // The file name of this part in the canonical directory.
        writer.WriteString(FileNameProperty, binding.FileName);
        // The hash of the bytes of this part.
        writer.WriteString(Sha256Property, binding.Sha256);
        // The byte count of this part.
        writer.WriteNumber(ByteLengthProperty, binding.ByteLength);
        // The binding closes.
        writer.WriteEndObject();
    }

    // Creates the canonical directory and checks its permissions and its path.
    private static OperationResult<bool> EnsureCheckpointRoot(string checkpointRoot)
    {
        try
        {
            // The checkpoint directory is created for the owner of this process only.
            SecureLocalFileBoundary.CreateOwnerOnlyDirectory(checkpointRoot);
            // The directory permissions must be the permissions of a single owner.
            if (!SecureLocalFileBoundary.HasOwnerOnlyDirectoryMode(checkpointRoot))
            {
                return Fail<bool>(
                    "Каталог листа точки сохранения не получил прав одного владельца.",
                    WriteNotDurableCode);
            }

            // Reparse points in the directory path are forbidden by that same general prohibition.
            if (SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(
                    checkpointRoot))
            {
                return Fail<bool>(
                    "Путь листа точки сохранения проходит через точку перехода.",
                    WriteNotDurableCode);
            }

            // The checkpoint directory is ready for the write.
            return OperationResult<bool>.Ok(true);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of work with the directory is a rejection, not an exception.
            return Fail<bool>(
                "Каталог листа точки сохранения недоступен.",
                UnavailableCode);
        }
    }

    // Measures the hash and the byte count of a file over its bytes from disk, without
    // holding them in memory in full: the full model can be very large.
    private static OperationResult<FileObservation> MeasureFile(string path)
    {
        try
        {
            // The file is opened for reading only and by its own owner only.
            using var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                FileOptions.None,
                FileBufferSize);
            // The open handle must lead to the requested path.
            if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                    stream.SafeFileHandle,
                    Path.GetFullPath(path)))
            {
                return Fail<FileObservation>(
                    "Открытый файл листа точки сохранения сменил путь.",
                    WriteNotDurableCode);
            }

            // The declared file length before the read.
            var declared = stream.Length;
            // An empty file and a file above the weight limit do not become a measure.
            if (declared <= 0
                || declared
                    > RepositoryOwnedModelCheckpointManifestSealer.MaximumWeightBytes)
            {
                return Fail<FileObservation>(
                    "Число байтов файла листа точки сохранения выходит за свой предел.",
                    StateBytesInvalidCode);
            }

            // The hash is computed as the read goes, in chunks.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            // The read buffer of one chunk.
            var buffer = new byte[FileBufferSize];
            // The accumulated count of read bytes.
            var total = 0L;
            // The byte count of the last read chunk.
            int read;
            // The file is read to its end in chunks.
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                // The read chunk goes into the hash.
                hash.AppendData(buffer, 0, read);
                // The accumulated byte count grows by the size of the chunk.
                total += read;
            }

            // The read byte count and the file length must agree twice.
            if (total != declared || stream.Length != declared)
            {
                return Fail<FileObservation>(
                    "Число байтов файла листа точки сохранения изменилось во время чтения.",
                    StateBytesInvalidCode);
            }

            // The measure of the file is ready: the hash and the byte count.
            return OperationResult<FileObservation>.Ok(
                new FileObservation(
                    Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),
                    total));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal read failure is a rejection of the request, not an exception.
            return Fail<FileObservation>(
                "Файл листа точки сохранения недоступен для чтения.",
                UnavailableCode);
        }
    }

    // Reads the bytes of a file in full within the named byte count.
    private static OperationResult<byte[]> ReadBoundedBytes(
        string path,
        long maximumBytes)
    {
        // An empty path and an unfit limit do not become a read.
        if (string.IsNullOrEmpty(path) || maximumBytes <= 0)
        {
            return OperationResult<byte[]>.Fail(
                "Чтение файла листа точки сохранения требует пути и предела числа байтов.",
                StateBytesInvalidCode);
        }

        try
        {
            // The file is opened for reading only and by its own owner only.
            using var stream = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                FileOptions.None,
                FileBufferSize);
            // The open handle must lead to the requested path.
            if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(
                    stream.SafeFileHandle,
                    Path.GetFullPath(path)))
            {
                return OperationResult<byte[]>.Fail(
                    "Открытый файл листа точки сохранения сменил путь.",
                    WriteNotDurableCode);
            }

            // The bytes are read by two passes and must match each other.
            var bytes = SecureLocalFileBoundary.ReadBoundedStableBytes(
                stream,
                maximumBytes);
            // An unstable read or a read beyond the limit does not count as a read.
            return bytes is null
                ? OperationResult<byte[]>.Fail(
                    "Байты файла листа точки сохранения не прочитались устойчиво.",
                    StateBytesInvalidCode)
                : OperationResult<byte[]>.Ok(bytes);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal read failure is a rejection of the request, not an exception.
            return OperationResult<byte[]>.Fail(
                "Файл листа точки сохранения недоступен для чтения.",
                UnavailableCode);
        }
    }

    // Removes the staging file without turning the cleanup into an exception.
    private static void DeleteTemporaryFile(string path)
    {
        try
        {
            // The staging file is deleted if it is still there.
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A failed cleanup of the staging file does not change the outcome.
        }
    }

    // Strict parsing of the manifest: no comments, no trailing commas, with a nesting
    // limit exactly at the depth of its own nested objects.
    private static readonly JsonDocumentOptions ManifestJsonDocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 8,
    };

    // The names of the top-level manifest fields exactly in the order in which the
    // canonical writer writes them. Foreign, missing and reordered fields are caught
    // exactly by this list: there is no preference manifest among them at all.
    private static readonly string[] ManifestTopLevelPropertyOrder =
    {
        SchemaProperty,
        ContextProperty,
        TrainingKindProperty,
        DomainProperty,
        DesignPatternProperty,
        ModelIdProperty,
        VersionProperty,
        StepProperty,
        RepositoryRelativeCheckpointDirectoryProperty,
        RepositoryRelativeWeightsPathProperty,
        RepositoryRelativeManifestPathProperty,
        PublishedWeightsSha256Property,
        PublishedWeightsByteLengthProperty,
        CandidateAdapterSha256Property,
        CandidateAdapterByteLengthProperty,
        SupervisedTransactionProperty,
        ParentCheckpointProperty,
        ParentManifestSha256Property,
        SupervisedDatasetManifestProperty,
        SupervisedStateFilesProperty,
        SupervisedContinuationProperty,
        RuntimeCompatibilityProperty,
        CreatedAtUtcProperty,
        ProvenanceRefsProperty,
        ManifestSha256Property,
    };

    // The names of the transaction fields inside its nested object, in their order.
    private static readonly string[] TransactionPropertyOrder =
    {
        TransactionIdProperty,
        RepositoryRelativeLeafPathProperty,
    };

    // The names of the parent lineage fields inside its object, in their order.
    private static readonly string[] ParentCheckpointPropertyOrder =
    {
        ParentManifestPathProperty,
        ParentStepProperty,
        StepSha256Property,
        ParentByteLengthProperty,
    };

    // The names of the fields of the mandatory lesson dataset manifest, in their order.
    private static readonly string[] DatasetManifestPropertyOrder =
    {
        RepositoryRelativeManifestPathProperty,
        ManifestSha256Property,
    };

    // The names of the three state parts inside their common object, in their order.
    private static readonly string[] StateFilesPropertyOrder =
    {
        ContinuationDescriptorProperty,
        OptimizerStateProperty,
        RandomStateProperty,
    };

    // The names of the fields of one state file binding, in their order.
    private static readonly string[] StateBindingPropertyOrder =
    {
        FileNameProperty,
        Sha256Property,
        ByteLengthProperty,
    };

    // The names of the typed continuation fields, in their order.
    private static readonly string[] ContinuationPropertyOrder =
    {
        SchemaVersionProperty,
        ParentCheckpointStepProperty,
        CheckpointStepProperty,
        OptimizerStepProperty,
        OptimizerStateSha256Property,
        OptimizerStateByteLengthProperty,
        RandomStateSha256Property,
        RandomStateByteLengthProperty,
        TokenizerSha256Property,
        RuntimeConfigSha256Property,
        TopologySha256Property,
        LoraSha256Property,
        SealedDatasetManifestSha256Property,
        CursorProperty,
        TargetModeProperty,
        MaterialFramingProperty,
        SchedulerPolicyProperty,
    };

    // The names of the runtime identity fields, in their order.
    private static readonly string[] RuntimeCompatibilityPropertyOrder =
    {
        ConfigSha256Property,
        TopologySha256Property,
        TokenizerSha256Property,
        TrainerSha256Property,
        SchemaSha256Property,
        CompatibilityKeyProperty,
    };

    // Parses the version 3 manifest document strictly: the field names and their order
    // must match the canonical writer at every level of nesting.
    private static OperationResult<RepositoryOwnedSupervisedModelCheckpointDocument>
        ParseSupervisedManifestDocument(byte[] manifestBytes)
    {
        try
        {
            // The document is parsed strictly and in full.
            using var document = JsonDocument.Parse(
                manifestBytes,
                ManifestJsonDocumentOptions);
            // The manifest must be a top-level object.
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Документ описи точки сохранения не является объектом.",
                    ManifestDocumentInvalidCode);
            }

            // The top-level fields in their declared order.
            var top = ReadExactOrderedFields(
                document.RootElement,
                ManifestTopLevelPropertyOrder);
            if (top is null)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опись точки сохранения содержит постороннее, пропущенное или переставленное поле верхнего уровня.",
                    ManifestFieldOrderInvalidCode);
            }

            // The schema name must be exactly the version 3 schema.
            var schema = ReadText(top[0]);
            if (!StringComparer.Ordinal.Equals(schema, CurrentSchema))
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опись точки сохранения называет не тот договор, который читает этот владелец.",
                    ManifestSchemaNotSupervisedCode);
            }

            // The training kind must be exactly supervised-only training.
            if (!StringComparer.Ordinal.Equals(
                    ReadText(top[2]),
                    SupervisedOnlyTrainingKindName))
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опись точки сохранения называет не тот вид обучения, который читает этот владелец.",
                    ManifestSchemaNotSupervisedCode);
            }

            // The nested objects are parsed by that same strict order rule.
            var transaction = ReadExactOrderedFields(top[15], TransactionPropertyOrder);
            var parent = ReadExactOrderedFields(top[16], ParentCheckpointPropertyOrder);
            var dataset = ReadExactOrderedFields(top[18], DatasetManifestPropertyOrder);
            var stateFiles = ReadExactOrderedFields(top[19], StateFilesPropertyOrder);
            var continuation = ReadExactOrderedFields(top[20], ContinuationPropertyOrder);
            var compatibility = ReadExactOrderedFields(
                top[21],
                RuntimeCompatibilityPropertyOrder);
            // Any unfit nested object is a named rejection of the field order.
            if (transaction is null
                || parent is null
                || dataset is null
                || stateFiles is null
                || continuation is null
                || compatibility is null)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опись точки сохранения содержит постороннее, пропущенное или переставленное поле вложенного объекта.",
                    ManifestFieldOrderInvalidCode);
            }

            // The three state file bindings are parsed by one rule.
            var continuationBinding = ReadStateBinding(
                stateFiles[0],
                RepositoryOwnedSupervisedStatePart.ContinuationDescriptor);
            var optimizerBinding = ReadStateBinding(
                stateFiles[1],
                RepositoryOwnedSupervisedStatePart.OptimizerState);
            var randomBinding = ReadStateBinding(
                stateFiles[2],
                RepositoryOwnedSupervisedStatePart.RandomState);
            // An unfit binding of any part is a named rejection of the field order.
            if (continuationBinding is null
                || optimizerBinding is null
                || randomBinding is null)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Связка файла состояния в описи точки сохранения непригодна.",
                    ManifestFieldOrderInvalidCode);
            }

            // The names of the target mode, the material framing and the scheduler policy must
            // be recognized: an unrecognized name is not accepted by the read.
            var targetMode = FromTargetModeName(ReadText(continuation[14]));
            var framing = FromMaterialFramingName(ReadText(continuation[15]));
            var schedulerPolicy = FromSchedulerPolicyName(ReadText(continuation[16]));
            if (targetMode is null || framing is null || schedulerPolicy is null)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опись точки сохранения называет нераспознанные режим целей, рамку подачи или политику планировщика.",
                    SchedulerPolicyInvalidCode);
            }

            // The provenance references must be a list of strings within their own limit.
            var provenance = ReadProvenanceRefs(top[23]);
            if (provenance is null)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Ссылки на происхождение в описи точки сохранения непригодны.",
                    ManifestDocumentInvalidCode);
            }

            // The numbers and the hashes are collected into one verifiable set.
            var step = ReadInt32(top[7]);
            var publishedWeightsSha = ReadText(top[11]);
            var publishedWeightsLength = ReadInt64(top[12]);
            var candidateAdapterSha = ReadText(top[13]);
            var candidateAdapterLength = ReadInt64(top[14]);
            var parentStep = ReadInt32(parent[1]);
            var manifestSha = ReadText(top[24]);
            // An unfit number, an empty string or a non-canonical hash is a named rejection
            // of the document.
            if (step is null
                || publishedWeightsLength is null
                || candidateAdapterLength is null
                || parentStep is null
                || step < 1
                || parentStep < 0
                || publishedWeightsLength <= 0
                || candidateAdapterLength <= 0
                || !IsCanonicalSha256Hex(publishedWeightsSha)
                || !IsCanonicalSha256Hex(candidateAdapterSha)
                || !IsCanonicalSha256Hex(manifestSha)
                || !IsCanonicalSha256Hex(ReadText(parent[2]))
                || !IsCanonicalSha256Hex(ReadText(top[17]))
                || !IsCanonicalSha256Hex(ReadText(dataset[1])))
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опись точки сохранения содержит непригодное число или неканонический отпечаток.",
                    ManifestDocumentInvalidCode);
            }

            // The typed continuation in the extent that the manifest itself carries.
            var continuationSummary = ReadContinuationSummary(
                continuation,
                targetMode.Value,
                framing.Value,
                schedulerPolicy.Value);
            if (continuationSummary is null)
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Типизированное продолжение в описи точки сохранения непригодно.",
                    ManifestDocumentInvalidCode);
            }

            // The runtime identity of this checkpoint.
            var runtimeCompatibility = new RepositoryOwnedModelRuntimeCompatibility(
                ReadText(compatibility[0]) ?? string.Empty,
                ReadText(compatibility[1]) ?? string.Empty,
                ReadText(compatibility[2]) ?? string.Empty,
                ReadText(compatibility[3]) ?? string.Empty,
                ReadText(compatibility[4]) ?? string.Empty,
                ReadText(compatibility[5]) ?? string.Empty);
            // An incomplete runtime identity is not accepted by the read.
            if (!IsWellFormedRuntimeCompatibility(runtimeCompatibility))
            {
                return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                    "Опознание среды выполнения в описи точки сохранения непригодно.",
                    ManifestDocumentInvalidCode);
            }

            // The parsed and verified manifest is ready.
            return OperationResult<RepositoryOwnedSupervisedModelCheckpointDocument>.Ok(
                new RepositoryOwnedSupervisedModelCheckpointDocument(
                    schema!,
                    ReadText(top[1]) ?? string.Empty,
                    SupervisedOnlyTrainingKindName,
                    ReadText(top[3]) ?? string.Empty,
                    ReadText(top[4]) ?? string.Empty,
                    ReadText(top[5]) ?? string.Empty,
                    ReadText(top[6]) ?? string.Empty,
                    step.Value,
                    ReadText(top[8]) ?? string.Empty,
                    ReadText(top[9]) ?? string.Empty,
                    ReadText(top[10]) ?? string.Empty,
                    publishedWeightsSha!,
                    publishedWeightsLength.Value,
                    candidateAdapterSha!,
                    candidateAdapterLength.Value,
                    ReadText(transaction[0]) ?? string.Empty,
                    ReadText(transaction[1]) ?? string.Empty,
                    new RepositoryOwnedModelCheckpointParentIdentity(
                        ReadText(parent[0]) ?? string.Empty,
                        parentStep.Value,
                        ReadText(parent[2])!,
                        ReadInt64(parent[3]) ?? 0L),
                    ReadText(top[17])!,
                    ReadText(dataset[0]) ?? string.Empty,
                    ReadText(dataset[1])!,
                    new RepositoryOwnedSupervisedStateFileSet(
                        RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
                        continuationBinding,
                        optimizerBinding,
                        randomBinding),
                    continuationSummary,
                    runtimeCompatibility,
                    ReadText(top[22]) ?? string.Empty,
                    provenance,
                    manifestSha!));
        }
        catch (JsonException)
        {
            // An unfit document is a named rejection, not an exception.
            return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                "Документ описи точки сохранения не разбирается как JSON.",
                ManifestDocumentInvalidCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal parse failure is a rejection, not an exception.
            return Fail<RepositoryOwnedSupervisedModelCheckpointDocument>(
                "Опись точки сохранения недоступна для разбора.",
                UnavailableCode);
        }
    }

    // Returns the field values of an object exactly in the declared order of names, or
    // an empty value if a name, the order or the field count did not match.
    private static JsonElement[]? ReadExactOrderedFields(
        JsonElement element,
        string[] expectedOrder)
    {
        // What is not an object cannot be the declared set of fields.
        if (element.ValueKind != JsonValueKind.Object)
            return null;

        // The field values are collected in the order of their appearance in the document.
        var values = new JsonElement[expectedOrder.Length];
        // How many fields have already been read from the document.
        var index = 0;
        // The fields are walked exactly in the order of the document.
        foreach (var property in element.EnumerateObject())
        {
            // An extra field beyond the declared set is a rejection.
            if (index >= expectedOrder.Length)
                return null;

            // The field name must stand exactly in its own place in the order.
            if (!StringComparer.Ordinal.Equals(property.Name, expectedOrder[index]))
                return null;

            // The field value is remembered in its own place.
            values[index] = property.Value;
            // The next expected place in the order.
            index++;
        }

        // A missing field of the declared set is a rejection as well.
        return index == expectedOrder.Length ? values : null;
    }

    // Reads one state file binding: the file name, the hash and the byte count.
    private static RepositoryOwnedSupervisedStateFileBinding? ReadStateBinding(
        JsonElement element,
        RepositoryOwnedSupervisedStatePart part)
    {
        // The binding fields must stand in their own declared order.
        var fields = ReadExactOrderedFields(element, StateBindingPropertyOrder);
        if (fields is null)
            return null;

        // The file name, the hash and the byte count of this part.
        var fileName = ReadText(fields[0]);
        var sha256 = ReadText(fields[1]);
        var byteLength = ReadInt64(fields[2]);
        // An unfit name, a non-canonical hash or an unfit length is a rejection.
        if (string.IsNullOrWhiteSpace(fileName)
            || !IsCanonicalSha256Hex(sha256)
            || byteLength is null
            || byteLength <= 0)
        {
            return null;
        }

        // The binding of this part is ready.
        return new RepositoryOwnedSupervisedStateFileBinding(
            part,
            fileName!,
            sha256!,
            byteLength.Value);
    }

    // Reads the typed continuation in the extent that the manifest itself carries.
    private static RepositoryOwnedSupervisedContinuationSummary?
        ReadContinuationSummary(
            JsonElement[] fields,
            SupervisedTargetMode targetMode,
            RepositoryOwnedSupervisedMaterialFraming materialFraming,
            RepositoryOwnedSupervisedSchedulerPolicy schedulerPolicy)
    {
        // The numbers of the continuation: the steps of two different scales, the lengths and the cursor.
        var parentCheckpointStep = ReadInt32(fields[1]);
        var checkpointStep = ReadInt32(fields[2]);
        var optimizerStep = ReadInt32(fields[3]);
        var optimizerStateByteLength = ReadInt64(fields[5]);
        var randomStateByteLength = ReadInt64(fields[7]);
        var cursor = ReadInt32(fields[13]);
        // An unfit number of any of these quantities is a rejection of the continuation.
        if (parentCheckpointStep is null
            || checkpointStep is null
            || optimizerStep is null
            || optimizerStateByteLength is null
            || randomStateByteLength is null
            || cursor is null
            || parentCheckpointStep < 0
            || checkpointStep < 1
            || optimizerStep < 0
            || optimizerStateByteLength <= 0
            || randomStateByteLength <= 0
            || cursor < 0)
        {
            return null;
        }

        // The schema version name of the continuation description must be its own name.
        if (!StringComparer.Ordinal.Equals(
                ReadText(fields[0]),
                RepositoryOwnedSupervisedContinuationState.SchemaVersionName))
        {
            return null;
        }

        // The five hashes of the continuation must be canonical.
        if (!IsCanonicalSha256Hex(ReadText(fields[4]))
            || !IsCanonicalSha256Hex(ReadText(fields[6]))
            || !IsCanonicalSha256Hex(ReadText(fields[8]))
            || !IsCanonicalSha256Hex(ReadText(fields[9]))
            || !IsCanonicalSha256Hex(ReadText(fields[10]))
            || !IsCanonicalSha256Hex(ReadText(fields[11]))
            || !IsCanonicalSha256Hex(ReadText(fields[12])))
        {
            return null;
        }

        // The typed continuation of this manifest is ready.
        return new RepositoryOwnedSupervisedContinuationSummary(
            ReadText(fields[0])!,
            parentCheckpointStep.Value,
            checkpointStep.Value,
            optimizerStep.Value,
            ReadText(fields[4])!,
            optimizerStateByteLength.Value,
            ReadText(fields[6])!,
            randomStateByteLength.Value,
            ReadText(fields[8])!,
            ReadText(fields[9])!,
            ReadText(fields[10])!,
            ReadText(fields[11])!,
            ReadText(fields[12])!,
            cursor.Value,
            targetMode,
            materialFraming,
            schedulerPolicy);
    }

    // Reads the provenance references as a list of strings within their limits.
    private static IReadOnlyList<string>? ReadProvenanceRefs(JsonElement element)
    {
        // What is not a list cannot be the provenance references.
        if (element.ValueKind != JsonValueKind.Array)
            return null;

        // The read references in their order.
        var references = new List<string>();
        // Every reference is checked by the same limits as during the write.
        foreach (var item in element.EnumerateArray())
        {
            // A reference must be a non-empty string within its own length limit.
            if (item.ValueKind != JsonValueKind.String)
                return null;

            // The text of one reference.
            var reference = item.GetString();
            // An empty reference, one framed by spaces or an overly long one is a rejection.
            if (string.IsNullOrWhiteSpace(reference)
                || reference!.Length > MaximumProvenanceRefLength
                || !StringComparer.Ordinal.Equals(reference, reference.Trim()))
            {
                return null;
            }

            // The reference is accepted into its own place in the order.
            references.Add(reference);
            // The reference count must stay within its own limit.
            if (references.Count > MaximumProvenanceRefCount)
                return null;
        }

        // The list of provenance references is ready.
        return Array.AsReadOnly(references.ToArray());
    }

    // Checks the hash of the manifest itself by that very rule by which the writer
    // computed it: the hash stands as the last field and is computed over that same
    // manifest in which its value is empty. That is why the check substitutes an empty
    // value into the read bytes and computes the hash over them; there is no recursion
    // and no second field order appears here.
    private static OperationResult<bool> VerifyManifestSelfHash(
        byte[] manifestBytes,
        string declaredManifestSha256)
    {
        // The tail of the manifest with its hash exactly in the form in which the writer writes it.
        var signedTail = ",\"" + ManifestSha256Property + "\":\""
            + declaredManifestSha256 + "\"}";
        // The same tail with an empty hash value: the writer computed over it.
        var unsignedTail = ",\"" + ManifestSha256Property + "\":\"\"}";
        // The bytes of both tails without a byte order mark.
        var signedTailBytes = System.Text.Encoding.UTF8.GetBytes(signedTail);
        var unsignedTailBytes = System.Text.Encoding.UTF8.GetBytes(unsignedTail);
        // The manifest must end with exactly the signed tail.
        if (manifestBytes.Length <= signedTailBytes.Length
            || !manifestBytes
                .AsSpan(manifestBytes.Length - signedTailBytes.Length)
                .SequenceEqual(signedTailBytes))
        {
            return Fail<bool>(
                "Опись точки сохранения не заканчивается своим полем отпечатка в каноническом виде.",
                ManifestSelfHashMismatchCode);
        }

        // The manifest bytes with an empty hash value are assembled once.
        var unsignedBytes = new byte[
            manifestBytes.Length - signedTailBytes.Length + unsignedTailBytes.Length];
        // All the content of the manifest up to its hash field is copied as it is.
        manifestBytes
            .AsSpan(0, manifestBytes.Length - signedTailBytes.Length)
            .CopyTo(unsignedBytes);
        // The empty tail of the hash field is appended into its own place.
        unsignedTailBytes.CopyTo(
            unsignedBytes.AsSpan(manifestBytes.Length - signedTailBytes.Length));
        // A mismatched manifest hash is a named rejection of this checkpoint.
        if (!StringComparer.Ordinal.Equals(
                Sha256Hex(unsignedBytes),
                declaredManifestSha256))
        {
            return Fail<bool>(
                "Отпечаток описи точки сохранения не сошёлся с её собственными байтами.",
                ManifestSelfHashMismatchCode);
        }

        // The manifest hash agreed with its bytes.
        return OperationResult<bool>.Ok(true);
    }

    // Reads the three state files from the canonical checkpoint directory and checks
    // their real bytes against the declared bindings twice: against the bindings of the
    // top-level manifest and against the fields of the typed continuation.
    private static OperationResult<RepositoryOwnedSupervisedStateFileSet>
        VerifyPublishedStateFiles(
            RepositoryOwnedModelCheckpointAddress address,
            RepositoryOwnedSupervisedModelCheckpointDocument document)
    {
        // The addresses of the three published state files of this step.
        var stateAddress = RepositoryOwnedSupervisedStateFiles
            .CreatePublishedStateAddress(
                address.RepositoryRoot,
                address.DomainSlug,
                address.DesignPatternSlug,
                address.ModelIdSlug,
                address.ModelVersion,
                address.Step);
        if (!stateAddress.IsSuccess || stateAddress.Value is null)
            return stateAddress.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The bytes of the continuation description are read within the limit of its own owner.
        var continuationBytes = ReadBoundedBytes(
            stateAddress.Value.ContinuationDescriptorPath,
            RepositoryOwnedSupervisedContinuationState.MaximumDescriptorUtf8Bytes);
        if (!continuationBytes.IsSuccess || continuationBytes.Value is null)
            return continuationBytes.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The bytes of the optimizer state are read within its own limit.
        var optimizerBytes = ReadBoundedBytes(
            stateAddress.Value.OptimizerStatePath,
            RepositoryOwnedSupervisedContinuationState.MaximumOptimizerStateBytes);
        if (!optimizerBytes.IsSuccess || optimizerBytes.Value is null)
            return optimizerBytes.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The bytes of the random number generator state are read within its limit.
        var randomBytes = ReadBoundedBytes(
            stateAddress.Value.RandomStatePath,
            RepositoryOwnedSupervisedContinuationState.MaximumRandomStateBytes);
        if (!randomBytes.IsSuccess || randomBytes.Value is null)
            return randomBytes.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // The bindings of the three parts are computed by their own owner over the real bytes.
        var verified = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
            continuationBytes.Value,
            optimizerBytes.Value,
            randomBytes.Value);
        if (!verified.IsSuccess || verified.Value is null)
            return verified.MapError<RepositoryOwnedSupervisedStateFileSet>();

        // Each of the three bindings must agree with the one declared in the manifest.
        if (!BindingsMatch(
                verified.Value.ContinuationDescriptor,
                document.StateFiles.ContinuationDescriptor)
            || !BindingsMatch(
                verified.Value.OptimizerState,
                document.StateFiles.OptimizerState)
            || !BindingsMatch(
                verified.Value.RandomState,
                document.StateFiles.RandomState))
        {
            return Fail<RepositoryOwnedSupervisedStateFileSet>(
                "Настоящие байты файла состояния не сошлись со связкой, объявленной в описи точки сохранения.",
                ManifestStateBindingMismatchCode);
        }

        // The optimizer state must agree with the fields of the continuation as well.
        if (!StringComparer.Ordinal.Equals(
                verified.Value.OptimizerState.Sha256,
                document.Continuation.OptimizerStateSha256)
            || verified.Value.OptimizerState.ByteLength
                != document.Continuation.OptimizerStateByteLength
            || !StringComparer.Ordinal.Equals(
                verified.Value.RandomState.Sha256,
                document.Continuation.RandomStateSha256)
            || verified.Value.RandomState.ByteLength
                != document.Continuation.RandomStateByteLength)
        {
            return Fail<RepositoryOwnedSupervisedStateFileSet>(
                "Настоящие байты состояния не сошлись с полями типизированного продолжения описи.",
                ManifestStateBindingMismatchCode);
        }

        // The verified set of the three bindings is ready.
        return OperationResult<RepositoryOwnedSupervisedStateFileSet>.Ok(verified.Value);
    }

    // Checks two bindings of one state part by file name, hash and length.
    private static bool BindingsMatch(
        RepositoryOwnedSupervisedStateFileBinding actual,
        RepositoryOwnedSupervisedStateFileBinding declared)
        // The part, the file name, the hash and the byte count must all match at once.
        => actual.Part == declared.Part
           && StringComparer.Ordinal.Equals(actual.FileName, declared.FileName)
           && StringComparer.Ordinal.Equals(actual.Sha256, declared.Sha256)
           && actual.ByteLength == declared.ByteLength;

    // The text of a manifest field, or an empty value if the field is not a string.
    private static string? ReadText(JsonElement element)
        // A non-string field does not become text.
        => element.ValueKind == JsonValueKind.String ? element.GetString() : null;

    // The integer of a manifest field, or an empty value if the field is not an integer.
    private static int? ReadInt32(JsonElement element)
        // A non-numeric or non-integer field does not become a number.
        => element.ValueKind == JsonValueKind.Number
           && element.TryGetInt32(out var value)
            ? value
            : null;

    // The long integer of a manifest field, or an empty value if the field is not an integer.
    private static long? ReadInt64(JsonElement element)
        // A non-numeric or non-integer field does not become a long integer.
        => element.ValueKind == JsonValueKind.Number
           && element.TryGetInt64(out var value)
            ? value
            : null;

    // The target mode by its name from the manifest; the names are the same as during the write.
    private static SupervisedTargetMode? FromTargetModeName(string? name)
        // An unrecognized name does not become a target mode.
        => StringComparer.Ordinal.Equals(
            name,
            RepositoryOwnedSupervisedContinuationState.AllTargetsModeName)
            ? SupervisedTargetMode.AllTargets
            : StringComparer.Ordinal.Equals(
                name,
                RepositoryOwnedSupervisedContinuationState.ResponseTargetsModeName)
                ? SupervisedTargetMode.ResponseTargets
                : null;

    // The material framing by its name from the manifest.
    private static RepositoryOwnedSupervisedMaterialFraming?
        FromMaterialFramingName(string? name)
        // An unrecognized name does not become a material framing.
        => StringComparer.Ordinal.Equals(
            name,
            RepositoryOwnedSupervisedContinuationState
                .PromptLineFeedResponseFramingName)
            ? RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse
            : null;

    // The scheduler policy by its name from the manifest.
    private static RepositoryOwnedSupervisedSchedulerPolicy?
        FromSchedulerPolicyName(string? name)
        // An unrecognized name does not become a scheduler policy.
        => StringComparer.Ordinal.Equals(
            name,
            RepositoryOwnedSupervisedContinuationState.NewSessionSchedulerPolicyName)
            ? RepositoryOwnedSupervisedSchedulerPolicy.NewSession
            : null;

    // The name of the target mode is taken from the owner of the continuation description.
    private static string? ToTargetModeName(SupervisedTargetMode targetMode)
        // An unrecognized target mode does not get a name.
        => targetMode switch
        {
            SupervisedTargetMode.AllTargets =>
                RepositoryOwnedSupervisedContinuationState.AllTargetsModeName,
            SupervisedTargetMode.ResponseTargets =>
                RepositoryOwnedSupervisedContinuationState.ResponseTargetsModeName,
            _ => null,
        };

    // The name of the material framing is taken from that same owner.
    private static string? ToMaterialFramingName(
        RepositoryOwnedSupervisedMaterialFraming framing)
        // An unrecognized material framing does not get a name.
        => framing switch
        {
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse =>
                RepositoryOwnedSupervisedContinuationState
                    .PromptLineFeedResponseFramingName,
            _ => null,
        };

    // The name of the scheduler policy is taken from that same owner.
    private static string? ToSchedulerPolicyName(
        RepositoryOwnedSupervisedSchedulerPolicy schedulerPolicy)
        // An unrecognized scheduler policy does not get a name.
        => schedulerPolicy switch
        {
            RepositoryOwnedSupervisedSchedulerPolicy.NewSession =>
                RepositoryOwnedSupervisedContinuationState
                    .NewSessionSchedulerPolicyName,
            _ => null,
        };

    // Checks the completeness of the runtime identity.
    private static bool IsWellFormedRuntimeCompatibility(
        RepositoryOwnedModelRuntimeCompatibility? runtimeCompatibility)
        // Every hash must be canonical, and the key must be non-empty.
        => runtimeCompatibility is not null
           && IsCanonicalSha256Hex(runtimeCompatibility.ConfigSha256)
           && IsCanonicalSha256Hex(runtimeCompatibility.TopologySha256)
           && IsCanonicalSha256Hex(runtimeCompatibility.TokenizerSha256)
           && IsCanonicalSha256Hex(runtimeCompatibility.TrainerSha256)
           && IsCanonicalSha256Hex(runtimeCompatibility.SchemaSha256)
           && !string.IsNullOrWhiteSpace(runtimeCompatibility.CompatibilityKey);

    // Checks that the hash is written in lowercase hexadecimal digits.
    private static bool IsCanonicalSha256Hex(string? value)
    {
        // The hash must be exactly its own length.
        if (value is null || value.Length != HashHexLength)
            return false;

        // Every digit must be a lowercase hexadecimal one.
        foreach (var character in value)
        {
            // Uppercase letters and foreign characters do not count as a hash.
            if (character is not (>= '0' and <= '9') and not (>= 'a' and <= 'f'))
                return false;
        }

        // The hash is canonical.
        return true;
    }

    // The hash of a byte set in lowercase hexadecimal digits.
    private static string Sha256Hex(ReadOnlySpan<byte> bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // A rejection with a named message and a named code.
    private static OperationResult<T> Fail<T>(string message, string code)
        => OperationResult<T>.Fail(message, code);

    // The bytes of the three accepted state parts, read from the transaction leaf.
    private sealed record AcceptedStateBytes(
        byte[] ContinuationDescriptor,
        byte[] OptimizerState,
        byte[] RandomState);

    // The measure of one file: the hash of its bytes and their count.
    private sealed record FileObservation(string Sha256, long ByteLength);
}
