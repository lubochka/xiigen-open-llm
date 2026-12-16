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
    // A product place reads the authorized configuration, forms the routing request and opens the
    // ordinary session. This acceptance never constructs the routing request itself.
    //
    // Checked transition only: real supplier (the product configuration reader) -> actual material
    // (one corrected row) -> recipient (the owner the learned router selected) -> applicable right
    // (the session admission the ordinary writer already holds) -> ordinary reading of the result,
    // including after a normal reopen.
    [Fact(Timeout = 240_000)]
    public async Task ProfileRouteProvider_ProductConfigurationOpensRoutedSessionAndTrainsSelectedOwner()
    {
        var trains = 0;
        var allowCorrection = false;
        var repository = ProfileRepository();
        var evidence = Environment.GetEnvironmentVariable("Q12_ROUTE_PROVIDER_EVIDENCE_ROOT")
            ?? Path.Combine(repository, "qa-results/q12-route-provider-20261208-a1");
        Directory.CreateDirectory(evidence);
        var root = Path.Combine(ProductHostFixture.SandboxRoot(evidence),
            "provider-" + Guid.NewGuid().ToString("N"));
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

            // Three saved generated capabilities: the trained router and TWO authorized specialists.
            // The second owner is what makes a wrong address distinguishable from an invalid one:
            // a request that names an authorized-but-different owner still opens, so only the
            // addressed answer can tell the two apart.
            using var specialist = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "CS"), frozenProfile: "CS");
            var authority = Assert.IsType<ServerOwnedLegalTrainingTeacherAdmissionAuthority>(
                specialist.AdmissionAuthority);
            using var other = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "EN"), frozenProfile: "EN",
                sharedAuthority: authority, unitRegistrationOrder: 1002);
            using var router = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "ROUTER"), frozenProfile: "ROUTER",
                preparedRouterRoot: routerRoot, sharedAuthority: authority, unitRegistrationOrder: 1004);
            foreach (var fixture in new[] { specialist, other, router })
            {
                var written = TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(fixture.Manifest,
                    Path.Combine(fixture.CheckpointRoot, TeachingRegistryPersistence.GeneratedCapabilityManifestFileName));
                Assert.True(written.IsSuccess, written.ErrorMessage);
            }
            var snapshot = WithExactBindings(TeachingRegistryPersistence.Load(specialist.SnapshotPath).Value!,
                specialist.Manifest, other.Manifest, router.Manifest) with
            {
                CheckpointPaths = new[] { specialist.Manifest, other.Manifest, router.Manifest }
                    .SelectMany(row => new[] { row.PolicyCheckpointPath, row.TokenizerPath }).ToArray()
            };
            var snapshotPath = Path.Combine(root, CapabilityServingHostConfiguration.SnapshotFileName);
            Assert.True(TeachingRegistryPersistence.Save(snapshot, snapshotPath).IsSuccess);
            ProductHostFixture.SecureFixtureFile(snapshotPath);

            // The server opt-in is supplied the ordinary way: the same command-line setting the
            // serving host already parses. Nothing below builds a routing request by hand.
            var routesJson = JsonSerializer.Serialize(new[]
            {
                new
                {
                    scenarioId = router.ScenarioId,
                    profiles = new[]
                    {
                        new
                        {
                            profile = other.Manifest.DomainTag,
                            scenarioId = other.ScenarioId,
                            modelKind = KnnDomainModelFactory.ModelKind,
                            featureSchema = TransformerKnnStoredStateCodec.OriginalTextFeatureSchema
                        },
                        new
                        {
                            profile = specialist.Manifest.DomainTag,
                            scenarioId = specialist.ScenarioId,
                            modelKind = KnnDomainModelFactory.ModelKind,
                            featureSchema = TransformerKnnStoredStateCodec.OriginalTextFeatureSchema
                        }
                    }
                }
            }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var configuration = CapabilityServingHostConfiguration.ResolveRequired(
                [CapabilityServingHostConfiguration.StateRootArgumentName, root,
                 CapabilityServingHostConfiguration.ProfileRoutesArgumentName, routesJson],
                _ => null);
            Assert.NotNull(configuration.ProfileRoutes);
            Assert.Single(configuration.ProfileRoutes!);
            Assert.Equal(2, configuration.ProfileRoutes![0].Profiles.Count);
            Assert.Equal(specialist.Manifest.DomainTag, configuration.ProfileRoutes[0].Profiles[1].Profile);

            // Negative branches on the product path, all before any native Train.
            Assert.Equal(CapabilityServingCompositionRoot.ContinuationPreconditionRequiredErrorCode,
                CapabilityServingCompositionRoot.OpenOrdinaryContinuationSession(
                    configuration, null!, specialist.AdmissionAuthority, specialist.ReplayVerificationCapability).ErrorCode);
            var unauthorized = configuration with
            {
                ProfileRoutes = [configuration.ProfileRoutes![0] with { ScenarioId = "scenario-not-authorized" }]
            };
            Assert.Equal(CapabilityServingCompositionRoot.RouteConfigurationInvalidErrorCode,
                OpenProvided(unauthorized, specialist).ErrorCode);
            var unboundProfileScenario = configuration with
            {
                ProfileRoutes = [configuration.ProfileRoutes[0] with
                    { Profiles = [configuration.ProfileRoutes[0].Profiles[0] with { ScenarioId = "specialist-not-authorized" }] }]
            };
            Assert.Equal(CapabilityServingCompositionRoot.RouteConfigurationInvalidErrorCode,
                OpenProvided(unboundProfileScenario, specialist).ErrorCode);
            var reservedProfile = configuration with
            {
                ProfileRoutes = [configuration.ProfileRoutes[0] with
                    { Profiles = [configuration.ProfileRoutes[0].Profiles[0] with { Profile = "ROUTER" }] }]
            };
            Assert.Equal(CapabilityServingCompositionRoot.RouteConfigurationInvalidErrorCode,
                OpenProvided(reservedProfile, specialist).ErrorCode);
            var crossedDomain = configuration with
            {
                ProfileRoutes = [configuration.ProfileRoutes[0] with
                    { Profiles = [configuration.ProfileRoutes[0].Profiles[1] with { ScenarioId = other.ScenarioId }] }]
            };
            Assert.Equal(CapabilityServingCompositionRoot.RouteConfigurationInvalidErrorCode,
                OpenProvided(crossedDomain, specialist).ErrorCode);
            var twoRoutes = configuration with
            {
                ProfileRoutes = [configuration.ProfileRoutes[0], configuration.ProfileRoutes[0]]
            };
            Assert.Equal(CapabilityServingCompositionRoot.SingleRouteRequiredErrorCode,
                OpenProvided(twoRoutes, specialist).ErrorCode);

            // Without the setting the previous line opens as before: no refusal, no routed address.
            var legacy = OpenProvided(configuration with { ProfileRoutes = null }, specialist);
            Assert.True(legacy.IsSuccess, legacy.ErrorCode + ": " + legacy.ErrorMessage);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.PreconditionRequiredErrorCode,
                legacy.Value!.ShownAnswerConfirmation!.SelectProfileRoutedOwner("anything").ErrorCode);
            Assert.Equal(0, trains);

            // The product supplier opens the ordinary session already carrying the learned routing.
            var opened = OpenProvided(configuration, specialist);
            Assert.True(opened.IsSuccess, opened.ErrorCode + ": " + opened.ErrorMessage);
            var session = opened.Value!;
            var application = session.ShownAnswerConfirmation!;
            var owner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(specialist.Manifest.UnitId).Value!.Unit);
            var ownerRuntime = owner.GetServingRuntime();
            var otherOwner = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(other.Manifest.UnitId).Value!.Unit);

            // The familiar request carries the owner's own saved question under its trained wrapper.
            var lesson = specialist.Manifest.KnnExamples!.Single(row => row.ExampleId == "S01");
            var neighbor = specialist.Manifest.KnnExamples.Single(row => row.ExampleId == "S03");
            var request = "Продолжи код C# следующим ключевым словом: " + lesson.TrainingText;

            // The address comes from the product application of the session the provider opened.
            var selected = application.SelectProfileRoutedOwner(request);
            Assert.True(selected.IsSuccess, selected.ErrorCode + ": " + selected.ErrorMessage);
            Assert.Same(owner, selected.Value!.SelectedUnit);
            Assert.NotSame(otherOwner, selected.Value.SelectedUnit);
            Assert.Equal(specialist.Manifest.DomainTag, selected.Value.DomainTag);
            Assert.Equal(specialist.Manifest.UnitId, selected.Value.UnitId);
            Assert.Equal(specialist.Manifest.UnitRole, selected.Value.UnitRole);
            Assert.Equal(lesson.TrainingText, selected.Value.DomainPayload);
            Assert.True(selected.Value.Decision.CanSelect);

            // Before: the selected owner answers the familiar request through the ordinary flow.
            var ledger = Assert.IsType<KnnAnsweredDeliveryLedger<string>>(application.Ledger);
            var before = await ReadProviderFlowDelivery(session, specialist.Manifest, selected.Value.DomainPayload);
            var deliveryId = before.Metrics["answered_delivery_id"];
            var delivered = ledger.FindDelivery("profile-route-provider", deliveryId);
            Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
            Assert.Equal(lesson.OutputText, delivered.Value!.UnitAnswer);
            Assert.Same(selected.Value.SelectedUnit, delivered.Value.SelectedUnit);
            var neighborBefore = await ReadProviderFlowDelivery(session, specialist.Manifest, neighbor.TrainingText);
            Assert.StartsWith(neighbor.OutputText, neighborBefore.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(0, trains);

            // One correction through the ordinary confirmation: one native retrieval rebuild.
            allowCorrection = true;
            OperationResult<AddressedCorrectionReceipt> corrected;
            try
            {
                corrected = await application.ConfirmShownAnswerAsync("profile-route-provider", deliveryId,
                    "route-provider-correction", "S01", "throw");
            }
            finally { allowCorrection = false; }
            Assert.True(corrected.IsSuccess, corrected.ErrorCode + ": " + corrected.ErrorMessage);
            Assert.Equal(specialist.Manifest.UnitId, corrected.Value!.UnitId);
            Assert.Equal(1, trains);

            // The continued owner keeps its kind, model, tokenizer, representation and functions.
            var current = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                session.Units.ResolveLatestById<string, string>(specialist.Manifest.UnitId).Value!.Unit);
            Assert.Equal(TransformerKnnStoredStateCodec.OriginalTextFeatureSchema, current.FeatureSchema);
            Assert.Same(owner.AdmittedCandidatePrinciples, current.AdmittedCandidatePrinciples);
            Assert.Same(ownerRuntime.Model, current.GetServingRuntime().Model);
            Assert.Same(ownerRuntime.Tokenizer, current.GetServingRuntime().Tokenizer);

            // After: the same request reads the corrected answer; the neighbour row is unchanged.
            var after = await ReadProviderFlowDelivery(session, specialist.Manifest, selected.Value.DomainPayload);
            var neighborAfter = await ReadProviderFlowDelivery(session, specialist.Manifest, neighbor.TrainingText);
            Assert.StartsWith("throw", after.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborAfter.FinalHumanResult);

            // The transfer touches saving, so the corrected answer is read after a normal load that
            // the SAME product supplier performs again from the same authorized configuration.
            Assert.True(session.SaveSnapshot(2).IsSuccess);
            // The exact saved registry the second open reads back is kept as evidence, so the receipt
            // can show which state the product supplier admitted on the reopen.
            File.Copy(snapshotPath, Path.Combine(evidence, "snapshot-after-save.json"), overwrite: true);
            var reopened = OpenProvided(configuration, specialist);
            Assert.True(reopened.IsSuccess, reopened.ErrorCode + ": " + reopened.ErrorMessage);
            var fresh = Assert.IsType<TransformerEmbeddingKnnLogicalUnit<string>>(
                reopened.Value!.Units.ResolveLatestById<string, string>(specialist.Manifest.UnitId).Value!.Unit);
            Assert.NotSame(current, fresh);
            var reselected = reopened.Value.ShownAnswerConfirmation!.SelectProfileRoutedOwner(request);
            Assert.True(reselected.IsSuccess, reselected.ErrorCode + ": " + reselected.ErrorMessage);
            Assert.Same(fresh, reselected.Value!.SelectedUnit);
            var restored = await ReadProviderFlowDelivery(reopened.Value, specialist.Manifest,
                reselected.Value.DomainPayload);
            var neighborRestored = await ReadProviderFlowDelivery(reopened.Value, specialist.Manifest,
                neighbor.TrainingText);
            Assert.StartsWith("throw", restored.FinalHumanResult, StringComparison.Ordinal);
            Assert.Equal(neighborBefore.FinalHumanResult, neighborRestored.FinalHumanResult);
            Assert.Equal(1, trains);

            File.WriteAllText(Path.Combine(evidence, "route-provider-readouts.json"), JsonSerializer.Serialize(new
            {
                providerEntrypoint = "ProductHost.CapabilityServing.CapabilityServingCompositionRoot.OpenOrdinaryContinuationSession",
                settingName = CapabilityServingHostConfiguration.ProfileRoutesArgumentName,
                routingRequestBuiltByTest = false,
                request,
                payload = selected.Value.DomainPayload,
                selectedProfile = selected.Value.Decision.TopProfile,
                selectedScore = selected.Value.Decision.TopScore,
                selectedMargin = selected.Value.Decision.Margin,
                selectedUnitId = selected.Value.UnitId,
                namedProfileTargets = configuration.ProfileRoutes[0].Profiles.Count,
                selectedTargetIndexInSetting = 1,
                otherAuthorizedOwnerUnitId = other.Manifest.UnitId,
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

    // Three refusals the product supplier owes BEFORE any native training, each with a NAMED code.
    //
    // Checked transition only: a defective or ambiguous precondition (no saved registry at all, a
    // registry with no signed capabilities, two authorized capabilities carrying the SAME domain
    // tag) must become a named refusal on the product path, never an empty code, never an
    // exception and never a lesson delivered to the wrong owner.
    // No Timeout here: xUnit supports it only on async tests, and this acceptance is synchronous
    // because every branch refuses before any awaited work.
    [Fact]
    public void ProfileRouteProvider_RefusesAbsentRegistryBrokenRegistryAndAmbiguousDomainTag()
    {
        var repository = ProfileRepository();
        var evidence = Environment.GetEnvironmentVariable("Q12_ROUTE_PROVIDER_EVIDENCE_ROOT")
            ?? Path.Combine(repository, "qa-results/q12-route-provider-20261208-a1");
        Directory.CreateDirectory(evidence);
        var root = Path.Combine(ProductHostFixture.SandboxRoot(evidence),
            "refusals-" + Guid.NewGuid().ToString("N"));
        // Nothing in this acceptance may train: every branch refuses before the native writer.
        TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = () =>
            throw new InvalidOperationException("Refusal branches must not train.");
        try
        {
            var routerRoot = PrepareProfileRouter(repository,
                Environment.GetEnvironmentVariable("Q12_PROFILE_ROUTING_EVIDENCE_ROOT")
                    ?? Path.Combine(repository, "qa-results/q12-profile-routing-20261207-a1"));
            ProductHostFixture.PrepareProfileDirectory(root);
            var checkpoints = Path.Combine(root, "checkpoints");
            ProductHostFixture.PrepareProfileDirectory(checkpoints);

            // The real owner, a DECOY carrying the SAME domain tag with its own signed identity,
            // and the router. The decoy is what makes the intra-domain hole observable: the
            // trained label "CS" cannot tell the two apart.
            using var specialist = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "CS"), frozenProfile: "CS");
            var authority = Assert.IsType<ServerOwnedLegalTrainingTeacherAdmissionAuthority>(
                specialist.AdmissionAuthority);
            using var decoy = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "CS-DECOY"), frozenProfile: "CS",
                sharedAuthority: authority, unitRegistrationOrder: 1002, identitySuffix: "CS-DECOY");
            using var router = ProductHostFixture.Create(
                frozenStateRoot: Path.Combine(checkpoints, "ROUTER"), frozenProfile: "ROUTER",
                preparedRouterRoot: routerRoot, sharedAuthority: authority, unitRegistrationOrder: 1004);
            Assert.Equal(specialist.Manifest.DomainTag, decoy.Manifest.DomainTag);
            Assert.NotEqual(specialist.ScenarioId, decoy.ScenarioId);
            foreach (var fixture in new[] { specialist, decoy, router })
                Assert.True(TeachingRegistryPersistence.SaveGeneratedCapabilityManifest(fixture.Manifest,
                    Path.Combine(fixture.CheckpointRoot,
                        TeachingRegistryPersistence.GeneratedCapabilityManifestFileName)).IsSuccess);
            var snapshot = WithExactBindings(TeachingRegistryPersistence.Load(specialist.SnapshotPath).Value!,
                specialist.Manifest, decoy.Manifest, router.Manifest) with
            {
                CheckpointPaths = new[] { specialist.Manifest, decoy.Manifest, router.Manifest }
                    .SelectMany(row => new[] { row.PolicyCheckpointPath, row.TokenizerPath }).ToArray()
            };
            var snapshotPath = Path.Combine(root, CapabilityServingHostConfiguration.SnapshotFileName);

            // Branch 1: the registry file exists but holds no prior state at all. The ordinary
            // parser already demands an existing snapshot file, so the reachable form of "no
            // prior state" is a file that deserializes to null - the loader answers SUCCESS with
            // a null value, and a successful result carries an EMPTY message and code. Carrying
            // that result over as a refusal would therefore produce a refusal with NO NAME.
            var absent = Path.Combine(root, "absent");
            ProductHostFixture.PrepareProfileDirectory(absent);
            ProductHostFixture.PrepareProfileDirectory(
                Path.Combine(absent, CapabilityServingHostConfiguration.CheckpointDirectoryName));
            var absentSnapshot = Path.Combine(absent, CapabilityServingHostConfiguration.SnapshotFileName);
            File.WriteAllText(absentSnapshot, "null");
            ProductHostFixture.SecureFixtureFile(absentSnapshot);
            var loadedNothing = TeachingRegistryPersistence.Load(absentSnapshot);
            Assert.True(loadedNothing.IsSuccess);
            Assert.Null(loadedNothing.Value);
            Assert.Equal(string.Empty, loadedNothing.ErrorCode);
            var absentConfiguration = Configure(absent, Routes(router, Target(specialist)));
            var absentResult = OpenProvided(absentConfiguration, specialist);
            Assert.False(absentResult.IsSuccess);
            Assert.NotEqual(string.Empty, absentResult.ErrorCode);
            Assert.NotEqual(string.Empty, absentResult.ErrorMessage);
            Assert.Equal(CapabilityServingCompositionRoot.ContinuationPreconditionRequiredErrorCode,
                absentResult.ErrorCode);

            // Branch 2: a saved registry with no signed capability at all. The supplier uses only
            // the shared admission, so the precondition has to live THERE or the loop would throw.
            Assert.True(TeachingRegistryPersistence.Save(snapshot with
            {
                GeneratedCapabilities = Array.Empty<GeneratedCapabilityCheckpointManifest>()
            }, snapshotPath).IsSuccess);
            ProductHostFixture.SecureFixtureFile(snapshotPath);
            var brokenResult = OpenProvided(Configure(root, Routes(router, Target(specialist))), specialist);
            Assert.False(brokenResult.IsSuccess);
            Assert.Equal("CAPABILITY_SERVING_SNAPSHOT_INVALID", brokenResult.ErrorCode);

            // Branch 3: the ambiguous domain tag, reached THROUGH the supplier. Two signed
            // capabilities carry "CS", so the trained label addresses neither unambiguously. The
            // refusal now arrives from the seam that addresses the owner, not from the supplier:
            // the supplier's own check is narrower on purpose (it only proves the setting agrees
            // with the signed manifest), and the uniqueness rule lives where BOTH product callers
            // of the routing build pass through it.
            Assert.True(TeachingRegistryPersistence.Save(snapshot, snapshotPath).IsSuccess);
            ProductHostFixture.SecureFixtureFile(snapshotPath);
            foreach (var pointed in new[] { Target(decoy), Target(specialist) })
            {
                var ambiguous = OpenProvided(Configure(root, Routes(router, pointed)), specialist);

                // If the product ever admits this snapshot, the owner addressed must still be the
                // REAL one. This is the assertion that catches a wrong address rather than a wrong
                // code, so it stands BEFORE the refusal check.
                if (ambiguous.IsSuccess)
                {
                    var real = ambiguous.Value!.Units
                        .ResolveLatestById<string, string>(specialist.Manifest.UnitId).Value!.Unit;
                    var lesson = specialist.Manifest.KnnExamples!.Single(row => row.ExampleId == "S01");
                    var addressed = ambiguous.Value.ShownAnswerConfirmation!.SelectProfileRoutedOwner(
                        "Продолжи код C# следующим ключевым словом: " + lesson.TrainingText);
                    Assert.True(addressed.IsSuccess, addressed.ErrorCode + ": " + addressed.ErrorMessage);
                    // Object identity first: it is the strongest statement about WHO was addressed.
                    Assert.Same(real, addressed.Value!.SelectedUnit);
                    Assert.Equal(specialist.Manifest.UnitId, addressed.Value.UnitId);
                }
                Assert.False(ambiguous.IsSuccess);
                Assert.Equal(KnnProfileRoutedOwnerContinuation.ProfileDomainAmbiguousErrorCode,
                    ambiguous.ErrorCode);
            }

            // Branch 4: the SAME class at the seam that addresses the owner, through the OTHER
            // product caller. The previous slice's entry takes the routing request directly, so
            // the uniqueness rule has to hold there too - and this request names the REAL owner
            // with a valid pair: it is refused because the domain tag itself is ambiguous.
            var seamConfiguration = Configure(root, Routes(router, Target(specialist)));
            var seamRequest = new KnnProfileRouteRequest(router.ScenarioId,
                [new KnnProfileRouteTarget(specialist.Manifest.DomainTag, specialist.ScenarioId,
                    KnnDomainModelFactory.ModelKind,
                    TransformerKnnStoredStateCodec.OriginalTextFeatureSchema)]);
            var seam = TeachingSessionBuilder.OpenWithProfileRouting(new FrozenContractStorage(),
                snapshot.BundleId, seamConfiguration.CheckpointRoot, snapshotPath,
                specialist.AdmissionAuthority, specialist.ReplayVerificationCapability, seamRequest);
            Assert.False(seam.IsSuccess);
            Assert.Equal(KnnProfileRoutedOwnerContinuation.ProfileDomainAmbiguousErrorCode,
                seam.ErrorCode);

            File.WriteAllText(Path.Combine(evidence, "route-provider-refusals.json"), JsonSerializer.Serialize(new
            {
                absentRegistry = new { absentResult.ErrorCode, absentResult.ErrorMessage },
                brokenRegistry = brokenResult.ErrorCode,
                ambiguousDomainTagThroughSupplier = KnnProfileRoutedOwnerContinuation.ProfileDomainAmbiguousErrorCode,
                ambiguousDomainTagAtTheSeam = seam.ErrorCode,
                seamCallerBuiltTheRequestDirectly = true,
                realOwnerUnitId = specialist.Manifest.UnitId,
                decoyOwnerUnitId = decoy.Manifest.UnitId,
                sharedDomainTag = specialist.Manifest.DomainTag,
                trains = 0
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            TransformerEmbeddingKnnLogicalUnit<string>.RetrievalMemoryTrainObserverForTesting = null;
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    // One route of the setting: the router scenario and the owners it may address.
    private static CapabilityServingProfileRouteConfiguration[] Routes(
        ProductHostFixture router, params CapabilityServingProfileTarget[] targets)
        => [new(router.ScenarioId, targets)];

    // The configuration is resolved the ordinary way, through the host's own parser.
    private static CapabilityServingHostConfiguration Configure(
        string stateRoot, CapabilityServingProfileRouteConfiguration[] routes)
        => CapabilityServingHostConfiguration.ResolveRequired(
            [CapabilityServingHostConfiguration.StateRootArgumentName, stateRoot], _ => null)
            with { ProfileRoutes = routes };

    // The product entry point under test. The routing request is built inside it, not here.
    private static OperationResult<TeachingSession> OpenProvided(
        CapabilityServingHostConfiguration configuration, ProductHostFixture fixture)
        => CapabilityServingCompositionRoot.OpenOrdinaryContinuationSession(
            configuration, new FrozenContractStorage(), fixture.AdmissionAuthority,
            fixture.ReplayVerificationCapability);

    // Ordinary registry factory and flow record the exact input and real answer in the session ledger.
    private static async Task<LogicalFlowResult> ReadProviderFlowDelivery(TeachingSession session,
        GeneratedCapabilityCheckpointManifest manifest, string input)
    {
        // Resolve by the specialist's own scenario: two saved capabilities share one sub-phase.
        var binding = session.Flows.ResolveBindingByScenario(manifest.ScenarioId,
            new LogicalFlowFactoryRequest("profile-route-provider", new LogicalExecutionFlags(), session.Units,
                new Dictionary<string, object>(), session.Topology));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);
        var flow = Assert.IsType<GeneratedCapabilityFlow>(binding.Value!.Flow);
        var result = await flow.ExecuteAsync(new LogicalFlowRequest<string>("profile-route-provider",
            manifest.FlowId, manifest.ScenarioId, input, new LogicalExecutionFlags(),
            new Dictionary<string, object> { ["predicate_ids"] = new[] { "SAVED_MEMORY" } }));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("True", result.Value!.Metrics["answered_delivery_recorded"]);
        return result.Value;
    }
}
