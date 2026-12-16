// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using ContinuousLearning;
using AgentInfrastructure;
using ModelServer;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// Checks only the admission of the published v3, not the full ResumeSft.
// Two portable AdamW steps for two fixture checkpoints; native Train/Forward/Backward = 0.
// The RNG fixture deliberately has an unsuitable form for the subsequent session descriptor:
// the exact parent reaches this existing barrier, a foreign/corrupted one does not.
public sealed class SupervisedContinuationV3ParentAdmissionTests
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

    [Fact]
    public async Task ExactPublishedV3ParentPassesAdmissionButWrongOrCorruptLatestCannotReachSession()
    {
        var root = CreateTemporaryRepositoryRoot();
        try
        {
            var compatibility = Compatibility();
            var datasetAddress = Require(RepositoryOwnedSupervisedDatasetManifest
                .CreateDatasetAddress(root, Domain, DesignPattern, DatasetVersion));
            var dataset = Require(RepositoryOwnedSupervisedDatasetManifest.Seal(
                datasetAddress,
                new[] {
                    new RepositoryOwnedSupervisedLessonRow("tiny-sft-1", Lesson("a", "bc", "fbe/mc/tiny/row1")),
                    new RepositoryOwnedSupervisedLessonRow("tiny-sft-2", Lesson("a", "de", "fbe/mc/tiny/row2")),
                }, RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
                SupervisedTargetMode.AllTargets));
            Directory.CreateDirectory(Path.GetDirectoryName(datasetAddress.ManifestPath)!);
            File.WriteAllBytes(datasetAddress.ManifestPath, dataset.ManifestUtf8Bytes.ToArray());
            File.WriteAllBytes(datasetAddress.LessonsPath, dataset.LessonsUtf8Bytes.ToArray());
            MaterializeSupervisedCheckpoint(root, dataset, compatibility, 0, 1, 0);
            var latest = MaterializeSupervisedCheckpoint(root, dataset, compatibility, 1, 1, 1);
            using var published = Require(new RepositoryOwnedModelCheckpointLoader()
                .LoadLatestSupervisedCompatible(root, Domain, DesignPattern, ModelId, ModelVersion, compatibility));
            Assert.Equal(2, published.Manifest.Step);
            Assert.Equal(1, published.Manifest.Continuation.OptimizerStep);
            var sessionCalls = 0;
            async Task<OperationResult<CodeDocumentationSupervisedContinuationReceipt>> Execute(
                string name, string manifestHash, string weightsHash, int step)
            {
                var catalog = Path.Combine(root, "catalog-" + name);
                Directory.CreateDirectory(catalog);
                File.WriteAllText(Path.Combine(catalog, name + ".json"), GrantDocument(
                    name, RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
                    "transaction-" + name, manifestHash, weightsHash, compatibility.TokenizerSha256,
                    compatibility, dataset.ManifestSha256, dataset.Lessons, "tiny-sft-2", 1, 2048,
                    new RepositoryOwnedSupervisedOptimizerSettings(0.001f, 0.9f, 0.95f, 0f, 1e-8f, 1f), step));
                var config = CodeDocumentationSupervisedContinuationConfiguration.Resolve(key => key switch {
                    CodeDocumentationSupervisedContinuationConfiguration.ModeEnvironmentName =>
                        CodeDocumentationSupervisedContinuationConfiguration.SupervisedContinuationModeName,
                    CodeDocumentationSupervisedContinuationConfiguration.CatalogEnvironmentName => catalog,
                    _ => null,
                });
                var coordinator = new CodeDocumentationSupervisedContinuationCoordinator(
                    config, root, new FileSupervisedTrainingTransactionStore(new SystemSupervisedTrainingTransactionClock()), null!, (_, _) => {
                        sessionCalls++;
                        throw new InvalidOperationException("Admission fixture must stop before session creation.");
                    });
                try { return await coordinator.ExecuteAsync(name); }
                finally
                {
                    // Each case frees only its own temporary transaction leaf.
                    // The published checkpoints and their bytes stay the same.
                    var leaf = Require(RepositoryOwnedSupervisedStateFiles.CreateTransactionLeafAddress(
                        root, Domain, DesignPattern, ModelId, ModelVersion, "transaction-" + name));
                    Assert.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar,
                        Path.GetFullPath(leaf.TransactionLeafRoot));
                    if (Directory.Exists(leaf.TransactionLeafRoot))
                        Directory.Delete(leaf.TransactionLeafRoot, recursive: true);
                }
            }
            var exact = await Execute("exact", published.Manifest.ManifestSha256, published.WeightsSha256, 2);
            Assert.False(exact.IsSuccess);
            Assert.Equal(CodeDocumentationSupervisedContinuationCoordinator.RandomStateUnreadableCode, exact.ErrorCode);
            foreach (var mismatch in new[] {
                ("manifest", new string('a', 64), published.WeightsSha256, 2),
                ("weights", published.Manifest.ManifestSha256, new string('b', 64), 2),
                ("step", published.Manifest.ManifestSha256, published.WeightsSha256, 3),
            })
            {
                var rejected = await Execute(mismatch.Item1, mismatch.Item2, mismatch.Item3, mismatch.Item4);
                Assert.False(rejected.IsSuccess);
                Assert.Equal(CodeDocumentationSupervisedContinuationCoordinator.ParentConflictCode, rejected.ErrorCode);
                Assert.Equal(0, sessionCalls);
            }
            var optimizerPath = Path.Combine(latest.CheckpointRoot, "sft-optimizer.bin");
            var corrupt = File.ReadAllBytes(optimizerPath);
            corrupt[0] ^= 1;
            File.WriteAllBytes(optimizerPath, corrupt);
            var damaged = await Execute("corrupt", published.Manifest.ManifestSha256, published.WeightsSha256, 2);
            Assert.False(damaged.IsSuccess);
            Assert.Equal("REPOSITORY_OWNED_MODEL_CHECKPOINT_CANDIDATE_INVALID", damaged.ErrorCode);
            Assert.Equal(0, sessionCalls);
        }
        finally { DeleteTemporaryRepositoryRoot(root); }
    }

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
        float? nextLessonLearningRateBudget = null)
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
