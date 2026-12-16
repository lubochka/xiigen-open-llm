// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Diagnostics;
using System.Text.Json;
using AgentInfrastructure.Logical;
using LoRA;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

public sealed partial class TeachingRegistryPersistenceTests
{
    // One donor state, no training: the child reads only the new saved bundle and request texts.
    [Fact]
    public async Task ConfiguredCatalogue_RuDonor_RestoresNativeAnswersInFreshProcess()
    {
        var childInput = Environment.GetEnvironmentVariable("Q12_CATALOGUE_CHILD_INPUT");
        if (!string.IsNullOrEmpty(childInput))
        {
            await ReadConfiguredCatalogueChild(childInput);
            return;
        }

        var repository = new DirectoryInfo(AppContext.BaseDirectory);
        while (repository is not null && !File.Exists(Path.Combine(repository.FullName, "AGENTS.md")))
            repository = repository.Parent;
        Assert.NotNull(repository);
        var donor = Path.Combine(repository.FullName,
            "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1/RU/S0");
        // The sandbox of this run goes OUTSIDE the tracked tree. The former root lay inside the already
        // PUBLISHED evidence directory, so every run of this class left there one more
        // directory native-<random name>, and the published evidence grew by itself.
        // The root is named by an environment variable, as in the neighbouring tests of the output ledger; its absence
        // gives the temporary directory of the machine and NOT the folder of the repository. The donor bytes above are still
        // read from the repository: only the place of WRITING moves here.
        var root = Path.Combine(
            Environment.GetEnvironmentVariable("XIIGEN_CATALOGUE_RESTORE_EVIDENCE_ROOT") ?? Path.GetTempPath(),
            "llm-catalogue-restore",
            // Its own unique name for each run is kept: two runs do not share one sandbox.
            "native-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var trains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () => trains++;
        try
        {
            // The donor encoder/tokenizer and all four literal saved rows are reused; no fixture reconstruction.
            var config = new ModelConfig { VocabSize = 512, ContextLen = 64, HiddenDim = 16,
                NumLayers = 1, NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 32 };
            var modelPath = Path.Combine(root, "model.bin");
            var tokenizerPath = Path.Combine(root, "tokenizer.json");
            File.Copy(Path.Combine(donor, "model.bin"), modelPath);
            File.Copy(Path.Combine(donor, "tokenizer.json"), tokenizerPath);
            var model = new LlmModel(config);
            model.LoadCheckpoint(modelPath);
            var tokenizer = BpeTokenizer.Load(tokenizerPath);
            var examples = File.ReadAllLines(Path.Combine(donor, "examples.jsonl"))
                .Select(line => JsonSerializer.Deserialize<CatalogueDonorRow>(line)!)
                .Select(row => new TransformerKnnTrainingExample<string>(row.ExampleId, row.Text, row.Output, ["RU_SAVED_MEMORY"], ["RU"]))
                .ToArray();
            Assert.Equal(new[] { "S01", "S02", "S03", "S04" }, examples.Select(row => row.ExampleId));
            var catalog = KnnCandidatePrincipleCatalog.Create("RU", [KnnDomainCandidatePrincipleProfiles.RussianTimeFrame()]);
            Assert.True(catalog.IsSuccess, catalog.ErrorMessage);
            var catalogueConfiguration = catalog.Value!.CaptureConfiguration().Value!;
            var nativeJson = HnswIndex.Load(Path.Combine(donor, "index.json")).ExportJson();
            var state = new TransformerKnnStoredState(1, TransformerKnnStoredStateCodec.FeatureSchema,
                "known-immutable", 64, 16, tokenizer.VocabSize, catalogueConfiguration, nativeJson,
                TransformerKnnStoredStateCodec.IndexDigest(nativeJson), string.Empty);
            state = state with { Sha256 = TransformerKnnStoredStateCodec.Digest(state) };
            var restoredDonor = TransformerEmbeddingKnnLogicalUnit<string>.RestoreStored(
                "ru-catalogue", DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole, "RU", model, tokenizer, examples, state);
            Assert.True(restoredDonor.IsSuccess, restoredDonor.ErrorMessage);
            var unit = restoredDonor.Value!;
            var queries = new[] {
                "Задание: Продолжи глаголом писать, без дополнений, с точкой. Префикс: Каждый день Олег",
                "Задание: Продолжи глаголом писать, без дополнений, с точкой. Префикс: Вчера Олег" };
            var before = await ReadCatalogueAnswers(unit, queries);
            Assert.Equal(new[] { "пишет.", "писал." }, before.Select(row => row.Output));
            Assert.Equal(new[] { "S01", "S02" }, before.Select(row => row.ExampleId));
            var empty = unit.WithCandidatePrinciples(KnnCandidatePrincipleCatalog.CreateEmpty("RU").Value!).Value!;
            var without = await ReadCatalogueAnswers(empty, queries);
            Assert.Equal("пишет.", without[0].Output);
            Assert.NotEqual(before[1].ExampleId, without[1].ExampleId);
            await File.WriteAllTextAsync(Path.Combine(root, "before.json"), JsonSerializer.Serialize(new { before, without, trains }));

            var zeroLora = new LoraConfig { Rank = 0, Alpha = 0, Dropout = 0, TargetModules = [] };
            var artifacts = new LoadableTrustStateArtifacts(root, modelPath, tokenizerPath, config, zeroLora);
            var first = examples[0];
            var manifest = new GeneratedCapabilityCheckpointManifest(
                "ru-catalogue", DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole, "RU", "1.0.0",
                nameof(LogicalUnitTrustState.Probationary), DefaultLogicalCapabilityTrainer.GeneratedCapabilityFlowIdPrefix + "ru-catalogue", "ru-catalogue-scenario",
                "4", "4.1", "backend-services", first.Text, first.Output, first.ExampleId, ["RU_SAVED_MEMORY"], ["RU"],
                modelPath, tokenizerPath, 512, 64, 16, 1, 4, 2, 32, 0, 0, 0, [], DateTimeOffset.UnixEpoch,
                RopeTheta: config.RopeTheta, RmsNormEps: config.RmsNormEps,
                TokenizerSha256: tokenizer.ComputeStateSha256(), PolicyCheckpointSha256: ComputeFileSha256(modelPath),
                UnitRegistrationOrder: 1, FlowRegistrationOrder: 1);
            manifest = WithReplayAttestation(manifest);
            var corpusResult = GeneratedCapabilityKnnCorpusProjector.Project(examples.Select(row => new GeneratedCapabilityKnnExample(
                row.ExampleId, row.Text, row.Output, row.PredicateIds, row.DomainTags)).ToArray());
            Assert.True(corpusResult.IsSuccess, corpusResult.ErrorMessage);
            var corpus = corpusResult.Value!;
            manifest = manifest with { KnnExamples = corpus.Examples, KnnCorpusSha256 = corpus.Sha256,
                RuntimeProvenanceSha256 = RuntimeProvenance.ComputeSha256(config, zeroLora,
                    manifest.TokenizerSha256!, manifest.PolicyCheckpointSha256!, allowExplicitUnadapted: true).Value! };
            // The same producer used by trainer and correction publication binds state BEFORE the test authority seals it.
            var bound = TransformerKnnStoredStateCodec.BindForPublication(manifest, unit);
            Assert.True(bound.IsSuccess, bound.ErrorMessage);
            manifest = WithExecutableManifestAttestation(bound.Value!);
            Assert.Equal(3, manifest.SchemaVersion);
            var savedManifest = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(manifest,
                Path.Combine(root, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
            Assert.True(savedManifest.IsSuccess, savedManifest.ErrorMessage);
            var captured = CaptureSingleCapability(artifacts, manifest, unit, "ru-catalogue-bundle");
            Assert.True(captured.IsSuccess, captured.ErrorMessage);
            var snapshotPath = Path.Combine(root, "snapshot.json");
            Assert.True(TeachingRegistryPersistence.Save(captured.Value!, snapshotPath).IsSuccess);
            await File.WriteAllTextAsync(Path.Combine(root, "queries.json"), JsonSerializer.Serialize(queries));
            await File.WriteAllTextAsync(Path.Combine(root, "before.json"), JsonSerializer.Serialize(new { before, without, trains }));

            // Unknown versions and missing settings refuse even when their local digest was recomputed.
            var badRow = catalogueConfiguration.Principles[0] with {
                Descriptor = catalogueConfiguration.Principles[0].Descriptor with { Version = "v999" } };
            var unknown = catalogueConfiguration with { Principles = [badRow] };
            unknown = unknown with { Sha256 = KnnCandidateCatalogueCodec.Digest(unknown) };
            Assert.Equal(KnnCandidateCatalogueCodec.InvalidConfiguration, KnnCandidateCatalogueCodec.Restore(unknown).ErrorCode);
            var missing = catalogueConfiguration with { Principles = [catalogueConfiguration.Principles[0] with { TimeFrame = null }] };
            missing = missing with { Sha256 = KnnCandidateCatalogueCodec.Digest(missing) };
            Assert.Equal(KnnCandidateCatalogueCodec.InvalidConfiguration, KnnCandidateCatalogueCodec.Restore(missing).ErrorCode);
            var corrupt = manifest with { StoredKnnState = manifest.StoredKnnState! with { IndexJson = nativeJson + " " } };
            Assert.False(GeneratedCapabilityExecutableManifestProjector.ProjectSha256(corrupt,
                corrupt.TokenizerSha256, corrupt.PolicyCheckpointSha256).IsSuccess);
            Assert.False(manifest with { StoredKnnState = null } is { HasSupportedExecutableSchema: true });

            // A fresh testhost executes this same Fact's reader-only branch; no donor path or expected answer is passed.
            var child = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true,
                RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
            child.ArgumentList.Add("vstest");
            child.ArgumentList.Add(typeof(TeachingRegistryPersistenceTests).Assembly.Location);
            child.ArgumentList.Add("/TestCaseFilter:FullyQualifiedName=LlmFromScratch.Tests.TeachingRegistryPersistenceTests.ConfiguredCatalogue_RuDonor_RestoresNativeAnswersInFreshProcess");
            child.ArgumentList.Add("/Logger:trx;LogFileName=child.trx");
            child.ArgumentList.Add("/ResultsDirectory:" + root);
            child.Environment["Q12_CATALOGUE_CHILD_INPUT"] = snapshotPath;
            using var process = Process.Start(child)!;
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            try { await process.WaitForExitAsync(deadline.Token); }
            catch (OperationCanceledException) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); throw; }
            await File.WriteAllTextAsync(Path.Combine(root, "child.stdout.log"), await stdout);
            await File.WriteAllTextAsync(Path.Combine(root, "child.stderr.log"), await stderr);
            await File.WriteAllTextAsync(Path.Combine(root, "child-process.json"), JsonSerializer.Serialize(new {
                process.Id, process.ExitCode, terminal = process.HasExited, parentProcessId = Environment.ProcessId }));
            Assert.Equal(0, process.ExitCode);
            var after = JsonSerializer.Deserialize<CatalogueChildReadback>(await File.ReadAllTextAsync(Path.Combine(root, "after.json")))!;
            Assert.NotEqual(Environment.ProcessId, after.ProcessId);
            Assert.Equal(before, after.Answers);
            Assert.Equal(0, after.Trains);
            Assert.Equal(0, trains);
            Assert.Equal(JsonSerializer.Serialize(catalogueConfiguration), JsonSerializer.Serialize(after.Configuration));
            Assert.Equal(state.IndexSha256, after.IndexSha256);
        }
        finally { TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null; }
    }

    private static async Task ReadConfiguredCatalogueChild(string snapshotPath)
    {
        var trains = 0;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () => {
            trains++; throw new InvalidOperationException("Configured restore must not call Train."); };
        try
        {
            var root = Path.GetDirectoryName(snapshotPath)!;
            var snapshot = TeachingRegistryPersistence.Load(snapshotPath);
            Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);
            var units = new InMemoryLogicalUnitRegistry();
            var loaded = LoadExecutableIntoRegistries(snapshot.Value!, BuildTopologyWithSubPhase41(), units, new InMemoryLogicalFlowRegistry());
            Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
            var manifest = Assert.Single(snapshot.Value!.GeneratedCapabilities);
            var unit = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            var queries = JsonSerializer.Deserialize<string[]>(await File.ReadAllTextAsync(Path.Combine(root, "queries.json")))!;
            var answers = await ReadCatalogueAnswers(unit, queries);
            var state = unit.CaptureStoredState().Value!;
            await File.WriteAllTextAsync(Path.Combine(root, "after.json"), JsonSerializer.Serialize(new CatalogueChildReadback(
                Environment.ProcessId, trains, answers, state.Catalogue, state.IndexSha256)));
        }
        finally { TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null; }
    }

    private static async Task<CatalogueAnswer[]> ReadCatalogueAnswers(TransformerEmbeddingKnnLogicalUnit<string> unit, string[] queries)
    {
        var answers = new List<CatalogueAnswer>();
        foreach (var query in queries)
        {
            var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>("ru-read", "ru-catalogue",
                DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole, "RU", query, new LogicalExecutionFlags(),
                new Dictionary<string, object> { ["predicate_ids"] = new[] { "RU_SAVED_MEMORY" } }));
            Assert.True(result.IsSuccess, result.ErrorMessage);
            answers.Add(new(result.Value!.Output, result.Value.EvidenceIds[0]));
        }
        return [.. answers];
    }

    private sealed record CatalogueDonorRow(string ExampleId, string Text, string Output);
    private sealed record CatalogueAnswer(string Output, string ExampleId);
    private sealed record CatalogueChildReadback(int ProcessId, int Trains, CatalogueAnswer[] Answers,
        KnnCandidateCatalogueConfiguration Configuration, string IndexSha256);
}
