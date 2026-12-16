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

// One small fact about reading a published checkpoint of a supervised
// lesson: the ordinary discovery of the latest checkpoint must recognise the contract of
// version 3 and check it by its own rules and not declare it corrupted
// and not replace it with an old "suitable" model.
//
// What is checked, in human terms: the version 3 writer is already published, and
// two real checkpoints of this contract lie in the canonical tree of the
// model. Before this slice the ordinary loader of the latest compatible checkpoint
// read only the contracts of versions 1 and 2, so it met version 3 as a
// corrupted candidate. With such an outcome the training chain breaks on reading:
// the published lesson is never opened.
//
// The positive case: the loader calls version 3 by its own name, and
// the own version 3 reader gives the verified manifest of the latest checkpoint: its
// step, the optimizer step, the cursor of the next lesson, the names and fingerprints of the three
// state files.
//
// The discriminating negative cases: the fingerprint of the published weights and
// the fingerprint of the accepted adapter snapshot are different fields with different
// values; a corrupted latest version 3 checkpoint is refused with a named
// code and does NOT return an older intact checkpoint.
//
// The boundary of honesty: there are zero training lessons here, zero model calls, zero forward and
// backward passes. One optimizer step on two standalone
// parameters is made only in order to obtain real portable
// bytes of its state. The bytes of the full model are presented as a given
// deterministic set: this owner identifies them by a fingerprint and a byte
// count and not by parsing the weight format. The quality of training is not
// measured by this slice.
public sealed class SftSupervisedCheckpointReaderTests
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

    // The expected name of the manifest contract: it is asserted by a literal and not by the same
    // constant of the product that is being checked.
    private const string ExpectedSchemaName =
        "repository-owned-model-checkpoint-manifest-v3-sft-continuation";

    // The expected refusal code of the ordinary loader on the latest version 3 checkpoint:
    // it calls it by its own name and does not pass it off as a corrupted one.
    private const string ExpectedSupervisedLoadRequiredCode =
        "REPOSITORY_OWNED_MODEL_CHECKPOINT_SUPERVISED_LOAD_REQUIRED";

    [Fact]
    public void PublishedSupervisedCheckpoint_IsReadByItsOwnStrictReaderAndNeverSkipped()
    {
        // The repository root of this check: a real temporary directory with those
        // identifying project files that the layout requires.
        var repositoryRoot = CreateTemporaryRepositoryRoot();
        try
        {
            // The identity of the runtime environment: one and the same for both checkpoints and for the request.
            var compatibility = Compatibility();

            // A real manifest of a sealed lesson set: its fingerprint goes
            // both into the continuation descriptor and into the mandatory manifest of the set.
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

            // The first published checkpoint: step 1 from the parentless zero.
            var first = MaterializeSupervisedCheckpoint(
                repositoryRoot,
                sealedDataset.Value!,
                compatibility,
                parentStep: 0,
                optimizerStep: 1,
                cursor: 1);

            // The second published checkpoint: step 2 from the first one, this is the latest one.
            var latest = MaterializeSupervisedCheckpoint(
                repositoryRoot,
                sealedDataset.Value!,
                compatibility,
                parentStep: 1,
                optimizerStep: 2,
                cursor: 2);

            // The invariant under check: the ordinary discovery of the latest compatible
            // checkpoint calls the contract of version 3 by its own name. Before this slice it
            // returned the code of a corrupted candidate, that is, it considered the
            // published lesson corrupted.
            var ordinary = new RepositoryOwnedModelCheckpointLoader()
                .LoadLatestCompatible(
                    repositoryRoot,
                    Domain,
                    DesignPattern,
                    ModelId,
                    ModelVersion,
                    compatibility);
            Assert.False(ordinary.IsSuccess);
            Assert.Equal(ExpectedSupervisedLoadRequiredCode, ordinary.ErrorCode);

            // The own strict version 3 reader opens precisely the latest
            // published checkpoint and gives its verified manifest.
            using var supervised = Require(
                new RepositoryOwnedModelCheckpointLoader()
                    .LoadLatestSupervisedCompatible(
                        repositoryRoot,
                        Domain,
                        DesignPattern,
                        ModelId,
                        ModelVersion,
                        compatibility));

            // The name of the manifest contract is precisely version 3 of supervised-only training.
            Assert.Equal(ExpectedSchemaName, supervised.Manifest.Schema);
            // The latest store step is chosen and not the first one and not the optimizer step.
            Assert.Equal(2, supervised.Manifest.Step);
            // The optimizer step stays its own separate scale.
            Assert.Equal(2, supervised.Manifest.Continuation.OptimizerStep);
            // The cursor of the next lesson is read from the manifest of the latest checkpoint.
            Assert.Equal(2, supervised.Manifest.Continuation.Cursor);
            // The lineage names the first checkpoint as the parent of the latest one.
            Assert.Equal(1, supervised.Manifest.ParentCheckpoint.Step);
            // The names of the three state files are precisely the published names.
            Assert.Equal(
                "sft-continuation.json",
                supervised.Manifest.StateFiles.ContinuationDescriptor.FileName);
            Assert.Equal(
                "sft-optimizer.bin",
                supervised.Manifest.StateFiles.OptimizerState.FileName);
            Assert.Equal(
                "sft-rng.json",
                supervised.Manifest.StateFiles.RandomState.FileName);
            // The fingerprint of the published weights and the fingerprint of the accepted adapter
            // snapshot are different fields with different values.
            Assert.NotEqual(
                supervised.Manifest.PublishedWeightsSha256,
                supervised.Manifest.CandidateAdapterSha256);
            // The weights are opened anew and compared with the manifest by the fingerprint and the length.
            Assert.Equal(
                supervised.Manifest.PublishedWeightsSha256,
                supervised.WeightsSha256);
            Assert.Equal(
                supervised.Manifest.PublishedWeightsByteLength,
                supervised.WeightsByteLength);
            // The first checkpoint stayed the first one: its step is not confused with the latest one.
            Assert.Equal(1, first.Step);
            Assert.Equal(2, latest.Step);

            // A discriminating negative case: a corrupted latest checkpoint
            // is refused with a named code and is NOT replaced with the intact first one.
            var optimizerStatePath = Path.Combine(
                latest.CheckpointRoot,
                "sft-optimizer.bin");
            var tampered = File.ReadAllBytes(optimizerStatePath);
            tampered[0] ^= 0x01;
            File.WriteAllBytes(optimizerStatePath, tampered);
            var corrupted = new RepositoryOwnedModelCheckpointLoader()
                .LoadLatestSupervisedCompatible(
                    repositoryRoot,
                    Domain,
                    DesignPattern,
                    ModelId,
                    ModelVersion,
                    compatibility);
            Assert.False(corrupted.IsSuccess);
            Assert.Equal(
                "REPOSITORY_OWNED_MODEL_CHECKPOINT_CANDIDATE_INVALID",
                corrupted.ErrorCode);
        }
        finally
        {
            // The temporary root of this check is removed whole.
            DeleteTemporaryRepositoryRoot(repositoryRoot);
        }
    }

    // Puts one real version 3 checkpoint into the canonical leaf of the step:
    // the full model, three state files and a signed manifest. The bytes are written by the same
    // canonical writers of the product as on the publication path.
    private static RepositoryOwnedModelCheckpointAddress
        MaterializeSupervisedCheckpoint(
            string repositoryRoot,
            RepositoryOwnedSupervisedSealedDataset sealedDataset,
            RepositoryOwnedModelRuntimeCompatibility compatibility,
            int parentStep,
            int optimizerStep,
            int cursor)
    {
        // The step of this checkpoint on the scale of the store: the parent plus one.
        var step = parentStep + 1;
        // The canonical address of the leaf of this step.
        var address = RepositoryOwnedTrainingArtifactLayout
            .CreateModelCheckpointAddress(
                repositoryRoot,
                Domain,
                DesignPattern,
                ModelId,
                ModelVersion,
                step);
        Assert.True(address.IsSuccess, address.ErrorMessage);

        // The bytes of the full model of this checkpoint: a given deterministic set.
        var weightsBytes = Enumerable
            .Range(0, 256)
            .Select(index => (byte)((index * 7) + step))
            .ToArray();
        // The bytes of the adapter snapshot: another set, another fingerprint.
        var adapterBytes = Enumerable
            .Range(0, 64)
            .Select(index => (byte)((index * 3) % 251))
            .ToArray();

        // A real optimizer state: two parameters and one step, then the
        // existing portable state export. The format is not rewritten.
        var parameters = new[] { Matrix(1f + step, 2, 3), Matrix(5f, 1, 2, 3) };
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
            "{\"algorithm\":\"splitmix64/v1\",\"state\":\"" + step + "\"}");

        // The continuation descriptor is assembled by its real owner.
        var continuation = BuildContinuation(
            parentStep,
            Sha256Hex(weightsBytes),
            optimizerStep,
            optimizerStateBytes,
            optimizerBindingKeys,
            randomStateBytes,
            sealedDataset.ManifestSha256,
            cursor);
        // The canonical bytes of the continuation descriptor are written by the same owner.
        var continuationBytes = RepositoryOwnedSupervisedContinuationState
            .WriteCanonicalBytes(continuation);
        Assert.True(continuationBytes.IsSuccess, continuationBytes.ErrorMessage);

        // The bindings of the three state files for the published place.
        var stateFiles = RepositoryOwnedSupervisedStateFiles.BindStateFiles(
            RepositoryOwnedSupervisedStatePlace.PublishedCheckpointLeaf,
            continuationBytes.Value!,
            optimizerStateBytes,
            randomStateBytes);
        Assert.True(stateFiles.IsSuccess, stateFiles.ErrorMessage);

        // The lineage of the parent of this checkpoint.
        var parentIdentity = new RepositoryOwnedModelCheckpointParentIdentity(
            "training-artifacts/models/parent-" + parentStep + "/manifest.json",
            parentStep,
            Sha256Hex(Utf8Bytes("parent-weights-" + parentStep)),
            128 + parentStep);

        // The manifest without its own fingerprint: the fingerprint is computed over these bytes.
        var unsigned = new RepositoryOwnedSupervisedModelCheckpointManifest(
            ExpectedSchemaName,
            "continuous-learning-common-model-checkpoint-v1",
            "SupervisedOnly",
            Domain,
            DesignPattern,
            ModelId,
            ModelVersion,
            step,
            address.Value!.CheckpointRootRelativePath,
            address.Value!.WeightsRelativePath,
            address.Value!.ManifestRelativePath,
            Sha256Hex(weightsBytes),
            weightsBytes.Length,
            Sha256Hex(adapterBytes),
            adapterBytes.Length,
            "sft-transaction-" + step,
            "training-artifacts/models/sft-transactions/sft-transaction-" + step,
            parentIdentity,
            Sha256Hex(Utf8Bytes("parent-manifest-" + parentStep)),
            sealedDataset.Address.ManifestRelativePath,
            sealedDataset.ManifestSha256,
            stateFiles.Value!,
            continuation,
            compatibility,
            new DateTimeOffset(2026, 11, 25, 9, 0, 0, TimeSpan.Zero)
                .UtcDateTime
                .ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            Array.AsReadOnly(new[] { "fbe/FIX-MC/sft-v3-reader-2026-11-25" }),
            string.Empty);
        var unsignedBytes = RepositoryOwnedSupervisedModelCheckpointManifestSealer
            .WriteCanonicalManifestBytes(unsigned);
        Assert.True(unsignedBytes.IsSuccess, unsignedBytes.ErrorMessage);

        // The signed manifest: the same content plus its own hash.
        var signed = new RepositoryOwnedSupervisedModelCheckpointManifest(
            unsigned.Schema,
            unsigned.Context,
            unsigned.TrainingKind,
            unsigned.DomainSlug,
            unsigned.DesignPatternSlug,
            unsigned.ModelIdSlug,
            unsigned.ModelVersion,
            unsigned.Step,
            unsigned.RepositoryRelativeCheckpointDirectory,
            unsigned.RepositoryRelativeWeightsPath,
            unsigned.RepositoryRelativeManifestPath,
            unsigned.PublishedWeightsSha256,
            unsigned.PublishedWeightsByteLength,
            unsigned.CandidateAdapterSha256,
            unsigned.CandidateAdapterByteLength,
            unsigned.TransactionId,
            unsigned.RepositoryRelativeTransactionLeafPath,
            unsigned.ParentCheckpoint,
            unsigned.ParentManifestSha256,
            unsigned.SupervisedDatasetManifestRelativePath,
            unsigned.SupervisedDatasetManifestSha256,
            unsigned.StateFiles,
            unsigned.Continuation,
            unsigned.RuntimeCompatibility,
            unsigned.CreatedAtUtc,
            unsigned.ProvenanceRefs,
            Sha256Hex(unsignedBytes.Value!));
        var signedBytes = RepositoryOwnedSupervisedModelCheckpointManifestSealer
            .WriteCanonicalManifestBytes(signed);
        Assert.True(signedBytes.IsSuccess, signedBytes.ErrorMessage);

        // The canonical leaf of this step is created and filled.
        Directory.CreateDirectory(address.Value!.CheckpointRoot);
        File.WriteAllBytes(address.Value!.WeightsPath, weightsBytes);
        File.WriteAllBytes(
            Path.Combine(address.Value!.CheckpointRoot, "sft-continuation.json"),
            continuationBytes.Value!);
        File.WriteAllBytes(
            Path.Combine(address.Value!.CheckpointRoot, "sft-optimizer.bin"),
            optimizerStateBytes);
        File.WriteAllBytes(
            Path.Combine(address.Value!.CheckpointRoot, "sft-rng.json"),
            randomStateBytes);
        File.WriteAllBytes(address.Value!.ManifestPath, signedBytes.Value!);
        return address.Value!;
    }

    // The continuation descriptor of this checkpoint.
    private static RepositoryOwnedSupervisedContinuationDescriptor
        BuildContinuation(
            int parentCheckpointStep,
            string weightsSha256,
            int optimizerStep,
            byte[] optimizerStateBytes,
            IReadOnlyList<string> optimizerBindingKeys,
            byte[] randomStateBytes,
            string sealedDatasetManifestSha256,
            int cursor)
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
            cursor: cursor,
            targetMode: SupervisedTargetMode.AllTargets,
            materialFraming: RepositoryOwnedSupervisedMaterialFraming
                .PromptLineFeedResponse);
        Assert.True(created.IsSuccess, created.ErrorMessage);
        return created.Value!;
    }

    // The identity of the runtime environment of this check: one and the same for all the checkpoints.
    private static RepositoryOwnedModelRuntimeCompatibility Compatibility()
        => new(
            Sha256Hex(Utf8Bytes("runtime-config")),
            Sha256Hex(Utf8Bytes("topology")),
            Sha256Hex(Utf8Bytes("tiny-byte-tokenizer")),
            Sha256Hex(Utf8Bytes("trainer")),
            Sha256Hex(Utf8Bytes("schema")),
            "fbe-mc-sft-reader");

    // Unwraps a successful outcome or brings the check down with its message.
    private static T Require<T>(AgentInfrastructure.OperationResult<T> result)
    {
        // An unsuccessful outcome is visible by the code and the message and not by an empty reference.
        Assert.True(
            result.IsSuccess,
            result.ErrorCode + ": " + result.ErrorMessage);
        // A successful outcome must carry its value.
        Assert.NotNull(result.Value);
        return result.Value!;
    }

    // A temporary repository root with the identifying files of the project.
    private static string CreateTemporaryRepositoryRoot()
    {
        // A unique directory in the system's temporary directory.
        var root = Path.GetFullPath(Path.Combine(
            Path.GetTempPath(),
            "sft-reader-" + Guid.NewGuid().ToString("N")));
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
}
