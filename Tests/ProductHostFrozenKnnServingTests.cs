// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ProductHost.CapabilityServing;
using Tokenizer;
using TransformerModel.Config;
using VectorSearch;

public sealed partial class ProductHostCapabilityServingTests
{
    // Expected answers stay in the assertion; HTTP carries only request text and the authorized scenario.
    private static readonly string[] FrozenHostQueries =
    [
        "Задание: Продолжи глаголом писать, без дополнений, с точкой. Префикс: Каждый день Олег",
        "Задание: Продолжи глаголом писать, без дополнений, с точкой. Префикс: Вчера Олег"
    ];

    [Fact(Timeout = 120_000)]
    public async Task FrozenConfiguredKnn_RealAuthorizedHostServesAndReopensWithoutTrain()
    {
        var trains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
        {
            trains++;
            throw new InvalidOperationException("Frozen preparation, restore and serving must not call Train.");
        };
        try
        {
            using var fixture = ProductHostFixture.Create(frozenStateRoot: NewFrozenHostRoot("configured"));
            Assert.Equal(GeneratedCapabilityCheckpointManifest.ConfiguredSchemaVersion, fixture.Manifest.SchemaVersion);
            var immutablePaths = new[] { fixture.SnapshotPath, fixture.Manifest.PolicyCheckpointPath, fixture.Manifest.TokenizerPath };
            var immutableBytes = immutablePaths.Select(File.ReadAllBytes).ToArray();

            // Dispose the first host before opening the very same signed saved bundle again.
            for (var instance = 0; instance < 2; instance++)
            {
                var answers = await ReadFrozenHostAnswers(fixture, "host-" + instance);
                Assert.Equal(new[] { "S01", "S02" }, answers.Select(row => row.ExampleId));
                Assert.StartsWith("пишет.", answers[0].HumanResult, StringComparison.Ordinal);
                Assert.StartsWith("писал.", answers[1].HumanResult, StringComparison.Ordinal);
            }
            for (var i = 0; i < immutablePaths.Length; i++)
                Assert.Equal(immutableBytes[i], File.ReadAllBytes(immutablePaths[i]));

            // Same donor graph, encoder and rows with an empty catalogue: E02 loses its distinction.
            using var empty = ProductHostFixture.Create(frozenStateRoot: NewFrozenHostRoot("empty"), emptyCatalogue: true);
            Assert.Equal(fixture.Manifest.StoredKnnState!.IndexSha256, empty.Manifest.StoredKnnState!.IndexSha256);
            Assert.Equal(fixture.Manifest.PolicyCheckpointSha256, empty.Manifest.PolicyCheckpointSha256);
            Assert.Equal(fixture.Manifest.KnnCorpusSha256, empty.Manifest.KnnCorpusSha256);
            var without = await ReadFrozenHostAnswers(empty, "host-empty");
            Assert.Equal("S01", without[0].ExampleId);
            Assert.NotEqual("S02", without[1].ExampleId);
            Assert.Equal(0, trains);
            File.WriteAllText(Path.Combine(fixture.StateRoot, "training-count.json"), JsonSerializer.Serialize(new { trains }));
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
        }
    }

    [Fact]
    public void FrozenConfiguredKnn_RejectsMalformedNearNeighborsBeforeArtifactsOrStorage()
    {
        var trains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
        {
            trains++;
            throw new InvalidOperationException("Frozen validation must not call Train.");
        };
        try
        {
            using var fixture = ProductHostFixture.Create(frozenStateRoot: NewFrozenHostRoot("guards"));
            var loaded = TeachingRegistryPersistence.Load(fixture.SnapshotPath);
            Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
            var baseline = loaded.Value!;
            AssertFrozenInputStateContract(fixture);
            var validate = typeof(CapabilityServingCompositionRoot).GetMethod("ValidateSnapshot", BindingFlags.Static | BindingFlags.NonPublic)!;
            var mutations = new (string Name, GeneratedCapabilityCheckpointManifest Manifest)[]
            {
                ("schema-two", fixture.Manifest with { SchemaVersion = 2 }),
                ("undefined-schema", fixture.Manifest with { SchemaVersion = null }),
                ("future-schema", fixture.Manifest with { SchemaVersion = 4 }),
                ("missing-state", fixture.Manifest with { StoredKnnState = null }),
                ("missing-targets", fixture.Manifest with { LoraTargetModules = null! }),
                ("nonempty-targets", fixture.Manifest with { LoraTargetModules = ["q_proj"] }),
                ("rank-only", fixture.Manifest with { LoraRank = 1 }),
                ("alpha-only", fixture.Manifest with { LoraAlpha = 1 }),
                ("dropout-only", fixture.Manifest with { LoraDropout = 0.5f }),
                ("negative-rank", fixture.Manifest with { LoraRank = -1 }),
                ("negative-alpha", fixture.Manifest with { LoraAlpha = -1 }),
                ("negative-dropout", fixture.Manifest with { LoraDropout = -0.1f }),
                ("nan-alpha", fixture.Manifest with { LoraAlpha = float.NaN }),
                ("infinite-dropout", fixture.Manifest with { LoraDropout = float.PositiveInfinity }),
                ("invalid-heads", fixture.Manifest with { NumHeads = 3 }),
                ("base-budget", fixture.Manifest with { VocabSize = 1_000_000, HiddenDim = 64, FfnHiddenDim = 64 })
            };
            // Invoke the complete host guard directly so NaN/Infinity reach it without JSON serialization rejecting them first.
            foreach (var mutation in mutations)
            {
                var result = (OperationResult<IReadOnlyDictionary<string, CapabilityServingAuthorizedBinding>>)validate.Invoke(
                    null, [fixture.Configuration, WithExactBindings(baseline, mutation.Manifest)])!;
                Assert.False(result.IsSuccess, mutation.Name);
                Assert.Equal("CAPABILITY_SERVING_SNAPSHOT_INVALID", result.ErrorCode);
                AssertSessionStorageAbsent(fixture.SessionDatabasePath);
            }
            var large = fixture.Manifest with { VocabSize = 1_000, HiddenDim = 1_024, NumLayers = 4, NumHeads = 8, NumKvHeads = 8, FfnHiddenDim = 4_096 };
            var aggregate = (OperationResult<IReadOnlyDictionary<string, CapabilityServingAuthorizedBinding>>)validate.Invoke(
                null, [fixture.Configuration, WithExactBindings(baseline, large, CloneBinding(large, "aggregate"))])!;
            Assert.False(aggregate.IsSuccess);
            Assert.Equal("CAPABILITY_SERVING_SNAPSHOT_INVALID", aggregate.ErrorCode);

            // A structurally valid frozen bundle still needs the real authority's verification capability.
            var unsigned = CapabilityServingCompositionRoot.Create(fixture.Configuration);
            Assert.False(unsigned.IsSuccess);
            Assert.Equal("CAPABILITY_SERVING_REGISTRY_RESTORE_FAILED", unsigned.ErrorCode);
            AssertSessionStorageAbsent(fixture.SessionDatabasePath);
            Assert.Equal(0, trains);
            File.WriteAllText(Path.Combine(fixture.StateRoot, "guard-counts.json"), JsonSerializer.Serialize(new { malformedIdentities = mutations.Length, aggregateBudget = 1, missingAuthority = 1, trains }));
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
        }
    }

    private static async Task<FrozenHostAnswer[]> ReadFrozenHostAnswers(ProductHostFixture fixture, string label)
    {
        await using var app = ProductHost.Program.CreateHost(
            [CapabilityServingHostConfiguration.StateRootArgumentName, fixture.StateRoot], fixture.ReplayVerificationCapability);
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = ResolveSingleLoopbackAddress(app) };
            using var unauthorized = await client.PostAsJsonAsync(CapabilityServingAspNetEndpointMapper.ExecutionPath,
                new { userRequest = FrozenHostQueries[0], scenarioId = "unauthorized-frozen-scenario" });
            Assert.Equal(HttpStatusCode.NotFound, unauthorized.StatusCode);
            await AssertErrorCodeAsync(unauthorized, "CAPABILITY_SERVING_SCENARIO_NOT_AUTHORIZED");
            var answers = new List<FrozenHostAnswer>();
            for (var i = 0; i < FrozenHostQueries.Length; i++)
            {
                using var response = await client.PostAsJsonAsync(CapabilityServingAspNetEndpointMapper.ExecutionPath,
                    new { userRequest = FrozenHostQueries[i], scenarioId = fixture.ScenarioId });
                var raw = await response.Content.ReadAsStringAsync();
                File.WriteAllText(Path.Combine(fixture.StateRoot, $"{label}-query-{i}.json"), raw);
                Assert.True(response.StatusCode == HttpStatusCode.OK, raw);
                using var json = JsonDocument.Parse(raw);
                var root = json.RootElement;
                Assert.Equal(fixture.Manifest.FlowId, root.GetProperty("selectedFlowId").GetString());
                Assert.Equal("True", root.GetProperty("metrics").GetProperty("retrieval_unit_selected").GetString());
                Assert.False(root.GetProperty("performsTraining").GetBoolean());
                Assert.False(root.GetProperty("productReady").GetBoolean());
                var example = Assert.Single(root.GetProperty("evidenceIds").EnumerateArray()
                    .Select(value => value.GetString()!).Where(value => value is "S01" or "S02" or "S03" or "S04"));
                answers.Add(new FrozenHostAnswer(root.GetProperty("finalHumanResult").GetString()!, example));
            }
            return answers.ToArray();
        }
        finally { await app.StopAsync(); }
    }

    private static string NewFrozenHostRoot(string label)
        => Path.Combine(Environment.GetEnvironmentVariable("Q12_FROZEN_HOST_EVIDENCE_ROOT") ?? Path.GetTempPath(),
            "frozen-" + label + "-" + Guid.NewGuid().ToString("N"));

    private sealed record FrozenHostAnswer(string HumanResult, string ExampleId);

    // Structural probes use the original graph and encoder without retrieval training or readouts.
    private static void AssertFrozenInputStateContract(ProductHostFixture fixture)
    {
        var manifest = fixture.Manifest;
        var state = manifest.StoredKnnState!;
        var config = new ModelConfig { VocabSize = manifest.VocabSize, ContextLen = manifest.ContextLen,
            HiddenDim = manifest.HiddenDim, NumLayers = manifest.NumLayers, NumHeads = manifest.NumHeads,
            NumKvHeads = manifest.NumKvHeads, FfnHiddenDim = manifest.FfnHiddenDim };
        var model = new TransformerModel.LlmModel(config);
        model.LoadCheckpoint(manifest.PolicyCheckpointPath);
        var tokenizer = BpeTokenizer.Load(manifest.TokenizerPath);
        var rows = manifest.KnnExamples!.Select(row => new TransformerKnnTrainingExample<string>(
            row.ExampleId, row.TrainingText, row.OutputText, row.PredicateIds.ToArray(), row.DomainTags.ToArray())).ToArray();
        foreach (var mode in new[] { TransformerKnnStoredStateCodec.FeatureSchema, TransformerKnnStoredStateCodec.OriginalTextFeatureSchema })
        {
            var input = state with { FeatureSchema = mode };
            input = input with { Sha256 = TransformerKnnStoredStateCodec.Digest(input) };
            var restored = TransformerEmbeddingKnnLogicalUnit<string>.RestoreStored(
                manifest.UnitId, manifest.UnitRole, manifest.DomainTag, model, tokenizer, rows, input);
            Assert.True(restored.IsSuccess, restored.ErrorMessage);
            var empty = restored.Value!.WithCandidatePrinciples(KnnCandidatePrincipleCatalog.CreateEmpty("RU").Value!);
            Assert.True(empty.IsSuccess, empty.ErrorMessage);
            Assert.Equal(mode, empty.Value!.CaptureStoredState().Value!.FeatureSchema);
            var bound = TransformerKnnStoredStateCodec.BindForPublication(manifest with { SchemaVersion = 2, StoredKnnState = null }, empty.Value);
            Assert.True(bound.IsSuccess, bound.ErrorMessage);
            Assert.Equal(mode == TransformerKnnStoredStateCodec.FeatureSchema ? 2 : 3, bound.Value!.SchemaVersion);
            Assert.Equal(mode == TransformerKnnStoredStateCodec.FeatureSchema, bound.Value.StoredKnnState is null);
        }
        foreach (var mode in new string?[] { null, "", "unknown/v1" })
        {
            var invalid = state with { FeatureSchema = mode! };
            invalid = invalid with { Sha256 = TransformerKnnStoredStateCodec.Digest(invalid) };
            var refused = TransformerEmbeddingKnnLogicalUnit<string>.RestoreStored(
                manifest.UnitId, manifest.UnitRole, manifest.DomainTag, model, tokenizer, rows, invalid);
            Assert.Equal(TransformerKnnStoredStateCodec.InvalidState, refused.ErrorCode);
        }
        var changed = state with { FeatureSchema = TransformerKnnStoredStateCodec.FeatureSchema };
        Assert.Equal(TransformerKnnStoredStateCodec.InvalidState, TransformerKnnStoredStateCodec.Load(
            changed, "RU", 16, 64, rows.Select(row => row.ExampleId).ToArray()).ErrorCode);
        changed = changed with { Sha256 = TransformerKnnStoredStateCodec.Digest(changed) };
        var alteredManifest = manifest with { StoredKnnState = changed };
        var digest = GeneratedCapabilityExecutableManifestProjector.ProjectSha256(alteredManifest,
            manifest.TokenizerSha256, manifest.PolicyCheckpointSha256);
        Assert.True(digest.IsSuccess, digest.ErrorMessage);
        var verified = fixture.ReplayVerificationCapability.VerifyExecutableManifest(
            digest.Value!, manifest.ReplayAttestation!, manifest.ExecutableManifestAttestation!);
        Assert.False(verified.IsSuccess && verified.Value);

        // Ordinary producer admission is exercised by DefaultLogicalCapabilityTrainerTests:
        // a verified raw parent may continue, while incompatible configuration and missing
        // verification are refused before a lease. Frozen serving itself performs no training.
    }

    private sealed partial class ProductHostFixture
    {
        private static FrozenDonor LoadFrozenDonor(bool emptyCatalogue)
        {
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (repository is not null && !File.Exists(Path.Combine(repository.FullName, "AGENTS.md")))
                repository = repository.Parent;
            Assert.NotNull(repository);
            var donor = Path.Combine(repository.FullName, "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1/RU/S0");
            var config = new ModelConfig { VocabSize = 512, ContextLen = 64, HiddenDim = 16, NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 32 };
            var tokenizer = BpeTokenizer.Load(Path.Combine(donor, "tokenizer.json"));
            var examples = File.ReadAllLines(Path.Combine(donor, "examples.jsonl"))
                .Select(line => JsonSerializer.Deserialize<FrozenDonorRow>(line)!)
                .Select(row => new TransformerKnnTrainingExample<string>(row.ExampleId, row.Text, row.Output, ["RU_SAVED_MEMORY"], ["RU"]))
                .ToArray();
            Assert.Equal(new[] { "S01", "S02", "S03", "S04" }, examples.Select(row => row.ExampleId));
            var catalogue = emptyCatalogue ? KnnCandidatePrincipleCatalog.CreateEmpty("RU")
                : KnnCandidatePrincipleCatalog.Create("RU", [KnnDomainCandidatePrincipleProfiles.RussianTimeFrame()]);
            Assert.True(catalogue.IsSuccess, catalogue.ErrorMessage);
            var configuration = catalogue.Value!.CaptureConfiguration();
            Assert.True(configuration.IsSuccess, configuration.ErrorMessage);
            var nativeJson = HnswIndex.Load(Path.Combine(donor, "index.json")).ExportJson();
            // This known donor's index was built from these literal saved Text values.
            var state = new TransformerKnnStoredState(1, TransformerKnnStoredStateCodec.OriginalTextFeatureSchema,
                "known-immutable", 64, 16, tokenizer.VocabSize, configuration.Value!, nativeJson,
                TransformerKnnStoredStateCodec.IndexDigest(nativeJson), string.Empty);
            state = state with { Sha256 = TransformerKnnStoredStateCodec.Digest(state) };
            return new FrozenDonor(config, tokenizer, Path.Combine(donor, "model.bin"), examples, state);
        }

        private sealed record FrozenDonorRow(string ExampleId, string Text, string Output);
        private sealed record FrozenDonor(ModelConfig Config, BpeTokenizer Tokenizer, string PolicyPath,
            TransformerKnnTrainingExample<string>[] Examples, TransformerKnnStoredState State);
    }
}
