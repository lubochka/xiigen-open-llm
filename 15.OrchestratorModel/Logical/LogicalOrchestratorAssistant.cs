// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using System.Collections.ObjectModel;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DesignConversionDomain;
using ExperimentsV2.LogicalFlow;
using ProjectWikiDomain;
using SemanticCompilerAdapter;
using TranslationDomain; // TranslationRoutingFlow — Direction 1 of parallel training (A-LM-04)

// This record is the runtime-facing answer returned by the logical orchestrator assistant.
public sealed record LogicalAssistantRunResult(
    string ScenarioId,
    string SelectedFlowId,
    string OverallVerdict,
    string FinalHumanResult,
    LogicalExecutionFlags AppliedFlags,
    IReadOnlyDictionary<string, string> Metrics,
    string[] EvidenceIds,
    // Identifier of the translator output that was shown; empty where there was none.
    // There is deliberately NO default value: omitting the field must break the build, not lose it.
    string? ShownDeliveryId);

// This service is the first production-adjacent wrapper around the logical orchestrator.
public sealed class LogicalOrchestratorAssistant : BaseService
{
    private const string EdgeAuthorityPreloadRequiredCode =
        "DYNAMIC_GRAPH_EDGE_AUTHORITY_PRELOAD_REQUIRED";
    private const string EdgeAuthorityPreloadSnapshotFailedCode =
        "DYNAMIC_GRAPH_EDGE_AUTHORITY_PRELOAD_SNAPSHOT_FAILED";
    private const string EdgeAuthorityPreloadInvalidCode =
        "DYNAMIC_GRAPH_EDGE_AUTHORITY_PRELOAD_INVALID";
    private const string EdgeAuthorityPreloadLoadFailedCode =
        "DYNAMIC_GRAPH_EDGE_AUTHORITY_PRELOAD_LOAD_FAILED";
    private const string DynamicGraphTopologySourceFactoryRequiredCode =
        "DYNAMIC_GRAPH_LOGICAL_ORCHESTRATOR_SOURCE_FACTORY_REQUIRED";
    private const string FlowRegistryNotConfiguredCode = "FLOW_REGISTRY_NOT_CONFIGURED";
    private const string TopologyFlowExecutionFailedCode = "TOPOLOGY_FLOW_EXECUTION_FAILED";
    private const string TopologyFlowExecutionFailedMessage = "Topology mutation flow execution failed.";
    private const string TopologyFlowResultRequiredCode = "TOPOLOGY_FLOW_RESULT_REQUIRED";
    private const string TopologyFlowResultRequiredMessage = "Topology mutation flow result is required.";
    private const string EdgeAuthorityRole = "edge-authority";

    // Refusal code: the new entry of the learned topic wiring was called on a composition that did not
    // receive this wiring. The code is public because by it the caller tells exactly this
    // reason from the other refusals of the entry.
    public const string LearnedDomainCompositionRequiredCode = "LEARNED_DOMAIN_COMPOSITION_REQUIRED";

    // This version labels the first experiment-backed flow registration.
    public const string DefaultFlowVersion = "1.0.0";

    // This source value marks assistant-created logical runs in metadata.
    public const string RunSource = "logical_orchestrator_assistant";

    // The orchestrator is nullable so invalid construction can fail through RunAsync instead of throwing.
    private readonly ILogicalOrchestrator? _orchestrator;

    // The topology mutation flow is nullable so command routing can fail without hardcoded fallbacks.
    private readonly ILogicalFlow<LogicalTopologyCommand>? _topologyMutationFlow;

    // The default assistant retains the exact host flow registry for factory-selected execution.
    private readonly InMemoryLogicalFlowRegistry? _factorySelectedTargetFlowRegistry;

    // The default assistant retains the exact host unit registry used by flow factories.
    private readonly InMemoryLogicalUnitRegistry? _factorySelectedTargetUnitRegistry;

    // The default assistant retains the exact host topology registry used by flow factories.
    private readonly ILogicalTopologyRegistry? _factorySelectedTargetTopologyRegistry;

    // The flow that wires the learned topic choice to a real recipient. It is non-null ONLY in
    // a composition assembled by the explicit factory below. The historical constructor and the former default
    // composition do not receive it, so no hidden global switch of behaviour arises.
    private readonly LearnedPromptDomainDispatchFlow? _learnedDomainDispatchFlow;

    // The accepted owner of translation confirmation. This is the same handler that remembers the machine of
    // the output and compares it by instance identity. No second owner is created here.
    private readonly TranslationOrdinaryConfirmationApplication _sharedDispatcherConfirmation = new();

    // Identifier of the last output that this entry handed to the owner. Empty until there has been an output.
    public string? SharedDispatcherConfirmationDeliveryId { get; private set; }

    // The same owner to whom this entry hands the receipt of the shown answer.
    public TranslationOrdinaryConfirmationApplication SharedDispatcherConfirmation =>
        // One and the same handler, created together with this entry, is exposed to the outside.
        _sharedDispatcherConfirmation;

    // The real Wiki request admission unit, if the composition injected it. The type is a CONTRACT of the
    // logical unit level, not a concrete class: it relies on the contract, as does the already accepted
    // ordinary training caller. A null value means the former composition, and then the ordinary
    // entry behaves byte for byte as before: there is no key of a stored decision, and the training adapter
    // takes the former broad branch with a static topic choice by the words of the request.
    private readonly ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?
        _projectWikiRequestRoutingUnit;

    // The default scenario keeps the current assistant bound to the proven T34 transition flow.
    public string DefaultScenarioId { get; }

    // Create an assistant from an already-built logical orchestrator.
    public LogicalOrchestratorAssistant(
        ISessionStorage storage,
        ILogicalOrchestrator? orchestrator,
        string defaultScenarioId = T34LogicalFlowAdapter.ScenarioId,
        ILogicalFlow<LogicalTopologyCommand>? topologyMutationFlow = null)
        : this(
            storage,
            orchestrator,
            defaultScenarioId,
            topologyMutationFlow,
            null,
            null,
            null)
    {
    }

    private LogicalOrchestratorAssistant(
        ISessionStorage storage,
        ILogicalOrchestrator? orchestrator,
        string defaultScenarioId,
        ILogicalFlow<LogicalTopologyCommand>? topologyMutationFlow,
        InMemoryLogicalFlowRegistry? factorySelectedTargetFlowRegistry,
        InMemoryLogicalUnitRegistry? factorySelectedTargetUnitRegistry,
        ILogicalTopologyRegistry? factorySelectedTargetTopologyRegistry,
        // A null default preserves the former behaviour of all existing compositions.
        LearnedPromptDomainDispatchFlow? learnedDomainDispatchFlow = null,
        // The Wiki request admission unit. The null default leaves all existing
        // compositions and all former calls of this constructor without a single change of behaviour.
        ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?
            projectWikiRequestRoutingUnit = null)
        : base(storage)
    {
        // We store the learned topic wiring flow; a null value means the former composition.
        _learnedDomainDispatchFlow = learnedDomainDispatchFlow;

        // We store the injected admission unit; a null value means the former behaviour.
        _projectWikiRequestRoutingUnit = projectWikiRequestRoutingUnit;

        // Store the orchestrator so RunAsync can execute the selected logical flow.
        _orchestrator = orchestrator;

        // Store the topology mutation flow for typed topology commands.
        _topologyMutationFlow = topologyMutationFlow;

        // Retain only the exact host registries supplied by the default construction path.
        _factorySelectedTargetFlowRegistry = factorySelectedTargetFlowRegistry;
        _factorySelectedTargetUnitRegistry = factorySelectedTargetUnitRegistry;
        _factorySelectedTargetTopologyRegistry = factorySelectedTargetTopologyRegistry;

        // Fall back to the proven T34 scenario when the caller gives no useful default.
        DefaultScenarioId = string.IsNullOrWhiteSpace(defaultScenarioId)
            ? T34LogicalFlowAdapter.ScenarioId
            : defaultScenarioId;
    }

    // Return the already-configured orchestrator identity without exposing mutation or lifecycle authority.
    internal OperationResult<ILogicalOrchestrator> ReadConfiguredOrchestrator()
        => _orchestrator is null
            ? OperationResult<ILogicalOrchestrator>.Fail(
                "Logical orchestrator is not configured.",
                "ORCHESTRATOR_NOT_CONFIGURED")
            : OperationResult<ILogicalOrchestrator>.Ok(_orchestrator);

    // Resolve a registered scenario by exact input type without exposing registry mutation.
    public OperationResult<ILogicalFlow<TInput>> ResolveRegisteredFlowByScenario<TInput>(string scenarioId)
        => _orchestrator is AdaptiveLogicalOrchestrator adaptiveOrchestrator
            ? adaptiveOrchestrator.ResolveRegisteredFlowByScenario<TInput>(scenarioId)
            : OperationResult<ILogicalFlow<TInput>>.Fail(
                "Logical flow registry is not configured.",
                FlowRegistryNotConfiguredCode);

    // Build the default assistant with the T34 and CB4 logical flows registered in memory.
    public static OperationResult<LogicalOrchestratorAssistant> CreateDefault(
        ISessionStorage storage,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter = null,
        IDynamicGraphTopologySource? dynamicGraphTopologySource = null)
    {
        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>>? sourceFactory =
            dynamicGraphTopologySource is null
                ? null
                : _ => OperationResult<IDynamicGraphTopologySource>.Ok(dynamicGraphTopologySource);

        return CreateDefaultCore(storage, projectWikiTrainingFlowAdapter, sourceFactory);
    }

    // Explicit capability-generation composition requires one neutral admission authority.
    public static OperationResult<LogicalOrchestratorAssistant>
        CreateDefaultWithCapabilityTrainingAuthority(
        ISessionStorage storage,
        ILogicalCapabilityTrainingAdmissionAuthority admissionAuthority,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter = null,
        IDynamicGraphTopologySource? dynamicGraphTopologySource = null)
    {
        if (admissionAuthority is null)
        {
            return OperationResult<LogicalOrchestratorAssistant>.Fail(
                "Logical capability training admission authority is required.",
                DefaultLogicalCapabilityTrainer.AdmissionAuthorityRequiredErrorCode);
        }

        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>>?
            sourceFactory = dynamicGraphTopologySource is null
                ? null
                : _ => OperationResult<IDynamicGraphTopologySource>.Ok(
                    dynamicGraphTopologySource);
        return CreateDefaultCoreImplementation(
            storage,
            projectWikiTrainingFlowAdapter,
            sourceFactory,
            dynamicGraphNodeOutputSource: null,
            edgeAuthorityPreload: null,
            admissionAuthority: admissionAuthority);
    }

    // Build the default assistant while allowing a topology source to be created from the fully seeded registry.
    internal static OperationResult<LogicalOrchestratorAssistant> CreateDefaultCore(
        ISessionStorage storage,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter = null,
        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>>? dynamicGraphTopologySourceFactory = null,
        // The Wiki request admission unit. The null default preserves the former behaviour
        // of all existing callers of this factory, including the public default factory.
        ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?
            projectWikiRequestRoutingUnit = null)
        => CreateDefaultCoreImplementation(
            storage,
            projectWikiTrainingFlowAdapter,
            dynamicGraphTopologySourceFactory,
            null,
            null,
            admissionAuthority: null,
            // The unit is carried further along the same assembly chain, without changing the other links.
            projectWikiRequestRoutingUnit: projectWikiRequestRoutingUnit);

    // Build the same default assistant with one explicit invocation-scoped node-output source.
    internal static OperationResult<LogicalOrchestratorAssistant> CreateDefaultCore(
        ISessionStorage storage,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter,
        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>>? dynamicGraphTopologySourceFactory,
        IDynamicGraphNodeOutputSource dynamicGraphNodeOutputSource)
    {
        if (dynamicGraphNodeOutputSource is null)
        {
            return OperationResult<LogicalOrchestratorAssistant>.Fail(
                "Dynamic graph node-output source is required.",
                "DYNAMIC_GRAPH_NODE_OUTPUT_INVOCATION_SOURCE_REQUIRED");
        }

        return CreateDefaultCoreImplementation(
            storage,
            projectWikiTrainingFlowAdapter,
            dynamicGraphTopologySourceFactory,
            dynamicGraphNodeOutputSource,
            null,
            admissionAuthority: null);
    }

    // Build the same assistant with trusted edge authorities while retaining invocation-scoped node outputs.
    internal static OperationResult<LogicalOrchestratorAssistant> CreateDefaultCore(
        ISessionStorage storage,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter,
        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>> dynamicGraphTopologySourceFactory,
        IReadOnlyList<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>> edgeAuthorityPreload)
    {
        if (dynamicGraphTopologySourceFactory is null)
        {
            return OperationResult<LogicalOrchestratorAssistant>.Fail(
                "Dynamic graph topology source factory is required.",
                DynamicGraphTopologySourceFactoryRequiredCode);
        }

        var preloadSnapshot = SnapshotEdgeAuthorityPreload(edgeAuthorityPreload);
        if (!preloadSnapshot.IsSuccess)
            return preloadSnapshot.MapError<LogicalOrchestratorAssistant>();

        return CreateDefaultCoreImplementation(
            storage,
            projectWikiTrainingFlowAdapter,
            dynamicGraphTopologySourceFactory,
            null,
            preloadSnapshot.Value!,
            admissionAuthority: null);
    }

    // Build the same assistant with a trusted host's already-loaded learned edge-authority units.
    internal static OperationResult<LogicalOrchestratorAssistant> CreateDefaultCore(
        ISessionStorage storage,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter,
        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>> dynamicGraphTopologySourceFactory,
        IDynamicGraphNodeOutputSource dynamicGraphNodeOutputSource,
        IReadOnlyList<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>> edgeAuthorityPreload)
    {
        if (dynamicGraphTopologySourceFactory is null)
        {
            return OperationResult<LogicalOrchestratorAssistant>.Fail(
                "Dynamic graph topology source factory is required.",
                DynamicGraphTopologySourceFactoryRequiredCode);
        }

        if (dynamicGraphNodeOutputSource is null)
        {
            return OperationResult<LogicalOrchestratorAssistant>.Fail(
                "Dynamic graph node-output source is required.",
                "DYNAMIC_GRAPH_NODE_OUTPUT_INVOCATION_SOURCE_REQUIRED");
        }

        var preloadSnapshot = SnapshotEdgeAuthorityPreload(edgeAuthorityPreload);
        if (!preloadSnapshot.IsSuccess)
            return preloadSnapshot.MapError<LogicalOrchestratorAssistant>();

        return CreateDefaultCoreImplementation(
            storage,
            projectWikiTrainingFlowAdapter,
            dynamicGraphTopologySourceFactory,
            dynamicGraphNodeOutputSource,
            preloadSnapshot.Value!,
            admissionAuthority: null);
    }

    private static OperationResult<LogicalOrchestratorAssistant> CreateDefaultCoreImplementation(
        ISessionStorage storage,
        ProjectWikiTrainingFlowAdapter? projectWikiTrainingFlowAdapter,
        Func<InMemoryLogicalTopologyRegistry, OperationResult<IDynamicGraphTopologySource>>? dynamicGraphTopologySourceFactory,
        IDynamicGraphNodeOutputSource? dynamicGraphNodeOutputSource,
        ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[]? edgeAuthorityPreload,
        ILogicalCapabilityTrainingAdmissionAuthority? admissionAuthority,
        // The null default leaves all former assembly paths unchanged.
        LearnedPromptDomainDispatchFlow? learnedDomainDispatchFlow = null,
        // The Wiki request admission unit. The null default leaves all former assembly
        // paths unchanged: no existing factory passes it.
        ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>?
            projectWikiRequestRoutingUnit = null)
    {
        // Reject missing storage through the project result envelope.
        if (storage is null)
            return OperationResult<LogicalOrchestratorAssistant>.Fail("Session storage is required.", "STORAGE_REQUIRED");

        // Create the flow registry used by this first runtime-ready wrapper.
        var registry = new InMemoryLogicalFlowRegistry();

        // Register the T34 adapter as the default executable logical flow.
        var t34Registration = registry.Register(
            T34LogicalFlowAdapter.FlowId,
            T34LogicalFlowAdapter.ScenarioId,
            DefaultFlowVersion,
            new T34LogicalFlowAdapter());

        // Return registry failures through the project result envelope.
        if (!t34Registration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(t34Registration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Register the CB4 security-verification flow as the first external-source Stage 5 route.
        var securityRegistration = registry.RegisterFactory(
            SecurityVerification34FlowAdapter.FlowId,
            SecurityVerification34FlowAdapter.ScenarioId,
            DefaultFlowVersion,
            "3",
            "3.4",
            "security-verification",
            ["security-and-authorization-model"],
            new SecurityVerification34FlowFactory());

        // Return registry failures through the project result envelope.
        if (!securityRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(securityRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Create the runtime topology registry for assistant-driven topology mutations and adaptive routing.
        var topologyRegistry = new InMemoryLogicalTopologyRegistry();

        // Seed all seven development phases and all 31 sub-phases with executable nine-node flows.
        var lifecycleSeed = DevelopmentLifecycleTopologySeeder.Seed(topologyRegistry, registry, DefaultFlowVersion);

        // Return topology registration failures through the project result envelope.
        if (!lifecycleSeed.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(lifecycleSeed.ErrorMessage, "TOPOLOGY_REGISTRATION_FAILED");

        // Create the optional read-only dynamic-graph source only after the complete lifecycle registry is seeded.
        IDynamicGraphTopologySource? dynamicGraphTopologySource = null;
        if (dynamicGraphTopologySourceFactory is not null)
        {
            OperationResult<IDynamicGraphTopologySource>? sourceResult;
            try
            {
                // Invoke the caller-owned factory exactly once against the seeded registry snapshot.
                sourceResult = dynamicGraphTopologySourceFactory(topologyRegistry);
            }
            catch (Exception exception) when (IsNonFatalPreloadException(exception))
            {
                return OperationResult<LogicalOrchestratorAssistant>.Fail(
                    "Dynamic graph topology source creation failed.",
                    "DYNAMIC_GRAPH_LOGICAL_ORCHESTRATOR_SOURCE_FACTORY_EXCEPTION");
            }

            if (sourceResult is null || (sourceResult.IsSuccess && sourceResult.Value is null))
            {
                return OperationResult<LogicalOrchestratorAssistant>.Fail(
                    "Dynamic graph topology source result is required.",
                    "DYNAMIC_GRAPH_LOGICAL_ORCHESTRATOR_SOURCE_RESULT_REQUIRED");
            }

            if (!sourceResult.IsSuccess)
                return sourceResult.MapError<LogicalOrchestratorAssistant>();

            dynamicGraphTopologySource = sourceResult.Value;
        }

        var projectDocumentationRegistration = registry.Register(
            ProjectDocumentationPipelineFlowAdapter.FlowId,
            ProjectDocumentationPipelineFlowAdapter.ScenarioId,
            DefaultFlowVersion,
            "2",
            "2.1",
            "project-documentation-wiki",
            ["project-local-wiki", "documentation", "code-trace"],
            new ProjectDocumentationPipelineFlowAdapter());
        if (!projectDocumentationRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(projectDocumentationRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        var projectWikiTrainingRegistration = registry.Register(
            ProjectWikiTrainingFlowAdapter.FlowId,
            ProjectWikiTrainingFlowAdapter.ScenarioId,
            DefaultFlowVersion,
            "7",
            "7.5",
            "project-wiki-training",
            ["project-local-wiki", "training", "learned-routing", "documentation"],
            projectWikiTrainingFlowAdapter ?? new ProjectWikiTrainingFlowAdapter());
        if (!projectWikiTrainingRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(projectWikiTrainingRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Register the project-wiki-orchestration-flow that wraps the six Bootstrap units from TD1.
        // This flow receives SubmitUserTaskRequest data through Metadata and returns the full human route.
        var projectWikiOrchestrationRegistration = registry.Register(
            ProjectWikiOrchestrationFlow.FlowId,
            ProjectWikiOrchestrationFlow.ScenarioId,
            DefaultFlowVersion,
            new ProjectWikiOrchestrationFlow());
        if (!projectWikiOrchestrationRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(projectWikiOrchestrationRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Register the translation-routing-flow for Direction 1 (27.TranslationDomain).
        // This flow routes TranslationRoutingRequest to the correct direction adapter
        // (RU_EN, EN_RU, HE_EN, or EN_HE) — governed by decision A-LM-04.
        var translationRoutingRegistration = registry.Register(
            TranslationRoutingFlow.FlowId,
            TranslationRoutingFlow.ScenarioId,
            DefaultFlowVersion,
            new TranslationRoutingFlow());
        if (!translationRoutingRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(translationRoutingRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Register the design-conversion runtime flow under its typed input contract.
        var designConversionRuntimeFlow = new DesignConversionRoutingFlow();
        var designConversionRuntimeRegistration = registry.Register(
            DesignConversionRoutingFlow.FlowId,
            DesignConversionRoutingFlow.ScenarioId,
            DefaultFlowVersion,
            designConversionRuntimeFlow);
        if (!designConversionRuntimeRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(designConversionRuntimeRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Register the same design-conversion runtime flow through a string-input adapter.
        // The adapter reads only typed metadata and never treats prompt text as the domain payload.
        var designConversionRegistration = registry.Register(
            DesignConversionRoutingFlow.FlowId,
            DesignConversionRoutingFlow.ScenarioId,
            DefaultFlowVersion,
            new DesignConversionOrchestrationFlowAdapter(designConversionRuntimeFlow));
        if (!designConversionRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(designConversionRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");

        // Registration of the learned topic wiring flow in the same flow registry of the host.
        // It happens ONLY when the composition was assembled by the explicit factory: otherwise the container
        // scenario would appear in the former compositions, which it does not concern.
        if (learnedDomainDispatchFlow is not null)
        {
            // The flow accepts a typed orchestrator request, not free text.
            var learnedDomainRegistration = registry.Register<LogicalOrchestratorRequest>(
                LearnedPromptDomainDispatchFlow.FlowId,
                LearnedPromptDomainDispatchFlow.ScenarioId,
                DefaultFlowVersion,
                learnedDomainDispatchFlow);

            // The registry's refusal is carried in the same envelope as for the other registrations.
            if (!learnedDomainRegistration.IsSuccess)
                return OperationResult<LogicalOrchestratorAssistant>.Fail(learnedDomainRegistration.ErrorMessage, "FLOW_REGISTRATION_FAILED");
        }

        // Create the prompt compiler and router used by the adaptive orchestrator.
        var promptCompiler = new PromptRoutingInputCompilerUnit();
        var router = new SubPhaseRouterUnit(topologyRegistry);
        var multiRouter = new MultiSubPhaseRouterUnit(topologyRegistry, router);
        var unitRegistry = new InMemoryLogicalUnitRegistry();

        // Register deterministic prompt compiler and domain classifier as trusted baseline units.
        var compilerUnitRegistration = unitRegistry.Register(
            PromptRoutingInputCompilerUnit.Id,
            PromptRoutingInputCompilerUnit.Role,
            PromptRoutingInputCompilerUnit.DomainTag,
            DefaultFlowVersion,
            LogicalUnitTrustState.Trusted,
            isLearned: false,
            promptCompiler);
        if (!compilerUnitRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(compilerUnitRegistration.ErrorMessage, "UNIT_REGISTRATION_FAILED");

        var domainClassifierRegistration = unitRegistry.Register(
            DomainClassifierUnit.Id,
            DomainClassifierUnit.Role,
            DomainClassifierUnit.DomainTag,
            DefaultFlowVersion,
            LogicalUnitTrustState.Trusted,
            isLearned: false,
            new DomainClassifierUnit());
        if (!domainClassifierRegistration.IsSuccess)
            return OperationResult<LogicalOrchestratorAssistant>.Fail(domainClassifierRegistration.ErrorMessage, "UNIT_REGISTRATION_FAILED");

        // Load only trusted-host, already-loaded inference units after deterministic reserved ids are registered.
        if (edgeAuthorityPreload is not null)
        {
            var loadedEntries = edgeAuthorityPreload
                .Select(entry => new LogicalUnitRegistryLoadedEntry(entry.Descriptor, entry.Unit))
                .ToArray();
            var baselineDescriptorCount = unitRegistry.ListDescriptors().Count;

            OperationResult<int>? preloadLoad;
            try
            {
                preloadLoad = unitRegistry.LoadEntries(loadedEntries, replaceExisting: false);
            }
            catch (Exception exception) when (IsNonFatalPreloadException(exception))
            {
                return FailedEdgeAuthorityPreloadLoad();
            }

            if (preloadLoad is null
                || !preloadLoad.IsSuccess
                || preloadLoad.Value != loadedEntries.Length
                || unitRegistry.ListDescriptors().Count != baselineDescriptorCount + loadedEntries.Length)
            {
                return FailedEdgeAuthorityPreloadLoad();
            }
        }

        // Create the adaptive orchestrator from runtime registries, route units, and the default capability trainer.
        var orchestrator = dynamicGraphNodeOutputSource is null
            ? new AdaptiveLogicalOrchestrator(
                topologyRegistry,
                promptCompiler,
                router,
                registry,
                unitRegistry,
                multiRouter,
                capabilityTrainer: new DefaultLogicalCapabilityTrainer(
                    admissionAuthority: admissionAuthority),
                dynamicGraphTopologySource: dynamicGraphTopologySource)
            : new AdaptiveLogicalOrchestrator(
                topologyRegistry,
                promptCompiler,
                router,
                registry,
                unitRegistry,
                multiRouter,
                learningEventScheduler: null,
                capabilityTrainer: new DefaultLogicalCapabilityTrainer(
                    admissionAuthority: admissionAuthority),
                dynamicGraphTopologySource: dynamicGraphTopologySource,
                dynamicGraphNodeOutputSource: dynamicGraphNodeOutputSource);

        // Create the add-domain mutation unit backed by the topology registry.
        var addDomainUnit = new AddDomainTopologyMutationUnit(topologyRegistry);

        // Create the add-phase mutation unit backed by the same topology registry.
        var addPhaseUnit = new AddPhaseTopologyMutationUnit(topologyRegistry);

        // Create the add-sub-phase mutation unit backed by the same topology registry.
        var addSubPhaseUnit = new AddSubPhaseTopologyMutationUnit(topologyRegistry);

        // Create the add-transition mutation unit backed by the same topology registry.
        var addTransitionUnit = new AddTransitionTopologyMutationUnit(topologyRegistry);

        // Create the topology mutation flow that accepts typed topology commands.
        var topologyMutationFlow = new TopologyMutationFlow(addDomainUnit, addPhaseUnit, addSubPhaseUnit, addTransitionUnit);

        // Return the assistant through the project result envelope.
        return OperationResult<LogicalOrchestratorAssistant>.Ok(
            new LogicalOrchestratorAssistant(
                storage,
                orchestrator,
                T34LogicalFlowAdapter.ScenarioId,
                topologyMutationFlow,
                registry,
                unitRegistry,
                topologyRegistry,
                learnedDomainDispatchFlow,
                // The admission unit reaches the private constructor as the last link of the chain.
                projectWikiRequestRoutingUnit));
    }

    // Explicit assembly of the composition for the first wiring of the learned topic choice to a real
    // recipient: the accepted selector, the catalog of bindings and the admitted recipients.
    //
    // This is a NEW factory, not a change of an existing entry. The former default composition and
    // the historical constructor do not use it and do not change their behaviour.
    public static OperationResult<LogicalOrchestratorAssistant> CreateWithLearnedDomainDispatch(
        ISessionStorage storage,
        OrchestrationPlanMachine acceptedSelector,
        LearnedDomainTargetCatalog catalog,
        IReadOnlyList<LearnedDomainRecipientRegistration> recipients)
    {
        // First the consumer itself is assembled: without it the composition makes no sense.
        var dispatchFlow = LearnedPromptDomainDispatchFlow.Create(acceptedSelector, catalog, recipients);

        // The refusal of the consumer assembly is carried over as is, with its own named reason.
        if (!dispatchFlow.IsSuccess)
            return dispatchFlow.MapError<LogicalOrchestratorAssistant>();

        // The rest of the composition is assembled in exactly the same way as before; only the flow is added.
        return CreateDefaultCoreImplementation(
            storage,
            projectWikiTrainingFlowAdapter: null,
            dynamicGraphTopologySourceFactory: null,
            dynamicGraphNodeOutputSource: null,
            edgeAuthorityPreload: null,
            admissionAuthority: null,
            learnedDomainDispatchFlow: dispatchFlow.Value);
    }

    public async Task<OperationResult<DynamicGraphEdgeAuthoritySelectionTargetExecutionReceipt>>
        RunFactorySelectedTargetExecutionAsync(
            LogicalOrchestratorRequest? executionContext,
            DynamicGraphMeasurementTarget? target,
            EdgeAuthorityExecutionResult? authorityResult,
            DynamicGraphEdgeAuthorityNoveltyEvaluationRequest? noveltyRequest,
            LogicalUnitTrustState minimumTrustState = LogicalUnitTrustState.Trusted,
            CancellationToken cancellationToken = default)
    {
        var composition = DynamicGraphFactorySelectedTargetExecutionComposition.Create(
            _factorySelectedTargetFlowRegistry,
            _factorySelectedTargetUnitRegistry,
            _factorySelectedTargetTopologyRegistry,
            executionContext,
            minimumTrustState);
        if (!composition.IsSuccess)
        {
            return composition.MapError<
                DynamicGraphEdgeAuthoritySelectionTargetExecutionReceipt>();
        }

        return await composition.Value!.RunAsync(
            target,
            authorityResult,
            noveltyRequest,
            cancellationToken);
    }

    /// <summary>
    /// Executes a trusted in-process already-admitted association through one retained factory
    /// composition. This path does not prove provenance, re-measure evidence, or expose an HTTP or
    /// client boundary, and makes no aggregate-quality, DPO, training, promotion, or lifecycle
    /// claim.
    /// </summary>
    public async Task<OperationResult<DynamicGraphEdgeAuthoritySelectionTargetExecutionReceipt>>
        RunFactoryAdmittedSelectedTargetExecutionAsync(
            LogicalOrchestratorRequest? executionContext,
            DynamicGraphTargetEdgeAuthoritySelectionQualityEvidenceMeasurement? association,
            LogicalUnitTrustState minimumTrustState = LogicalUnitTrustState.Trusted,
            CancellationToken cancellationToken = default)
    {
        var composition = DynamicGraphFactorySelectedTargetExecutionComposition.Create(
            _factorySelectedTargetFlowRegistry,
            _factorySelectedTargetUnitRegistry,
            _factorySelectedTargetTopologyRegistry,
            executionContext,
            minimumTrustState);
        if (!composition.IsSuccess)
        {
            return composition.MapError<
                DynamicGraphEdgeAuthoritySelectionTargetExecutionReceipt>();
        }

        return await composition.Value!.RunAdmittedAsync(
            association,
            cancellationToken);
    }

    // Run a user request through the logical orchestrator surface.
    public async Task<OperationResult<LogicalAssistantRunResult>> RunAsync(
        string userRequest,
        string? scenarioId = null,
        LogicalExecutionFlags? flags = null,
        IReadOnlyDictionary<string, object>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation through the project result envelope.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalAssistantRunResult>.Fail("Cancelled.", "CANCELLED");

        var prepared = PrepareRunRequest(userRequest, scenarioId, flags, metadata);
        if (!prepared.IsSuccess)
            return prepared.MapError<LogicalAssistantRunResult>();

        if (prepared.Value is null)
            return FailedOrchestratorResultRequired();

        // The request that will go to execution. By default this is exactly the prepared request.
        var requestToRun = prepared.Value;

        // Reporting the already made route decision is needed when ALL three conditions hold at once:
        // the injection point is filled; the preparation selected exactly the Wiki training scenario; the caller
        // has not yet put a decision under the existing key. The scenario is NOT changed here, and
        // the static pre-route diagnostics of the preparation are not touched.
        if (_projectWikiRequestRoutingUnit is not null &&
            StringComparer.Ordinal.Equals(requestToRun.ScenarioId, ProjectWikiTrainingFlowAdapter.ScenarioId) &&
            !requestToRun.Metadata.ContainsKey(ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey))
        {
            // The result of asking the unit is declared BEFORE the guard so that the guard covers the call itself.
            OperationResult<LogicalUnitResult<ProjectWikiRequestRoutingDecision>> admission;

            // The seam accepts ANY implementation of the logical unit contract, so one must not rely on
            // it not throwing. The guard is the same existing pattern that stands at
            // the orchestrator call below: cancellation returns the existing cancellation refusal, any other
            // non-fatal exception turns into a refusal envelope. The non-fatality check is
            // reused, and no error taxonomy of its own is introduced here.
            try
            {
                // The question to the real admission unit: its own identifying names and EXACTLY
                // the same request text. A snapshot of the trained state is not slipped in here: the injected
                // unit itself holds it, and forging a snapshot in the product is forbidden.
                admission = await _projectWikiRequestRoutingUnit.ExecuteAsync(
                    new LogicalUnitRequest<ProjectWikiRequestRoutingInput>(
                        // The run id is carried over unchanged so that the decision and the flow can be linked.
                        requestToRun.RunId,
                        // The identifying names are taken from the unit itself, not invented here.
                        ProjectWikiRequestRoutingUnit.UnitId,
                        // The unit's role is its own constant; here it is only carried over.
                        ProjectWikiRequestRoutingUnit.UnitRole,
                        // The subject topic tag is also its own constant, without rewriting.
                        ProjectWikiRequestRoutingUnit.DomainTag,
                        // The unit's input: only the request text. The features and the margin it computes itself.
                        new ProjectWikiRequestRoutingInput(userRequest),
                        // Default execution flags: none of them changes the decision.
                        new LogicalExecutionFlags(),
                        // This entry does not pass any metadata of its own to the unit.
                        new Dictionary<string, object>(StringComparer.Ordinal)),
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Cancellation is returned with the same existing cancellation refusal as this whole entry.
                return Cancelled();
            }
            catch (Exception exception) when (IsNonFatalAssistantException(exception))
            {
                // A non-fatal exception of the injected unit is not let out: the caller
                // gets a refusal envelope with human-readable text and a separate readable reason
                // code by which this reason can be told from the refusals of the orchestrator and of the preparation.
                return OperationResult<LogicalAssistantRunResult>.Fail(
                    "Project wiki request routing unit execution failed.",
                    "REQUEST_ROUTING_UNIT_FAILED");
            }

            // The unit's refusal is carried over as is: neither the reason code nor the text is substituted here.
            if (!admission.IsSuccess)
                return admission.MapError<LogicalAssistantRunResult>();

            // A null result or a null decision on success is the existing unusable-result
            // refusal of this same entry; no new reason code of its own appears here.
            if (admission.Value?.Output is null)
                return FailedOrchestratorResultRequired();

            // The metadata is copied and extended by ONE already existing key. The decision travels
            // as a typed object AS IS: the gate evidence is not reassembled.
            var metadataWithRetainedDecision = new Dictionary<string, object>(requestToRun.Metadata, StringComparer.Ordinal)
            {
                [ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey] = admission.Value.Output
            };

            // The request is a sealed record, so the copy is made through with on the single metadata field.
            requestToRun = requestToRun with { Metadata = metadataWithRetainedDecision };
        }

        // Execution goes the former way; with an unfilled injection point, with the former request.
        return await RunPreparedAsync(requestToRun, cancellationToken);
    }

    // The new entry of the first wiring: the user's wording chooses the topic, the task content
    // goes to the chosen recipient. The scenario and the topic are NOT set by the caller.
    //
    // The wording is put into the existing user request field, and the typed
    // content goes under ONE metadata key. The former entry is not changed by this.
    public async Task<OperationResult<LogicalAssistantRunResult>> RunAsync(
        LearnedPromptDomainRequest request,
        CancellationToken cancellationToken = default)
    {
        // Cancellation is returned in the same result envelope as all other outcomes.
        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        // This entry works only in a composition assembled by the explicit wiring factory.
        if (_learnedDomainDispatchFlow is null)
        {
            return OperationResult<LogicalAssistantRunResult>.Fail(
                "Состав подключения выученной темы не собран.",
                LearnedDomainCompositionRequiredCode);
        }

        // A null request, an empty wording or empty task content is unusable input.
        if (request is null || string.IsNullOrWhiteSpace(request.UserPrompt) || string.IsNullOrWhiteSpace(request.TaskInput))
        {
            return OperationResult<LogicalAssistantRunResult>.Fail(
                "Формулировка пользователя и содержимое задачи обязательны.",
                LearnedPromptDomainDispatchFlow.PayloadMissingErrorCode);
        }

        // The typed content travels under one key; there is no need to parse it out of text.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [LearnedPromptDomainDispatchFlow.PayloadMetadataKey] = request
        };

        // The scenario is not set: request preparation will select it as a container one.
        var prepared = PrepareRunRequest(request.UserPrompt, scenarioId: null, flags: null, metadata: metadata);

        // The preparation's refusal is carried over as is.
        if (!prepared.IsSuccess)
            return prepared.MapError<LogicalAssistantRunResult>();

        // A null prepared request on success is an unusable preparation result.
        if (prepared.Value is null)
            return FailedOrchestratorResultRequired();

        // Trace comparison: the preparation must have selected exactly the container scenario.
        if (!StringComparer.Ordinal.Equals(prepared.Value.ScenarioId, LearnedPromptDomainDispatchFlow.ScenarioId))
        {
            return OperationResult<LogicalAssistantRunResult>.Fail(
                "Подготовка запроса не выбрала контейнерный сценарий подключения.",
                LearnedDomainCompositionRequiredCode);
        }

        // The execution flags applied are the default ones: this entry has none of its own.
        var appliedFlags = prepared.Value.Flags ?? new LogicalExecutionFlags();

        // The typed flow request: the prepared orchestrator request itself serves as the input.
        var flowRequest = new LogicalFlowRequest<LogicalOrchestratorRequest>(
            prepared.Value.RunId,
            LearnedPromptDomainDispatchFlow.FlowId,
            LearnedPromptDomainDispatchFlow.ScenarioId,
            prepared.Value,
            appliedFlags,
            prepared.Value.Metadata);

        // The single consumer pass of this call.
        var flowResult = await _learnedDomainDispatchFlow.ExecuteAsync(flowRequest, cancellationToken);

        // The consumer's refusal is carried over as is: the named reason is preserved for the test.
        if (!flowResult.IsSuccess)
            return OperationResult<LogicalAssistantRunResult>.Fail(flowResult.ErrorMessage, flowResult.ErrorCode);

        // A null result on success is an unusable flow result.
        if (flowResult.Value is null)
            return FailedOrchestratorResultRequired();

        // Ownership of the answer fields is checked by the same single policy as on the other paths.
        if (!TryMapAssistantResult(
                flowResult.Value.ScenarioId,
                flowResult.Value.FlowId,
                flowResult.Value.OverallVerdict,
                flowResult.Value.FinalHumanResult,
                appliedFlags,
                flowResult.Value.Metrics,
                flowResult.Value.EvidenceIds,
                out var assistantResult))
        {
            return FailedOrchestratorResultRequired();
        }

        // The receipt of the shown translation is handed to the existing owner before the answer is returned.
        // Training does not start here: the owner only remembers the output.
        var handedToConfirmation = HandShownTranslationReceiptToConfirmationOwner(
            flowResult.Value,
            prepared.Value.RunId);
        // A refusal to take the receipt from the real translator is visible to the caller by its own code.
        if (!handedToConfirmation.IsSuccess)
            return handedToConfirmation.MapError<LogicalAssistantRunResult>();

        // The identifier is assigned only AFTER the receipt has been handed over successfully, so the order
        // "first the showing, then the receipt" does not change; an empty string leaves the field empty.
        var shownDeliveryId = string.IsNullOrEmpty(handedToConfirmation.Value) ? null : handedToConfirmation.Value;

        // The assistant's answer: the human answer is exactly what the real recipient answered.
        return OperationResult<LogicalAssistantRunResult>.Ok(assistantResult with { ShownDeliveryId = shownDeliveryId });
    }

    // HandShownTranslationReceiptToConfirmationOwner takes the receipt from one already shown
    // answer of the common dispatcher and hands it to the existing confirmation owner.
    //
    // The receipt is built from the shown text and from the task content delivered to the translator.
    // The wording by which the topic was chosen is not substituted into the lesson address. The version is taken
    // from the metrics of this output. If it is not a real translation machine that answers by the binding, there
    // is no one to remember: this is not a second owner and not a new run.
    // The output identifier ITSELF is handed out; an empty string on success means there was no receipt.
    private OperationResult<string> HandShownTranslationReceiptToConfirmationOwner(
        LogicalFlowResult shown,
        string deliveryId)
    {
        // Without a dispatcher answer there is nothing to take a receipt from.
        if (shown is null || _learnedDomainDispatchFlow is null)
            // An empty identifier means: there is no receipt, and this is not a refusal.
            return OperationResult<string>.Ok(string.Empty);

        // The metrics are read once: the route topic, the binding and the delivered text are taken from them.
        var metrics = shown.Metrics;

        // A non-translation answer does not belong to this owner.
        if (metrics is null ||
            !metrics.TryGetValue(LearnedPromptDomainDispatchFlow.DomainTagMetricKey, out var domainTag) ||
            !string.Equals(domainTag, LearnedDomainTargetCatalog.TranslationDomainTag, StringComparison.Ordinal))
            // A non-translation answer is not entitled to an output identifier: the result field will stay empty.
            return OperationResult<string>.Ok(string.Empty);

        // The binding names the recipient that answered this request.
        if (!metrics.TryGetValue(LearnedPromptDomainDispatchFlow.BindingIdMetricKey, out var bindingId))
            return OperationResult<string>.Fail(
                "Переводческий ответ общего диспетчера не назвал привязку получателя.",
                LearnedPromptDomainDispatchFlow.RecipientNotBoundErrorCode);

        // The machine is taken from this binding. A wrapper that is not a machine does not get a receipt.
        var issuingMachine = _learnedDomainDispatchFlow.IssuingTranslationMachine(bindingId);
        if (issuingMachine is null)
            // A wrapper that is not a machine does not get a receipt: there is no identifier.
            return OperationResult<string>.Ok(string.Empty);

        // The delivered task text is the lesson address. The topic selection wording is not suitable here.
        metrics.TryGetValue(LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey, out var deliveredTaskInput);

        // The shape of an ordinary output is needed by the existing receipt snapshot: it reads the answer and its metrics.
        var issuedShape = new LogicalOrchestratorResult(
            ScenarioId: shown.ScenarioId,
            SelectedFlowId: shown.FlowId,
            OverallVerdict: shown.OverallVerdict,
            FinalHumanResult: shown.FinalHumanResult,
            AppliedFlags: new LogicalExecutionFlags(),
            FlowResult: shown);

        // The snapshot takes the request from the delivered text, the answer from the shown text and the version from the metrics.
        var captured = TranslationIssuedAnswerReceipt.FromOrdinaryIssuance(
            deliveredTaskInput ?? string.Empty,
            issuedShape);
        // The snapshot's refusal is returned as is: the topic selection wording must not be substituted.
        if (!captured.IsSuccess)
            return captured.MapError<string>();
        // A null snapshot on success is not a receipt, and it must not be remembered.
        if (captured.Value is null)
            return OperationResult<string>.Fail(
                "Снимок квитанции показанной выдачи пуст.",
                TranslationIssuedAnswerReceipt.IssuanceRequiredErrorCode);

        // The receipt is handed to the existing owner together with the machine that showed the answer.
        var accepted = _sharedDispatcherConfirmation.AcceptShownIssuance(
            issuingMachine,
            deliveryId,
            captured.Value);
        // The owner's refusal is returned as is. There is no repeated output and no training here.
        if (!accepted.IsSuccess)
            return accepted.MapError<string>();

        // The confirming party needs the identifier in order to find exactly this receipt.
        // The property is KEPT for the already accepted tests but is not considered reliable: the host has one
        // entry, the property remembers only the last output and is overwritten under concurrent requests.
        SharedDispatcherConfirmationDeliveryId = deliveryId;
        // The identifier of this output itself is handed out: it is exactly what will go into the answer field.
        return OperationResult<string>.Ok(deliveryId);
    }

    // ConfirmShownTranslationAnswerAsync is the PRODUCT caller of the confirmation of a corrected
    // answer on the same public entry that showed this answer.
    //
    // What was broken, in human terms. The confirmation owner exists, and this entry already hands
    // it the receipt of every shown output. But there was no way to get from a shown answer to a lesson:
    // the owner's confirmation method was called ONLY by test files, it had not a single product
    // caller. As long as there is no such caller, a person's corrected answer does not become a lesson
    // on any ordinary request.
    //
    // The output is named by the calling side, with an OPAQUE identifier that it received when
    // the answer was shown. Addressing is impossible otherwise: this entry may show several translations, and
    // the one being confirmed is not necessarily the last. The field `SharedDispatcherConfirmationDeliveryId` holds
    // the identifier of the LAST output and is overwritten on every showing, so it does NOT serve
    // as a source of addressing here, and this method does not read it.
    //
    // Why the identifier that was sent in does not enable a forgery. The calling side does not control
    // the content of the record. The owner looks the receipt up in ITS OWN catalog of outputs and answers with a
    // named refusal to an empty or unfamiliar identifier; then it compares the presented machine by instance
    // identity; and only then does it assemble the training pair, taking the request and the rejected answer FROM
    // THE FOUND RECEIPT and not from the text that was sent in. This method weakens none of the above
    // and adds no identifier check of its own: the decision belongs to the owner, because
    // only the owner has the catalog of outputs.
    public async Task<OperationResult<TranslationOrdinaryFlowDeliveryOutcome>>
        ConfirmShownTranslationAnswerAsync(
            // machine: the translation machine to which the trainable unit belongs; the owner will compare it
            // by instance identity with the machine that showed the answer.
            TranslationMachine machine,
            // deliveryId: the opaque identifier of the output being confirmed, received by the calling
            // side when the answer was shown. It carries no authoritative content: the owner uses it
            // only to look up its own receipt.
            string deliveryId,
            // confirmation: the confirmation record: the correct answer, its meaning markers and
            // the settings of the training pair producer.
            TranslationOrdinaryConfirmation confirmation,
            // lessonId — the stable lesson identifier from the caller.
            string lessonId,
            // cancellationToken: the cancellation token, which is passed on unchanged.
            CancellationToken cancellationToken = default)
    {
        // Cancellation is returned in the same result envelope as in the neighbouring entries of this file, and
        // short-circuits AT ONCE: otherwise an already cancelled token would reach the receipt lookup, the identity
        // comparison, the pair assembly and the entry into delivery.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail("Cancelled.", "CANCELLED");

        // The confirmation goes to the same owner that this entry exposes as a property:
        // no second owner is created here, and all refusals of the owner reach the calling
        // side as is, with their own codes.
        return await _sharedDispatcherConfirmation.ConfirmCorrectedAnswerAsync(
            machine,
            deliveryId,
            confirmation,
            lessonId,
            cancellationToken);
    }

    // Prepare one assistant request without starting orchestrator execution.
    internal OperationResult<LogicalOrchestratorRequest> PrepareRunRequest(
        string userRequest,
        string? scenarioId = null,
        LogicalExecutionFlags? flags = null,
        IReadOnlyDictionary<string, object>? metadata = null)
    {
        // Reject empty user requests before creating a logical run.
        if (string.IsNullOrWhiteSpace(userRequest))
            return OperationResult<LogicalOrchestratorRequest>.Fail("User request cannot be empty.", "EMPTY_REQUEST");

        // Reject invalid construction before trying to execute a flow.
        if (_orchestrator is null)
            return OperationResult<LogicalOrchestratorRequest>.Fail("Logical orchestrator is not configured.", "ORCHESTRATOR_NOT_CONFIGURED");

        // Use adaptive routing unless the caller supplies an explicit scenario id.
        var hasExplicitScenario = !string.IsNullOrWhiteSpace(scenarioId);

        // In the learned topic wiring composition, a scenario that is not given explicitly becomes
        // a CONTAINER one and not a target topic: the topic inside the container is chosen only
        // by the selector's restored learned memory.
        var learnedDomainComposition = _learnedDomainDispatchFlow is not null;
        var selectedScenarioId = hasExplicitScenario
            ? scenarioId!
            : learnedDomainComposition
                ? LearnedPromptDomainDispatchFlow.ScenarioId
                : AdaptiveLogicalOrchestrator.ScenarioId;
        ProjectWikiRequestRoutingDecision? projectWikiPreRoute = null;

        // The static Wiki preselection is skipped in this composition: it would choose the topic by the words
        // of the request before the memory and would replace the learned decision. The former entry keeps it.
        if (!hasExplicitScenario && !learnedDomainComposition)
        {
            var projectWikiRoute = new ProjectWikiRequestRouterUnit().Route(userRequest);
            if (projectWikiRoute.IsSuccess)
                projectWikiPreRoute = projectWikiRoute.Value;

            if (projectWikiPreRoute is not null && IsProjectWikiTrainingRoute(projectWikiPreRoute.RouteKind))
                selectedScenarioId = ProjectWikiTrainingFlowAdapter.ScenarioId;
            else if (projectWikiPreRoute is not null && projectWikiPreRoute.RouteKind == ProjectWikiRequestRouteKind.DocumentationBuild)
                selectedScenarioId = ProjectDocumentationPipelineFlowAdapter.ScenarioId;
        }

        // Create a traceable run id for this assistant invocation.
        var runId = CreateRunId("assistant");

        // Attach source metadata so evidence can distinguish runtime wrapper calls from direct tests.
        var requestMetadata = new Dictionary<string, object>(metadata ?? new Dictionary<string, object>(), StringComparer.Ordinal)
        {
            // Mark the component that created this logical orchestrator request.
            ["source"] = RunSource,

            // Preserve the assistant's default scenario for audit.
            ["default_scenario_id"] = DefaultScenarioId,

            // Tell the adaptive orchestrator whether scenario selection was explicit.
            // The third value is needed because in the learned topic wiring composition the container
            // scenario is not set by the user, and the topic inside it is controlled by the memory.
            ["scenario_selection_mode"] = hasExplicitScenario
                ? "explicit"
                : learnedDomainComposition
                    ? LearnedPromptDomainDispatchFlow.ScenarioSelectionModeValue
                    : "adaptive"
        };
        if (projectWikiPreRoute is not null &&
            (selectedScenarioId == ProjectWikiTrainingFlowAdapter.ScenarioId ||
             selectedScenarioId == ProjectDocumentationPipelineFlowAdapter.ScenarioId))
        {
            requestMetadata["project_wiki_pre_route_kind"] = projectWikiPreRoute.RouteKind.ToString();
            requestMetadata["project_wiki_pre_route_target_unit_id"] = projectWikiPreRoute.TargetUnitId;
            requestMetadata["project_wiki_pre_route_confidence"] = projectWikiPreRoute.Confidence;
            requestMetadata["routed_phase_id"] = projectWikiPreRoute.RouteKind == ProjectWikiRequestRouteKind.DocumentationBuild ? "2" : "7";
            requestMetadata["routed_sub_phase_id"] = projectWikiPreRoute.RouteKind == ProjectWikiRequestRouteKind.DocumentationBuild ? "2.1" : "7.5";
        }

        // Build the orchestrator request with caller flags or default-on flags.
        return OperationResult<LogicalOrchestratorRequest>.Ok(new LogicalOrchestratorRequest(
            runId,
            selectedScenarioId,
            userRequest,
            flags,
            requestMetadata));
    }

    // Execute an already-prepared request through the configured legacy orchestrator entry.
    internal async Task<OperationResult<LogicalAssistantRunResult>> RunPreparedAsync(
        LogicalOrchestratorRequest request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        if (request is null || _orchestrator is null)
            return FailedOrchestratorResultRequired();

        OperationResult<LogicalOrchestratorResult>? orchestratorResult;
        try
        {
            orchestratorResult = await _orchestrator.RunAsync(request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Cancelled();
        }
        catch (Exception exception) when (IsNonFatalAssistantException(exception))
        {
            return OperationResult<LogicalAssistantRunResult>.Fail(
                "Logical orchestrator execution failed.",
                "ORCHESTRATOR_FAILED");
        }

        return CompleteOrchestratorRun(orchestratorResult, cancellationToken);
    }

    // Execute an already-prepared adaptive request against one exact topology/output invocation pair.
    internal async Task<OperationResult<LogicalAssistantRunResult>> RunPreparedDynamicGraphAsync(
        LogicalOrchestratorRequest request,
        DynamicGraphTopologyRuntimeSnapshot topologySnapshot,
        IDynamicGraphNodeOutputSource nodeOutputSource,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        if (request is null
            || topologySnapshot is null
            || nodeOutputSource is null
            || _orchestrator is not AdaptiveLogicalOrchestrator adaptiveOrchestrator
            || !StringComparer.Ordinal.Equals(request.ScenarioId, AdaptiveLogicalOrchestrator.ScenarioId))
        {
            return FailedOrchestratorResultRequired();
        }

        OperationResult<LogicalOrchestratorResult>? orchestratorResult;
        try
        {
            orchestratorResult = await adaptiveOrchestrator.RunWithInvocationNodeOutputsAsync(
                request,
                topologySnapshot,
                nodeOutputSource,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Cancelled();
        }
        catch (Exception exception) when (IsNonFatalAssistantException(exception))
        {
            return OperationResult<LogicalAssistantRunResult>.Fail(
                "Logical orchestrator execution failed.",
                "ORCHESTRATOR_FAILED");
        }

        return CompleteOrchestratorRun(orchestratorResult, cancellationToken);
    }

    // Execute an already-prepared adaptive request against one exact topology snapshot.
    internal async Task<OperationResult<LogicalAssistantRunResult>> RunPreparedTopologyAsync(
        LogicalOrchestratorRequest request,
        DynamicGraphTopologyRuntimeSnapshot topologySnapshot,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        if (request is null
            || topologySnapshot is null
            || _orchestrator is not AdaptiveLogicalOrchestrator adaptiveOrchestrator
            || !StringComparer.Ordinal.Equals(request.ScenarioId, AdaptiveLogicalOrchestrator.ScenarioId))
        {
            return FailedOrchestratorResultRequired();
        }

        OperationResult<LogicalOrchestratorResult>? orchestratorResult;
        try
        {
            orchestratorResult = await adaptiveOrchestrator.RunWithTopologySnapshotAsync(
                request,
                topologySnapshot,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Cancelled();
        }
        catch (Exception exception) when (IsNonFatalAssistantException(exception))
        {
            return OperationResult<LogicalAssistantRunResult>.Fail(
                "Logical orchestrator execution failed.",
                "ORCHESTRATOR_FAILED");
        }

        return CompleteOrchestratorRun(orchestratorResult, cancellationToken);
    }

    private static OperationResult<LogicalAssistantRunResult> CompleteOrchestratorRun(
        OperationResult<LogicalOrchestratorResult>? orchestratorResult,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        if (orchestratorResult is null
            || (orchestratorResult.IsSuccess && orchestratorResult.Value is null))
        {
            return FailedOrchestratorResultRequired();
        }

        // Return orchestrator failures through the project result envelope.
        if (!orchestratorResult.IsSuccess)
            return OperationResult<LogicalAssistantRunResult>.Fail(orchestratorResult.ErrorMessage, "ORCHESTRATOR_FAILED");

        try
        {
            if (cancellationToken.IsCancellationRequested)
                return Cancelled();

            if (!TryMapOrchestratorResult(orchestratorResult.Value!, out var assistantResult))
            {
                return cancellationToken.IsCancellationRequested
                    ? Cancelled()
                    : FailedOrchestratorResultRequired();
            }

            if (cancellationToken.IsCancellationRequested)
                return Cancelled();

            // Return the runtime-facing owned assistant result through the project envelope.
            return OperationResult<LogicalAssistantRunResult>.Ok(assistantResult);
        }
        catch (Exception exception) when (IsNonFatalAssistantException(exception))
        {
            return cancellationToken.IsCancellationRequested
                ? Cancelled()
                : FailedOrchestratorResultRequired();
        }
    }

    // Run a typed topology command through the topology mutation flow.
    public async Task<OperationResult<LogicalAssistantRunResult>> RunTopologyCommandAsync(
        LogicalTopologyCommand command,
        LogicalExecutionFlags? flags = null,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation through the project result envelope.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalAssistantRunResult>.Fail("Cancelled.", "CANCELLED");

        // Reject missing topology commands before building the flow request.
        if (command is null)
            return OperationResult<LogicalAssistantRunResult>.Fail("Topology command is required.", "TOPOLOGY_COMMAND_REQUIRED");

        // Reject invalid construction before trying to mutate topology.
        if (_topologyMutationFlow is null)
            return OperationResult<LogicalAssistantRunResult>.Fail("Topology mutation flow is not configured.", "TOPOLOGY_FLOW_NOT_CONFIGURED");

        // Apply default flags unless the caller supplied explicit flags.
        var appliedFlags = flags ?? new LogicalExecutionFlags();

        // Create a traceable run id for this topology mutation invocation.
        var runId = CreateRunId("assistant-topology");

        // Attach source metadata so topology mutations are auditable.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            // Mark the component that created this topology mutation request.
            ["source"] = RunSource,

            // Record the typed command name without interpreting natural language.
            ["command_type"] = command.GetType().Name
        };

        // Build the typed flow request for topology mutation.
        var request = new LogicalFlowRequest<LogicalTopologyCommand>(
            runId,
            TopologyMutationFlow.FlowId,
            TopologyMutationFlow.ScenarioId,
            command,
            appliedFlags,
            metadata);

        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        OperationResult<LogicalFlowResult>? flowResult;
        try
        {
            // Capture the task separately so every started topology mutation remains observed.
            Task<OperationResult<LogicalFlowResult>>? flowTask =
                _topologyMutationFlow.ExecuteAsync(request, cancellationToken);
            if (flowTask is null)
            {
                return cancellationToken.IsCancellationRequested
                    ? Cancelled()
                    : FailedTopologyFlowResultRequired();
            }

            flowResult = await flowTask;
        }
        catch (OperationCanceledException)
        {
            return cancellationToken.IsCancellationRequested
                ? Cancelled()
                : FailedTopologyFlowExecution();
        }
        catch (Exception exception) when (IsNonFatalAssistantException(exception))
        {
            return cancellationToken.IsCancellationRequested
                ? Cancelled()
                : FailedTopologyFlowExecution();
        }

        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        if (flowResult is null
            || (flowResult.IsSuccess && flowResult.Value is null))
        {
            return FailedTopologyFlowResultRequired();
        }

        // Preserve flow failures at the assistant boundary.
        if (!flowResult.IsSuccess)
            return OperationResult<LogicalAssistantRunResult>.Fail(flowResult.ErrorMessage, flowResult.ErrorCode);

        try
        {
            var successfulFlowResult = flowResult.Value!;
            if (!StringComparer.Ordinal.Equals(successfulFlowResult.FlowId, request.FlowId)
                || !StringComparer.Ordinal.Equals(successfulFlowResult.ScenarioId, request.ScenarioId))
            {
                return cancellationToken.IsCancellationRequested
                    ? Cancelled()
                    : FailedTopologyFlowResultRequired();
            }

            if (!TryMapAssistantResult(
                    successfulFlowResult.ScenarioId,
                    successfulFlowResult.FlowId,
                    successfulFlowResult.OverallVerdict,
                    successfulFlowResult.FinalHumanResult,
                    appliedFlags,
                    successfulFlowResult.Metrics,
                    successfulFlowResult.EvidenceIds,
                    out var assistantResult))
            {
                return cancellationToken.IsCancellationRequested
                    ? Cancelled()
                    : FailedTopologyFlowResultRequired();
            }

            if (cancellationToken.IsCancellationRequested)
                return Cancelled();

            // Return the runtime-facing owned assistant result through the project envelope.
            return OperationResult<LogicalAssistantRunResult>.Ok(assistantResult);
        }
        catch (Exception exception) when (IsNonFatalAssistantException(exception))
        {
            return cancellationToken.IsCancellationRequested
                ? Cancelled()
                : FailedTopologyFlowResultRequired();
        }
    }

    // Run a prompt through the adaptive path that can surface capability-generation gaps.
    public async Task<OperationResult<LogicalAssistantRunResult>> RunWithCapabilityGenerationAsync(
        string userRequest,
        LogicalExecutionFlags? flags = null,
        CancellationToken cancellationToken = default)
    {
        // Fall back to normal adaptive routing when the configured orchestrator does not expose capability generation.
        if (_orchestrator is not AdaptiveLogicalOrchestrator adaptiveOrchestrator)
            return await RunAsync(userRequest, scenarioId: null, flags, cancellationToken: cancellationToken);

        // Return cancellation through the project result envelope.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalAssistantRunResult>.Fail("Cancelled.", "CANCELLED");

        // Reject empty user requests before creating a logical run.
        if (string.IsNullOrWhiteSpace(userRequest))
            return OperationResult<LogicalAssistantRunResult>.Fail("User request cannot be empty.", "EMPTY_REQUEST");

        // Create a traceable run id for this capability-generation invocation.
        var runId = CreateRunId("assistant-capability");

        // Attach source metadata so adaptive retries are auditable.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["source"] = RunSource,
            ["default_scenario_id"] = DefaultScenarioId,
            ["scenario_selection_mode"] = "adaptive-capability-generation"
        };

        // Build the adaptive orchestrator request.
        var request = new LogicalOrchestratorRequest(
            runId,
            AdaptiveLogicalOrchestrator.ScenarioId,
            userRequest,
            flags,
            metadata);

        // Run the full knowledge-edge training-and-retry surface.
        var orchestratorResult = await adaptiveOrchestrator.RunWithCapabilityGenerationAsync(request, cancellationToken);

        return CompleteOrchestratorRun(orchestratorResult, cancellationToken);
    }

    // Validate and own every reference exposed by the assistant result without adding content policy.
    private static bool TryMapOrchestratorResult(
        LogicalOrchestratorResult orchestratorResult,
        out LogicalAssistantRunResult assistantResult)
    {
        assistantResult = null!;
        if (orchestratorResult is null
            || orchestratorResult.FlowResult is null)
        {
            return false;
        }

        if (!StringComparer.Ordinal.Equals(
                orchestratorResult.ScenarioId,
                orchestratorResult.FlowResult.ScenarioId)
            || !StringComparer.Ordinal.Equals(
                orchestratorResult.SelectedFlowId,
                orchestratorResult.FlowResult.FlowId))
        {
            return false;
        }

        return TryMapAssistantResult(
            orchestratorResult.ScenarioId,
            orchestratorResult.SelectedFlowId,
            orchestratorResult.OverallVerdict,
            orchestratorResult.FinalHumanResult,
            orchestratorResult.AppliedFlags,
            orchestratorResult.FlowResult.Metrics,
            orchestratorResult.FlowResult.EvidenceIds,
            out assistantResult);
    }

    // Apply one ownership policy to both orchestrator and topology-flow success projections.
    private static bool TryMapAssistantResult(
        string? scenarioId,
        string? selectedFlowId,
        string? overallVerdict,
        string? finalHumanResult,
        LogicalExecutionFlags? appliedFlags,
        IReadOnlyDictionary<string, string>? sourceMetrics,
        string[]? sourceEvidenceIds,
        out LogicalAssistantRunResult assistantResult)
    {
        assistantResult = null!;
        if (scenarioId is null
            || selectedFlowId is null
            || overallVerdict is null
            || finalHumanResult is null
            || appliedFlags is null
            || sourceMetrics is null
            || sourceEvidenceIds is null)
        {
            return false;
        }

        var metrics = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var metric in sourceMetrics)
        {
            if (metric.Key is null
                || metric.Value is null
                || !metrics.TryAdd(metric.Key, metric.Value))
            {
                return false;
            }
        }

        var evidenceIds = sourceEvidenceIds.ToArray();
        if (evidenceIds.Any(value => value is null))
            return false;

        assistantResult = new LogicalAssistantRunResult(
            scenarioId,
            selectedFlowId,
            overallVerdict,
            finalHumanResult,
            appliedFlags with { },
            new ReadOnlyDictionary<string, string>(metrics),
            evidenceIds,
            // At this step the output has NOT yet been handed to the owner, so there is no identifier here.
            null);
        return true;
    }

    private static string CreateRunId(string prefix)
        => $"{prefix}-{Guid.NewGuid():N}";

    private static OperationResult<LogicalAssistantRunResult> Cancelled()
        => OperationResult<LogicalAssistantRunResult>.Fail("Cancelled.", "CANCELLED");

    private static OperationResult<LogicalAssistantRunResult> FailedTopologyFlowExecution()
        => OperationResult<LogicalAssistantRunResult>.Fail(
            TopologyFlowExecutionFailedMessage,
            TopologyFlowExecutionFailedCode);

    private static OperationResult<LogicalAssistantRunResult> FailedTopologyFlowResultRequired()
        => OperationResult<LogicalAssistantRunResult>.Fail(
            TopologyFlowResultRequiredMessage,
            TopologyFlowResultRequiredCode);

    private static OperationResult<LogicalAssistantRunResult> FailedOrchestratorResultRequired()
        => OperationResult<LogicalAssistantRunResult>.Fail(
            "Logical orchestrator result is required.",
            "ORCHESTRATOR_FAILED");

    private static bool IsNonFatalAssistantException(Exception exception)
        => exception is not OutOfMemoryException
           && exception is not StackOverflowException
           && exception is not AccessViolationException
           && exception is not AppDomainUnloadedException
           && exception is not BadImageFormatException
           && !StringComparer.Ordinal.Equals(
               exception.GetType().FullName,
               "System.Threading.ThreadAbortException");

    private static OperationResult<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[]>
        SnapshotEdgeAuthorityPreload(
            IReadOnlyList<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>> edgeAuthorityPreload)
    {
        if (edgeAuthorityPreload is null)
        {
            return OperationResult<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[]>.Fail(
                "An explicit edge-authority preload is required.",
                EdgeAuthorityPreloadRequiredCode);
        }

        ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[] snapshot;
        try
        {
            var ownedEntries = new List<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>>();
            foreach (var entry in edgeAuthorityPreload)
            {
                if (entry is null)
                {
                    ownedEntries.Add(null!);
                    continue;
                }

                var descriptor = entry.Descriptor;
                var unit = entry.Unit;
                ownedEntries.Add(new ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>(
                    descriptor is null ? null! : descriptor with { },
                    unit));
            }

            snapshot = ownedEntries.ToArray();
        }
        catch (Exception exception) when (IsNonFatalPreloadException(exception))
        {
            return OperationResult<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[]>.Fail(
                "Edge-authority preload snapshot failed.",
                EdgeAuthorityPreloadSnapshotFailedCode);
        }

        var validation = ValidateEdgeAuthorityPreloadSnapshot(snapshot);
        return validation.IsSuccess
            ? OperationResult<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[]>.Ok(snapshot)
            : validation.MapError<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>[]>();
    }

    private static OperationResult<bool> ValidateEdgeAuthorityPreloadSnapshot(
        IReadOnlyList<ResolvedLogicalUnitRegistryEntry<EdgeAuthorityInput, EdgeAuthorityDecision>> snapshot)
    {
        if (snapshot.Count == 0)
            return InvalidEdgeAuthorityPreload();

        var unitIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in snapshot)
        {
            if (entry is null || entry.Descriptor is null || entry.Unit is null)
                return InvalidEdgeAuthorityPreload();

            var descriptor = entry.Descriptor;
            if (!IsCanonicalIdentity(descriptor.UnitId)
                || !StringComparer.Ordinal.Equals(descriptor.UnitRole, EdgeAuthorityRole)
                || !IsCanonicalIdentity(descriptor.DomainTag)
                || !IsCanonicalIdentity(descriptor.Version)
                || descriptor.InputType != typeof(EdgeAuthorityInput)
                || descriptor.OutputType != typeof(EdgeAuthorityDecision)
                || entry.Unit is not ILogicalUnit<EdgeAuthorityInput, EdgeAuthorityDecision>
                || !descriptor.IsLearned
                || !Enum.IsDefined(descriptor.TrustState)
                || descriptor.TrustState < LogicalUnitTrustState.Probationary
                || descriptor.TrustState == LogicalUnitTrustState.Rejected
                || descriptor.RegistrationOrder <= 0
                || StringComparer.Ordinal.Equals(descriptor.UnitId, PromptRoutingInputCompilerUnit.Id)
                || StringComparer.Ordinal.Equals(descriptor.UnitId, DomainClassifierUnit.Id)
                || !unitIds.Add(descriptor.UnitId))
            {
                return InvalidEdgeAuthorityPreload();
            }
        }

        return OperationResult<bool>.Ok(true);
    }

    private static OperationResult<bool> InvalidEdgeAuthorityPreload()
        => OperationResult<bool>.Fail(
            "Edge-authority preload is invalid.",
            EdgeAuthorityPreloadInvalidCode);

    private static OperationResult<LogicalOrchestratorAssistant> FailedEdgeAuthorityPreloadLoad()
        => OperationResult<LogicalOrchestratorAssistant>.Fail(
            "Edge-authority preload could not be loaded.",
            EdgeAuthorityPreloadLoadFailedCode);

    private static bool IsCanonicalIdentity(string value)
        => !string.IsNullOrWhiteSpace(value)
           && StringComparer.Ordinal.Equals(value, value.Trim());

    private static bool IsNonFatalPreloadException(Exception exception)
        => exception is not OperationCanceledException
           && exception is not OutOfMemoryException
           && exception is not StackOverflowException
           && exception is not AccessViolationException
           && exception is not AppDomainUnloadedException
           && exception is not BadImageFormatException
           && !StringComparer.Ordinal.Equals(
               exception.GetType().FullName,
               "System.Threading.ThreadAbortException");

    private static bool IsProjectWikiTrainingRoute(ProjectWikiRequestRouteKind routeKind)
        => routeKind is ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining
            or ProjectWikiRequestRouteKind.StackVersionTraining
            // Teaches the map of system boundaries: where the Angular client ends, where the .NET server begins and where the SQL (Structured Query Language) stored procedures lie. While this line was missing here, such a request was not considered a training one, went to the ordinary adaptive scenario, and the lesson did not reach its training handler.
            or ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining
            // Teaches the end-to-end graph of a business flow across stacks: the path from the client screen through the server call to the stored procedure. The absence of this line likewise left the request outside the training route, and its lesson did not reach its training handler.
            or ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining
            or ProjectWikiRequestRouteKind.CodeTraceTraining
            or ProjectWikiRequestRouteKind.EntityImpactTraining
            or ProjectWikiRequestRouteKind.DocumentationGeneratorTraining
            or ProjectWikiRequestRouteKind.QueryPlanningTraining
            or ProjectWikiRequestRouteKind.AnswerComposerTraining
            or ProjectWikiRequestRouteKind.ContextRoutingTraining
            or ProjectWikiRequestRouteKind.NegativeDpoTraining
            or ProjectWikiRequestRouteKind.AnswerVerifierTraining
            or ProjectWikiRequestRouteKind.TraceAggregatorTraining;
}
