// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit;
using DpoPairSideAuthorKind = DPO.Models.DpoPairSideAuthorKind;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the agreement of a real disk load of a full
// checkpoint with the guard of the new method of supervised-only training.
//
// What it proves, in human words. The parent's full checkpoint,
// written by the existing manifest sealer, contains adapter records,
// because the parent has already been trained. When reading such
// bytes, the real disk session factory must first attach the adapter to a fresh model and only
// then parse the bytes, otherwise the numbers of parameters will not match. So a legitimately
// restored session comes to the trainer with the adapter ALREADY
// attached and with the parent's weights already loaded. Before this change the trainer
// rejected any expected name that was already present, that is, it ran precisely
// a correctly restored session into the ban.
//
// The seam is real on both sides. The factory is a real retained disk
// session factory bound by a real retained file access on a real
// temporary root with the identifying files of the project. The parent is a real
// canonical checkpoint of the existing manifest sealer on top of a
// real sealed set of preference pairs, and its weights are real bytes
// of a model to which the adapter is attached and on which one real optimizer
// step is made. The optimizer state is given by a live optimizer through the existing
// portable state export, the generator snapshot is taken by the model itself, the continuation
// descriptor is made by its own canonical serializer, the lesson set is
// sealed by its own manifest owner, the length of a lesson is counted by a real
// vocabulary, and the training step is made by the accepted training transaction method of the incremental
// trainer. There are no fake meters and no fake step executors here.
//
// The boundary of honesty: there is no publication here, and there cannot be: the slice brings the path to
// a real training step. The acceptance of the candidate and the publication of a checkpoint
// belong to their owners.
public sealed class SupervisedRestoredLoraTopologyTrainingTests
{
    // The human-readable numbers of this fact are written into the run log: on a green
    // run they are visible in the log itself and not only on a failure.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The output sink comes from the test runner itself.
    public SupervisedRestoredLoraTopologyTrainingTests(
        Xunit.Abstractions.ITestOutputHelper output) => _output = output;

    // The domain of the lessons: it is also a path segment and the domain of each row.
    private const string Domain = "csharp-code-documentation";

    // The design pattern as a part of the path.
    private const string DesignPattern = "learning-unit";

    // The model identity as a part of the path.
    private const string ModelId = "rp01-csharp-small";

    // The model version as a part of the path.
    private const string ModelVersion = "v1";

    // The version of the lesson set as a path segment.
    private const string DatasetVersion = "v1";

    [SupervisedRestoredLoraTopologyWindowsFact]
    public async Task RestoredFullLoraCheckpointFromRealDiskFactoryTrainsOneLessonWithoutReplacingParentWeights()
    {
        // The retained file access requires Windows capabilities: outside Windows
        // the honest proof is a visible line "not executed" and not a failure.
        Assert.True(OperatingSystem.IsWindows());

        // The temporary root of the retained access together with the repository root and its
        // identifying files: this check does not write a single byte into the
        // project's working tree.
        using var fixture = new RetainedRegistryFixture();

        // A small model by the recipe of the card: H8/L1/Q2/KV1/FF16/V256/C8.
        var modelConfig = new ModelConfig
        {
            VocabSize = 256,
            ContextLen = 8,
            HiddenDim = 8,
            NumLayers = 1,
            NumHeads = 2,
            NumKvHeads = 1,
            FfnHiddenDim = 16,
        };
        // An adapter of rank 2, alpha 16, dropout 0; it is canonicalised by the
        // adapter's own owner and not by this file.
        var loraConfig = LoraApplicator.ValidateAndCanonicalize(new LoraConfig
        {
            Rank = 2,
            Alpha = 16f,
            Dropout = 0f,
            TargetModules = ["q_proj", "v_proj"],
        });
        // The training configuration of the run: rate 0.001, norm limit 1, decay 0.
        var trainingConfig = new TrainingConfig
        {
            BatchSize = 1,
            SeqLen = 8,
            MaxLr = 1e-3f,
            MinLr = 1e-3f,
            WarmupSteps = 0,
            TotalSteps = 10,
            GradAccumSteps = 1,
            GradClipNorm = 1f,
            WeightDecay = 0f,
            CheckpointDir = Path.Combine(fixture.FileAccess.Root, "unused-checkpoints"),
        };

        // THE RETAINED ARTIFACTS. The base checkpoint of a real model of this
        // configuration and a real vocabulary are put at the paths that the retained
        // file access checks at start.
        new LlmModel(modelConfig).SaveCheckpoint(fixture.FileAccess.BaseCheckpointPath);
        var tokenizer = new BpeTokenizer();
        _ = tokenizer.Train("a b c\nd e f\nrestored lora topology corpus", 256);
        tokenizer.Save(fixture.FileAccess.TokenizerPath);
        // The fingerprint of the vocabulary is taken from those very bytes that lie on disk and
        // that the session factory will read.
        var tokenizerSha256 = Sha256Hex(
            File.ReadAllBytes(fixture.FileAccess.TokenizerPath));

        // A PARENT THAT HAS ALREADY BEEN TRAINED. The adapter is attached by the real
        // applier, then one real optimizer step is made, so the
        // adapter weights of the parent differ from what a fresh attachment
        // would give. It is precisely these weights that are then compared bit for bit.
        var parentModel = new LlmModel(modelConfig);
        var namesBeforeAttachment = CheckpointKeys(parentModel);
        _ = LoraApplicator.Apply(parentModel, loraConfig);
        // The adapter names are obtained as a difference of names and not guessed as a string.
        var attachedAdapterKeys = CheckpointKeys(parentModel)
            .Except(namesBeforeAttachment, StringComparer.Ordinal)
            .ToArray();
        Assert.True(attachedAdapterKeys.Length >= 4);

        // Two adapter parameters by their stable names: by them the transferred
        // optimizer state is written and read. The first and the last
        // name are taken and not the first two: then the names expected by the record knowingly
        // lie in different target projections, and the mixed topology below
        // really comes out partial and not whole.
        var expectedKeyNames = new[]
        {
            attachedAdapterKeys[0],
            attachedAdapterKeys[^1],
        };
        var parentBindings = parentModel.GetCheckpointParameterEntries()
            .Where(entry => expectedKeyNames
                .Contains(entry.Key, StringComparer.Ordinal))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();
        Assert.Equal(2, parentBindings.Length);

        // A live optimizer with the same weight decay with which the session
        // assembly creates it, and one real step on it.
        var parentOptimizer = new AdamW(weightDecay: trainingConfig.WeightDecay);
        RunOneStep(parentOptimizer, parentBindings);
        // The existing portable state export: the format is not rewritten.
        var portableState = parentOptimizer.ExportPortableState(parentBindings);
        var optimizerStateBytes = portableState.ToBytes();
        // The key names are taken from the state itself and not written next to it.
        var optimizerBindingKeys = portableState.Entries
            .Select(entry => entry.Key)
            .ToArray();
        Assert.Equal(1, portableState.Step);
        Assert.Equal(2, portableState.Entries.Count);

        // The bytes of the parent's full checkpoint: they already contain the adapter
        // records, so a fresh model without the topology will not parse them.
        var parentCheckpointBytes = SaveCheckpointBytes(parentModel);

        // The identity of the topology and of the adapter is computed by the existing provenance.
        var topology = TrainingSourceProvenance.Identify(modelConfig);
        var lora = TrainingSourceProvenance.Identify(loraConfig);
        // The generator snapshot is taken by the model itself after the attachment and the step.
        var randomState = parentModel.CaptureRandomState(
            topology.Sha256,
            lora.Sha256,
            randomStateStep: portableState.Step);
        var randomStateBytes = JsonSerializer.SerializeToUtf8Bytes(randomState);

        // The runtime environment compatibility: one and the same set of fingerprints for the
        // parent, for the start request and for the continuation record.
        var runtimeCompatibility = RuntimeCompatibility(tokenizerSha256);
        var repositoryRoot = fixture.FileAccess.RepositoryRoot;

        // A REAL SEALED SET of two lesson rows: both rows are "a" → "b",
        // with different fixed numbers and sources.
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
                    Lesson("a", "b", "fbe/mc/restored/row1")),
                new RepositoryOwnedSupervisedLessonRow(
                    "tiny-sft-2",
                    Lesson("a", "b", "fbe/mc/restored/row2")),
            },
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.True(sealedDataset.IsSuccess, sealedDataset.ErrorMessage);
        var datasetManifestSha256 = sealedDataset.Value!.ManifestSha256;

        // A REAL SEALED SET OF PREFERENCE PAIRS. By its former contract the checkpoint
        // manifest requires it, so it is created by the
        // real owners too: this is the former preference training path, and
        // further on the check shows that the new path did not affect it.
        var dpoDatasetAddress = RepositoryOwnedTrainingArtifactLayout
            .CreateDpoDatasetAddress(repositoryRoot, Domain, DesignPattern, "v1");
        Assert.True(dpoDatasetAddress.IsSuccess, dpoDatasetAddress.ErrorMessage);
        var dpoIdentity = RepositoryOwnedDpoDatasetManifestSealer
            .CreateRequestIdentity(
                [Sha256Hex(Utf8Bytes("restored-topology-paid-reference"))],
                new(
                    OpenWeightTeacherFamily.Qwen.ToString(),
                    "qwen3.5:9b",
                    HexOf('a'),
                    LegalTrainingTeacherAdmissionAuthority
                        .OllamaModelLayerSha256DigestKind,
                    HexOf('1')),
                new("restored-topology-generation", "v1", HexOf('2')),
                new("restored-topology-creator", "v1", HexOf('3')));
        Assert.True(dpoIdentity.IsSuccess, dpoIdentity.ErrorMessage);
        var teacherProvenance = new TrainingTeacherProvenance(
            TrainingTeacherSourceKind.ExternalTeacherOutput,
            OpenWeightTeacherFamily.Qwen,
            TrainingTeacherAccessMode.LocalHostedOpenWeight,
            TrainingTeacherHostingProvider.Ollama,
            "qwen3.5:9b",
            HexOf('a'),
            TrainingTeacherModelLicense.Apache20,
            ProviderTermsChecked: false,
            ProviderTermsAllowTraining: false,
            ClosedProprietaryModel: false,
            TeacherOutputUsedForTraining: true,
            Sha256Hex(Utf8Bytes("restored-topology-request")),
            InvocationCount: 1)
        {
            ModelArtifactDigestKind = LegalTrainingTeacherAdmissionAuthority
                .OllamaModelLayerSha256DigestKind,
            ModelArtifactDigest = HexOf('1'),
        };
        var dpoPair = DpoPairTrainingContentAuthority.Bind(
            new DpoPair(
                "tiny prompt",
                "chosen",
                "rejected",
                Domain,
                DateTimeOffset.UnixEpoch)
            {
                TeacherProvenance = teacherProvenance,
                GovernanceDecision = new(true, false, ["sha256:" + HexOf('a')]),
                ChosenAuthorship = new(
                    DpoPairSideAuthorKind.OpenTeacher,
                    teacherProvenance),
                RejectedAuthorship = new(DpoPairSideAuthorKind.LocalModel),
            });
        Assert.True(dpoPair.IsSuccess, dpoPair.ErrorMessage);
        var dpoManifest = RepositoryOwnedDpoDatasetManifestSealer.PersistAndSeal(
            dpoDatasetAddress.Value!,
            dpoIdentity.Value!,
            [dpoPair.Value!]);
        Assert.True(dpoManifest.IsSuccess, dpoManifest.ErrorMessage);

        // THE PARENT'S CHECKPOINT ITSELF at step 1: it is written by the existing
        // manifest sealer and not by this file by hand. The weights hold the bytes
        // of a model WITH an adapter, and this is the key difference from the former checks.
        var checkpointAddress = RepositoryOwnedTrainingArtifactLayout
            .CreateModelCheckpointAddress(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                step: 1);
        Assert.True(checkpointAddress.IsSuccess, checkpointAddress.ErrorMessage);
        var sealedParent = RepositoryOwnedModelCheckpointManifestSealer
            .PersistAndSeal(
                checkpointAddress.Value!,
                stream => stream.Write(
                    parentCheckpointBytes,
                    0,
                    parentCheckpointBytes.Length),
                new RepositoryOwnedModelCheckpointManifestRequest(
                    ParentCheckpoint: null,
                    ColdStartReason:
                        "tiny canonical parent that already carries adapter records",
                    DpoDatasetManifest: new RepositoryOwnedDpoDatasetManifestIdentity(
                        dpoDatasetAddress.Value!.ManifestRelativePath,
                        dpoManifest.Value!.ManifestSha256),
                    RuntimeCompatibility: runtimeCompatibility,
                    CreatedAtUtc: new DateTimeOffset(
                        2026, 11, 25, 6, 0, 0, TimeSpan.Zero),
                    ProvenanceRefs: ["fbe/mc/restored/parent"]));
        Assert.True(sealedParent.IsSuccess, sealedParent.ErrorMessage);
        var parentManifestSha256 = sealedParent.Value!.ManifestSha256;
        var parentWeightsSha256 = sealedParent.Value!.WeightsSha256;
        // The fingerprint of the parent's weights is computed by the sealer from those very bytes.
        Assert.Equal(Sha256Hex(parentCheckpointBytes), parentWeightsSha256);

        // THE GRANT OF THE CONFIGURATION OWNER is assembled right from the sealed
        // set: its numbers, sources and row fingerprints and not copies of our own.
        var optimizerSettings = new RepositoryOwnedSupervisedOptimizerSettings(
            learningRate: trainingConfig.MaxLr,
            beta1: 0.9f,
            beta2: 0.95f,
            weightDecay: trainingConfig.WeightDecay,
            epsilon: 1e-8f,
            gradientClipNorm: trainingConfig.GradClipNorm);
        var grant = new RepositoryOwnedSupervisedTrainingGrant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            RepositoryOwnedSupervisedContinuationMode.ResumeSft,
            Domain,
            SupervisedTargetMode.AllTargets,
            contextLength: modelConfig.ContextLen,
            expectedCursor: 1,
            maximumLessonsPerCall: 1,
            parentManifestSha256: parentManifestSha256,
            parentWeightsSha256: parentWeightsSha256,
            tokenizerSha256: tokenizerSha256,
            sealedDatasetManifestSha256: datasetManifestSha256,
            allowedRows: sealedDataset.Value!.Lessons
                .Select(lesson => new RepositoryOwnedSupervisedGrantRow(
                    lesson.RowId,
                    lesson.Lesson.SourceId,
                    lesson.ContentSha256))
                .ToArray());

        // The second lesson of the set is presented to the admission from cursor 1. The length is counted
        // by the real vocabulary through the owner of the training row format.
        var presentedLesson = sealedDataset.Value!.Lessons[1];
        var admissionResult = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow(
                    presentedLesson.RowId,
                    presentedLesson.Lesson),
            },
            (prompt, response) => SupervisedTextSequence.EncodeJointLf(
                tokenizer,
                prompt,
                response));
        Assert.True(admissionResult.IsSuccess, admissionResult.ErrorMessage);
        var admission = admissionResult.Value!;
        Assert.Equal(1, admission.PresentedCount);
        Assert.Equal(1, admission.AdmittedCount);
        Assert.Equal(0, admission.DeferredCount);
        Assert.Equal(0, admission.PerformedSupervisedUpdateCount);

        // THE ACCEPTED RECORD "WITH WHAT TO CONTINUE THE LESSON": it names the fingerprint of the parent's
        // full weights, its transferred state and the expected binding names.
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
            optimizerSettings: optimizerSettings,
            orderedOptimizerBindingKeys: optimizerBindingKeys,
            randomStateBytes: randomStateBytes,
            tokenizerSha256: tokenizerSha256,
            runtimeConfigSha256: runtimeCompatibility.ConfigSha256,
            topology: topology,
            lora: lora,
            sealedDatasetManifestSha256: datasetManifestSha256,
            cursor: 1,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.True(continuation.IsSuccess, continuation.ErrorMessage);

        // The start request is built by a separate accepted builder from the grant.
        var startRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                grant,
                repositoryRoot,
                DesignPattern,
                ModelId,
                ModelVersion,
                runtimeCompatibility);
        Assert.True(startRequest.IsSuccess, startRequest.ErrorMessage);

        // The descriptor of the session initialisation: the third kind of initialisation.
        var sessionDescriptor = SupervisedContinuationSessionDescriptor.Create(
            continuation.Value!,
            startRequest.Value!,
            optimizerStateBytes,
            randomStateBytes,
            randomState);
        Assert.True(sessionDescriptor.IsSuccess, sessionDescriptor.ErrorMessage);

        // THE REAL DISK SESSION FACTORY on a real retained file
        // access. The adapter configuration is passed to it deliberately: it is precisely what
        // switches on the attachment of the topology before the full bytes are parsed.
        using var access = fixture.FileAccess.CreateStartup()
            .AcquireRetainedFileAccess();
        var boundFactory = RetainedCheckpointBackedIncrementalTrainingSessionFactory
            .Bind(
                access,
                new RestoredTopologyNullStorage(),
                modelConfig,
                trainingConfig,
                repositoryCheckpointAdapterConfig: loraConfig);
        Assert.True(boundFactory.IsSuccess, boundFactory.ErrorMessage);
        using var factory = boundFactory.Value!;

        // The session that we will train and the second, never trained comparison
        // session. Both are created by the same real factory from the same bytes.
        var createdSession = factory.Create(sessionDescriptor.Value!);
        Assert.True(createdSession.IsSuccess, createdSession.ErrorMessage);
        var session = createdSession.Value!;
        var createdUntrained = factory.Create(sessionDescriptor.Value!);
        Assert.True(createdUntrained.IsSuccess, createdUntrained.ErrorMessage);
        var untrainedSession = createdUntrained.Value!;
        // The objects are independent: the model, the trainer and the optimizer are different.
        Assert.NotSame(session.Model, untrainedSession.Model);
        Assert.NotSame(session.Optimizer, untrainedSession.Optimizer);

        // THE STATE OF THE DEFECT ITSELF, OBSERVABLE AS A NUMBER: the session came with the adapter
        // ALREADY attached, that is, all the names expected by the record
        // already stand on the model. The former guard rejected exactly this.
        var sessionKeysBeforeTraining = CheckpointKeys(session.Model);
        var alreadyPresentExpectedKeys = optimizerBindingKeys
            .Where(key => sessionKeysBeforeTraining.Contains(key, StringComparer.Ordinal))
            .ToArray();
        Assert.Equal(optimizerBindingKeys.Length, alreadyPresentExpectedKeys.Length);
        // The session does not carry a separate adapter snapshot: there is one source of weights.
        Assert.Null(session.ParentAdapterCheckpoint);
        // The session assembly did not import the moments: the step of the live optimizer is zero.
        var metadataBeforeTraining = PortableMetadata(session);
        Assert.Equal(0, metadataBeforeTraining.Step);
        Assert.Empty(metadataBeforeTraining.Entries);

        // THE PARENT'S WEIGHTS ARE LOADED BEFORE THE TRAINING STEP, AND THE COMPARISON GOES WITH THE PARENT'S
        // BYTES AND NOT WITH ZERO. The comparison is bitwise and by names.
        var parentMatchingKeys = ChangedParameterKeys(
            session.Model,
            parentModel,
            attachedAdapterKeys);
        Assert.Empty(parentMatchingKeys);
        // And this is not a comparison with zero: the parent's weights differ from what
        // a fresh attachment of the same configuration to the same kind of fresh model gives.
        var freshlyAttachedModel = new LlmModel(modelConfig);
        _ = LoraApplicator.Apply(freshlyAttachedModel, loraConfig);
        var differFromFreshAttachment = ChangedParameterKeys(
            session.Model,
            freshlyAttachedModel,
            attachedAdapterKeys);
        Assert.NotEmpty(differFromFreshAttachment);
        // And at least one weight value of the parent does not equal zero.
        Assert.Contains(
            session.Model.GetCheckpointParameterEntries()
                .Where(entry => attachedAdapterKeys
                    .Contains(entry.Key, StringComparer.Ordinal))
                .SelectMany(entry => entry.Parameter.Value.Data),
            value => value != 0f);

        // A real handle of the supervised training transaction on the same root.
        var store = new FileSupervisedTrainingTransactionStore(
            new RestoredTopologyFixedClock(
                new DateTimeOffset(2026, 11, 25, 6, 0, 0, TimeSpan.Zero)));
        var leaf = store.OpenOrCreate(new SupervisedTrainingTransactionRequest(
            repositoryRoot,
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            "sft-tx-restored-0001",
            parentCheckpointStep: 1,
            parentManifestSha256,
            parentWeightsSha256,
            datasetManifestSha256,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets));
        Assert.True(leaf.IsSuccess, leaf.ErrorMessage);
        Assert.Equal(1, leaf.Value!.Reservation.ParentCheckpointStep);
        Assert.Equal(2, leaf.Value!.Reservation.ChildCheckpointStep);

        // An incremental trainer with the same adapter. Its own session
        // factory is a refusing and counting one: the new path receives the session from outside and
        // does not create a second session of its own behind the caller's back.
        var trainerSessionFactory = new RestoredTopologyCountingRefusingFactory();
        var trainer = new IncrementalTrainer(
            new RestoredTopologyNullStorage(),
            trainerSessionFactory,
            Path.Combine(fixture.FileAccess.Root, "adapters"),
            loraConfig);

        // THE POSITIVE CASE: a restored session of the real disk
        // factory no longer runs into the ban and makes exactly one lesson.
        var trained = await trainer.TrainSupervisedTransactionAsync(
            new SupervisedTransactionTrainingRequest(
                admission,
                leaf.Value!,
                session));
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        var receipt = trained.Value!;

        // EXACTLY ONE training update: the optimizer step grew by one.
        Assert.Equal(1, receipt.PerformedSupervisedUpdateCount);
        Assert.Equal(portableState.Step, receipt.OptimizerStepBeforeTraining);
        Assert.Equal(
            receipt.OptimizerStepBeforeTraining + 1,
            receipt.OptimizerStepAfterTraining);
        Assert.Equal(
            receipt.OptimizerStepAfterTraining,
            PortableMetadata(session).Step);
        // There is one loss, one per lesson, and it is finite.
        Assert.Single(receipt.SupervisedLosses);
        Assert.True(float.IsFinite(receipt.SupervisedLosses[0]));
        // The trainer did not use its own factory: the session came from outside.
        Assert.Equal(0, trainerSessionFactory.CreateCount);

        // THE ADAPTER WEIGHTS AFTER THE STEP DIFFER FROM THE WEIGHTS BEFORE THE STEP. The "before"
        // is taken from the second, never trained session of the same factory.
        var changedAdapterKeys = ChangedParameterKeys(
            session.Model,
            untrainedSession.Model,
            attachedAdapterKeys);
        Assert.NotEmpty(changedAdapterKeys);
        // THE FROZEN BASE IS THE SAME BIT FOR BIT.
        var changedBaseKeys = ChangedParameterKeys(
            session.Model,
            untrainedSession.Model,
            CheckpointKeys(session.Model)
                .Except(attachedAdapterKeys, StringComparer.Ordinal)
                .ToArray());
        Assert.Empty(changedBaseKeys);

        // THE THREE STEP SCALES DID NOT MERGE: the parent's step, the child checkpoint's step and the
        // optimizer step lie in separate fields.
        Assert.Equal(1, receipt.ParentCheckpointStep);
        Assert.Equal(2, receipt.ChildCheckpointStep);
        Assert.Equal(2, receipt.OptimizerStepAfterTraining);

        // THE NEGATIVE CASE: a mixed topology. Some of the names expected by the record
        // are on the model and some are not. The absent part must not be created
        // anew: the transferred moments would settle on unlearned weights, and the
        // training of this part performed earlier would silently disappear.
        //
        // A named boundary: today not one product path creates such a state,
        // the real factory attaches one whole adapter
        // configuration, and the number of parameters of the parent's full bytes will not let
        // a narrow topology load. So the state is assembled here
        // by the real applier on a real session of the real builder: this is
        // a protective guard and not a reproduction of a path reachable today.
        var plainCheckpointBytes = SaveCheckpointBytes(new LlmModel(modelConfig));
        var plainWeightsSha256 = Sha256Hex(plainCheckpointBytes);
        // The grant and the continuation record for this session already name its own
        // fingerprint of weights: otherwise the refusal would come earlier, about another divergence.
        var plainGrant = new RepositoryOwnedSupervisedTrainingGrant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            RepositoryOwnedSupervisedContinuationMode.ResumeSft,
            Domain,
            SupervisedTargetMode.AllTargets,
            contextLength: modelConfig.ContextLen,
            expectedCursor: 1,
            maximumLessonsPerCall: 1,
            parentManifestSha256: parentManifestSha256,
            parentWeightsSha256: plainWeightsSha256,
            tokenizerSha256: tokenizerSha256,
            sealedDatasetManifestSha256: datasetManifestSha256,
            allowedRows: sealedDataset.Value!.Lessons
                .Select(lesson => new RepositoryOwnedSupervisedGrantRow(
                    lesson.RowId,
                    lesson.Lesson.SourceId,
                    lesson.ContentSha256))
                .ToArray());
        var plainAdmission = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            plainGrant,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow(
                    presentedLesson.RowId,
                    presentedLesson.Lesson),
            },
            (prompt, response) => SupervisedTextSequence.EncodeJointLf(
                tokenizer,
                prompt,
                response));
        Assert.True(plainAdmission.IsSuccess, plainAdmission.ErrorMessage);
        // Its own slot of the child checkpoint: the first transaction already owns
        // the slot of step 2, and it must not be taken a second time: this would be refused
        // earlier, by the ownership of the slot and not by the mixed topology.
        var plainContinuation = RepositoryOwnedSupervisedContinuationState.Create(
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            parentCheckpointStep: 2,
            checkpointStep: 3,
            weightsSha256: plainWeightsSha256,
            optimizerStep: portableState.Step,
            optimizerStateBytes: optimizerStateBytes,
            optimizerSettings: optimizerSettings,
            orderedOptimizerBindingKeys: optimizerBindingKeys,
            randomStateBytes: randomStateBytes,
            tokenizerSha256: tokenizerSha256,
            runtimeConfigSha256: runtimeCompatibility.ConfigSha256,
            topology: topology,
            lora: lora,
            sealedDatasetManifestSha256: datasetManifestSha256,
            cursor: 1,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.True(plainContinuation.IsSuccess, plainContinuation.ErrorMessage);
        var plainStartRequest = RepositorySupervisedContinuationStart
            .CreateRepositorySupervisedStartRequest(
                plainGrant,
                repositoryRoot,
                DesignPattern,
                ModelId,
                ModelVersion,
                runtimeCompatibility);
        Assert.True(plainStartRequest.IsSuccess, plainStartRequest.ErrorMessage);
        var plainDescriptor = SupervisedContinuationSessionDescriptor.Create(
            plainContinuation.Value!,
            plainStartRequest.Value!,
            optimizerStateBytes,
            randomStateBytes,
            randomState);
        Assert.True(plainDescriptor.IsSuccess, plainDescriptor.ErrorMessage);
        // A session from bytes WITHOUT adapter records: there is no adapter on it.
        var partialSession = BuildInMemorySession(
            modelConfig,
            trainingConfig,
            plainCheckpointBytes,
            File.ReadAllBytes(fixture.FileAccess.TokenizerPath),
            plainDescriptor.Value!,
            loraConfig);
        Assert.Empty(optimizerBindingKeys
            .Where(key => CheckpointKeys(partialSession.Model)
                .Contains(key, StringComparer.Ordinal)));
        // A narrow adapter configuration: only one target projection.
        var narrowConfig = LoraApplicator.ValidateAndCanonicalize(new LoraConfig
        {
            Rank = 2,
            Alpha = 16f,
            Dropout = 0f,
            TargetModules = ["q_proj"],
        });
        _ = LoraApplicator.Apply(partialSession.Model, narrowConfig);
        // The state is really mixed: some of the expected names are there, some are not.
        var partialPresentKeys = optimizerBindingKeys
            .Where(key => CheckpointKeys(partialSession.Model)
                .Contains(key, StringComparer.Ordinal))
            .ToArray();
        Assert.NotEmpty(partialPresentKeys);
        Assert.True(partialPresentKeys.Length < optimizerBindingKeys.Length);
        var narrowKeys = partialPresentKeys;
        var partialLeaf = store.OpenOrCreate(new SupervisedTrainingTransactionRequest(
            repositoryRoot,
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            "sft-tx-restored-0002",
            parentCheckpointStep: 2,
            parentManifestSha256,
            parentWeightsSha256,
            datasetManifestSha256,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets));
        Assert.True(partialLeaf.IsSuccess, partialLeaf.ErrorMessage);
        var partialResult = await trainer.TrainSupervisedTransactionAsync(
            new SupervisedTransactionTrainingRequest(
                plainAdmission.Value!,
                partialLeaf.Value!,
                partialSession));
        Assert.False(partialResult.IsSuccess);
        Assert.Equal(
            "SFT_TRAINING_PARTIAL_ADAPTER_TOPOLOGY",
            partialResult.ErrorCode);

        // The human-readable numbers of this fact go right into the run log.
        _output.WriteLine(
            "уже присутствующих ожидаемых имён до обучения: "
            + alreadyPresentExpectedKeys.Length);
        _output.WriteLine(
            "имён приспособления родителя: " + attachedAdapterKeys.Length);
        _output.WriteLine(
            "расхождений с байтами родителя до шага: " + parentMatchingKeys.Length);
        _output.WriteLine(
            "расхождений со свежим присоединением: "
            + differFromFreshAttachment.Length);
        _output.WriteLine(
            "учебных обновлений: " + receipt.PerformedSupervisedUpdateCount);
        _output.WriteLine(
            "шаг оптимизатора до: " + receipt.OptimizerStepBeforeTraining
            + "; после: " + receipt.OptimizerStepAfterTraining);
        _output.WriteLine(
            "шаг родителя: " + receipt.ParentCheckpointStep
            + "; шаг дочерней точки: " + receipt.ChildCheckpointStep);
        _output.WriteLine(
            "изменившихся весов приспособления: " + changedAdapterKeys.Length
            + "; изменившихся весов основы: " + changedBaseKeys.Length);
        _output.WriteLine("потеря урока: " + receipt.SupervisedLosses[0]);
        _output.WriteLine(
            "обращений к фабрике обучателя: " + trainerSessionFactory.CreateCount);
        _output.WriteLine(
            "ожидаемых имён на модели в смешанной топологии: " + narrowKeys.Length
            + " из " + optimizerBindingKeys.Length
            + "; всего имён приспособления родителя: " + attachedAdapterKeys.Length
            + "; код отказа: " + partialResult.ErrorCode);
    }

    // A session from bytes in memory by the same real session builder: it is needed
    // only for the mixed topology, which the real factory does not create with one whole
    // adapter configuration.
    private static IncrementalTrainingSession BuildInMemorySession(
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        byte[] checkpointBytes,
        byte[] tokenizerBytes,
        SupervisedContinuationSessionDescriptor sessionDescriptor,
        LoraConfig checkpointAdapterConfig)
    {
        // The parent's full bytes carry adapter records, so the builder
        // is passed the same adapter configuration as the real factory.
        var built = IncrementalTrainingSessionBuilder.Build(
            modelConfig,
            trainingConfig,
            () => new MemoryStream(checkpointBytes, writable: false),
            () => new MemoryStream(tokenizerBytes, writable: false),
            parentAdapterCheckpoint: null,
            cancellationToken: default,
            checkpointStart: IncrementalTrainingCheckpointStartMetadata
                .FromSupervisedContinuation(sessionDescriptor),
            checkpointAdapterConfig: checkpointAdapterConfig);
        Assert.True(built.IsSuccess, built.ErrorMessage);
        return built.Value!;
    }

    // The header of the live state of the session's optimizer by the names of its model.
    private static AdamWPortableMetadata PortableMetadata(
        IncrementalTrainingSession session)
    {
        // The names are taken from the session's model itself.
        var bindings = session.Model.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();
        var metadata = session.Optimizer.ReadPortableMetadata(bindings);
        Assert.True(metadata.IsSuccess, metadata.ErrorMessage);
        return metadata.Value!;
    }

    // The names of those named parameters whose values diverged bitwise between
    // the two models.
    private static string[] ChangedParameterKeys(
        LlmModel left,
        LlmModel right,
        IReadOnlyList<string> keys)
    {
        // The parameters of both models by their stable names.
        var leftParameters = left.GetCheckpointParameterEntries()
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);
        var rightParameters = right.GetCheckpointParameterEntries()
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);
        // The names that diverged are collected in the original order of the list of names.
        var changed = new List<string>();
        foreach (var key in keys)
        {
            // Both models must have the name: otherwise there is nothing to compare.
            Assert.True(leftParameters.ContainsKey(key));
            Assert.True(rightParameters.ContainsKey(key));
            // A bitwise divergence gets into the list.
            if (!BitwiseEqual(leftParameters[key], rightParameters[key]))
                changed.Add(key);
        }

        return changed.ToArray();
    }

    // A bitwise comparison of the values of two parameters.
    private static bool BitwiseEqual(Parameter left, Parameter right)
    {
        // A different length means different values.
        if (left.Value.Data.Length != right.Value.Data.Length)
            return false;
        // The numbers are compared by bits and not with a tolerance.
        for (var index = 0; index < left.Value.Data.Length; index++)
        {
            if (BitConverter.SingleToInt32Bits(left.Value.Data[index])
                != BitConverter.SingleToInt32Bits(right.Value.Data[index]))
            {
                return false;
            }
        }

        return true;
    }

    // The stable names of the model's parameters in their canonical order.
    private static string[] CheckpointKeys(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Select(entry => entry.Key)
            .ToArray();

    // The runtime environment compatibility of the chosen model: the vocabulary fingerprint in it
    // is the same as that of the real vocabulary bytes on disk.
    private static RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility(
        string tokenizerSha256)
        => new(
            ConfigSha256: Sha256Hex(Utf8Bytes("restored-topology-config")),
            TopologySha256: Sha256Hex(Utf8Bytes("restored-topology-topology")),
            TokenizerSha256: tokenizerSha256,
            TrainerSha256: Sha256Hex(Utf8Bytes("restored-topology-trainer")),
            SchemaSha256: Sha256Hex(Utf8Bytes("restored-topology-schema")),
            CompatibilityKey: "supervised-restored-lora-topology-v1");

    // One real optimizer step over the given parameter bindings.
    private static void RunOneStep(
        AdamW optimizer,
        IReadOnlyList<AdamWParameterBinding> bindings)
    {
        // Each parameter is given its own deterministic gradient.
        foreach (var binding in bindings)
        {
            var gradient = new Tensor(binding.Parameter.Value.Shape);
            for (var index = 0; index < gradient.Data.Length; index++)
                gradient.Data[index] = 0.25f + (index * 0.125f);
            binding.Parameter.Value.Grad = gradient;
        }

        // One step at the same learning rate as in the recipe of the card.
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

    // A string of one repeated hexadecimal character, as long as a fingerprint.
    private static string HexOf(char value) => new(value, 64);

    // The hash of a byte set in lowercase hexadecimal digits.
    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // Bytes from text strictly as UTF-8 without a byte order mark.
    private static byte[] Utf8Bytes(string text)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);

    // A source of fixed time for the reservation descriptor of this check.
    private sealed class RestoredTopologyFixedClock
        : ISupervisedTrainingTransactionClock
    {
        // The instant that this time source always returns.
        private readonly DateTimeOffset _instant;

        // Creates a time source with the given fixed instant.
        internal RestoredTopologyFixedClock(DateTimeOffset instant)
            => _instant = instant;

        // Returns the very same instant to each call.
        public OperationResult<DateTimeOffset> GetUtcNow()
            => OperationResult<DateTimeOffset>.Ok(_instant);
    }

    // A storage of agent sessions that stores nothing: the training step does not
    // need it, but the constructors require it first.
    private sealed class RestoredTopologyNullStorage : ISessionStorage
    {
        // Saving writes nothing and is always successful.
        public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
            => Task.FromResult(OperationResult<bool>.Ok(true));

        // Reading finds nothing: no state was saved.
        public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
            => Task.FromResult(OperationResult<AgentState>.Fail(
                "Not persisted.",
                "NULL_STORAGE"));

        // The list of sessions is empty.
        public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
            => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok([]));
    }

    // The trainer's session factory, which counts the calls and always refuses.
    // The new path receives the session from outside and does not call it; this difference
    // is asserted by the number of calls and not by a comment.
    private sealed class RestoredTopologyCountingRefusingFactory
        : IIncrementalTrainingSessionFactory
    {
        // How many times the factory was asked for a session.
        internal int CreateCount { get; private set; }

        // The call is counted and receives a named refusal.
        public OperationResult<IncrementalTrainingSession> Create(string domain)
        {
            CreateCount++;
            return OperationResult<IncrementalTrainingSession>.Fail(
                "Эта проверка не создаёт сессию через фабрику обучателя.",
                "TEST_FACTORY_REFUSED");
        }
    }
}

// The retained disk session factory relies on Windows capabilities. Outside
// Windows the honest proof is a visible line "not executed" and not a failure.
file sealed class SupervisedRestoredLoraTopologyWindowsFactAttribute : FactAttribute
{
    public SupervisedRestoredLoraTopologyWindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "WINDOWS_ONLY_CAPABILITY_ORACLE: "
                + "Retained training-session creation requires Windows capabilities.";
        }
    }
}
