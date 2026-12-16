// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using OrchestratorModel.Logical;
using ProductHost.CapabilityServing;

public sealed partial class ProductHostCapabilityServingTests
{
    // The ordinary session itself routes the next lesson to the owner its trained router selected.
    //
    // This is the product seam, not a hand-built one: the address comes from the session the product
    // assembles (`TeachingSessionBuilder.OpenWithProfileRouting`) through its own single application
    // object, and the profile bindings are built over the owners that very session restored.
    [Fact(Timeout = 240_000)]
    public async Task ProfileRoutedProductSeam_OrdinarySessionTrainsSelectedOwnerAndRestoresIt()
    {
        var trains = 0;
        var allowCorrection = false;
        var repository = ProfileRepository();
        var evidence = Environment.GetEnvironmentVariable("Q12_PROFILE_CONTINUATION_EVIDENCE_ROOT")
            ?? Path.Combine(repository, "qa-results/q12-profile-continuation-20261208-a1");
        Directory.CreateDirectory(evidence);
        var root = Path.Combine(ProductHostFixture.SandboxRoot(evidence),
            "seam-" + Guid.NewGuid().ToString("N"));
        // Every retrieval rebuild is counted from the first line, including any preparation.
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
        {
            trains++;
            Assert.True(allowCorrection && trains == 1, "Only one addressed retrieval rebuild is authorized.");
        };
        try
        {
            // The routing memory prepared by the accepted earlier slice is reused from its own
            // evidence folder: its one Train was already spent and is not spent again here.
            var routerRoot = PrepareProfileRouter(repository,
                Environment.GetEnvironmentVariable("Q12_PROFILE_ROUTING_EVIDENCE_ROOT")
                    ?? Path.Combine(repository, "qa-results/q12-profile-routing-20261207-a1"));
            Assert.Equal(0, trains);
            ProductHostFixture.PrepareProfileDirectory(root);
            var checkpoints = Path.Combine(root, "checkpoints");
            ProductHostFixture.PrepareProfileDirectory(checkpoints);

            // Two saved generated capabilities: the trained router and the specialist it selects.
            using var authorityOwner = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "CS"), frozenProfile: "CS");
            var authority = Assert.IsType<ServerOwnedLegalTrainingTeacherAdmissionAuthority>(
                authorityOwner.AdmissionAuthority);
            using var router = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "ROUTER"), frozenProfile: "ROUTER",
                preparedRouterRoot: routerRoot, sharedAuthority: authority, unitRegistrationOrder: 1004);
            var snapshot = WithExactBindings(TeachingRegistryPersistence.Load(authorityOwner.SnapshotPath).Value!,
                authorityOwner.Manifest, router.Manifest) with
            {
                CheckpointPaths = new[] { authorityOwner.Manifest, router.Manifest }
                    .SelectMany(row => new[] { row.PolicyCheckpointPath, row.TokenizerPath }).ToArray()
            };
            // Each saved capability keeps its manifest file beside its own policy checkpoint, so the
            // ordinary publication replaces that exact file instead of a neighbour's.
            foreach (var fixture in new[] { authorityOwner, router })
            {
                var written = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(fixture.Manifest,
                    Path.Combine(fixture.CheckpointRoot, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
                Assert.True(written.IsSuccess, written.ErrorMessage);
            }
            var snapshotPath = Path.Combine(root, CapabilityServingHostConfiguration.SnapshotFileName);
            Assert.True(TeachingRegistryPersistence.Save(snapshot, snapshotPath).IsSuccess);
            ProductHostFixture.SecureFixtureFile(snapshotPath);

            // The product request names the router scenario and the one profile it may select.
            var route = new KnnProfileRouteRequest(router.ScenarioId,
            [
                new KnnProfileRouteTarget(authorityOwner.Manifest.DomainTag, authorityOwner.ScenarioId,
                    KnnDomainModelFactory.ModelKind, TransformerKnnStoredStateCodec.OriginalTextFeatureSchema)
            ]);

            // Negative branches on the product path, all named before any native Train.
            Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteScenarioNotRestoredErrorCode,
                OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                    route with { RouterScenarioId = "scenario-not-in-this-snapshot" }).ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteScenarioNotRestoredErrorCode,
                OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                    route with { Profiles = [route.Profiles[0] with { ScenarioId = "unknown-specialist" } ] }).ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteRequestInvalidErrorCode,
                OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                    route with { Profiles = [] }).ErrorCode);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteRequestInvalidErrorCode,
                OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                    route with { Profiles = [route.Profiles[0] with { Profile = "ROUTER" } ] }).ErrorCode);
            Assert.Equal(KnnDomainModelFactory.InvalidBinding,
                OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                    route with { Profiles = [route.Profiles[0] with { FeatureSchema = "unknown/schema" } ] }).ErrorCode);

            // Depth-of-defence guards carried over from the earlier serving path: an identity with a
            // control character, an inner space or an oversized length, and an unbounded target list.
            foreach (var unsafeIdentity in new[] { "cs scenario", "cs\u0001scenario", new string('c', 257) })
            {
                Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteRequestInvalidErrorCode,
                    OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                        route with { RouterScenarioId = unsafeIdentity }).ErrorCode);
                Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteRequestInvalidErrorCode,
                    OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                        route with { Profiles = [route.Profiles[0] with { Profile = unsafeIdentity } ] }).ErrorCode);
            }
            Assert.Equal(KnnProfileRoutedOwnerContinuation.RouteRequestInvalidErrorCode,
                OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner,
                    route with { Profiles = Enumerable.Range(0, KnnProfileRoutedOwnerContinuation.MaximumProfileTargets + 1)
                        .Select(index => route.Profiles[0] with { Profile = "P" + index }).ToArray() }).ErrorCode);

            // A legacy ordinary session without a route request keeps its previous behaviour.
            var legacy = TeachingSessionBuilder.Open(new FrozenContractStorage(), snapshot.BundleId,
                checkpoints, snapshotPath, authorityOwner.AdmissionAuthority, authorityOwner.ReplayVerificationCapability);
            Assert.True(legacy.IsSuccess, legacy.ErrorMessage);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                legacy.Value!.ShownAnswerConfirmation!.SelectProfileRoutedOwner("anything").ErrorCode);
            Assert.Equal(0, trains);

            // The product seam: the ordinary session carries the learned routing itself.
            var opened = OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner, route);
            Assert.True(opened.IsSuccess, opened.ErrorCode + ": " + opened.ErrorMessage);
            var session = opened.Value!;
            var application = session.ShownAnswerConfirmation!;
            var owner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(authorityOwner.Manifest.UnitId).Value!.Unit);
            var ownerRuntime = owner.GetServingRuntime();

            // The familiar request carries the owner's own saved question under its trained wrapper.
            var lesson = authorityOwner.Manifest.KnnExamples!.Single(row => row.ExampleId == "S01");
            var neighbor = authorityOwner.Manifest.KnnExamples.Single(row => row.ExampleId == "S03");
            var request = "Продолжи код C# следующим ключевым словом: " + lesson.TrainingText;
            var neighborRequest = "Продолжи код C# следующим ключевым словом: " + neighbor.TrainingText;

            // The address comes from the product application, not from a hand-built continuation.
            var selected = application.SelectProfileRoutedOwner(request);
            Assert.True(selected.IsSuccess, selected.ErrorCode + ": " + selected.ErrorMessage);
            Assert.Equal(authorityOwner.Manifest.DomainTag, selected.Value!.DomainTag);
            Assert.Equal(authorityOwner.Manifest.UnitId, selected.Value.UnitId);
            Assert.Equal(authorityOwner.Manifest.UnitRole, selected.Value.UnitRole);
            Assert.Equal(lesson.TrainingText, selected.Value.DomainPayload);
            Assert.Same(owner, selected.Value.SelectedUnit);
            Assert.True(selected.Value.Decision.CanSelect);

            // A second attachment is refused: one application keeps one address source.
            Assert.Equal(AnsweredDeliveryCorrectionApplication<string>.ProfileRoutedContinuationAlreadyAttachedErrorCode,
                application.AttachProfileRoutedContinuation(
                    new KnnProfileRoutedOwnerContinuation(null, null)).ErrorCode);

            // Before: the selected owner answers the familiar request through the ordinary flow.
            var ledger = Assert.IsType<KnnAnsweredDeliveryLedger<string>>(application.Ledger);
            var before = await ReadSeamFlowDelivery(session, authorityOwner.Manifest, selected.Value.DomainPayload);
            var deliveryId = before.Metrics["answered_delivery_id"];
            var delivered = ledger.FindDelivery("profile-routed-product-seam", deliveryId);
            Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
            Assert.Equal(lesson.OutputText, delivered.Value!.UnitAnswer);
            Assert.Same(selected.Value.SelectedUnit, delivered.Value.SelectedUnit);
            Assert.Equal(selected.Value.UnitId, delivered.Value.Owner.UnitId);
            var neighborBefore = await ReadSeamFlowDelivery(session, authorityOwner.Manifest,
                neighbor.TrainingText);
            Assert.StartsWith(neighbor.OutputText, neighborBefore.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(0, trains);

            // One correction through the ordinary confirmation: one native retrieval rebuild.
            allowCorrection = true;
            OperationResult<AddressedCorrectionReceipt> corrected;
            try
            {
                corrected = await application.ConfirmShownAnswerAsync("profile-routed-product-seam", deliveryId,
                    "product-seam-correction", "S01", "throw");
            }
            finally { allowCorrection = false; }
            Assert.True(corrected.IsSuccess, corrected.ErrorCode + ": " + corrected.ErrorMessage);
            Assert.Equal(authorityOwner.Manifest.UnitId, corrected.Value!.UnitId);
            Assert.Equal(1, trains);

            // The continued owner keeps its kind, model, tokenizer, representation and functions.
            var current = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(authorityOwner.Manifest.UnitId).Value!.Unit);
            Assert.Equal(TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, current.FeatureSchema);
            Assert.Same(owner.AdmittedCandidatePrinciples, current.AdmittedCandidatePrinciples);
            Assert.Same(ownerRuntime.Model, current.GetServingRuntime().Model);
            Assert.Same(ownerRuntime.Tokenizer, current.GetServingRuntime().Tokenizer);

            // After: the same request reads the corrected answer; the neighbour row is unchanged.
            var after = await ReadSeamFlowDelivery(session, authorityOwner.Manifest, selected.Value.DomainPayload);
            var neighborAfter = await ReadSeamFlowDelivery(session, authorityOwner.Manifest, neighbor.TrainingText);
            Assert.StartsWith("throw", after.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborAfter.FinalHumanResult);

            // The transfer touches saving, so the corrected answer is read after a normal load.
            Assert.True(session.SaveSnapshot(2).IsSuccess);
            var reopened = OpenSeamSession(root, checkpoints, snapshotPath, authorityOwner, route);
            Assert.True(reopened.IsSuccess, reopened.ErrorCode + ": " + reopened.ErrorMessage);
            var fresh = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                reopened.Value!.Units.ResolveLatestById<string, string>(authorityOwner.Manifest.UnitId).Value!.Unit);
            Assert.NotSame(current, fresh);

            // The reopened ordinary session still routes the same request to that same owner.
            var reselected = reopened.Value.ShownAnswerConfirmation!.SelectProfileRoutedOwner(request);
            Assert.True(reselected.IsSuccess, reselected.ErrorCode + ": " + reselected.ErrorMessage);
            Assert.Same(fresh, reselected.Value!.SelectedUnit);
            var restored = await ReadSeamFlowDelivery(reopened.Value, authorityOwner.Manifest,
                reselected.Value.DomainPayload);
            var neighborRestored = await ReadSeamFlowDelivery(reopened.Value, authorityOwner.Manifest,
                neighbor.TrainingText);
            Assert.StartsWith("throw", restored.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborRestored.FinalHumanResult);
            Assert.Equal(1, trains);

            File.WriteAllText(Path.Combine(evidence, "product-seam-readouts.json"), JsonSerializer.Serialize(new
            {
                seamEntrypoint = "OrchestratorModel.Logical.TeachingSessionBuilder.OpenWithProfileRouting",
                addressEntrypoint = "AgentInfrastructure.Logical.AnsweredDeliveryCorrectionApplication<string>.SelectProfileRoutedOwner",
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
                current.FeatureSchema,
                preparationTrains = 0,
                reusedPreparedRouterState = true,
                correctionTrains = trains
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    // The product entry point under test. No continuation object is built by this acceptance.
    private static OperationResult<TeachingSession> OpenSeamSession(string root, string checkpoints,
        string snapshotPath, ProductHostFixture fixture, KnnProfileRouteRequest route)
        => TeachingSessionBuilder.OpenWithProfileRouting(new FrozenContractStorage(),
            "product-seam-bundle", checkpoints, snapshotPath, fixture.AdmissionAuthority,
            fixture.ReplayVerificationCapability, route);

    // Ordinary registry factory and flow record the exact input and real answer in the session ledger.
    private static async Task<LogicalFlowResult> ReadSeamFlowDelivery(TeachingSession session,
        GeneratedCapabilityCheckpointManifest manifest, string input)
    {
        // Resolve by the specialist's own scenario: two saved capabilities share one sub-phase.
        var binding = session.Flows.ResolveBindingByScenario(manifest.ScenarioId,
            new LogicalFlowFactoryRequest("profile-routed-product-seam", new LogicalExecutionFlags(), session.Units,
                new Dictionary<string, object>(), session.Topology));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);
        var flow = Assert.IsType<GeneratedCapabilityFlow>(binding.Value!.Flow);
        var result = await flow.ExecuteAsync(new LogicalFlowRequest<string>("profile-routed-product-seam",
            manifest.FlowId, manifest.ScenarioId, input, new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = new[] { "SAVED_MEMORY" } }));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("True", result.Value!.Metrics["answered_delivery_recorded"]);
        return result.Value;
    }
}
