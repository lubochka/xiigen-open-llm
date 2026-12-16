// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using ProductHost.CapabilityServing;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

public sealed partial class ProductHostCapabilityServingTests
{
    [Fact]
    public void ProfileRouter_UsesNativeScoresDistinctProfilesAndExactPayload()
    {
        Assert.Equal(0.45, TransformerEmbeddingKnnLogicalUnit<string>.FuseNativeScore(1, 0, 0));
        Assert.Equal(0.35, TransformerEmbeddingKnnLogicalUnit<string>.FuseNativeScore(0, 1, 0));
        Assert.Equal(0.20, TransformerEmbeddingKnnLogicalUnit<string>.FuseNativeScore(0, 0, 1));
        var decision = KnnProfileRouter.Decide("wrapper:  payload\r\n\t", [new("b", "CS", .8),
            new("a", "CS", .79), new("c", "EN", .5)]).Value!;
        Assert.True(decision.CanSelect);
        Assert.Equal("EN", decision.SecondProfile);
        Assert.Equal(.3, decision.Margin, 12);
        Assert.Equal(" payload\r\n\t", decision.DomainPayload);
        Assert.Equal("literal", KnnProfileRouter.ExtractPayload("literal"));
        Assert.Equal("EN", KnnProfileRouter.Decide("x", [new("b", "CS", .8), new("a", "EN", .8)]).Value!.TopProfile);
        Assert.False(KnnProfileRouter.Decide("x", [new("b", "CS", .8), new("a", "EN", .8)]).Value!.CanSelect);
        Assert.True(KnnProfileRouter.Decide("x", [new("a", "CS", .35)]).Value!.CanSelect);
        Assert.False(KnnProfileRouter.Decide("x", [new("a", "CS", .349)]).Value!.CanSelect);
        Assert.True(KnnProfileRouter.Decide("x", [new("a", "CS", .4), new("b", "EN", .35)]).Value!.CanSelect);
        Assert.False(KnnProfileRouter.Decide("x", [new("a", "CS", .399), new("b", "EN", .35)]).Value!.CanSelect);
        Assert.False(KnnProfileRouter.Decide("x", [new("a", "CLARIFY", 1)]).Value!.CanSelect);
        Assert.False(KnnProfileRouter.Decide("x", []).Value!.CanSelect);
        Assert.False(KnnProfileRouter.Decide("x", [new("a", "CS", double.NaN)]).IsSuccess);
    }

    [Fact(Timeout = 120_000)]
    public async Task ProfileRouting_RealHostSelectsTwoSavedSpecialistsAndRefusesOtherRoutes()
    {
        var repository = ProfileRepository();
        var evidence = Environment.GetEnvironmentVariable("Q12_PROFILE_ROUTING_EVIDENCE_ROOT")
            ?? Path.Combine(repository, "qa-results/q12-profile-routing-20261207-a1");
        Directory.CreateDirectory(evidence);
        var nativeTrains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
        {
            nativeTrains++;
            File.WriteAllText(Path.Combine(evidence, "native-train-count.json"), JsonSerializer.Serialize(new { nativeTrains }));
        };
        try
        {
            // This durable preparation is reused after any later assertion/build repair; never fit again for a clearer log.
            var routerRoot = PrepareProfileRouter(repository, evidence);
            var preparationTrains = nativeTrains;
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
                throw new InvalidOperationException("Specialist preparation, restore and serving must not train.");
            var root = Path.Combine(ProductHostFixture.SandboxRoot(evidence),
                "host-" + Guid.NewGuid().ToString("N"));
            ProductHostFixture.PrepareProfileDirectory(root);
            var checkpoints = Path.Combine(root, "checkpoints");
            ProductHostFixture.PrepareProfileDirectory(checkpoints);
            using var cs = ProductHostFixture.Create(frozenStateRoot: Path.Combine(checkpoints, "CS"), frozenProfile: "CS");
            var authority = Assert.IsType<ServerOwnedLegalTrainingTeacherAdmissionAuthority>(cs.AdmissionAuthority);
            using var en = ProductHostFixture.Create(frozenStateRoot: Path.Combine(checkpoints, "EN"), frozenProfile: "EN",
                sharedAuthority: authority, unitRegistrationOrder: 1002);
            using var router = ProductHostFixture.Create(frozenStateRoot: Path.Combine(checkpoints, "ROUTER"), frozenProfile: "ROUTER",
                preparedRouterRoot: routerRoot, sharedAuthority: authority, unitRegistrationOrder: 1004);
            var snapshot = WithExactBindings(TeachingRegistryPersistence.Load(cs.SnapshotPath).Value!,
                cs.Manifest, en.Manifest, router.Manifest) with
            {
                CheckpointPaths = new[] { cs.Manifest, en.Manifest, router.Manifest }
                    .SelectMany(row => new[] { row.PolicyCheckpointPath, row.TokenizerPath }).ToArray()
            };
            var snapshotPath = Path.Combine(root, CapabilityServingHostConfiguration.SnapshotFileName);
            Assert.True(TeachingRegistryPersistence.Save(snapshot, snapshotPath).IsSuccess);
            ProductHostFixture.SecureFixtureFile(snapshotPath);
            var targets = new[] { Target(cs), Target(en) };
            var routes = new[] { new CapabilityServingProfileRouteConfiguration(router.ScenarioId, targets) };
            var baseConfiguration = CapabilityServingHostConfiguration.ResolveRequired(
                [CapabilityServingHostConfiguration.StateRootArgumentName, root], _ => null);

            // Wrong profile is rejected after verified restore and leaves no newly created session database.
            var wrong = baseConfiguration with { ProfileRoutes = [routes[0] with
                { Profiles = [targets[0] with { Profile = "EN" }] }] };
            var denied = CapabilityServingCompositionRoot.Create(wrong, cs.ReplayVerificationCapability);
            Assert.False(denied.IsSuccess);
            Assert.Equal(KnnDomainModelFactory.InvalidBinding, denied.ErrorCode);
            AssertSessionStorageAbsent(baseConfiguration.SessionDatabasePath);
            AssertProfileFactoryIdentity(cs);

            using var raw = JsonDocument.Parse(File.ReadAllText(Path.Combine(repository,
                "experiments-v2/RP01-MICRO/KDR01/results/attempt-01/raw.json")));
            var oracle = raw.RootElement.EnumerateArray().Where(row => row.GetProperty("routerState").GetString() == "S0" &&
                row.GetProperty("arm").GetString() == "C-domain-functions" &&
                new[] { "CS-E01", "EN-E01", "R41" }.Contains(row.GetProperty("Id").GetString())).ToArray();
            Assert.Equal(3, oracle.Length);
            // The standard Program parses the opt-in configuration, restores signed native bundles and maps the real endpoint.
            await using (var app = ProductHost.Program.CreateHost(ProfileHostArgs(root, routes), cs.ReplayVerificationCapability))
            {
                await app.StartAsync();
                try
                {
                    using var client = new HttpClient { BaseAddress = ResolveSingleLoopbackAddress(app) };
                    foreach (var row in oracle)
                    {
                        var id = row.GetProperty("Id").GetString()!;
                        using var response = await client.PostAsJsonAsync(CapabilityServingAspNetEndpointMapper.ExecutionPath,
                            new { userRequest = row.GetProperty("Request").GetString(), scenarioId = router.ScenarioId });
                        var body = await response.Content.ReadAsStringAsync();
                        File.WriteAllText(Path.Combine(root, id + ".json"), body);
                        if (id == "R41")
                        {
                            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
                            await AssertErrorCodeAsync(response, "CAPABILITY_SERVING_PROFILE_NOT_SELECTED");
                            continue;
                        }
                        Assert.True(response.StatusCode == HttpStatusCode.OK, body);
                        using var result = JsonDocument.Parse(body);
                        Assert.Equal(router.ScenarioId, result.RootElement.GetProperty("scenarioId").GetString());
                        Assert.StartsWith(row.GetProperty("expectedAnswer").GetString()!,
                            result.RootElement.GetProperty("finalHumanResult").GetString()!, StringComparison.Ordinal);
                        var metrics = result.RootElement.GetProperty("metrics");
                        Assert.Equal(row.GetProperty("expectedProfile").GetString(), metrics.GetProperty("knn_profile").GetString());
                        Assert.Equal(id == "CS-E01" ? cs.Manifest.UnitId : en.Manifest.UnitId,
                            metrics.GetProperty("retrieval_unit_id").GetString());
                        Assert.Equal(id == "CS-E01" ? cs.Manifest.FlowId : en.Manifest.FlowId,
                            result.RootElement.GetProperty("selectedFlowId").GetString());
                        Assert.False(result.RootElement.GetProperty("performsTraining").GetBoolean());
                    }
                    using var readiness = JsonDocument.Parse(await client.GetStringAsync(CapabilityServingAspNetEndpointMapper.ReadinessPath));
                    Assert.Equal(2, readiness.RootElement.GetProperty("assistantInvocationCount").GetInt64());
                }
                finally { await app.StopAsync(); }
            }
            // A new ordinary host restores the same state, but its narrower explicit grant cannot execute CS.
            var limited = new[] { routes[0] with { Profiles = [targets[1]] } };
            await using (var app = ProductHost.Program.CreateHost(ProfileHostArgs(root, limited), cs.ReplayVerificationCapability))
            {
                await app.StartAsync();
                try
                {
                    using var client = new HttpClient { BaseAddress = ResolveSingleLoopbackAddress(app) };
                    using var response = await client.PostAsJsonAsync(CapabilityServingAspNetEndpointMapper.ExecutionPath,
                        new { userRequest = oracle.Single(row => row.GetProperty("Id").GetString() == "CS-E01").GetProperty("Request").GetString(),
                            scenarioId = router.ScenarioId });
                    Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
                    await AssertErrorCodeAsync(response, "CAPABILITY_SERVING_PROFILE_NOT_AUTHORIZED");
                    using var readiness = JsonDocument.Parse(await client.GetStringAsync(CapabilityServingAspNetEndpointMapper.ReadinessPath));
                    Assert.Equal(0, readiness.RootElement.GetProperty("assistantInvocationCount").GetInt64());
                }
                finally { await app.StopAsync(); }
            }
            Assert.Equal(preparationTrains, nativeTrains);
            File.WriteAllText(Path.Combine(root, "effects.json"), JsonSerializer.Serialize(new
                { preparationTrains, specialistTrains = 0, servingTrains = 0, dpoUpdates = 0, loraUpdates = 0,
                    teacherCalls = 0, httpRequests = 4, specialistExecutions = 2, routerPredictions = 4 }));
        }
        finally { TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null; }
    }

    private static CapabilityServingProfileTarget Target(ProductHostFixture fixture)
        => new(fixture.Manifest.DomainTag, fixture.ScenarioId, KnnDomainModelFactory.ModelKind,
            TransformerKnnStoredStateCodec.OriginalTextFeatureSchema);

    private static string[] ProfileHostArgs(string root, CapabilityServingProfileRouteConfiguration[] routes)
        => [CapabilityServingHostConfiguration.StateRootArgumentName, root,
            CapabilityServingHostConfiguration.ProfileRoutesArgumentName,
            JsonSerializer.Serialize(routes, new JsonSerializerOptions(JsonSerializerDefaults.Web))];

    private static void AssertProfileFactoryIdentity(ProductHostFixture fixture)
    {
        var manifest = fixture.Manifest;
        var config = ProfileModelConfig();
        var model = new LlmModel(config);
        model.LoadCheckpoint(manifest.PolicyCheckpointPath);
        var tokenizer = BpeTokenizer.Load(manifest.TokenizerPath);
        var rows = manifest.KnnExamples!.Select(row => new TransformerKnnTrainingExample<string>(row.ExampleId,
            row.TrainingText, row.OutputText, row.PredicateIds.ToArray(), row.DomainTags.ToArray())).ToArray();
        var restored = TransformerEmbeddingKnnLogicalUnit<string>.RestoreStored(manifest.UnitId, manifest.UnitRole,
            manifest.DomainTag, model, tokenizer, rows, manifest.StoredKnnState!);
        Assert.True(restored.IsSuccess, restored.ErrorMessage);
        var factory = new KnnDomainModelFactory();
        var first = factory.BindVerifiedRestored("CS", KnnDomainModelFactory.ModelKind,
            TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, manifest, restored.Value!, fixture.ReplayVerificationCapability);
        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.Same(first.Value, factory.BindVerifiedRestored("CS", KnnDomainModelFactory.ModelKind,
            TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, manifest, restored.Value!, fixture.ReplayVerificationCapability).Value);
        Assert.False(factory.BindVerifiedRestored("CS", "other-model", TransformerKnnStoredStateCodec.OriginalTextFeatureSchema,
            manifest, restored.Value!, fixture.ReplayVerificationCapability).IsSuccess);
        Assert.False(factory.BindVerifiedRestored("CS", KnnDomainModelFactory.ModelKind, "unknown/schema",
            manifest, restored.Value!, fixture.ReplayVerificationCapability).IsSuccess);
        var key = KnnDomainModelFactory.ContentKey(manifest, KnnDomainModelFactory.ModelKind);
        Assert.Equal(key, KnnDomainModelFactory.ContentKey(manifest with { PolicyCheckpointPath = "different-path" }, KnnDomainModelFactory.ModelKind));
        foreach (var changed in new[] { manifest with { PolicyCheckpointSha256 = new string('1', 64) },
            manifest with { TokenizerSha256 = new string('2', 64) }, manifest with { KnnCorpusSha256 = new string('3', 64) },
            manifest with { StoredKnnState = manifest.StoredKnnState! with { Sha256 = new string('4', 64) } } })
            Assert.NotEqual(key, KnnDomainModelFactory.ContentKey(changed, KnnDomainModelFactory.ModelKind));
    }

    private static string ProfileRepository()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository source is required.");
    }

    private static ModelConfig ProfileModelConfig() => new()
        { VocabSize = 512, ContextLen = 64, HiddenDim = 16, NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 32 };

    private static string PrepareProfileRouter(string repository, string evidence)
    {
        var root = Path.Combine(ProductHostFixture.SandboxRoot(evidence), "router-state");
        Directory.CreateDirectory(root);
        var complete = Path.Combine(root, "state.json");
        if (File.Exists(complete)) return root;
        // A previous interrupted preparation cannot silently spend the one-Train budget a second time.
        using (File.Open(Path.Combine(root, "preparation.started"), FileMode.CreateNew, FileAccess.Write)) { }
        var s0 = new List<TransformerKnnTrainingExample<string>>();
        var tokenizerTexts = new List<string>();
        var profiles = new[] { "CS", "EN", "RU", "HE", "OR" };
        var wrappers = new[] { "Продолжи код C# следующим ключевым словом: ", "Продолжи английскую фразу: ",
            "Продолжи русскую фразу: ", "Продолжи фразу на иврите: ", "Определи следующий подэтап большой задачи: " };
        var laterWrappers = new[] { "Нужен следующий C#-оператор в указанном месте: ", "Выбери английское продолжение с правильной формой: ",
            "Выбери русское продолжение с правильной формой: ", "Выбери продолжение на иврите с правильной формой: ",
            "Продолжи план с учётом завершённых этапов: " };
        for (var i = 0; i < profiles.Length; i++)
        {
            var rows = File.ReadAllLines(Path.Combine(repository, "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1",
                profiles[i], "S0/examples.jsonl")).Select(line => JsonSerializer.Deserialize<ProfileDonorRow>(line)!).ToArray();
            foreach (var row in rows)
            {
                if (row.ExampleId is "S01" or "S02")
                {
                    var text = wrappers[i] + row.Text;
                    s0.Add(new("S0-" + profiles[i] + "-" + row.ExampleId, text, profiles[i], ["ROUTE"], ["ROUTER"]));
                    tokenizerTexts.Add(text);
                }
            }
        }
        s0.Add(new("S0-CLARIFY-1", "Продолжи это.", "CLARIFY", ["ROUTE"], ["ROUTER"]));
        s0.Add(new("S0-CLARIFY-2", "Сначала переведи, затем реализуй и запусти проект.", "CLARIFY", ["ROUTE"], ["ROUTER"]));
        tokenizerTexts.AddRange(s0.TakeLast(2).Select(row => row.Text));
        // The original tokenizer fitted all 24 existing texts; only the unchanged 12 S0 rows train routing memory.
        for (var i = 0; i < profiles.Length; i++)
            tokenizerTexts.AddRange(File.ReadAllLines(Path.Combine(repository,
                "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1", profiles[i], "S0/examples.jsonl"))
                .Select(line => JsonSerializer.Deserialize<ProfileDonorRow>(line)!)
                .Where(row => row.ExampleId is "S03" or "S04").Select(row => laterWrappers[i] + row.Text));
        tokenizerTexts.Add("Нужна модель для задачи, содержание не указано.");
        tokenizerTexts.Add("Исправь текст и программу одновременно, порядок не задан.");
        Assert.Equal(12, s0.Count);
        Assert.Equal(24, tokenizerTexts.Count);
        File.WriteAllText(Path.Combine(root, "examples.json"), JsonSerializer.Serialize(s0));
        File.WriteAllText(Path.Combine(root, "tokenizer-inputs.json"), JsonSerializer.Serialize(tokenizerTexts));
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Join(' ', tokenizerTexts), 320);
        tokenizer.Save(Path.Combine(root, "tokenizer.json"));
        var model = new LlmModel(ProfileModelConfig());
        model.SaveCheckpoint(Path.Combine(root, "model.bin"));
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.TrainWithFeatureSchema("q12-profile-router", "generated-capability", "ROUTER",
            model, tokenizer, s0, KnnAnswerSnapshot.ResolveDefault<string>().Value!, null,
            TransformerKnnStoredStateCodec.OriginalTextFeatureSchema);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        var state = trained.Value!.CaptureStoredState();
        Assert.True(state.IsSuccess, state.ErrorMessage);
        File.WriteAllText(complete, JsonSerializer.Serialize(state.Value));
        File.WriteAllText(Path.Combine(root, "preparation.json"), JsonSerializer.Serialize(new
            { retrievalTrain = 1, rowPresentations = 12, bpeFits = 1, bpeTexts = 24,
                patternClassifierFits = 0, dpoUpdates = 0, loraUpdates = 0, teacherCalls = 0 }));
        return root;
    }

    private sealed record ProfileDonorRow(string ExampleId, string Text, string Output);

    private sealed partial class ProductHostFixture
    {
        // The name of the environment variable for the root of the run's WORKING SANDBOXES: the host directories with random
        // names, the session databases, the checkpoints and the router state.
        //
        // Why it is needed. The evidence directory can lie in the tracked tree: that is where the evidence
        // must lie: the logs, the result files, the receipt, the binding. But a working sandbox must not
        // lie there: its name is random, so every run would add dozens of
        // new files to the repository without limit, including binary ones. The variable separates the sandbox from the evidence.
        // Without the variable the behaviour is the former one: the sandbox next to the caller's evidence.
        internal const string SandboxRootVariableName = "XIIGEN_TEST_SANDBOX_ROOT";

        // The root of the sandboxes: the one set by the variable, otherwise the caller's former directory.
        internal static string SandboxRoot(string fallback)
        {
            var configured = Environment.GetEnvironmentVariable(SandboxRootVariableName);
            if (string.IsNullOrWhiteSpace(configured))
                return fallback;
            PrepareProfileDirectory(configured);
            return configured;
        }

        internal static void PrepareProfileDirectory(string path)
        {
            Directory.CreateDirectory(path);
            SecureFixtureDirectory(path);
        }

        private static FrozenDonor LoadProfileDonor(string profile, string? preparedRouterRoot)
        {
            if (profile == "ROUTER")
            {
                Assert.NotNull(preparedRouterRoot);
                return new(ProfileModelConfig(), BpeTokenizer.Load(Path.Combine(preparedRouterRoot, "tokenizer.json")),
                    Path.Combine(preparedRouterRoot, "model.bin"),
                    JsonSerializer.Deserialize<TransformerKnnTrainingExample<string>[]>(File.ReadAllText(Path.Combine(preparedRouterRoot, "examples.json")))!,
                    JsonSerializer.Deserialize<TransformerKnnStoredState>(File.ReadAllText(Path.Combine(preparedRouterRoot, "state.json")))!);
            }
            Assert.Contains(profile, new[] { "CS", "EN" });
            var root = Path.Combine(ProfileRepository(), "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1", profile, "S1");
            var tokenizer = BpeTokenizer.Load(Path.Combine(root, "tokenizer.json"));
            var rows = File.ReadAllLines(Path.Combine(root, "examples.jsonl")).Select(line => JsonSerializer.Deserialize<ProfileDonorRow>(line)!)
                .Select(row => new TransformerKnnTrainingExample<string>(row.ExampleId, row.Text, row.Output, ["SAVED_MEMORY"], [profile])).ToArray();
            var catalogue = KnnCandidatePrincipleCatalog.CreateEmpty(profile).Value!.CaptureConfiguration().Value!;
            var json = HnswIndex.Load(Path.Combine(root, "index.json")).ExportJson();
            var state = new TransformerKnnStoredState(1, TransformerKnnStoredStateCodec.OriginalTextFeatureSchema,
                "known-immutable", 64, 16, tokenizer.VocabSize, catalogue, json, TransformerKnnStoredStateCodec.IndexDigest(json), "");
            state = state with { Sha256 = TransformerKnnStoredStateCodec.Digest(state) };
            var policyPath = Path.Combine(root, "model.bin");
            if (profile == "EN")
            {
                // The checked-in EN copy is truncated. Use the complete original KDP01 LFS object,
                // retained with its original-commit pointer provenance; never reconstruct missing bytes.
                policyPath = Path.Combine(ProfileRepository(), "qa-results/q12-profile-routing-20261207-a1/original-en/model.bin");
                Assert.Equal("78482cbc3f3c062d5de0fd067378fa6a90549efc32de6df747342778a335b933",
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(policyPath))).ToLowerInvariant());
            }
            return new(ProfileModelConfig(), tokenizer, policyPath, rows, state);
        }
    }
}
