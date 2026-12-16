// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using AgentInfrastructure;
using TransformerModel;

/// <summary>
/// The ordinal steps of resuming supervised training. The order is fixed
/// by numbers, because the order itself is the subject of the contract: first the bytes
/// are checked without changing state, only then is the live optimizer
/// state replaced, and only after that is the random number generator
/// restored. The first training step is not in this list: it
/// belongs to the trainer, not to the continuation descriptor.
/// </summary>
public enum SupervisedContinuationResumeStep
{
    /// <summary>The presented bytes and the identity were checked without mutation.</summary>
    VerifyPresentedStateBytes = 1,

    /// <summary>The adapters are finally attached and loaded.</summary>
    VerifyFinalAdapterAttachment = 2,

    /// <summary>The stable named bindings are built and checked.</summary>
    BuildAndVerifyOptimizerBindings = 3,

    /// <summary>The optimizer state was imported atomically.</summary>
    ImportOptimizerState = 4,

    /// <summary>The random number generator state was restored.</summary>
    RestoreRandomState = 5,

    /// <summary>New epoch: a fresh optimizer was checked, no import was performed.</summary>
    VerifyFreshOptimizer = 6,
}

/// <summary>
/// Observable receipt of the resumption: exactly what was done and in what
/// order. The receipt exists so that the order from the card can be
/// checked from outside and is not merely promised by a comment.
/// </summary>
public sealed class SupervisedContinuationResumeReceipt
{
    // The receipt is assembled only by the session's own resumption.
    internal SupervisedContinuationResumeReceipt(
        IReadOnlyList<SupervisedContinuationResumeStep> completedSteps,
        int verifiedStatePartCount,
        IReadOnlyList<string> verifiedOptimizerBindingKeys,
        int optimizerStepBeforeImport,
        int optimizerStepAfterImport,
        int importedOptimizerEntryCount,
        int restoredRandomStateEntryCount,
        RepositoryOwnedSupervisedContinuationMode initializationMode =
            RepositoryOwnedSupervisedContinuationMode.ResumeSft)
    {
        // The completed steps in the order in which they actually went.
        CompletedSteps = completedSteps;
        // How many state parts were compared by the presented bytes.
        VerifiedStatePartCount = verifiedStatePartCount;
        // The binding names that were checked before the import.
        VerifiedOptimizerBindingKeys = verifiedOptimizerBindingKeys;
        // The optimizer step before the import: it shows that the session assembly did not import anything.
        OptimizerStepBeforeImport = optimizerStepBeforeImport;
        // The optimizer step after the import: this is the transferred value.
        OptimizerStepAfterImport = optimizerStepAfterImport;
        // How many moment entries the live optimizer accepted.
        ImportedOptimizerEntryCount = importedOptimizerEntryCount;
        // How many random number generator entries were restored.
        RestoredRandomStateEntryCount = restoredRandomStateEntryCount;
        InitializationMode = initializationMode;
    }

    /// <summary>The completed steps in the actual order.</summary>
    public IReadOnlyList<SupervisedContinuationResumeStep> CompletedSteps { get; }

    /// <summary>The number of compared state parts.</summary>
    public int VerifiedStatePartCount { get; }

    /// <summary>The optimizer binding names checked before the import.</summary>
    public IReadOnlyList<string> VerifiedOptimizerBindingKeys { get; }

    /// <summary>The optimizer step before the state import.</summary>
    public int OptimizerStepBeforeImport { get; }

    /// <summary>The optimizer step after the state import.</summary>
    public int OptimizerStepAfterImport { get; }

    /// <summary>The number of accepted moment entries.</summary>
    public int ImportedOptimizerEntryCount { get; }

    /// <summary>The number of restored random number generator entries.</summary>
    public int RestoredRandomStateEntryCount { get; }

    public RepositoryOwnedSupervisedContinuationMode InitializationMode { get; }

    /// <summary>
    /// How many training updates the resumption itself performed. There are zero:
    /// the resumption prepares the session but does not train. The first training call is made
    /// by the trainer, already after this receipt.
    /// </summary>
    public int PerformedSupervisedUpdateCount => 0;
}

/// <summary>
/// Versioned typed descriptor of the continuation of supervised training:
/// a separate kind of incremental training session initialisation, next to the former two
/// kinds: continuation from a repository checkpoint and a cold start from
/// a retained base checkpoint. An explicit new epoch holds the grant
/// of a fresh start without saved optimizer and generator states.
/// </summary>
/// <remarks>
/// This descriptor grants nothing and writes nothing to disk. It binds
/// the already accepted typed continuation record to the very bytes to
/// which it refers by fingerprint and length, and to the typed snapshot of
/// the random number generator that will be restored after the import.
/// The optimizer algorithm and its portable format are not rewritten here: the bytes
/// are made by the existing portable state export and accepted by
/// the existing atomic import.
/// </remarks>
public sealed class SupervisedContinuationSessionDescriptor
{
    /// <summary>An explicit new start; it has no saved SFT states.</summary>
    public SupervisedNewEpochStart? NewEpoch { get; }

    private SupervisedContinuationSessionDescriptor(
        SupervisedNewEpochStart newEpoch,
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest)
    {
        SchemaVersion = SchemaVersionName;
        NewEpoch = newEpoch;
        StartRequest = startRequest;
    }

    public static OperationResult<SupervisedContinuationSessionDescriptor> CreateNewEpoch(
        RepositoryOwnedSupervisedTrainingGrant? grant,
        int parentCheckpointStep,
        RepositoryOwnedSupervisedOptimizerSettings? settings,
        RepositoryOwnedIncrementalTrainingSessionStartRequest? startRequest)
    {
        if (grant is null || settings is null || startRequest is null
            || startRequest.ColdStartPolicy is null)
        {
            return Invalid(
                "Новая эпоха требует разрешение, настройки оптимизатора и полную заявку.",
                DescriptorInvalidCode);
        }

        if (grant.ContinuationMode != RepositoryOwnedSupervisedContinuationMode.NewSftEpoch
            || grant.ExpectedCursor != 0 || parentCheckpointStep < 1
            || parentCheckpointStep == int.MaxValue
            || startRequest.ColdStartPolicy.IsAuthorized
            || startRequest.CurrentDpoDatasetManifest is not null
            || startRequest.DomainSlug != grant.Domain
            || startRequest.SupervisedTargetMode != grant.TargetMode)
            return Invalid("Новая эпоха требует явное разрешение и сохранённого родителя.", StartRequestMismatchCode);
        return OperationResult<SupervisedContinuationSessionDescriptor>.Ok(new(
            new SupervisedNewEpochStart(grant, parentCheckpointStep, settings), startRequest));
    }
    /// <summary>The own version name of this kind of session initialisation.</summary>
    public const string SchemaVersionName =
        "xiigen.supervised-continuation-session-descriptor.v1";

    /// <summary>
    /// There is no supervised continuation configuration: the path is unavailable, the model is not
    /// opened and training does not start.
    /// </summary>
    public const string NotConfiguredCode = "SFT_CONTINUATION_NOT_CONFIGURED";

    /// <summary>The composition of the initialisation descriptor is unusable.</summary>
    public const string DescriptorInvalidCode =
        "SFT_CONTINUATION_SESSION_DESCRIPTOR_INVALID";

    /// <summary>The start request and the continuation descriptor speak of different things.</summary>
    public const string StartRequestMismatchCode =
        "SFT_CONTINUATION_START_REQUEST_MISMATCH";

    /// <summary>The random number generator snapshot does not have the right identity.</summary>
    public const string RandomStateIdentityMismatchCode =
        "SFT_CONTINUATION_RANDOM_STATE_IDENTITY_MISMATCH";

    /// <summary>The adapters are not yet finally attached.</summary>
    public const string BindingsNotAttachedCode =
        "SFT_CONTINUATION_BINDINGS_NOT_ATTACHED";

    /// <summary>The optimizer binding names did not match the descriptor.</summary>
    public const string BindingKeysMismatchCode =
        "SFT_CONTINUATION_BINDING_KEYS_MISMATCH";

    /// <summary>The live optimizer settings did not match the descriptor.</summary>
    public const string OptimizerSettingsMismatchCode =
        "SFT_CONTINUATION_OPTIMIZER_SETTINGS_MISMATCH";

    /// <summary>The random number generator state was not restored.</summary>
    public const string RandomStateRestoreFailedCode =
        "SFT_CONTINUATION_RANDOM_STATE_RESTORE_FAILED";

    // The descriptor is assembled only by the verified assembly below.
    private SupervisedContinuationSessionDescriptor(
        RepositoryOwnedSupervisedContinuationDescriptor continuation,
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest,
        ReadOnlyMemory<byte> optimizerStateBytes,
        ReadOnlyMemory<byte> randomStateBytes,
        LlmModelRandomStateSnapshot randomState)
    {
        // Version name of this kind of session initialisation.
        SchemaVersion = SchemaVersionName;
        // The already accepted typed record of "what to continue the lesson with".
        Continuation = continuation;
        // The start request for exactly this kind of work.
        StartRequest = startRequest;
        // The optimizer state bytes to which the record refers.
        OptimizerStateBytes = optimizerStateBytes;
        // The generator state bytes to which the record refers.
        RandomStateBytes = randomStateBytes;
        // The typed generator snapshot that will be restored.
        RandomState = randomState;
    }

    /// <summary>Version name of the initialisation descriptor.</summary>
    public string SchemaVersion { get; }

    /// <summary>The accepted typed continuation record.</summary>
    public RepositoryOwnedSupervisedContinuationDescriptor? Continuation { get; }

    /// <summary>The start request of the supervised continuation.</summary>
    public RepositoryOwnedIncrementalTrainingSessionStartRequest StartRequest
    {
        get;
    }

    /// <summary>Bytes of the transferred optimizer state.</summary>
    public ReadOnlyMemory<byte> OptimizerStateBytes { get; }

    /// <summary>Bytes of the random number generator state.</summary>
    public ReadOnlyMemory<byte> RandomStateBytes { get; }

    /// <summary>Typed snapshot of the random number generator.</summary>
    public LlmModelRandomStateSnapshot? RandomState { get; }

    /// <summary>
    /// Assembles the initialisation descriptor only after the request and the continuation
    /// record have been found consistent with each other.
    /// </summary>
    public static OperationResult<SupervisedContinuationSessionDescriptor> Create(
        RepositoryOwnedSupervisedContinuationDescriptor? continuation,
        RepositoryOwnedIncrementalTrainingSessionStartRequest? startRequest,
        ReadOnlyMemory<byte> optimizerStateBytes,
        ReadOnlyMemory<byte> randomStateBytes,
        LlmModelRandomStateSnapshot? randomState)
    {
        // Without a continuation record, a request or a generator snapshot there is no descriptor.
        if (continuation is null
            || startRequest is null
            || randomState is null
            || randomState.Entries is null)
        {
            return Invalid(
                "Описание инициализации требует запись продолжения, заявку и снимок генератора.",
                DescriptorInvalidCode);
        }

        // Empty bytes of the state parts do not become a descriptor: there is nothing
        // to continue with, and this path is forbidden to invent zero moments.
        if (optimizerStateBytes.Length <= 0
            || optimizerStateBytes.Length
                > RepositoryOwnedSupervisedContinuationState.MaximumOptimizerStateBytes
            || randomStateBytes.Length <= 0
            || randomStateBytes.Length
                > RepositoryOwnedSupervisedContinuationState.MaximumRandomStateBytes)
        {
            return Invalid(
                "Байты состояния оптимизатора и генератора обязаны быть непустыми и в пределах.",
                DescriptorInvalidCode);
        }

        // The request and the continuation record must speak of one domain, one
        // design pattern, one model and one version of it.
        if (!StringComparer.Ordinal.Equals(
                startRequest.DomainSlug,
                continuation.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                startRequest.DesignPatternSlug,
                continuation.DesignPatternSlug)
            || !StringComparer.Ordinal.Equals(
                startRequest.ModelIdSlug,
                continuation.ModelIdSlug)
            || !StringComparer.Ordinal.Equals(
                startRequest.ModelVersion,
                continuation.ModelVersion))
        {
            return Invalid(
                "Заявка на старт и запись продолжения названы разными частями пути.",
                StartRequestMismatchCode);
        }

        // The training objective mode is part of the continuation identity, so the request cannot
        // silently ask for an objective other than the one on which the state was written.
        if (startRequest.SupervisedTargetMode != continuation.TargetMode)
        {
            return Invalid(
                "Заявка на старт просит иной режим целей, чем запись продолжения.",
                StartRequestMismatchCode);
        }

        // A cold start is forbidden on this path: the model is read from a compatible
        // canonical parent, not created anew with empty moments.
        if (startRequest.ColdStartPolicy is null
            || startRequest.ColdStartPolicy.IsAuthorized)
        {
            return Invalid(
                "Продолжение с учителем не допускает разрешённый холодный старт.",
                StartRequestMismatchCode);
        }

        // This is not the preference training path: the manifest of its pair set is superfluous here.
        if (startRequest.CurrentDpoDatasetManifest is not null)
        {
            return Invalid(
                "Заявка продолжения с учителем не несёт опись набора пар предпочтений.",
                StartRequestMismatchCode);
        }

        // The generator snapshot must be a snapshot of the same topology and the same
        // adapter that are named by the continuation record.
        if (!StringComparer.Ordinal.Equals(
                randomState.TopologySha256,
                continuation.Topology.Sha256)
            || !StringComparer.Ordinal.Equals(
                randomState.LoraConfigurationSha256,
                continuation.Lora.Sha256))
        {
            return Invalid(
                "Снимок генератора случайных чисел принадлежит другому опознанию.",
                RandomStateIdentityMismatchCode);
        }

        // The composition is consistent: the initialisation descriptor can be assembled.
        return OperationResult<SupervisedContinuationSessionDescriptor>.Ok(
            new SupervisedContinuationSessionDescriptor(
                continuation,
                startRequest,
                optimizerStateBytes,
                randomStateBytes,
                randomState));
    }

    // One typed refusal of the initialisation descriptor.
    private static OperationResult<SupervisedContinuationSessionDescriptor> Invalid(
        string humanMessage,
        string errorCode)
        => OperationResult<SupervisedContinuationSessionDescriptor>.Fail(
            humanMessage,
            errorCode);
}

/// <summary>
/// A separate builder of the start request for continuing supervised training. It has
/// its own name and its own responsibility: it receives the already verified grant of
/// the configuration owner and builds a request from it. It grants nothing itself:
/// it does not compare lesson rows, does not compute their fingerprints and does not issue admission.
/// </summary>
/// <remarks>
/// The former descriptor resolver for preference training lives separately and is not
/// affected by this builder: it remains a path of its own with its own name.
/// </remarks>
public static class RepositorySupervisedContinuationStart
{
    /// <summary>
    /// Builds the start request of the supervised continuation from the already verified
    /// grant of the configuration owner.
    /// </summary>
    public static OperationResult<RepositoryOwnedIncrementalTrainingSessionStartRequest>
        CreateRepositorySupervisedStartRequest(
            RepositoryOwnedSupervisedTrainingGrant? grant,
            string? repositoryRoot,
            string? designPatternSlug,
            string? modelIdSlug,
            string? modelVersion,
            RepositoryOwnedModelRuntimeCompatibility? runtimeCompatibility)
    {
        // There is no grant from the configuration owner: the path is entirely unavailable, without
        // a model and without training. The builder does not invent a grant on the owner's behalf.
        if (grant is null)
        {
            return NotConfigured(
                "Разрешение владельца-настройки на продолжение с учителем отсутствует.");
        }

        // A grant for a foreign kind of work is not accepted by this path: the first
        // update of a preference transaction does not become a supervised admission.
        if (!StringComparer.Ordinal.Equals(
                grant.OperationKind,
                RepositoryOwnedSupervisedTrainingAdmission
                    .SupervisedOnlyOperationKind))
        {
            return OperationResult<
                RepositoryOwnedIncrementalTrainingSessionStartRequest>.Fail(
                    "Разрешение названо не тем видом работы, что требует продолжение с учителем.",
                    RepositoryOwnedSupervisedTrainingAdmission
                        .AdmissionRequiredCode);
        }

        // The domain is taken from the grant itself, not from the client's request.
        var domainSlug = grant.Domain;
        // An empty domain, empty path segments or missing runtime environment
        // compatibility do not become a request.
        if (string.IsNullOrEmpty(domainSlug)
            || string.IsNullOrEmpty(repositoryRoot)
            || string.IsNullOrEmpty(designPatternSlug)
            || string.IsNullOrEmpty(modelIdSlug)
            || string.IsNullOrEmpty(modelVersion)
            || runtimeCompatibility is null)
        {
            return OperationResult<
                RepositoryOwnedIncrementalTrainingSessionStartRequest>.Fail(
                    "Заявка продолжения с учителем требует предмет, части пути и совместимость среды.",
                    SupervisedContinuationSessionDescriptor.DescriptorInvalidCode);
        }

        // The request is assembled by the former eight-value record constructor: the manifest
        // of the preference pair set is empty here, because this is not that path.
        return OperationResult<
            RepositoryOwnedIncrementalTrainingSessionStartRequest>.Ok(
                new RepositoryOwnedIncrementalTrainingSessionStartRequest(
                    repositoryRoot,
                    domainSlug,
                    designPatternSlug,
                    modelIdSlug,
                    modelVersion,
                    runtimeCompatibility,
                    RepositoryOwnedIncrementalTrainingColdStartPolicy.Denied,
                    CurrentDpoDatasetManifest: null)
                {
                    // The objective mode travels from the grant of the configuration owner: it is the owner's
                    // choice, not a conclusion drawn from the prompt text or from the domain.
                    SupervisedTargetMode = grant.TargetMode,
                });
    }

    // The refusal "no continuation configuration" with its named code.
    private static OperationResult<
        RepositoryOwnedIncrementalTrainingSessionStartRequest> NotConfigured(
            string humanMessage)
        => OperationResult<
            RepositoryOwnedIncrementalTrainingSessionStartRequest>.Fail(
                humanMessage,
                SupervisedContinuationSessionDescriptor.NotConfiguredCode);
}
