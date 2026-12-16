// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using LoRA;
using Microsoft.Win32.SafeHandles;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

/// <summary>
/// A single-use training graph. Every factory call returns a fresh model,
/// tokenizer, trainer, and optimizer so optimizer moments and gradients cannot
/// leak between domains or training runs.
/// </summary>
public sealed record IncrementalTrainingSession(
    LlmModel Model,
    BpeTokenizer Tokenizer,
    Trainer Trainer,
    AdamW Optimizer,
    string BaseCheckpointSha256,
    string TokenizerSha256,
    ModelConfigurationIdentity ModelIdentity)
{
    internal IncrementalTrainingParentAdapterCheckpoint? ParentAdapterCheckpoint
    {
        get;
    }

    public IncrementalTrainingCheckpointStartMetadata? CheckpointStart
    {
        get;
    }

    // Captured by the server-owned SFT composition; legacy sessions keep null.
    internal LoraPairRandomSeedAuthority? SupervisedAdapterSeedAuthority { get; init; }

    public RepositoryOwnedModelCheckpointManifest? ResumeParentCheckpoint
        => CheckpointStart?.ResumeParentCheckpoint;

    public IncrementalTrainingColdStartMetadata? ColdStartCheckpoint
        => CheckpointStart?.ColdStart;

    // Captured before the admitted step; reading the Trainer after it would describe the next step.
    public RepositoryOwnedSupervisedOptimizerSettings? VerifiedSupervisedOptimizerSettings { get; private set; }

    // Compare the actual execution objects with the admitted descriptor, before attachment or import.
    internal OperationResult<RepositoryOwnedSupervisedOptimizerSettings> VerifySupervisedOptimizerSettings()
    {
        VerifiedSupervisedOptimizerSettings = null; // A refused recheck must not retain an earlier verified snapshot.
        var descriptor = CheckpointStart?.SupervisedContinuation; // Both initialization modes own their expected settings.
        var expected = descriptor?.NewEpoch?.OptimizerSettings ?? descriptor?.Continuation?.OptimizerSettings;
        var actual = new RepositoryOwnedSupervisedOptimizerSettings( // Read the same values consumed by Trainer and AdamW.
            Trainer.NextSupervisedLearningRate, Optimizer.Beta1, Optimizer.Beta2,
            Optimizer.WeightDecay, Optimizer.Epsilon, Trainer.SupervisedGradientClipNorm);
        if (expected is null || !expected.IsWellFormed || !actual.IsWellFormed) // Invalid numbers cannot authorize training.
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                "Настройки фактического шага или описания продолжения непригодны.",
                SupervisedContinuationSessionDescriptor.OptimizerSettingsMismatchCode);
        var mismatch = BitConverter.SingleToInt32Bits(actual.LearningRate) != BitConverter.SingleToInt32Bits(expected.LearningRate)
            ? $"LearningRate: expected {expected.LearningRate:R}, actual {actual.LearningRate:R}" // Includes warmup and the current session step.
            : BitConverter.SingleToInt32Bits(actual.GradientClipNorm) != BitConverter.SingleToInt32Bits(expected.GradientClipNorm)
                ? $"GradientClipNorm: expected {expected.GradientClipNorm:R}, actual {actual.GradientClipNorm:R}" // The actual clipping limit.
                : actual.Beta1 != expected.Beta1 || actual.Beta2 != expected.Beta2
                    || actual.WeightDecay != expected.WeightDecay || actual.Epsilon != expected.Epsilon
                    ? "AdamW beta1/beta2/weightDecay/epsilon" : null; // Preserve the existing AdamW comparison.
        if (mismatch is not null) // A specific field diagnostic distinguishes rate and clipping refusals.
            return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Fail(
                $"Настройки фактического шага не совпадают с допуском: {mismatch}.",
                SupervisedContinuationSessionDescriptor.OptimizerSettingsMismatchCode);
        VerifiedSupervisedOptimizerSettings = actual; // Persist actual checked values, never the catalog object.
        return OperationResult<RepositoryOwnedSupervisedOptimizerSettings>.Ok(actual); // No model or optimizer mutation occurred.
    }

    internal IncrementalTrainingSession(
        LlmModel model,
        BpeTokenizer tokenizer,
        Trainer trainer,
        AdamW optimizer,
        IncrementalTrainingParentAdapterCheckpoint? parentAdapterCheckpoint,
        string baseCheckpointSha256,
        string tokenizerSha256,
        ModelConfigurationIdentity modelIdentity,
        IncrementalTrainingCheckpointStartMetadata? checkpointStart)
        : this(
            model,
            tokenizer,
            trainer,
            optimizer,
            baseCheckpointSha256,
            tokenizerSha256,
            modelIdentity)
    {
        ParentAdapterCheckpoint = parentAdapterCheckpoint;
        CheckpointStart = checkpointStart;
    }

    // A new start is checked after the final attachment; there is no import.
    internal OperationResult<SupervisedContinuationResumeReceipt>
        VerifyNewSupervisedEpochAfterFinalAttachment()
    {
        VerifiedSupervisedOptimizerSettings = null; // Clear the previous snapshot at method entry.
        var epoch = CheckpointStart?.SupervisedContinuation?.NewEpoch;
        if (epoch is null)
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Нет явного разрешения новой эпохи.", SupervisedContinuationSessionDescriptor.NotConfiguredCode);
        var bindings = CreateCheckpointBindings(Model);
        if (!bindings.IsSuccess || bindings.Value is null)
            return bindings.MapError<SupervisedContinuationResumeReceipt>();
        var adapterKeys = bindings.Value.Where(binding => !Model.BaseParameters.Contains(binding.Parameter))
            .Select(binding => binding.Key).ToArray();
        if (adapterKeys.Length == 0)
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Приспособление ещё не присоединено.", SupervisedContinuationSessionDescriptor.BindingsNotAttachedCode);
        var settings = VerifySupervisedOptimizerSettings(); // Direct callers receive the same six-setting gate.
        if (!settings.IsSuccess) // Do not issue a fresh-epoch receipt for a different actual step.
            return settings.MapError<SupervisedContinuationResumeReceipt>();
        var metadata = Optimizer.ReadPortableMetadata(bindings.Value);
        if (!metadata.IsSuccess || metadata.Value is null)
            return metadata.MapError<SupervisedContinuationResumeReceipt>();
        if (metadata.Value.Step != 0 || metadata.Value.Entries.Count != 0)
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Оптимизатор новой эпохи уже использован.",
                SupervisedTransactionTrainingReceipt.SessionOptimizerNotFreshCode);
        return OperationResult<SupervisedContinuationResumeReceipt>.Ok(new(
            [SupervisedContinuationResumeStep.VerifyFinalAdapterAttachment,
             SupervisedContinuationResumeStep.BuildAndVerifyOptimizerBindings,
             SupervisedContinuationResumeStep.VerifyFreshOptimizer],
            0, adapterKeys, 0, 0, 0, 0, RepositoryOwnedSupervisedContinuationMode.NewSftEpoch));
    }

    // Saves this session's AdamW step and moments with the SupervisedOnly marker.
    public OperationResult<SupervisedOnlyContinuationCheckpoint>
        SaveSupervisedOnlyContinuation()
    {
        // Names from the loaded model, so the next session can find the same parameters.
        var bindings = CreateCheckpointBindings(Model);
        // An unusable name list is refused before any optimizer bytes are written.
        if (!bindings.IsSuccess || bindings.Value is null)
        {
            return bindings.MapError<SupervisedOnlyContinuationCheckpoint>();
        }

        // The existing AdamW export. This session does not invent a second optimizer.
        AdamWPortableState exported;
        try
        {
            // Export copies the live step and the live first and second moments.
            exported = Optimizer.ExportPortableState(bindings.Value);
        }
        catch (InvalidOperationException exception)
        {
            // A broken live snapshot is a failed save, not a continuation.
            return OperationResult<SupervisedOnlyContinuationCheckpoint>.Fail(
                exception.Message,
                SupervisedOnlyContinuationCheckpoint.CheckpointInvalidCode);
        }

        // The marker is stored with those bytes for the next open.
        return SupervisedOnlyContinuationCheckpoint.FromOptimizerState(exported);
    }

    // Imports a supervised-only continuation into this session's live AdamW.
    // Incompatible moments are refused inside AdamW before the live state is replaced.
    public OperationResult<int> ImportSupervisedOnlyContinuation(
        SupervisedOnlyContinuationCheckpoint? continuation)
    {
        // A missing continuation is not a request to clear the live moments.
        if (continuation is null)
        {
            return OperationResult<int>.Fail(
                "Supervised-only continuation is missing.",
                SupervisedOnlyContinuationCheckpoint.CheckpointInvalidCode);
        }

        // A different mode must not replace this session's optimizer memory.
        if (!string.Equals(
                continuation.Mode,
                SupervisedOnlyContinuationCheckpoint.SupervisedOnlyMode,
                StringComparison.Ordinal))
        {
            return OperationResult<int>.Fail(
                $"Continuation mode '{continuation.Mode}' is not "
                + $"{SupervisedOnlyContinuationCheckpoint.SupervisedOnlyMode}.",
                SupervisedOnlyContinuationCheckpoint.ModeInvalidCode);
        }

        // Names from this session's loaded model, which are new objects after a restart.
        var bindings = CreateCheckpointBindings(Model);
        // Without those names the live moments stay as they were.
        if (!bindings.IsSuccess || bindings.Value is null)
        {
            return bindings.MapError<int>();
        }

        // AdamW checks keys, shapes, finiteness, and a negative second moment
        // before it replaces the live step and the live moments.
        return Optimizer.ImportPortableState(
            bindings.Value,
            continuation.OptimizerState);
    }

    /// <summary>
    /// Resumes the continuation of supervised training in the order that the card
    /// requires, and returns an observable receipt of what was done.
    /// </summary>
    /// <remarks>
    /// The order here is itself the subject of the contract. Session assembly does not import
    /// the moments: until this call the step of the live optimizer stays initial.
    /// First the presented bytes and the identity are checked without changing
    /// state, then it is checked that the adapters are finally
    /// attached, then the stable named bindings are built and
    /// checked, and only after that is the optimizer state imported
    /// atomically. The random number generator is restored after the import and before
    /// the first training call, which belongs to the trainer and not to this
    /// method. A refusal at any step does not start a fallback path with fresh
    /// moments and does not return a partial receipt as the result.
    /// </remarks>
    public OperationResult<SupervisedContinuationResumeReceipt>
        ResumeSupervisedContinuationAfterFinalAttachment()
    {
        VerifiedSupervisedOptimizerSettings = null; // Clear the previous snapshot at method entry.
        // The initialisation descriptor of this session: it decides whether the path is available.
        var sessionDescriptor = CheckpointStart?.SupervisedContinuation;
        // There is no supervised continuation configuration: the path is unavailable with a typed
        // refusal, without touching the model and without a single training update.
        if (sessionDescriptor is null
            || CheckpointStart!.Source
                != IncrementalTrainingCheckpointStartSource.SupervisedContinuation)
        {
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Эта сессия не инициализирована описанием продолжения с учителем.",
                SupervisedContinuationSessionDescriptor.NotConfiguredCode);
        }

        // The completed steps accumulate in the actual order in which they were passed.
        var completedSteps = new List<SupervisedContinuationResumeStep>(5);
        // The accepted continuation record: the presented bytes are compared with it.
        var continuation = sessionDescriptor.Continuation;
        if (continuation is null || sessionDescriptor.RandomState is null)
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "ResumeSft требует сохранённое состояние; новая эпоха не является продолжением.",
                SupervisedContinuationSessionDescriptor.DescriptorInvalidCode);
        // Step 1. The canonical bytes of the record itself are made by its own
        // serializer: no second way of writing it appears here.
        var continuationBytes = RepositoryOwnedSupervisedContinuationState
            .WriteCanonicalBytes(continuation);
        // An unusable record stops the resumption before any mutation.
        if (!continuationBytes.IsSuccess || continuationBytes.Value is null)
        {
            return continuationBytes
                .MapError<SupervisedContinuationResumeReceipt>();
        }

        // The strict read compares the fingerprints and lengths of the record with the presented
        // bytes of both states. The live state does not change in the process.
        var strictRead = RepositoryOwnedSupervisedContinuationState.ReadStrict(
            continuationBytes.Value,
            sessionDescriptor.OptimizerStateBytes,
            sessionDescriptor.RandomStateBytes,
            continuation.MaterialFraming,
            continuation.TargetMode);
        // A mismatch of fingerprint or length is a refusal with the named code of the record.
        if (!strictRead.IsSuccess || strictRead.Value is null)
            return strictRead.MapError<SupervisedContinuationResumeReceipt>();

        // The same three parts are bound by the accepted naming layer of the canonical branch and
        // compared by byte count and fingerprint: this gives the number of checked parts.
        var stateFiles = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
            continuationBytes.Value,
            sessionDescriptor.OptimizerStateBytes,
            sessionDescriptor.RandomStateBytes);
        // Unusable bytes of a part stop the resumption before the mutation.
        if (!stateFiles.IsSuccess || stateFiles.Value is null)
            return stateFiles.MapError<SupervisedContinuationResumeReceipt>();

        // A repeated comparison of the presented bytes with their bindings.
        var verifiedParts = RepositoryOwnedSupervisedStateFiles
            .VerifyPresentedBytes(
                stateFiles.Value,
                continuationBytes.Value,
                sessionDescriptor.OptimizerStateBytes,
                sessionDescriptor.RandomStateBytes);
        // A mismatch here is a refusal with the named code of the naming layer.
        if (!verifiedParts.IsSuccess)
            return verifiedParts.MapError<SupervisedContinuationResumeReceipt>();

        // Step 1 passed: the bytes and the identity were checked without changing state.
        completedSteps.Add(
            SupervisedContinuationResumeStep.VerifyPresentedStateBytes);

        // The stable named parameters of this session's model. After
        // the final attachment of the adapters their names include the adapter
        // names given by the continuation record.
        var modelBindings = CreateCheckpointBindings(Model);
        // Without parameter names there is nothing to continue with.
        if (!modelBindings.IsSuccess || modelBindings.Value is null)
        {
            return modelBindings
                .MapError<SupervisedContinuationResumeReceipt>();
        }

        // Step 2. The names that the continuation record expects.
        var expectedKeys = continuation.OrderedOptimizerBindingKeys;
        // An empty list of expected names is not a continuation.
        if (expectedKeys is null || expectedKeys.Count == 0)
        {
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Запись продолжения не называет ни одного имени привязки оптимизатора.",
                SupervisedContinuationSessionDescriptor.BindingKeysMismatchCode);
        }

        // The names that the model actually carries right now.
        var presentKeys = new HashSet<string>(
            modelBindings.Value.Select(binding => binding.Key),
            StringComparer.Ordinal);
        // At least one expected name is missing: the adapters are not yet
        // finally attached, and the import does not start.
        if (expectedKeys.Any(key => !presentKeys.Contains(key)))
        {
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Ожидаемые записью продолжения имена параметров ещё не присоединены к модели.",
                SupervisedContinuationSessionDescriptor.BindingsNotAttachedCode);
        }

        // Step 2 passed: the attachment of the adapters is confirmed by names.
        completedSteps.Add(
            SupervisedContinuationResumeStep.VerifyFinalAdapterAttachment);

        // Step 3. From the model's names only those named by the record are taken, in the order
        // in which they stand on the model: this is how their relative order is checked.
        var expectedKeySet = new HashSet<string>(
            expectedKeys,
            StringComparer.Ordinal);
        // A repeated name in the record would make the order check ambiguous.
        if (expectedKeySet.Count != expectedKeys.Count)
        {
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Запись продолжения повторяет имя привязки оптимизатора.",
                SupervisedContinuationSessionDescriptor.BindingKeysMismatchCode);
        }

        // The model names left after selection by the continuation record.
        var orderedModelKeys = modelBindings.Value
            .Select(binding => binding.Key)
            .Where(expectedKeySet.Contains)
            .ToArray();
        // The order is compared position by position, not as a set: otherwise
        // a rearranged order of names would pass silently.
        if (orderedModelKeys.Length != expectedKeys.Count
            || orderedModelKeys
                .Where((key, index) => !StringComparer.Ordinal.Equals(
                    key,
                    expectedKeys[index]))
                .Any())
        {
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                "Имена привязок оптимизатора стоят в ином порядке, чем в записи продолжения.",
                SupervisedContinuationSessionDescriptor.BindingKeysMismatchCode);
        }

        // Verify Trainer's next session-local rate and clipping as well as AdamW, before importing anything.
        var settings = VerifySupervisedOptimizerSettings();
        if (!settings.IsSuccess) // Public direct resume must not bypass the pre-training admission check.
            return settings.MapError<SupervisedContinuationResumeReceipt>();

        // The optimizer step before the import is read by its own header read, without
        // copying the moments: it shows that the session assembly did not import anything.
        var metadataBeforeImport = Optimizer.ReadPortableMetadata(
            modelBindings.Value);
        // An unusable live header stops the resumption before the import.
        if (!metadataBeforeImport.IsSuccess || metadataBeforeImport.Value is null)
        {
            return metadataBeforeImport
                .MapError<SupervisedContinuationResumeReceipt>();
        }

        // Step 3 passed: the bindings were built and checked before the import.
        completedSteps.Add(
            SupervisedContinuationResumeStep.BuildAndVerifyOptimizerBindings);

        // Step 4. The bytes are parsed by the existing reader of the portable format.
        var portableState = AdamWPortableState.Read(
            sessionDescriptor.OptimizerStateBytes.Span);
        // An unusable state frame does not replace the live moments.
        if (!portableState.IsSuccess || portableState.Value is null)
            return portableState.MapError<SupervisedContinuationResumeReceipt>();

        // The atomic import checks the keys, the shapes and the numbers themselves before the single
        // replacement of the live state and the step counter.
        var imported = Optimizer.ImportPortableState(
            modelBindings.Value,
            portableState.Value);
        // A refused import leaves the former moments and the former step unchanged.
        if (!imported.IsSuccess)
            return imported.MapError<SupervisedContinuationResumeReceipt>();

        // Step 4 passed: the optimizer state is imported.
        completedSteps.Add(SupervisedContinuationResumeStep.ImportOptimizerState);

        // The optimizer step after the import: this is the transferred value.
        var optimizerStepAfterImport = portableState.Value.Step;
        // Step 5. The random number generator is restored after the import and before
        // the first training call, by the identity of the continuation record.
        try
        {
            // The restoration is done by the model itself with its existing method.
            Model.RestoreRandomState(
                sessionDescriptor.RandomState,
                new LlmModelRandomStateIdentity(
                    continuation.Topology.Sha256,
                    continuation.Lora.Sha256));
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A generator that was not restored is a typed refusal, not a silent
            // continuation with foreign cursors.
            return OperationResult<SupervisedContinuationResumeReceipt>.Fail(
                exception.Message,
                SupervisedContinuationSessionDescriptor
                    .RandomStateRestoreFailedCode);
        }

        // Step 5 passed: the random number generator is restored.
        completedSteps.Add(SupervisedContinuationResumeStep.RestoreRandomState);

        // The receipt is assembled only after all five steps.
        return OperationResult<SupervisedContinuationResumeReceipt>.Ok(
            new SupervisedContinuationResumeReceipt(
                completedSteps,
                verifiedParts.Value,
                orderedModelKeys,
                metadataBeforeImport.Value.Step,
                optimizerStepAfterImport,
                imported.Value,
                sessionDescriptor.RandomState.Entries.Count));
    }

    // Stable checkpoint names for the parameters that currently exist on the model.
    private static OperationResult<IReadOnlyList<AdamWParameterBinding>>
        CreateCheckpointBindings(LlmModel model)
    {
        // The model that was just loaded, or the model this session already holds.
        if (model is null)
        {
            return OperationResult<IReadOnlyList<AdamWParameterBinding>>.Fail(
                "Supervised-only continuation has no model to bind.",
                SupervisedOnlyContinuationCheckpoint.BindingInvalidCode);
        }

        // Checkpoint names are the identity of each parameter across processes.
        var entries = model.GetCheckpointParameterEntries();
        // A model with no named parameters cannot carry optimizer moments.
        if (entries is null || entries.Count == 0)
        {
            return OperationResult<IReadOnlyList<AdamWParameterBinding>>.Fail(
                "Supervised-only continuation model has no checkpoint parameters.",
                SupervisedOnlyContinuationCheckpoint.BindingInvalidCode);
        }

        // One binding per named parameter in the loaded model.
        var bindings = new AdamWParameterBinding[entries.Count];
        // Duplicate names would make the import ambiguous, so they are refused here.
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < entries.Count; index++)
        {
            // One named parameter from the loaded checkpoint.
            var entry = entries[index];
            // An empty name or a missing parameter cannot receive saved moments.
            if (entry is null
                || entry.Parameter is null
                || string.IsNullOrEmpty(entry.Key)
                || !seenKeys.Add(entry.Key))
            {
                return OperationResult<IReadOnlyList<AdamWParameterBinding>>.Fail(
                    "Supervised-only continuation parameter names are missing or repeated.",
                    SupervisedOnlyContinuationCheckpoint.BindingInvalidCode);
            }

            // The name is stable; the parameter object belongs to this process.
            bindings[index] = new AdamWParameterBinding(entry.Key, entry.Parameter);
        }

        // The caller can export or import through these names.
        return OperationResult<IReadOnlyList<AdamWParameterBinding>>.Ok(bindings);
    }
}

public enum IncrementalTrainingCheckpointStartSource
{
    RepositoryOwnedModelCheckpoint = 1,
    RetainedBaseCheckpointColdStart = 2,

    // The third kind of session initialisation: continuation of supervised training by its own
    // versioned typed record. The former two values are preserved
    // with their numbers, so the former branches that read the source do not change.
    SupervisedContinuation = 3,
}

public sealed record IncrementalTrainingColdStartMetadata(
    string HumanReason,
    RepositoryOwnedIncrementalTrainingSessionStartRequest?
        RepositoryStartRequest = null);

public sealed class IncrementalTrainingCheckpointStartMetadata
{
    private IncrementalTrainingCheckpointStartMetadata(
        IncrementalTrainingCheckpointStartSource source,
        RepositoryOwnedModelCheckpointManifest? resumeParentCheckpoint,
        RepositoryOwnedIncrementalTrainingSessionStartRequest?
            repositoryStartRequest,
        IncrementalTrainingColdStartMetadata? coldStart,
        // The supervised continuation descriptor is filled only for its own kind
        // of initialisation; for the former two kinds it stays empty.
        SupervisedContinuationSessionDescriptor? supervisedContinuation = null)
    {
        Source = source;
        ResumeParentCheckpoint = resumeParentCheckpoint;
        RepositoryStartRequest = repositoryStartRequest;
        ColdStart = coldStart;
        SupervisedContinuation = supervisedContinuation;
    }

    public IncrementalTrainingCheckpointStartSource Source { get; }
    public RepositoryOwnedModelCheckpointManifest? ResumeParentCheckpoint { get; }
    public RepositoryOwnedIncrementalTrainingSessionStartRequest?
        RepositoryStartRequest { get; }
    public IncrementalTrainingColdStartMetadata? ColdStart { get; }

    /// <summary>
    /// Versioned typed descriptor of supervised continuation. Empty for
    /// the former two kinds of session initialisation.
    /// </summary>
    public SupervisedContinuationSessionDescriptor? SupervisedContinuation
    {
        get;
    }

    internal static IncrementalTrainingCheckpointStartMetadata FromRepository(
        RepositoryOwnedModelCheckpointManifest resumeParentCheckpoint,
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest)
    {
        ArgumentNullException.ThrowIfNull(resumeParentCheckpoint);
        ArgumentNullException.ThrowIfNull(startRequest);
        return new IncrementalTrainingCheckpointStartMetadata(
            IncrementalTrainingCheckpointStartSource.RepositoryOwnedModelCheckpoint,
            resumeParentCheckpoint,
            startRequest,
            coldStart: null);
    }

    internal static IncrementalTrainingCheckpointStartMetadata FromColdStart(
        string humanReason,
        RepositoryOwnedIncrementalTrainingSessionStartRequest startRequest)
    {
        ArgumentNullException.ThrowIfNull(startRequest);
        return new(
            IncrementalTrainingCheckpointStartSource
                .RetainedBaseCheckpointColdStart,
            resumeParentCheckpoint: null,
            startRequest,
            new IncrementalTrainingColdStartMetadata(
                humanReason,
                startRequest));
    }

    internal static IncrementalTrainingCheckpointStartMetadata FromColdStart(
        string humanReason)
        => new(
            IncrementalTrainingCheckpointStartSource
                .RetainedBaseCheckpointColdStart,
            resumeParentCheckpoint: null,
            repositoryStartRequest: null,
            new IncrementalTrainingColdStartMetadata(humanReason));

    // The third kind of initialisation: continuation of supervised training. The descriptor
    // brings its own start request, so there is no separate argument for it, and
    // the cold start is empty for this kind: it is forbidden on this path.
    internal static IncrementalTrainingCheckpointStartMetadata
        FromSupervisedContinuation(
            SupervisedContinuationSessionDescriptor supervisedContinuation)
    {
        // An empty descriptor does not become a kind of initialisation.
        ArgumentNullException.ThrowIfNull(supervisedContinuation);
        // The source is named by its own third value, not by one of the former two.
        return new(
            IncrementalTrainingCheckpointStartSource.SupervisedContinuation,
            resumeParentCheckpoint: null,
            supervisedContinuation.StartRequest,
            coldStart: null,
            supervisedContinuation);
    }
}

public sealed record RepositoryOwnedIncrementalTrainingColdStartPolicy(
    bool IsAuthorized,
    string? HumanReason)
{
    public static RepositoryOwnedIncrementalTrainingColdStartPolicy Denied { get; }
        = new(IsAuthorized: false, HumanReason: null);

    public static RepositoryOwnedIncrementalTrainingColdStartPolicy Authorize(
        string humanReason)
        => new(IsAuthorized: true, HumanReason: humanReason);
}

public sealed record RepositoryOwnedIncrementalTrainingSessionStartRequest(
    string RepositoryRoot,
    string DomainSlug,
    string DesignPatternSlug,
    string ModelIdSlug,
    string ModelVersion,
    RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility,
    RepositoryOwnedIncrementalTrainingColdStartPolicy ColdStartPolicy,
    RepositoryOwnedDpoDatasetManifestIdentity? CurrentDpoDatasetManifest = null)
{
    /// <summary>
    /// Which shifted targets the training steps of this request are allowed to penalise:
    /// all targets at once or only the answer targets.
    /// </summary>
    /// <remarks>
    /// This property is the only place from which the ordinary training loop learns
    /// the assigned training mode: it reads the request of its session. The mode is declared
    /// as an ADDITIONAL property, not as one more positional value of the record,
    /// precisely so that neither the explicit seven-value constructor below nor
    /// the explicit seven-value deconstruction changes its shape: old callers
    /// and old binary assemblies continue to bind to the same signatures.
    /// The default value is "all targets", that is, the former training objective, so
    /// a request that nobody filled in means exactly the behaviour that existed
    /// before this property appeared.
    /// </remarks>
    // An unfilled property means the former training objective, not training on the answer only.
    public SupervisedTargetMode SupervisedTargetMode { get; init; }
        = SupervisedTargetMode.AllTargets;

    // WHY: CurrentDpoDatasetManifest was added as an optional tail so source
    // callers kept compiling, but older binaries bind the exact seven-argument
    // constructor and seven-value deconstruction shape. Keep those shapes
    // explicit while the new manifest identity remains available to new code.
    public RepositoryOwnedIncrementalTrainingSessionStartRequest(
        string repositoryRoot,
        string domainSlug,
        string designPatternSlug,
        string modelIdSlug,
        string modelVersion,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        RepositoryOwnedIncrementalTrainingColdStartPolicy coldStartPolicy)
        : this(
            repositoryRoot,
            domainSlug,
            designPatternSlug,
            modelIdSlug,
            modelVersion,
            runtimeCompatibility,
            coldStartPolicy,
            CurrentDpoDatasetManifest: null)
    {
    }

    public void Deconstruct(
        out string repositoryRoot,
        out string domainSlug,
        out string designPatternSlug,
        out string modelIdSlug,
        out string modelVersion,
        out RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        out RepositoryOwnedIncrementalTrainingColdStartPolicy coldStartPolicy)
    {
        repositoryRoot = RepositoryRoot;
        domainSlug = DomainSlug;
        designPatternSlug = DesignPatternSlug;
        modelIdSlug = ModelIdSlug;
        modelVersion = ModelVersion;
        runtimeCompatibility = RuntimeCompatibility;
        coldStartPolicy = ColdStartPolicy;
    }
}

/// <summary>
/// An immutable, path-free snapshot of a parent adapter checkpoint captured at
/// session creation. Every reader receives an independent non-writable stream.
/// </summary>
internal sealed class IncrementalTrainingParentAdapterCheckpoint
{
    internal const long MaximumArtifactBytes =
        ServerOwnedContinuousLearningCacheRootNative.MaximumOperationBytes;

    private readonly byte[] _artifactBytes;

    internal ModelAdapterProvenance Provenance { get; }

    internal IncrementalTrainingParentAdapterCheckpoint(
        Stream callerOwnedStream,
        ModelAdapterProvenance provenance)
    {
        ArgumentNullException.ThrowIfNull(callerOwnedStream);
        ArgumentNullException.ThrowIfNull(provenance);
        if (!callerOwnedStream.CanRead)
        {
            throw new ArgumentException(
                "Adapter checkpoint stream must be readable.",
                nameof(callerOwnedStream));
        }

        Provenance = SnapshotProvenance(provenance);
        _artifactBytes = CaptureBounded(callerOwnedStream);

        using (var validationStream = CreateReadStream(_artifactBytes))
            LlmModel.ValidateAdapterCheckpointArtifact(validationStream);

        using var hashStream = CreateReadStream(_artifactBytes);
        var capturedSha256 = TrainingSourceProvenance.Sha256(hashStream);
        if (!StringComparer.Ordinal.Equals(
                capturedSha256,
                Provenance.AdapterSha256))
        {
            throw new IncrementalTrainingCheckpointHashMismatchException();
        }
    }

    internal Stream OpenRead()
        => CreateReadStream(_artifactBytes);

    private static byte[] CaptureBounded(Stream callerOwnedStream)
    {
        if (callerOwnedStream.CanSeek)
            callerOwnedStream.Position = 0;

        using var captured = new MemoryStream();
        var buffer = new byte[64 * 1024];
        long total = 0;
        while (true)
        {
            var remaining = MaximumArtifactBytes - total;
            var maximumRead = (int)Math.Min(buffer.Length, remaining + 1);
            var read = callerOwnedStream.Read(buffer, 0, maximumRead);
            if (read == 0)
                break;
            if (read > remaining)
                throw new InvalidDataException("ADAPTER_CHECKPOINT_SIZE_INVALID");

            captured.Write(buffer, 0, read);
            total += read;
        }

        if (total == 0)
            throw new InvalidDataException("ADAPTER_CHECKPOINT_SIZE_INVALID");
        return captured.ToArray();
    }

    private static MemoryStream CreateReadStream(byte[] artifactBytes)
        => new(
            artifactBytes,
            index: 0,
            count: artifactBytes.Length,
            writable: false,
            publiclyVisible: false);

    private static ModelAdapterProvenance SnapshotProvenance(
        ModelAdapterProvenance provenance)
    {
        if (provenance.TrainingSources is null
            || provenance.TrainingSources.SourceIds is null
            || provenance.Model is null
            || provenance.Lora is null
            || provenance.Lora.OrderedTargetModules is null)
        {
            throw new InvalidDataException("ADAPTER_PROVENANCE_INVALID");
        }

        return provenance with
        {
            TrainingSources = provenance.TrainingSources with
            {
                SourceIds = Array.AsReadOnly(
                    provenance.TrainingSources.SourceIds.ToArray()),
            },
            Model = provenance.Model with { },
            Lora = provenance.Lora with
            {
                OrderedTargetModules = Array.AsReadOnly(
                    provenance.Lora.OrderedTargetModules.ToArray()),
            },
        };
    }
}

internal sealed class IncrementalTrainingCheckpointHashMismatchException
    : Exception
{
}

/// <summary>
/// Builds an isolated incremental-training graph from freshly opened streams.
/// Each stream factory is invoked only when its artifact is needed, and every
/// returned stream is disposed before this method returns.
/// </summary>
internal static class IncrementalTrainingSessionBuilder
{
    internal const long MaximumBaseCheckpointBytes =
        16L * 1024 * 1024 * 1024;
    internal const long MaximumTokenizerBytes = 512L * 1024 * 1024;

    internal static OperationResult<IncrementalTrainingSession> Build(
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        Func<Stream> openBaseCheckpoint,
        Func<Stream> openTokenizer,
        IncrementalTrainingParentAdapterCheckpoint? parentAdapterCheckpoint,
        CancellationToken cancellationToken = default,
        IncrementalTrainingCheckpointStartMetadata? checkpointStart = null,
        LoraConfig? checkpointAdapterConfig = null,
        SupervisedOnlyContinuationCheckpoint? supervisedOnlyContinuation = null,
        LoraPairRandomSeedAuthority? supervisedAdapterSeedAuthority = null)
    {
        ArgumentNullException.ThrowIfNull(modelConfig);
        ArgumentNullException.ThrowIfNull(trainingConfig);
        ArgumentNullException.ThrowIfNull(openBaseCheckpoint);
        ArgumentNullException.ThrowIfNull(openTokenizer);
        var sftSeedAuthority = checkpointStart?.Source == IncrementalTrainingCheckpointStartSource.SupervisedContinuation
            ? supervisedAdapterSeedAuthority : null;

        cancellationToken.ThrowIfCancellationRequested();
        using var baseCheckpointStream = openBaseCheckpoint();
        RequireReadableSeekableBounded(
            baseCheckpointStream,
            MaximumBaseCheckpointBytes,
            "BASE_CHECKPOINT_INVALID");

        cancellationToken.ThrowIfCancellationRequested();
        baseCheckpointStream.Position = 0;
        var baseCheckpointSha256 =
            TrainingSourceProvenance.Sha256(baseCheckpointStream);
        cancellationToken.ThrowIfCancellationRequested();
        baseCheckpointStream.Position = 0;
        var model = new LlmModel(modelConfig);
        try
        {
            model.LoadCheckpoint(baseCheckpointStream);
        }
        catch (Exception exception)
            when (CanRetryRepositoryCheckpointWithAdapterTopology(
                exception,
                checkpointStart,
                checkpointAdapterConfig))
        {
            baseCheckpointStream.Position = 0;
            var adapterAwareModel = new LlmModel(modelConfig);
            _ = sftSeedAuthority is null
                ? LoraApplicator.Apply(adapterAwareModel, checkpointAdapterConfig!)
                : LoraApplicator.ApplySeeded(adapterAwareModel, checkpointAdapterConfig!,
                    sftSeedAuthority.RootInitializationSeed, sftSeedAuthority.PolicyDropoutStreamDomain);
            adapterAwareModel.LoadCheckpoint(baseCheckpointStream);
            model = adapterAwareModel;
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var tokenizerStream = openTokenizer();
        RequireReadableSeekableBounded(
            tokenizerStream,
            MaximumTokenizerBytes,
            "TOKENIZER_CHECKPOINT_INVALID");

        cancellationToken.ThrowIfCancellationRequested();
        tokenizerStream.Position = 0;
        var tokenizerSha256 =
            TrainingSourceProvenance.Sha256(tokenizerStream);
        cancellationToken.ThrowIfCancellationRequested();
        tokenizerStream.Position = 0;
        var tokenizer = BpeTokenizer.Load(tokenizerStream);
        if (tokenizer.VocabSize < 256
            || tokenizer.VocabSize > modelConfig.VocabSize)
        {
            return OperationResult<IncrementalTrainingSession>.Fail(
                "The tokenizer vocabulary exceeds the model vocabulary.",
                "TRAINING_SESSION_CREATION_FAILED");
        }

        cancellationToken.ThrowIfCancellationRequested();
        // A one-example incremental call must have a non-zero first step.
        var perCallConfig = trainingConfig with { WarmupSteps = 0 };
        var trainer = new Trainer(perCallConfig);
        // A fresh session still starts a new AdamW. A continuation may then
        // import saved moments into this same optimizer, after the checkpoint
        // parameters already exist. There is no second optimizer.
        var optimizer = new AdamW(weightDecay: perCallConfig.WeightDecay);
        // The session owns that optimizer and the model just loaded above.
        var session = new IncrementalTrainingSession(
            model,
            tokenizer,
            trainer,
            optimizer,
            parentAdapterCheckpoint,
            baseCheckpointSha256,
            tokenizerSha256,
            TrainingSourceProvenance.Identify(modelConfig),
            checkpointStart)
        {
            SupervisedAdapterSeedAuthority = sftSeedAuthority,
        };
        // No saved optimizer state: keep the new AdamW and its empty moments.
        if (supervisedOnlyContinuation is null)
        {
            return OperationResult<IncrementalTrainingSession>.Ok(session);
        }

        // Compatible SupervisedOnly state replaces the empty moments. A bad
        // key, a non-finite moment, or a negative second moment is refused
        // before those empty moments are replaced, and this method then
        // returns the refusal instead of a fresh optimizer.
        var imported = session.ImportSupervisedOnlyContinuation(
            supervisedOnlyContinuation);
        // The refusal code is AdamW's own code when the payload is incompatible.
        if (!imported.IsSuccess)
        {
            return imported.MapError<IncrementalTrainingSession>();
        }

        // The new session now holds the saved step and the saved moment values.
        return OperationResult<IncrementalTrainingSession>.Ok(session);
    }

    private static void RequireReadableSeekableBounded(
        Stream stream,
        long maximumBytes,
        string errorCode)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead
            || !stream.CanSeek
            || stream.Length <= 0
            || stream.Length > maximumBytes)
        {
            throw new InvalidDataException(errorCode);
        }
    }

    private static bool CanRetryRepositoryCheckpointWithAdapterTopology(
        Exception exception,
        IncrementalTrainingCheckpointStartMetadata? checkpointStart,
        LoraConfig? checkpointAdapterConfig)
        // WHY: repository-owned child checkpoints are full model artifacts.
        // After an incremental LoRA update, those bytes legitimately contain
        // adapter records; a fresh model must attach the same topology before
        // parsing them. Cold starts and legacy base checkpoints stay on the
        // plain base-model load path.
        // The third kind of initialisation reads the same full bytes of the published
        // parent, so it needs the same attempt with the adapter topology.
        // The former two source values keep their behaviour.
        => (checkpointStart?.Source
                == IncrementalTrainingCheckpointStartSource
                    .RepositoryOwnedModelCheckpoint
            || checkpointStart?.Source
                == IncrementalTrainingCheckpointStartSource
                    .SupervisedContinuation)
           && checkpointAdapterConfig is not null
           && LlmModel.IsCheckpointParameterCountMismatch(exception);
}

/// <summary>
/// Creates isolated sessions from immutable on-disk base artifacts and the
/// registry's optional current adapter for the requested domain.
/// </summary>
public sealed class CheckpointBackedIncrementalTrainingSessionFactory
    : IIncrementalTrainingSessionFactory
{
    private readonly ModelConfig _modelConfig;
    private readonly string _baseCheckpointPath;
    private readonly string _tokenizerPath;
    private readonly IDomainModelRegistry _registry;
    private readonly TrainingConfig _trainingConfig;
    private readonly Action<FileStream, string>? _afterParentAdapterOpenForTesting;
    private readonly Action<FileStream, string>? _afterParentAdapterCaptureForTesting;

    public CheckpointBackedIncrementalTrainingSessionFactory(
        ModelConfig modelConfig,
        string baseCheckpointPath,
        string tokenizerPath,
        IDomainModelRegistry registry,
        TrainingConfig trainingConfig)
        : this(
            modelConfig,
            baseCheckpointPath,
            tokenizerPath,
            registry,
            trainingConfig,
            afterParentAdapterOpenForTesting: null,
            afterParentAdapterCaptureForTesting: null)
    {
    }

    internal CheckpointBackedIncrementalTrainingSessionFactory(
        ModelConfig modelConfig,
        string baseCheckpointPath,
        string tokenizerPath,
        IDomainModelRegistry registry,
        TrainingConfig trainingConfig,
        Action<FileStream, string>? afterParentAdapterOpenForTesting,
        Action<FileStream, string>? afterParentAdapterCaptureForTesting = null)
    {
        _modelConfig = modelConfig
            ?? throw new ArgumentNullException(nameof(modelConfig));
        _baseCheckpointPath = baseCheckpointPath
            ?? throw new ArgumentNullException(nameof(baseCheckpointPath));
        _tokenizerPath = tokenizerPath
            ?? throw new ArgumentNullException(nameof(tokenizerPath));
        _registry = registry
            ?? throw new ArgumentNullException(nameof(registry));
        _trainingConfig = trainingConfig
            ?? throw new ArgumentNullException(nameof(trainingConfig));
        _afterParentAdapterOpenForTesting = afterParentAdapterOpenForTesting;
        _afterParentAdapterCaptureForTesting =
            afterParentAdapterCaptureForTesting;
    }

    public OperationResult<IncrementalTrainingSession> Create(string domain)
        // A caller with no saved optimizer state still gets a new AdamW.
        => CreateSession(domain, supervisedOnlyContinuation: null);

    public OperationResult<IncrementalTrainingSession> Create(
        string domain,
        SupervisedOnlyContinuationCheckpoint supervisedOnlyContinuation)
    {
        // A continuation open requires the saved state. Null is not that state.
        if (supervisedOnlyContinuation is null)
        {
            return OperationResult<IncrementalTrainingSession>.Fail(
                "Supervised-only continuation is missing.",
                SupervisedOnlyContinuationCheckpoint.CheckpointInvalidCode);
        }

        // The same factory path imports the saved moments after the model loads.
        return CreateSession(domain, supervisedOnlyContinuation);
    }

    private OperationResult<IncrementalTrainingSession> CreateSession(
        string domain,
        SupervisedOnlyContinuationCheckpoint? supervisedOnlyContinuation)
    {
        if (!File.Exists(_baseCheckpointPath))
        {
            return OperationResult<IncrementalTrainingSession>.Fail(
                "The configured base checkpoint was not found.",
                "BASE_CHECKPOINT_NOT_FOUND");
        }

        if (!File.Exists(_tokenizerPath))
        {
            return OperationResult<IncrementalTrainingSession>.Fail(
                "The configured tokenizer checkpoint was not found.",
                "TOKENIZER_CHECKPOINT_NOT_FOUND");
        }

        try
        {
            var adapterResult = _registry.GetAdapter(domain);
            if (!adapterResult.IsSuccess)
            {
                return OperationResult<IncrementalTrainingSession>.Fail(
                    adapterResult.ErrorMessage,
                    adapterResult.ErrorCode);
            }

            IncrementalTrainingParentAdapterCheckpoint? parentAdapterCheckpoint = null;
            if (adapterResult.Value is { } parentAdapter)
            {
                if (!StringComparer.Ordinal.Equals(parentAdapter.Domain, domain))
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "Registered adapter domain does not match the requested domain.",
                        "ADAPTER_DOMAIN_MISMATCH");
                }

                if (string.IsNullOrWhiteSpace(parentAdapter.AdapterPath)
                    || !Path.IsPathFullyQualified(parentAdapter.AdapterPath))
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "Adapter path must be fully qualified.",
                        "ADAPTER_PATH_NOT_ABSOLUTE");
                }

                string parentAdapterPath;
                try
                {
                    parentAdapterPath = RequireCanonicalPathSpelling(
                        parentAdapter.AdapterPath);
                }
                catch (Exception exception)
                    when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "Adapter path must be a valid fully-qualified path.",
                        "ADAPTER_PATH_NOT_ABSOLUTE");
                }

                if (parentAdapter.Provenance is null)
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "The parent adapter has no durable training provenance.",
                        "ADAPTER_PROVENANCE_REQUIRED");
                }

                FileStream parentStream;
                try
                {
                    ValidateNonReparseParentAncestry(parentAdapterPath);
                    parentStream = OpenParentAdapterRead(parentAdapterPath);
                }
                catch (Exception exception)
                    when ((exception is FileNotFoundException or DirectoryNotFoundException)
                          && SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "Adapter checkpoint was not found.",
                        "ADAPTER_CHECKPOINT_NOT_FOUND");
                }
                catch (Exception exception)
                    when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "Adapter checkpoint is invalid.",
                        "ADAPTER_CHECKPOINT_INVALID");
                }

                try
                {
                    using (parentStream)
                    {
                        _afterParentAdapterOpenForTesting?.Invoke(
                            parentStream,
                            parentAdapterPath);
                        var openedIdentity = ValidateOpenedParentAdapter(
                            parentStream,
                            parentAdapterPath);
                        IncrementalTrainingParentAdapterCheckpoint capturedCheckpoint;
                        try
                        {
                            capturedCheckpoint =
                                new IncrementalTrainingParentAdapterCheckpoint(
                                    parentStream,
                                    parentAdapter.Provenance);
                        }
                        catch (Exception captureException)
                        {
                            if (!SnapshotExceptionGraphClassifier.IsNonFatal(
                                    captureException))
                            {
                                throw;
                            }

                            _ = ValidateOpenedParentAdapter(
                                parentStream,
                                parentAdapterPath,
                                openedIdentity);
                            throw;
                        }

                        _afterParentAdapterCaptureForTesting?.Invoke(
                            parentStream,
                            parentAdapterPath);
                        _ = ValidateOpenedParentAdapter(
                            parentStream,
                            parentAdapterPath,
                            openedIdentity);
                        parentAdapterCheckpoint = capturedCheckpoint;
                    }
                }
                catch (IncrementalTrainingCheckpointHashMismatchException)
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "The parent adapter bytes do not match registered provenance.",
                        "ADAPTER_PROVENANCE_MISMATCH");
                }
                catch (Exception exception)
                    when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
                {
                    return OperationResult<IncrementalTrainingSession>.Fail(
                        "Adapter checkpoint is invalid.",
                        "ADAPTER_CHECKPOINT_INVALID");
                }
            }

            return IncrementalTrainingSessionBuilder.Build(
                _modelConfig,
                _trainingConfig,
                () => OpenRead(_baseCheckpointPath),
                () => OpenRead(_tokenizerPath),
                parentAdapterCheckpoint,
                supervisedOnlyContinuation: supervisedOnlyContinuation);
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            return OperationResult<IncrementalTrainingSession>.Fail(
                "The incremental training session could not be created.",
                "TRAINING_SESSION_CREATION_FAILED");
        }
    }

    private static FileStream OpenRead(string path)
        => new(
            TrainingSourceProvenance.RequireCanonicalRegularFilePath(path),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.SequentialScan);

    private static string RequireCanonicalPathSpelling(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!string.Equals(
                path,
                fullPath,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("Artifact path must be canonical.");
        }

        return fullPath;
    }

    private static FileStream OpenParentAdapterRead(string path)
    {
        SafeFileHandle ownedHandle;
        if (OperatingSystem.IsWindows())
        {
            ownedHandle = OpenParentAdapterWindows(path);
        }
        else if (OperatingSystem.IsLinux())
        {
            ownedHandle = OpenParentAdapterLinux(path);
        }
        else
        {
            throw new PlatformNotSupportedException(
                "Adapter checkpoint native open is unsupported.");
        }

        try
        {
            return new FileStream(
                ownedHandle,
                FileAccess.Read,
                bufferSize: 64 * 1024,
                isAsync: false);
        }
        catch
        {
            ownedHandle.Dispose();
            throw;
        }
    }

    private static SafeFileHandle OpenParentAdapterWindows(string path)
    {
        const uint genericRead = 0x8000_0000;
        const uint shareRead = 0x0000_0001;
        const uint shareDelete = 0x0000_0004;
        const uint openExisting = 3;
        const uint fileFlagOpenReparsePoint = 0x0020_0000;
        _ = NormalizeWindowsIdentityPath(path);
        var handle = CreateFileWindows(
            path,
            genericRead,
            shareRead | shareDelete,
            IntPtr.Zero,
            openExisting,
            fileFlagOpenReparsePoint,
            IntPtr.Zero);
        if (!handle.IsInvalid)
            return handle;

        var error = Marshal.GetLastPInvokeError();
        handle.Dispose();
        if (error is 2 or 3)
        {
            throw new FileNotFoundException(
                "The parent adapter checkpoint was not found.",
                path);
        }

        throw new InvalidDataException(
            $"The parent adapter native open failed with Win32 error {error}.");
    }

    private static SafeFileHandle OpenParentAdapterLinux(string path)
    {
        const int openReadOnly = 0;
        const int openNonBlocking = 0x0000_0800;
        const int openNoFollow = 0x0002_0000;
        const int openCloseOnExec = 0x0008_0000;
        var descriptor = OpenLinux(
            path,
            openReadOnly | openNonBlocking | openNoFollow | openCloseOnExec);
        if (descriptor >= 0)
        {
            return new SafeFileHandle(
                new IntPtr(descriptor),
                ownsHandle: true);
        }

        var error = Marshal.GetLastPInvokeError();
        if (error == 2)
        {
            throw new FileNotFoundException(
                "The parent adapter checkpoint was not found.",
                path);
        }

        throw new InvalidDataException(
            $"The parent adapter native open failed with errno {error}.");
    }

    private static OpenedParentAdapterIdentity ValidateOpenedParentAdapter(
        FileStream stream,
        string expectedPath,
        OpenedParentAdapterIdentity? expectedIdentity = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (stream.SafeFileHandle.IsInvalid || stream.SafeFileHandle.IsClosed)
            throw new InvalidDataException("Adapter checkpoint handle is invalid.");

        ValidateNonReparseParentAncestry(expectedPath);
        var identity = OperatingSystem.IsWindows()
            ? ValidateOpenedParentAdapterWindows(stream.SafeFileHandle, expectedPath)
            : OperatingSystem.IsLinux()
                ? ValidateOpenedParentAdapterLinux(stream.SafeFileHandle, expectedPath)
                : throw new PlatformNotSupportedException(
                    "Adapter checkpoint identity validation is unsupported.");
        if (expectedIdentity is { } requiredIdentity
            && identity != requiredIdentity)
        {
            throw new InvalidDataException(
                "Adapter checkpoint identity changed during capture.");
        }

        return identity;
    }

    private static OpenedParentAdapterIdentity ValidateOpenedParentAdapterWindows(
        SafeFileHandle handle,
        string expectedPath)
    {
        const uint fileTypeDisk = 0x0001;
        const uint fileAttributeDirectory = 0x0010;
        const uint fileAttributeReparsePoint = 0x0400;
        if (GetFileTypeWindows(handle) != fileTypeDisk
            || !GetFileInformationByHandleExWindows(
                handle,
                FileInfoByHandleClass.FileAttributeTagInfo,
                out FileAttributeTagInformation attributes,
                (uint)Marshal.SizeOf<FileAttributeTagInformation>())
            || (attributes.FileAttributes
                & (fileAttributeDirectory | fileAttributeReparsePoint)) != 0
            || !GetFileInformationByHandleExWindows(
                handle,
                FileInfoByHandleClass.FileStandardInfo,
                out FileStandardInformation standard,
                (uint)Marshal.SizeOf<FileStandardInformation>())
            || standard.EndOfFile <= 0
            || standard.EndOfFile
                > IncrementalTrainingParentAdapterCheckpoint.MaximumArtifactBytes
            || standard.DeletePending != 0
            || standard.Directory != 0
            || standard.NumberOfLinks != 1
            || !GetFileInformationByHandleExWindows(
                handle,
                FileInfoByHandleClass.FileIdInfo,
                out FileIdInformation identity,
                (uint)Marshal.SizeOf<FileIdInformation>())
            || identity.VolumeSerialNumber == 0
            || identity.FileId.Low == 0 && identity.FileId.High == 0)
        {
            throw new InvalidDataException(
                "Adapter checkpoint is not a stable regular file.");
        }

        var openedPath = ResolveOpenedAdapterArtifactPathWindows(
            handle,
            expectedPath);
        if (!PathsEqual(openedPath, expectedPath))
        {
            throw new InvalidDataException(
                "Adapter checkpoint name changed during capture.");
        }

        return new OpenedParentAdapterIdentity(
            identity.VolumeSerialNumber,
            identity.FileId.Low,
            identity.FileId.High,
            standard.NumberOfLinks,
            checked((ulong)standard.EndOfFile));
    }

    private static OpenedParentAdapterIdentity ValidateOpenedParentAdapterLinux(
        SafeFileHandle handle,
        string expectedPath)
    {
        const int atFileDescriptorWorkingDirectory = -100;
        const int atSymlinkNoFollow = 0x100;
        const int atEmptyPath = 0x1000;
        const uint statxBasicStats = 0x07ff;
        const uint requiredMask = 0x0307;
        const ushort fileTypeMask = 0xf000;
        const ushort regularFile = 0x8000;
        ValidateLinuxStatxAbi();
        var descriptorValue = handle.DangerousGetHandle().ToInt64();
        if (descriptorValue < 0 || descriptorValue > int.MaxValue
            || StatxLinux(
                checked((int)descriptorValue),
                string.Empty,
                atEmptyPath,
                statxBasicStats,
                out var opened) != 0
            || StatxLinux(
                atFileDescriptorWorkingDirectory,
                expectedPath,
                atSymlinkNoFollow,
                statxBasicStats,
                out var current) != 0
            || (opened.Mask & requiredMask) != requiredMask
            || (current.Mask & requiredMask) != requiredMask
            || (opened.Mode & fileTypeMask) != regularFile
            || (current.Mode & fileTypeMask) != regularFile
            || opened.LinkCount != 1
            || current.LinkCount != 1
            || opened.Size == 0
            || opened.Size
                > (ulong)IncrementalTrainingParentAdapterCheckpoint.MaximumArtifactBytes
            || current.Size != opened.Size
            || opened.DeviceMajor != current.DeviceMajor
            || opened.DeviceMinor != current.DeviceMinor
            || opened.Inode != current.Inode)
        {
            throw new InvalidDataException(
                "Adapter checkpoint is not the stable named regular file.");
        }

        var openedPath = ResolveOpenedAdapterArtifactPathLinux(
            checked((int)descriptorValue));
        if (!PathsEqual(openedPath, expectedPath))
        {
            throw new InvalidDataException(
                "Adapter checkpoint name changed during capture.");
        }

        return new OpenedParentAdapterIdentity(
            ((ulong)opened.DeviceMajor << 32) | opened.DeviceMinor,
            opened.Inode,
            0,
            opened.LinkCount,
            opened.Size);
    }

    private static string ResolveOpenedAdapterArtifactPathWindows(
        SafeFileHandle handle,
        string expectedPath)
    {
        const int maximumPathCharacters = 32 * 1024;
        const uint volumeNameDos = 0;
        const uint volumeNameGuid = 1;
        var flags = IsExtendedVolumeGuidPath(expectedPath)
            ? volumeNameGuid
            : volumeNameDos;
        var capacity = 512;
        while (capacity <= maximumPathCharacters)
        {
            var buffer = new StringBuilder(capacity);
            var length = GetFinalPathNameByHandleWindows(
                handle,
                buffer,
                (uint)buffer.Capacity,
                flags);
            if (length == 0)
                break;
            if (length < buffer.Capacity)
                return buffer.ToString();

            if (length >= maximumPathCharacters)
                break;
            capacity = checked((int)length + 1);
        }

        throw new InvalidDataException(
            "Adapter checkpoint opened path is unavailable.");
    }

    private static string ResolveOpenedAdapterArtifactPathLinux(int descriptor)
    {
        const int maximumPathBytes = 64 * 1024;
        var descriptorPath = "/proc/self/fd/"
            + descriptor.ToString(CultureInfo.InvariantCulture);
        var capacity = 256;
        while (capacity <= maximumPathBytes)
        {
            var buffer = new byte[capacity];
            var read = ReadLinkLinux(
                descriptorPath,
                buffer,
                (nuint)buffer.Length);
            if (read < 0)
                break;
            if (read < buffer.Length)
            {
                var path = Encoding.UTF8.GetString(buffer, 0, checked((int)read));
                if (!Path.IsPathFullyQualified(path)
                    || path.EndsWith(" (deleted)", StringComparison.Ordinal))
                {
                    break;
                }

                return Path.GetFullPath(path);
            }

            capacity = checked(capacity * 2);
        }

        throw new InvalidDataException(
            "Adapter checkpoint opened path is unavailable.");
    }

    private static void ValidateNonReparseParentAncestry(string path)
    {
        for (var directory = new FileInfo(path).Directory;
             directory is not null;
             directory = directory.Parent)
        {
            var attributes = File.GetAttributes(directory.FullName);
            if ((attributes & FileAttributes.Directory) == 0
                || (attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(
                    "Adapter checkpoint ancestry is not stable.");
            }
        }
    }

    private static bool PathsEqual(string first, string second)
        => OperatingSystem.IsWindows()
            ? string.Equals(
                NormalizeWindowsIdentityPath(first),
                NormalizeWindowsIdentityPath(second),
                StringComparison.Ordinal)
            : string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)),
                StringComparison.Ordinal);

    // The comparison boundary intentionally preserves component casing. Windows
    // namespace aliases are canonicalized, but a case-only name exchange fails
    // closed under the resulting Ordinal comparison.
    private static string NormalizeWindowsIdentityPath(string path)
    {
        const string extendedPrefix = @"\\?\";
        const string extendedUncPrefix = @"\\?\UNC\";
        const string devicePrefix = @"\\.\";
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string normalized;
        if (path.StartsWith(extendedUncPrefix, StringComparison.OrdinalIgnoreCase))
        {
            normalized = @"\\" + path[extendedUncPrefix.Length..];
        }
        else if (IsExtendedVolumeGuidPath(path))
        {
            var closeBrace = path.IndexOf('}', extendedPrefix.Length);
            var guidText = path.Substring(
                extendedPrefix.Length + "Volume{".Length,
                closeBrace - extendedPrefix.Length - "Volume{".Length);
            if (!Guid.TryParse(guidText, out var volumeGuid))
                throw new InvalidDataException("Windows volume GUID path is invalid.");
            normalized = string.Concat(
                @"\\?\Volume{",
                volumeGuid.ToString("D").ToUpperInvariant(),
                "}",
                path[(closeBrace + 1)..]);
        }
        else if (path.StartsWith(extendedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var withoutPrefix = path[extendedPrefix.Length..];
            if (!IsWindowsDriveAbsolutePath(withoutPrefix))
            {
                throw new InvalidDataException(
                    "Windows extended path namespace is unsupported.");
            }

            normalized = withoutPrefix;
        }
        else
        {
            if (path.StartsWith(devicePrefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Windows device paths are unsupported.");
            normalized = path;
        }

        var fullPath = Path.GetFullPath(normalized);
        if (!IsExtendedVolumeGuidPath(fullPath)
            && !IsWindowsDriveAbsolutePath(fullPath)
            && !IsWindowsUncAbsolutePath(fullPath))
        {
            throw new InvalidDataException("Windows artifact path namespace is invalid.");
        }

        if (IsWindowsDriveAbsolutePath(fullPath))
        {
            fullPath = char.ToUpperInvariant(fullPath[0]) + fullPath[1..];
        }

        var root = Path.GetPathRoot(fullPath);
        return string.Equals(fullPath, root, StringComparison.Ordinal)
            ? fullPath
            : Path.TrimEndingDirectorySeparator(fullPath);
    }

    private static bool IsExtendedVolumeGuidPath(string path)
    {
        const string prefix = @"\\?\Volume{";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return false;
        var closeBrace = path.IndexOf('}', prefix.Length);
        return closeBrace > prefix.Length
               && closeBrace + 1 < path.Length
               && path[closeBrace + 1] == '\\'
               && Guid.TryParse(
                   path.Substring(prefix.Length, closeBrace - prefix.Length),
                   out _);
    }

    private static bool IsWindowsDriveAbsolutePath(string path)
        => path.Length >= 3
           && char.IsAsciiLetter(path[0])
           && path[1] == ':'
           && path[2] == '\\';

    private static bool IsWindowsUncAbsolutePath(string path)
    {
        if (!path.StartsWith(@"\\", StringComparison.Ordinal)
            || path.StartsWith(@"\\?\", StringComparison.Ordinal)
            || path.StartsWith(@"\\.\", StringComparison.Ordinal))
        {
            return false;
        }

        var serverEnd = path.IndexOf('\\', 2);
        return serverEnd > 2
               && serverEnd + 1 < path.Length
               && path.IndexOf('\\', serverEnd + 1) > serverEnd + 1;
    }

    private static void ValidateLinuxStatxAbi()
    {
        if (Marshal.SizeOf<LinuxStatx>() != 256
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.Mask)).ToInt32() != 0
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.LinkCount)).ToInt32() != 16
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.Mode)).ToInt32() != 28
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.Inode)).ToInt32() != 32
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.Size)).ToInt32() != 40
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.DeviceMajor)).ToInt32() != 136
            || Marshal.OffsetOf<LinuxStatx>(nameof(LinuxStatx.DeviceMinor)).ToInt32() != 140)
        {
            throw new InvalidDataException("Linux statx ABI layout is unavailable.");
        }
    }

    private readonly record struct OpenedParentAdapterIdentity(
        ulong DeviceOrVolume,
        ulong FileIdLow,
        ulong FileIdHigh,
        uint LinkCount,
        ulong Length);

    private enum FileInfoByHandleClass
    {
        FileStandardInfo = 1,
        FileAttributeTagInfo = 9,
        FileIdInfo = 18,
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileAttributeTagInformation
    {
        internal uint FileAttributes;
        internal uint ReparseTag;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileStandardInformation
    {
        internal long AllocationSize;
        internal long EndOfFile;
        internal uint NumberOfLinks;
        internal byte DeletePending;
        internal byte Directory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileId128
    {
        internal ulong Low;
        internal ulong High;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileIdInformation
    {
        internal ulong VolumeSerialNumber;
        internal FileId128 FileId;
    }

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct LinuxStatx
    {
        [FieldOffset(0)] internal uint Mask;
        [FieldOffset(16)] internal uint LinkCount;
        [FieldOffset(28)] internal ushort Mode;
        [FieldOffset(32)] internal ulong Inode;
        [FieldOffset(40)] internal ulong Size;
        [FieldOffset(136)] internal uint DeviceMajor;
        [FieldOffset(140)] internal uint DeviceMinor;
    }

    [DllImport(
        "kernel32.dll",
        EntryPoint = "CreateFileW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern SafeFileHandle CreateFileWindows(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("kernel32.dll", EntryPoint = "GetFileType", SetLastError = true)]
    private static extern uint GetFileTypeWindows(SafeFileHandle file);

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int OpenLinux(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags);

    [DllImport(
        "kernel32.dll",
        EntryPoint = "GetFileInformationByHandleEx",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleExWindows(
        SafeFileHandle file,
        FileInfoByHandleClass fileInformationClass,
        out FileAttributeTagInformation fileInformation,
        uint bufferSize);

    [DllImport(
        "kernel32.dll",
        EntryPoint = "GetFileInformationByHandleEx",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleExWindows(
        SafeFileHandle file,
        FileInfoByHandleClass fileInformationClass,
        out FileStandardInformation fileInformation,
        uint bufferSize);

    [DllImport(
        "kernel32.dll",
        EntryPoint = "GetFileInformationByHandleEx",
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleExWindows(
        SafeFileHandle file,
        FileInfoByHandleClass fileInformationClass,
        out FileIdInformation fileInformation,
        uint bufferSize);

    [DllImport(
        "kernel32.dll",
        EntryPoint = "GetFinalPathNameByHandleW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleWindows(
        SafeFileHandle file,
        [Out] StringBuilder path,
        uint pathCapacity,
        uint flags);

    [DllImport("libc", EntryPoint = "statx", SetLastError = true)]
    private static extern int StatxLinux(
        int directoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags,
        uint mask,
        out LinuxStatx buffer);

    [DllImport("libc", EntryPoint = "readlink", SetLastError = true)]
    private static extern nint ReadLinkLinux(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        byte[] buffer,
        nuint bufferSize);
}
