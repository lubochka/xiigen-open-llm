// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
namespace ModelServer;

using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using Microsoft.Extensions.Hosting;

/// <summary>Owns the SFT factory and drains its operations before retained access retires.</summary>
internal sealed class CodeDocumentationSupervisedContinuationComposition(
    ContinuousLearningModelServerStartup startup,
    ServerOwnedContinuousLearningFileAccess fileAccess,
    CodeDocumentationSupervisedContinuationConfiguration configuration,
    CodeDocumentationGenerationConfigurationResult generation) : IHostedService, IDisposable
{
    private readonly SemaphoreSlim _operation = new(1, 1);
    private RetainedCheckpointBackedIncrementalTrainingSessionFactory? _factory;
    private int _stopped;
    internal CodeDocumentationSupervisedContinuationCoordinator? Coordinator { get; private set; }
    internal Action<IncrementalTrainingSession>? SessionCreatedForTesting { get; set; }
    internal Action<SupervisedTrainingTransactionLeaf>? CandidateAcceptedForTesting { get; set; }
    internal Action? RecoveryStartedForTesting { get; set; }
    internal ISupervisedTrainingStepExecutor? StepExecutorForTesting { get; set; }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        try { return StartRetained(cancellationToken); }
        catch (ContinuousLearningPathIdentityException)
        {
            // Keep the route unavailable if the exact retained identity disappears during startup.
            Interlocked.Exchange(ref _factory, null)?.Dispose();
            Coordinator = null;
            return Task.CompletedTask;
        }
    }

    private Task StartRetained(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        startup.BindRetainedFileAccess(fileAccess);
        var captured = startup.CaptureSupervisedConfiguration(fileAccess);
        var profile = generation.Options?.StartRequest;
        if (!captured.IsSuccess || captured.Value is not { } admitted
            || generation.ErrorCode is not null || profile?.LoraConfig is null
            || profile.AdapterSeedAuthority is null || profile.ColdStartPolicy.IsAuthorized
            || profile.RepositoryRoot != admitted.StartRequest.RepositoryRoot
            || profile.DomainSlug != admitted.StartRequest.DomainSlug
            || profile.DesignPatternSlug != admitted.StartRequest.DesignPatternSlug
            || profile.ModelIdSlug != admitted.StartRequest.ModelIdSlug
            || profile.ModelVersion != admitted.StartRequest.ModelVersion
            || profile.RuntimeCompatibility != admitted.StartRequest.RuntimeCompatibility
            || profile.ModelConfig != admitted.ModelConfig
            || profile.AdapterSeedAuthority.RootInitializationSeed != admitted.TrainingConfig.RootInitializationSeed
            || LoraRandomStateIdentity.ComputeTopologySha256(profile.ModelConfig, profile.LoraConfig,
                profile.AdapterSeedAuthority) != profile.RuntimeCompatibility.TopologySha256
            || !configuration.MatchesStartup(admitted.StartRequest, admitted.ModelConfig.ContextLen))
            return Task.CompletedTask;

        // Storage is unused by supervised transactions; their durable owner is the file transaction store.
        var storage = new InactiveContinuousLearningSessionStorage();
        var bound = RetainedCheckpointBackedIncrementalTrainingSessionFactory.Bind(
            fileAccess, storage, admitted.ModelConfig, admitted.TrainingConfig,
            repositoryCheckpointAdapterConfig: profile.LoraConfig,
            supervisedAdapterSeedAuthority: profile.AdapterSeedAuthority);
        if (!bound.IsSuccess || bound.Value is null)
            return Task.CompletedTask;
        _factory = bound.Value;
        var trainer = StepExecutorForTesting is { } executor
            ? new IncrementalTrainer(storage, _factory, null, new StableDpoTrainingExecutor(), executor,
                adapterDir: "\0", loraConfig: profile.LoraConfig)
            : new IncrementalTrainer(storage, _factory, adapterDir: "\0", loraConfig: profile.LoraConfig);
        Coordinator = new(configuration, profile.RepositoryRoot,
            new FileSupervisedTrainingTransactionStore(new SystemSupervisedTrainingTransactionClock()),
            trainer, (descriptor, token) =>
            {
                var created = _factory.Create(descriptor, token);
                if (created.IsSuccess && created.Value is not null) SessionCreatedForTesting?.Invoke(created.Value);
                return created;
            }, afterCandidateAcceptedForTesting: leaf => CandidateAcceptedForTesting?.Invoke(leaf),
            recoverAcceptedPublication: (leaf, runtime, token) =>
            {
                RecoveryStartedForTesting?.Invoke();
                return _factory.RecoverAcceptedPublication(leaf, runtime, token);
            },
            acquireOperation: AcquireOperationAsync);
        return Task.CompletedTask;
    }

    private async Task<OperationResult<IDisposable>> AcquireOperationAsync(CancellationToken token)
    {
        await _operation.WaitAsync(token).ConfigureAwait(false);
        var transferred = false;
        try
        {
            if (Volatile.Read(ref _stopped) != 0)
                return OperationResult<IDisposable>.Fail("SFT host has stopped.", "SFT_CONTINUATION_HOST_STOPPED");
            fileAccess.EnsureRetained();
            var lease = new OperationLease(_operation);
            transferred = true;
            return OperationResult<IDisposable>.Ok(lease);
        }
        catch (ContinuousLearningPathIdentityException)
        {
            return OperationResult<IDisposable>.Fail("Retained SFT identity changed.",
                ContinuousLearningPathIdentityException.StableErrorCode);
        }
        finally
        {
            // A successful lease releases the gate only after the whole coordinator call.
            if (!transferred) _operation.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Interlocked.Exchange(ref _stopped, 1);
        await _operation.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try { Interlocked.Exchange(ref _factory, null)?.Dispose(); }
        finally { _operation.Release(); }
        // The DI container owns the shared fileAccess and disposes it after hosted-service drain.
    }

    public void Dispose()
    {
        Interlocked.Exchange(ref _stopped, 1);
        _operation.Wait();
        try { Interlocked.Exchange(ref _factory, null)?.Dispose(); }
        finally { _operation.Release(); }
    }

    private sealed class OperationLease(SemaphoreSlim gate) : IDisposable
    {
        private int _released;
        public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) gate.Release(); }
    }
}
