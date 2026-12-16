// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ExperimentsV2.LogicalFlow;

// This object keeps one cumulative teaching session open across a whole bundle.
public sealed class TeachingSession
{
    public TeachingSession(
        LogicalOrchestratorAssistant assistant,
        InMemoryLogicalTopologyRegistry topology,
        InMemoryLogicalFlowRegistry flows,
        InMemoryLogicalUnitRegistry units,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        // Application point for confirming a shown answer. The parameter stands last and is
        // optional, so not one former caller of this constructor breaks.
        // On the read-only serving paths there is no application point at all, and there the value
        // stays null: the product's behaviour on those paths does not change by a single object.
        AnsweredDeliveryCorrectionApplication<string>? shownAnswerConfirmation = null)
    {
        Assistant = assistant;
        Topology = topology;
        Flows = flows;
        Units = units;
        BundleId = bundleId;
        CheckpointRoot = checkpointRoot;
        SnapshotPath = snapshotPath;
        // The very same application point is stored on the session: the confirmation must go through the
        // same output ledger object that the registry restoration and the trainer received.
        ShownAnswerConfirmation = shownAnswerConfirmation;
    }

    public LogicalOrchestratorAssistant Assistant { get; }
    public InMemoryLogicalTopologyRegistry Topology { get; }
    public InMemoryLogicalFlowRegistry Flows { get; }
    public InMemoryLogicalUnitRegistry Units { get; }
    public string BundleId { get; }
    public string CheckpointRoot { get; }
    public string SnapshotPath { get; }

    // Confirmation of the answer shown to the user: through this application point the caller
    // brings the correcting lesson exactly to the unit that produced the answer. The value is null on
    // the read-only serving paths, where capability training is not enabled.
    public AnsweredDeliveryCorrectionApplication<string>? ShownAnswerConfirmation { get; }

    // Save the current live registries after one row completes.
    public OperationResult<string> SaveSnapshot(int rowIndex)
    {
        var snapshot = TeachingRegistryPersistence.Capture(BundleId, rowIndex, Units, Flows, CheckpointRoot);
        if (!snapshot.IsSuccess)
            return OperationResult<string>.Fail(snapshot.ErrorMessage, snapshot.ErrorCode);

        return TeachingRegistryPersistence.Save(snapshot.Value!, SnapshotPath);
    }
}

// This builder creates teaching sessions that load prior learned registry state before the next row.
public static class TeachingSessionBuilder
{
    public static OperationResult<TeachingSession> Open(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath)
        => OpenCore(
            storage,
            bundleId,
            checkpointRoot,
            snapshotPath,
            enableCapabilityTraining: true,
            preloadedSnapshot: null,
            heldArtifacts: null,
            admissionAuthority: null,
            replayVerificationCapability: null);

    public static OperationResult<TeachingSession> Open(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        ILogicalCapabilityTrainingAdmissionAuthority admissionAuthority)
        => admissionAuthority is null
            ? OperationResult<TeachingSession>.Fail(
                "Logical capability training admission authority is required.",
                DefaultLogicalCapabilityTrainer.AdmissionAuthorityRequiredErrorCode)
            : OpenCore(
                storage,
                bundleId,
                checkpointRoot,
                snapshotPath,
                enableCapabilityTraining: true,
                preloadedSnapshot: null,
                heldArtifacts: null,
                admissionAuthority: admissionAuthority,
                replayVerificationCapability: null);

    public static OperationResult<TeachingSession> Open(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        ILogicalCapabilityTrainingAdmissionAuthority admissionAuthority,
        LogicalCapabilityReplayVerificationCapability
            replayVerificationCapability,
        LogicalCapabilityRetrievalInputRepresentation? retrievalInputRepresentation = null)
        => admissionAuthority is null
            ? OperationResult<TeachingSession>.Fail(
                "Logical capability training admission authority is required.",
                DefaultLogicalCapabilityTrainer.AdmissionAuthorityRequiredErrorCode)
            : replayVerificationCapability is null
                ? OperationResult<TeachingSession>.Fail(
                    "A server-issued replay verification capability is required.",
                    LogicalCapabilityReplayVerificationCapability.RequiredErrorCode)
                : OpenCore(
                    storage,
                    bundleId,
                    checkpointRoot,
                    snapshotPath,
                    enableCapabilityTraining: true,
                    preloadedSnapshot: null,
                    heldArtifacts: null,
                    admissionAuthority,
                    replayVerificationCapability,
                    retrievalInputRepresentation);

    // Open a persisted capability registry for serving without installing any capability trainer.
    public static OperationResult<TeachingSession> OpenReadOnlyServing(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath)
        => OpenCore(
            storage,
            bundleId,
            checkpointRoot,
            snapshotPath,
            enableCapabilityTraining: false,
            preloadedSnapshot: null,
            heldArtifacts: null,
            admissionAuthority: null,
            replayVerificationCapability: null);

    public static OperationResult<TeachingSession> OpenReadOnlyServing(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        LogicalCapabilityReplayVerificationCapability
            replayVerificationCapability)
        => replayVerificationCapability is null
            ? OperationResult<TeachingSession>.Fail(
                "A server-issued replay verification capability is required.",
                LogicalCapabilityReplayVerificationCapability.RequiredErrorCode)
            : OpenCore(
                storage,
                bundleId,
                checkpointRoot,
                snapshotPath,
                enableCapabilityTraining: false,
                preloadedSnapshot: null,
                heldArtifacts: null,
                admissionAuthority: null,
                replayVerificationCapability);

    // Serving can validate and restore the exact same in-memory snapshot object
    // obtained from one held, bounded file handle.
    public static OperationResult<TeachingSession> OpenReadOnlyServing(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        TeachingRegistrySnapshot snapshot)
        => snapshot is null
            ? OperationResult<TeachingSession>.Fail(
                "Snapshot is required.",
                "SNAPSHOT_REQUIRED")
            : OpenCore(
                storage,
                bundleId,
                checkpointRoot,
                snapshotPath,
                enableCapabilityTraining: false,
                preloadedSnapshot: snapshot,
                heldArtifacts: null,
                admissionAuthority: null,
                replayVerificationCapability: null);

    public static OperationResult<TeachingSession> OpenReadOnlyServing(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        TeachingRegistrySnapshot snapshot,
        LogicalCapabilityReplayVerificationCapability
            replayVerificationCapability)
        => snapshot is null
            ? OperationResult<TeachingSession>.Fail(
                "Snapshot is required.",
                "SNAPSHOT_REQUIRED")
            : replayVerificationCapability is null
                ? OperationResult<TeachingSession>.Fail(
                    "A server-issued replay verification capability is required.",
                    LogicalCapabilityReplayVerificationCapability.RequiredErrorCode)
                : OpenCore(
                    storage,
                    bundleId,
                    checkpointRoot,
                    snapshotPath,
                    enableCapabilityTraining: false,
                    preloadedSnapshot: snapshot,
                    heldArtifacts: null,
                    admissionAuthority: null,
                    replayVerificationCapability);

    public static OperationResult<TeachingSession> OpenReadOnlyServing(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        TeachingRegistrySnapshot snapshot,
        IReadOnlyDictionary<string, TeachingRegistryArtifactSource> heldArtifacts)
        => snapshot is null
            ? OperationResult<TeachingSession>.Fail(
                "Snapshot is required.",
                "SNAPSHOT_REQUIRED")
            : heldArtifacts is null
                ? OperationResult<TeachingSession>.Fail(
                    "Held artifacts are required.",
                    "HELD_ARTIFACTS_REQUIRED")
                : OpenCore(
                    storage,
                    bundleId,
                    checkpointRoot,
                    snapshotPath,
                    enableCapabilityTraining: false,
                    preloadedSnapshot: snapshot,
                    heldArtifacts,
                    admissionAuthority: null,
                    replayVerificationCapability: null);

    public static OperationResult<TeachingSession> OpenReadOnlyServing(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        TeachingRegistrySnapshot snapshot,
        IReadOnlyDictionary<string, TeachingRegistryArtifactSource> heldArtifacts,
        LogicalCapabilityReplayVerificationCapability
            replayVerificationCapability)
        => snapshot is null
            ? OperationResult<TeachingSession>.Fail(
                "Snapshot is required.",
                "SNAPSHOT_REQUIRED")
            : heldArtifacts is null
                ? OperationResult<TeachingSession>.Fail(
                    "Held artifacts are required.",
                    "HELD_ARTIFACTS_REQUIRED")
                : replayVerificationCapability is null
                    ? OperationResult<TeachingSession>.Fail(
                        "A server-issued replay verification capability is required.",
                        LogicalCapabilityReplayVerificationCapability.RequiredErrorCode)
                    : OpenCore(
                        storage,
                        bundleId,
                        checkpointRoot,
                        snapshotPath,
                        enableCapabilityTraining: false,
                        preloadedSnapshot: snapshot,
                        heldArtifacts,
                        admissionAuthority: null,
                        replayVerificationCapability);

    // An ordinary session with trained profile routing: the next lesson reaches the chosen unit.
    //
    // The former overloads do not change, so the old line stays as it was. The replay verification
    // capability is mandatory: a profile binding is not created without a verifier.
    public static OperationResult<TeachingSession> OpenWithProfileRouting(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        ILogicalCapabilityTrainingAdmissionAuthority admissionAuthority,
        LogicalCapabilityReplayVerificationCapability replayVerificationCapability,
        KnnProfileRouteRequest profileRoute,
        LogicalCapabilityRetrievalInputRepresentation? retrievalInputRepresentation = null)
        => admissionAuthority is null
            ? OperationResult<TeachingSession>.Fail(
                "Logical capability training admission authority is required.",
                DefaultLogicalCapabilityTrainer.AdmissionAuthorityRequiredErrorCode)
            : replayVerificationCapability is null
                ? OperationResult<TeachingSession>.Fail(
                    "A server-issued replay verification capability is required.",
                    LogicalCapabilityReplayVerificationCapability.RequiredErrorCode)
                : profileRoute is null
                    ? OperationResult<TeachingSession>.Fail(
                        "Обученная маршрутизация профиля обязательна для этого открытия.",
                        KnnProfileRoutedOwnerContinuation.RouteRequestInvalidErrorCode)
                    : OpenCore(
                        storage,
                        bundleId,
                        checkpointRoot,
                        snapshotPath,
                        enableCapabilityTraining: true,
                        preloadedSnapshot: null,
                        heldArtifacts: null,
                        admissionAuthority: admissionAuthority,
                        replayVerificationCapability: replayVerificationCapability,
                        retrievalInputRepresentation: retrievalInputRepresentation,
                        profileRoute: profileRoute);

    private static OperationResult<TeachingSession> OpenCore(
        ISessionStorage storage,
        string bundleId,
        string checkpointRoot,
        string snapshotPath,
        bool enableCapabilityTraining,
        TeachingRegistrySnapshot? preloadedSnapshot,
        IReadOnlyDictionary<string, TeachingRegistryArtifactSource>? heldArtifacts,
        ILogicalCapabilityTrainingAdmissionAuthority? admissionAuthority,
        LogicalCapabilityReplayVerificationCapability?
            replayVerificationCapability,
        LogicalCapabilityRetrievalInputRepresentation? retrievalInputRepresentation = null,
        // The trained profile routing of this session. Without it the line stays as it was (legacy).
        KnnProfileRouteRequest? profileRoute = null)
    {
        if (storage is null)
            return OperationResult<TeachingSession>.Fail("Session storage is required.", "STORAGE_REQUIRED");
        if (string.IsNullOrWhiteSpace(bundleId))
            return OperationResult<TeachingSession>.Fail("Bundle id is required.", "BUNDLE_ID_REQUIRED");
        if (string.IsNullOrWhiteSpace(checkpointRoot))
            return OperationResult<TeachingSession>.Fail("Checkpoint root is required.", "CHECKPOINT_ROOT_REQUIRED");
        if (string.IsNullOrWhiteSpace(snapshotPath))
            return OperationResult<TeachingSession>.Fail("Snapshot path is required.", "SNAPSHOT_PATH_REQUIRED");

        var topology = new InMemoryLogicalTopologyRegistry();
        var flows = new InMemoryLogicalFlowRegistry();
        var units = new InMemoryLogicalUnitRegistry();

        // EXACTLY ONE application point of addressed correction for the whole session. It owns exactly
        // one output ledger, and both recipients below receive this same ledger: the registry
        // restoration and the capability trainer. Two different ledgers would lose the output address:
        // the record of the shown answer would land in one ledger, while the confirmation would look for it in
        // the other and would answer with the refusal "the output is not remembered".
        AnsweredDeliveryCorrectionApplication<string>? shownAnswerConfirmation = null;
        // The application point is created ONLY when capability training is enabled: on the read-only
        // serving paths the product must not get a single new object or
        // a single new record, and its behaviour there stays exactly as it was.
        if (enableCapabilityTraining)
        {
            // Store of the owners' lessons: between trainings the active lesson set of
            // each owner lies here, because the native training of the nearest-neighbour block accepts
            // the set as a whole, and there is no way to append one lesson to an already trained block.
            var lessonStore = new KnnAddressedCorrectionLessonStore<string>();
            // The durable output marks live in a permanent subfolder of this session's checkpoint
            // root: the root already belongs to the product as its directory, so the marks share
            // its life cycle, and the product gets no new setting. Rejected: the system temporary
            // folder (it loses the marks between runs); a path inside the repository
            // (it would version working marks); a new constructor parameter (it would add
            // a configuration surface that the card did not ask for and would force edits to all
            // former callers).
            var journalRoot = Path.Combine(checkpointRoot, "answered-delivery-journal");
            // A narrow writer for the ordinary transformer-based owner. The general writer stays inside
            // the application point for the real nearest-neighbour block.
            // The live provider of this opening is passed to the writer. The seal of completed training is not saved.
            var transformerOwnerWriter = new TransformerEmbeddingKnnAddressedCorrectionWriter(
                units,
                flows,
                admissionAuthority);
            // The application point assembles the owner directory, both writers and one output
            // ledger around the unit registry of this same session.
            shownAnswerConfirmation = new AnsweredDeliveryCorrectionApplication<string>(
                units,
                lessonStore,
                journalRoot,
                transformerOwnerWriter);
        }

        var baseFlows = RegisterBaseFlows(flows);
        if (!baseFlows.IsSuccess)
            return OperationResult<TeachingSession>.Fail(baseFlows.ErrorMessage, baseFlows.ErrorCode);

        var seed = DevelopmentLifecycleTopologySeeder.Seed(topology, flows, LogicalOrchestratorAssistant.DefaultFlowVersion);
        if (!seed.IsSuccess)
            return OperationResult<TeachingSession>.Fail(seed.ErrorMessage, seed.ErrorCode);

        TeachingRegistrySnapshot? snapshot;
        if (preloadedSnapshot is null)
        {
            var loadedSnapshot = TeachingRegistryPersistence.Load(snapshotPath);
            if (!loadedSnapshot.IsSuccess)
            {
                return OperationResult<TeachingSession>.Fail(
                    loadedSnapshot.ErrorMessage,
                    loadedSnapshot.ErrorCode);
            }
            snapshot = loadedSnapshot.Value;
        }
        else
        {
            snapshot = preloadedSnapshot;
        }

        if (snapshot is not null)
        {
            var load = heldArtifacts is null
                ? replayVerificationCapability is null
                    ? TeachingRegistryPersistence.LoadIntoRegistries(
                        snapshot,
                        topology,
                        units,
                        flows,
                        // The same single session ledger: the restored flow factory
                        // remembers the chosen recipient, and a future confirmation finds it.
                        deliveryLedger: shownAnswerConfirmation?.Ledger,
                        // The same narrow writer: the restored owner is admitted together with the corpus.
                        transformerOwnerWriter: shownAnswerConfirmation?.TransformerOwnerWriter)
                    : TeachingRegistryPersistence.LoadIntoRegistries(
                        snapshot,
                        topology,
                        units,
                        flows,
                        // The same single session ledger on the replay verification path as well.
                        // The ledger goes BEFORE the replay verification capability, because the capability must
                        // remain the last parameter: its position is a protection against substituting
                        // a fake verifier.
                        shownAnswerConfirmation?.Ledger,
                        shownAnswerConfirmation?.TransformerOwnerWriter,
                        replayVerificationCapability)
                : replayVerificationCapability is null
                    ? TeachingRegistryPersistence
                        .LoadIntoRegistriesFromHeldArtifacts(
                            snapshot,
                            topology,
                            units,
                            flows,
                            heldArtifacts,
                            shownAnswerConfirmation?.TransformerOwnerWriter)
                    : TeachingRegistryPersistence
                        .LoadIntoRegistriesFromHeldArtifacts(
                            snapshot,
                            topology,
                            units,
                            flows,
                            heldArtifacts,
                            shownAnswerConfirmation?.TransformerOwnerWriter,
                            replayVerificationCapability);
            if (!load.IsSuccess)
                return OperationResult<TeachingSession>.Fail(load.ErrorMessage, load.ErrorCode);

            // Trained routing is assembled AFTER restoration: the profile bindings must
            // stand on top of the owner objects that exactly this session restored.
            // An ordinary output compares the object by reference, so a foreign table will not become an address.
            // Without a routing request and without capability training enabled this seam is silent,
            // and the behaviour of the former line does not change.
            if (profileRoute is not null && shownAnswerConfirmation is not null)
            {
                // The same verified binding factory as in serving; there is no second loader.
                var routed = KnnProfileRoutedOwnerContinuation.Build(
                    profileRoute,
                    snapshot,
                    units,
                    replayVerificationCapability);
                if (!routed.IsSuccess || routed.Value is null)
                    return routed.MapError<TeachingSession>();

                // The wiring happens once: the output ledger is not rebuilt by it.
                var attached = shownAnswerConfirmation.AttachProfileRoutedContinuation(routed.Value);
                if (!attached.IsSuccess)
                    return OperationResult<TeachingSession>.Fail(attached.ErrorMessage, attached.ErrorCode);
            }
        }

        var promptCompiler = new PromptRoutingInputCompilerUnit();
        var router = new SubPhaseRouterUnit(topology);
        var multiRouter = new MultiSubPhaseRouterUnit(topology, router);
        ILogicalCapabilityTrainer? capabilityTrainer = enableCapabilityTraining
            ? new DefaultLogicalCapabilityTrainer(
                checkpointRoot,
                admissionAuthority: admissionAuthority,
                // The same single session ledger as for the restoration above: the ordinary output
                // point remembers the chosen unit and the shown answer in it, so
                // the confirmation carries the lesson exactly to this recipient.
                deliveryLedger: shownAnswerConfirmation?.Ledger,
                // The same narrow writer as for the restoration: creation admits the owner after registration.
                transformerOwnerWriter: shownAnswerConfirmation?.TransformerOwnerWriter,
                retrievalInputRepresentation: retrievalInputRepresentation,
                replayVerificationCapability: replayVerificationCapability)
            : null;
        var orchestrator = new AdaptiveLogicalOrchestrator(
            topology,
            promptCompiler,
            router,
            flows,
            units,
            multiRouter,
            capabilityTrainer: capabilityTrainer);

        var topologyMutationFlow = new TopologyMutationFlow(
            new AddDomainTopologyMutationUnit(topology),
            new AddPhaseTopologyMutationUnit(topology),
            new AddSubPhaseTopologyMutationUnit(topology),
            new AddTransitionTopologyMutationUnit(topology));

        var assistant = new LogicalOrchestratorAssistant(
            storage,
            orchestrator,
            topologyMutationFlow: topologyMutationFlow);

        return OperationResult<TeachingSession>.Ok(new TeachingSession(
            assistant,
            topology,
            flows,
            units,
            bundleId.Trim(),
            checkpointRoot,
            snapshotPath,
            // The same application point goes to the session: the confirmation of a shown answer must
            // use the output ledger that both recipients above have already received.
            shownAnswerConfirmation));
    }

    private static OperationResult<bool> RegisterBaseFlows(InMemoryLogicalFlowRegistry flows)
    {
        var t34 = flows.Register(
            T34LogicalFlowAdapter.FlowId,
            T34LogicalFlowAdapter.ScenarioId,
            LogicalOrchestratorAssistant.DefaultFlowVersion,
            new T34LogicalFlowAdapter());
        if (!t34.IsSuccess)
            return OperationResult<bool>.Fail(t34.ErrorMessage, t34.ErrorCode);

        var security = flows.RegisterFactory(
            SecurityVerification34FlowAdapter.FlowId,
            SecurityVerification34FlowAdapter.ScenarioId,
            LogicalOrchestratorAssistant.DefaultFlowVersion,
            "3",
            "3.4",
            "security-verification",
            ["security-and-authorization-model"],
            new SecurityVerification34FlowFactory());
        if (!security.IsSuccess)
            return OperationResult<bool>.Fail(security.ErrorMessage, security.ErrorCode);

        return OperationResult<bool>.Ok(true);
    }
}
