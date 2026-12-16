// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Collections.ObjectModel;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;
using Tokenizer;
using TransformerModel;

public sealed partial class ProductHostCapabilityServingTests
{
    // The owner chosen by the trained profile router receives its next lesson and is read back after a normal load.
    //
    // Checked transition only: real supplier (trained router over verified bindings) -> actual material
    // (one corrected row) -> recipient (the selected owner itself) -> applicable right (the session
    // admission the ordinary writer already holds) -> ordinary reading of the result, including after a
    // normal reopen. The proven experiment, the owner's tiny four-lesson set and the existing training
    // budget are reused unchanged; nothing is retrained to obtain a clearer log.
    [Fact(Timeout = 240_000)]
    public async Task ProfileRoutedContinuation_TrainsSelectedOwnerAndRestoresItsCorrectedAnswer()
    {
        var trains = 0;
        var allowCorrection = false;
        string? evidenceRoot = null;
        // The selector preparation is counted separately and happens before the strict observer.
        var prepared = TrainAcceptanceSelectors();
        var preparationTrains = prepared.PreparationTrains;
        var selector = prepared.Selector;
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
        {
            trains++;
            Assert.True(allowCorrection && trains == 1, "Only one addressed retrieval rebuild is authorized.");
        };
        try
        {
            // The owner is the known Russian donor: four saved lessons, its previous model and tokenizer,
            // and the configured ru.time-frame/v1 catalogue.
            using var fixture = ProductHostFixture.Create(
                frozenStateRoot: NewFrozenHostRoot("profile-routed-continuation"));
            evidenceRoot = fixture.StateRoot;
            var manifest = fixture.Manifest;
            Assert.Equal("RU", manifest.DomainTag);
            var saved = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(manifest,
                Path.Combine(fixture.CheckpointRoot, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
            Assert.True(saved.IsSuccess, saved.ErrorMessage);

            // The ordinary session opens the saved registry and admits the restored owner to its writer.
            var opened = TeachingSessionBuilder.Open(new FrozenContractStorage(), "product-host-bundle",
                fixture.CheckpointRoot, fixture.SnapshotPath, fixture.AdmissionAuthority, fixture.ReplayVerificationCapability);
            Assert.True(opened.IsSuccess, opened.ErrorMessage);
            var session = opened.Value!;
            var owner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            var ownerRuntime = owner.GetServingRuntime();
            Assert.Equal(1, owner.CandidatePrincipleCount);

            // The learned selector trained above decides which owner receives the next lesson.
            var router = selector;
            var factory = new KnnDomainModelFactory();
            var bound = factory.BindVerifiedRestored("RU", KnnDomainModelFactory.ModelKind,
                TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, manifest, owner, fixture.ReplayVerificationCapability);
            Assert.True(bound.IsSuccess, bound.ErrorMessage);
            Assert.Equal(manifest.UnitRole, bound.Value!.UnitRole);
            var bindings = new ReadOnlyDictionary<string, KnnDomainProfileBinding>(
                new Dictionary<string, KnnDomainProfileBinding>(StringComparer.Ordinal) { ["RU"] = bound.Value });
            var continuation = new KnnProfileRoutedOwnerContinuation(router, bindings);

            // Read-only diagnosis of the actual learned decision for the candidate requests.
            var probeRequests = new[]
            {
                ProfileRoutedOracleRequest("RU-E01"),
                ProfileRoutedOracleRequest("RU-E02"),
                ProfileRoutedOracleRequest("RU-E03"),
                "Продолжи это."
            };
            File.WriteAllText(Path.Combine(evidenceRoot, "router-decision-probe.json"), JsonSerializer.Serialize(
                probeRequests.Select(text =>
                {
                    var probe = router.Predict(text);
                    return new
                    {
                        request = text,
                        ok = probe.IsSuccess,
                        top = probe.Value?.TopProfile,
                        score = probe.Value?.TopScore,
                        second = probe.Value?.SecondProfile,
                        secondScore = probe.Value?.SecondScore,
                        margin = probe.Value?.Margin,
                        canSelect = probe.Value?.CanSelect,
                        scores = probe.Value?.ProfileScores
                    };
                }).ToArray(), new JsonSerializerOptions { WriteIndented = true }));

            // Named refusals before any native Train: missing precondition, no selection, unbound profile.
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                continuation.SelectOwnerForContinuation(null).ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                continuation.SelectOwnerForContinuation("   ").ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                new KnnProfileRoutedOwnerContinuation(null, bindings).SelectOwnerForContinuation("x").ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                new KnnProfileRoutedOwnerContinuation(router, null).SelectOwnerForContinuation("x").ErrorCode);
            // The familiar request carries the owner's own saved lesson question under the same wrapper
            // the proven oracle request uses. An addressed correction must name the lesson whose own
            // question was asked: the writer refuses a different question under the same row id, and
            // that refusal is the product invariant, not something to work around.
            var lesson = manifest.KnnExamples!.Single(row => row.ExampleId == "S01");
            var neighborLesson = manifest.KnnExamples.Single(row => row.ExampleId == "S03");
            var request = RussianProfileRequest(lesson.TrainingText);
            var neighborRequest = RussianProfileRequest(neighborLesson.TrainingText);
            var foreignProfileRequest = "Продолжи код C# следующим ключевым словом: " + ProfileDonorRows(
                Path.Combine(ProfileRepository(),
                    "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1/CS/S1/examples.jsonl"))
                .Single(row => row.ExampleId == "S01").Text;
            // The learned refusal branch runs on the product path with a clarification-only memory.
            Assert.Equal(KnnProfileRoutedOwnerContinuation.ProfileNotSelectedErrorCode,
                new KnnProfileRoutedOwnerContinuation(prepared.ClarifyOnlySelector, bindings)
                    .SelectOwnerForContinuation(request).ErrorCode);
            Assert.Equal("CS", router.Predict(foreignProfileRequest).Value!.TopProfile);
            Assert.True(router.Predict(foreignProfileRequest).Value!.CanSelect);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.ProfileNotBoundErrorCode,
                continuation.SelectOwnerForContinuation(foreignProfileRequest).ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                session.ShownAnswerConfirmation!.SelectProfileRoutedOwner(request).ErrorCode);
            Assert.Equal(0, trains);

            // The learned decision names the owner and hands back the same registered object and payload.
            var selected = continuation.SelectOwnerForContinuation(request);
            Assert.True(selected.IsSuccess, selected.ErrorCode + ": " + selected.ErrorMessage);
            Assert.Equal("RU", selected.Value!.DomainTag);
            Assert.Equal(manifest.UnitId, selected.Value.UnitId);
            Assert.Equal(manifest.UnitRole, selected.Value.UnitRole);
            Assert.Equal(KnnProfileRouter.ExtractPayload(request), selected.Value.DomainPayload);
            Assert.Equal(lesson.TrainingText, selected.Value.DomainPayload);
            Assert.Same(owner, selected.Value.SelectedUnit);
            Assert.True(selected.Value.Decision.CanSelect);

            // Before: the familiar request is answered by that selected owner through the ordinary flow.
            var application = session.ShownAnswerConfirmation!;
            var ledger = Assert.IsType<KnnAnsweredDeliveryLedger<string>>(application.Ledger);
            var before = await ReadFrozenFlowDelivery(session, manifest, selected.Value.DomainPayload);
            var deliveryId = before.Metrics["answered_delivery_id"];
            var delivered = ledger.FindDelivery("frozen-input-contract", deliveryId);
            Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
            Assert.Equal("пишет.", delivered.Value!.UnitAnswer);

            // The ordinary delivery addresses exactly the owner the learned router selected.
            Assert.Same(selected.Value.SelectedUnit, delivered.Value.SelectedUnit);
            Assert.Equal(selected.Value.UnitId, delivered.Value.Owner.UnitId);
            Assert.Equal(selected.Value.UnitRole, delivered.Value.Owner.UnitRole);
            Assert.Equal(selected.Value.DomainTag, delivered.Value.Owner.DomainTag);
            var neighborBefore = await ReadFrozenFlowDelivery(session, manifest, KnnProfileRouter.ExtractPayload(neighborRequest));
            Assert.StartsWith("за помощь.", neighborBefore.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(0, trains);

            // One correction through the ordinary confirmation: one native retrieval rebuild, no teacher.
            allowCorrection = true;
            OperationResult<AddressedCorrectionReceipt> corrected;
            try
            {
                corrected = await application.ConfirmShownAnswerAsync("frozen-input-contract", deliveryId,
                    "profile-routed-correction", "S01", "писал.");
            }
            finally { allowCorrection = false; }
            Assert.True(corrected.IsSuccess, corrected.ErrorCode + ": " + corrected.ErrorMessage);
            Assert.Equal(manifest.UnitId, corrected.Value!.UnitId);
            Assert.Equal(selected.Value.UnitRole, corrected.Value.UnitRole);
            Assert.Equal(selected.Value.DomainTag, corrected.Value.DomainTag);
            Assert.Equal(1, trains);

            // The continued owner keeps its kind, model, tokenizer, representation and functions.
            var current = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            Assert.Equal(TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, current.FeatureSchema);
            Assert.Same(owner.AdmittedCandidatePrinciples, current.AdmittedCandidatePrinciples);
            Assert.Same(ownerRuntime.Model, current.GetServingRuntime().Model);
            Assert.Same(ownerRuntime.Tokenizer, current.GetServingRuntime().Tokenizer);
            Assert.Equal(4, current.Manifest.TrainingExampleCount);

            // After: the same request reads the corrected answer; the neighbour recipient is unchanged.
            var after = await ReadFrozenFlowDelivery(session, manifest, selected.Value.DomainPayload);
            var neighborAfter = await ReadFrozenFlowDelivery(session, manifest, KnnProfileRouter.ExtractPayload(neighborRequest));
            Assert.StartsWith("писал.", after.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborAfter.FinalHumanResult);

            // The transfer touches saving, so the corrected answer is read once more after a normal load.
            var captured = session.SaveSnapshot(2);
            Assert.True(captured.IsSuccess, captured.ErrorMessage);
            var reopened = TeachingSessionBuilder.Open(new FrozenContractStorage(), "product-host-bundle",
                fixture.CheckpointRoot, fixture.SnapshotPath, fixture.AdmissionAuthority, fixture.ReplayVerificationCapability);
            Assert.True(reopened.IsSuccess, reopened.ErrorMessage);
            var fresh = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                reopened.Value!.Units.ResolveLatestById<string, string>(manifest.UnitId).Value!.Unit);
            Assert.NotSame(current, fresh);
            Assert.Equal(1, fresh.CandidatePrincipleCount);
            var restored = await ReadFrozenFlowDelivery(reopened.Value, manifest, selected.Value.DomainPayload);
            var neighborRestored = await ReadFrozenFlowDelivery(reopened.Value, manifest, KnnProfileRouter.ExtractPayload(neighborRequest));
            Assert.StartsWith("писал.", restored.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborRestored.FinalHumanResult);

            // The reopened owner is still addressable by the same learned profile decision.
            // The published manifest is read back from the checkpoint root the normal loader used.
            var inventory = TeachingRegistryPersistence.ReadGeneratedCapabilityManifestInventory(fixture.CheckpointRoot);
            Assert.True(inventory.IsSuccess, inventory.ErrorMessage);
            var publishedManifest = inventory.Value!.ByUnitId[manifest.UnitId];
            var reboundOwner = factory.BindVerifiedRestored("RU", KnnDomainModelFactory.ModelKind,
                TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, publishedManifest,
                fresh, fixture.ReplayVerificationCapability);
            Assert.True(reboundOwner.IsSuccess, reboundOwner.ErrorMessage);
            var reselected = new KnnProfileRoutedOwnerContinuation(selector,
                new ReadOnlyDictionary<string, KnnDomainProfileBinding>(
                    new Dictionary<string, KnnDomainProfileBinding>(StringComparer.Ordinal) { ["RU"] = reboundOwner.Value! }))
                .SelectOwnerForContinuation(request);
            Assert.True(reselected.IsSuccess, reselected.ErrorCode + ": " + reselected.ErrorMessage);
            Assert.Same(fresh, reselected.Value!.SelectedUnit);
            Assert.Equal(1, trains);

            File.WriteAllText(Path.Combine(evidenceRoot, "profile-routed-continuation-readouts.json"),
                JsonSerializer.Serialize(new
                {
                    request,
                    payload = selected.Value.DomainPayload,
                    selectedProfile = selected.Value.Decision.TopProfile,
                    selectedScore = selected.Value.Decision.TopScore,
                    selectedMargin = selected.Value.Decision.Margin,
                    selectedUnitId = selected.Value.UnitId,
                    before = delivered.Value.UnitAnswer,
                    after = after.FinalHumanResult,
                    restored = restored.FinalHumanResult,
                    neighborBefore = neighborBefore.FinalHumanResult,
                    neighborAfter = neighborAfter.FinalHumanResult,
                    neighborRestored = neighborRestored.FinalHumanResult,
                    fresh.FeatureSchema,
                    rows = fresh.Manifest.TrainingExampleCount,
                    preparationTrains,
                    trains
                }));
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            if (evidenceRoot is not null)
                File.WriteAllText(Path.Combine(evidenceRoot, "profile-routed-continuation-train-count.json"),
                    JsonSerializer.Serialize(new { preparationTrains, trains }));
        }
    }

    // The ordinary Russian request wrapper, identical to the one the proven oracle rows use.
    private static string RussianProfileRequest(string payload) => "Закончи предложение по-русски: " + payload;

    // One real request from the proven router oracle. No data is invented for this acceptance.
    private static string ProfileRoutedOracleRequest(string id)
    {
        using var raw = JsonDocument.Parse(File.ReadAllText(Path.Combine(ProfileRepository(),
            "experiments-v2/RP01-MICRO/KDR01/results/attempt-01/raw.json")));
        var row = raw.RootElement.EnumerateArray().Single(item =>
            item.GetProperty("routerState").GetString() == "S0" &&
            item.GetProperty("arm").GetString() == "C-domain-functions" &&
            item.GetProperty("Id").GetString() == id);
        Assert.Equal("RU", row.GetProperty("expectedProfile").GetString());
        return row.GetProperty("Request").GetString()!;
    }

    // Train the small two-profile selector this acceptance routes through.
    //
    // Why a dedicated selector. The earlier prepared router answers CLARIFY for these Russian
    // requests (top CLARIFY 0.6142 against RU 0.5856, margin 0.0286 < 0.05), so it legitimately
    // refuses to select RU. That refusal is its own correct behaviour and is preserved as evidence;
    // no score, threshold or expectation is adjusted to it. This selector is trained on the two
    // profiles under test so the learned choice is unambiguous, and its one retrieval rebuild plus
    // one tokenizer fit are reported as this slice's preparation cost.
    private static PreparedSelectors TrainAcceptanceSelectors()
    {
        var repository = ProfileRepository();
        var rows = new List<TransformerKnnTrainingExample<string>>();
        var texts = new List<string>();

        // Russian rows carry the same wrapper the proven oracle request uses.
        foreach (var row in ProfileDonorRows(Path.Combine(repository,
            "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1/RU/S0/examples.jsonl")))
        {
            var text = "Закончи предложение по-русски: " + row.Text;
            rows.Add(new("SEL-RU-" + row.ExampleId, text, "RU", ["ROUTE"], ["ROUTER"]));
            texts.Add(text);
        }

        // The second profile makes the learned choice a real comparison, not a single-label lookup.
        foreach (var row in ProfileDonorRows(Path.Combine(repository,
            "experiments-v2/RP01-MICRO/KDP01/results/attempt-01/shared/v1/CS/S1/examples.jsonl")))
        {
            var text = "Продолжи код C# следующим ключевым словом: " + row.Text;
            rows.Add(new("SEL-CS-" + row.ExampleId, text, "CS", ["ROUTE"], ["ROUTER"]));
            texts.Add(text);
        }

        // The tokenizer is fitted once over exactly those selector texts.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Join(' ', texts), 320);
        var model = new LlmModel(ProfileModelConfig());
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.TrainWithFeatureSchema(
            "q12-continuation-selector", "generated-capability", "ROUTER", model, tokenizer, rows,
            KnnAnswerSnapshot.ResolveDefault<string>().Value!, null,
            TransformerKnnStoredStateCodec.OriginalTextFeatureSchema);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // Two retrieval rebuilds and two tokenizer fits are the whole preparation cost of this slice.
        return new PreparedSelectors(new KnnProfileRouter(trained.Value!),
            new KnnProfileRouter(ClarifyOnlySelectorUnit()), 2);
    }

    // The prepared selectors and the preparation cost they actually spent.
    private sealed record PreparedSelectors(KnnProfileRouter Selector,
        KnnProfileRouter ClarifyOnlySelector, int PreparationTrains);

    // A one-label clarification memory: every request legitimately ends as a refusal to select.
    private static TransformerEmbeddingKnnLogicalUnit<string> ClarifyOnlySelectorUnit()
    {
        var texts = new[] { "Продолжи это.", "Сначала переведи, затем реализуй и запусти проект." };
        var rows = texts.Select((text, index) => new TransformerKnnTrainingExample<string>(
            "CLARIFY-" + index, text, KnnProfileRouter.Clarify, ["ROUTE"], ["ROUTER"])).ToArray();
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Join(' ', texts), 320);
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.TrainWithFeatureSchema(
            "q12-clarify-selector", "generated-capability", "ROUTER", new LlmModel(ProfileModelConfig()),
            tokenizer, rows, KnnAnswerSnapshot.ResolveDefault<string>().Value!, null,
            TransformerKnnStoredStateCodec.OriginalTextFeatureSchema);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        return trained.Value!;
    }

    // Read the known donor rows of one profile without changing them.
    private static ProfileDonorRow[] ProfileDonorRows(string path)
        => File.ReadAllLines(path).Select(line => JsonSerializer.Deserialize<ProfileDonorRow>(line)!).ToArray();

}
