// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using ContinuousLearning;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the supervised training continuation descriptor as a
// kind of initialisation of an incremental training session of its own, about a separate builder of the start
// request and about the order of resumption.
//
// The positive case: the descriptor is assembled by the real request builder from
// a real grant of the configuration owner, the session accepts it as its own kind
// of initialisation, and the resumption passes five steps in the required order.
//
// The seam: the bytes of the optimizer state are given by a live optimizer after one
// real step through the existing portable state export; the key names
// are taken from the state itself; the fingerprint of the lesson set manifest is given by a real
// sealing of real lesson rows; the bytes of the continuation descriptor are made by its
// own canonical serializer; the reverse acceptance of the state is checked by
// the real existing atomic import on a second, clean optimizer.
//
// The order: the session assembly does not import the moments. Before the final attachment
// of the adapters the resumption refuses with a named code, the optimizer step
// stays the original one, and fresh moments do not become a substitute. The bindings are built
// and checked BEFORE the import, the random number generator is restored AFTER
// the import and before the first training call.
//
// The discriminating negative cases: an absent continuation configuration,
// unattached bindings and a foreign kind of work in the grant refuse with their own
// named codes with zero training updates.
//
// The boundary of honesty: there are zero training updates of the model here, zero forward and backward
// passes. The supervised-only training path does not become end-to-end
// by this slice.
public sealed class SupervisedContinuationSessionDescriptorTests
{
    // The domain of the continuation: it is also a path segment and the domain of each lesson row.
    private const string Domain = "csharp-code-documentation";

    // The design pattern as a part of the path.
    private const string DesignPattern = "learning-unit";

    // The model identity as a part of the path.
    private const string ModelId = "rp01-csharp-small";

    // The model version as a part of the path.
    private const string ModelVersion = "v1";

    // The version of the lesson set as a path segment.
    private const string DatasetVersion = "v1";

    [Fact]
    public void SupervisedContinuationDescriptorImportsOnlyAfterFinalAttachmentAndKeepsStepScalesApart()
    {
        // The repository root is looked for by the same identifying project file
        // that the existing training artifact layout requires.
        var repositoryRoot = FindRepositoryRoot();

        // A small model and a small adapter: there is no training here, what is needed is
        // only real named parameters and real moments.
        var modelConfig = new ModelConfig
        {
            VocabSize = 256,
            ContextLen = 32,
            HiddenDim = 8,
            NumLayers = 1,
            NumHeads = 2,
            NumKvHeads = 1,
            FfnHiddenDim = 16,
        };
        // The adapter is canonicalised by its own owner and not by hand.
        var loraConfig = LoraApplicator.ValidateAndCanonicalize(new LoraConfig
        {
            Rank = 2,
            Alpha = 16f,
            Dropout = 0f,
            TargetModules = ["q_proj", "v_proj"],
        });
        // The training configuration of the run: weight decay zero, norm limit one.
        var trainingConfig = new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = 32,
            MaxLr = 1e-3f,
            MinLr = 1e-3f,
            WarmupSteps = 0,
            TotalSteps = 10,
            GradAccumSteps = 1,
            GradClipNorm = 1f,
            WeightDecay = 0f,
            CheckpointDir = Path.Combine(Path.GetTempPath(), "unused-checkpoints"),
        };

        // The bytes of the base checkpoint: a real model saved by its own
        // writer into memory. Nothing is written to the project's disk.
        var baseCheckpointBytes = SaveCheckpointBytes(new LlmModel(modelConfig));
        // The bytes of the vocabulary: it is built by the same technique as the existing check of
        // the session factory. This is the building of a vocabulary and not a training update of the model.
        var tokenizerBytes = SaveTokenizerBytes();

        // The source model of the state: the adapter is finally attached
        // to it, and it is precisely its parameters that receive real moments.
        var sourceModel = new LlmModel(modelConfig);
        // The parameter names before the adapter is attached.
        var namesBeforeAttachment = CheckpointKeys(sourceModel);
        // The final attachment of the adapter to the source model.
        _ = LoraApplicator.Apply(sourceModel, loraConfig);
        // The names that appeared precisely from the attachment are computed as a difference and
        // not guessed as a string: this way the name of the adapter stays a real one.
        var attachedAdapterKeys = CheckpointKeys(sourceModel)
            .Except(namesBeforeAttachment, StringComparer.Ordinal)
            .ToArray();
        // The attachment must give at least two named parameters.
        Assert.True(attachedAdapterKeys.Length >= 2);

        // Two adapter parameters by their stable names.
        var sourceEntries = sourceModel.GetCheckpointParameterEntries()
            .Where(entry => attachedAdapterKeys
                .Take(2)
                .Contains(entry.Key, StringComparer.Ordinal))
            .ToArray();
        // Exactly two parameters, as the work order requires.
        Assert.Equal(2, sourceEntries.Length);
        // The bindings of the stable names to the parameters of the source model themselves.
        var sourceBindings = sourceEntries
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();

        // A live optimizer with the same settings with which the session assembly creates
        // it: the weight decay is taken from the training configuration of the run.
        var sourceOptimizer = new AdamW(weightDecay: trainingConfig.WeightDecay);
        // One real optimizer step: only after it does it get
        // accumulated estimates and a non-zero step counter.
        RunOneStep(sourceOptimizer, sourceBindings);
        // The existing portable state export: the format is not rewritten here.
        var portableState = sourceOptimizer.ExportPortableState(sourceBindings);
        // The bytes of the optimizer state are the bytes of precisely this export.
        var optimizerStateBytes = portableState.ToBytes();
        // The key names of the descriptor are taken from the state itself and not written next to it.
        var optimizerBindingKeys = portableState.Entries
            .Select(entry => entry.Key)
            .ToArray();
        // The optimizer step after one real step equals one.
        Assert.Equal(1, portableState.Step);
        // There are as many records as there are parameters with an accumulated state.
        Assert.Equal(2, portableState.Entries.Count);

        // The identity of the topology and of the adapter is computed by the existing provenance.
        var topology = TrainingSourceProvenance.Identify(modelConfig);
        var lora = TrainingSourceProvenance.Identify(loraConfig);

        // A real manifest of a sealed lesson set: it is its fingerprint that goes into
        // the continuation record and not an invented string of hexadecimal digits.
        var datasetAddress = RepositoryOwnedSupervisedDatasetManifest
            .CreateDatasetAddress(
                repositoryRoot,
                Domain,
                DesignPattern,
                DatasetVersion);
        Assert.True(datasetAddress.IsSuccess, datasetAddress.ErrorMessage);
        var sealedDataset = RepositoryOwnedSupervisedDatasetManifest.Seal(
            datasetAddress.Value!,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow(
                    "tiny-sft-1",
                    Lesson("a", "bc", "fbe/mc/tiny/row1")),
                new RepositoryOwnedSupervisedLessonRow(
                    "tiny-sft-2",
                    Lesson("a", "de", "fbe/mc/tiny/row2")),
            },
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.True(sealedDataset.IsSuccess, sealedDataset.ErrorMessage);
        var datasetManifestSha256 = sealedDataset.Value!.ManifestSha256;

        // The snapshot of the random number generator is taken from a real model already
        // after the adapter is attached: only then does it have slots.
        var randomState = sourceModel.CaptureRandomState(
            topology.Sha256,
            lora.Sha256,
            randomStateStep: portableState.Step);
        // The bytes of the generator state are presented as they are: the format of these
        // bytes itself belongs to its owner and is not parsed here.
        var randomStateBytes = Utf8Bytes(
            "{\"algorithm\":\"splitmix64/v1\",\"state\":\"17\"}");

        // The fingerprint of the weights of the published parent: it is taken from the same bytes
        // of the base checkpoint that the session will read too.
        var parentWeightsSha256 = Sha256Hex(baseCheckpointBytes);
        // The fingerprint of the parent's vocabulary is from the same vocabulary bytes.
        var tokenizerSha256 = Sha256Hex(tokenizerBytes);

        // The accepted typed continuation record is assembled from ready parts.
        var continuation = RepositoryOwnedSupervisedContinuationState.Create(
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            parentCheckpointStep: 1,
            checkpointStep: 2,
            weightsSha256: parentWeightsSha256,
            optimizerStep: portableState.Step,
            optimizerStateBytes: optimizerStateBytes,
            optimizerSettings: new RepositoryOwnedSupervisedOptimizerSettings(
                learningRate: trainingConfig.MaxLr,
                beta1: 0.9f,
                beta2: 0.95f,
                weightDecay: trainingConfig.WeightDecay,
                epsilon: 1e-8f,
                gradientClipNorm: trainingConfig.GradClipNorm),
            orderedOptimizerBindingKeys: optimizerBindingKeys,
            randomStateBytes: randomStateBytes,
            tokenizerSha256: tokenizerSha256,
            runtimeConfigSha256: Sha256Hex(Utf8Bytes("runtime-config")),
            topology: topology,
            lora: lora,
            sealedDatasetManifestSha256: datasetManifestSha256,
            cursor: 1,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.True(continuation.IsSuccess, continuation.ErrorMessage);

        // A real grant of the configuration owner of its own kind of work.
        var grant = Grant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            datasetManifestSha256,
            parentWeightsSha256,
            tokenizerSha256);

        // A separate builder of the start request: it receives only an already verified
        // grant and permits nothing itself.
        var startRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                grant,
                repositoryRoot,
                DesignPattern,
                ModelId,
                ModelVersion,
                RuntimeCompatibility());
        Assert.True(startRequest.IsSuccess, startRequest.ErrorMessage);
        // The request is named by the domain of the grant, a cold start is forbidden to it, and
        // it does not carry a manifest of a preference pair set: this is not that path.
        Assert.Equal(Domain, startRequest.Value!.DomainSlug);
        Assert.False(startRequest.Value!.ColdStartPolicy.IsAuthorized);
        Assert.Null(startRequest.Value!.CurrentDpoDatasetManifest);
        Assert.Equal(
            SupervisedTargetMode.AllTargets,
            startRequest.Value!.SupervisedTargetMode);

        // The same builder rejects a foreign kind of work with a named admission code:
        // the grant of the first update of a preference transaction will not become a request.
        var foreignKindRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                Grant(
                    "ROOT_B0_FIRST_UPDATE",
                    datasetManifestSha256,
                    parentWeightsSha256,
                    tokenizerSha256),
                repositoryRoot,
                DesignPattern,
                ModelId,
                ModelVersion,
                RuntimeCompatibility());
        Assert.False(foreignKindRequest.IsSuccess);
        Assert.Equal(
            RepositoryOwnedSupervisedTrainingAdmission.AdmissionRequiredCode,
            foreignKindRequest.ErrorCode);

        // An absent grant leaves the path unavailable with its own code.
        var absentGrantRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                grant: null,
                repositoryRoot,
                DesignPattern,
                ModelId,
                ModelVersion,
                RuntimeCompatibility());
        Assert.False(absentGrantRequest.IsSuccess);
        Assert.Equal(
            SupervisedContinuationSessionDescriptor.NotConfiguredCode,
            absentGrantRequest.ErrorCode);

        // The descriptor of the session initialisation: versioned and typed.
        var sessionDescriptor = SupervisedContinuationSessionDescriptor.Create(
            continuation.Value!,
            startRequest.Value!,
            optimizerStateBytes,
            randomStateBytes,
            randomState);
        Assert.True(sessionDescriptor.IsSuccess, sessionDescriptor.ErrorMessage);
        // Its own version name, separate from the version name of the continuation record itself.
        Assert.Equal(
            "xiigen.supervised-continuation-session-descriptor.v1",
            sessionDescriptor.Value!.SchemaVersion);
        Assert.Equal(
            "xiigen.supervised-only-continuation.v1",
            sessionDescriptor.Value!.Continuation.SchemaVersion);

        // Two sessions are created by the session assembly with this kind of initialisation.
        var firstSession = BuildSession(
            modelConfig,
            trainingConfig,
            baseCheckpointBytes,
            tokenizerBytes,
            IncrementalTrainingCheckpointStartMetadata
                .FromSupervisedContinuation(sessionDescriptor.Value!));
        var secondSession = BuildSession(
            modelConfig,
            trainingConfig,
            baseCheckpointBytes,
            tokenizerBytes,
            IncrementalTrainingCheckpointStartMetadata
                .FromSupervisedContinuation(sessionDescriptor.Value!));

        // The session accepts the continuation descriptor as its own kind of initialisation.
        Assert.Equal(
            IncrementalTrainingCheckpointStartSource.SupervisedContinuation,
            firstSession.CheckpointStart!.Source);
        Assert.Same(
            sessionDescriptor.Value!,
            firstSession.CheckpointStart!.SupervisedContinuation);
        // The binding to the parent lives inside the record and not in a second carrier.
        Assert.Null(firstSession.ResumeParentCheckpoint);
        Assert.Null(firstSession.ColdStartCheckpoint);

        // The objects are independent: the model, the trainer and the optimizer of the two sessions are
        // different instances. It is precisely the difference of the references that is asserted.
        Assert.NotSame(firstSession.Model, secondSession.Model);
        Assert.NotSame(firstSession.Trainer, secondSession.Trainer);
        Assert.NotSame(firstSession.Optimizer, secondSession.Optimizer);

        // The assembly did not import the moments: before the final attachment the step of the
        // live optimizer is the original one and it has no accumulated records.
        var beforeAttachment = PortableMetadata(firstSession);
        Assert.Equal(0, beforeAttachment.Step);
        Assert.Empty(beforeAttachment.Entries);

        // Before the final attachment the resumption refuses with a named
        // code: the import does not go before the bindings.
        var tooEarly = firstSession.ResumeSupervisedContinuationAfterFinalAttachment();
        Assert.False(tooEarly.IsSuccess);
        Assert.Equal(
            SupervisedContinuationSessionDescriptor.BindingsNotAttachedCode,
            tooEarly.ErrorCode);
        // The refusal did not replace the moments with fresh ones and did not shift the optimizer step.
        var afterRefusal = PortableMetadata(firstSession);
        Assert.Equal(0, afterRefusal.Step);
        Assert.Empty(afterRefusal.Entries);

        // The final attachment and the loading of the adapters of this session.
        _ = LoraApplicator.Apply(firstSession.Model, loraConfig);

        // Only now does the resumption pass whole.
        var resumed = firstSession.ResumeSupervisedContinuationAfterFinalAttachment();
        Assert.True(resumed.IsSuccess, resumed.ErrorMessage);
        var receipt = resumed.Value!;

        // The order is observable: five steps in the required sequence.
        Assert.Equal(
            new[]
            {
                SupervisedContinuationResumeStep.VerifyPresentedStateBytes,
                SupervisedContinuationResumeStep.VerifyFinalAdapterAttachment,
                SupervisedContinuationResumeStep.BuildAndVerifyOptimizerBindings,
                SupervisedContinuationResumeStep.ImportOptimizerState,
                SupervisedContinuationResumeStep.RestoreRandomState,
            },
            receipt.CompletedSteps);
        // The bindings are built and checked BEFORE the optimizer state is imported.
        Assert.True(
            StepPosition(
                receipt,
                SupervisedContinuationResumeStep.BuildAndVerifyOptimizerBindings)
            < StepPosition(
                receipt,
                SupervisedContinuationResumeStep.ImportOptimizerState));
        // The generator is restored AFTER the import and before the first training call.
        Assert.True(
            StepPosition(
                receipt,
                SupervisedContinuationResumeStep.RestoreRandomState)
            > StepPosition(
                receipt,
                SupervisedContinuationResumeStep.ImportOptimizerState));

        // The names of the bindings checked before the import are the same that the record names.
        Assert.Equal(optimizerBindingKeys, receipt.VerifiedOptimizerBindingKeys);
        // The three parts of the state are compared by the presented bytes.
        Assert.Equal(3, receipt.VerifiedStatePartCount);
        // The step before the import is the original one, after the import it is the transferred value.
        Assert.Equal(0, receipt.OptimizerStepBeforeImport);
        Assert.Equal(portableState.Step, receipt.OptimizerStepAfterImport);
        // As many moment records are accepted as there are in the state.
        Assert.Equal(2, receipt.ImportedOptimizerEntryCount);
        // The generator records are restored by the number of the adapter's slots.
        Assert.Equal(randomState.Entries.Count, receipt.RestoredRandomStateEntryCount);
        // The resumption itself does not train: it has zero training updates.
        Assert.Equal(0, receipt.PerformedSupervisedUpdateCount);

        // The live optimizer of the session now carries the transferred step.
        Assert.Equal(portableState.Step, PortableMetadata(firstSession).Step);

        // The same seam from the other side: the real existing atomic import
        // accepts exactly these bytes on a second, clean optimizer.
        var reopened = AdamWPortableState.Read(optimizerStateBytes);
        Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
        var cleanModel = new LlmModel(modelConfig);
        _ = LoraApplicator.Apply(cleanModel, loraConfig);
        var cleanBindings = cleanModel.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();
        var cleanOptimizer = new AdamW(weightDecay: trainingConfig.WeightDecay);
        var importedOnClean = cleanOptimizer.ImportPortableState(
            cleanBindings,
            reopened.Value!);
        Assert.True(importedOnClean.IsSuccess, importedOnClean.ErrorMessage);
        Assert.Equal(2, importedOnClean.Value);

        // The former kind of session initialisation goes on being accepted as before.
        var legacySession = BuildSession(
            modelConfig,
            trainingConfig,
            baseCheckpointBytes,
            tokenizerBytes,
            IncrementalTrainingCheckpointStartMetadata.FromColdStart(
                "прежний вид инициализации сессии",
                startRequest.Value!));
        Assert.Equal(
            IncrementalTrainingCheckpointStartSource
                .RetainedBaseCheckpointColdStart,
            legacySession.CheckpointStart!.Source);
        Assert.Null(legacySession.CheckpointStart!.SupervisedContinuation);
        Assert.NotNull(legacySession.ColdStartCheckpoint);

        // An absent continuation configuration leaves the path unavailable
        // with a typed refusal: not a single training update and not a single
        // access to the model for training.
        var notConfigured =
            legacySession.ResumeSupervisedContinuationAfterFinalAttachment();
        Assert.False(notConfigured.IsSuccess);
        Assert.Equal(
            SupervisedContinuationSessionDescriptor.NotConfiguredCode,
            notConfigured.ErrorCode);
        // The refusal did not create a partial session and did not replace the moments with fresh ones.
        var legacyMetadata = PortableMetadata(legacySession);
        Assert.Equal(0, legacyMetadata.Step);
        Assert.Empty(legacyMetadata.Entries);

        // The former request constructor with seven values is called as before.
        var sevenArgumentRequest =
            new RepositoryOwnedIncrementalTrainingSessionStartRequest(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                RuntimeCompatibility(),
                RepositoryOwnedIncrementalTrainingColdStartPolicy.Denied);
        // The former deconstruction into seven parts is deconstructed as before.
        var (
            deconstructedRoot,
            deconstructedDomain,
            deconstructedPattern,
            deconstructedModelId,
            deconstructedModelVersion,
            deconstructedRuntime,
            deconstructedColdStart) = sevenArgumentRequest;
        Assert.Equal(repositoryRoot, deconstructedRoot);
        Assert.Equal(Domain, deconstructedDomain);
        Assert.Equal(DesignPattern, deconstructedPattern);
        Assert.Equal(ModelId, deconstructedModelId);
        Assert.Equal(ModelVersion, deconstructedModelVersion);
        Assert.NotNull(deconstructedRuntime);
        Assert.False(deconstructedColdStart.IsAuthorized);
        // The former kind of request leaves the manifest of the preference pair set empty.
        Assert.Null(sevenArgumentRequest.CurrentDpoDatasetManifest);

        // The former request constructor with eight values is called as before.
        var eightArgumentRequest =
            new RepositoryOwnedIncrementalTrainingSessionStartRequest(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                RuntimeCompatibility(),
                RepositoryOwnedIncrementalTrainingColdStartPolicy.Denied,
                CurrentDpoDatasetManifest: null);
        Assert.Equal(Domain, eightArgumentRequest.DomainSlug);

        // The two step scales do not merge and are asserted by separate fields.
        var descriptorRecord = sessionDescriptor.Value!.Continuation;
        Assert.Equal(1, descriptorRecord.ParentCheckpointStep);
        Assert.Equal(2, descriptorRecord.CheckpointStep);
        Assert.Equal(
            descriptorRecord.ParentCheckpointStep + 1,
            descriptorRecord.CheckpointStep);
        Assert.Equal(portableState.Step, descriptorRecord.OptimizerStep);
        Assert.NotEqual(descriptorRecord.CheckpointStep, descriptorRecord.OptimizerStep);

        // The names of the parts of the state are asserted by literals and not by the same
        // constants of the code: otherwise the check would assert itself.
        Assert.Equal(
            "continuation.json",
            FileName(
                RepositoryOwnedSupervisedStatePart.ContinuationDescriptor,
                RepositoryOwnedSupervisedStatePlace.TransactionLeaf));
        Assert.Equal(
            "optimizer.bin",
            FileName(
                RepositoryOwnedSupervisedStatePart.OptimizerState,
                RepositoryOwnedSupervisedStatePlace.TransactionLeaf));
        Assert.Equal(
            "rng.json",
            FileName(
                RepositoryOwnedSupervisedStatePart.RandomState,
                RepositoryOwnedSupervisedStatePlace.TransactionLeaf));
        Assert.Equal(
            "sft-continuation.json",
            FileName(
                RepositoryOwnedSupervisedStatePart.ContinuationDescriptor,
                RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf));
        Assert.Equal(
            "sft-optimizer.bin",
            FileName(
                RepositoryOwnedSupervisedStatePart.OptimizerState,
                RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf));
        Assert.Equal(
            "sft-rng.json",
            FileName(
                RepositoryOwnedSupervisedStatePart.RandomState,
                RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf));

        // The human-readable numbers of this fact are in the success message.
        Assert.True(
            true,
            "шагов возобновления=" + receipt.CompletedSteps.Count
            + " частей сверено=" + receipt.VerifiedStatePartCount
            + " шагОптимизатораДо=" + receipt.OptimizerStepBeforeImport
            + " шагОптимизатораПосле=" + receipt.OptimizerStepAfterImport
            + " записейМоментов=" + receipt.ImportedOptimizerEntryCount
            + " записейГенератора=" + receipt.RestoredRandomStateEntryCount
            + " шагРодителя=" + descriptorRecord.ParentCheckpointStep
            + " шагКонтрольнойТочки=" + descriptorRecord.CheckpointStep
            + " курсор=" + descriptorRecord.Cursor
            + " учебныхОбновлений=" + receipt.PerformedSupervisedUpdateCount
            + " байтовСостоянияОптимизатора=" + optimizerStateBytes.Length
            + " раннийОтказ=" + tooEarly.ErrorCode
            + " ненастроенныйОтказ=" + notConfigured.ErrorCode
            + " чужойВидРаботыОтказ=" + foreignKindRequest.ErrorCode);
    }

    // The session is assembled by the real session assembly from bytes in memory.
    private static IncrementalTrainingSession BuildSession(
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        byte[] baseCheckpointBytes,
        byte[] tokenizerBytes,
        IncrementalTrainingCheckpointStartMetadata checkpointStart)
    {
        var built = IncrementalTrainingSessionBuilder.Build(
            modelConfig,
            trainingConfig,
            () => new MemoryStream(baseCheckpointBytes, writable: false),
            () => new MemoryStream(tokenizerBytes, writable: false),
            parentAdapterCheckpoint: null,
            cancellationToken: default,
            checkpointStart: checkpointStart);
        Assert.True(built.IsSuccess, built.ErrorMessage);
        return built.Value!;
    }

    // The header of the live state of the session's optimizer by the names of its model.
    private static AdamWPortableMetadata PortableMetadata(
        IncrementalTrainingSession session)
    {
        var bindings = session.Model.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();
        var metadata = session.Optimizer.ReadPortableMetadata(bindings);
        Assert.True(metadata.IsSuccess, metadata.ErrorMessage);
        return metadata.Value!;
    }

    // The stable names of the model's parameters in their canonical order.
    private static string[] CheckpointKeys(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Select(entry => entry.Key)
            .ToArray();

    // A grant of the configuration owner of the given kind of work.
    private static RepositoryOwnedSupervisedTrainingGrant Grant(
        string operationKind,
        string sealedDatasetManifestSha256,
        string parentWeightsSha256,
        string tokenizerSha256)
        => new(
            operationKind,
            RepositoryOwnedSupervisedContinuationMode.ResumeSft,
            Domain,
            SupervisedTargetMode.AllTargets,
            contextLength: 32,
            expectedCursor: 1,
            maximumLessonsPerCall: 1,
            parentManifestSha256: Sha256Hex(Utf8Bytes("parent-manifest")),
            parentWeightsSha256: parentWeightsSha256,
            tokenizerSha256: tokenizerSha256,
            sealedDatasetManifestSha256: sealedDatasetManifestSha256,
            allowedRows: new[]
            {
                new RepositoryOwnedSupervisedGrantRow(
                    "tiny-sft-2",
                    TrainingSourceProvenance.CreateSourceId(
                        "fbe/mc/tiny/row2",
                        "a\nde"),
                    Sha256Hex(Utf8Bytes("a\nde"))),
            });

    // The runtime environment compatibility of the chosen model.
    private static RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility()
        => new(
            ConfigSha256: Sha256Hex(Utf8Bytes("runtime-config")),
            TopologySha256: Sha256Hex(Utf8Bytes("runtime-topology")),
            TokenizerSha256: Sha256Hex(Utf8Bytes("runtime-tokenizer")),
            TrainerSha256: Sha256Hex(Utf8Bytes("runtime-trainer")),
            SchemaSha256: Sha256Hex(Utf8Bytes("runtime-schema")),
            CompatibilityKey: "supervised-continuation-session-v1");

    // The position of a named step in the observable receipt of the resumption.
    private static int StepPosition(
        SupervisedContinuationResumeReceipt receipt,
        SupervisedContinuationResumeStep step)
    {
        for (var index = 0; index < receipt.CompletedSteps.Count; index++)
        {
            if (receipt.CompletedSteps[index] == step)
                return index;
        }

        return -1;
    }

    // The file name of one part of the state in one place, with a check of success.
    private static string FileName(
        RepositoryOwnedSupervisedStatePart part,
        RepositoryOwnedSupervisedStatePlace place)
    {
        var name = RepositoryOwnedSupervisedStateFiles.GetFileName(part, place);
        Assert.True(name.IsSuccess, name.ErrorMessage);
        return name.Value!;
    }

    // One real optimizer step over the given parameter bindings.
    private static void RunOneStep(
        AdamW optimizer,
        IReadOnlyList<AdamWParameterBinding> bindings)
    {
        foreach (var binding in bindings)
        {
            var gradient = new Tensor(binding.Parameter.Value.Shape);
            for (var index = 0; index < gradient.Data.Length; index++)
                gradient.Data[index] = 0.25f + (index * 0.125f);
            binding.Parameter.Value.Grad = gradient;
        }

        optimizer.Step(
            bindings.Select(binding => binding.Parameter).ToArray(),
            0.001f);
    }

    // The bytes of the checkpoint of a real model written into memory.
    private static byte[] SaveCheckpointBytes(LlmModel model)
    {
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        return stream.ToArray();
    }

    // The bytes of a vocabulary built by the same technique as the existing check of
    // the session factory. This is the building of a vocabulary, not a training update of the model.
    private static byte[] SaveTokenizerBytes()
    {
        var tokenizer = new BpeTokenizer();
        _ = tokenizer.Train("supervised continuation tokenizer corpus", 256);
        using var stream = new MemoryStream();
        tokenizer.Save(stream);
        return stream.ToArray();
    }

    // One lesson with a canonical source from the named provenance.
    private static TrainingExample Lesson(
        string prompt,
        string response,
        string origin)
        => new(
            prompt,
            response,
            Domain,
            1d,
            new DateTimeOffset(2026, 10, 21, 0, 0, 0, TimeSpan.Zero),
            TrainingSourceProvenance.CreateSourceId(
                origin,
                string.Concat(prompt, "\n", response)));

    // The hash of a byte set in lowercase hexadecimal digits.
    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // Bytes from text strictly as UTF-8 without a byte order mark.
    private static byte[] Utf8Bytes(string text)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);

    // The repository root is looked for by the same identifying project file
    // that the existing training artifact layout requires.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the repository root for the supervised continuation test.");
    }
}
