// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using LoRA;
using TrainingLoop;
using TransformerModel.Config;

/// <summary>
/// Creates incremental-training sessions exclusively from server-retained
/// object capabilities. The caller owns the file-access lease; this factory
/// owns the RegistryRoot and AdapterRoot capabilities acquired while binding.
/// </summary>
internal sealed class RetainedCheckpointBackedIncrementalTrainingSessionFactory
    : IIncrementalTrainingSessionFactory, IDisposable
{
    internal const string BindFailedErrorCode =
        "RETAINED_TRAINING_SESSION_FACTORY_BIND_FAILED";
    internal const string DisposedErrorCode =
        "RETAINED_TRAINING_SESSION_FACTORY_DISPOSED";

    private const int MaximumColdStartReasonLength = 512;

    private readonly object _gate = new();
    private readonly ServerOwnedContinuousLearningFileAccess _fileAccess;
    private readonly ServerOwnedContinuousLearningRegistryRootCapability
        _registryRoot;
    private readonly ServerOwnedContinuousLearningAdapterRootCapability
        _adapterRoot;
    private readonly DomainModelRegistry _registry;
    private readonly ModelConfig _modelConfig;
    private readonly TrainingConfig _trainingConfig;
    private readonly Action<ContinuousLearningRetainedArtifactRole>?
        _afterRetainedArtifactOpenForTesting;
    private readonly Func<
        RepositoryOwnedIncrementalTrainingSessionStartRequest,
        OperationResult<RepositoryOwnedModelCheckpointLoadResult>>
        _loadRepositoryCheckpoint;
    private readonly Func<
        string,
        OperationResult<RepositoryOwnedIncrementalTrainingSessionStartRequest>>?
        _resolveRepositoryStartRequest;
    private readonly LoraConfig? _repositoryCheckpointAdapterConfig;
    private readonly LoraPairRandomSeedAuthority? _supervisedAdapterSeedAuthority;
    private bool _disposed;

    private RetainedCheckpointBackedIncrementalTrainingSessionFactory(
        ServerOwnedContinuousLearningFileAccess fileAccess,
        ServerOwnedContinuousLearningRegistryRootCapability registryRoot,
        ServerOwnedContinuousLearningAdapterRootCapability adapterRoot,
        DomainModelRegistry registry,
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        Action<ContinuousLearningRetainedArtifactRole>?
            afterRetainedArtifactOpenForTesting,
        Func<
            RepositoryOwnedIncrementalTrainingSessionStartRequest,
            OperationResult<RepositoryOwnedModelCheckpointLoadResult>>?
            loadRepositoryCheckpoint,
        Func<
            string,
            OperationResult<RepositoryOwnedIncrementalTrainingSessionStartRequest>>?
            resolveRepositoryStartRequest,
        LoraConfig? repositoryCheckpointAdapterConfig,
        LoraPairRandomSeedAuthority? supervisedAdapterSeedAuthority)
    {
        _fileAccess = fileAccess;
        _registryRoot = registryRoot;
        _adapterRoot = adapterRoot;
        _registry = registry;
        _modelConfig = modelConfig;
        _trainingConfig = trainingConfig;
        _afterRetainedArtifactOpenForTesting =
            afterRetainedArtifactOpenForTesting;
        _loadRepositoryCheckpoint =
            loadRepositoryCheckpoint ?? LoadRepositoryCheckpoint;
        _resolveRepositoryStartRequest = resolveRepositoryStartRequest;
        _repositoryCheckpointAdapterConfig =
            repositoryCheckpointAdapterConfig is null
                ? null
                : LoraApplicator.ValidateAndCanonicalize(
                    repositoryCheckpointAdapterConfig);
        _supervisedAdapterSeedAuthority = supervisedAdapterSeedAuthority;
    }

    internal static OperationResult<
        RetainedCheckpointBackedIncrementalTrainingSessionFactory> Bind(
        ServerOwnedContinuousLearningFileAccess fileAccess,
        ISessionStorage storage,
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        ServerOwnedContinuousLearningRegistryRootCapabilityOptions?
            registryRootOptions = null,
        ServerOwnedContinuousLearningAdapterRootCapabilityOptions?
            adapterRootOptions = null,
        Action<ContinuousLearningRetainedArtifactRole>?
            afterRetainedArtifactOpenForTesting = null,
        Func<
            RepositoryOwnedIncrementalTrainingSessionStartRequest,
            OperationResult<RepositoryOwnedModelCheckpointLoadResult>>?
            loadRepositoryCheckpoint = null,
        Func<
            string,
            OperationResult<RepositoryOwnedIncrementalTrainingSessionStartRequest>>?
            resolveRepositoryStartRequest = null,
        LoraConfig? repositoryCheckpointAdapterConfig = null,
        LoraPairRandomSeedAuthority? supervisedAdapterSeedAuthority = null)
    {
        ArgumentNullException.ThrowIfNull(fileAccess);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(modelConfig);
        ArgumentNullException.ThrowIfNull(trainingConfig);

        ServerOwnedContinuousLearningRegistryRootCapability? registryRoot = null;
        ServerOwnedContinuousLearningAdapterRootCapability? adapterRoot = null;
        try
        {
            fileAccess.EnsureRetained();
            registryRoot = fileAccess.AcquireRegistryRootCapability(
                registryRootOptions);
            fileAccess.EnsureRetained();
            adapterRoot = fileAccess.AcquireAdapterRootCapability(
                adapterRootOptions);
            fileAccess.EnsureRetained();

            var registry = new DomainModelRegistry(
                storage,
                registryRoot,
                adapterRoot);
            fileAccess.EnsureRetained();

            var factory =
                new RetainedCheckpointBackedIncrementalTrainingSessionFactory(
                    fileAccess,
                    registryRoot,
                    adapterRoot,
                    registry,
                    modelConfig,
                    trainingConfig,
                    afterRetainedArtifactOpenForTesting,
                    loadRepositoryCheckpoint,
                    resolveRepositoryStartRequest,
                    repositoryCheckpointAdapterConfig,
                    supervisedAdapterSeedAuthority);
            registryRoot = null;
            adapterRoot = null;
            return OperationResult<
                RetainedCheckpointBackedIncrementalTrainingSessionFactory>.Ok(
                    factory);
        }
        catch (ContinuousLearningPathIdentityException)
        {
            return OperationResult<
                RetainedCheckpointBackedIncrementalTrainingSessionFactory>.Fail(
                    "Retained continuous-learning identity verification failed.",
                    ContinuousLearningPathIdentityException.StableErrorCode);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            try
            {
                fileAccess.EnsureRetained();
            }
            catch (ContinuousLearningPathIdentityException)
            {
                return OperationResult<
                    RetainedCheckpointBackedIncrementalTrainingSessionFactory>.Fail(
                        "Retained continuous-learning identity verification failed.",
                        ContinuousLearningPathIdentityException.StableErrorCode);
            }

            return OperationResult<
                RetainedCheckpointBackedIncrementalTrainingSessionFactory>.Fail(
                    "The retained incremental-training factory could not be bound.",
                    BindFailedErrorCode);
        }
        finally
        {
            DisposeAcquiredCapabilities(adapterRoot, registryRoot);
        }
    }

    public OperationResult<IncrementalTrainingSession> Create(string domain)
        => Create(domain, CancellationToken.None);

    public OperationResult<IncrementalTrainingSession> Create(
        string domain,
        CancellationToken cancellationToken)
        => _resolveRepositoryStartRequest is null
            ? CreateCore(domain, repositoryStartRequest: null, cancellationToken)
            : CreateResolvedRepositoryStart(domain, cancellationToken);

    public OperationResult<IncrementalTrainingSession> Create(
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest)
        => Create(startRequest, CancellationToken.None);

    public OperationResult<IncrementalTrainingSession> Create(
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest,
        CancellationToken cancellationToken)
    {
        var validation = ValidateRepositoryStartRequest(startRequest);
        if (!validation.IsSuccess)
            return validation.MapError<IncrementalTrainingSession>();

        return CreateCore(
            startRequest.DomainSlug,
            startRequest,
            cancellationToken);
    }

    /// <summary>
    /// Creates a session for continuing supervised training from its own
    /// versioned typed initialisation descriptor.
    /// </summary>
    /// <remarks>
    /// The factory creates independent objects: its own model, its own trainer and its own
    /// optimizer, as on the former paths. The optimizer moments are NOT
    /// imported here: the assembly does not touch them, and the import is done by a separate resumption
    /// step, already after the final attachment of the adapters.
    /// </remarks>
    public OperationResult<IncrementalTrainingSession> Create(
        SupervisedContinuationSessionDescriptor supervisedContinuation,
        CancellationToken cancellationToken = default)
    {
        // Without a continuation descriptor this path is unavailable with a typed refusal.
        if (supervisedContinuation is null)
        {
            return OperationResult<IncrementalTrainingSession>.Fail(
                "Создание сессии продолжения с учителем требует его описания инициализации.",
                SupervisedContinuationSessionDescriptor.NotConfiguredCode);
        }

        // The request arrives inside the descriptor and is checked by the former check:
        // no second request check appears on this path.
        var startRequest = supervisedContinuation.StartRequest;
        var validation = ValidateRepositoryStartRequest(startRequest);
        if (!validation.IsSuccess)
            return validation.MapError<IncrementalTrainingSession>();

        // The same common session creation path, but with the third kind of initialisation.
        return CreateCore(
            startRequest.DomainSlug,
            startRequest,
            cancellationToken,
            supervisedContinuation);
    }

    // The separate recovery entry does not resolve the current adapter registry and does not
    // create Trainer/AdamW. The full model is assembled by the accepted lesson bundle.
    internal OperationResult<SupervisedAcceptedPublicationRecovery> RecoverAcceptedPublication(
        SupervisedTrainingTransactionLeaf accepted,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_disposed)
                return DisposedFailure().MapError<SupervisedAcceptedPublicationRecovery>();
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                _fileAccess.EnsureRetained();
                var recovered = SupervisedAcceptedPublicationRecovery.Create(_modelConfig,
                    () => OpenRetainedArtifact(ContinuousLearningRetainedArtifactRole.Tokenizer, cancellationToken),
                    accepted, runtimeCompatibility, cancellationToken);
                _fileAccess.EnsureRetained();
                return recovered;
            }
            catch (ContinuousLearningPathIdentityException)
            {
                return OperationResult<SupervisedAcceptedPublicationRecovery>.Fail(
                    "Удержанные артефакты восстановления сменили опознание.",
                    ContinuousLearningPathIdentityException.StableErrorCode);
            }
        }
    }

    private OperationResult<IncrementalTrainingSession>
        CreateResolvedRepositoryStart(
            string domain,
            CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_disposed)
                return DisposedFailure();

            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                _fileAccess.EnsureRetained();
                var resolved = _resolveRepositoryStartRequest!(domain);
                if (!resolved.IsSuccess)
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        resolved.ErrorMessage,
                        resolved.ErrorCode);
                }

                var request = resolved.Value;
                var validation = ValidateRepositoryStartRequest(request);
                if (!validation.IsSuccess)
                    return validation.MapError<IncrementalTrainingSession>();

                if (!StringComparer.Ordinal.Equals(request!.DomainSlug, domain))
                {
                    // WHY: a configured repository resolver makes the
                    // repository-owned start path authoritative for ordinary
                    // domain creation. A missing or mismatched mapping must
                    // fail closed instead of silently falling back to the
                    // retained-base legacy route, because that would train from
                    // an unconfigured parent and hide composition bugs.
                    return InvalidRepositoryStartRequest()
                        .MapError<IncrementalTrainingSession>();
                }

                return CreateCore(domain, request, cancellationToken);
            }
            catch (ContinuousLearningPathIdentityException)
            {
                return OperationResult<IncrementalTrainingSession>.Fail(
                    "Retained continuous-learning identity verification failed.",
                    ContinuousLearningPathIdentityException.StableErrorCode);
            }
            catch (Exception exception)
                when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
            {
                return OperationResult<IncrementalTrainingSession>.Fail(
                    "The incremental training session could not be created.",
                    "TRAINING_SESSION_CREATION_FAILED");
            }
        }
    }

    private OperationResult<IncrementalTrainingSession> CreateCore(
        string domain,
        RepositoryOwnedIncrementalTrainingSessionStartRequest? repositoryStartRequest,
        CancellationToken cancellationToken,
        // Filled only for the third kind of session initialisation; the former two
        // paths pass an empty value and behave as before.
        SupervisedContinuationSessionDescriptor? supervisedContinuation = null)
    {
        lock (_gate)
        {
            if (_disposed)
                return DisposedFailure();

            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                _fileAccess.EnsureRetained();
                var adapterResult = _registry.ResolveRetainedAdapter(
                    domain,
                    cancellationToken);
                if (!adapterResult.IsSuccess)
                {
                    _fileAccess.EnsureRetained();
                    cancellationToken.ThrowIfCancellationRequested();
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        adapterResult.ErrorMessage,
                        adapterResult.ErrorCode);
                }

                _fileAccess.EnsureRetained();
                IncrementalTrainingParentAdapterCheckpoint?
                    parentAdapterCheckpoint = null;
                if (adapterResult.Value is { } retainedAdapter)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        using var adapterStream = new MemoryStream(
                            retainedAdapter.Snapshot.CopyBytes(),
                            writable: false);
                        parentAdapterCheckpoint =
                            new IncrementalTrainingParentAdapterCheckpoint(
                                adapterStream,
                                retainedAdapter.Provenance);
                    }
                    catch (IncrementalTrainingCheckpointHashMismatchException)
                    {
                        return OperationResult<IncrementalTrainingSession>.Fail(
                            "The parent adapter bytes do not match registered provenance.",
                            "ADAPTER_PROVENANCE_MISMATCH");
                    }
                    catch (Exception exception)
                        when (SnapshotExceptionGraphClassifier.IsNonFatal(
                            exception))
                    {
                        return OperationResult<IncrementalTrainingSession>.Fail(
                            "Adapter checkpoint is invalid.",
                            "ADAPTER_CHECKPOINT_INVALID");
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    _fileAccess.EnsureRetained();
                }

                RepositoryOwnedModelCheckpointLoadResult?
                    repositoryCheckpoint = null;
                // The open checkpoint of supervised-only training of contract
                // version 3. It is filled only for the third kind of initialisation, and
                // only when the ordinary read itself named the latest checkpoint
                // a supervised continuation checkpoint.
                RepositoryOwnedSupervisedModelCheckpointLoadResult?
                    supervisedCheckpoint = null;
                Func<Stream> openBaseCheckpoint;
                IncrementalTrainingCheckpointStartMetadata? checkpointStart = null;
                if (repositoryStartRequest is null)
                {
                    openBaseCheckpoint = () => OpenRetainedArtifact(
                        ContinuousLearningRetainedArtifactRole.BaseCheckpoint,
                        cancellationToken);
                }
                else
                {
                    var loaded = _loadRepositoryCheckpoint(repositoryStartRequest);
                    if (loaded.IsSuccess)
                    {
                        if (loaded.Value is null)
                        {
                            return OperationResult<IncrementalTrainingSession>.Fail(
                                "Repository-owned model checkpoint loader returned no checkpoint result.",
                                RepositoryOwnedModelCheckpointLoader
                                    .InvalidRequestErrorCode);
                        }

                        repositoryCheckpoint = loaded.Value;
                        checkpointStart =
                            IncrementalTrainingCheckpointStartMetadata
                                .FromRepository(
                                    repositoryCheckpoint.Manifest,
                                    repositoryStartRequest);
                        var consumed = false;
                        openBaseCheckpoint = () =>
                        {
                            if (consumed)
                                throw new InvalidOperationException(
                                    "Repository checkpoint stream was already consumed.");

                            consumed = true;
                            return repositoryCheckpoint.Weights;
                        };
                    }
                    else if (supervisedContinuation?.Continuation is not null
                             && StringComparer.Ordinal.Equals(
                                 loaded.ErrorCode,
                                 RepositoryOwnedModelCheckpointLoader
                                     .SupervisedLoadRequiredErrorCode))
                    {
                        // The ordinary read itself said that the latest checkpoint is
                        // a supervised continuation checkpoint. It is opened by its own
                        // strict version 3 reader of the same discovery, and the session
                        // weights are taken from exactly this verified checkpoint.
                        var openedSupervised = LoadSupervisedRepositoryCheckpoint(
                            repositoryStartRequest);
                        if (!openedSupervised.IsSuccess
                            || openedSupervised.Value is null)
                        {
                            return OperationResult<IncrementalTrainingSession>.Fail(
                                openedSupervised.ErrorMessage,
                                openedSupervised.ErrorCode);
                        }

                        // The verified version 3 checkpoint must belong to the same
                        // model and the same sealed lesson set as
                        // this continuation: the weights of a foreign model or a foreign set
                        // do not become a continuation session.
                        var boundIdentity = SupervisedCheckpointIdentityMatches(
                            openedSupervised.Value,
                            supervisedContinuation);
                        if (!boundIdentity.IsSuccess)
                        {
                            openedSupervised.Value.Dispose();
                            return boundIdentity
                                .MapError<IncrementalTrainingSession>();
                        }

                        supervisedCheckpoint = openedSupervised.Value;
                        // The weights stream is given to the assembly once, as on the former
                        // path: a second read of the same stream is forbidden.
                        var supervisedConsumed = false;
                        openBaseCheckpoint = () =>
                        {
                            if (supervisedConsumed)
                                throw new InvalidOperationException(
                                    "Supervised repository checkpoint stream was already consumed.");

                            supervisedConsumed = true;
                            return supervisedCheckpoint.Weights;
                        };
                    }
                    else if (RepositoryCheckpointLoadAllowsColdStart(
                                 loaded.ErrorCode,
                                 repositoryStartRequest.ColdStartPolicy))
                    {
                        var reason =
                            repositoryStartRequest.ColdStartPolicy.HumanReason!;
                        // WHY: the first repository-owned model must become
                        // step 000001. If cold-start metadata forgets the
                        // exact typed start request, the publisher cannot
                        // write that first full checkpoint and the next
                        // process will start from zero again.
                        checkpointStart =
                            IncrementalTrainingCheckpointStartMetadata
                                .FromColdStart(
                                    reason,
                                    repositoryStartRequest);
                        openBaseCheckpoint = () => OpenRetainedArtifact(
                            ContinuousLearningRetainedArtifactRole.BaseCheckpoint,
                            cancellationToken);
                    }
                    else
                    {
                        return OperationResult<IncrementalTrainingSession>.Fail(
                            loaded.ErrorMessage,
                            loaded.ErrorCode);
                    }
                }

                // The third kind of initialisation names itself: the weights were read by
                // the request from the repository, but what becomes the session descriptor is precisely
                // the supervised continuation. The binding to the parent then lives
                // inside its record, not in a second carrier.
                if (supervisedContinuation is not null)
                {
                    checkpointStart = IncrementalTrainingCheckpointStartMetadata
                        .FromSupervisedContinuation(supervisedContinuation);
                }

                OperationResult<IncrementalTrainingSession> session;
                try
                {
                    session = IncrementalTrainingSessionBuilder.Build(
                        _modelConfig,
                        _trainingConfig,
                        openBaseCheckpoint,
                        () => OpenRetainedArtifact(
                            ContinuousLearningRetainedArtifactRole.Tokenizer,
                            cancellationToken),
                        parentAdapterCheckpoint,
                        cancellationToken,
                        checkpointStart,
                        repositoryStartRequest is null
                            ? null
                            : _repositoryCheckpointAdapterConfig,
                        supervisedAdapterSeedAuthority: supervisedContinuation is null
                            ? null : _supervisedAdapterSeedAuthority);
                }
                finally
                {
                    repositoryCheckpoint?.Dispose();
                    // The weights stream of the version 3 checkpoint is closed in the same order.
                    supervisedCheckpoint?.Dispose();
                }

                _fileAccess.EnsureRetained();
                cancellationToken.ThrowIfCancellationRequested();
                return session;
            }
            catch (ContinuousLearningPathIdentityException)
            {
                return OperationResult<IncrementalTrainingSession>.Fail(
                    "Retained continuous-learning identity verification failed.",
                    ContinuousLearningPathIdentityException.StableErrorCode);
            }
            catch (Exception exception)
                when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
            {
                return OperationResult<IncrementalTrainingSession>.Fail(
                    "The incremental training session could not be created.",
                    "TRAINING_SESSION_CREATION_FAILED");
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;

            _disposed = true;
            try
            {
                _adapterRoot.Dispose();
            }
            finally
            {
                _registryRoot.Dispose();
            }
        }
    }

    private Stream OpenRetainedArtifact(
        ContinuousLearningRetainedArtifactRole role,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _fileAccess.EnsureRetained();
        var stream = _fileAccess.OpenRetainedArtifactForRead(role);
        try
        {
            _afterRetainedArtifactOpenForTesting?.Invoke(role);
            _fileAccess.EnsureRetained();
            cancellationToken.ThrowIfCancellationRequested();
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    private static void DisposeAcquiredCapabilities(
        ServerOwnedContinuousLearningAdapterRootCapability? adapterRoot,
        ServerOwnedContinuousLearningRegistryRootCapability? registryRoot)
    {
        try
        {
            adapterRoot?.Dispose();
        }
        finally
        {
            registryRoot?.Dispose();
        }
    }

    private static OperationResult<IncrementalTrainingSession> DisposedFailure()
        => OperationResult<IncrementalTrainingSession>.Fail(
            "The retained incremental-training factory has been disposed.",
            DisposedErrorCode);

    private static OperationResult<bool> ValidateRepositoryStartRequest(
        RepositoryOwnedIncrementalTrainingSessionStartRequest? request)
    {
        if (request is null
            || request.RuntimeCompatibility is null
            || request.ColdStartPolicy is null)
        {
            return InvalidRepositoryStartRequest();
        }

        if (!request.ColdStartPolicy.IsAuthorized)
        {
            return string.IsNullOrEmpty(request.ColdStartPolicy.HumanReason)
                ? OperationResult<bool>.Ok(true)
                : InvalidRepositoryStartRequest();
        }

        return IsBoundedHumanReason(request.ColdStartPolicy.HumanReason)
            ? OperationResult<bool>.Ok(true)
            : InvalidRepositoryStartRequest();
    }

    private static bool RepositoryCheckpointLoadAllowsColdStart(
        string? errorCode,
        RepositoryOwnedIncrementalTrainingColdStartPolicy coldStartPolicy)
        // WHY: only "no parent exists yet" may intentionally seed from the
        // retained base. Incompatible, corrupt, ambiguous, unavailable, or
        // invalid repository state means the persisted lineage is unsafe, so
        // falling back would silently train from the wrong ancestor.
        => coldStartPolicy.IsAuthorized
           && (StringComparer.Ordinal.Equals(
                   errorCode,
                   RepositoryOwnedModelCheckpointLoader.NoCheckpointTreeErrorCode)
               || StringComparer.Ordinal.Equals(
                   errorCode,
                   RepositoryOwnedModelCheckpointLoader
                       .NoSealedCandidateErrorCode));

    private static OperationResult<RepositoryOwnedModelCheckpointLoadResult>
        LoadRepositoryCheckpoint(
            RepositoryOwnedIncrementalTrainingSessionStartRequest request)
        // WHY: the retained base checkpoint remains the legacy boot artifact,
        // but an explicit repository-owned start request makes the sealed
        // model tree the authority for continuation before any cold-start path
        // can be considered.
        => new RepositoryOwnedModelCheckpointLoader().LoadLatestCompatible(
            request.RepositoryRoot,
            request.DomainSlug,
            request.DesignPatternSlug,
            request.ModelIdSlug,
            request.ModelVersion,
            request.RuntimeCompatibility);

    // Reads the latest compatible checkpoint of supervised-only training
    // of contract version 3 with its own strict reader. The discovery and the choice
    // of the latest checkpoint are the same here as in the ordinary read.
    private static OperationResult<RepositoryOwnedSupervisedModelCheckpointLoadResult>
        LoadSupervisedRepositoryCheckpoint(
            RepositoryOwnedIncrementalTrainingSessionStartRequest request)
        // The request has already been checked by the former check of this same session creation path.
        => new RepositoryOwnedModelCheckpointLoader().LoadLatestSupervisedCompatible(
            request.RepositoryRoot,
            request.DomainSlug,
            request.DesignPatternSlug,
            request.ModelIdSlug,
            request.ModelVersion,
            request.RuntimeCompatibility);

    // Compares the identity of the read version 3 checkpoint with the continuation descriptor: the
    // same model, the same design pattern, the same version, the same domain and
    // the same sealed lesson set.
    private static OperationResult<bool> SupervisedCheckpointIdentityMatches(
        RepositoryOwnedSupervisedModelCheckpointLoadResult loaded,
        SupervisedContinuationSessionDescriptor supervisedContinuation)
    {
        // The identity of the checkpoint that was read.
        var manifest = loaded.Manifest;
        // The identity of the continuation for which the session is created.
        var continuation = supervisedContinuation.Continuation;
        if (continuation is null)
            return OperationResult<bool>.Fail(
                "Опубликованный родитель SFT требует ResumeSft.",
                SupervisedContinuationSessionDescriptor.StartRequestMismatchCode);
        // Any identity mismatch is a named typed refusal.
        if (!StringComparer.Ordinal.Equals(manifest.DomainSlug, continuation.DomainSlug)
            || !StringComparer.Ordinal.Equals(
                manifest.DesignPatternSlug,
                continuation.DesignPatternSlug)
            || !StringComparer.Ordinal.Equals(
                manifest.ModelIdSlug,
                continuation.ModelIdSlug)
            || !StringComparer.Ordinal.Equals(
                manifest.ModelVersion,
                continuation.ModelVersion)
            || !StringComparer.Ordinal.Equals(
                manifest.Continuation.SealedDatasetManifestSha256,
                continuation.SealedDatasetManifestSha256))
        {
            return OperationResult<bool>.Fail(
                "Прочитанная точка сохранения обучения с учителем принадлежит другой модели или другому запечатанному набору уроков, чем это продолжение.",
                SupervisedContinuationSessionDescriptor.StartRequestMismatchCode);
        }

        // The identity of the read checkpoint and of the continuation matched.
        return OperationResult<bool>.Ok(true);
    }

    private static bool IsBoundedHumanReason(string? value)
        => !string.IsNullOrWhiteSpace(value)
           && value.Length <= MaximumColdStartReasonLength
           && StringComparer.Ordinal.Equals(value, value.Trim())
           && !value.Any(char.IsControl);

    private static OperationResult<bool> InvalidRepositoryStartRequest()
        => OperationResult<bool>.Fail(
            "Repository-owned incremental-training start request is invalid.",
            RepositoryOwnedModelCheckpointLoader.InvalidRequestErrorCode);
}
