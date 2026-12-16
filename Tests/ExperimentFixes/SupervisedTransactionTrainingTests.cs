// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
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

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the new neighbour method of the incremental trainer: it accepts
// an already verified typed admission of supervised training and its own handle
// of the supervised training transaction and performs EXACTLY ONE real training step.
//
// The seam is real on both sides. The admission is issued by the real admission from a real
// grant of the configuration owner assembled right from a real sealed
// lesson set; the length of the lessons is counted by the parent's real vocabulary through the
// owner of the training row format. The handle of the transaction is opened by the real transaction
// owner on a real temporary root with the identifying files of the project.
// The optimizer state before the step is made by a live optimizer after one
// real step through the existing portable state export, and after the step
// it is read by the same export and by the same reading of the header. There are no fake meters and
// no fake step executors here: the training step is made by the product
// executor of the supervised training step and by the trainer's existing training step.
//
// What the fact proves: exactly one training update; changed moments;
// changed adapter weights with the frozen base unchanged bit for bit;
// the order "the bindings before the import, the import before the training step"; an untouched preference
// training path; step scales that do not merge; and two typed refusals
// with zero training updates and zero calls of the model.
//
// The boundary of honesty: there is no publication here, and there cannot be: the slice brings the path
// to a real training step. Writing the parts of the transaction, accepting the candidate and
// publishing a checkpoint belong to their owners.
public sealed class SupervisedTransactionTrainingTests
{
    // The human-readable numbers of this fact are written into the run log: on a green
    // run they are visible in the log itself and not only on a failure.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The output sink comes from the test runner itself.
    public SupervisedTransactionTrainingTests(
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

    [Fact]
    public async Task SupervisedTransactionTrainingPerformsExactlyOneRealUpdateAfterFinalAttachment()
    {
        // A temporary root with the identifying files of the project: this check does not write
        // a single byte into the project's working tree.
        var repositoryRoot = CreateTemporaryRepositoryRoot();
        try
        {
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
            // The training configuration of the run: learning rate 0.001, norm limit 1,
            // weight decay 0.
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
                CheckpointDir = Path.Combine(repositoryRoot, "unused-checkpoints"),
            };

            // The bytes of the base checkpoint of a real model written into memory.
            var baseCheckpointBytes = SaveCheckpointBytes(new LlmModel(modelConfig));
            // A real vocabulary: it also computes the length of the lessons in the admission and it is also
            // loaded by the session from the same bytes.
            var tokenizer = new BpeTokenizer();
            _ = tokenizer.Train("a b c\nd e f\nsupervised transaction corpus", 256);
            var tokenizerBytes = SaveTokenizerBytes(tokenizer);
            // The fingerprints of the parent: the weights and the vocabulary are taken from those very bytes.
            var parentWeightsSha256 = Sha256Hex(baseCheckpointBytes);
            var tokenizerSha256 = Sha256Hex(tokenizerBytes);
            // The fingerprint of the parent's manifest: with it the transaction reservation binds the parent.
            var parentManifestSha256 = Sha256Hex(Utf8Bytes("manifest-of-parent-step-1"));

            // The source model of the transferred state: the adapter is finally attached
            // to it, and one real step is made on it.
            var sourceModel = new LlmModel(modelConfig);
            var namesBeforeAttachment = CheckpointKeys(sourceModel);
            _ = LoraApplicator.Apply(sourceModel, loraConfig);
            // The adapter names are obtained as a difference of names and not guessed as a string.
            var attachedAdapterKeys = CheckpointKeys(sourceModel)
                .Except(namesBeforeAttachment, StringComparer.Ordinal)
                .ToArray();
            Assert.True(attachedAdapterKeys.Length >= 2);

            // Two adapter parameters by their stable names.
            var sourceBindings = sourceModel.GetCheckpointParameterEntries()
                .Where(entry => attachedAdapterKeys
                    .Take(2)
                    .Contains(entry.Key, StringComparer.Ordinal))
                .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
                .ToArray();
            Assert.Equal(2, sourceBindings.Length);

            // A live optimizer with the same settings with which the session
            // assembly creates it: the weight decay is from the training configuration of the run.
            var sourceOptimizer = new AdamW(weightDecay: trainingConfig.WeightDecay);
            RunOneStep(sourceOptimizer, sourceBindings);
            // The existing portable state export: the format is not rewritten.
            var portableState = sourceOptimizer.ExportPortableState(sourceBindings);
            var optimizerStateBytes = portableState.ToBytes();
            // The key names are taken from the state itself and not written next to it.
            var optimizerBindingKeys = portableState.Entries
                .Select(entry => entry.Key)
                .ToArray();
            // The source optimizer's step after one real step equals one.
            Assert.Equal(1, portableState.Step);
            Assert.Equal(2, portableState.Entries.Count);

            // The identity of the topology and of the adapter is computed by the existing provenance.
            var topology = TrainingSourceProvenance.Identify(modelConfig);
            var lora = TrainingSourceProvenance.Identify(loraConfig);
            // The snapshot of the random number generator is taken after the attachment.
            var randomState = sourceModel.CaptureRandomState(
                topology.Sha256,
                lora.Sha256,
                randomStateStep: portableState.Step);
            // The bytes of the generator state are presented as they are: their format
            // belongs to its owner and is not parsed here. The seed 17 from
            // the recipe of the card is recorded precisely by this state.
            var randomStateBytes = Utf8Bytes(
                "{\"algorithm\":\"splitmix64/v1\",\"state\":\"17\"}");

            // A real sealed set of two lesson rows by the recipe of the card:
            // both rows are "a" → "b", with different fixed numbers and sources.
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
                        Lesson("a", "b", "fbe/mc/tiny/row1")),
                    new RepositoryOwnedSupervisedLessonRow(
                        "tiny-sft-2",
                        Lesson("a", "b", "fbe/mc/tiny/row2")),
                },
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                SupervisedTargetMode.AllTargets);
            Assert.True(sealedDataset.IsSuccess, sealedDataset.ErrorMessage);
            var datasetManifestSha256 = sealedDataset.Value!.ManifestSha256;

            // The grant of the configuration owner is assembled right from the sealed
            // set: its numbers, sources and row fingerprints and not copies of our own.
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

            // The second lesson of the set is presented to the admission from cursor 1. The length
            // is counted by the parent's real vocabulary through the owner of the training
            // row format and not by a separate count in this check.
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
            // Presented, admitted, deferred and the updates of the admission are different numbers.
            Assert.Equal(1, admission.PresentedCount);
            Assert.Equal(1, admission.AdmittedCount);
            Assert.Equal(0, admission.DeferredCount);
            Assert.Equal(0, admission.PerformedSupervisedUpdateCount);

            // The accepted typed record "with what to continue the lesson".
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

            // The start request is built by a separate accepted builder from the grant.
            var startRequest = RepositorySupervisedContinuationStart
                .CreateRepositorySupervisedStartRequest(
                    grant,
                    repositoryRoot,
                    DesignPattern,
                    ModelId,
                    ModelVersion,
                    RuntimeCompatibility());
            Assert.True(startRequest.IsSuccess, startRequest.ErrorMessage);

            // The descriptor of the session initialisation: its own, third kind of initialisation.
            var sessionDescriptor = SupervisedContinuationSessionDescriptor.Create(
                continuation.Value!,
                startRequest.Value!,
                optimizerStateBytes,
                randomStateBytes,
                randomState);
            Assert.True(sessionDescriptor.IsSuccess, sessionDescriptor.ErrorMessage);

            // The training session and a second, never trained comparison session.
            // The second one is needed as the real "before": its adapter is attached
            // by the same applier, but no training step is made on it.
            var session = BuildSession(
                modelConfig,
                trainingConfig,
                baseCheckpointBytes,
                tokenizerBytes,
                sessionDescriptor.Value!);
            var untrainedSession = BuildSession(
                modelConfig,
                trainingConfig,
                baseCheckpointBytes,
                tokenizerBytes,
                sessionDescriptor.Value!);
            _ = LoraApplicator.Apply(untrainedSession.Model, loraConfig);

            // The objects are independent: the model, the trainer and the optimizer are different.
            Assert.NotSame(session.Model, untrainedSession.Model);
            Assert.NotSame(session.Optimizer, untrainedSession.Optimizer);

            // A real handle of the supervised training transaction on the temporary root.
            var createdAt = new DateTimeOffset(2026, 11, 25, 6, 0, 0, TimeSpan.Zero);
            var store = new FileSupervisedTrainingTransactionStore(
                new FixedTransactionClock(createdAt));
            var transactionRequest = new SupervisedTrainingTransactionRequest(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                "sft-tx-training-0001",
                parentCheckpointStep: 1,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256,
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                SupervisedTargetMode.AllTargets);
            var leaf = store.OpenOrCreate(transactionRequest);
            Assert.True(leaf.IsSuccess, leaf.ErrorMessage);
            // The scale of the checkpoint store: the parent's step plus one.
            Assert.Equal(1, leaf.Value!.Reservation.ParentCheckpointStep);
            Assert.Equal(2, leaf.Value!.Reservation.ChildCheckpointStep);

            // An incremental trainer with the same adapter. The session factory
            // is deliberately a refusing one: the new path receives the session from outside and does not create
            // a second session of its own behind the caller's back.
            var sessionFactory = new CountingRefusingSupervisedSessionFactory();
            var trainer = new IncrementalTrainer(
                new SupervisedTrainingNullStorage(),
                sessionFactory,
                Path.Combine(repositoryRoot, "adapters"),
                loraConfig);

            // A snapshot of the whole temporary root before the calls: it shows that
            // the training step does not write to disk and does not create preference transactions.
            var treeBeforeCalls = SnapshotTree(repositoryRoot);

            // NEGATIVE CASE 1: an absent admission.
            var withoutAdmission = await trainer.TrainSupervisedTransactionAsync(
                new SupervisedTransactionTrainingRequest(
                    admission: null,
                    leaf.Value!,
                    session));
            Assert.False(withoutAdmission.IsSuccess);
            Assert.Equal(
                "SFT_SOURCE_ADMISSION_REQUIRED",
                withoutAdmission.ErrorCode);

            // NEGATIVE CASE 2: an absent handle of the training transaction.
            var withoutTransaction = await trainer.TrainSupervisedTransactionAsync(
                new SupervisedTransactionTrainingRequest(
                    admission,
                    transaction: null,
                    session));
            Assert.False(withoutTransaction.IsSuccess);
            Assert.Equal(
                "SFT_TRAINING_TRANSACTION_REQUIRED",
                withoutTransaction.ErrorCode);
            // Two refusals are two different named codes and not one common code.
            Assert.NotEqual(withoutAdmission.ErrorCode, withoutTransaction.ErrorCode);

            // Both refusals cost zero training updates and zero calls of the model:
            // the adapter is not attached to the session's model, the live optimizer
            // is empty, and its step equals zero.
            var keysAfterRefusals = CheckpointKeys(session.Model);
            Assert.DoesNotContain(
                optimizerBindingKeys[0],
                keysAfterRefusals,
                StringComparer.Ordinal);
            var metadataAfterRefusals = PortableMetadata(session);
            Assert.Equal(0, metadataAfterRefusals.Step);
            Assert.Empty(metadataAfterRefusals.Entries);

            // THE POSITIVE CASE: a real admission and a real transaction handle.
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
            // And the same step is visible in the live optimizer of the session.
            Assert.Equal(
                receipt.OptimizerStepAfterTraining,
                PortableMetadata(session).Step);
            // There is one loss, one per lesson, and it is finite.
            Assert.Single(receipt.SupervisedLosses);
            Assert.True(float.IsFinite(receipt.SupervisedLosses[0]));

            // THE MOMENTS CHANGED: the same two names that were imported
            // carry other accumulated estimates after the step.
            var stateAfterTraining = session.Optimizer.ExportPortableState(
                session.Model.GetCheckpointParameterEntries()
                    .Where(entry => optimizerBindingKeys
                        .Contains(entry.Key, StringComparer.Ordinal))
                    .Select(entry => new AdamWParameterBinding(
                        entry.Key,
                        entry.Parameter))
                    .ToArray());
            Assert.Equal(portableState.Entries.Count, stateAfterTraining.Entries.Count);
            var changedMomentKeys = stateAfterTraining.Entries
                .Where(after => portableState.Entries
                    .Any(before => StringComparer.Ordinal.Equals(before.Key, after.Key)
                                   && !before.FirstMoment.SequenceEqual(after.FirstMoment)))
                .Select(after => after.Key)
                .ToArray();
            Assert.NotEmpty(changedMomentKeys);

            // THE ADAPTER WEIGHTS AFTER THE STEP DIFFER FROM THE WEIGHTS BEFORE THE STEP.
            // The "before" is taken from the second, never trained session: its
            // adapter is attached by the same applier.
            var changedAdapterKeys = ChangedParameterKeys(
                session.Model,
                untrainedSession.Model,
                attachedAdapterKeys);
            Assert.NotEmpty(changedAdapterKeys);

            // THE FROZEN BASE IS THE SAME BIT FOR BIT: not one difference from the same
            // base read from the same bytes and never trained on anything.
            var changedBaseKeys = ChangedParameterKeys(
                session.Model,
                untrainedSession.Model,
                CheckpointKeys(session.Model)
                    .Except(attachedAdapterKeys, StringComparer.Ordinal)
                    .ToArray());
            Assert.Empty(changedBaseKeys);

            // THE ORDER IS OBSERVED: the bindings are built and checked BEFORE the optimizer
            // state is imported, the import goes BEFORE the training step. The first is visible
            // by the receipt of the resumption, the second by the fact that the step before the training
            // equals the transferred value, while before the call it was zero.
            var resumeReceipt = receipt.ResumeReceipt;
            Assert.True(
                StepPosition(
                    resumeReceipt,
                    SupervisedContinuationResumeStep.BuildAndVerifyOptimizerBindings)
                < StepPosition(
                    resumeReceipt,
                    SupervisedContinuationResumeStep.ImportOptimizerState));
            Assert.Equal(
                new[]
                {
                    SupervisedContinuationResumeStep.VerifyPresentedStateBytes,
                    SupervisedContinuationResumeStep.VerifyFinalAdapterAttachment,
                    SupervisedContinuationResumeStep.BuildAndVerifyOptimizerBindings,
                    SupervisedContinuationResumeStep.ImportOptimizerState,
                    SupervisedContinuationResumeStep.RestoreRandomState,
                },
                resumeReceipt.CompletedSteps);
            Assert.Equal(0, resumeReceipt.OptimizerStepBeforeImport);
            Assert.Equal(portableState.Step, resumeReceipt.OptimizerStepAfterImport);
            Assert.Equal(2, resumeReceipt.ImportedOptimizerEntryCount);
            Assert.Equal(0, resumeReceipt.PerformedSupervisedUpdateCount);

            // THE TWO STEP SCALES DID NOT MERGE: the checkpoint step is the parent's step
            // plus one, the optimizer step is its own value. Separate fields.
            Assert.Equal(1, receipt.ParentCheckpointStep);
            Assert.Equal(2, receipt.ChildCheckpointStep);
            Assert.Equal(
                receipt.ParentCheckpointStep + 1,
                receipt.ChildCheckpointStep);
            Assert.Equal(2, receipt.OptimizerStepAfterTraining);
            Assert.Equal(1, receipt.Cursor);

            // THE PREFERENCE TRAINING PATH IS NOT AFFECTED: no preference transaction is
            // opened, it has no updates, there are no publications.
            Assert.Equal(0, receipt.OpenedPreferenceTransactionCount);
            Assert.Equal(0, receipt.PerformedPreferenceUpdateCount);
            Assert.Equal(0, receipt.PublishedCheckpointCount);
            // And on disk nothing changed over all three calls: not a single new
            // preference transaction branch, not a single new file.
            Assert.Equal(treeBeforeCalls, SnapshotTree(repositoryRoot));
            // The new path did not create a second session of its own.
            Assert.Equal(0, sessionFactory.CreateCount);

            // THE FORMER PATHS ARE CALLED AS BEFORE. The former path without a preference
            // transaction still goes through the session factory, and the former
            // check of an empty lesson set refuses with its former code.
            var legacyEmpty = await trainer.TrainAsync(Domain, [], []);
            Assert.False(legacyEmpty.IsSuccess);
            Assert.Equal("EMPTY_EXAMPLES", legacyEmpty.ErrorCode);
            var legacyWithLesson = await trainer.TrainAsync(
                Domain,
                [Lesson("a", "b", "fbe/mc/tiny/row1")],
                []);
            Assert.False(legacyWithLesson.IsSuccess);
            Assert.Equal("TEST_FACTORY_REFUSED", legacyWithLesson.ErrorCode);
            Assert.Equal(1, sessionFactory.CreateCount);
            // The former adapter of a preference transaction still requires the
            // transaction itself: an empty or null preference transaction is not created.
            Assert.Throws<ArgumentNullException>(() =>
            {
                // The refusal is born synchronously, when the argument itself is computed,
                // so no task is created here and there is nothing to wait for.
                _ = ((ITransactionalIncrementalTrainer)trainer)
                    .TrainTransactionAsync(
                        Domain,
                        [Lesson("a", "b", "fbe/mc/tiny/row1")],
                        [],
                        null!,
                        default);
            });

            // The human-readable numbers of this fact are in the run log.
            _output.WriteLine(
                "учебныхОбновлений=" + receipt.PerformedSupervisedUpdateCount
                + " шагОптимизатораДо=" + receipt.OptimizerStepBeforeTraining
                + " шагОптимизатораПосле=" + receipt.OptimizerStepAfterTraining
                + " шагРодителя=" + receipt.ParentCheckpointStep
                + " шагКонтрольнойТочки=" + receipt.ChildCheckpointStep
                + " курсор=" + receipt.Cursor
                + " предъявлено=" + receipt.PresentedLessonCount
                + " допущено=" + receipt.AdmittedLessonCount
                + " отложено=" + receipt.DeferredLessonCount
                + " параметровПриспособления=" + receipt.AdapterParameterCount
                + " изменившихсяМоментов=" + changedMomentKeys.Length
                + " изменившихсяВесовПриспособления=" + changedAdapterKeys.Length
                + " изменившихсяВесовОсновы=" + changedBaseKeys.Length
                + " шаговВозобновления=" + resumeReceipt.CompletedSteps.Count
                + " частейСостоянияСверено=" + resumeReceipt.VerifiedStatePartCount
                + " потеряУрока=" + receipt.SupervisedLosses[0]
                + " отказБезДопуска=" + withoutAdmission.ErrorCode
                + " отказБезСделки=" + withoutTransaction.ErrorCode
                + " сделокПредпочтений=" + receipt.OpenedPreferenceTransactionCount
                + " публикаций=" + receipt.PublishedCheckpointCount);
        }
        finally
        {
            // The temporary root of this check is deleted as a whole.
            DeleteTemporaryRepositoryRoot(repositoryRoot);
        }
    }

    // The session is assembled by the real session assembly from bytes in memory.
    private static IncrementalTrainingSession BuildSession(
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        byte[] baseCheckpointBytes,
        byte[] tokenizerBytes,
        SupervisedContinuationSessionDescriptor sessionDescriptor)
    {
        // The kind of initialisation is a supervised training continuation.
        var built = IncrementalTrainingSessionBuilder.Build(
            modelConfig,
            trainingConfig,
            () => new MemoryStream(baseCheckpointBytes, writable: false),
            () => new MemoryStream(tokenizerBytes, writable: false),
            parentAdapterCheckpoint: null,
            cancellationToken: default,
            checkpointStart: IncrementalTrainingCheckpointStartMetadata
                .FromSupervisedContinuation(sessionDescriptor));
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
    // the trained and the untrained model.
    private static string[] ChangedParameterKeys(
        LlmModel trainedModel,
        LlmModel untrainedModel,
        IReadOnlyList<string> keys)
    {
        // The parameters of both models by their stable names.
        var trained = trainedModel.GetCheckpointParameterEntries()
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);
        var untrained = untrainedModel.GetCheckpointParameterEntries()
            .ToDictionary(entry => entry.Key, entry => entry.Parameter, StringComparer.Ordinal);
        // The names that diverged are collected in the original order of the list of names.
        var changed = new List<string>();
        foreach (var key in keys)
        {
            // Both models must have the name: otherwise there is nothing to compare.
            Assert.True(trained.ContainsKey(key));
            Assert.True(untrained.ContainsKey(key));
            // A different length of the values is already a divergence.
            if (!BitwiseEqual(trained[key], untrained[key]))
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

    // The position of a named step in the observable receipt of the resumption.
    private static int StepPosition(
        SupervisedContinuationResumeReceipt receipt,
        SupervisedContinuationResumeStep step)
    {
        // The steps are enumerated in their actual order.
        for (var index = 0; index < receipt.CompletedSteps.Count; index++)
        {
            if (receipt.CompletedSteps[index] == step)
                return index;
        }

        return -1;
    }

    // The stable names of the model's parameters in their canonical order.
    private static string[] CheckpointKeys(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Select(entry => entry.Key)
            .ToArray();

    // The runtime environment compatibility of the chosen model.
    private static RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility()
        => new(
            ConfigSha256: Sha256Hex(Utf8Bytes("runtime-config")),
            TopologySha256: Sha256Hex(Utf8Bytes("runtime-topology")),
            TokenizerSha256: Sha256Hex(Utf8Bytes("runtime-tokenizer")),
            TrainerSha256: Sha256Hex(Utf8Bytes("runtime-trainer")),
            SchemaSha256: Sha256Hex(Utf8Bytes("runtime-schema")),
            CompatibilityKey: "supervised-transaction-training-v1");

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

    // The bytes of an already built vocabulary.
    private static byte[] SaveTokenizerBytes(BpeTokenizer tokenizer)
    {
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

    // A snapshot of the whole tree of the root: the path, the byte count and the fingerprint of each file.
    private static List<string> SnapshotTree(string root)
        => Directory
            .EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => string.Join(
                '|',
                Path.GetRelativePath(root, path),
                new FileInfo(path).Length.ToString(),
                Sha256Hex(File.ReadAllBytes(path))))
            .ToList();

    // A temporary repository root with the identifying files of the project.
    private static string CreateTemporaryRepositoryRoot()
    {
        // A unique directory in the system's temporary directory.
        var root = Path.GetFullPath(Path.Combine(
            Path.GetTempPath(),
            "sft-training-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        // The identifying file of the project's solution.
        File.WriteAllBytes(
            Path.Combine(root, "LlmFromScratch.sln"),
            Utf8Bytes("опознавательный файл проекта для этой проверки"));
        // The identifying directories of the incremental training and preference projects.
        Directory.CreateDirectory(Path.Combine(root, "14.ContinuousLearning"));
        Directory.CreateDirectory(Path.Combine(root, "11.DPO"));
        return root;
    }

    // Deletes the temporary root of this check as a whole.
    private static void DeleteTemporaryRepositoryRoot(string root)
    {
        try
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
        catch (IOException)
        {
            // A failed cleaning of the temporary directory does not change the outcome of the check.
        }
    }

    // The hash of a byte set in lowercase hexadecimal digits.
    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // Bytes from text strictly as UTF-8 without a byte order mark.
    private static byte[] Utf8Bytes(string text)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);

    // A source of fixed time for the reservation descriptor of this check.
    private sealed class FixedTransactionClock : ISupervisedTrainingTransactionClock
    {
        // The instant that this time source always returns.
        private readonly DateTimeOffset _instant;

        // Creates a time source with the given fixed instant.
        internal FixedTransactionClock(DateTimeOffset instant) => _instant = instant;

        // Returns the very same instant to each call.
        public OperationResult<DateTimeOffset> GetUtcNow()
            => OperationResult<DateTimeOffset>.Ok(_instant);
    }

    // A storage of agent sessions that stores nothing: the training step does not
    // need it, but the trainer's constructor requires it as the first and only one.
    private sealed class SupervisedTrainingNullStorage : ISessionStorage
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

    // A session factory that counts the calls and always refuses. The new path
    // receives the session from outside and does not call the factory; the former path does
    // call it, and this difference is asserted in the check by the number of calls.
    private sealed class CountingRefusingSupervisedSessionFactory
        : IIncrementalTrainingSessionFactory
    {
        // How many times the factory was asked for a session.
        internal int CreateCount { get; private set; }

        // The call is counted and receives a named refusal.
        public OperationResult<IncrementalTrainingSession> Create(string domain)
        {
            CreateCount++;
            return OperationResult<IncrementalTrainingSession>.Fail(
                "Эта проверка не создаёт сессию через фабрику.",
                "TEST_FACTORY_REFUSED");
        }
    }
}
