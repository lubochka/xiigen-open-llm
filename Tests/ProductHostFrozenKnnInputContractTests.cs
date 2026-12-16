// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;

public sealed partial class ProductHostCapabilityServingTests
{
    // One real addressed lesson continues the loaded raw owner, including its empty catalogue.
    [Fact(Timeout = 120_000)]
    public async Task FrozenOriginalText_EmptyCatalogueCorrectionPreservesInputAndFreshRestore()
    {
        var trains = 0;
        var allowCorrection = false;
        string? evidenceRoot = null;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
        {
            trains++;
            Assert.True(allowCorrection && trains == 1, "Only one addressed retrieval rebuild is authorized.");
        };
        try
        {
            using var fixture = ProductHostFixture.Create(frozenStateRoot: NewFrozenHostRoot("continuation"), emptyCatalogue: true);
            evidenceRoot = fixture.StateRoot;
            var manifest = fixture.Manifest;
            var saved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(manifest,
                Path.Combine(fixture.CheckpointRoot, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            var opened = TeachingSessionBuilder.Open(new FrozenContractStorage(), "product-host-bundle",
                fixture.CheckpointRoot, fixture.SnapshotPath, fixture.AdmissionAuthority, fixture.ReplayVerificationCapability);
            Assert.True(opened.IsSuccess, opened.ErrorMessage);
            var session = opened.Value!;
            var original = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            Assert.Equal(0, original.CandidatePrincipleCount);
            Assert.NotNull(original.AdmittedCandidatePrinciples);
            var originalRuntime = original.GetServingRuntime();
            var lesson = manifest.KnnExamples!.Single(row => row.ExampleId == "S01");
            var neighbor = manifest.KnnExamples.Single(row => row.ExampleId == "S03");
            var before = await ReadFrozenFlowDelivery(session, manifest, lesson.TrainingText);
            var application = session.ShownAnswerConfirmation!;
            var ledger = Assert.IsType<KnnAnsweredDeliveryLedger<string>>(application.Ledger);
            var deliveryId = before.Metrics["answered_delivery_id"];
            var delivered = ledger.FindDelivery("frozen-input-contract", deliveryId);
            Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
            Assert.Equal(lesson.TrainingText, delivered.Value!.OriginalQuery);
            Assert.Equal("пишет.", delivered.Value.UnitAnswer);
            var neighborBefore = await ReadFrozenFlowDelivery(session, manifest, neighbor.TrainingText);
            Assert.StartsWith("за помощь.", neighborBefore.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(0, trains);

            // Reuse a known donor answer; no tokenizer fitting, teacher, optimizer or new corpus is involved.
            allowCorrection = true;
            OperationResult<AddressedCorrectionReceipt> corrected;
            try
            {
                corrected = await application.ConfirmShownAnswerAsync("frozen-input-contract", deliveryId,
                    "frozen-own-correction", "S01", "писал.");
            }
            finally { allowCorrection = false; }
            Assert.True(corrected.IsSuccess, corrected.ErrorCode + ": " + corrected.ErrorMessage);
            Assert.Equal(1, trains);
            var current = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            Assert.Equal(TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, current.FeatureSchema);
            Assert.Same(original.AdmittedCandidatePrinciples, current.AdmittedCandidatePrinciples);
            Assert.Same(originalRuntime.Model, current.GetServingRuntime().Model);
            Assert.Same(originalRuntime.Tokenizer, current.GetServingRuntime().Tokenizer);
            Assert.Equal(4, current.Manifest.TrainingExampleCount);
            var after = await ReadFrozenFlowDelivery(session, manifest, lesson.TrainingText);
            var neighborAfter = await ReadFrozenFlowDelivery(session, manifest, neighbor.TrainingText);
            Assert.StartsWith("писал.", after.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborAfter.FinalHumanResult);
            var captured = session.SaveSnapshot(2);
            Assert.True(captured.IsSuccess, captured.ErrorMessage);
            var reopened = TeachingSessionBuilder.Open(new FrozenContractStorage(), "product-host-bundle",
                fixture.CheckpointRoot, fixture.SnapshotPath, fixture.AdmissionAuthority, fixture.ReplayVerificationCapability);
            Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
            var fresh = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                reopened.Value!.Units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            Assert.NotSame(current, fresh);
            Assert.Equal(TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, fresh.FeatureSchema);
            Assert.Equal(0, fresh.CandidatePrincipleCount);
            var restored = await ReadFrozenFlowDelivery(reopened.Value, manifest, lesson.TrainingText);
            var neighborRestored = await ReadFrozenFlowDelivery(reopened.Value, manifest, neighbor.TrainingText);
            Assert.StartsWith("писал.", restored.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborRestored.FinalHumanResult);
            Assert.Equal(1, trains);
            File.WriteAllText(Path.Combine(evidenceRoot, "continuation-readouts.json"), JsonSerializer.Serialize(new
            {
                delivered.Value.OriginalQuery, before = delivered.Value.UnitAnswer, after = after.FinalHumanResult,
                restored = restored.FinalHumanResult, neighborBefore = neighborBefore.FinalHumanResult,
                neighborAfter = neighborAfter.FinalHumanResult, neighborRestored = neighborRestored.FinalHumanResult,
                fresh.FeatureSchema, rows = fresh.Manifest.TrainingExampleCount, trains
            }));
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            if (evidenceRoot is not null)
                File.WriteAllText(Path.Combine(evidenceRoot, "continuation-train-count.json"), JsonSerializer.Serialize(new { trains }));
        }
    }

    // Ordinary registry factory and flow record the exact input and real answer in the session ledger.
    private static async Task<LogicalFlowResult> ReadFrozenFlowDelivery(TeachingSession session,
        GeneratedCapabilityCheckpointManifest manifest, string input)
    {
        var binding = session.Flows.ResolveBindingBySubPhase(manifest.SubPhaseId,
            new LogicalFlowFactoryRequest("frozen-input-contract", new LogicalExecutionFlags(), session.Units,
                new Dictionary<string, object>(), session.Topology));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);
        var flow = Assert.IsType<GeneratedCapabilityFlow>(binding.Value!.Flow);
        var result = await flow.ExecuteAsync(new LogicalFlowRequest<string>("frozen-input-contract",
            manifest.FlowId, manifest.ScenarioId, input, new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = new[] { "RU_SAVED_MEMORY" } }));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("True", result.Value!.Metrics["answered_delivery_recorded"]);
        return result.Value;
    }

    private sealed class FrozenContractStorage : ISessionStorage
    {
        public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
            => Task.FromResult(OperationResult<bool>.Ok(true));
        public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
            => Task.FromResult(OperationResult<AgentState>.Fail("Not persisted.", "NULL_STORAGE"));
        public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
            => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));
    }
}
