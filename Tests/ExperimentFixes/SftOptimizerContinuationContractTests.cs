// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using LoRA;
using Microsoft.Extensions.DependencyInjection;
using ModelServer;
using Tokenizer;
using TrainableRouter.Training;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using Xunit.Abstractions;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One shared sequence, two native updates total. Constructors and helpers do not train.
public sealed class SftOptimizerContinuationContractTests(ITestOutputHelper output)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task ServerOwnedSftRoute_PublishesAndColdResumesWithoutRetraining()
    {
        var fixture = new Fixture(); // Preserved even on failure: never retry unknown training state.
        output.WriteLine("retainedFixture=" + fixture.Root);
        output.WriteLine("loadedTests=" + Hash(File.ReadAllBytes(typeof(SftOptimizerContinuationContractTests).Assembly.Location)));
        output.WriteLine("loadedServer=" + Hash(File.ReadAllBytes(typeof(Program).Assembly.Location)));
        output.WriteLine("loadedContinuousLearning=" + Hash(File.ReadAllBytes(typeof(IncrementalTrainer).Assembly.Location)));
        var originalParent = File.ReadAllBytes(fixture.ParentWeights);
        var dpoBefore = Snapshot(fixture.DpoRoot);
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(originalParent));
        var totalUpdates = 0;
        var totalRecoveries = 0;
        var first = await CallHost(fixture, expectedStep: 1, expectedUpdates: 1);
        Assert.Equal(1, first.Cursor);
        // The ready accepted A is reused without a new lesson. Catalog B is valid
        // by itself: the same set/parent/cursor, another row/source/content.
        var transactionA = RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(
            fixture.Root, Fixture.Domain, Fixture.Pattern, Fixture.ModelId, "v1", "tiny-sft-tx-0").Value!;
        var acceptedA = Snapshot(transactionA.TransactionLeafRoot);
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(originalParent), replaceLesson: true);
        await CallHost(fixture, 1, 0, expectedError: FileSupervisedTrainingTransactionStore.LessonIdentityConflictCode);
        Assert.Equal(acceptedA, Snapshot(transactionA.TransactionLeafRoot));
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(originalParent));
        var repeatedA = await CallHost(fixture, 1, 0);
        Assert.Equal("AlreadyPublished", repeatedA.Outcome);
        Assert.Equal(acceptedA, Snapshot(transactionA.TransactionLeafRoot));
        // A historical reservation without an identity is preserved and receives a named refusal.
        var reservationPath = Path.Combine(transactionA.TransactionLeafRoot, FileSupervisedTrainingTransactionStore.ReservationFileName);
        var boundBytes = File.ReadAllBytes(reservationPath);
        var legacy = System.Text.Json.Nodes.JsonNode.Parse(boundBytes)!.AsObject();
        legacy["schemaVersion"] = FileSupervisedTrainingTransactionStore.ReservationSchemaVersionName;
        legacy.Remove("lessonRowId"); legacy.Remove("lessonSourceId"); legacy.Remove("lessonContentSha256");
        File.WriteAllText(reservationPath, legacy.ToJsonString());
        var legacyBefore = Snapshot(transactionA.TransactionLeafRoot);
        await CallHost(fixture, 1, 0, expectedError: FileSupervisedTrainingTransactionStore.LessonIdentityRequiredCode);
        Assert.Equal(legacyBefore, Snapshot(transactionA.TransactionLeafRoot));
        File.WriteAllBytes(reservationPath, boundBytes);
        var published1 = fixture.OpenPublished(2);
        using (published1)
        {
            Assert.Equal(fixture.ParentManifest, published1.Manifest.ParentManifestSha256);
            fixture.WriteGrant(1, published1.Manifest.ManifestSha256, published1.WeightsSha256);
        }
        await CallHost(fixture, expectedStep: 2, expectedUpdates: 1, failAfterAcceptance: true);
        var child = RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(
            fixture.Root, Fixture.Domain, Fixture.Pattern, Fixture.ModelId, "v1", 3).Value!;
        Assert.False(File.Exists(child.ManifestPath));
        var recovered = await CallHost(fixture, 2, 0, expectedRecoveries: 1);
        Assert.Equal("RecoveredAndPublished", recovered.Outcome);
        Assert.Equal(2, recovered.Cursor);
        var beforeRepeat = Snapshot(fixture.ModelRoot);
        var repeated = await CallHost(fixture, expectedStep: 2, expectedUpdates: 0);
        Assert.Equal("AlreadyPublished", repeated.Outcome);
        Assert.Equal(2, repeated.Cursor);
        Assert.Equal(beforeRepeat, Snapshot(fixture.ModelRoot));
        Assert.Equal(originalParent, File.ReadAllBytes(fixture.ParentWeights));
        Assert.Equal(dpoBefore, Snapshot(fixture.DpoRoot));
        Assert.Equal(2, totalUpdates);
        Assert.Equal(1, totalRecoveries);
        output.WriteLine($"actualSftUpdates={totalUpdates}; retainedRecoveries={totalRecoveries}; dpoStoreUnchanged=true; freshHosts=7; repeatReceiptUpdates={repeated.PerformedSupervisedUpdateCount}; schedulerPolicy=NewSession");

        async Task<CodeDocumentationSupervisedContinuationResponseV1> CallHost(Fixture f, int expectedStep, int expectedUpdates,
            bool failAfterAcceptance = false, string? expectedError = null, int expectedRecoveries = 0)
        {
            var startupConfiguration = ContinuousLearningModelServerConfigurationLoader.Resolve(f.ReadEnvironment);
            Assert.True(startupConfiguration.State == ContinuousLearningConfigurationState.Enabled,
                startupConfiguration.ErrorCode);
            await using var app = Program.CreateLocalLoopbackHostCore([], f.ReadEnvironment, f.Root);
            await app.StartAsync();
            var owner = app.Services.GetRequiredService<CodeDocumentationSupervisedContinuationComposition>();
            IncrementalTrainingSession? actualSession = null;
            var creations = 0;
            var recoveries = 0;
            var updates = 0;
            owner.SessionCreatedForTesting = session => { creations++; actualSession = session; };
            owner.RecoveryStartedForTesting = () => recoveries++;
            Assert.NotNull(owner.Coordinator);
            owner.Coordinator!.TrainingCompletedForTesting = trained =>
            {
                Assert.Equal(expectedStep - 1, trained.OptimizerStepBeforeTraining);
                Assert.Equal(expectedStep, trained.OptimizerStepAfterTraining);
                Assert.Equal(expectedStep - 1, trained.Cursor);
                updates += trained.OptimizerStepAfterTraining - trained.OptimizerStepBeforeTraining;
                totalUpdates += trained.OptimizerStepAfterTraining - trained.OptimizerStepBeforeTraining;
                output.WriteLine($"loadedOptimizerStep={trained.OptimizerStepBeforeTraining}; afterOptimizerStep={trained.OptimizerStepAfterTraining}; actualCursor={trained.Cursor}; actualUpdates={updates}");
            };
            owner.CandidateAcceptedForTesting = leaf =>
            {
                Assert.NotNull(leaf.Reservation.LessonIdentity);
                if (failAfterAcceptance) throw new IOException("injected after accepted lesson B, before manifest");
            };
            using var client = new HttpClient { BaseAddress = Program.ResolveStartedLoopbackAddress(app) };
            using var response = await client.PostAsJsonAsync(CodeDocumentationSupervisedContinuationEndpoint.EndpointPath,
                new { selector = f.Selector });
            var body = await response.Content.ReadAsStringAsync();
            output.WriteLine(body);
            Assert.Equal(expectedUpdates, updates);
            Assert.Equal(expectedUpdates, creations);
            Assert.Equal(expectedRecoveries, recoveries);
            totalRecoveries += recoveries;
            if (failAfterAcceptance || expectedError is not null)
            {
                Assert.Equal(failAfterAcceptance ? HttpStatusCode.InternalServerError : HttpStatusCode.Conflict, response.StatusCode);
                if (expectedError is not null) Assert.Contains(expectedError, body);
                await app.StopAsync();
                return null!;
            }
            Assert.True(response.StatusCode == HttpStatusCode.OK, body);
            var receipt = JsonSerializer.Deserialize<CodeDocumentationSupervisedContinuationResponseV1>(body, Json)!;
            Assert.True(receipt.IsSuccess);
            Assert.Equal(expectedUpdates, receipt.PerformedSupervisedUpdateCount);
            Assert.Equal(expectedUpdates + expectedRecoveries, receipt.PublishedCheckpointCount);
            Assert.Equal(0, receipt.OpenedPreferenceTransactionCount);
            Assert.Equal(expectedStep, receipt.ParentCheckpointStep);
            Assert.Equal(expectedStep + 1, receipt.ChildCheckpointStep);
            Assert.Equal(expectedUpdates, creations);
            if (expectedUpdates == 1)
            {
                Assert.NotNull(actualSession);
                Assert.Equal(f.ExpectedParentWeights, actualSession!.BaseCheckpointSha256);
                var live = actualSession!.SaveSupervisedOnlyContinuation();
                Assert.True(live.IsSuccess, live.ErrorMessage);
                Assert.Equal(expectedStep, live.Value!.OptimizerState.Step);
                Assert.NotEmpty(live.Value.OptimizerState.Entries);
                Assert.Contains(live.Value.OptimizerState.Entries.SelectMany(entry => entry.FirstMoment), value => value != 0);
                var state = RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(f.Root, Fixture.Domain,
                    Fixture.Pattern, Fixture.ModelId, "v1", expectedStep + 1).Value!;
                Assert.Equal(File.ReadAllBytes(state.OptimizerStatePath), live.Value.OptimizerState.ToBytes());
                var savedRng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(File.ReadAllBytes(state.RandomStatePath))!;
                var actualRng = actualSession.Model.CaptureRandomState(actualSession.ModelIdentity.Sha256,
                    TrainingSourceProvenance.Identify(f.Lora).Sha256, expectedStep);
                Assert.Equal(JsonSerializer.Serialize(savedRng), JsonSerializer.Serialize(actualRng));
                Assert.Equal(new[] { "lora.block_0000.q_proj", "lora.block_0000.v_proj" }, savedRng.Entries.Select(entry => entry.AdapterKey));
                foreach (var entry in savedRng.Entries)
                {
                    var projection = entry.AdapterKey.Split('.')[2];
                    var expectedSeeds = LoraAdapterRandomSeedDerivation.Derive(17, 0, projection, "tiny-sft-policy");
                    Assert.Equal("tiny-sft-policy", entry.StreamDomain);
                    Assert.Equal(expectedSeeds.InitializationSeed, entry.InitializationSeed);
                    Assert.Equal(expectedSeeds.DropoutSeed, entry.DropoutSeed);
                    Assert.Equal(0UL, entry.ConsumedCursor); // This fixture has zero dropout.
                }
                output.WriteLine($"optimizerStep={expectedStep}; momentEntries={live.Value.OptimizerState.Entries.Count}; randomEntries={actualRng.Entries.Count}; parentWeights={actualSession.BaseCheckpointSha256}");
            }
            await app.StopAsync();
            return receipt;
        }
    }

    internal sealed class Fixture
    {
        internal const string Domain = "csharp-code-documentation", Pattern = CodeDocumentationRepositoryOwnedDpoDatasetAuthoring.DesignPatternSlug, ModelId = "rp01-csharp-small";
        internal string Root { get; }
        internal string ParentWeights { get; }
        internal string ParentManifest { get; }
        internal string ModelRoot { get; }
        internal string DpoRoot { get; }
        internal string Selector { get; private set; } = "";
        internal string ExpectedParentWeights { get; private set; } = "";
        internal LoraConfig Lora { get; } = new() { Rank = 2, Alpha = 16, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
        private readonly Dictionary<string, string> _environment = new();
        private readonly RepositoryOwnedSupervisedSealedDataset _dataset;
        private readonly RepositoryOwnedModelRuntimeCompatibility _runtime;
        private readonly int _contextLength;
        internal string? ReadEnvironment(string name) => _environment.GetValueOrDefault(name);

        internal Fixture(string? evidenceRoot = null, IReadOnlyList<RepositoryOwnedSupervisedLessonRow>? lessonRows = null)
        {
            var repositoryRoot = FindRepositoryRoot();
            Root = Path.Combine(evidenceRoot ?? Path.Combine(repositoryRoot, "qa-results", "sft-card21-20261126-r02"), "fixture-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Path.Combine(Root, "14.ContinuousLearning"));
            Directory.CreateDirectory(Path.Combine(Root, "11.DPO"));
            File.WriteAllText(Path.Combine(Root, "LlmFromScratch.sln"), "");
            // The ingress contract reuses only this zero-update parent owner with its assigned C64/H16 profile.
            _contextLength = lessonRows is null ? 8 : 64;
            if (lessonRows is not null) Lora = new() { Rank = 2, Alpha = 4, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
            var config = new ModelConfig { VocabSize = 256, ContextLen = _contextLength, HiddenDim = lessonRows is null ? 8 : 16, NumLayers = 1, NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = lessonRows is null ? 16 : 32 };
            var tokenizerBytes = File.ReadAllBytes(Path.Combine(repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "Mc01", "tiny-byte-tokenizer.json"));
            Assert.Equal("3bba3bc0d53fb07a5de4d28839f14c2b296b8034de37e5d561b123a9dcf95bf4", Hash(tokenizerBytes));
            using var tokenizerInput = new MemoryStream(tokenizerBytes, writable: false);
            var tokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(tokenizerInput, 256);
            Assert.Equal(new[] { 97, 10, 98 }, tokenizer.Encode("a\nb"));
            var directory = Path.Combine(Root, "config", "code-documentation");
            Directory.CreateDirectory(Path.GetDirectoryName(directory)!);
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(directory);
            var tokenizerPath = Path.Combine(directory, "tokenizer.json");
            using (var stream = SecureLocalFileBoundary.OpenCustodyOwnerOnlyFile(tokenizerPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, FileOptions.None)) stream.Write(tokenizerBytes);
            var seeds = new LoraPairRandomSeedAuthority(17, "tiny-sft-policy", "tiny-sft-reference");
            _runtime = new(TrainingSourceProvenance.Identify(config).Sha256,
                LoraRandomStateIdentity.ComputeTopologySha256(config, Lora, seeds), tokenizer.ComputeStateSha256(),
                Hash("tiny-sft-trainer"u8.ToArray()), Hash("tiny-sft-schema"u8.ToArray()), "tiny-sft-ordinary-v1");
            var dpo = CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinatorTests.SealRepositoryOwnedDpo(Root,
                "tiny-sft-parent", "v1-parent", "a", "b", "c"); // Native sealer provenance; zero DPO updates/calls.
            DpoRoot = dpo.Address.PairStoreRoot;
            LlmModel model;
            using (TensorCore.Init.Initializers.UseDeterministicSeed(17)) model = new LlmModel(config);
            LoraApplicator.ApplySeeded(model, Lora, 17, seeds.PolicyDropoutStreamDomain);
            var parent = RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(Root, Domain, Pattern, ModelId, "v1", 1).Value!;
            var sealedParent = RepositoryOwnedModelCheckpointManifestSealer.PersistAndSeal(parent, model.SaveCheckpointToStream,
                new(null, "tiny structural SFT parent; zero training", dpo.Identity, _runtime,
                    new DateTimeOffset(2026, 10, 21, 0, 0, 0, TimeSpan.Zero), ["fbe/mc/tiny/parent"]));
            Assert.True(sealedParent.IsSuccess, sealedParent.ErrorMessage);
            ParentWeights = parent.WeightsPath; ParentManifest = sealedParent.Value!.ManifestSha256;
            ModelRoot = Directory.GetParent(parent.CheckpointRoot)!.FullName;
            var datasetAddress = RepositoryOwnedSupervisedDatasetManifest.CreateDatasetAddress(Root, Domain, Pattern, "v1").Value!;
            var sealedDataset = RepositoryOwnedSupervisedDatasetManifest.Seal(datasetAddress,
                lessonRows ?? Enumerable.Range(1, 2).Select(i => new RepositoryOwnedSupervisedLessonRow("tiny-sft-" + i,
                    new TrainingExample("a", "b", Domain, 1, new DateTimeOffset(2026, 10, 21, 0, 0, 0, TimeSpan.Zero),
                        TrainingSourceProvenance.CreateSourceId("fbe/mc/tiny/row" + i, "a\nb")))).ToArray(),
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse, SupervisedTargetMode.AllTargets);
            Assert.True(sealedDataset.IsSuccess, sealedDataset.ErrorMessage); _dataset = sealedDataset.Value!;
            Write(datasetAddress.ManifestPath, _dataset.ManifestUtf8Bytes.ToArray()); Write(datasetAddress.LessonsPath, _dataset.LessonsUtf8Bytes.ToArray());
            var generation = JsonSerializer.SerializeToUtf8Bytes(new
            {
                version = CodeDocumentationGenerationConfiguration.Version, domainSlug = Domain, designPatternSlug = Pattern,
                modelIdSlug = ModelId, modelVersion = "v1",
                modelConfig = new { config.VocabSize, config.ContextLen, config.HiddenDim, config.NumLayers, config.NumHeads,
                    config.NumKvHeads, config.FfnHiddenDim, config.RopeTheta, config.RmsNormEps },
                runtimeCompatibility = _runtime, loraConfig = new { Lora.Rank, Lora.Alpha, Lora.Dropout, Lora.TargetModules },
                adapterSeedAuthority = seeds, baseInitializationSeed = 17UL,
                settings = new CodeDocumentationStudentGenerationSettings(1, 0, 0, 1, 17, 1024)
            }, Json);
            using (var stream = SecureLocalFileBoundary.OpenCustodyOwnerOnlyFile(Path.Combine(directory, "generation-v1.json"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, FileOptions.None)) stream.Write(generation);
            _environment[CodeDocumentationGenerationConfiguration.EnabledEnvironmentName] = "true";
            _environment[CodeDocumentationGenerationConfiguration.HashEnvironmentName] = Hash(generation);
            var prefix = "XIIGEN_CONTINUOUS_LEARNING_";
            void Set(string name, string value) => _environment[prefix + name] = value;
            Set("COMPOSITION_ENABLED", "true"); Set("TRAINING_ACTIVATION_ENABLED", "false");
            Set("TP1_MODEL_ID", "qwen3.5:9b"); Set("TP1_OLLAMA_MANIFEST_DIGEST", new string('a', 64));
            Set("TP1_OLLAMA_MODEL_LAYER_DIGEST", new string('b', 64)); Set("MAX_TEACHER_CALLS", "0");
            // The ordinary loader admits SHA-256 evidence references, not descriptive paths.
            Set("TP1_LOCAL_RETENTION_POLICY_REF", "sha256:" + Hash("tiny-sft-retention"u8.ToArray()));
            Set("TP1_OUTPUT_LICENSE_REF", "sha256:" + Hash("license/apache-2.0"u8.ToArray()));
            _environment[ContinuousLearningModelServerConfigurationLoader.AuditSaltEnvironmentName] = Convert.ToBase64String(new byte[32]);
            Set("BASE_MODEL_ID", ModelId); Set("BASE_MODEL_REVISION", "v1"); Set("BASE_CHECKPOINT", ParentWeights);
            Set("TOKENIZER", tokenizerPath); Set("REPOSITORY_ROOT", Root); Set("DPO_PAIR_ROOT", DpoRoot);
            foreach (var role in new[] { "ADAPTER", "CACHE", "REGISTRY" })
            {
                var roleRoot = Path.Combine(Root, role.ToLowerInvariant());
                SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(roleRoot); // Retained mutation roots need owner FullControl, including FileDeleteChild.
                Set(role + "_ROOT", roleRoot);
            }
            Set("REPOSITORY_MODEL_ID", ModelId); Set("REPOSITORY_MODEL_VERSION", "v1");
            Set("RUNTIME_CONFIG_SHA256", _runtime.ConfigSha256); Set("RUNTIME_TOPOLOGY_SHA256", _runtime.TopologySha256);
            Set("RUNTIME_TOKENIZER_SHA256", _runtime.TokenizerSha256); Set("RUNTIME_TRAINER_SHA256", _runtime.TrainerSha256);
            Set("RUNTIME_SCHEMA_SHA256", _runtime.SchemaSha256); Set("RUNTIME_COMPATIBILITY_KEY", _runtime.CompatibilityKey);
            foreach (var pair in new Dictionary<string, string> { ["VOCAB_SIZE"] = "256", ["CONTEXT_LEN"] = config.ContextLen.ToString(), ["HIDDEN_DIM"] = config.HiddenDim.ToString(),
                ["NUM_LAYERS"] = "1", ["NUM_HEADS"] = "2", ["NUM_KV_HEADS"] = "1", ["FFN_HIDDEN_DIM"] = config.FfnHiddenDim.ToString(), ["ROPE_THETA"] = "10000", ["RMS_NORM_EPS"] = "1E-05" }) Set("MODEL_" + pair.Key, pair.Value);
            foreach (var pair in new Dictionary<string, string> { ["BATCH_SIZE"] = "1", ["SEQ_LEN"] = config.ContextLen.ToString(), ["MAX_LR"] = "0.001", ["MIN_LR"] = "0.001",
                ["WARMUP_STEPS"] = "0", ["TOTAL_STEPS"] = "10", ["GRAD_ACCUM_STEPS"] = "1", ["GRAD_CLIP_NORM"] = "1", ["WEIGHT_DECAY"] = "0",
                ["CHECKPOINT_EVERY"] = "10", ["LOG_EVERY"] = "1", ["ROOT_INITIALIZATION_SEED"] = "17" }) Set("TRAINING_" + pair.Key, pair.Value);
        }

        internal void WriteGrant(int cursor, string parentManifest, string parentWeights, bool replaceLesson = false)
        {
            Selector = "tiny-sft-selector-" + cursor;
            ExpectedParentWeights = parentWeights;
            var catalog = Path.Combine(Root, "catalog-" + cursor);
            var document = new
            {
                schemaVersion = CodeDocumentationSupervisedContinuationConfiguration.GrantSchemaVersionName, selector = Selector,
                operationKind = RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
                continuationMode = cursor == 0 ? "NewSftEpoch" : "ResumeSft", domain = Domain, designPattern = Pattern,
                modelId = ModelId, modelVersion = "v1", datasetVersion = "v1",
                materialFraming = RepositoryOwnedSupervisedContinuationState.PromptLineFeedResponseFramingName,
                targetMode = RepositoryOwnedSupervisedContinuationState.AllTargetsModeName,
                contextLength = _contextLength, expectedCursor = cursor, maximumLessonsPerCall = 1, parentCheckpointStep = cursor + 1,
                parentManifestSha256 = parentManifest, parentWeightsSha256 = parentWeights, tokenizerSha256 = _runtime.TokenizerSha256,
                runtimeConfigSha256 = _runtime.ConfigSha256, sealedDatasetManifestSha256 = _dataset.ManifestSha256,
                transactionId = "tiny-sft-tx-" + cursor, sourceAdmissionBasis = "fbe/mc/tiny owner-authorized local structural lessons",
                runtimeCompatibility = _runtime,
                optimizerSettings = new { learningRate = .001f, beta1 = .9f, beta2 = .95f, weightDecay = 0f, epsilon = 1e-8f, gradientClipNorm = 1f },
                nextLesson = new { rowId = _dataset.Lessons[replaceLesson ? 1 : cursor].RowId, weight = 1d, learningRateBudget = .001f },
                orderedRows = (replaceLesson ? _dataset.Lessons.Reverse() : _dataset.Lessons)
                    .Select(row => new { rowId = row.RowId, sourceId = row.Lesson.SourceId, contentSha256 = row.ContentSha256 })
            };
            Write(Path.Combine(catalog, "grant.json"), JsonSerializer.SerializeToUtf8Bytes(document, Json));
            _environment[CodeDocumentationSupervisedContinuationConfiguration.ModeEnvironmentName] = CodeDocumentationSupervisedContinuationConfiguration.SupervisedContinuationModeName;
            _environment[CodeDocumentationSupervisedContinuationConfiguration.CatalogEnvironmentName] = catalog;
        }

        internal RepositoryOwnedSupervisedModelCheckpointLoadResult OpenPublished(int step)
        {
            var result = new RepositoryOwnedModelCheckpointLoader().LoadLatestSupervisedCompatible(Root, Domain, Pattern, ModelId, "v1", _runtime);
            Assert.True(result.IsSuccess, result.ErrorMessage); Assert.Equal(step, result.Value!.Manifest.Step); return result.Value;
        }
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("The SFT fixture requires the repository containing LlmFromScratch.sln.");
    }
    private static void Write(string path, byte[] bytes) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllBytes(path, bytes); }
    private static string[] Snapshot(string root) => Directory.GetFiles(root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
        .Select(path => Path.GetRelativePath(root, path) + "|" + Hash(File.ReadAllBytes(path)) + "|" + File.GetLastWriteTimeUtc(path).Ticks).ToArray();

    // The last link of the card about continuing supervised training: exactly two
    // minimal lessons, each in its own session of a new host, and the second session
    // continues from the saved moments of the first one's optimizer and not from new ones.
    // The training here is minimal in volume: two lessons, two updates, and the
    // quality of the training is neither measured nor claimed by this check.
    [Fact]
    public async Task TwoMinimalLessonsInSeparateSessionsResumeTheSavedOptimizerMoments()
    {
        var fixture = new Fixture(); // It is preserved even on a failure: an unknown training state is not restarted.
        output.WriteLine("retainedFixture=" + fixture.Root);
        var parentWeights = File.ReadAllBytes(fixture.ParentWeights);
        var sessions = new List<IncrementalTrainingSession>();
        var trained = new List<SupervisedTransactionTrainingReceipt>();

        // Lesson one: the grant for cursor 0 is a new epoch from the published parent.
        fixture.WriteGrant(0, fixture.ParentManifest, Hash(parentWeights));
        var firstLesson = await RunOneLesson(fixture, expectedParentStep: 1);
        Assert.Equal(1, firstLesson.Cursor);

        // The first lesson published a new version; its saved state becomes
        // the parent of the second lesson and from then on is read only from disk.
        using (var published = fixture.OpenPublished(2))
            fixture.WriteGrant(1, published.Manifest.ManifestSha256, published.WeightsSha256);
        var savedByFirst = AdamWPortableState.Read(File.ReadAllBytes(
            RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(fixture.Root, Fixture.Domain,
                Fixture.Pattern, Fixture.ModelId, "v1", 2).Value!.OptimizerStatePath));
        Assert.True(savedByFirst.IsSuccess, savedByFirst.ErrorMessage);
        Assert.Equal(1, savedByFirst.Value!.Step);

        // Lesson two: another host, another session, a continuation from cursor 1.
        var secondLesson = await RunOneLesson(fixture, expectedParentStep: 2);
        Assert.Equal(2, secondLesson.Cursor);

        // Two different sessions and two different live optimizers: not one is reused.
        Assert.Equal(2, sessions.Count);
        Assert.NotSame(sessions[0], sessions[1]);
        Assert.NotSame(sessions[0].Optimizer, sessions[1].Optimizer);

        // The first lesson began a new epoch: it did not accept any moment records at all.
        Assert.Equal(RepositoryOwnedSupervisedContinuationMode.NewSftEpoch, trained[0].ResumeReceipt.InitializationMode);
        Assert.Equal(0, trained[0].ResumeReceipt.ImportedOptimizerEntryCount);
        Assert.Equal(0, trained[0].OptimizerStepBeforeTraining);
        Assert.Equal(1, trained[0].OptimizerStepAfterTraining);

        // The second lesson continued: the product itself calls its mode a continuation.
        var resume = trained[1].ResumeReceipt;
        Assert.Equal(RepositoryOwnedSupervisedContinuationMode.ResumeSft, resume.InitializationMode);
        // The moments came from the saved ones: the live optimizer stood at step zero before the import,
        // while after the import it carries exactly the value that the first lesson recorded.
        Assert.Equal(0, resume.OptimizerStepBeforeImport);
        Assert.Equal(savedByFirst.Value.Step, resume.OptimizerStepAfterImport);
        Assert.Contains(SupervisedContinuationResumeStep.ImportOptimizerState, resume.CompletedSteps);
        // As many moment records are accepted as there are verified bindings, and not zero.
        Assert.NotEmpty(resume.VerifiedOptimizerBindingKeys);
        Assert.Equal(resume.VerifiedOptimizerBindingKeys.Count, resume.ImportedOptimizerEntryCount);
        // No second optimizer appeared: the step moved from the transferred value.
        Assert.Equal(savedByFirst.Value.Step, trained[1].OptimizerStepBeforeTraining);
        Assert.Equal(2, trained[1].OptimizerStepAfterTraining);

        // The output of the chain is fit for a third session: the published state is at step 2.
        var savedBySecond = AdamWPortableState.Read(File.ReadAllBytes(
            RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(fixture.Root, Fixture.Domain,
                Fixture.Pattern, Fixture.ModelId, "v1", 3).Value!.OptimizerStatePath));
        Assert.True(savedBySecond.IsSuccess, savedBySecond.ErrorMessage);
        Assert.Equal(2, savedBySecond.Value!.Step);

        // Exactly two lessons and exactly two training updates for the whole chain; the parent is intact.
        Assert.Equal(2, trained.Count);
        Assert.Equal(2, trained.Sum(receipt => receipt.PerformedSupervisedUpdateCount));
        Assert.Equal(parentWeights, File.ReadAllBytes(fixture.ParentWeights));
        output.WriteLine($"lessons={trained.Count}; sessions={sessions.Count}; optimizerSteps=0->"
            + $"{trained[0].OptimizerStepAfterTraining}->{trained[1].OptimizerStepAfterTraining}; "
            + $"resumedFromStep={resume.OptimizerStepAfterImport}; importedMomentEntries="
            + $"{resume.ImportedOptimizerEntryCount}; trainingQualityMeasured=false");

        // One lesson through the ordinary product caller: a fresh host, its session,
        // the request path of the continuation. The check touches nothing past this path.
        async Task<CodeDocumentationSupervisedContinuationResponseV1> RunOneLesson(Fixture f, int expectedParentStep)
        {
            await using var app = Program.CreateLocalLoopbackHostCore([], f.ReadEnvironment, f.Root);
            await app.StartAsync();
            var owner = app.Services.GetRequiredService<CodeDocumentationSupervisedContinuationComposition>();
            owner.SessionCreatedForTesting = sessions.Add;
            Assert.NotNull(owner.Coordinator);
            owner.Coordinator!.TrainingCompletedForTesting = trained.Add;
            using var client = new HttpClient { BaseAddress = Program.ResolveStartedLoopbackAddress(app) };
            using var response = await client.PostAsJsonAsync(
                CodeDocumentationSupervisedContinuationEndpoint.EndpointPath, new { selector = f.Selector });
            var body = await response.Content.ReadAsStringAsync();
            output.WriteLine(body);
            Assert.True(response.StatusCode == HttpStatusCode.OK, body);
            var receipt = JsonSerializer.Deserialize<CodeDocumentationSupervisedContinuationResponseV1>(body, Json)!;
            Assert.True(receipt.IsSuccess);
            Assert.Equal(1, receipt.PerformedSupervisedUpdateCount);
            Assert.Equal(expectedParentStep, receipt.ParentCheckpointStep);
            await app.StopAsync();
            return receipt;
        }
    }
}
