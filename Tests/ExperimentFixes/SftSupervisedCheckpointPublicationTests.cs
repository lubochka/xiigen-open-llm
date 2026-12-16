// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ContinuousLearning;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the last step of the supervised training chain: an accepted
// lesson candidate must become a real next checkpoint with its own
// version 3 manifest.
//
// What is checked, in human terms: the lesson "question → right answer" reaches the
// acceptance of the candidate, and after the acceptance a full model, three continuation state files and a manifest
// that calls itself the version 3 contract of supervised-only training appear in the canonical leaf of the step
// "parent plus one". While there is no
// publication, the next session opens the former checkpoint, and the chain
// of training breaks at the last step.
//
// The positive case: the full accepted set is published, the manifest names the
// version 3 contract, binds the fingerprints and lengths of the three state files, carries the
// lineage of the parent and the mandatory manifest of the lesson set, and a repeat of the same
// publication returns the same manifest without a second write.
//
// The discriminating negative cases: there is no preference manifest in the manifest at all;
// the fingerprint of the published weights and the fingerprint of the accepted adapter snapshot
// are different fields with different values; the store step equals "parent plus
// one" and not the optimizer step; a shifted parent and a candidate that was not accepted
// do not pass the publication.
//
// The boundary of honesty: there are zero training lessons here, zero model calls, zero forward and
// backward passes. One optimizer step on two standalone
// parameters is made only in order to obtain real portable bytes of
// its state, as in the already accepted check of the neighbouring layer. The bytes of the full model
// are presented as a given deterministic set: this owner identifies them by
// a fingerprint and a byte count and not by parsing the weight format. The quality of training
// is not measured by this slice.
public sealed class SftSupervisedCheckpointPublicationTests
{
    // The domain of the lesson: it is also a path segment and the domain of each row of the set.
    private const string Domain = "csharp-code-documentation";

    // The design pattern as a part of the path.
    private const string DesignPattern = "learning-unit";

    // The model identity as a part of the path.
    private const string ModelId = "rp01-csharp-small";

    // The model version as a part of the path.
    private const string ModelVersion = "v1";

    // The version of the lesson set as a part of the set's path.
    private const string DatasetVersion = "v1";

    // The parent step on the scale of the checkpoint store.
    private const int ParentCheckpointStep = 1;

    // The expected name of the manifest contract: it is asserted by a literal and not by the same
    // constant of the product that is being checked.
    private const string ExpectedSchemaName =
        "repository-owned-model-checkpoint-manifest-v3-sft-continuation";

    // The expected name of the kind of training in the manifest, also by a literal.
    private const string ExpectedTrainingKindName = "SupervisedOnly";

    [Fact]
    public void AcceptedSupervisedCandidate_BecomesNextCheckpointWithVersionThreeManifest()
    {
        // The repository root of this check: a real temporary directory with those
        // identifying project files that the existing training artifact
        // layout requires.
        var repositoryRoot = CreateTemporaryRepositoryRoot();
        try
        {
            // The fixed creation time of the reservation is set by the time source.
            var createdAt = new DateTimeOffset(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);
            // The owner of the supervised training transactions receives a time source.
            var store = new FileSupervisedTrainingTransactionStore(
                new FixedTransactionClock(createdAt));

            // A real manifest of a sealed lesson set: its fingerprint goes both into
            // the continuation descriptor and into the mandatory manifest of the set in the
            // checkpoint manifest.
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

            // A real optimizer state: two parameters, one step, then
            // the existing export of the portable state. The format is not rewritten.
            var parameters = new[] { Matrix(1f, 2, 3), Matrix(5f, 1, 2, 3) };
            var optimizer = new AdamW();
            RunOneStep(optimizer, parameters);
            var portableState = optimizer.ExportPortableState(Bind(parameters));
            var optimizerStateBytes = portableState.ToBytes();
            // The key names are taken from the optimizer state itself.
            var optimizerBindingKeys = portableState.Entries
                .Select(entry => entry.Key)
                .ToArray();

            // The bytes of the random number generator state are presented as they are.
            var randomStateBytes = Utf8Bytes(
                "{\"algorithm\":\"splitmix64/v1\",\"state\":\"17\"}");
            // The bytes of the adapter snapshot are presented as they are: this owner
            // identifies the snapshot by a fingerprint and a byte count.
            var adapterSnapshotBytes = Enumerable
                .Range(0, 64)
                .Select(index => (byte)(index * 3 % 251))
                .ToArray();

            // The fingerprint of the parent's weights and the fingerprint of its manifest: with them both the
            // transaction request and the checkpoint manifest bind the base to the parent.
            var parentWeightsSha256 = Sha256Hex(Utf8Bytes("weights-of-parent-step-1"));
            var parentWeightsByteLength = 47_899_519L;
            var parentManifestSha256 = Sha256Hex(Utf8Bytes("manifest-of-parent-step-1"));

            // A real continuation description of this candidate: its canonical
            // bytes are made by the existing serializer of the continuation description.
            var continuationBytes = BuildContinuationBytes(
                parentCheckpointStep: ParentCheckpointStep,
                weightsSha256: parentWeightsSha256,
                optimizerStep: portableState.Step,
                optimizerStateBytes: optimizerStateBytes,
                optimizerBindingKeys: optimizerBindingKeys,
                randomStateBytes: randomStateBytes,
                sealedDatasetManifestSha256: datasetManifestSha256);

            // A request for a transaction leaf: the address, the linked parent and the identification
            // of the material that the accepted candidate must match.
            var request = Request(
                repositoryRoot,
                "sft-tx-publish-0001",
                ParentCheckpointStep,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);

            // The transaction leaf is created and receives the full set of four parts.
            var created = store.OpenOrCreate(request);
            Assert.True(created.IsSuccess, created.ErrorMessage);
            var leaf = created.Value!;
            WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.AdapterSnapshot,
                adapterSnapshotBytes);
            WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.OptimizerState,
                optimizerStateBytes);
            WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.RandomState,
                randomStateBytes);
            WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.ContinuationDescriptor,
                continuationBytes);

            // The candidate is accepted whole by the existing owner of the transactions.
            var accepted = store.CompleteCandidate(leaf, request);
            Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
            Assert.Equal(4, accepted.Value!.VerifiedPartCount);
            Assert.Equal(
                ParentCheckpointStep + 1,
                accepted.Value!.Reservation.ChildCheckpointStep);

            // The bytes of the full model of this checkpoint: a deterministic set
            // that the owner of the publication must put down bit for bit and bind
            // with its own fingerprint and byte count.
            var fullModelBytes = Enumerable
                .Range(0, 4096)
                .Select(index => (byte)(index * 7 % 241))
                .ToArray();
            var fullModelSha256 = Sha256Hex(fullModelBytes);

            // The lineage of the parent for the manifest: the fingerprint and the byte count of its weights,
            // as the already existing checkpoint publication records them.
            var parentIdentity = new RepositoryOwnedModelCheckpointParentIdentity(
                "training-artifacts/models/" + Domain + "/" + DesignPattern + "/"
                + ModelId + "/" + ModelVersion + "/checkpoints/000001/manifest.json",
                ParentCheckpointStep,
                parentWeightsSha256,
                parentWeightsByteLength);

            // The runtime identity of this checkpoint.
            var runtimeCompatibility = new RepositoryOwnedModelRuntimeCompatibility(
                Sha256Hex(Utf8Bytes("runtime-config")),
                Sha256Hex(Utf8Bytes("topology")),
                Sha256Hex(Utf8Bytes("tiny-byte-tokenizer")),
                Sha256Hex(Utf8Bytes("trainer")),
                Sha256Hex(Utf8Bytes("schema")),
                "h512-l4-q8-kv2-ff1408-v629-c2048");

            // A publication request for the accepted candidate: it binds the accepted leaf,
            // the sealed lesson set, the parent and the identity of the runtime environment.
            var publicationRequest =
                new RepositoryOwnedSupervisedModelCheckpointPublicationRequest(
                    leaf,
                    sealedDataset.Value!,
                    parentIdentity,
                    parentManifestSha256,
                    runtimeCompatibility,
                    createdAt,
                    new[] { "docs/plans/replanning-possible-diffs/fixes-based-on-experiments/21-sft-optimizer-continuity.md#5" });

            // The own publication path of supervised-only training: the accepted
            // candidate becomes the next checkpoint.
            var published = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(
                    publicationRequest,
                    stream => stream.Write(fullModelBytes));
            Assert.True(published.IsSuccess, published.ErrorMessage);

            // The canonical leaf of the step "parent plus one" is built by the existing
            // address owner and not by a concatenation of strings in the check.
            var publishedAddress = RepositoryOwnedSupervisedStateFiles
                .CreatePublishedStateAddress(
                    repositoryRoot,
                    Domain,
                    DesignPattern,
                    ModelId,
                    ModelVersion,
                    ParentCheckpointStep + 1);
            Assert.True(publishedAddress.IsSuccess, publishedAddress.ErrorMessage);
            var leafAddress = publishedAddress.Value!;

            // The checkpoint manifest really lies in the canonical leaf.
            Assert.True(
                File.Exists(leafAddress.Checkpoint.ManifestPath),
                "Опись точки сохранения не записана в каноническом листе шага «родитель плюс один»: "
                + leafAddress.Checkpoint.ManifestPath);

            // The manifest is read as a document and is checked further by fields.
            var manifestBytes = File.ReadAllBytes(leafAddress.Checkpoint.ManifestPath);
            using var manifestDocument = JsonDocument.Parse(manifestBytes);
            var root = manifestDocument.RootElement;

            // The name of the manifest contract must be the name of version 3 of supervised-only
            // training: this is exactly what was not there before the fix.
            Assert.Equal(ExpectedSchemaName, GetString(root, "schema"));
            // The training kind of this checkpoint is named by a separate field.
            Assert.Equal(ExpectedTrainingKindName, GetString(root, "trainingKind"));

            // There is no preference manifest in the manifest of a supervised lesson at all: neither an empty
            // one nor an invented one.
            Assert.False(root.TryGetProperty("dpoDatasetManifest", out _));

            // The store step equals "parent plus one" and not the optimizer step.
            Assert.Equal(ParentCheckpointStep + 1, root.GetProperty("step").GetInt32());
            Assert.NotEqual(portableState.Step, root.GetProperty("step").GetInt32());

            // The mandatory manifest of the lesson set is bound by its path and fingerprint.
            var datasetManifest = root.GetProperty("supervisedDatasetManifest");
            Assert.Equal(
                datasetManifestSha256,
                GetString(datasetManifest, "manifestSha256"));
            Assert.Equal(
                sealedDataset.Value!.Address.ManifestRelativePath,
                GetString(datasetManifest, "repositoryRelativeManifestPath"));

            // The lineage of the parent: the step and the fingerprint of the parent's weights, plus a
            // separate fingerprint of its manifest.
            var parentElement = root.GetProperty("parentCheckpoint");
            Assert.Equal(ParentCheckpointStep, parentElement.GetProperty("step").GetInt32());
            Assert.Equal(parentWeightsSha256, GetString(parentElement, "checkpointSha256"));
            Assert.Equal(parentManifestSha256, GetString(root, "parentManifestSha256"));

            // The fingerprint of the published weights and the fingerprint of the accepted adapter
            // snapshot are different fields with different values.
            Assert.Equal(fullModelSha256, GetString(root, "publishedWeightsSha256"));
            Assert.Equal(
                fullModelBytes.LongLength,
                root.GetProperty("publishedWeightsByteLength").GetInt64());
            Assert.Equal(
                Sha256Hex(adapterSnapshotBytes),
                GetString(root, "candidateAdapterSha256"));
            Assert.NotEqual(
                GetString(root, "publishedWeightsSha256"),
                GetString(root, "candidateAdapterSha256"));

            // The full model settled in the canonical leaf with exactly the presented
            // bytes.
            Assert.True(File.Exists(leafAddress.Checkpoint.WeightsPath));
            Assert.Equal(
                fullModelSha256,
                Sha256Hex(File.ReadAllBytes(leafAddress.Checkpoint.WeightsPath)));

            // The three continuation state files lie in the same leaf under their own
            // prefixed names of the canonical branch.
            Assert.True(File.Exists(leafAddress.ContinuationDescriptorPath));
            Assert.True(File.Exists(leafAddress.OptimizerStatePath));
            Assert.True(File.Exists(leafAddress.RandomStatePath));

            // The bytes of the three files are the same accepted bytes, bit for bit.
            Assert.Equal(
                continuationBytes,
                File.ReadAllBytes(leafAddress.ContinuationDescriptorPath));
            Assert.Equal(
                optimizerStateBytes,
                File.ReadAllBytes(leafAddress.OptimizerStatePath));
            Assert.Equal(
                randomStateBytes,
                File.ReadAllBytes(leafAddress.RandomStatePath));

            // The top manifest binds the fingerprints and the lengths of precisely these three files.
            var stateFiles = root.GetProperty("supervisedStateFiles");
            AssertStateFileBinding(
                stateFiles,
                "continuationDescriptor",
                "sft-continuation.json",
                continuationBytes);
            AssertStateFileBinding(
                stateFiles,
                "optimizerState",
                "sft-optimizer.bin",
                optimizerStateBytes);
            AssertStateFileBinding(
                stateFiles,
                "randomState",
                "sft-rng.json",
                randomStateBytes);

            // The typed continuation in the manifest: the scheduler policy begins
            // the session anew, the optimizer step stays its own scale, the cursor and the
            // target mode are preserved.
            var continuation = root.GetProperty("supervisedContinuation");
            Assert.Equal("NewSession", GetString(continuation, "schedulerPolicy"));
            Assert.Equal(
                portableState.Step,
                continuation.GetProperty("optimizerStep").GetInt32());
            Assert.Equal(
                ParentCheckpointStep,
                continuation.GetProperty("parentCheckpointStep").GetInt32());
            Assert.Equal(
                ParentCheckpointStep + 1,
                continuation.GetProperty("checkpointStep").GetInt32());
            Assert.Equal(1, continuation.GetProperty("cursor").GetInt32());
            Assert.Equal("AllTargets", GetString(continuation, "targetMode"));
            Assert.Equal(
                "prompt-linefeed-response",
                GetString(continuation, "materialFraming"));
            Assert.Equal(
                datasetManifestSha256,
                GetString(continuation, "sealedDatasetManifestSha256"));

            // The fingerprint of the manifest itself is not recursive: it is computed over the manifest without
            // its own value, so it cannot be the fingerprint of the whole file.
            var manifestSelfHash = GetString(root, "manifestSha256");
            Assert.Equal(64, manifestSelfHash!.Length);
            Assert.NotEqual(Sha256Hex(manifestBytes), manifestSelfHash);
            // The returned manifest and the written manifest name one fingerprint.
            Assert.Equal(manifestSelfHash, published.Value!.ManifestSha256);
            Assert.Equal(ExpectedSchemaName, published.Value!.Schema);

            // A snapshot of the leaf before the repeat: the path, the byte count, the fingerprint and the time of the
            // last write of each file.
            var before = SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot);

            // A repeat of the same publication returns the same manifest without a second write.
            var republished = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(
                    publicationRequest,
                    stream => stream.Write(fullModelBytes));
            Assert.True(republished.IsSuccess, republished.ErrorMessage);
            Assert.Equal(manifestSelfHash, republished.Value!.ManifestSha256);
            Assert.Equal(before, SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot));

            // A negative case: a candidate that was not accepted is not published. It has
            // its own child slot, so there is no slot conflict.
            var reservedOnlyRequest = Request(
                repositoryRoot,
                "sft-tx-publish-0002",
                parentCheckpointStep: 5,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);
            var reservedOnlyLeaf = store.OpenOrCreate(reservedOnlyRequest);
            Assert.True(reservedOnlyLeaf.IsSuccess, reservedOnlyLeaf.ErrorMessage);
            var notAcceptedVerdict = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(
                    new RepositoryOwnedSupervisedModelCheckpointPublicationRequest(
                        reservedOnlyLeaf.Value!,
                        sealedDataset.Value!,
                        new RepositoryOwnedModelCheckpointParentIdentity(
                            parentIdentity.RepositoryRelativeManifestPath,
                            5,
                            parentWeightsSha256,
                            parentWeightsByteLength),
                        parentManifestSha256,
                        runtimeCompatibility,
                        createdAt,
                        Array.Empty<string>()),
                    stream => stream.Write(fullModelBytes));
            Assert.False(notAcceptedVerdict.IsSuccess);
            Assert.Equal(
                "SFT_CHECKPOINT_CANDIDATE_NOT_ACCEPTED",
                notAcceptedVerdict.ErrorCode);

            // A negative case: the parent in the publication request is shifted
            // relative to the accepted candidate. The refusal is named by its own code, and
            // no new checkpoint appears meanwhile.
            var shiftedParentVerdict = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(
                    new RepositoryOwnedSupervisedModelCheckpointPublicationRequest(
                        leaf,
                        sealedDataset.Value!,
                        new RepositoryOwnedModelCheckpointParentIdentity(
                            parentIdentity.RepositoryRelativeManifestPath,
                            ParentCheckpointStep + 3,
                            parentWeightsSha256,
                            parentWeightsByteLength),
                        parentManifestSha256,
                        runtimeCompatibility,
                        createdAt,
                        Array.Empty<string>()),
                    stream => stream.Write(fullModelBytes));
            Assert.False(shiftedParentVerdict.IsSuccess);
            Assert.Equal(
                "SFT_CHECKPOINT_PARENT_CONFLICT",
                shiftedParentVerdict.ErrorCode);

            // A negative case: a foreign manifest of a lesson set does not replace the
            // mandatory manifest of the accepted candidate.
            var foreignDatasetAddress = RepositoryOwnedSupervisedDatasetManifest
                .CreateDatasetAddress(repositoryRoot, Domain, DesignPattern, "v2");
            Assert.True(foreignDatasetAddress.IsSuccess, foreignDatasetAddress.ErrorMessage);
            var foreignDataset = RepositoryOwnedSupervisedDatasetManifest.Seal(
                foreignDatasetAddress.Value!,
                new[]
                {
                    new RepositoryOwnedSupervisedLessonRow(
                        "tiny-sft-9",
                        Lesson("a", "zz", "fbe/mc/tiny/row9")),
                },
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                SupervisedTargetMode.AllTargets);
            Assert.True(foreignDataset.IsSuccess, foreignDataset.ErrorMessage);
            var foreignDatasetVerdict = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(
                    new RepositoryOwnedSupervisedModelCheckpointPublicationRequest(
                        leaf,
                        foreignDataset.Value!,
                        parentIdentity,
                        parentManifestSha256,
                        runtimeCompatibility,
                        createdAt,
                        Array.Empty<string>()),
                    stream => stream.Write(fullModelBytes));
            Assert.False(foreignDatasetVerdict.IsSuccess);
            Assert.Equal(
                "SFT_CHECKPOINT_DATASET_CONFLICT",
                foreignDatasetVerdict.ErrorCode);

            // The negative cases published nothing: the composition of the leaf is the same.
            Assert.Equal(before, SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot));

            Console.WriteLine(
                "Проверка повторов публикации: все три файла состояния, чужие веса и своя частичная запись.");
            // A sealed repeat does not call the writer but reads every sidecar.
            foreach (var path in new[]
                     {
                         leafAddress.ContinuationDescriptorPath,
                         leafAddress.OptimizerStatePath,
                         leafAddress.RandomStatePath,
                     })
            {
                var original = File.ReadAllBytes(path);
                var corrupt = original.ToArray();
                corrupt[0] ^= 1;
                File.WriteAllBytes(path, corrupt);
                var corruptSnapshot = SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot);
                var rejected = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                    .PublishSupervisedNext(publicationRequest,
                        _ => throw new InvalidOperationException("Запечатанный повтор не пишет модель."));
                Assert.False(rejected.IsSuccess);
                Assert.Equal("SFT_CHECKPOINT_MANIFEST_STATE_BINDING_MISMATCH", rejected.ErrorCode);
                Assert.Equal(corruptSnapshot, SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot));
                File.WriteAllBytes(path, original);
            }

            // After a failure before the manifest, foreign weights are not assigned to the accepted transaction.
            File.Delete(leafAddress.Checkpoint.ManifestPath);
            var foreignWeights = fullModelBytes.ToArray();
            foreignWeights[0] ^= 1;
            File.WriteAllBytes(leafAddress.Checkpoint.WeightsPath, foreignWeights);
            var foreignSnapshot = SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot);
            var foreignWeightsVerdict = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(publicationRequest, stream => stream.Write(fullModelBytes));
            Assert.False(foreignWeightsVerdict.IsSuccess);
            Assert.Equal("SFT_CHECKPOINT_CHILD_SLOT_CONFLICT", foreignWeightsVerdict.ErrorCode);
            Assert.Equal(foreignSnapshot, SnapshotLeaf(leafAddress.Checkpoint.CheckpointRoot));

            // Its own partial write continues the publication without overwriting the weights.
            File.WriteAllBytes(leafAddress.Checkpoint.WeightsPath, fullModelBytes);
            var weightsWrittenAt = File.GetLastWriteTimeUtc(leafAddress.Checkpoint.WeightsPath);
            var resumed = RepositoryOwnedIncrementalTrainingCheckpointPublisher
                .PublishSupervisedNext(publicationRequest, stream => stream.Write(fullModelBytes));
            Assert.True(resumed.IsSuccess, resumed.ErrorMessage);
            Assert.Equal(manifestSelfHash, resumed.Value!.ManifestSha256);
            Assert.Equal(weightsWrittenAt, File.GetLastWriteTimeUtc(leafAddress.Checkpoint.WeightsPath));
            var strict = RepositoryOwnedSupervisedModelCheckpointManifestSealer
                .OpenSealedSupervised(leafAddress.Checkpoint);
            Assert.True(strict.IsSuccess, strict.ErrorMessage);

            Console.WriteLine(
                "parentStep=" + ParentCheckpointStep
                + " childStep=" + root.GetProperty("step").GetInt32()
                + " optimizerStep=" + portableState.Step
                + " schema=" + GetString(root, "schema")
                + " trainingKind=" + GetString(root, "trainingKind")
                + " publishedWeightsSha=" + fullModelSha256[..16]
                + " candidateAdapterSha=" + GetString(root, "candidateAdapterSha256")![..16]
                + " datasetManifestSha=" + datasetManifestSha256[..16]
                + " manifestSelfHash=" + manifestSelfHash[..16]
                + " leafFiles=" + before.Count
                + " notAcceptedCode=" + notAcceptedVerdict.ErrorCode
                + " shiftedParentCode=" + shiftedParentVerdict.ErrorCode
                + " foreignDatasetCode=" + foreignDatasetVerdict.ErrorCode);
        }
        finally
        {
            // The temporary root of this check is deleted as a whole.
            DeleteTemporaryRepositoryRoot(repositoryRoot);
        }
    }

    // Compares one binding of a state file in the top manifest with its bytes.
    private static void AssertStateFileBinding(
        JsonElement stateFiles,
        string propertyName,
        string expectedFileName,
        byte[] expectedBytes)
    {
        // The binding of this part inside the set of bindings of the top manifest.
        var binding = stateFiles.GetProperty(propertyName);
        // The file name is asserted by a literal of the canonical branch.
        Assert.Equal(expectedFileName, GetString(binding, "fileName"));
        // The fingerprint of the binding is computed over the same bytes that settled in the file.
        Assert.Equal(Sha256Hex(expectedBytes), GetString(binding, "sha256"));
        // The byte count of the binding matches the byte count of these same bytes.
        Assert.Equal(
            expectedBytes.LongLength,
            binding.GetProperty("byteLength").GetInt64());
    }

    // The string value of a named field of the document.
    private static string? GetString(JsonElement element, string propertyName)
        => element.GetProperty(propertyName).GetString();

    // Writes one part of the leaf and checks that the write succeeded.
    private static void WritePart(
        FileSupervisedTrainingTransactionStore store,
        SupervisedTrainingTransactionLeaf leaf,
        SupervisedTrainingTransactionPart part,
        byte[] bytes)
    {
        // The part is written by the transaction owner, not by a direct file write.
        var written = store.WritePart(leaf, part, bytes);
        Assert.True(written.IsSuccess, written.ErrorMessage);
    }

    // A request for a transaction leaf with the values common to this check.
    private static SupervisedTrainingTransactionRequest Request(
        string repositoryRoot,
        string transactionId,
        int parentCheckpointStep,
        string parentManifestSha256,
        string parentWeightsSha256,
        string sealedDatasetManifestSha256)
        => new(
            repositoryRoot,
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            transactionId,
            parentCheckpointStep,
            parentManifestSha256,
            parentWeightsSha256,
            sealedDatasetManifestSha256,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);

    // The canonical bytes of the continuation description are made by its real owner.
    private static byte[] BuildContinuationBytes(
        int parentCheckpointStep,
        string weightsSha256,
        int optimizerStep,
        byte[] optimizerStateBytes,
        IReadOnlyList<string> optimizerBindingKeys,
        byte[] randomStateBytes,
        string sealedDatasetManifestSha256)
    {
        // The continuation description is assembled from already prepared parts.
        var created = RepositoryOwnedSupervisedContinuationState.Create(
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            parentCheckpointStep,
            parentCheckpointStep + 1,
            weightsSha256,
            optimizerStep,
            optimizerStateBytes,
            new RepositoryOwnedSupervisedOptimizerSettings(
                learningRate: 0.001f,
                beta1: 0.9f,
                beta2: 0.95f,
                weightDecay: 0f,
                epsilon: 1e-8f,
                gradientClipNorm: 1f),
            optimizerBindingKeys,
            randomStateBytes,
            tokenizerSha256: Sha256Hex(Utf8Bytes("tiny-byte-tokenizer")),
            runtimeConfigSha256: Sha256Hex(Utf8Bytes("runtime-config")),
            topology: new ModelConfigurationIdentity(
                629,
                2048,
                512,
                4,
                8,
                2,
                1408,
                10000f,
                1e-5f,
                Sha256Hex(Utf8Bytes("topology"))),
            lora: new LoraConfigurationIdentity(
                8,
                16f,
                2f,
                0f,
                new[] { "q", "v" },
                Sha256Hex(Utf8Bytes("lora"))),
            sealedDatasetManifestSha256: sealedDatasetManifestSha256,
            cursor: 1,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.True(created.IsSuccess, created.ErrorMessage);
        // The canonical bytes of the continuation description.
        var written = RepositoryOwnedSupervisedContinuationState.WriteCanonicalBytes(
            created.Value!);
        Assert.True(written.IsSuccess, written.ErrorMessage);
        return written.Value!;
    }

    // A snapshot of all the files of the leaf: the name, the byte count, the fingerprint and the time of the last
    // write. It shows whether a new write appeared.
    private static List<string> SnapshotLeaf(string leafRoot)
        => Directory
            .EnumerateFiles(leafRoot)
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => string.Join(
                '|',
                Path.GetFileName(path),
                new FileInfo(path).Length.ToString(),
                Sha256Hex(File.ReadAllBytes(path)),
                File.GetLastWriteTimeUtc(path).Ticks.ToString()))
            .ToList();

    // A temporary repository root with the identifying files of the project.
    private static string CreateTemporaryRepositoryRoot()
    {
        // A unique directory in the system's temporary directory.
        var root = Path.GetFullPath(Path.Combine(
            Path.GetTempPath(),
            "sft-publish-" + Guid.NewGuid().ToString("N")));
        // The root directory is created anew.
        Directory.CreateDirectory(root);
        // The identifying file of the project's solution.
        File.WriteAllBytes(
            Path.Combine(root, "LlmFromScratch.sln"),
            Utf8Bytes("опознавательный файл проекта для этой проверки"));
        // The identifying directory of the incremental training project.
        Directory.CreateDirectory(Path.Combine(root, "14.ContinuousLearning"));
        // The identifying directory of the preference training project.
        Directory.CreateDirectory(Path.Combine(root, "11.DPO"));
        return root;
    }

    // Deletes the temporary root of this check as a whole.
    private static void DeleteTemporaryRepositoryRoot(string root)
    {
        try
        {
            // The temporary root is deleted together with its whole tree.
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
        catch (IOException)
        {
            // A failed cleaning of the temporary directory does not change the outcome of the check.
        }
    }

    // One optimizer step over the given parameters, so that it gets
    // accumulated gradient estimates and a nonzero step counter.
    private static void RunOneStep(AdamW optimizer, IReadOnlyList<Parameter> parameters)
    {
        // Each parameter is given its own gradient.
        foreach (var parameter in parameters)
        {
            // A gradient of the same shape as the parameter itself.
            var gradient = new Tensor(parameter.Value.Shape);
            // The gradient values are set deterministically.
            for (var index = 0; index < gradient.Data.Length; index++)
                gradient.Data[index] = 0.25f + (index * 0.125f);
            // The gradient is linked with its parameter.
            parameter.Value.Grad = gradient;
        }

        // One optimizer step at the given learning rate.
        optimizer.Step(parameters, 0.001f);
    }

    // One parameter of the given shape, filled with one value.
    private static Parameter Matrix(float value, params int[] dimensions)
    {
        // A parameter of the needed shape.
        var parameter = new Parameter(new Tensor(new TensorShape(dimensions)));
        // All the coordinates of the parameter receive one value.
        Array.Fill(parameter.Value.Data, value);
        return parameter;
    }

    // The bindings of stable parameter names to the parameters themselves.
    private static AdamWParameterBinding[] Bind(Parameter[] parameters)
        => parameters
            .Select((parameter, index) => new AdamWParameterBinding(
                "p" + index,
                parameter))
            .ToArray();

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

    // A source of fixed time for the reservation descriptor of this check.
    private sealed class FixedTransactionClock : ISupervisedTrainingTransactionClock
    {
        // The instant that this time source always returns.
        private readonly DateTimeOffset _instant;

        // Creates a time source with the given fixed instant.
        internal FixedTransactionClock(DateTimeOffset instant) => _instant = instant;

        // Returns the very same instant to each call.
        public AgentInfrastructure.OperationResult<DateTimeOffset> GetUtcNow()
            => AgentInfrastructure.OperationResult<DateTimeOffset>.Ok(_instant);
    }
}
