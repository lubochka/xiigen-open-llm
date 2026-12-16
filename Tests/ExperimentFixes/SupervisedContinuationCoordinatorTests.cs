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
using ModelServer;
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

// Narrow checks of the server configuration and of the coordinator of supervised-only
// training continuation: with a configured grant the coordinator, by one
// opaque selection, goes the path up to a real training step, while with
// no configuration, with a foreign kind of work and with a shifted parent
// it refuses with named codes without making a single training update.
//
// The seam is real on both sides. The grants directory is a real directory on a
// real temporary root with the identifying files of the project. The parent is
// a real canonical checkpoint written by the existing manifest
// sealer and found by the existing strict search for the latest
// compatible checkpoint. The parts of the parent's state are real bytes: the optimizer
// state is given by a live optimizer after one real step through
// the existing portable state export, the generator snapshot is taken by the
// model itself, the continuation descriptor is made by its own canonical
// serializer, and the sealed lesson set is sealed by its own
// manifest owner. There are no fake meters and no fake step executors:
// the training step is made by the accepted training transaction method of the incremental trainer.
//
// Each positive case makes one training update; the negative ones make zero. The optimizer
// step grew by one; the adapter weights changed while the frozen base stayed
// unchanged bit for bit; the order "the selection's transaction is opened BEFORE the admission
// check for a new edit" is observable by the receipt and not by a comment; the three different
// step scales did not merge; the preference training queue is not affected: over
// all the calls not a single preference transaction appeared on disk; the own v3 checkpoint is published.
public sealed partial class SupervisedContinuationCoordinatorTests
{
    // The human-readable numbers of this fact are written into the run log: on a green
    // run they are visible in the log itself and not only on a failure.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The output sink comes from the test runner itself.
    public SupervisedContinuationCoordinatorTests(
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
    public Task ServerConfiguredSelectorTrainsExactlyOnceAfterOpeningItsOwnTransactionFirst()
        => RunCoordinatorLesson(false);

    [Fact]
    public Task NewEpochWithoutSidecarsTrainsFromZeroAfterOpeningItsOwnTransaction()
        => RunCoordinatorLesson(true);

    [Fact]
    public Task ResumeWithoutSidecarsRefusesBeforeSessionCreation()
        => RunCoordinatorLesson(true, missingResumeOnly: true);

    [Fact]
    public Task NewEpochRejectsMissingInputsAndResumeAdmissionBeforeModelMutation()
        => RunCoordinatorLesson(true, guardOnly: true);

    [Fact]
    public Task ActualTrainerLearningRateAndClippingMismatchRefuseBeforeAttachment()
        => RunCoordinatorLesson(true, effectiveSettingsGuardOnly: true);

    private async Task RunCoordinatorLesson(
        bool newSftEpoch, bool missingResumeOnly = false, bool guardOnly = false,
        bool effectiveSettingsGuardOnly = false)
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
                MinLr = 5e-4f, // The first step stays .001; the next rate distinguishes a pre-step snapshot.
                WarmupSteps = 0,
                TotalSteps = 10,
                GradAccumSteps = 1,
                GradClipNorm = 1f,
                WeightDecay = 0f,
                CheckpointDir = Path.Combine(repositoryRoot, "unused-checkpoints"),
            };

            // The bytes of the base checkpoint of a real model: with them the real
            // canonical parent will also be written.
            var baseCheckpointBytes = SaveCheckpointBytes(new LlmModel(modelConfig));
            // A real vocabulary: it also computes the length of the lessons in the admission and it is also
            // loaded by the session from the same bytes.
            var tokenizer = new BpeTokenizer();
            if (newSftEpoch)
            {
                var bytes = JsonSerializer.SerializeToUtf8Bytes(new
                {
                    Vocab = Enumerable.Range(0, 256).ToDictionary(
                        value => value, value => Convert.ToBase64String([(byte)value])),
                    Merges = Array.Empty<object>(),
                });
                using var stream = new MemoryStream(bytes);
                tokenizer = BpeTokenizer.Load(stream);
                Assert.Equal(256, tokenizer.VocabSize);
                Assert.Equal(new[] { 97, 10, 98 }, tokenizer.Encode("a\nb"));
            }
            if (!newSftEpoch)
                _ = tokenizer.Train("a b c\nd e f\nsupervised coordinator corpus", 256);
            var tokenizerBytes = SaveTokenizerBytes(tokenizer);
            // The fingerprint of the vocabulary is taken from those very bytes.
            var tokenizerSha256 = Sha256Hex(tokenizerBytes);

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
            if (!newSftEpoch) RunOneStep(sourceOptimizer, sourceBindings);
            // The existing portable state export: the format is not rewritten.
            var portableState = sourceOptimizer.ExportPortableState(sourceBindings);
            var optimizerStateBytes = portableState.ToBytes();
            // The key names are taken from the state itself and not written next to it.
            var optimizerBindingKeys = portableState.Entries
                .Select(entry => entry.Key)
                .ToArray();
            // The source optimizer's step after one real step equals one.
            Assert.Equal(newSftEpoch ? 0 : 1, portableState.Step);
            Assert.Equal(newSftEpoch ? 0 : 2, portableState.Entries.Count);

            // The identity of the topology and of the adapter is computed by the existing provenance.
            var topology = TrainingSourceProvenance.Identify(modelConfig);
            var lora = TrainingSourceProvenance.Identify(loraConfig);
            // The generator snapshot is taken by the model itself after the attachment; its
            // bytes are the canonical form of the same snapshot. This check does not separately
            // set or confirm the seed.
            var randomState = sourceModel.CaptureRandomState(
                topology.Sha256,
                lora.Sha256,
                randomStateStep: portableState.Step);
            var randomStateBytes = JsonSerializer.SerializeToUtf8Bytes(randomState);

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
            // The manifest and the rows file are put on disk with the bytes given by the
            // real sealing: it is precisely them that the coordinator will read.
            WriteArtifact(
                datasetAddress.Value!.ManifestPath,
                sealedDataset.Value!.ManifestUtf8Bytes.ToArray());
            WriteArtifact(
                datasetAddress.Value!.LessonsPath,
                sealedDataset.Value!.LessonsUtf8Bytes.ToArray());

            // The compatibility of the runtime environment: one and the same set of fingerprints for the
            // parent, for the grant and for the search for the latest compatible checkpoint.
            var runtimeCompatibility = RuntimeCompatibility(tokenizerSha256);

            // A REAL CANONICAL PARENT. By its former contract the checkpoint
            // manifest requires a real sealed set of
            // preference pairs, so it is created here by the real
            // owners too: this is the former preference training path, and
            // further on the check shows that the new path did not affect it.
            var dpoDatasetAddress = RepositoryOwnedTrainingArtifactLayout
                .CreateDpoDatasetAddress(
                    repositoryRoot,
                    Domain,
                    DesignPattern,
                    "v1");
            Assert.True(dpoDatasetAddress.IsSuccess, dpoDatasetAddress.ErrorMessage);
            // The identity of the pair set request is assembled by its own owner.
            var dpoIdentity = RepositoryOwnedDpoDatasetManifestSealer
                .CreateRequestIdentity(
                    [Sha256Hex(Utf8Bytes("coordinator-paid-reference"))],
                    new(
                        OpenWeightTeacherFamily.Qwen.ToString(),
                        "qwen3.5:9b",
                        HexOf('a'),
                        LegalTrainingTeacherAdmissionAuthority
                            .OllamaModelLayerSha256DigestKind,
                        HexOf('1')),
                    new("coordinator-generation", "v1", HexOf('2')),
                    new("coordinator-creator", "v1", HexOf('3')));
            Assert.True(dpoIdentity.IsSuccess, dpoIdentity.ErrorMessage);
            // The teacher's passport and one real preference pair.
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
                Sha256Hex(Utf8Bytes("coordinator-request")),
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

            // The checkpoint of step 1 itself: it is written by the existing
            // manifest sealer and not by this file by hand.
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
                    stream => stream.Write(baseCheckpointBytes, 0, baseCheckpointBytes.Length),
                    new RepositoryOwnedModelCheckpointManifestRequest(
                        ParentCheckpoint: null,
                        ColdStartReason: "tiny canonical parent for the supervised coordinator fact",
                        DpoDatasetManifest: new RepositoryOwnedDpoDatasetManifestIdentity(
                            dpoDatasetAddress.Value!.ManifestRelativePath,
                            dpoManifest.Value!.ManifestSha256),
                        RuntimeCompatibility: runtimeCompatibility,
                        CreatedAtUtc: new DateTimeOffset(
                            2026, 11, 25, 6, 0, 0, TimeSpan.Zero),
                        ProvenanceRefs: ["fbe/mc/tiny/parent"]));
            Assert.True(sealedParent.IsSuccess, sealedParent.ErrorMessage);
            var parentManifestSha256 = sealedParent.Value!.ManifestSha256;
            var parentWeightsSha256 = sealedParent.Value!.WeightsSha256;

            // THE PARTS OF THE PARENT'S STATE in the canonical branch of its
            // checkpoint: the names with the supervised training prefix are given by the accepted
            // naming layer and not by this file.
            var publishedStateAddress = RepositoryOwnedSupervisedStateFiles
                .CreatePublishedStateAddress(
                    repositoryRoot,
                    Domain,
                    DesignPattern,
                    ModelId,
                    ModelVersion,
                    checkpointStep: 1);
            Assert.True(
                publishedStateAddress.IsSuccess,
                publishedStateAddress.ErrorMessage);
            // The optimizer settings of the parent: the same numbers as in the grant.
            var optimizerSettings = new RepositoryOwnedSupervisedOptimizerSettings(
                learningRate: trainingConfig.MaxLr,
                beta1: 0.9f,
                beta2: 0.95f,
                weightDecay: trainingConfig.WeightDecay,
                epsilon: 1e-8f,
                gradientClipNorm: trainingConfig.GradClipNorm);
            // The continuation descriptor of the parent: its store step equals one,
            // so the step of its own parent equals zero.
            if (!newSftEpoch)
            {
                var parentContinuation = RepositoryOwnedSupervisedContinuationState
                    .Create(
                        Domain,
                        DesignPattern,
                        ModelId,
                        ModelVersion,
                        parentCheckpointStep: 0,
                        checkpointStep: 1,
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
                Assert.True(parentContinuation.IsSuccess, parentContinuation.ErrorMessage);
                // The bytes of the descriptor are made by its own canonical serializer.
                var parentContinuationBytes = RepositoryOwnedSupervisedContinuationState
                    .WriteCanonicalBytes(parentContinuation.Value!);
                Assert.True(
                    parentContinuationBytes.IsSuccess,
                    parentContinuationBytes.ErrorMessage);
                // The three parts of the state are put next to the manifest and the weights of the parent.
                WriteArtifact(
                    publishedStateAddress.Value!.ContinuationDescriptorPath,
                    parentContinuationBytes.Value!);
                WriteArtifact(
                    publishedStateAddress.Value!.OptimizerStatePath,
                    optimizerStateBytes);
                WriteArtifact(
                    publishedStateAddress.Value!.RandomStatePath,
                    randomStateBytes);
            }

            // THE GRANTS DIRECTORY: three real documents in three directories.
            // The first one is a fit grant for the second lesson from cursor 1.
            var goodCatalog = Path.Combine(repositoryRoot, "sft-grants-good");
            Directory.CreateDirectory(goodCatalog);
            WriteArtifact(
                Path.Combine(goodCatalog, "selector-good.json"),
                Utf8Bytes(GrantDocument(
                    selector: "sft-selector-good",
                    operationKind: RepositoryOwnedSupervisedTrainingAdmission
                        .SupervisedOnlyOperationKind,
                    transactionId: "sft-tx-coordinator-0001",
                    parentManifestSha256: parentManifestSha256,
                    parentWeightsSha256: parentWeightsSha256,
                    tokenizerSha256: tokenizerSha256,
                    runtimeCompatibility: runtimeCompatibility,
                    datasetManifestSha256: datasetManifestSha256,
                    rows: sealedDataset.Value!.Lessons,
                    nextLessonRowId: newSftEpoch ? "tiny-sft-1" : "tiny-sft-2",
                    expectedCursor: newSftEpoch ? 0 : 1,
                    contextLength: modelConfig.ContextLen,
                    optimizerSettings: optimizerSettings,
                    newSftEpoch: newSftEpoch)));
            // Two more documents for two restrictions of the lesson named by the directory.
            // The first names as the lesson weight a number that is not in the sealed
            // set: the set is not rewritten meanwhile, the refusal comes before the mutation.
            var wrongWeightCatalog = Path.Combine(
                repositoryRoot,
                "sft-grants-wrong-weight");
            Directory.CreateDirectory(wrongWeightCatalog);
            WriteArtifact(
                Path.Combine(wrongWeightCatalog, "selector-wrong-weight.json"),
                Utf8Bytes(GrantDocument(
                    selector: "sft-selector-wrong-weight",
                    operationKind: RepositoryOwnedSupervisedTrainingAdmission
                        .SupervisedOnlyOperationKind,
                    transactionId: "sft-tx-coordinator-0003",
                    parentManifestSha256: parentManifestSha256,
                    parentWeightsSha256: parentWeightsSha256,
                    tokenizerSha256: tokenizerSha256,
                    runtimeCompatibility: runtimeCompatibility,
                    datasetManifestSha256: datasetManifestSha256,
                    rows: sealedDataset.Value!.Lessons,
                    nextLessonRowId: "tiny-sft-2",
                    expectedCursor: 1,
                    contextLength: modelConfig.ContextLen,
                    optimizerSettings: optimizerSettings,
                    nextLessonWeight: 0.5d)));
            // The second names a learning rate budget below the actual rate:
            // the budget limits it from above, so such a lesson is not admitted.
            var tightBudgetCatalog = Path.Combine(
                repositoryRoot,
                "sft-grants-tight-budget");
            Directory.CreateDirectory(tightBudgetCatalog);
            WriteArtifact(
                Path.Combine(tightBudgetCatalog, "selector-tight-budget.json"),
                Utf8Bytes(GrantDocument(
                    selector: "sft-selector-tight-budget",
                    operationKind: RepositoryOwnedSupervisedTrainingAdmission
                        .SupervisedOnlyOperationKind,
                    transactionId: "sft-tx-coordinator-0004",
                    parentManifestSha256: parentManifestSha256,
                    parentWeightsSha256: parentWeightsSha256,
                    tokenizerSha256: tokenizerSha256,
                    runtimeCompatibility: runtimeCompatibility,
                    datasetManifestSha256: datasetManifestSha256,
                    rows: sealedDataset.Value!.Lessons,
                    nextLessonRowId: "tiny-sft-2",
                    expectedCursor: 1,
                    contextLength: modelConfig.ContextLen,
                    optimizerSettings: optimizerSettings,
                    nextLessonLearningRateBudget:
                        optimizerSettings.LearningRate / 2f)));
            // The second one is the same grant, but with a shifted parent: it is named by
            // the parent step 2 and by a foreign manifest fingerprint, whereas the real
            // latest compatible checkpoint is step 1. It has another child slot of its
            // own, so the refusal comes precisely about a parent conflict
            // and not about an occupied slot.
            var shiftedCatalog = Path.Combine(repositoryRoot, "sft-grants-shifted");
            Directory.CreateDirectory(shiftedCatalog);
            WriteArtifact(
                Path.Combine(shiftedCatalog, "selector-shifted.json"),
                Utf8Bytes(GrantDocument(
                    selector: "sft-selector-shifted",
                    operationKind: RepositoryOwnedSupervisedTrainingAdmission
                        .SupervisedOnlyOperationKind,
                    transactionId: "sft-tx-coordinator-0002",
                    parentManifestSha256: Sha256Hex(Utf8Bytes("another-parent-manifest")),
                    parentWeightsSha256: parentWeightsSha256,
                    tokenizerSha256: tokenizerSha256,
                    runtimeCompatibility: runtimeCompatibility,
                    datasetManifestSha256: datasetManifestSha256,
                    rows: sealedDataset.Value!.Lessons,
                    nextLessonRowId: "tiny-sft-2",
                    expectedCursor: 1,
                    contextLength: modelConfig.ContextLen,
                    optimizerSettings: optimizerSettings,
                    parentCheckpointStep: 2)));
            // The third one is a foreign kind of work: the first update of a preference root.
            // Such a right does not issue a supervised training grant.
            var foreignCatalog = Path.Combine(repositoryRoot, "sft-grants-foreign");
            Directory.CreateDirectory(foreignCatalog);
            WriteArtifact(
                Path.Combine(foreignCatalog, "selector-foreign.json"),
                Utf8Bytes(GrantDocument(
                    selector: "sft-selector-foreign",
                    operationKind: CodeDocumentationInitialTrainingConfiguration
                        .FirstRootUpdateMode,
                    transactionId: "sft-tx-coordinator-0003",
                    parentManifestSha256: parentManifestSha256,
                    parentWeightsSha256: parentWeightsSha256,
                    tokenizerSha256: tokenizerSha256,
                    runtimeCompatibility: runtimeCompatibility,
                    datasetManifestSha256: datasetManifestSha256,
                    rows: sealedDataset.Value!.Lessons,
                    nextLessonRowId: "tiny-sft-2",
                    expectedCursor: 1,
                    contextLength: modelConfig.ContextLen,
                    optimizerSettings: optimizerSettings)));

            // An incremental trainer with the same adapter. The session factory
            // is deliberately a refusing one: the new path receives the session from outside.
            var sessionFactory = new CountingRefusingSupervisedSessionFactory();
            var trainer = new IncrementalTrainer(
                new SupervisedCoordinatorNullStorage(),
                sessionFactory,
                Path.Combine(repositoryRoot, "adapters"),
                loraConfig);
            // The owner of the supervised training transactions on the same temporary root.
            var transactionStore = new FileSupervisedTrainingTransactionStore(
                new FixedTransactionClock(
                    new DateTimeOffset(2026, 11, 25, 6, 0, 0, TimeSpan.Zero)));
            if (guardOnly)
            {
                RepositoryOwnedSupervisedTrainingGrant MakeGrant(
                    RepositoryOwnedSupervisedContinuationMode mode) => new(
                        RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
                        mode, Domain, SupervisedTargetMode.AllTargets, modelConfig.ContextLen,
                        expectedCursor: 0, maximumLessonsPerCall: 1,
                        parentManifestSha256, parentWeightsSha256, tokenizerSha256,
                        datasetManifestSha256,
                        sealedDataset.Value!.Lessons.Select(row =>
                            new RepositoryOwnedSupervisedGrantRow(
                                row.RowId, row.Lesson.SourceId, row.ContentSha256)).ToArray());
                var freshGrant = MakeGrant(RepositoryOwnedSupervisedContinuationMode.NewSftEpoch);
                var start = RepositorySupervisedContinuationStart.CreateRepositorySupervisedStartRequest(
                    freshGrant, repositoryRoot, DesignPattern, ModelId, ModelVersion,
                    runtimeCompatibility);
                Assert.True(start.IsSuccess, start.ErrorMessage);
                var request = start.Value!;
                var missingInputs = new[]
                {
                    SupervisedContinuationSessionDescriptor.CreateNewEpoch(null, 1, optimizerSettings, request),
                    SupervisedContinuationSessionDescriptor.CreateNewEpoch(freshGrant, 1, null, request),
                    SupervisedContinuationSessionDescriptor.CreateNewEpoch(freshGrant, 1, optimizerSettings, null),
                    SupervisedContinuationSessionDescriptor.CreateNewEpoch(freshGrant, 1, optimizerSettings,
                        request with { ColdStartPolicy = null! }),
                };
                Assert.All(missingInputs, result =>
                {
                    Assert.False(result.IsSuccess);
                    Assert.Null(result.Value);
                    Assert.Equal(SupervisedContinuationSessionDescriptor.DescriptorInvalidCode, result.ErrorCode);
                });
                var descriptor = SupervisedContinuationSessionDescriptor.CreateNewEpoch(
                    freshGrant, 1, optimizerSettings, request);
                Assert.True(descriptor.IsSuccess, descriptor.ErrorMessage);
                var built = BuildSession(modelConfig, trainingConfig, baseCheckpointBytes,
                    tokenizerBytes, descriptor.Value!);
                Assert.True(built.IsSuccess, built.ErrorMessage);
                var session = built.Value!;
                var firstLesson = sealedDataset.Value!.Lessons[0];
                var admitted = RepositoryOwnedSupervisedTrainingAdmission.Admit(
                    MakeGrant(RepositoryOwnedSupervisedContinuationMode.ResumeSft),
                    [new RepositoryOwnedSupervisedLessonRow(firstLesson.RowId, firstLesson.Lesson)],
                    (prompt, response) => SupervisedTextSequence.EncodeJointLf(tokenizer, prompt, response));
                Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
                var transaction = transactionStore.OpenOrCreate(new SupervisedTrainingTransactionRequest(
                    repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion,
                    "sft-tx-mode-mismatch", 1, parentManifestSha256, parentWeightsSha256,
                    datasetManifestSha256, RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                    SupervisedTargetMode.AllTargets));
                Assert.True(transaction.IsSuccess, transaction.ErrorMessage);
                var modelBefore = SaveCheckpointBytes(session.Model);
                var keysBefore = CheckpointKeys(session.Model);
                var filesBefore = SnapshotTree(repositoryRoot);
                var refused = await trainer.TrainSupervisedTransactionAsync(
                    new SupervisedTransactionTrainingRequest(admitted.Value!, transaction.Value!, session));
                Assert.False(refused.IsSuccess);
                Assert.Equal(SupervisedTransactionTrainingReceipt.ContinuationMismatchCode, refused.ErrorCode);
                Assert.Equal(keysBefore, CheckpointKeys(session.Model));
                Assert.Equal(modelBefore, SaveCheckpointBytes(session.Model));
                var metadata = session.Optimizer.ReadPortableMetadata(session.Model.GetCheckpointParameterEntries()
                    .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter)).ToArray());
                Assert.True(metadata.IsSuccess, metadata.ErrorMessage);
                Assert.Equal(0, metadata.Value!.Step);
                Assert.Empty(metadata.Value.Entries);
                Assert.Equal(filesBefore, SnapshotTree(repositoryRoot));
                _output.WriteLine("missingInputs=4 typedRefusals=4 modeMismatch=1 attachment=0 optimizerStep=0 optimizerEntries=0 modelBytesUnchanged=true filesUnchanged=true");
                return;
            }
            if (effectiveSettingsGuardOnly)
            {
                // Catalog and budget remain .001/1; only the real Trainer configuration diverges.
                foreach (var mismatch in new[] { (Rate: .01f, Field: "LearningRate"),
                                                (Rate: .001f, Field: "GradientClipNorm") })
                {
                    IncrementalTrainingSession? refusedSession = null;
                    byte[]? modelBefore = null, optimizerBefore = null, randomBefore = null;
                    string[]? keysBefore = null;
                    var created = 0;
                    OperationResult<IncrementalTrainingSession> CreateMismatchedSession(
                        SupervisedContinuationSessionDescriptor descriptor, CancellationToken cancellationToken)
                    {
                        created++;
                        var built = BuildSession(modelConfig,
                            trainingConfig with { MaxLr = mismatch.Rate, MinLr = mismatch.Rate, GradClipNorm = 10f },
                            baseCheckpointBytes, tokenizerBytes, descriptor);
                        Assert.True(built.IsSuccess, built.ErrorMessage);
                        refusedSession = built.Value!;
                        modelBefore = SaveCheckpointBytes(refusedSession.Model);
                        keysBefore = CheckpointKeys(refusedSession.Model);
                        optimizerBefore = refusedSession.SaveSupervisedOnlyContinuation().Value!.OptimizerState.ToBytes();
                        randomBefore = JsonSerializer.SerializeToUtf8Bytes(refusedSession.Model.CaptureRandomState(
                            topology.Sha256, lora.Sha256, randomStateStep: 0));
                        return built;
                    }
                    var mismatchedCoordinator = NewCoordinator(repositoryRoot, transactionStore, trainer,
                        CreateMismatchedSession, goodCatalog);
                    var refused = await mismatchedCoordinator.ExecuteAsync("sft-selector-good");
                    // A refusal of the execution stage comes in a SUCCESSFUL envelope: the failure flag
                    // and its code lie inside the receipt, so that the steps already completed stay
                    // visible from outside. This does not create an empty permission: the endpoint derives
                    // its success flag and the status code of the response from the outcome of the receipt.
                    Assert.True(refused.IsSuccess, refused.ErrorMessage);
                    var refusedReceipt = refused.Value!;
                    Assert.Equal(CodeDocumentationSupervisedContinuationOutcome.Failed, refusedReceipt.Outcome);
                    Assert.Equal(SupervisedContinuationSessionDescriptor.OptimizerSettingsMismatchCode,
                        refusedReceipt.ErrorCode);
                    Assert.Contains(mismatch.Field, refusedReceipt.ErrorMessage);
                    Assert.Equal(1, created);
                    Assert.NotNull(refusedSession);
                    Assert.Null(refusedSession!.VerifiedSupervisedOptimizerSettings);
                    Assert.Equal(keysBefore, CheckpointKeys(refusedSession.Model)); // No LoRA attachment occurred.
                    Assert.Equal(modelBefore, SaveCheckpointBytes(refusedSession.Model));
                    Assert.All(refusedSession.Model.GetCheckpointParameterEntries(),
                        entry => Assert.Null(entry.Parameter.Value.Grad));
                    var optimizerAfter = refusedSession.SaveSupervisedOnlyContinuation();
                    Assert.True(optimizerAfter.IsSuccess, optimizerAfter.ErrorMessage);
                    Assert.Equal(0, optimizerAfter.Value!.OptimizerState.Step);
                    Assert.Empty(optimizerAfter.Value.OptimizerState.Entries);
                    Assert.Equal(optimizerBefore, optimizerAfter.Value.OptimizerState.ToBytes());
                    Assert.Equal(randomBefore, JsonSerializer.SerializeToUtf8Bytes(refusedSession.Model.CaptureRandomState(
                        topology.Sha256, lora.Sha256, randomStateStep: 0)));
                    Assert.Empty(Directory.GetFiles(repositoryRoot, "candidate.lora", SearchOption.AllDirectories));
                    _output.WriteLine($"field={mismatch.Field} actualLR={mismatch.Rate:R} actualClip=10 admittedLR=.001 admittedClip=1 attachment=0 gradients=0 optimizerStep=0 optimizerEntries=0 modelOptimizerRngUnchanged=true");
                }
                return;
            }
            // Creating the session: a real session assembly from bytes in memory.
            // The calls are counted so that it is visible when the model was opened.
            var sessionCreations = 0;
            // The session that the coordinator will receive: it is its model that will be trained.
            IncrementalTrainingSession? trainedSession = null;
            // A second, never trained session is needed as the real "before".
            IncrementalTrainingSession? untrainedSession = null;
            OperationResult<IncrementalTrainingSession> CreateSession(
                SupervisedContinuationSessionDescriptor descriptor,
                CancellationToken cancellationToken)
            {
                // Each creation of a session is counted.
                sessionCreations++;
                // The session is assembled by the real session assembly.
                var built = BuildSession(
                    modelConfig,
                    trainingConfig,
                    baseCheckpointBytes,
                    tokenizerBytes,
                    descriptor);
                // A successfully assembled session is remembered: its model is being trained.
                if (built.IsSuccess && built.Value is not null)
                    trainedSession = built.Value;
                // A comparison session is created next to it in the same way, and its
                // adapter is attached by the same applier.
                untrainedSession ??= BuildUntrainedSession(
                    modelConfig,
                    trainingConfig,
                    baseCheckpointBytes,
                    tokenizerBytes,
                    descriptor,
                    loraConfig);
                return built;
            }

            var missingResumeCatalog = Path.Combine(repositoryRoot, "sft-grants-missing-resume");
            if (newSftEpoch)
            {
                Directory.CreateDirectory(missingResumeCatalog);
                var grantPath = Path.Combine(goodCatalog, "selector-good.json");
                WriteArtifact(Path.Combine(missingResumeCatalog, "selector-missing.json"),
                    Utf8Bytes(File.ReadAllText(grantPath)
                        .Replace("NewSftEpoch", "ResumeSft")
                        .Replace("sft-selector-good", "sft-selector-missing")
                        .Replace("sft-tx-coordinator-0001", "sft-tx-coordinator-missing")));
            }

            // A snapshot of the whole temporary root before the calls of the coordinator.
            var treeBeforeCalls = SnapshotTree(repositoryRoot);
            // A snapshot of the parent's leaf: its former bytes must not change.
            var checkpointLeafRoot = checkpointAddress.Value!.CheckpointRoot;
            var checkpointTreeBefore = SnapshotTree(checkpointLeafRoot);

            // NEGATIVE CASE 1: there is no configuration at all.
            var unconfigured = NewCoordinator(
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession,
                catalogRoot: null);
            var withoutConfiguration = await unconfigured.ExecuteAsync(
                "sft-selector-good");
            Assert.False(withoutConfiguration.IsSuccess);
            Assert.Equal(
                "SFT_CONTINUATION_NOT_CONFIGURED",
                withoutConfiguration.ErrorCode);
            // The model was not opened even once meanwhile.
            Assert.Equal(0, sessionCreations);

            // NEGATIVE CASE 2: a foreign kind of work. Neither a research right,
            // nor a preference reservation, nor the first update of a preference root
            // issues a supervised training grant.
            var foreignCoordinator = NewCoordinator(
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession,
                foreignCatalog);
            var withForeignAuthority = await foreignCoordinator.ExecuteAsync(
                "sft-selector-foreign");
            Assert.False(withForeignAuthority.IsSuccess);
            Assert.Equal(
                "SFT_SOURCE_ADMISSION_REQUIRED",
                withForeignAuthority.ErrorCode);
            Assert.Equal(0, sessionCreations);

            // NEGATIVE CASE 3: a shifted parent.
            var shiftedCoordinator = NewCoordinator(
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession,
                shiftedCatalog);
            var withShiftedParent = await shiftedCoordinator.ExecuteAsync(
                "sft-selector-shifted");
            Assert.False(withShiftedParent.IsSuccess);
            Assert.Equal(
                "SFT_CONTINUATION_PARENT_CONFLICT",
                withShiftedParent.ErrorCode);
            // The refusal about a parent conflict also cost zero accesses to the model.
            Assert.Equal(0, sessionCreations);
            // NEGATIVE CASE 4: the directory named another number as the lesson weight.
            // The weight of the grant and the weight of the sealed lesson are compared before the mutation, and
            // on a divergence the sealed set is not rewritten.
            var wrongWeightCoordinator = NewCoordinator(
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession,
                wrongWeightCatalog);
            var withWrongLessonWeight = await wrongWeightCoordinator.ExecuteAsync(
                "sft-selector-wrong-weight");
            Assert.False(withWrongLessonWeight.IsSuccess);
            Assert.Equal(
                CodeDocumentationSupervisedContinuationCoordinator
                    .LessonWeightMismatchCode,
                withWrongLessonWeight.ErrorCode);
            // The checkpoint tree is the same after the refusal: there was no mutation.
            Assert.Equal(checkpointTreeBefore, SnapshotTree(checkpointLeafRoot));

            // NEGATIVE CASE 5: the learning rate budget is below the actual
            // rate. The budget limits it from above, so the lesson is not
            // admitted; an equality of the budget and the rate is not required meanwhile,
            // and the fit grant below passes precisely with an equality at the boundary.
            var tightBudgetCoordinator = NewCoordinator(
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession,
                tightBudgetCatalog);
            var withTightBudget = await tightBudgetCoordinator.ExecuteAsync(
                "sft-selector-tight-budget");
            Assert.False(withTightBudget.IsSuccess);
            Assert.Equal(
                CodeDocumentationSupervisedContinuationCoordinator
                    .LearningRateBudgetExceededCode,
                withTightBudget.ErrorCode);
            // Here too the checkpoint tree did not change.
            Assert.Equal(checkpointTreeBefore, SnapshotTree(checkpointLeafRoot));

            // Five refusals are five different named codes and not one common code.
            Assert.Equal(
                5,
                new[]
                {
                    withoutConfiguration.ErrorCode,
                    withForeignAuthority.ErrorCode,
                    withShiftedParent.ErrorCode,
                    withWrongLessonWeight.ErrorCode,
                    withTightBudget.ErrorCode,
                }.Distinct(StringComparer.Ordinal).Count());

            if (missingResumeOnly)
            {
                var missingResume = NewCoordinator(repositoryRoot, transactionStore,
                    trainer, CreateSession, missingResumeCatalog);
                var refused = await missingResume.ExecuteAsync("sft-selector-missing");
                Assert.False(refused.IsSuccess);
                Assert.Equal(CodeDocumentationSupervisedContinuationCoordinator.ParentStateMissingCode,
                    refused.ErrorCode);
                Assert.Equal(0, sessionCreations);
                return;
            }

            // THE POSITIVE CASE: a configured grant and one selection.
            var coordinator = NewCoordinator(
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession,
                goodCatalog);
            var executed = await coordinator.ExecuteAsync("sft-selector-good");
            Assert.True(executed.IsSuccess, executed.ErrorMessage);
            var receipt = executed.Value!;
            // The model was opened exactly once: in the positive case.
            Assert.Equal(1, sessionCreations);

            // THE ORDER IS OBSERVED: for a fresh selection the reservation of the child slot
            // is created LATER than the admission check for a new edit. Only an
            // already verified non-empty lesson plan has the right to take a new slot, otherwise
            // a fully deferred batch would create a reservation and hold the slot
            // without a single update of the model. This is the contract of the card on short
            // lessons, and it is observable in the receipt itself and not promised
            // by a comment. On a resumption the same step happens to be early: there
            // the transaction already exists and is only read, this reading does not
            // create a reservation, so an accepted repeat of the same selection is checked and
            // returned before the admission and is not considered outdated.
            Assert.InRange(
                StepPosition(
                    receipt,
                    CodeDocumentationSupervisedContinuationStep
                        .VerifyNewMutationAdmission),
                0,
                receipt.CompletedSteps.Count - 1);
            Assert.True(
                StepPosition(
                    receipt,
                    CodeDocumentationSupervisedContinuationStep
                        .VerifyNewMutationAdmission)
                < StepPosition(
                    receipt,
                    CodeDocumentationSupervisedContinuationStep.OpenOwnTransaction));
            Assert.Equal(
                new[]
                {
                    CodeDocumentationSupervisedContinuationStep.ResolveGrant,
                    CodeDocumentationSupervisedContinuationStep
                        .VerifyNewMutationAdmission,
                    CodeDocumentationSupervisedContinuationStep.BuildStartRequest,
                    CodeDocumentationSupervisedContinuationStep.CreateSession,
                    CodeDocumentationSupervisedContinuationStep.OpenOwnTransaction,
                    CodeDocumentationSupervisedContinuationStep
                        .TrainSupervisedTransaction,
                    CodeDocumentationSupervisedContinuationStep.AcceptCandidate,
                    CodeDocumentationSupervisedContinuationStep.PublishCheckpoint,
                },
                receipt.CompletedSteps);

            // EXACTLY ONE training update: the optimizer step grew by one.
            Assert.Equal(1, receipt.PerformedSupervisedUpdateCount);
            var trainingReceipt = receipt.TrainingReceipt!;
            Assert.Equal(newSftEpoch
                    ? RepositoryOwnedSupervisedContinuationMode.NewSftEpoch
                    : RepositoryOwnedSupervisedContinuationMode.ResumeSft,
                trainingReceipt.ResumeReceipt.InitializationMode);
            if (newSftEpoch)
            {
                Assert.False(File.Exists(publishedStateAddress.Value!.ContinuationDescriptorPath));
                Assert.False(File.Exists(publishedStateAddress.Value.OptimizerStatePath));
                Assert.False(File.Exists(publishedStateAddress.Value.RandomStatePath));
                Assert.Equal(0, trainingReceipt.ResumeReceipt.ImportedOptimizerEntryCount);
                Assert.Equal(0, trainingReceipt.ResumeReceipt.RestoredRandomStateEntryCount);
                Assert.DoesNotContain(SupervisedContinuationResumeStep.ImportOptimizerState,
                    trainingReceipt.ResumeReceipt.CompletedSteps);
                Assert.Contains(SupervisedContinuationResumeStep.VerifyFreshOptimizer,
                    trainingReceipt.ResumeReceipt.CompletedSteps);
            }
            Assert.Equal(
                portableState.Step,
                trainingReceipt.OptimizerStepBeforeTraining);
            Assert.Equal(
                trainingReceipt.OptimizerStepBeforeTraining + 1,
                trainingReceipt.OptimizerStepAfterTraining);
            Assert.Single(trainingReceipt.SupervisedLosses);
            Assert.True(float.IsFinite(trainingReceipt.SupervisedLosses[0]));

            // THE ADAPTER WEIGHTS CHANGED, WHILE THE FROZEN BASE IS
            // THE SAME BIT FOR BIT: the "before" is taken from the second, never trained session.
            Assert.NotNull(trainedSession);
            Assert.NotNull(untrainedSession);
            // The objects are independent: the model and the optimizer of the two sessions are different.
            Assert.NotSame(trainedSession!.Model, untrainedSession!.Model);
            Assert.NotSame(trainedSession!.Optimizer, untrainedSession!.Optimizer);
            var trainedModel = trainedSession!.Model;
            var changedAdapterKeys = ChangedParameterKeys(
                trainedModel,
                untrainedSession!.Model,
                attachedAdapterKeys);
            Assert.NotEmpty(changedAdapterKeys);
            var changedBaseKeys = ChangedParameterKeys(
                trainedModel,
                untrainedSession!.Model,
                CheckpointKeys(trainedModel)
                    .Except(attachedAdapterKeys, StringComparer.Ordinal)
                    .ToArray());
            Assert.Empty(changedBaseKeys);

            // THE THREE STEP SCALES DID NOT MERGE: the parent's step, the child checkpoint's step as
            // the parent's step plus one, and the optimizer's own step.
            Assert.Equal(1, receipt.ParentCheckpointStep);
            Assert.Equal(2, receipt.ChildCheckpointStep);
            Assert.Equal(
                receipt.ParentCheckpointStep + 1,
                receipt.ChildCheckpointStep);
            Assert.Equal(newSftEpoch ? 1 : 2, trainingReceipt.OptimizerStepAfterTraining);
            Assert.Equal(newSftEpoch ? 1 : 2, receipt.Cursor);

            // The publication is completed; the strict reader opens the full v3 set.
            Assert.False(receipt.PublicationNotImplemented);
            Assert.Equal(string.Empty, receipt.PublicationNotImplementedCode);
            Assert.Equal(1, receipt.PublishedCheckpointCount);
            Assert.Equal(CodeDocumentationSupervisedContinuationOutcome.TrainedAndPublished, receipt.Outcome);
            var childAddress = RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, 2);
            Assert.True(childAddress.IsSuccess, childAddress.ErrorMessage);
            var loadedChild = new RepositoryOwnedModelCheckpointLoader().LoadLatestSupervisedCompatible(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, runtimeCompatibility);
            Assert.True(loadedChild.IsSuccess, loadedChild.ErrorMessage);
            using (var child = loadedChild.Value!)
            {
                Assert.Equal(2, child.Manifest.Step);
                Assert.Equal(SaveCheckpointBytes(trainedSession.Model),
                    File.ReadAllBytes(childAddress.Value!.Checkpoint.WeightsPath));
            }
            Assert.Equal(
                checkpointTreeBefore,
                SnapshotTree(checkpointLeafRoot));

            // THE PREFERENCE TRAINING PATH IS NOT AFFECTED. It is asserted by the immutability
            // of the tree: only the transaction branches and the own child checkpoint are added.
            // Not a single preference transaction arose.
            Assert.Equal(0, receipt.OpenedPreferenceTransactionCount);
            Assert.Equal(0, trainingReceipt.OpenedPreferenceTransactionCount);
            Assert.Equal(0, trainingReceipt.PerformedPreferenceUpdateCount);
            var treeAfterCalls = SnapshotTree(repositoryRoot);
            var addedPaths = treeAfterCalls
                .Except(treeBeforeCalls, StringComparer.Ordinal)
                .Select(row => row.Split('|')[0])
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(addedPaths);
            Assert.All(
                addedPaths,
                path => Assert.True(
                    path.Contains(RepositoryOwnedSupervisedStateFiles.TransactionsDirectoryName,
                        StringComparison.Ordinal)
                    || path.StartsWith(childAddress.Value!.Checkpoint.CheckpointRoot
                        + Path.DirectorySeparatorChar, StringComparison.Ordinal)));
            Assert.DoesNotContain(
                addedPaths,
                path => path.Contains("dpo", StringComparison.OrdinalIgnoreCase));
            // Nothing of the former tree disappeared or changed.
            Assert.Empty(treeBeforeCalls.Except(treeAfterCalls, StringComparer.Ordinal));
            // The new path did not create a second session of its own through the factory.
            Assert.Equal(0, sessionFactory.CreateCount);

            // The same request opens the full accepted set from disk.
            var acceptedLesson = sealedDataset.Value!.Lessons.Single(
                row => row.RowId == (newSftEpoch ? "tiny-sft-1" : "tiny-sft-2"));
            var candidateRequest = new SupervisedTrainingTransactionRequest(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion,
                "sft-tx-coordinator-0001", 1, parentManifestSha256, parentWeightsSha256,
                datasetManifestSha256, RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                SupervisedTargetMode.AllTargets,
                new RepositoryOwnedSupervisedGrantRow(acceptedLesson.RowId,
                    acceptedLesson.Lesson.SourceId, acceptedLesson.ContentSha256));
            var reopened = transactionStore.OpenOrCreate(candidateRequest);
            Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
            Assert.True(reopened.Value!.IsCandidateAccepted);
            var accepted = reopened.Value.AcceptedCandidate!;
            Assert.Equal(4, accepted.VerifiedPartCount);
            Assert.Equal(receipt.Cursor, accepted.Continuation.Cursor);
            Assert.Equal(trainingReceipt.OptimizerStepAfterTraining, accepted.Continuation.OptimizerStep);
            Assert.Equal(parentWeightsSha256, accepted.Continuation.WeightsSha256);
            // Capture describes the step just executed, while the live getter now describes its successor.
            var verifiedSettings = trainedSession.VerifiedSupervisedOptimizerSettings;
            Assert.NotNull(verifiedSettings);
            Assert.NotSame(optimizerSettings, verifiedSettings);
            Assert.Equal(.001f, verifiedSettings!.LearningRate);
            Assert.Equal(1f, verifiedSettings.GradientClipNorm);
            Assert.True(trainedSession.Trainer.NextSupervisedLearningRate < verifiedSettings.LearningRate);
            Assert.Equal(verifiedSettings.LearningRate, accepted.Continuation.OptimizerSettings.LearningRate);
            Assert.Equal(verifiedSettings.GradientClipNorm, accepted.Continuation.OptimizerSettings.GradientClipNorm);
            Assert.Equal(trainedSession.Optimizer.Beta1, accepted.Continuation.OptimizerSettings.Beta1);
            Assert.Equal(trainedSession.Optimizer.Beta2, accepted.Continuation.OptimizerSettings.Beta2);
            Assert.Equal(trainedSession.Optimizer.WeightDecay, accepted.Continuation.OptimizerSettings.WeightDecay);
            Assert.Equal(trainedSession.Optimizer.Epsilon, accepted.Continuation.OptimizerSettings.Epsilon);
            _output.WriteLine($"persistedPreStepLR={verifiedSettings.LearningRate:R} persistedClip={verifiedSettings.GradientClipNorm:R} nextSessionStepLR={trainedSession.Trainer.NextSupervisedLearningRate:R}");
            Assert.NotEqual(parentWeightsSha256, accepted.AdapterSnapshot.Sha256);
            var adapterPath = Directory.GetFiles(repositoryRoot, "candidate.lora", SearchOption.AllDirectories).Single();
            var candidateDirectory = Path.GetDirectoryName(adapterPath)!;
            using var liveAdapter = new MemoryStream();
            trainedSession.Model.SaveAdapterCheckpoint(liveAdapter);
            Assert.Equal(liveAdapter.ToArray(), File.ReadAllBytes(adapterPath));
            var liveOptimizer = trainedSession.SaveSupervisedOnlyContinuation();
            Assert.True(liveOptimizer.IsSuccess, liveOptimizer.ErrorMessage);
            Assert.Equal(liveOptimizer.Value!.OptimizerState.ToBytes(),
                File.ReadAllBytes(Path.Combine(candidateDirectory, "optimizer.bin")));
            Assert.Equal(JsonSerializer.SerializeToUtf8Bytes(trainedSession.Model.CaptureRandomState(
                    topology.Sha256, lora.Sha256, trainingReceipt.OptimizerStepAfterTraining)),
                File.ReadAllBytes(Path.Combine(candidateDirectory, "rng.json")));
            var beforeRetry = SnapshotTree(repositoryRoot);
            var retry = await coordinator.ExecuteAsync("sft-selector-good");
            Assert.True(retry.IsSuccess, retry.ErrorMessage);
            Assert.Equal(CodeDocumentationSupervisedContinuationOutcome.AlreadyPublished,
                retry.Value!.Outcome);
            Assert.Equal(0, retry.Value.PerformedSupervisedUpdateCount);
            Assert.Equal(0, retry.Value.PublishedCheckpointCount);
            Assert.False(retry.Value.PublicationNotImplemented);
            Assert.Null(retry.Value.TrainingReceipt);
            Assert.Equal(receipt.Cursor, retry.Value.Cursor);
            Assert.Equal(1, sessionCreations);
            Assert.Equal(beforeRetry, SnapshotTree(repositoryRoot));
            // A corruption of a published sidecar does not permit a new lesson.
            var childOptimizerPath = childAddress.Value!.OptimizerStatePath;
            var childOptimizerBytes = File.ReadAllBytes(childOptimizerPath);
            try
            {
                File.WriteAllBytes(childOptimizerPath, [0]);
                var damagedChild = SnapshotTree(repositoryRoot);
                var corruptPublication = await coordinator.ExecuteAsync("sft-selector-good");
                Assert.False(corruptPublication.IsSuccess);
                Assert.Equal(RepositoryOwnedSupervisedModelCheckpointManifestSealer
                    .ManifestStateBindingMismatchCode, corruptPublication.ErrorCode);
                Assert.Equal(1, sessionCreations);
                Assert.Equal(damagedChild, SnapshotTree(repositoryRoot));
                Assert.Equal(liveOptimizer.Value.OptimizerState.ToBytes(),
                    trainedSession.SaveSupervisedOnlyContinuation().Value!.OptimizerState.ToBytes());
            }
            finally
            {
                File.WriteAllBytes(childOptimizerPath, childOptimizerBytes);
            }
            Assert.Equal(beforeRetry, SnapshotTree(repositoryRoot));
            // A corrupted set is not passed off as an accepted one, there is no new lesson.
            File.WriteAllBytes(Path.Combine(candidateDirectory, "optimizer.bin"), [0]);
            var corruptRetry = await coordinator.ExecuteAsync("sft-selector-good");
            Assert.False(corruptRetry.IsSuccess);
            Assert.Equal(1, sessionCreations);
            _output.WriteLine("candidateParts=4 acceptedReopen=true strictV3Reopen=true publications=1 retryPublications=0 retryUpdates=0 retryNewSessions=0 corruptPublishedSidecarRefused=true corruptCandidateRefused=true");

            // A REPEAT OF THE SAME SELECTION BY ANOTHER CONFIGURATION IS NOT NEEDED: over the whole fact
            // there is exactly one training update, and it was made by one call.
            Assert.Equal(1, trainingReceipt.PerformedSupervisedUpdateCount);

            // A failed settings recheck must discard the old snapshot without importing or changing live state.
            var beforeRecheckModel = SaveCheckpointBytes(trainedSession.Model);
            var beforeRecheckOptimizer = trainedSession.SaveSupervisedOnlyContinuation().Value!.OptimizerState.ToBytes();
            var beforeRecheckRandom = JsonSerializer.SerializeToUtf8Bytes(trainedSession.Model.CaptureRandomState(
                topology.Sha256, lora.Sha256, trainingReceipt.OptimizerStepAfterTraining));
            var rechecked = newSftEpoch
                ? trainedSession.VerifyNewSupervisedEpochAfterFinalAttachment()
                : trainedSession.ResumeSupervisedContinuationAfterFinalAttachment();
            Assert.False(rechecked.IsSuccess);
            Assert.Equal(SupervisedContinuationSessionDescriptor.OptimizerSettingsMismatchCode, rechecked.ErrorCode);
            Assert.Contains("LearningRate", rechecked.ErrorMessage);
            Assert.Null(trainedSession.VerifiedSupervisedOptimizerSettings);
            Assert.Equal(beforeRecheckModel, SaveCheckpointBytes(trainedSession.Model));
            Assert.Equal(beforeRecheckOptimizer,
                trainedSession.SaveSupervisedOnlyContinuation().Value!.OptimizerState.ToBytes());
            Assert.Equal(beforeRecheckRandom, JsonSerializer.SerializeToUtf8Bytes(trainedSession.Model.CaptureRandomState(
                topology.Sha256, lora.Sha256, trainingReceipt.OptimizerStepAfterTraining)));
            _output.WriteLine("failedSettingsRecheckClearedSnapshot=true recheckModelOptimizerRngUnchanged=true");

            // The human-readable numbers of this fact are in the run log.
            _output.WriteLine(
                "учебныхОбновлений=" + receipt.PerformedSupervisedUpdateCount
                + " шагОптимизатораДо=" + trainingReceipt.OptimizerStepBeforeTraining
                + " шагОптимизатораПосле="
                    + trainingReceipt.OptimizerStepAfterTraining
                + " шагРодителя=" + receipt.ParentCheckpointStep
                + " шагКонтрольнойТочки=" + receipt.ChildCheckpointStep
                + " курсор=" + receipt.Cursor
                + " шаговКоординатора=" + receipt.CompletedSteps.Count
                + " созданийСессии=" + sessionCreations
                + " обращенийКФабрике=" + sessionFactory.CreateCount
                + " изменившихсяВесовПриспособления=" + changedAdapterKeys.Length
                + " изменившихсяВесовОсновы=" + changedBaseKeys.Length
                + " потеряУрока=" + trainingReceipt.SupervisedLosses[0]
                + " добавленныхПутей=" + addedPaths.Length
                + " публикаций=" + receipt.PublishedCheckpointCount
                + " отказБезНастройки=" + withoutConfiguration.ErrorCode
                + " отказЧужогоПрава=" + withForeignAuthority.ErrorCode
                + " отказКонфликтаРодителя=" + withShiftedParent.ErrorCode
                + " признакПубликации=" + receipt.PublicationNotImplementedCode);
        }
        finally
        {
            // The temporary root of this check is deleted as a whole.
            DeleteTemporaryRepositoryRoot(repositoryRoot);
        }
    }

    // Assembles a coordinator with a configuration on the named grants directory.
    private static CodeDocumentationSupervisedContinuationCoordinator
        NewCoordinator(
            string repositoryRoot,
            FileSupervisedTrainingTransactionStore transactionStore,
            IncrementalTrainer trainer,
            Func<
                SupervisedContinuationSessionDescriptor,
                CancellationToken,
                OperationResult<IncrementalTrainingSession>> createSession,
            string? catalogRoot)
        => new(
            CodeDocumentationSupervisedContinuationConfiguration.Resolve(
                name => name switch
                {
                    // The kind of path is named only when the directory is named too.
                    CodeDocumentationSupervisedContinuationConfiguration
                        .ModeEnvironmentName => catalogRoot is null
                            ? null
                            : CodeDocumentationSupervisedContinuationConfiguration
                                .SupervisedContinuationModeName,
                    // The path of the grants directory of this case.
                    CodeDocumentationSupervisedContinuationConfiguration
                        .CatalogEnvironmentName => catalogRoot,
                    // This configuration does not read other values.
                    _ => null,
                }),
            repositoryRoot,
            transactionStore,
            trainer,
            createSession);

    // A grant document of the configuration owner in its strict form.
    private static string GrantDocument(
        string selector,
        string operationKind,
        string transactionId,
        string parentManifestSha256,
        string parentWeightsSha256,
        string tokenizerSha256,
        RepositoryOwnedModelRuntimeCompatibility runtimeCompatibility,
        string datasetManifestSha256,
        IReadOnlyList<RepositoryOwnedSupervisedSealedLesson> rows,
        string nextLessonRowId,
        int expectedCursor,
        int contextLength,
        RepositoryOwnedSupervisedOptimizerSettings optimizerSettings,
        int parentCheckpointStep = 1,
        double nextLessonWeight = 1.0d,
        float? nextLessonLearningRateBudget = null,
        bool newSftEpoch = false)
    {
        // The rows of the grant are assembled right from the sealed set: its
        // numbers, sources and row fingerprints and not copies of our own.
        var rowDocuments = string.Join(
            ",",
            rows.Select(row => "{\"rowId\":\"" + row.RowId
                + "\",\"sourceId\":\"" + row.Lesson.SourceId
                + "\",\"contentSha256\":\"" + row.ContentSha256 + "\"}"));
        // The document is assembled with exactly the field names that the strict
        // configuration reader expects and without a single extra field.
        return "{"
            + "\"schemaVersion\":\""
                + CodeDocumentationSupervisedContinuationConfiguration
                    .GrantSchemaVersionName + "\","
            + "\"selector\":\"" + selector + "\","
            + "\"operationKind\":\"" + operationKind + "\","
            + "\"continuationMode\":\"" + (newSftEpoch ? "NewSftEpoch" : "ResumeSft") + "\","
            + "\"domain\":\"" + Domain + "\","
            + "\"designPattern\":\"" + DesignPattern + "\","
            + "\"modelId\":\"" + ModelId + "\","
            + "\"modelVersion\":\"" + ModelVersion + "\","
            + "\"datasetVersion\":\"" + DatasetVersion + "\","
            + "\"materialFraming\":\""
                + RepositoryOwnedSupervisedContinuationState
                    .PromptLineFeedResponseFramingName + "\","
            + "\"targetMode\":\""
                + RepositoryOwnedSupervisedContinuationState.AllTargetsModeName
                + "\","
            + "\"contextLength\":" + contextLength + ","
            + "\"expectedCursor\":" + expectedCursor + ","
            + "\"maximumLessonsPerCall\":1,"
            + "\"parentCheckpointStep\":" + parentCheckpointStep + ","
            + "\"parentManifestSha256\":\"" + parentManifestSha256 + "\","
            + "\"parentWeightsSha256\":\"" + parentWeightsSha256 + "\","
            + "\"tokenizerSha256\":\"" + tokenizerSha256 + "\","
            + "\"runtimeConfigSha256\":\"" + runtimeCompatibility.ConfigSha256
                + "\","
            + "\"sealedDatasetManifestSha256\":\"" + datasetManifestSha256 + "\","
            + "\"transactionId\":\"" + transactionId + "\","
            + "\"sourceAdmissionBasis\":\"fbe/mc/tiny local lesson approved by the settings owner\","
            + "\"runtimeCompatibility\":{"
                + "\"configSha256\":\"" + runtimeCompatibility.ConfigSha256 + "\","
                + "\"topologySha256\":\"" + runtimeCompatibility.TopologySha256
                    + "\","
                + "\"tokenizerSha256\":\"" + runtimeCompatibility.TokenizerSha256
                    + "\","
                + "\"trainerSha256\":\"" + runtimeCompatibility.TrainerSha256 + "\","
                + "\"schemaSha256\":\"" + runtimeCompatibility.SchemaSha256 + "\","
                + "\"compatibilityKey\":\"" + runtimeCompatibility.CompatibilityKey
                    + "\"},"
            + "\"optimizerSettings\":{"
                + "\"learningRate\":" + Number(optimizerSettings.LearningRate) + ","
                + "\"beta1\":" + Number(optimizerSettings.Beta1) + ","
                + "\"beta2\":" + Number(optimizerSettings.Beta2) + ","
                + "\"weightDecay\":" + Number(optimizerSettings.WeightDecay) + ","
                + "\"epsilon\":" + Number(optimizerSettings.Epsilon) + ","
                + "\"gradientClipNorm\":"
                    + Number(optimizerSettings.GradientClipNorm) + "},"
            + "\"nextLesson\":{"
                + "\"rowId\":\"" + nextLessonRowId + "\","
                // The lesson weight: by default the same that lies in the sealed set.
                + "\"weight\":" + Number(nextLessonWeight) + ","
                // The rate budget: by default it equals the actual rate, that
                // is, the restriction is observed exactly at the boundary.
                + "\"learningRateBudget\":" + Number(
                    nextLessonLearningRateBudget ?? optimizerSettings.LearningRate)
                + "},"
            + "\"orderedRows\":[" + rowDocuments + "]"
            + "}";
    }

    // The number in an invariant form that does not depend on the machine's language settings.
    private static string Number(float value)
        => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    // The same for the lesson weight: it is stored as a double-precision number.
    private static string Number(double value)
        => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    // The session is assembled by the real session assembly from bytes in memory.
    private static OperationResult<IncrementalTrainingSession> BuildSession(
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        byte[] baseCheckpointBytes,
        byte[] tokenizerBytes,
        SupervisedContinuationSessionDescriptor sessionDescriptor)
        => IncrementalTrainingSessionBuilder.Build(
            modelConfig,
            trainingConfig,
            () => new MemoryStream(baseCheckpointBytes, writable: false),
            () => new MemoryStream(tokenizerBytes, writable: false),
            parentAdapterCheckpoint: null,
            cancellationToken: default,
            checkpointStart: IncrementalTrainingCheckpointStartMetadata
                .FromSupervisedContinuation(sessionDescriptor));

    // A second, never trained session: its adapter is attached by the
    // same applier, so its weights are the real "before".
    private static IncrementalTrainingSession BuildUntrainedSession(
        ModelConfig modelConfig,
        TrainingConfig trainingConfig,
        byte[] baseCheckpointBytes,
        byte[] tokenizerBytes,
        SupervisedContinuationSessionDescriptor sessionDescriptor,
        LoraConfig loraConfig)
    {
        // The same session assembly and the same kind of initialisation.
        var built = BuildSession(
            modelConfig,
            trainingConfig,
            baseCheckpointBytes,
            tokenizerBytes,
            sessionDescriptor);
        Assert.True(built.IsSuccess, built.ErrorMessage);
        // The adapter is attached by the same applier, without training.
        _ = LoraApplicator.Apply(built.Value!.Model, loraConfig);
        return built.Value!;
    }

    // The position of a named step in the observable receipt of the coordinator.
    private static int StepPosition(
        CodeDocumentationSupervisedContinuationReceipt receipt,
        CodeDocumentationSupervisedContinuationStep step)
    {
        // The steps are enumerated in their actual order.
        for (var index = 0; index < receipt.CompletedSteps.Count; index++)
        {
            if (receipt.CompletedSteps[index] == step)
                return index;
        }

        return -1;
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
            // Different bits of the values are a divergence.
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

    // The stable names of the model's parameters in their canonical order.
    private static string[] CheckpointKeys(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Select(entry => entry.Key)
            .ToArray();

    // The runtime environment compatibility of the chosen model.
    private static RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility(
        string tokenizerSha256)
        => new(
            ConfigSha256: Sha256Hex(Utf8Bytes("coordinator-runtime-config")),
            TopologySha256: Sha256Hex(Utf8Bytes("coordinator-runtime-topology")),
            TokenizerSha256: tokenizerSha256,
            TrainerSha256: Sha256Hex(Utf8Bytes("coordinator-runtime-trainer")),
            SchemaSha256: Sha256Hex(Utf8Bytes("coordinator-runtime-schema")),
            CompatibilityKey: "supervised-continuation-coordinator-v1");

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

    // Puts the bytes of an artifact at the named path, creating its directories.
    private static void WriteArtifact(string path, byte[] bytes)
    {
        // The directory of the artifact is created before the write.
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        // The bytes are written as they are, without adding a byte order mark.
        File.WriteAllBytes(path, bytes);
    }

    // A snapshot of the tree: the path, the byte count and the fingerprint of each file.
    private static List<string> SnapshotTree(string root)
        => Directory.Exists(root)
            ? Directory
                .EnumerateFiles(root, "*", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => string.Join(
                    '|',
                    path,
                    new FileInfo(path).Length.ToString(),
                    Sha256Hex(File.ReadAllBytes(path))))
                .ToList()
            : [];

    // A temporary repository root with the identifying files of the project.
    private static string CreateTemporaryRepositoryRoot()
    {
        // A unique directory in the system's temporary directory.
        var root = Path.GetFullPath(Path.Combine(
            Path.GetTempPath(),
            "sft-coordinator-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        // The identifying files of the project: the searches for the artifact root expect them.
        foreach (var name in new[]
        {
            "LlmFromScratch.sln",
            "llm_mvp_core.sln",
            "AGENTS.md",
        })
        {
            File.WriteAllBytes(
                Path.Combine(root, name),
                Utf8Bytes("опознавательный файл проекта для этой проверки"));
        }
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

    // A fingerprint of sixty-four identical characters: a synthetic
    // identity for those fields of the pair set that are checked only by their form.
    private static string HexOf(char value) => new(value, 64);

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
    private sealed class SupervisedCoordinatorNullStorage : ISessionStorage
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
    // receives the session from outside and does not call the factory; this difference is
    // asserted in the check by the number of calls.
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
