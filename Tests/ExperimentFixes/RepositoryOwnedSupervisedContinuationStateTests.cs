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

// One small fact about the own continuation descriptor of supervised-only
// training and about the naming layer of its three parts.
//
// The positive case: the descriptor is assembled from already existing parts,
// the fingerprint of a real manifest of a sealed lesson set and the bytes of the optimizer
// state obtained by a real portable state export, and then it is
// serialized and strictly read back with the same values.
//
// The seam: the fingerprint and the byte count of the optimizer state in the descriptor match
// those given by a real portable state export, and the real atomic
// import accepts the same bytes and the same step.
//
// Two scales of steps: the step of the checkpoint store and the step of the optimizer are different
// fields with different names and different values.
//
// Two sets of names: the short names of the transaction's own branch and the prefixed names in the
// canonical branch of a published checkpoint are different.
//
// The discriminating negative cases: a corruption of the fingerprint and a corruption of the byte count
// of each of the two states, an unknown field, a fingerprint of itself, a foreign
// material framing, a foreign target mode, a foreign scheduler policy and an unfit
// path segment are refused with named codes.
//
// The boundary of honesty: there are zero training updates here and zero model calls.
// The supervised-only training path does not become end-to-end by this slice.
public sealed class RepositoryOwnedSupervisedContinuationStateTests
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

    // The identity of the training transaction as a path segment of its own branch.
    private const string TransactionId = "sft-tx-0001";

    [Fact]
    public void ContinuationDescriptorBindsRealOptimizerStateAndKeepsBothStepScalesApart()
    {
        // The repository root is looked for by the same identifying project file
        // that the existing training artifact layout requires.
        var repositoryRoot = FindRepositoryRoot();

        // A real manifest of a sealed lesson set: it is its fingerprint that goes into the
        // continuation descriptor and not an invented string of hexadecimal digits.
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
                new RepositoryOwnedSupervisedLessonRow("tiny-sft-1", Lesson("a", "bc", "fbe/mc/tiny/row1")),
                new RepositoryOwnedSupervisedLessonRow("tiny-sft-2", Lesson("a", "de", "fbe/mc/tiny/row2")),
            },
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.True(sealedDataset.IsSuccess, sealedDataset.ErrorMessage);
        var datasetManifestSha256 = sealedDataset.Value!.ManifestSha256;

        // A real optimizer state: two parameters, one step, then the
        // existing portable state export. The format is not rewritten here.
        var parameters = new[] { Matrix(1f, 2, 3), Matrix(5f, 1, 2, 3) };
        var optimizer = new AdamW();
        RunOneStep(optimizer, parameters);
        var portableState = optimizer.ExportPortableState(Bind(parameters));
        var optimizerStateBytes = portableState.ToBytes();

        // The key names of the descriptor are taken from the optimizer state itself and not
        // written next to it by hand: otherwise the descriptor would refer to other keys.
        var optimizerBindingKeys = portableState.Entries
            .Select(entry => entry.Key)
            .ToArray();
        Assert.Equal(new[] { "p0", "p1" }, optimizerBindingKeys);

        // The bytes of the random number generator state are presented to the layer as
        // they are: the format of the generator state itself belongs to its own owner.
        var randomStateBytes = Utf8Bytes(
            "{\"algorithm\":\"splitmix64/v1\",\"state\":\"17\"}");

        // The continuation description is assembled from already prepared parts.
        var created = RepositoryOwnedSupervisedContinuationState.Create(
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            parentCheckpointStep: 1,
            checkpointStep: 2,
            weightsSha256: Sha256Hex(Utf8Bytes("weights-of-the-published-parent")),
            optimizerStep: portableState.Step,
            optimizerStateBytes: optimizerStateBytes,
            optimizerSettings: new RepositoryOwnedSupervisedOptimizerSettings(
                learningRate: 0.001f,
                beta1: 0.9f,
                beta2: 0.95f,
                weightDecay: 0f,
                epsilon: 1e-8f,
                gradientClipNorm: 1f),
            orderedOptimizerBindingKeys: optimizerBindingKeys,
            randomStateBytes: randomStateBytes,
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
            sealedDatasetManifestSha256: datasetManifestSha256,
            cursor: 1,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.True(created.IsSuccess, created.ErrorMessage);
        var descriptor = created.Value!;

        // The descriptor carries its own version name, separate from the neighbouring documents.
        Assert.Equal(
            "xiigen.supervised-only-continuation.v1",
            descriptor.SchemaVersion);

        // The seam with a real portable state export: the fingerprint and the byte
        // count of the descriptor are the fingerprint and the byte count of precisely the bytes
        // that the existing export gave, and not of a fake meter.
        Assert.Equal(Sha256Hex(optimizerStateBytes), descriptor.OptimizerStateSha256);
        Assert.Equal(optimizerStateBytes.LongLength, descriptor.OptimizerStateByteLength);
        Assert.Equal(Sha256Hex(randomStateBytes), descriptor.RandomStateSha256);
        Assert.Equal(randomStateBytes.LongLength, descriptor.RandomStateByteLength);

        // The same seam from the other side: the real existing atomic import
        // accepts exactly these bytes, and the step after the import equals the step of the descriptor.
        var reopened = AdamWPortableState.Read(optimizerStateBytes);
        Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
        var resumedParameters = parameters
            .Select(parameter => new Parameter(new Tensor(
                parameter.Value.Data.ToArray(),
                new TensorShape(parameter.Value.Shape.Dimensions))))
            .ToArray();
        var restarted = new AdamW();
        var imported = restarted.ImportPortableState(
            Bind(resumedParameters),
            reopened.Value!);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        Assert.Equal(2, imported.Value);
        Assert.Equal(
            descriptor.OptimizerStep,
            restarted.ExportPortableState(Bind(resumedParameters)).Step);

        // Two scales of steps: these are different fields, with different names and values.
        // The step of the checkpoint store is the parent's step plus one.
        Assert.Equal(1, descriptor.ParentCheckpointStep);
        Assert.Equal(2, descriptor.CheckpointStep);
        Assert.Equal(descriptor.ParentCheckpointStep + 1, descriptor.CheckpointStep);
        // The step of the optimizer is its own quantity that came from its state.
        Assert.Equal(portableState.Step, descriptor.OptimizerStep);
        Assert.NotEqual(descriptor.CheckpointStep, descriptor.OptimizerStep);

        // The canonical bytes of the descriptor and their strict reading back.
        var written = RepositoryOwnedSupervisedContinuationState
            .WriteCanonicalBytes(descriptor);
        Assert.True(written.IsSuccess, written.ErrorMessage);
        var descriptorBytes = written.Value!;
        var readBack = ReadStrict(descriptorBytes, optimizerStateBytes, randomStateBytes);
        Assert.True(readBack.IsSuccess, readBack.ErrorMessage);
        Assert.Equal(descriptor.OptimizerStateSha256, readBack.Value!.OptimizerStateSha256);
        Assert.Equal(descriptor.OptimizerStep, readBack.Value!.OptimizerStep);
        Assert.Equal(descriptor.CheckpointStep, readBack.Value!.CheckpointStep);
        Assert.Equal(descriptor.ParentCheckpointStep, readBack.Value!.ParentCheckpointStep);
        Assert.Equal(descriptor.Cursor, readBack.Value!.Cursor);
        Assert.Equal(datasetManifestSha256, readBack.Value!.SealedDatasetManifestSha256);
        Assert.Equal(optimizerBindingKeys, readBack.Value!.OrderedOptimizerBindingKeys);
        Assert.Equal(
            RepositoryOwnedSupervisedSchedulerPolicy.NewSession,
            readBack.Value!.SchedulerPolicy);
        Assert.Equal(0.001f, readBack.Value!.OptimizerSettings.LearningRate);
        Assert.Equal(1f, readBack.Value!.OptimizerSettings.GradientClipNorm);
        Assert.Equal(512, readBack.Value!.Topology.HiddenDim);
        Assert.Equal(8, readBack.Value!.Lora.Rank);
        Assert.Equal(new[] { "q", "v" }, readBack.Value!.Lora.OrderedTargetModules);

        // The descriptor does not contain a fingerprint of itself: its top level has not
        // a single field that would refer to its own fingerprint.
        // The fingerprints inside the topology and the adapter are foreign ones, not its own.
        using (var document = JsonDocument.Parse(descriptorBytes))
        {
            var rootPropertyNames = document.RootElement
                .EnumerateObject()
                .Select(property => property.Name)
                .ToArray();
            Assert.DoesNotContain("sha256", rootPropertyNames);
            Assert.DoesNotContain("selfSha256", rootPropertyNames);
            Assert.DoesNotContain("continuationSha256", rootPropertyNames);
            Assert.DoesNotContain("manifestSha256", rootPropertyNames);
        }

        // The descriptor names the material framing and the target mode by the same canonical
        // names that already stand in the manifest of the sealed lesson set: this
        // turns red first if one document of the path begins to be read by the names of another.
        var datasetManifestText = Utf8Text(
            sealedDataset.Value!.ManifestUtf8Bytes.ToArray());
        Assert.Contains(
            RepositoryOwnedSupervisedContinuationState
                .PromptLineFeedResponseFramingName,
            datasetManifestText);
        Assert.Contains(
            RepositoryOwnedSupervisedContinuationState.AllTargetsModeName,
            datasetManifestText);

        // Two sets of names. Inside the transaction's own branch the names are short.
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

        // In the canonical branch of a published checkpoint the same three parts
        // are named with a supervised training prefix.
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

        // The sets of names do not overlap in any part: a short name in the shared
        // branch and a prefixed name in the own branch are equally wrong.
        foreach (var part in new[]
                 {
                     RepositoryOwnedSupervisedStatePart.ContinuationDescriptor,
                     RepositoryOwnedSupervisedStatePart.OptimizerState,
                     RepositoryOwnedSupervisedStatePart.RandomState,
                 })
        {
            var insideTransaction = FileName(
                part,
                RepositoryOwnedSupervisedStatePlace.TransactionLeaf);
            var insideCheckpoint = FileName(
                part,
                RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf);
            Assert.NotEqual(insideTransaction, insideCheckpoint);
            Assert.DoesNotContain("sft-", insideTransaction);
            Assert.StartsWith("sft-", insideCheckpoint);
        }

        // The address of the transaction's own branch: four short names under its own directory.
        var transactionLeaf = RepositoryOwnedSupervisedStateFiles
            .CreateTransactionLeafAddress(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                TransactionId);
        Assert.True(transactionLeaf.IsSuccess, transactionLeaf.ErrorMessage);
        Assert.Equal(
            "training-artifacts/models/csharp-code-documentation/learning-unit/"
            + "rp01-csharp-small/v1/sft-transactions/sft-tx-0001",
            transactionLeaf.Value!.TransactionLeafRootRelativePath);
        Assert.EndsWith(
            "/sft-tx-0001/candidate.lora",
            transactionLeaf.Value!.AdapterSnapshotRelativePath);
        Assert.EndsWith(
            "/sft-tx-0001/optimizer.bin",
            transactionLeaf.Value!.OptimizerStateRelativePath);
        Assert.EndsWith(
            "/sft-tx-0001/rng.json",
            transactionLeaf.Value!.RandomStateRelativePath);
        Assert.EndsWith(
            "/sft-tx-0001/continuation.json",
            transactionLeaf.Value!.ContinuationDescriptorRelativePath);

        // The address of the three parts in the canonical branch: it is the step number of the store and not
        // the step of the optimizer that sets the directory of the checkpoint.
        var publishedState = RepositoryOwnedSupervisedStateFiles
            .CreatePublishedStateAddress(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                descriptor.CheckpointStep);
        Assert.True(publishedState.IsSuccess, publishedState.ErrorMessage);
        Assert.Equal("000002", publishedState.Value!.Checkpoint.StepSlug);
        Assert.EndsWith(
            "/checkpoints/000002/sft-optimizer.bin",
            publishedState.Value!.OptimizerStateRelativePath);
        Assert.EndsWith(
            "/checkpoints/000002/sft-rng.json",
            publishedState.Value!.RandomStateRelativePath);
        Assert.EndsWith(
            "/checkpoints/000002/sft-continuation.json",
            publishedState.Value!.ContinuationDescriptorRelativePath);

        // The byte layer binds the fingerprint and the byte count of each of the three parts.
        var bound = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.TransactionLeaf,
            descriptorBytes,
            optimizerStateBytes,
            randomStateBytes);
        Assert.True(bound.IsSuccess, bound.ErrorMessage);
        Assert.Equal(3, bound.Value!.Bindings.Count);
        Assert.Equal(
            Sha256Hex(optimizerStateBytes),
            bound.Value!.OptimizerState.Sha256);
        Assert.Equal(
            optimizerStateBytes.LongLength,
            bound.Value!.OptimizerState.ByteLength);
        Assert.Equal("optimizer.bin", bound.Value!.OptimizerState.FileName);
        Assert.Equal(Sha256Hex(descriptorBytes), bound.Value!.ContinuationDescriptor.Sha256);
        Assert.Equal(Sha256Hex(randomStateBytes), bound.Value!.RandomState.Sha256);

        // The same three parts in the canonical branch receive prefixed names.
        var boundPublished = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
            descriptorBytes,
            optimizerStateBytes,
            randomStateBytes);
        Assert.True(boundPublished.IsSuccess, boundPublished.ErrorMessage);
        Assert.Equal(
            "sft-optimizer.bin",
            boundPublished.Value!.OptimizerState.FileName);
        Assert.Equal(
            bound.Value!.OptimizerState.Sha256,
            boundPublished.Value!.OptimizerState.Sha256);

        // The check of the presented bytes: all three parts agree.
        var verified = RepositoryOwnedSupervisedStateFiles.VerifyPresentedBytes(
            bound.Value,
            descriptorBytes,
            optimizerStateBytes,
            randomStateBytes);
        Assert.True(verified.IsSuccess, verified.ErrorMessage);
        Assert.Equal(3, verified.Value);

        // A negative case of the byte layer: one byte of the optimizer state
        // is changed, the length is the same, so it is precisely the fingerprint that refuses.
        var changedOptimizerBytes = optimizerStateBytes.ToArray();
        changedOptimizerBytes[^1] = unchecked((byte)(changedOptimizerBytes[^1] + 1));
        Assert.Equal(optimizerStateBytes.Length, changedOptimizerBytes.Length);
        var changedBytesVerdict = RepositoryOwnedSupervisedStateFiles
            .VerifyPresentedBytes(
                bound.Value,
                descriptorBytes,
                changedOptimizerBytes,
                randomStateBytes);
        Assert.False(changedBytesVerdict.IsSuccess);
        Assert.Equal("SFT_STATE_FILES_HASH_MISMATCH", changedBytesVerdict.ErrorCode);

        // A negative case of the byte layer: an extra byte changes the length of the part.
        var longerOptimizerBytes = optimizerStateBytes.Append((byte)0).ToArray();
        Assert.NotEqual(optimizerStateBytes.Length, longerOptimizerBytes.Length);
        var longerBytesVerdict = RepositoryOwnedSupervisedStateFiles
            .VerifyPresentedBytes(
                bound.Value,
                descriptorBytes,
                longerOptimizerBytes,
                randomStateBytes);
        Assert.False(longerBytesVerdict.IsSuccess);
        Assert.Equal(
            "SFT_STATE_FILES_BYTE_LENGTH_MISMATCH",
            longerBytesVerdict.ErrorCode);

        // The text of the descriptor is needed for discriminating corruptions of its separate fields.
        var descriptorText = Utf8Text(descriptorBytes);

        // A negative case: the fingerprint of the optimizer state in the descriptor
        // is replaced with another canonical fingerprint. The byte count did not change,
        // so it is precisely the fingerprint that must refuse.
        var wrongOptimizerHashText = descriptorText.Replace(
            "\"optimizerStateSha256\":\"" + descriptor.OptimizerStateSha256 + "\"",
            "\"optimizerStateSha256\":\"" + new string('a', 64) + "\"",
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongOptimizerHashText);
        var wrongOptimizerHash = ReadStrict(
            Utf8Bytes(wrongOptimizerHashText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongOptimizerHash.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_OPTIMIZER_STATE_HASH_MISMATCH",
            wrongOptimizerHash.ErrorCode);

        // A negative case: the byte count of the optimizer state in the descriptor
        // is increased by one. First it is asserted that the recorded number
        // really differs from the presented one, otherwise the case does not discriminate.
        var wrongOptimizerLengthValue = optimizerStateBytes.LongLength + 1;
        Assert.NotEqual(optimizerStateBytes.LongLength, wrongOptimizerLengthValue);
        var wrongOptimizerLengthText = descriptorText.Replace(
            "\"optimizerStateByteLength\":" + optimizerStateBytes.LongLength,
            "\"optimizerStateByteLength\":" + wrongOptimizerLengthValue,
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongOptimizerLengthText);
        var wrongOptimizerLength = ReadStrict(
            Utf8Bytes(wrongOptimizerLengthText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongOptimizerLength.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_OPTIMIZER_STATE_BYTE_LENGTH_MISMATCH",
            wrongOptimizerLength.ErrorCode);

        // A negative case: the fingerprint of the generator state is replaced.
        var wrongRandomHashText = descriptorText.Replace(
            "\"randomStateSha256\":\"" + descriptor.RandomStateSha256 + "\"",
            "\"randomStateSha256\":\"" + new string('b', 64) + "\"",
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongRandomHashText);
        var wrongRandomHash = ReadStrict(
            Utf8Bytes(wrongRandomHashText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongRandomHash.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_RANDOM_STATE_HASH_MISMATCH",
            wrongRandomHash.ErrorCode);

        // A negative case: the byte count of the generator state is increased.
        var wrongRandomLengthValue = randomStateBytes.LongLength + 1;
        Assert.NotEqual(randomStateBytes.LongLength, wrongRandomLengthValue);
        var wrongRandomLengthText = descriptorText.Replace(
            "\"randomStateByteLength\":" + randomStateBytes.LongLength,
            "\"randomStateByteLength\":" + wrongRandomLengthValue,
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongRandomLengthText);
        var wrongRandomLength = ReadStrict(
            Utf8Bytes(wrongRandomLengthText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongRandomLength.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_RANDOM_STATE_BYTE_LENGTH_MISMATCH",
            wrongRandomLength.ErrorCode);

        // A negative case: an unknown field in the descriptor.
        var unknownPropertyText = descriptorText.Replace(
            "{\"schemaVersion\"",
            "{\"unexpectedField\":1,\"schemaVersion\"",
            StringComparison.Ordinal);
        var unknownProperty = ReadStrict(
            Utf8Bytes(unknownPropertyText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(unknownProperty.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_UNKNOWN_PROPERTY",
            unknownProperty.ErrorCode);

        // A negative case: the fingerprint of the descriptor itself is put into the descriptor.
        var selfHashText = descriptorText.Replace(
            "{\"schemaVersion\"",
            "{\"sha256\":\"" + Sha256Hex(descriptorBytes) + "\",\"schemaVersion\"",
            StringComparison.Ordinal);
        var selfHash = ReadStrict(
            Utf8Bytes(selfHashText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(selfHash.IsSuccess);
        Assert.Equal("SFT_CONTINUATION_SELF_HASH_FORBIDDEN", selfHash.ErrorCode);

        // A negative case: a foreign material framing in the descriptor.
        var wrongFramingText = descriptorText.Replace(
            "\"materialFraming\":\"prompt-linefeed-response\"",
            "\"materialFraming\":\"prompt-response\"",
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongFramingText);
        var wrongFraming = ReadStrict(
            Utf8Bytes(wrongFramingText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongFraming.IsSuccess);
        Assert.Equal("SFT_CONTINUATION_FRAMING_MISMATCH", wrongFraming.ErrorCode);

        // A negative case: the expected target mode did not match the descriptor.
        var wrongTargetMode = RepositoryOwnedSupervisedContinuationState.ReadStrict(
            descriptorBytes,
            optimizerStateBytes,
            randomStateBytes,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.ResponseTargets);
        Assert.False(wrongTargetMode.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_TARGET_MODE_MISMATCH",
            wrongTargetMode.ErrorCode);

        // A negative case: the scheduler policy does not equal a new session.
        var wrongSchedulerText = descriptorText.Replace(
            "\"schedulerPolicy\":\"NewSession\"",
            "\"schedulerPolicy\":\"ResumeSession\"",
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongSchedulerText);
        var wrongScheduler = ReadStrict(
            Utf8Bytes(wrongSchedulerText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongScheduler.IsSuccess);
        Assert.Equal(
            "SFT_CONTINUATION_SCHEDULER_POLICY_INVALID",
            wrongScheduler.ErrorCode);

        // A negative case: an unfit domain in the descriptor. A dot and upper
        // case are forbidden by the same slug check as in the layout.
        var wrongDomainText = descriptorText.Replace(
            "\"domain\":\"csharp-code-documentation\"",
            "\"domain\":\"CSharp.Docs\"",
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongDomainText);
        var wrongDomain = ReadStrict(
            Utf8Bytes(wrongDomainText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongDomain.IsSuccess);
        Assert.Equal("SFT_CONTINUATION_ADDRESS_INVALID", wrongDomain.ErrorCode);

        // A negative case: an unfit path segment already while the descriptor is being assembled.
        var invalidSlug = RepositoryOwnedSupervisedContinuationState.Create(
            "CSharp.Docs",
            DesignPattern,
            ModelId,
            ModelVersion,
            parentCheckpointStep: 1,
            checkpointStep: 2,
            weightsSha256: Sha256Hex(Utf8Bytes("weights")),
            optimizerStep: portableState.Step,
            optimizerStateBytes: optimizerStateBytes,
            optimizerSettings: new RepositoryOwnedSupervisedOptimizerSettings(
                0.001f,
                0.9f,
                0.95f,
                0f,
                1e-8f,
                1f),
            orderedOptimizerBindingKeys: optimizerBindingKeys,
            randomStateBytes: randomStateBytes,
            tokenizerSha256: Sha256Hex(Utf8Bytes("tokenizer")),
            runtimeConfigSha256: Sha256Hex(Utf8Bytes("runtime")),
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
            sealedDatasetManifestSha256: datasetManifestSha256,
            cursor: 1,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.False(invalidSlug.IsSuccess);
        Assert.Equal("SFT_CONTINUATION_ADDRESS_INVALID", invalidSlug.ErrorCode);

        // A negative case of the two scales of steps: a store step that does not equal the parent's
        // step plus one is refused with its own named code.
        var wrongStepScaleText = descriptorText.Replace(
            "\"checkpointStep\":2",
            "\"checkpointStep\":7",
            StringComparison.Ordinal);
        Assert.NotEqual(descriptorText, wrongStepScaleText);
        var wrongStepScale = ReadStrict(
            Utf8Bytes(wrongStepScaleText),
            optimizerStateBytes,
            randomStateBytes);
        Assert.False(wrongStepScale.IsSuccess);
        Assert.Equal("SFT_CONTINUATION_STEP_SCALE_INVALID", wrongStepScale.ErrorCode);

        Console.WriteLine(
            "descriptorBytes=" + descriptorBytes.Length
            + " optimizerStateBytes=" + optimizerStateBytes.Length
            + " randomStateBytes=" + randomStateBytes.Length
            + " optimizerStep=" + descriptor.OptimizerStep
            + " parentCheckpointStep=" + descriptor.ParentCheckpointStep
            + " checkpointStep=" + descriptor.CheckpointStep
            + " cursor=" + descriptor.Cursor
            + " optimizerEntries=" + imported.Value
            + " datasetManifestSha=" + datasetManifestSha256[..16]
            + " optimizerStateSha=" + descriptor.OptimizerStateSha256[..16]
            + " verifiedParts=" + verified.Value
            + " changedBytesCode=" + changedBytesVerdict.ErrorCode
            + " longerBytesCode=" + longerBytesVerdict.ErrorCode
            + " wrongOptimizerHashCode=" + wrongOptimizerHash.ErrorCode
            + " wrongOptimizerLengthCode=" + wrongOptimizerLength.ErrorCode
            + " wrongRandomHashCode=" + wrongRandomHash.ErrorCode
            + " wrongRandomLengthCode=" + wrongRandomLength.ErrorCode
            + " unknownPropertyCode=" + unknownProperty.ErrorCode
            + " selfHashCode=" + selfHash.ErrorCode
            + " wrongFramingCode=" + wrongFraming.ErrorCode
            + " wrongTargetModeCode=" + wrongTargetMode.ErrorCode
            + " wrongSchedulerCode=" + wrongScheduler.ErrorCode
            + " wrongDomainCode=" + wrongDomain.ErrorCode
            + " invalidSlugCode=" + invalidSlug.ErrorCode
            + " wrongStepScaleCode=" + wrongStepScale.ErrorCode);
    }

    // A strict reading of the descriptor with the expected material framing and target mode of the slice.
    private static AgentInfrastructure.OperationResult<
        RepositoryOwnedSupervisedContinuationDescriptor> ReadStrict(
            byte[] descriptorBytes,
            byte[] optimizerStateBytes,
            byte[] randomStateBytes)
        => RepositoryOwnedSupervisedContinuationState.ReadStrict(
            descriptorBytes,
            optimizerStateBytes,
            randomStateBytes,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);

    // The file name of one part of the state in one place, with a check of success.
    private static string FileName(
        RepositoryOwnedSupervisedStatePart part,
        RepositoryOwnedSupervisedStatePlace place)
    {
        var name = RepositoryOwnedSupervisedStateFiles.GetFileName(part, place);
        Assert.True(name.IsSuccess, name.ErrorMessage);
        return name.Value!;
    }

    // One optimizer step over the given parameters, so that it gets
    // accumulated gradient estimates and a nonzero step counter.
    private static void RunOneStep(AdamW optimizer, IReadOnlyList<Parameter> parameters)
    {
        foreach (var parameter in parameters)
        {
            var gradient = new Tensor(parameter.Value.Shape);
            for (var index = 0; index < gradient.Data.Length; index++)
                gradient.Data[index] = 0.25f + (index * 0.125f);
            parameter.Value.Grad = gradient;
        }

        optimizer.Step(parameters, 0.001f);
    }

    // One parameter of the given shape, filled with one value.
    private static Parameter Matrix(float value, params int[] dimensions)
    {
        var parameter = new Parameter(new Tensor(new TensorShape(dimensions)));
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

    // The text from the bytes strictly as UTF-8 without a byte order mark.
    private static string Utf8Text(byte[] bytes)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetString(bytes);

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
