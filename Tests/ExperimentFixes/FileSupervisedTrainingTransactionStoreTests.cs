// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using ContinuousLearning;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the dedicated owner of a supervised-only training transaction:
// about the typed address of the leaf, about the atomic write of the four parts of the state,
// about the acceptance of a candidate and about reopening by the reservation descriptor.
//
// The positive case: the leaf is created, the four parts are written one at a time,
// the acceptance passes on the full set, and the whole accepted set is re-read from
// disk.
//
// The seam: the bytes of the optimizer state are obtained by a real export of the portable
// state of a live optimizer; the bytes of the continuation description by the real
// canonical serializer of the continuation description; the fingerprint of the lesson
// set manifest by the real manifest of a sealed set. The names of the four parts
// are asserted as literals, not by the same constants that are being checked.
//
// Discriminating negative cases: an incomplete set, a substitution of the bytes of a part with the
// same length, a changed length of a part, a path part occupied by a file instead of a directory,
// a displaced parent and a child place occupied by someone else are refused with their own
// named codes.
//
// The honesty limit: there are zero training lessons here, zero model calls, zero forward and
// backward passes. One optimizer step on two independent
// parameters is made only to obtain real portable bytes
// of its state, as in the already accepted check of the neighbouring layer. This slice does not make
// the supervised-only training path end-to-end.
public sealed class FileSupervisedTrainingTransactionStoreTests
{
    // The subject of the transaction: it is both a part of the path and the subject of each lesson row.
    private const string Domain = "csharp-code-documentation";

    // The design pattern as a part of the path.
    private const string DesignPattern = "learning-unit";

    // The model identity as a part of the path.
    private const string ModelId = "rp01-csharp-small";

    // The model version as a part of the path.
    private const string ModelVersion = "v1";

    // The version of the lesson set as a part of the set's path.
    private const string DatasetVersion = "v1";

    [Fact]
    public void TransactionLeafAcceptsFullCandidateSetAndReopensByReservationDescriptor()
    {
        // The repository root of this check: a real temporary directory with the very same
        // identifying files of the project that the existing layout of training
        // artifacts requires. This way the bytes land in a real artifact tree
        // but not inside the project's working directory.
        var repositoryRoot = CreateTemporaryRepositoryRoot();
        try
        {
            // The fixed creation time of the reservation is set by the time source.
            var createdAt = new DateTimeOffset(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);
            // The transaction owner receives the time source as an interface.
            var store = new FileSupervisedTrainingTransactionStore(
                new FixedTransactionClock(createdAt));

            // A real manifest of a sealed lesson set: its fingerprint goes both into
            // the continuation description and into the identification of the request's material.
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

            // The bytes of the random number generator's state are presented as they are:
            // the format of the generator state belongs to its owner.
            var randomStateBytes = Utf8Bytes(
                "{\"algorithm\":\"splitmix64/v1\",\"state\":\"17\"}");
            // The bytes of the adapter snapshot are presented as they are: this owner
            // identifies the snapshot by its fingerprint and byte count, not by parsing the format.
            var adapterSnapshotBytes = Enumerable
                .Range(0, 64)
                .Select(index => (byte)(index * 3 % 251))
                .ToArray();

            // The fingerprint of the parent's weights and the fingerprint of its manifest: with them the request
            // links the base and the parent with the accepted candidate.
            var parentWeightsSha256 = Sha256Hex(Utf8Bytes("weights-of-parent-step-1"));
            var parentManifestSha256 = Sha256Hex(Utf8Bytes("manifest-of-parent-step-1"));

            // A real continuation description of this candidate: its canonical
            // bytes are made by the existing serializer of the continuation description.
            var continuationBytes = BuildContinuationBytes(
                parentCheckpointStep: 1,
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
                "sft-tx-0001",
                parentCheckpointStep: 1,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);

            // A transaction leaf is created only as a new one.
            var created = store.OpenOrCreate(request);
            Assert.True(created.IsSuccess, created.ErrorMessage);
            var leaf = created.Value!;

            // The address of the leaf lies under the directory of supervised training transactions.
            Assert.Equal(
                "training-artifacts/models/csharp-code-documentation/learning-unit/"
                + "rp01-csharp-small/v1/sft-transactions/sft-tx-0001",
                leaf.Address.TransactionLeafRootRelativePath);

            // The reservation descriptor links the transaction identifier, the parent, the step of the child
            // point and the fixed creation time; there is no accepted snapshot yet.
            Assert.Equal(SupervisedTrainingTransactionState.Reserved, leaf.Reservation.State);
            Assert.Equal("sft-tx-0001", leaf.Reservation.TransactionId);
            Assert.Equal(1, leaf.Reservation.ParentCheckpointStep);
            Assert.Equal(2, leaf.Reservation.ChildCheckpointStep);
            Assert.Equal(parentManifestSha256, leaf.Reservation.ParentManifestSha256);
            Assert.Equal(createdAt, leaf.Reservation.CreatedAt);
            Assert.Null(leaf.Reservation.AcceptedAdapterSha256);
            Assert.False(leaf.IsCandidateAccepted);

            // An incomplete set does not pass acceptance: while not a single part
            // has been written, the acceptance refuses with its named code.
            var emptyAcceptance = store.CompleteCandidate(leaf, request);
            Assert.False(emptyAcceptance.IsSuccess);
            Assert.Equal("SFT_TX_CANDIDATE_INCOMPLETE", emptyAcceptance.ErrorCode);

            // The four parts are written one at a time. The names of the parts are asserted
            // as literals, not by the same constants that are being checked.
            var adapterBinding = WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.AdapterSnapshot,
                adapterSnapshotBytes);
            Assert.Equal("candidate.lora", adapterBinding.FileName);
            var optimizerBinding = WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.OptimizerState,
                optimizerStateBytes);
            Assert.Equal("optimizer.bin", optimizerBinding.FileName);
            var randomBinding = WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.RandomState,
                randomStateBytes);
            Assert.Equal("rng.json", randomBinding.FileName);
            var continuationBinding = WritePart(
                store,
                leaf,
                SupervisedTrainingTransactionPart.ContinuationDescriptor,
                continuationBytes);
            Assert.Equal("continuation.json", continuationBinding.FileName);

            // Not a single short name of its own branch carries the prefix of the canonical
            // branch of a published checkpoint.
            foreach (var binding in leaf.PresentParts)
                Assert.DoesNotContain("sft-", binding.FileName);

            // The bindings of the parts carry the fingerprint and the byte count of precisely those bytes
            // that the real format owners gave.
            Assert.Equal(Sha256Hex(optimizerStateBytes), optimizerBinding.Sha256);
            Assert.Equal(optimizerStateBytes.LongLength, optimizerBinding.ByteLength);
            Assert.Equal(Sha256Hex(continuationBytes), continuationBinding.Sha256);

            // The four parts really do lie on disk under their names.
            Assert.True(File.Exists(leaf.Address.AdapterSnapshotPath));
            Assert.True(File.Exists(leaf.Address.OptimizerStatePath));
            Assert.True(File.Exists(leaf.Address.RandomStatePath));
            Assert.True(File.Exists(leaf.Address.ContinuationDescriptorPath));

            // The acceptance of the candidate on a full set: all four parts pass
            // a full re-read with a match of the byte count and of the fingerprint.
            var accepted = store.CompleteCandidate(leaf, request);
            Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
            var envelope = accepted.Value!;
            Assert.Equal(4, envelope.VerifiedPartCount);

            // The candidate's envelope links the accepted adapter snapshot with
            // the parent, with the lesson set manifest, with the cursor, with the state
            // of the optimizer and of the generator, and with the objective mode and the material framing.
            Assert.Equal(Sha256Hex(adapterSnapshotBytes), envelope.AdapterSnapshot.Sha256);
            Assert.Equal(
                adapterSnapshotBytes.LongLength,
                envelope.AdapterSnapshot.ByteLength);
            Assert.Equal(parentWeightsSha256, envelope.Continuation.WeightsSha256);
            Assert.Equal(
                datasetManifestSha256,
                envelope.Continuation.SealedDatasetManifestSha256);
            Assert.Equal(1, envelope.Continuation.Cursor);
            Assert.Equal(portableState.Step, envelope.Continuation.OptimizerStep);
            Assert.Equal(1, envelope.Continuation.ParentCheckpointStep);
            Assert.Equal(2, envelope.Continuation.CheckpointStep);
            Assert.Equal(
                SupervisedTargetMode.AllTargets,
                envelope.Continuation.TargetMode);
            Assert.Equal(
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                envelope.Continuation.MaterialFraming);
            Assert.Equal(
                Sha256Hex(optimizerStateBytes),
                envelope.StateFiles.OptimizerState.Sha256);

            // The reservation advanced into the accepted state and remembered the snapshot.
            Assert.Equal(
                SupervisedTrainingTransactionState.CandidateAccepted,
                envelope.Reservation.State);
            Assert.Equal(
                Sha256Hex(adapterSnapshotBytes),
                envelope.Reservation.AcceptedAdapterSha256);
            // The fixed creation time did not change on advancing.
            Assert.Equal(createdAt, envelope.Reservation.CreatedAt);

            // A snapshot of all the files of the leaf before the reopening: the path, the byte
            // count, the fingerprint and the last write time.
            var before = SnapshotLeaf(leaf.Address.TransactionLeafRoot);

            // Reopening with the same transaction identifier returns the same
            // accepted set: it reads the reservation descriptor and checks the parts anew.
            var reopened = store.OpenOrCreate(request);
            Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
            Assert.True(reopened.Value!.IsCandidateAccepted);
            Assert.Equal(
                envelope.AdapterSnapshot.Sha256,
                reopened.Value!.AcceptedCandidate!.AdapterSnapshot.Sha256);
            Assert.Equal(
                envelope.Continuation.OptimizerStep,
                reopened.Value!.AcceptedCandidate!.Continuation.OptimizerStep);
            Assert.Equal(4, reopened.Value!.AcceptedCandidate!.VerifiedPartCount);
            Assert.Equal(createdAt, reopened.Value!.Reservation.CreatedAt);

            // There was no new write on reopening: the composition of the files, their
            // bytes and the last write time match the snapshot taken before the opening.
            var after = SnapshotLeaf(leaf.Address.TransactionLeafRoot);
            Assert.Equal(before, after);

            // A negative case: a partial set of another leaf does not pass acceptance.
            // It has its own child place, so there is no conflict of places.
            var partialRequest = Request(
                repositoryRoot,
                "sft-tx-0002",
                parentCheckpointStep: 3,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);
            var partialLeaf = store.OpenOrCreate(partialRequest);
            Assert.True(partialLeaf.IsSuccess, partialLeaf.ErrorMessage);
            WritePart(
                store,
                partialLeaf.Value!,
                SupervisedTrainingTransactionPart.AdapterSnapshot,
                adapterSnapshotBytes);
            WritePart(
                store,
                partialLeaf.Value!,
                SupervisedTrainingTransactionPart.OptimizerState,
                optimizerStateBytes);
            var partialAcceptance = store.CompleteCandidate(
                partialLeaf.Value!,
                partialRequest);
            Assert.False(partialAcceptance.IsSuccess);
            Assert.Equal("SFT_TX_CANDIDATE_INCOMPLETE", partialAcceptance.ErrorCode);
            // The partial set did not become accepted: the reservation stayed reserved.
            Assert.Equal(
                SupervisedTrainingTransactionState.Reserved,
                partialLeaf.Value!.Reservation.State);

            // Negative cases of byte substitution on disk. A leaf with a full
            // set and its own child place.
            var tamperRequest = Request(
                repositoryRoot,
                "sft-tx-0003",
                parentCheckpointStep: 5,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);
            var tamperContinuationBytes = BuildContinuationBytes(
                parentCheckpointStep: 5,
                weightsSha256: parentWeightsSha256,
                optimizerStep: portableState.Step,
                optimizerStateBytes: optimizerStateBytes,
                optimizerBindingKeys: optimizerBindingKeys,
                randomStateBytes: randomStateBytes,
                sealedDatasetManifestSha256: datasetManifestSha256);
            var tamperLeaf = store.OpenOrCreate(tamperRequest);
            Assert.True(tamperLeaf.IsSuccess, tamperLeaf.ErrorMessage);
            WriteFullSet(
                store,
                tamperLeaf.Value!,
                adapterSnapshotBytes,
                optimizerStateBytes,
                randomStateBytes,
                tamperContinuationBytes);

            // A substitution of the bytes of the optimizer state with the same length: the length agreed,
            // so it is the fingerprint that must refuse.
            var sameLengthBytes = optimizerStateBytes.ToArray();
            sameLengthBytes[^1] = unchecked((byte)(sameLengthBytes[^1] + 1));
            Assert.Equal(optimizerStateBytes.Length, sameLengthBytes.Length);
            File.WriteAllBytes(tamperLeaf.Value!.Address.OptimizerStatePath, sameLengthBytes);
            var sameLengthVerdict = store.CompleteCandidate(
                tamperLeaf.Value!,
                tamperRequest);
            Assert.False(sameLengthVerdict.IsSuccess);
            Assert.Equal("SFT_STATE_FILES_HASH_MISMATCH", sameLengthVerdict.ErrorCode);

            // A changed length of the same part: it is the length that must refuse, and
            // this is another named code.
            var longerBytes = optimizerStateBytes.Append((byte)0).ToArray();
            Assert.NotEqual(optimizerStateBytes.Length, longerBytes.Length);
            File.WriteAllBytes(tamperLeaf.Value!.Address.OptimizerStatePath, longerBytes);
            var longerVerdict = store.CompleteCandidate(tamperLeaf.Value!, tamperRequest);
            Assert.False(longerVerdict.IsSuccess);
            Assert.Equal(
                "SFT_STATE_FILES_BYTE_LENGTH_MISMATCH",
                longerVerdict.ErrorCode);

            // A positive control of the substitution: returning the original bytes makes
            // the acceptance of this leaf successful, that is, it was exactly the substitutions that were refused.
            File.WriteAllBytes(
                tamperLeaf.Value!.Address.OptimizerStatePath,
                optimizerStateBytes);
            var restoredVerdict = store.CompleteCandidate(
                tamperLeaf.Value!,
                tamperRequest);
            Assert.True(restoredVerdict.IsSuccess, restoredVerdict.ErrorMessage);
            Assert.Equal(4, restoredVerdict.Value!.VerifiedPartCount);

            // A negative case: a path part is occupied by a file instead of a directory.
            // This is the boundary that exactly this owner closes.
            var occupiedDomain = "occupied-domain";
            var modelArtifactRoot = Path.Combine(
                repositoryRoot,
                "training-artifacts",
                "models");
            File.WriteAllBytes(
                Path.Combine(modelArtifactRoot, occupiedDomain),
                Utf8Bytes("это файл, а не каталог"));
            var occupiedRequest = new SupervisedTrainingTransactionRequest(
                repositoryRoot,
                occupiedDomain,
                DesignPattern,
                ModelId,
                ModelVersion,
                "sft-tx-0004",
                parentCheckpointStep: 1,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256,
                RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                SupervisedTargetMode.AllTargets);
            var occupiedVerdict = store.OpenOrCreate(occupiedRequest);
            Assert.False(occupiedVerdict.IsSuccess);
            Assert.Equal(
                "SFT_TX_PATH_SEGMENT_NOT_DIRECTORY",
                occupiedVerdict.ErrorCode);

            // A negative case: the parent has moved. A repeated request for
            // the same transaction identifier with another parent is refused with its
            // named code and does not choose a new leaf name.
            var shiftedParentRequest = Request(
                repositoryRoot,
                "sft-tx-0001",
                parentCheckpointStep: 7,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);
            var shiftedVerdict = store.OpenOrCreate(shiftedParentRequest);
            Assert.False(shiftedVerdict.IsSuccess);
            Assert.Equal("SFT_TX_PARENT_CONFLICT", shiftedVerdict.ErrorCode);
            // The conflict created neither a new leaf nor a new number: exactly three former branches
            // remained in the transactions directory.
            var transactionsRoot = Path.Combine(
                modelArtifactRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                "sft-transactions");
            Assert.Equal(
                new[] { "sft-tx-0001", "sft-tx-0002", "sft-tx-0003" },
                Directory.EnumerateDirectories(transactionsRoot)
                    .Select(path => Path.GetFileName(path)!)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray());

            // A negative case: the child place is occupied by someone else's leaf. Another
            // transaction reserved the same step of the child point.
            var foreignRequest = Request(
                repositoryRoot,
                "sft-tx-foreign",
                parentCheckpointStep: 10,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);
            var foreignLeaf = store.OpenOrCreate(foreignRequest);
            Assert.True(foreignLeaf.IsSuccess, foreignLeaf.ErrorMessage);
            var rivalRequest = Request(
                repositoryRoot,
                "sft-tx-rival",
                parentCheckpointStep: 10,
                parentManifestSha256,
                parentWeightsSha256,
                datasetManifestSha256);
            var rivalVerdict = store.OpenOrCreate(rivalRequest);
            Assert.False(rivalVerdict.IsSuccess);
            Assert.Equal("SFT_TX_CHILD_SLOT_TAKEN", rivalVerdict.ErrorCode);

            // One's own reserved branch is not considered someone else's occupied place:
            // the other transaction is reopened by its own identifier without a refusal.
            var foreignReopened = store.OpenOrCreate(foreignRequest);
            Assert.True(foreignReopened.IsSuccess, foreignReopened.ErrorMessage);
            Assert.Equal(11, foreignReopened.Value!.Reservation.ChildCheckpointStep);

            Console.WriteLine(
                "adapterBytes=" + adapterSnapshotBytes.Length
                + " optimizerBytes=" + optimizerStateBytes.Length
                + " randomBytes=" + randomStateBytes.Length
                + " continuationBytes=" + continuationBytes.Length
                + " optimizerStep=" + portableState.Step
                + " parentStep=" + envelope.Reservation.ParentCheckpointStep
                + " childStep=" + envelope.Reservation.ChildCheckpointStep
                + " verifiedParts=" + envelope.VerifiedPartCount
                + " leafFiles=" + before.Count
                + " adapterSha=" + envelope.AdapterSnapshot.Sha256[..16]
                + " datasetManifestSha=" + datasetManifestSha256[..16]
                + " emptyAcceptanceCode=" + emptyAcceptance.ErrorCode
                + " partialAcceptanceCode=" + partialAcceptance.ErrorCode
                + " sameLengthCode=" + sameLengthVerdict.ErrorCode
                + " longerCode=" + longerVerdict.ErrorCode
                + " occupiedSegmentCode=" + occupiedVerdict.ErrorCode
                + " shiftedParentCode=" + shiftedVerdict.ErrorCode
                + " childSlotTakenCode=" + rivalVerdict.ErrorCode);
        }
        finally
        {
            // The temporary root of this check is deleted as a whole.
            DeleteTemporaryRepositoryRoot(repositoryRoot);
        }
    }

    // Writes one part of the leaf and checks that the write succeeded.
    private static SupervisedTrainingTransactionPartBinding WritePart(
        FileSupervisedTrainingTransactionStore store,
        SupervisedTrainingTransactionLeaf leaf,
        SupervisedTrainingTransactionPart part,
        byte[] bytes)
    {
        // The part is written by the transaction owner, not by a direct file write.
        var written = store.WritePart(leaf, part, bytes);
        Assert.True(written.IsSuccess, written.ErrorMessage);
        return written.Value!;
    }

    // Writes a full set of the four parts of one leaf.
    private static void WriteFullSet(
        FileSupervisedTrainingTransactionStore store,
        SupervisedTrainingTransactionLeaf leaf,
        byte[] adapterSnapshotBytes,
        byte[] optimizerStateBytes,
        byte[] randomStateBytes,
        byte[] continuationBytes)
    {
        // The adapter snapshot.
        WritePart(
            store,
            leaf,
            SupervisedTrainingTransactionPart.AdapterSnapshot,
            adapterSnapshotBytes);
        // The optimizer state.
        WritePart(
            store,
            leaf,
            SupervisedTrainingTransactionPart.OptimizerState,
            optimizerStateBytes);
        // The random number generator state.
        WritePart(
            store,
            leaf,
            SupervisedTrainingTransactionPart.RandomState,
            randomStateBytes);
        // The continuation description.
        WritePart(
            store,
            leaf,
            SupervisedTrainingTransactionPart.ContinuationDescriptor,
            continuationBytes);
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

    // A snapshot of all the files of the transaction branch: the name, the byte count, the fingerprint and the
    // last write time. It shows whether a new write appeared.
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
            "sft-tx-store-" + Guid.NewGuid().ToString("N")));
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
