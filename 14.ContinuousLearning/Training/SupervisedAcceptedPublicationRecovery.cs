// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using LoRA;
using TransformerModel;
using TransformerModel.Config;

/// <summary>
/// The accepted lesson's complete model for finishing publication. There is no trainer or
/// optimizer here: the transaction owner publishes their saved bytes.
/// </summary>
internal sealed class SupervisedAcceptedPublicationRecovery
{
    internal const string NotConfiguredCode = "SFT_ACCEPTED_PUBLICATION_RECOVERY_NOT_CONFIGURED";
    internal const string ModelMismatchCode = "SFT_ACCEPTED_PUBLICATION_MODEL_MISMATCH";

    private SupervisedAcceptedPublicationRecovery(
        LlmModel model, RepositoryOwnedModelCheckpointParentIdentity parentIdentity)
    {
        Model = model;
        ParentIdentity = parentIdentity;
    }

    // The model owns only managed memory. All file streams are closed
    // before returning the result, including when recovery fails.
    internal LlmModel Model { get; }
    internal RepositoryOwnedModelCheckpointParentIdentity ParentIdentity { get; }

    internal static OperationResult<SupervisedAcceptedPublicationRecovery> Create(
        ModelConfig modelConfig,
        Func<Stream> openTokenizer,
        SupervisedTrainingTransactionLeaf accepted,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var loaded = new RepositoryOwnedModelCheckpointLoader()
            .LoadAcceptedPublicationParent(accepted, runtimeCompatibility);
        if (!loaded.IsSuccess || loaded.Value is null)
            return loaded.MapError<SupervisedAcceptedPublicationRecovery>();
        using var parent = loaded.Value;
        var leaf = parent.AcceptedTransaction;
        var candidate = leaf.AcceptedCandidate!;
        var continuation = candidate.Continuation;
        try
        {
            // The restored model's settings belong to the accepted bundle,
            // and its vocabulary belongs to the retained server artifact, not the request input.
            if (!StringComparer.Ordinal.Equals(TrainingSourceProvenance.Identify(modelConfig).Sha256,
                    continuation.Topology.Sha256)
                || !StringComparer.Ordinal.Equals(runtimeCompatibility.ConfigSha256, continuation.RuntimeConfigSha256)
                || !StringComparer.Ordinal.Equals(runtimeCompatibility.TokenizerSha256, continuation.TokenizerSha256))
                return Mismatch();
            using (var tokenizer = openTokenizer())
            {
                if (!tokenizer.CanRead || !tokenizer.CanSeek || tokenizer.Length <= 0
                    || tokenizer.Length > IncrementalTrainingSessionBuilder.MaximumTokenizerBytes)
                    return Mismatch();
                tokenizer.Position = 0;
                if (!StringComparer.Ordinal.Equals(TrainingSourceProvenance.Sha256(tokenizer), continuation.TokenizerSha256))
                    return Mismatch();
            }

            var lora = LoraApplicator.ValidateAndCanonicalize(new LoraConfig
            {
                Rank = continuation.Lora.Rank,
                Alpha = continuation.Lora.Alpha,
                Dropout = continuation.Lora.Dropout,
                TargetModules = continuation.Lora.OrderedTargetModules.ToArray(),
            });
            if (!StringComparer.Ordinal.Equals(TrainingSourceProvenance.Identify(lora).Sha256, continuation.Lora.Sha256))
                return Mismatch();
            cancellationToken.ThrowIfCancellationRequested();
            var model = new LlmModel(modelConfig);
            try
            {
                // v1/v2 may contain only the base model; the complete v3 already includes LoRA.
                model.LoadCheckpoint(parent.Weights);
            }
            catch (Exception exception) when (LlmModel.IsCheckpointParameterCountMismatch(exception))
            {
                parent.Weights.Position = 0;
                model = new LlmModel(modelConfig);
                _ = LoraApplicator.Apply(model, lora);
                model.LoadCheckpoint(parent.Weights);
            }
            _ = LoraApplicator.Apply(model, lora);

            // The same open handle is checked against the accepted bundle and then
            // passed to the native reader. Neither the adapter registry nor a fresh fallback
            // participates: the accepted adapter is applied over the exact parent.
            var path = leaf.Address.AdapterSnapshotPath;
            if (SecureLocalFileBoundary.AnyExistingPathSegmentIsReparsePoint(path))
                return Mismatch();
            using var adapter = SecureLocalFileBoundary.OpenOwnerOnlyFile(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.SequentialScan);
            if (!SecureLocalFileBoundary.OpenedHandleMatchesRequestedPath(adapter.SafeFileHandle, path)
                || adapter.Length != candidate.AdapterSnapshot.ByteLength
                || !StringComparer.Ordinal.Equals(TrainingSourceProvenance.Sha256(adapter), candidate.AdapterSnapshot.Sha256))
                return OperationResult<SupervisedAcceptedPublicationRecovery>.Fail(
                    "Принятый адаптер изменился перед загрузкой.", FileSupervisedTrainingTransactionStore.AdapterHashMismatchCode);
            adapter.Position = 0;
            model.LoadAdapterCheckpoint(adapter);
            cancellationToken.ThrowIfCancellationRequested();
            return OperationResult<SupervisedAcceptedPublicationRecovery>.Ok(
                new SupervisedAcceptedPublicationRecovery(model, parent.ParentIdentity));
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception exception) when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return OperationResult<SupervisedAcceptedPublicationRecovery>.Fail(
                "Не удалось восстановить полную модель принятого урока: " + exception.Message, ModelMismatchCode);
        }
    }

    private static OperationResult<SupervisedAcceptedPublicationRecovery> Mismatch()
        => OperationResult<SupervisedAcceptedPublicationRecovery>.Fail(
            "Топология, словарь или настройки принятого урока не совпадают с фабрикой.", ModelMismatchCode);
}
