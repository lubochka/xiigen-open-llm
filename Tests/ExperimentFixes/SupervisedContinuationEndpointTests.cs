// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using Microsoft.Extensions.DependencyInjection;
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

// One small fact about the server endpoint of supervised-only training
// continuation: the path is registered in the same registration region of the server's
// main file as the neighbouring continuous learning paths, its request carries ONLY
// an opaque selection, with a configured grant it brings the matter to the coordinator's
// receipt, with no configuration it refuses with a named code without
// opening the model, and the node's existing access checks are preserved on it.
//
// The seam is real on both sides. The node is a real loopback node assembled
// by the same public ways of the server's main file by which it is assembled by
// the checks of the neighbouring endpoints; the paths are registered by the same real registration
// region, so the boundary headers of the local executable node on my
// path are real too and not reproduced in the check. The coordinator is real:
// its grants directory is a real directory on a real temporary root with
// the identifying files of the project, the parent is a real canonical
// checkpoint of the existing manifest sealer, the parts of the parent's
// state are real bytes of a live optimizer after one real step,
// and the training step is made by the accepted training transaction method of the incremental trainer.
// There are no fake meters and no fake step executors.
[Collection(ModelServerContinuousLearningEnvironmentCollection.Name)]
public sealed class SupervisedContinuationEndpointTests
{
    // The human-readable numbers of this fact are written into the run log so that they are
    // visible on a green run too and not only on a failure.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The output sink comes from the test runner itself.
    public SupervisedContinuationEndpointTests(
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

    // The opaque selection for which a fit grant is issued.
    private const string GoodSelector = "sft-selector-endpoint-good";

    [Fact]
    public void MissingAcceptedRecoveryMapsToServiceUnavailableWithoutTraining()
    {
        Assert.Equal(503, CodeDocumentationSupervisedContinuationEndpoint.ResolveFailureStatusCode(
            SupervisedAcceptedPublicationRecovery.NotConfiguredCode));
        Assert.Equal(409, CodeDocumentationSupervisedContinuationEndpoint.ResolveFailureStatusCode(
            FileSupervisedTrainingTransactionStore.LessonIdentityConflictCode));
    }

    [Fact]
    public async Task MappedSelectorOnlyRouteReachesCoordinatorReceiptAndKeepsHostAccessControls()
    {
        // A temporary root with the identifying files of the project: this check does not write
        // a single byte into the project's working tree.
        var repositoryRoot = CreateTemporaryRepositoryRoot();
        try
        {
            // THE REQUEST CONTRACT IS ASSERTED BY THE COMPOSITION OF THE TYPE AND NOT BY A COMMENT.
            // The request type has exactly one public property, and it is called
            // the opaque selection; it has no domain, no paths, no model, no
            // mode, no raw lessons and no optimizer flags.
            var requestType =
                typeof(CodeDocumentationSupervisedContinuationRequestV1);
            var requestProperties = requestType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .OrderBy(property => property.Name, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(
                new[] { "Selector" },
                requestProperties.Select(property => property.Name).ToArray());
            Assert.Equal(typeof(string), requestProperties[0].PropertyType);
            // The only public constructor of the type accepts exactly one value.
            var requestConstructors = requestType.GetConstructors(
                BindingFlags.Public | BindingFlags.Instance);
            Assert.Single(requestConstructors);
            Assert.Equal(
                new[] { "Selector" },
                requestConstructors[0].GetParameters()
                    .Select(parameter => parameter.Name)
                    .ToArray());
            // The names forbidden from outside are absent from the composition of the type, one by one.
            foreach (var forbidden in new[]
            {
                "Domain",
                "DomainSlug",
                "Paths",
                "Model",
                "ModelId",
                "Mode",
                "ContinuationMode",
                "Lessons",
                "RawLessons",
                "OptimizerSettings",
                "OptimizerFlags",
                "LearningRate",
                "ParentManifestSha256",
            })
            {
                Assert.Null(requestType.GetProperty(forbidden));
            }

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

            // The bytes of the base checkpoint of a real model: with them the real
            // canonical parent will also be written.
            var baseCheckpointBytes = SaveCheckpointBytes(new LlmModel(modelConfig));
            // A real vocabulary: it also computes the length of the lessons in the admission and it is also
            // loaded by the session from the same bytes.
            var tokenizer = new BpeTokenizer();
            _ = tokenizer.Train("a b c\nd e f\nsupervised endpoint corpus", 256);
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
            RunOneStep(sourceOptimizer, sourceBindings);
            // The existing portable state export: the format is not rewritten.
            var portableState = sourceOptimizer.ExportPortableState(sourceBindings);
            var optimizerStateBytes = portableState.ToBytes();
            // The key names are taken from the state itself and not written next to it.
            var optimizerBindingKeys = portableState.Entries
                .Select(entry => entry.Key)
                .ToArray();
            // The source optimizer's step after one real step is one.
            Assert.Equal(1, portableState.Step);

            // The identity of the topology and of the adapter is computed by the existing
            // provenance and not by this file.
            var topology = TrainingSourceProvenance.Identify(modelConfig);
            var lora = TrainingSourceProvenance.Identify(loraConfig);
            // The generator snapshot is taken by the model itself after the attachment.
            var randomState = sourceModel.CaptureRandomState(
                topology.Sha256,
                lora.Sha256,
                randomStateStep: portableState.Step);
            var randomStateBytes = JsonSerializer.SerializeToUtf8Bytes(randomState);

            // A real sealed set of two lesson rows by the recipe
            // of the card: both rows are "a" → "b", with different numbers and sources.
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
            // The manifest and the rows file are put down with the bytes given by the
            // real sealing: it is precisely them that the coordinator will read.
            WriteArtifact(
                datasetAddress.Value!.ManifestPath,
                sealedDataset.Value!.ManifestUtf8Bytes.ToArray());
            WriteArtifact(
                datasetAddress.Value!.LessonsPath,
                sealedDataset.Value!.LessonsUtf8Bytes.ToArray());

            // The runtime environment compatibility: one set of fingerprints for the parent,
            // for the grant and for the search for the latest compatible checkpoint.
            var runtimeCompatibility = RuntimeCompatibility(tokenizerSha256);

            // A REAL CANONICAL PARENT. By its former contract the checkpoint manifest
            // requires a real sealed set of preference
            // pairs, so it is created by the real owners too.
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
                    [Sha256Hex(Utf8Bytes("endpoint-paid-reference"))],
                    new(
                        OpenWeightTeacherFamily.Qwen.ToString(),
                        "qwen3.5:9b",
                        HexOf('a'),
                        LegalTrainingTeacherAdmissionAuthority
                            .OllamaModelLayerSha256DigestKind,
                        HexOf('1')),
                    new("endpoint-generation", "v1", HexOf('2')),
                    new("endpoint-creator", "v1", HexOf('3')));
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
                Sha256Hex(Utf8Bytes("endpoint-request")),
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
                    stream => stream.Write(
                        baseCheckpointBytes,
                        0,
                        baseCheckpointBytes.Length),
                    new RepositoryOwnedModelCheckpointManifestRequest(
                        ParentCheckpoint: null,
                        ColdStartReason: "tiny canonical parent for the supervised endpoint fact",
                        DpoDatasetManifest: new RepositoryOwnedDpoDatasetManifestIdentity(
                            dpoDatasetAddress.Value!.ManifestRelativePath,
                            dpoManifest.Value!.ManifestSha256),
                        RuntimeCompatibility: runtimeCompatibility,
                        CreatedAtUtc: new DateTimeOffset(
                            2026, 11, 25, 7, 0, 0, TimeSpan.Zero),
                        ProvenanceRefs: ["fbe/mc/tiny/endpoint-parent"]));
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

            // THE GRANTS DIRECTORY: one real document for the second lesson from
            // cursor 1, in a real directory on the temporary root.
            var grantCatalog = Path.Combine(repositoryRoot, "sft-grants-endpoint");
            Directory.CreateDirectory(grantCatalog);
            WriteArtifact(
                Path.Combine(grantCatalog, "selector-endpoint.json"),
                Utf8Bytes(GrantDocument(
                    selector: GoodSelector,
                    transactionId: "sft-tx-entry-0001",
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
                new SupervisedEndpointNullStorage(),
                sessionFactory,
                Path.Combine(repositoryRoot, "adapters"),
                loraConfig);
            // The owner of the supervised training transactions on the same temporary root.
            var transactionStore = new FileSupervisedTrainingTransactionStore(
                new FixedTransactionClock(
                    new DateTimeOffset(2026, 11, 25, 7, 0, 0, TimeSpan.Zero)));
            // Creating the session: a real session assembly from bytes in memory.
            // The calls are counted so that it is visible when the model was opened.
            var sessionCreations = 0;
            OperationResult<IncrementalTrainingSession> CreateSession(
                SupervisedContinuationSessionDescriptor descriptor,
                CancellationToken cancellationToken)
            {
                // Each creation of a session is counted.
                sessionCreations++;
                // The session is assembled by the real session assembly.
                return IncrementalTrainingSessionBuilder.Build(
                    modelConfig,
                    trainingConfig,
                    () => new MemoryStream(baseCheckpointBytes, writable: false),
                    () => new MemoryStream(tokenizerBytes, writable: false),
                    parentAdapterCheckpoint: null,
                    cancellationToken: cancellationToken,
                    checkpointStart: IncrementalTrainingCheckpointStartMetadata
                        .FromSupervisedContinuation(descriptor));
            }

            // A real coordinator on a real grants directory.
            var coordinator = new CodeDocumentationSupervisedContinuationCoordinator(
                CodeDocumentationSupervisedContinuationConfiguration.Resolve(
                    name => name switch
                    {
                        // The kind of path is named together with the grants directory.
                        CodeDocumentationSupervisedContinuationConfiguration
                            .ModeEnvironmentName =>
                                CodeDocumentationSupervisedContinuationConfiguration
                                    .SupervisedContinuationModeName,
                        // The path of the grants directory of this check.
                        CodeDocumentationSupervisedContinuationConfiguration
                            .CatalogEnvironmentName => grantCatalog,
                        // This configuration does not read other values.
                        _ => null,
                    }),
                repositoryRoot,
                transactionStore,
                trainer,
                CreateSession);

            // A snapshot of the whole temporary root before the network calls.
            var treeBeforeCalls = SnapshotTree(repositoryRoot);
            // A snapshot of the parent's leaf: its former bytes must not change.
            var checkpointLeafRoot = checkpointAddress.Value!.CheckpointRoot;
            var checkpointTreeBefore = SnapshotTree(checkpointLeafRoot);
            // A snapshot of the training data tree where the real sealed set of
            // preference pairs lies: this is a direct proof that the preference
            // training path is not affected, and not a search for a substring in the paths.
            var trainingDataRoot = Path.Combine(repositoryRoot, "training-data");
            var trainingDataBefore = SnapshotTree(trainingDataRoot);

            // A NODE WITHOUT A CONFIGURATION: exactly the state in which the server works
            // today, the coordinator is not registered in the service composition.
            HttpStatusCode unconfiguredStatus;
            string? unconfiguredCode;
            HttpStatusCode extraFieldStatus;
            string? extraFieldCode;
            string boundaryHeader;
            string loopbackOnlyHeader;
            string deploymentVerifiedHeader;
            string productReadyHeader;
            using (var environment = CreateClosedEnvironment())
            {
                // The node is assembled by the same public ways of the server's main
                // file by which the checks of the neighbouring endpoints assemble it.
                var builder = Program.CreateLocalLoopbackBuilder([]);
                await using var app = builder.Build();
                // The paths are registered by the same real registration region in
                // which the neighbouring continuous learning paths stand.
                Program.ConfigureLocalLoopbackRoutes(app);
                try
                {
                    // The node is brought up on the only loopback address.
                    await app.StartAsync();
                    using var client = new HttpClient
                    {
                        BaseAddress = Program.ResolveStartedLoopbackAddress(app),
                    };

                    // A request with one opaque selection: the path is registered,
                    // so the response is not "not found" but an honest refusal about an
                    // unconfigured continuation.
                    using var unconfigured = await client.PostAsync(
                        CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                        JsonBody("{\"selector\":\"" + GoodSelector + "\"}"));
                    unconfiguredStatus = unconfigured.StatusCode;
                    unconfiguredCode = ReadErrorCode(
                        await unconfigured.Content.ReadAsByteArrayAsync());

                    // THE NODE'S ACCESS CHECKS are asserted in the same way in which
                    // they are asserted by the check of the server's executable node: by
                    // the headers of a real response of a real node.
                    boundaryHeader = unconfigured.Headers.GetValues(
                        "x-design-conversion-modelserver-executable-host-boundary")
                        .Single();
                    loopbackOnlyHeader = unconfigured.Headers.GetValues(
                        "x-design-conversion-modelserver-localhost-loopback-only")
                        .Single();
                    deploymentVerifiedHeader = unconfigured.Headers.GetValues(
                        "x-design-conversion-public-deployment-verified")
                        .Single();
                    productReadyHeader = unconfigured.Headers.GetValues(
                        "x-design-conversion-product-ready")
                        .Single();

                    // AN EXTRA FIELD IN THE BODY IS NOT SILENTLY IGNORED: a domain next to
                    // the selection is rejected with the named code of an unusable
                    // request, and this happens before the coordinator is called.
                    using var extraField = await client.PostAsync(
                        CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                        JsonBody(
                            "{\"selector\":\"" + GoodSelector
                            + "\",\"domain\":\"" + Domain + "\"}"));
                    extraFieldStatus = extraField.StatusCode;
                    extraFieldCode = ReadErrorCode(
                        await extraField.Content.ReadAsByteArrayAsync());
                }
                finally
                {
                    // The node is stopped before the next case is checked.
                    await app.StopAsync();
                }
            }

            // The absence of a configuration is an honest refusal with a named code.
            Assert.Equal(HttpStatusCode.ServiceUnavailable, unconfiguredStatus);
            Assert.Equal(
                SupervisedContinuationSessionDescriptor.NotConfiguredCode,
                unconfiguredCode);
            Assert.NotEqual(HttpStatusCode.NotFound, unconfiguredStatus);
            // An extra field is rejected with its own named code and its own status.
            Assert.Equal(HttpStatusCode.BadRequest, extraFieldStatus);
            Assert.Equal(
                CodeDocumentationSupervisedContinuationEndpoint.RequestInvalidCode,
                extraFieldCode);
            // Two refusals are two different named codes and not one common code.
            Assert.NotEqual(unconfiguredCode, extraFieldCode);
            // The model was not opened even once over both refusals.
            Assert.Equal(0, sessionCreations);
            // The node's access checks are in place on this path and give the same values
            // as on the neighbouring paths of the same node.
            Assert.Equal(Program.LocalExecutableHostBoundary, boundaryHeader);
            Assert.Equal(bool.TrueString, loopbackOnlyHeader);
            Assert.Equal(bool.FalseString, deploymentVerifiedHeader);
            Assert.Equal(bool.FalseString, productReadyHeader);

            // A NODE WITH A CONFIGURATION: the same real node, but the coordinator
            // is registered in the service composition.
            CodeDocumentationSupervisedContinuationResponseV1? receipt;
            HttpStatusCode configuredStatus;
            string configuredBoundaryHeader;
            using (var environment = CreateClosedEnvironment())
            {
                // The node is assembled by the same public way of the main file.
                var builder = Program.CreateLocalLoopbackBuilder([]);
                // The real coordinator is added to the node's service composition.
                builder.Services.AddSingleton(coordinator);
                await using var app = builder.Build();
                // The paths are registered by the same real registration region.
                Program.ConfigureLocalLoopbackRoutes(app);
                try
                {
                    // The node is brought up on the only loopback address.
                    await app.StartAsync();
                    using var client = new HttpClient
                    {
                        BaseAddress = Program.ResolveStartedLoopbackAddress(app),
                        Timeout = TimeSpan.FromMinutes(5),
                    };
                    // One opaque selection and nothing more.
                    using var configured = await client.PostAsync(
                        CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                        JsonBody("{\"selector\":\"" + GoodSelector + "\"}"));
                    configuredStatus = configured.StatusCode;
                    // The node's access checks are in place on a successful response too.
                    configuredBoundaryHeader = configured.Headers.GetValues(
                        "x-design-conversion-modelserver-executable-host-boundary")
                        .Single();
                    // The receipt is read from the body of the response by the same network type.
                    receipt = JsonSerializer.Deserialize<
                        CodeDocumentationSupervisedContinuationResponseV1>(
                            await configured.Content.ReadAsByteArrayAsync(),
                            new JsonSerializerOptions(JsonSerializerDefaults.Web));
                }
                finally
                {
                    // The node is stopped after a successful call.
                    await app.StopAsync();
                }
            }

            // THE ENDPOINT BROUGHT THE MATTER TO THE COORDINATOR'S RECEIPT.
            Assert.Equal(HttpStatusCode.OK, configuredStatus);
            Assert.NotNull(receipt);
            Assert.True(receipt!.IsSuccess);
            Assert.Equal(string.Empty, receipt.ErrorCode);
            Assert.Equal(GoodSelector, receipt.Selector);
            // The model was opened exactly once: in the configured case.
            Assert.Equal(1, sessionCreations);
            // The eight steps of the coordinator in their actual order. The reservation
            // of the child slot stands FIFTH, after the admission check for a new
            // edit and after the creation of the session, and not right after the selection is
            // resolved: only an already verified non-empty executable
            // lesson plan has the right to take a new child slot. Otherwise a fully
            // deferred batch would create a reservation, whereas by the contract of
            // the card on short lessons a fully deferred one creates nothing:
            // the coordinator returns a receipt with the outcome DeferredOnly before
            // its own transaction is opened. For an already accepted repeat the same
            // step happens to be second: there the transaction is not created but read ready.
            Assert.Equal(
                new[]
                {
                    "ResolveGrant",
                    "VerifyNewMutationAdmission",
                    "BuildStartRequest",
                    "CreateSession",
                    "OpenOwnTransaction",
                    "TrainSupervisedTransaction",
                    "AcceptCandidate",
                    "PublishCheckpoint",
                },
                receipt.CompletedSteps);
            // Exactly one training update over the whole fact.
            Assert.Equal(1, receipt.PerformedSupervisedUpdateCount);
            // The three step scales did not merge: the parent's step, the child checkpoint's step as
            // the parent's step plus one, and the cursor of the lesson set.
            Assert.Equal(1, receipt.ParentCheckpointStep);
            Assert.Equal(2, receipt.ChildCheckpointStep);
            Assert.Equal(
                receipt.ParentCheckpointStep + 1,
                receipt.ChildCheckpointStep);
            Assert.Equal(2, receipt.Cursor);
            // The network receipt confirms one new publication.
            Assert.False(receipt.PublicationNotImplemented);
            Assert.Equal(
                string.Empty,
                receipt.PublicationNotImplementedCode);
            Assert.Equal(1, receipt.PublishedCheckpointCount);
            Assert.Equal(0, receipt.OpenedPreferenceTransactionCount);
            // The outcome distinguishes a successful publication from an incomplete recovery.
            Assert.Equal(
                "TrainedAndPublished",
                receipt.Outcome);
            // The node's access checks are in place on a successful response of this path too.
            Assert.Equal(
                Program.LocalExecutableHostBoundary,
                configuredBoundaryHeader);

            // THE PREFERENCE TRAINING PATH IS NOT AFFECTED. It is asserted by the immutability
            // of the tree: the only thing that appeared on disk over all the calls is
            // the own supervised training transaction branches and the child checkpoint.
            Assert.Equal(checkpointTreeBefore, SnapshotTree(checkpointLeafRoot));
            var childAddress = RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, 2);
            Assert.True(childAddress.IsSuccess, childAddress.ErrorMessage);
            var loadedChild = new RepositoryOwnedModelCheckpointLoader().LoadLatestSupervisedCompatible(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, runtimeCompatibility);
            Assert.True(loadedChild.IsSuccess, loadedChild.ErrorMessage);
            using (var child = loadedChild.Value!) Assert.Equal(2, child.Manifest.Step);
            // The training data tree with the real set of preference pairs is
            // the same bit for bit: not one of its files appeared, disappeared or
            // changed over all the network calls.
            Assert.Equal(trainingDataBefore, SnapshotTree(trainingDataRoot));
            Assert.NotEmpty(trainingDataBefore);
            var treeAfterCalls = SnapshotTree(repositoryRoot);
            // The paths are taken RELATIVE to the repository root: the name of the temporary
            // root itself is not part of the check, otherwise a crude substring search would catch
            // the check's own directory name and not the preference training
            // path. This is a verified trap of the instrument: the word "endpoint"
            // contains "dpo" in itself.
            var addedPaths = treeAfterCalls
                .Except(treeBeforeCalls, StringComparer.Ordinal)
                .Select(row => Path.GetRelativePath(
                    repositoryRoot,
                    row.Split('|')[0]))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(addedPaths);
            Assert.All(
                addedPaths,
                path => Assert.True(
                    path.Contains(RepositoryOwnedSupervisedStateFiles.TransactionsDirectoryName,
                        StringComparison.Ordinal)
                    || path.StartsWith(Path.GetRelativePath(repositoryRoot,
                        childAddress.Value!.Checkpoint.CheckpointRoot) + Path.DirectorySeparatorChar,
                        StringComparison.Ordinal)));
            // Not one SEGMENT of an added path names the preference training
            // path. The check goes by the segments of the path and not by the whole string:
            // a crude substring search over the whole path would catch this
            // check's own names and not the product path.
            Assert.DoesNotContain(
                addedPaths.SelectMany(path => path.Split(
                    [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar])),
                segment => segment.Contains("dpo", StringComparison.OrdinalIgnoreCase));
            // Nothing of the former tree disappeared or changed.
            Assert.Empty(treeBeforeCalls.Except(treeAfterCalls, StringComparer.Ordinal));
            // The new path did not create a session of its own through the factory.
            Assert.Equal(0, sessionFactory.CreateCount);

            // The human-readable numbers of this fact are in the run log.
            _output.WriteLine(
                "свойствЗапроса=" + requestProperties.Length
                + " имяСвойства=" + requestProperties[0].Name
                + " отказБезНастройки=" + unconfiguredCode
                + " состояниеБезНастройки=" + (int)unconfiguredStatus
                + " отказЛишнегоПоля=" + extraFieldCode
                + " состояниеЛишнегоПоля=" + (int)extraFieldStatus
                + " состояниеУдачи=" + (int)configuredStatus
                + " учебныхОбновлений=" + receipt.PerformedSupervisedUpdateCount
                + " шагРодителя=" + receipt.ParentCheckpointStep
                + " шагКонтрольнойТочки=" + receipt.ChildCheckpointStep
                + " курсор=" + receipt.Cursor
                + " шаговКоординатора=" + receipt.CompletedSteps!.Count
                + " созданийСессии=" + sessionCreations
                + " обращенийКФабрике=" + sessionFactory.CreateCount
                + " публикаций=" + receipt.PublishedCheckpointCount
                + " сделокПредпочтений=" + receipt.OpenedPreferenceTransactionCount
                + " признакПубликации=" + receipt.PublicationNotImplementedCode
                + " добавленныхПутей=" + addedPaths.Length
                + " добавленныеПути=" + string.Join(";", addedPaths)
                + " заголовокГраницы=" + boundaryHeader
                + " заголовокТолькоПетля=" + loopbackOnlyHeader
                + " заголовокРазвёрнуто=" + deploymentVerifiedHeader
                + " заголовокГотовность=" + productReadyHeader);
        }
        finally
        {
            // The temporary root of this check is deleted as a whole.
            DeleteTemporaryRepositoryRoot(repositoryRoot);
        }
    }

    // The closed environment of the node: the heavy continuous learning composition and the preference
    // training path are switched off, the evaluation profile is not set. These are exactly the same values
    // with which the checks of the neighbouring server endpoints close them.
    private static EnvironmentScope CreateClosedEnvironment()
        => new(new Dictionary<string, string?>
        {
            // The continuous learning composition is switched off at start.
            [ContinuousLearningModelServerConfigurationLoader.EnabledEnvironmentName]
                = bool.FalseString,
            // The preference training path that belongs to the repository is switched off.
            [Program.RepositoryOwnedTrainingEnabledEnvironmentName]
                = bool.FalseString,
            // The evaluation profile of the saved model is not set.
            [CodeDocumentationSavedModelAssessmentProfileResolver.EnvironmentName]
                = null,
        });

    // The body of the request in the form of strict content with a declared media type.
    private static StringContent JsonBody(string json)
        // The media type is declared explicitly: the server parses the body as UTF-8 text.
        => new(json, Encoding.UTF8, "application/json");

    // Reads the named refusal code from the body of the endpoint's response.
    private static string? ReadErrorCode(byte[] responseBytes)
    {
        // The body of the response is parsed as a document and not as a string.
        using var document = JsonDocument.Parse(responseBytes);
        // The refusal code lies in its own field with a lower-case first letter.
        return document.RootElement.GetProperty("errorCode").GetString();
    }

    // A grant document of the configuration owner in its strict form.
    private static string GrantDocument(
        string selector,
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
        RepositoryOwnedSupervisedOptimizerSettings optimizerSettings)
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
            + "\"operationKind\":\""
                + RepositoryOwnedSupervisedTrainingAdmission
                    .SupervisedOnlyOperationKind + "\","
            + "\"continuationMode\":\"ResumeSft\","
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
            + "\"parentCheckpointStep\":1,"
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
                + "\"weight\":1.0,"
                + "\"learningRateBudget\":" + Number(optimizerSettings.LearningRate)
                + "},"
            + "\"orderedRows\":[" + rowDocuments + "]"
            + "}";
    }

    // The number in an invariant form that does not depend on the machine's language settings.
    private static string Number(float value)
        => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    // The runtime environment compatibility of the chosen model.
    private static RepositoryOwnedModelRuntimeCompatibility RuntimeCompatibility(
        string tokenizerSha256)
        => new(
            ConfigSha256: Sha256Hex(Utf8Bytes("endpoint-runtime-config")),
            TopologySha256: Sha256Hex(Utf8Bytes("endpoint-runtime-topology")),
            TokenizerSha256: tokenizerSha256,
            TrainerSha256: Sha256Hex(Utf8Bytes("endpoint-runtime-trainer")),
            SchemaSha256: Sha256Hex(Utf8Bytes("endpoint-runtime-schema")),
            CompatibilityKey: "supervised-continuation-endpoint-v1");

    // The stable names of the model's parameters in their canonical order.
    private static string[] CheckpointKeys(LlmModel model)
        => model.GetCheckpointParameterEntries()
            .Select(entry => entry.Key)
            .ToArray();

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
            "sft-endpoint-" + Guid.NewGuid().ToString("N")));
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

    // A scope of environment values: the former values are remembered and returned.
    private sealed class EnvironmentScope : IDisposable
    {
        // The former values of the named environment variables.
        private readonly Dictionary<string, string?> _prior = new(
            StringComparer.Ordinal);

        // Remembers the former values and sets the named new ones.
        public EnvironmentScope(IReadOnlyDictionary<string, string?> values)
        {
            foreach (var (name, value) in values)
            {
                _prior[name] = Environment.GetEnvironmentVariable(name);
                Environment.SetEnvironmentVariable(name, value);
            }
        }

        // Returns the former values of all the named environment variables.
        public void Dispose()
        {
            foreach (var (name, value) in _prior)
                Environment.SetEnvironmentVariable(name, value);
        }
    }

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
    private sealed class SupervisedEndpointNullStorage : ISessionStorage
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

    // A mapped path must be declared in the server's own manifest of ready
    // paths: the consumers of the ready file read it, and they treat the absence of a path in the manifest
    // as an undeclared path. The check goes by an ordinary product
    // caller, the same public way of the server's main file by which
    // the neighbouring continuous learning paths do it.
    [Fact]
    public void SupervisedContinuationRouteIsAdvertisedInReadyRouteInventory()
    {
        // The readiness manifest is assembled by the server's main file itself and not by the check.
        var payload = Program.CreateLocalLoopbackReadyFilePayload(
            new Uri("http://127.0.0.1:12345"),
            ContinuousLearningModelServerStartup.Create(_ => null));

        // The list of the paths themselves is read from the manifest as a list of strings.
        var paths = Assert.IsAssignableFrom<IReadOnlyList<string>>(
            payload["routePaths"]);

        // The list of the paths with the request method is read from there too, as a separate field.
        var routes = Assert.IsAssignableFrom<IReadOnlyList<string>>(
            payload["routes"]);

        // The supervised training continuation path is declared among the ready paths.
        Assert.Contains(
            CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
            paths);

        // The same path is declared with its only request method.
        Assert.Contains(
            "POST " + CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
            routes);

        // The human-readable numbers of this fact are visible on a green run too.
        _output.WriteLine(
            "объявленных путей " + paths.Count
            + "; объявленных путей со способом запроса " + routes.Count
            + "; путь продолжения обучения с учителем "
            + CodeDocumentationSupervisedContinuationEndpoint.EndpointPath);
    }
}
