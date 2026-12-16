// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Text.Json;
using AgentInfrastructure;
using ContinuousLearning;
using LoRA;
using ModelServer;
using TensorCore.Layers;
using Tokenizer;
using TrainingLoop;
using TransformerModel;
using TransformerModel.Config;
using Xunit;
using DpoPairSideAuthorKind = DPO.Models.DpoPairSideAuthorKind;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed partial class SupervisedContinuationCoordinatorTests
{
    // One Fact, one native lesson. The common constructor only accepts the output;
    // RunCoordinatorLesson and the former training fixtures are not called here.
    [Fact]
    public async Task AcceptedLessonPublicationFailureRecoversWithoutRetraining()
    {
        var repositoryRoot = CreateTemporaryRepositoryRoot();
        var completed = false;
        _output.WriteLine("Recovery fixture owner: " + repositoryRoot);
        try
        {
            var modelConfig = new ModelConfig
            {
                VocabSize = 256, ContextLen = 8, HiddenDim = 8, NumLayers = 1,
                NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 16,
            };
            var lora = new LoraConfig { Rank = 2, Alpha = 16, Dropout = 0, TargetModules = ["q_proj", "v_proj"] };
            var training = new TrainingConfig
            {
                BatchSize = 1, SeqLen = 8, MaxLr = .001f, MinLr = .001f,
                WarmupSteps = 0, TotalSteps = 10, GradAccumSteps = 1,
                GradClipNorm = 1, WeightDecay = 0,
                CheckpointDir = Path.Combine(repositoryRoot, "unused-checkpoints"),
            };
            var vocabulary = JsonSerializer.SerializeToUtf8Bytes(new
            {
                Vocab = Enumerable.Range(0, 256).ToDictionary(value => value,
                    value => Convert.ToBase64String([(byte)value])),
                Merges = Array.Empty<object>(),
            });
            using var tokenizerInput = new MemoryStream(vocabulary);
            var tokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(tokenizerInput, 256);
            var tokenizerBytes = SaveTokenizerBytes(tokenizer);
            using var tokenizerReadback = new MemoryStream(tokenizerBytes);
            var strictTokenizer = BpeTokenizer.ValidateAndLoadCanonicalArtifact(tokenizerReadback, 256);
            Assert.Equal(new[] { 97, 10, 98 }, strictTokenizer.Encode("a\nb"));
            var tokenizerHash = Sha256Hex(tokenizerBytes);
            var compatibility = RuntimeCompatibility(tokenizerHash);
            var baseBytes = SaveCheckpointBytes(new LlmModel(modelConfig));

            // The old weights-only parent is written by the former native sealer.
            // Its mandatory DPO manifest is only a provenance fixture, 0 DPO calls.
            var dpoAddress = RepositoryOwnedTrainingArtifactLayout.CreateDpoDatasetAddress(
                repositoryRoot, Domain, DesignPattern, "v1").Value!;
            var dpoIdentity = RepositoryOwnedDpoDatasetManifestSealer.CreateRequestIdentity(
                [Sha256Hex(Utf8Bytes("coordinator-paid-reference"))],
                new(OpenWeightTeacherFamily.Qwen.ToString(), "qwen3.5:9b", HexOf('a'),
                    LegalTrainingTeacherAdmissionAuthority.OllamaModelLayerSha256DigestKind, HexOf('1')),
                new("coordinator-generation", "v1", HexOf('2')),
                new("coordinator-creator", "v1", HexOf('3')));
            Assert.True(dpoIdentity.IsSuccess, dpoIdentity.ErrorMessage);
            var teacher = new TrainingTeacherProvenance(
                TrainingTeacherSourceKind.ExternalTeacherOutput, OpenWeightTeacherFamily.Qwen,
                TrainingTeacherAccessMode.LocalHostedOpenWeight, TrainingTeacherHostingProvider.Ollama,
                "qwen3.5:9b", HexOf('a'), TrainingTeacherModelLicense.Apache20,
                ProviderTermsChecked: false, ProviderTermsAllowTraining: false,
                ClosedProprietaryModel: false, TeacherOutputUsedForTraining: true,
                Sha256Hex(Utf8Bytes("coordinator-request")), InvocationCount: 1)
            {
                ModelArtifactDigestKind = LegalTrainingTeacherAdmissionAuthority.OllamaModelLayerSha256DigestKind,
                ModelArtifactDigest = HexOf('1'),
            };
            var pair = DpoPairTrainingContentAuthority.Bind(new DpoPair(
                "tiny prompt", "chosen", "rejected", Domain, DateTimeOffset.UnixEpoch)
            {
                TeacherProvenance = teacher,
                GovernanceDecision = new(true, false, ["sha256:" + HexOf('a')]),
                ChosenAuthorship = new(DpoPairSideAuthorKind.OpenTeacher, teacher),
                RejectedAuthorship = new(DpoPairSideAuthorKind.LocalModel),
            });
            Assert.True(pair.IsSuccess, pair.ErrorMessage);
            var dpo = RepositoryOwnedDpoDatasetManifestSealer.PersistAndSeal(dpoAddress, dpoIdentity.Value!, [pair.Value!]);
            Assert.True(dpo.IsSuccess, dpo.ErrorMessage);
            var parentAddress = RepositoryOwnedTrainingArtifactLayout.CreateModelCheckpointAddress(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, 1).Value!;
            var parent = RepositoryOwnedModelCheckpointManifestSealer.PersistAndSeal(
                parentAddress, stream => stream.Write(baseBytes), new RepositoryOwnedModelCheckpointManifestRequest(
                    ParentCheckpoint: null, ColdStartReason: "tiny accepted-publication recovery fixture",
                    DpoDatasetManifest: new(dpoAddress.ManifestRelativePath, dpo.Value!.ManifestSha256),
                    RuntimeCompatibility: compatibility, CreatedAtUtc: DateTimeOffset.UnixEpoch,
                    ProvenanceRefs: ["fbe/mc/tiny/parent"]));
            Assert.True(parent.IsSuccess, parent.ErrorMessage);
            var originalParent = SnapshotTree(parentAddress.CheckpointRoot);

            var datasetAddress = RepositoryOwnedSupervisedDatasetManifest.CreateDatasetAddress(
                repositoryRoot, Domain, DesignPattern, DatasetVersion).Value!;
            var dataset = RepositoryOwnedSupervisedDatasetManifest.Seal(datasetAddress,
                [new RepositoryOwnedSupervisedLessonRow("tiny-sft-1", Lesson("a", "b", "fbe/mc/tiny/row1"))],
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse, SupervisedTargetMode.AllTargets);
            Assert.True(dataset.IsSuccess, dataset.ErrorMessage);
            WriteArtifact(datasetAddress.ManifestPath, dataset.Value!.ManifestUtf8Bytes.ToArray());
            WriteArtifact(datasetAddress.LessonsPath, dataset.Value.LessonsUtf8Bytes.ToArray());
            var catalog = Path.Combine(repositoryRoot, "recovery-grant");
            WriteArtifact(Path.Combine(catalog, "lesson.json"), Utf8Bytes(GrantDocument(
                "sft-recovery", RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
                "sft-recovery-1", parent.Value!.ManifestSha256, parent.Value.WeightsSha256,
                tokenizerHash, compatibility, dataset.Value.ManifestSha256, dataset.Value.Lessons,
                "tiny-sft-1", 0, 8, new(.001f, .9f, .95f, 0, 1e-8f, 1), newSftEpoch: true)));
            CodeDocumentationSupervisedContinuationConfiguration Configuration() =>
                CodeDocumentationSupervisedContinuationConfiguration.Resolve(name => name switch
                {
                    CodeDocumentationSupervisedContinuationConfiguration.ModeEnvironmentName =>
                        CodeDocumentationSupervisedContinuationConfiguration.SupervisedContinuationModeName,
                    CodeDocumentationSupervisedContinuationConfiguration.CatalogEnvironmentName => catalog,
                    _ => null,
                });
            var counter = new RecoveryCountingNativeExecutor();
            IncrementalTrainer Trainer() => new(new SupervisedCoordinatorNullStorage(),
                new CountingRefusingSupervisedSessionFactory(), legalTeacherAdmissionAuthority: null,
                new StableDpoTrainingExecutor(), counter, Path.Combine(repositoryRoot, "adapters"), lora);
            FileSupervisedTrainingTransactionStore Store() => new(new FixedTransactionClock(
                new DateTimeOffset(2026, 11, 26, 0, 0, 0, TimeSpan.Zero)));
            var child = RepositoryOwnedSupervisedStateFiles.CreatePublishedStateAddress(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, 2).Value!;
            SupervisedTrainingTransactionLeaf? accepted = null;
            IncrementalTrainingSession? trainedSession = null;
            var sessionCreations = 0;
            var first = new CodeDocumentationSupervisedContinuationCoordinator(Configuration(), repositoryRoot,
                Store(), Trainer(), (descriptor, cancellationToken) =>
                {
                    sessionCreations++;
                    var built = BuildSession(modelConfig, training, baseBytes, tokenizerBytes, descriptor);
                    Assert.True(built.IsSuccess, built.ErrorMessage);
                    trainedSession = built.Value!;
                    _ = LoraApplicator.ApplySeeded(trainedSession.Model, lora, 17, "sft-accepted-recovery");
                    return built;
                }, afterCandidateAcceptedForTesting: leaf =>
                {
                    Assert.True(leaf.IsCandidateAccepted);
                    accepted = leaf;
                    // After the acceptance: the weights will be written, while the transfer of optimizer.bin
                    // will meet a controlled file error before the manifest is written.
                    Directory.CreateDirectory(child.OptimizerStatePath);
                });
            var failedPublication = await first.ExecuteAsync("sft-recovery");
            // A failed publication is returned in a SUCCESSFUL envelope: the outcome and the refusal
            // code are taken from the receipt, so the performed lesson and the steps already
            // completed stay observable. The host does not receive "all is well" meanwhile: its
            // success flag and the status code of the response are derived from the same outcome.
            Assert.True(failedPublication.IsSuccess, failedPublication.ErrorMessage);
            var failedReceipt = failedPublication.Value!;
            Assert.Equal(CodeDocumentationSupervisedContinuationOutcome.Failed, failedReceipt.Outcome);
            Assert.Equal(RepositoryOwnedSupervisedModelCheckpointManifestSealer.UnavailableCode,
                failedReceipt.ErrorCode);
            Assert.NotNull(accepted);
            Assert.Equal(1, counter.Updates);
            Assert.Equal(1, sessionCreations);
            Assert.Equal(1, accepted!.AcceptedCandidate!.Continuation.OptimizerStep);
            Assert.False(File.Exists(child.Checkpoint.ManifestPath));
            Assert.True(File.Exists(child.Checkpoint.WeightsPath));
            var trainedBytes = File.ReadAllBytes(child.Checkpoint.WeightsPath);
            Assert.Equal(SaveCheckpointBytes(trainedSession!.Model), trainedBytes);
            var acceptedSnapshot = SnapshotTree(accepted.Address.TransactionLeafRoot);
            // The normal search is still fail-closed on an unsealed child.
            var ordinary = new RepositoryOwnedModelCheckpointLoader().LoadLatestCompatible(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, compatibility);
            Assert.False(ordinary.IsSuccess);
            Assert.Equal(RepositoryOwnedModelCheckpointLoader.CorruptCandidateErrorCode, ordinary.ErrorCode);
            Directory.Delete(child.OptimizerStatePath); // Only the empty fault directory created by this Fact.

            var recoveries = 0;
            CodeDocumentationSupervisedContinuationCoordinator FreshRetry() => new(Configuration(), repositoryRoot,
                Store(), Trainer(), (_, _) => throw new InvalidOperationException("Retry must not create a training session."),
                recoverAcceptedPublication: (leaf, runtime, cancellationToken) =>
                {
                    recoveries++;
                    return SupervisedAcceptedPublicationRecovery.Create(modelConfig,
                        () => new MemoryStream(tokenizerBytes, writable: false), leaf, runtime, cancellationToken);
                });

            // One negative repeat of the same accepted state: the foreign
            // weights stay in place; there is neither a new lesson nor a new number.
            var foreign = (byte[])trainedBytes.Clone();
            foreign[^1] ^= 1;
            File.WriteAllBytes(child.Checkpoint.WeightsPath, foreign);
            var conflict = await FreshRetry().ExecuteAsync("sft-recovery");
            Assert.False(conflict.IsSuccess);
            Assert.Equal(RepositoryOwnedSupervisedModelCheckpointManifestSealer.ChildSlotConflictCode, conflict.ErrorCode);
            Assert.Equal(foreign, File.ReadAllBytes(child.Checkpoint.WeightsPath));
            Assert.False(File.Exists(child.Checkpoint.ManifestPath));
            Assert.Equal(1, counter.Updates);
            File.WriteAllBytes(child.Checkpoint.WeightsPath, trainedBytes); // Putting back its own fixture bytes.

            var recovered = await FreshRetry().ExecuteAsync("sft-recovery");
            Assert.True(recovered.IsSuccess, recovered.ErrorMessage + " " + recovered.ErrorCode);
            Assert.Equal(CodeDocumentationSupervisedContinuationOutcome.RecoveredAndPublished, recovered.Value!.Outcome);
            Assert.Equal(0, recovered.Value.PerformedSupervisedUpdateCount);
            Assert.Equal(1, recovered.Value.PublishedCheckpointCount);
            Assert.Equal("sft-recovery-1", recovered.Value.TransactionId);
            Assert.Equal(2, recovered.Value.ChildCheckpointStep);
            Assert.Equal(1, recovered.Value.Cursor);
            Assert.Equal(acceptedSnapshot, SnapshotTree(accepted.Address.TransactionLeafRoot));
            Assert.Equal(originalParent, SnapshotTree(parentAddress.CheckpointRoot));
            Assert.Equal(trainedBytes, File.ReadAllBytes(child.Checkpoint.WeightsPath));
            var opened = new RepositoryOwnedModelCheckpointLoader().LoadLatestSupervisedCompatible(
                repositoryRoot, Domain, DesignPattern, ModelId, ModelVersion, compatibility);
            Assert.True(opened.IsSuccess, opened.ErrorMessage);
            using (var published = opened.Value!)
            {
                Assert.Equal(1, published.Manifest.Continuation.OptimizerStep);
                Assert.Equal(1, published.Manifest.Continuation.Cursor);
                Assert.Equal(RepositoryOwnedSupervisedSchedulerPolicy.NewSession, published.Manifest.Continuation.SchedulerPolicy);
                var loadedModel = new LlmModel(modelConfig);
                _ = LoraApplicator.Apply(loadedModel, lora);
                loadedModel.LoadCheckpoint(published.Weights);
                Assert.Equal(trainedBytes, SaveCheckpointBytes(loadedModel));
            }
            var publishedTree = SnapshotTree(child.Checkpoint.CheckpointRoot);
            var repeated = await FreshRetry().ExecuteAsync("sft-recovery");
            Assert.True(repeated.IsSuccess, repeated.ErrorMessage);
            Assert.Equal(CodeDocumentationSupervisedContinuationOutcome.AlreadyPublished, repeated.Value!.Outcome);
            Assert.Equal(0, repeated.Value.PerformedSupervisedUpdateCount);
            Assert.Equal(0, repeated.Value.PublishedCheckpointCount);
            Assert.Equal(recovered.Value.TransactionId, repeated.Value.TransactionId);
            Assert.Equal(recovered.Value.ChildCheckpointStep, repeated.Value.ChildCheckpointStep);
            Assert.Equal(2, recoveries); // Foreign-conflict + successful recovery; terminal repeat never creates a model.
            Assert.Equal(1, counter.Updates);
            Assert.Equal(1, sessionCreations);
            Assert.Equal(publishedTree, SnapshotTree(child.Checkpoint.CheckpointRoot));
            _output.WriteLine("Native series updates=1; retry updates=0; Generate=0; external calls=0; tokenizer Train=0.");
            _output.WriteLine("Training Forward/Backward=1/1 by the one-row native executor call chain; not separate runtime counters.");
            _output.WriteLine("Accepted adapter=" + accepted.AcceptedCandidate.AdapterSnapshot.Sha256
                + "; published full model=" + Sha256Hex(trainedBytes) + "; tokenizer=" + tokenizerHash);
            completed = true;
        }
        finally
        {
            if (completed)
            {
                DeleteTemporaryRepositoryRoot(repositoryRoot);
                Assert.False(Directory.Exists(repositoryRoot));
            }
            else
            {
                // Not to destroy the accepted state while a refusal is being diagnosed:
                // a repeated training is not part of the budget of this Fact.
                _output.WriteLine("Failed recovery fixture retained for inspection: " + repositoryRoot);
            }
        }
    }

    // The counter observes the real executor of the series; it does not replace the mathematical
    // implementation and, before the launch, forbids overspending the only lesson.
    //
    // THE SIGNATURE OF THE SERIES METHOD MUST MATCH THE CONTRACT WHOLE, to the last
    // optional parameter. An optional parameter in the contract does not make
    // the signature of the stand-in optional: C# counts as an implementation only a method with
    // the same signature, so a missed parameter silently turns this
    // stand-in into a NON-implementation. Then the series is governed by the default body
    // of the contract, it goes over the series in single steps, the single path below
    // deliberately throws an exception, the trainer muffles it into the code "the training step is not
    // performed", and the scenario "the training passed, the publication failed" stops
    // being reproduced at all, without a single build error. This is exactly what happened
    // when the contract received the completed-step flag as its sixth parameter.
    private sealed class RecoveryCountingNativeExecutor : ISupervisedTrainingStepExecutor
    {
        private readonly ProductionSupervisedTrainingStepExecutor _native = new();
        internal int Updates { get; private set; }
        public float Execute(IncrementalTrainingSession session, IReadOnlyList<int> tokens,
            float weight, IReadOnlyList<Parameter> parameters) => throw new InvalidOperationException("Series expected.");
        public float[] ExecuteSeries(IncrementalTrainingSession session, IReadOnlyList<SupervisedTokenStep> series,
            IReadOnlyList<Parameter> parameters, CancellationToken cancellationToken,
            Func<IDisposable>? acquireStepMutationPermit = null,
            Action<int, float>? stepCompleted = null)
        {
            Assert.Equal(0, Updates);
            Assert.Single(series);
            Updates += series.Count;
            // The completed-step flag goes further WITHOUT CHANGES, as the same
            // argument by which the right to change the model is already passed here:
            // the counter does not substitute for the training, so it does not invent a signal of its own about
            // a completed lesson either. Only the one who saw the update that returned is able
            // to raise the flag, that is, the trainer's owner of the series,
            // and it raises it exactly once per actually completed
            // lesson. Swallowing the flag here would mean leaving the real
            // count of completed rows empty with a performed lesson.
            return _native.ExecuteSeries(session, series, parameters, cancellationToken,
                acquireStepMutationPermit, stepCompleted);
        }
    }
}
