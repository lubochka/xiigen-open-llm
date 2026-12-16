// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

using AgentInfrastructure;

public sealed class ProjectWikiTrainingOrchestrator
{
    private readonly ProjectWikiRequestRouterUnit _router;
    private readonly ProjectWikiRequestRoutingTrainingPipeline _requestRouting;
    private readonly StackAndVersionTrainingPipeline _stackAndVersion;
    private readonly SystemBoundaryMapperTrainingPipeline _systemBoundaryMapper;
    private readonly CrossStackBusinessFlowGraphTrainingPipeline _crossStackBusinessFlowGraph;
    private readonly CodeTraceBuilderTrainingPipeline _codeTrace;
    private readonly EntityImpactMapperTrainingPipeline _entityImpact;
    private readonly DocumentationGeneratorTrainingPipeline _documentationGenerator;
    private readonly ProjectWikiQueryPlanningTrainingPipeline _queryPlanning;
    private readonly ProjectWikiAnswerComposerTrainingPipeline _answerComposer;
    private readonly WikiContextRoutingTrainingPipeline _contextRouting;
    private readonly NegativeDpoGeneratorTrainingPipeline _negativeDpo;
    private readonly ProjectAnswerVerifierTrainingPipeline _answerVerifier;
    private readonly WikiTraceAggregatorTrainingPipeline _traceAggregator;
    private readonly WikiTraceAggregatorUnit _traceAggregatorUnit;

    public ProjectWikiTrainingOrchestrator(
        ProjectWikiRequestRouterUnit? router = null,
        ProjectWikiRequestRoutingTrainingPipeline? requestRouting = null,
        StackAndVersionTrainingPipeline? stackAndVersion = null,
        SystemBoundaryMapperTrainingPipeline? systemBoundaryMapper = null,
        CrossStackBusinessFlowGraphTrainingPipeline? crossStackBusinessFlowGraph = null,
        CodeTraceBuilderTrainingPipeline? codeTrace = null,
        EntityImpactMapperTrainingPipeline? entityImpact = null,
        DocumentationGeneratorTrainingPipeline? documentationGenerator = null,
        ProjectWikiQueryPlanningTrainingPipeline? queryPlanning = null,
        ProjectWikiAnswerComposerTrainingPipeline? answerComposer = null,
        WikiContextRoutingTrainingPipeline? contextRouting = null,
        NegativeDpoGeneratorTrainingPipeline? negativeDpo = null,
        ProjectAnswerVerifierTrainingPipeline? answerVerifier = null,
        WikiTraceAggregatorTrainingPipeline? traceAggregator = null,
        WikiTraceAggregatorUnit? traceAggregatorUnit = null)
    {
        _router = router ?? new ProjectWikiRequestRouterUnit();
        _requestRouting = requestRouting ?? new ProjectWikiRequestRoutingTrainingPipeline();
        _stackAndVersion = stackAndVersion ?? new StackAndVersionTrainingPipeline();
        _systemBoundaryMapper = systemBoundaryMapper ?? new SystemBoundaryMapperTrainingPipeline();
        _crossStackBusinessFlowGraph = crossStackBusinessFlowGraph ?? new CrossStackBusinessFlowGraphTrainingPipeline();
        _codeTrace = codeTrace ?? new CodeTraceBuilderTrainingPipeline();
        _entityImpact = entityImpact ?? new EntityImpactMapperTrainingPipeline();
        _documentationGenerator = documentationGenerator ?? new DocumentationGeneratorTrainingPipeline();
        _queryPlanning = queryPlanning ?? new ProjectWikiQueryPlanningTrainingPipeline();
        _answerComposer = answerComposer ?? new ProjectWikiAnswerComposerTrainingPipeline();
        _contextRouting = contextRouting ?? new WikiContextRoutingTrainingPipeline();
        _negativeDpo = negativeDpo ?? new NegativeDpoGeneratorTrainingPipeline();
        _answerVerifier = answerVerifier ?? new ProjectAnswerVerifierTrainingPipeline();
        _traceAggregator = traceAggregator ?? new WikiTraceAggregatorTrainingPipeline();
        _traceAggregatorUnit = traceAggregatorUnit ?? new WikiTraceAggregatorUnit();
    }

    public OperationResult<ProjectWikiTrainingLoopPlanResult> PlanNextTrainingAction(
        string learningDataRoot,
        WikiTraceAggregationResult? aggregation = null)
    {
        if (string.IsNullOrWhiteSpace(learningDataRoot))
            return OperationResult<ProjectWikiTrainingLoopPlanResult>.Fail("Learning data root is required.", "LEARNING_DATA_ROOT_REQUIRED");

        var registry = ProjectWikiTrainingAssetRegistry.LoadFromDataRoot(learningDataRoot);
        if (!registry.IsSuccess)
            return registry.MapError<ProjectWikiTrainingLoopPlanResult>();

        var continuationGate = registry.Value!.ValidateTrainingMayContinue();
        if (!continuationGate.IsSuccess)
            return continuationGate.MapError<ProjectWikiTrainingLoopPlanResult>();

        var selectedAggregation = aggregation ?? new WikiTraceAggregationResult(
            "registry-plan-only",
            0,
            0,
            1.0,
            [],
            [],
            false,
            0.50,
            ["selected_from_registry_statuses_without_live_trace_artifacts"]);
        var nextAction = _traceAggregatorUnit.SelectNextTrainingAction(selectedAggregation, registry.Value);
        if (!nextAction.IsSuccess)
            return nextAction.MapError<ProjectWikiTrainingLoopPlanResult>();

        var action = nextAction.Value!;
        var canStartNextBatch = !action.StopBlindTraining &&
                                !string.Equals(action.TargetUnitName, "NONE", StringComparison.Ordinal) &&
                                !string.Equals(action.TargetUnitName, "UNKNOWN", StringComparison.Ordinal) &&
                                !string.IsNullOrWhiteSpace(action.TargetUnitName);

        return OperationResult<ProjectWikiTrainingLoopPlanResult>.Ok(new ProjectWikiTrainingLoopPlanResult(
            learningDataRoot,
            registry.Value.Entries.Length,
            registry.Value.StatusCounts,
            action,
            SelectBatchStrategyForUnit(action.TargetUnitName),
            canStartNextBatch,
            selectedAggregation.Warnings));
    }

    public async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> RunAsync(
        string prompt,
        string artifactRoot,
        string batchId = "",
        string serverBaseUrl = "https://models.local",
        string learningDataRoot = "",
        CancellationToken ct = default)
        => await RunCoreAsync(
            prompt,
            artifactRoot,
            batchId,
            serverBaseUrl,
            learningDataRoot,
            negativeDpoRepositoryOwnedDpo: null,
            negativeDpoRepositoryOwnedModel: null,
            ct);

    // The ordinary training entry. The caller passes an already made learned decision.
    // After the same checks of the artifact root, the registry and the continuation the decision goes
    // to the dispatch. The static router does not replace this decision. Admission is not
    // assigned here, and the gate passed flag is not set.
    public async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> RunAsync(
        ProjectWikiRequestRoutingDecision? acceptedLearnedDecision,
        string prompt,
        string artifactRoot,
        string batchId = "",
        string serverBaseUrl = "https://models.local",
        string learningDataRoot = "",
        CancellationToken ct = default)
        // The common entry of the former RunAsync, but with the flag of the ordinary training path.
        => await RunCoreAsync(
            prompt,
            artifactRoot,
            batchId,
            serverBaseUrl,
            learningDataRoot,
            // This entry has no set of negative pairs of its own.
            negativeDpoRepositoryOwnedDpo: null,
            // This entry has no negative pair model snapshot of its own.
            negativeDpoRepositoryOwnedModel: null,
            ct,
            // The caller's decision is passed as is, without recomputing the topic.
            acceptedLearnedDecision,
            // This call is the ordinary training entry, not the former static one.
            ordinaryLearnedEntry: true);

    // The narrow entry for an ALREADY MADE route decision. It takes the decision as
    // given and does not choose the topic anew: neither by the request string, nor by a substring
    // of the unit name, nor by the expected label of a test. The former entry RunAsync keeps its
    // behaviour in full; this entry is added next to it, not in its place.
    public async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> RunRoutedAsync(
        ProjectWikiRequestRoutingDecision decision,
        string prompt,
        string artifactRoot,
        string batchId = "",
        string serverBaseUrl = "https://models.local",
        string learningDataRoot = "",
        CancellationToken ct = default)
    {
        // The decision is a mandatory input of exactly this entry. Substituting
        // a static choice for a missing decision is forbidden here by the contract, so
        // a missing decision is an honest refusal with its own code.
        if (decision is null)
            return OperationResult<ProjectWikiTrainingOrchestratorResult>.Fail(
                "Retained request routing decision is required.",
                "ROUTED_REQUEST_ROUTING_DECISION_REQUIRED");

        // The very same preconditions as in the former entry: cancellation, the artifact root,
        // the registry, the right of continuation and the rejected continuation candidates.
        var preconditions = ValidateRunPreconditions(artifactRoot, learningDataRoot, ct);
        // A refusal of the preconditions is returned with the former code and the former text.
        if (!preconditions.IsSuccess)
            return preconditions.MapError<ProjectWikiTrainingOrchestratorResult>();

        // Next comes the part shared with the ordinary training entry: the empty string, the admission and the dispatch.
        return await ContinueWithRetainedDecisionAsync(
            decision,
            prompt,
            artifactRoot,
            batchId,
            serverBaseUrl,
            // The narrow entry does not bring negative pairs of its own.
            negativeDpoRepositoryOwnedDpo: null,
            // The narrow entry does not bring a negative pair snapshot of its own.
            negativeDpoRepositoryOwnedModel: null,
            ct);
    }

    // The common part after the preconditions: the empty string, the refusal of a decision that was not admitted
    // and the dispatch of an already made one. This part does not choose the topic. It does not set the gate
    // passed flag: the admission is asked of the already existing check.
    private async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> ContinueWithRetainedDecisionAsync(
        ProjectWikiRequestRoutingDecision decision,
        string prompt,
        string artifactRoot,
        string batchId,
        string serverBaseUrl,
        NegativeDpoGeneratorRepositoryOwnedDpoDatasetContext?
            negativeDpoRepositoryOwnedDpo,
        NegativeDpoGeneratorRepositoryOwnedModelCheckpointContext?
            negativeDpoRepositoryOwnedModel,
        CancellationToken ct)
    {
        // An empty request string remains the same refusal as in the former entry:
        // there the static router made this check, here it is kept verbatim.
        // The string itself is used ONLY as the task content and for the input check:
        // the route kind is not derived from it, otherwise this would be a second choice by the string.
        if (string.IsNullOrWhiteSpace(prompt))
            return OperationResult<ProjectWikiTrainingOrchestratorResult>.Fail("Prompt is required.", "PROMPT_REQUIRED");

        // The product admission to training belongs to the admitting unit itself, and
        // a route decision alone does not create it. A deferred decision, a second pass
        // and a missing admission stop the path HERE, before the only place
        // where the training branches are called at all, so there will be zero trainer calls.
        if (!decision.CanStartTargetRunner)
            return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
                // The decision itself is kept in the result unchanged: the reader sees
                // exactly the decision that was made by the admitting unit.
                decision,
                // The batch id is the former one when it was given, otherwise a telling mark that
                // no training batch was created.
                SelectBatchId(batchId, "routed-decision-not-admitted-no-training-batch"),
                // The target stays named by the decision even when training did not start.
                decision.TargetUnitId,
                // A separate readable verdict for exactly this reason: it coincides neither
                // with the refusal of a non-training route nor with a training success.
                "ROUTED_REQUEST_ROUTING_DECISION_NOT_ADMITTED_FOR_TRAINING",
                // Zero training rows, zero held-out rows and all zero metrics:
                // nothing was measured because nothing was run.
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                // The capability passport is not published: there is nothing to publish.
                null,
                // The next action for a person: return the deferred decision to the caller and
                // do not choose the topic anew by the request string.
                "Return the deferred routing decision to its caller; do not run a training batch and do not re-choose the route by prompt text.",
                // The warnings of the decision are kept, and the identifying data of this call is
                // added to them: the source of the route, the state
                // of the decision, the gate evidence and the target, so that the reason can be told apart.
                Combine(
                    decision.Warnings,
                    [
                        "routed_training_decision_not_admitted_for_training",
                        "routed_decision_status=" + decision.DecisionStatus,
                        "routed_decision_source=retained_request_routing_decision",
                        "routed_decision_gate_evaluation_id=" + (decision.GateEvidence?.EvaluationId ?? "none"),
                        "routed_decision_target_unit_id=" + decision.TargetUnitId,
                        "routed_decision_static_router_not_consulted"
                    ])));

        // The second gate of the same entry, and this is the main thing in this edit. The state "selected"
        // is not an admission: previously only the state check stood before the training
        // dispatch, so a decision with the status "selected" and WITHOUT quality gate
        // evidence reached the dispatch. The decision is made by the admitting unit itself by
        // the TRUSTED thresholds of its own file; here this check is only asked.
        // The topic choice is not repeated in the process: the check is passed the gate evidence
        // and not the request string, so no second route choice by words arises.
        // This same check names missing evidence as its FIRST reason,
        // so null evidence and a failed check are closed by one call.
        var admissionRefusal = ProjectWikiRequestRoutingTrainableModel
            .DescribeEvaluationGateRefusal(decision.GateEvidence);

        // A non-null refusal stops the path HERE, before the only place where the training
        // branches are called at all, so there will be zero trainer calls.
        if (admissionRefusal is not null)
            return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
                // The decision itself is kept in the result unchanged: the reader sees
                // exactly the decision that arrived at the input.
                decision,
                // The batch id is the former one when it was given, otherwise a telling mark that
                // no training batch was created precisely because of the admission gate.
                SelectBatchId(batchId, "routed-decision-evaluation-gate-not-admitted-no-training-batch"),
                // The target stays named by the decision even when training did not start.
                decision.TargetUnitId,
                // Its own reason code: it coincides neither with the refusal of the already
                // existing deferred case, nor with the refusal of a non-training route,
                // nor with a training success, so the reason can be told apart in the metrics and in the log.
                "ROUTED_REQUEST_ROUTING_DECISION_EVALUATION_GATE_NOT_ADMITTED",
                // Zero training rows, zero held-out rows and all zero metrics:
                // nothing was measured because nothing was run.
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                // The capability passport is not published: there is nothing to publish.
                null,
                // The next action for a person. The human phrase is taken from the
                // admitting check itself, so the reader sees the exact refusal reason and
                // not only the general verdict.
                admissionRefusal.Value.Reason +
                " Return the decision to its caller for a second pass through the admitting unit;" +
                " do not run a training batch and do not re-choose the route by prompt text.",
                // The warnings of the decision are kept, and the identifying data
                // of this call is added to them.
                Combine(
                    decision.Warnings,
                    [
                        // The general mark of exactly this reason stands first.
                        "routed_training_decision_evaluation_gate_not_admitted",
                        // The exact gate field is named by the admitting check itself.
                        admissionRefusal.Value.Warning,
                        // The state of the decision: it shows that it was precisely an admitting one.
                        "routed_decision_status=" + decision.DecisionStatus,
                        // The source of the route is the stored decision, not a static choice.
                        "routed_decision_source=retained_request_routing_decision",
                        // The gate evidence of the trained state by which
                        // the decision was made; when it is absent, an explicit "none".
                        "routed_decision_gate_evaluation_id=" + (decision.GateEvidence?.EvaluationId ?? "none"),
                        // The target of the decision is named separately from the verdict.
                        "routed_decision_target_unit_id=" + decision.TargetUnitId,
                        // A direct statement that the static topic choice was not asked.
                        "routed_decision_static_router_not_consulted"
                    ])));

        // An admitted decision goes to the very same dispatch and to the same training branches as
        // the former entry: one and the same actual arguments, the same behaviour of the branches.
        return await DispatchTrainingByDecisionAsync(
            decision,
            artifactRoot,
            batchId,
            serverBaseUrl,
            // The negative pairs come from the caller, if it passed them.
            negativeDpoRepositoryOwnedDpo,
            // The negative pair model snapshot comes from the same caller.
            negativeDpoRepositoryOwnedModel,
            ct);
    }

    public async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>>
        RunWithRepositoryOwnedNegativeDpoAsync(
        string prompt,
        string artifactRoot,
        NegativeDpoGeneratorRepositoryOwnedDpoDatasetContext?
            negativeDpoRepositoryOwnedDpo,
            string batchId = "",
            string serverBaseUrl = "https://models.local",
            string learningDataRoot = "",
            CancellationToken ct = default)
        // WHY: existing callers that learned the DPO-dataset context overload
        // keep compiling, but the live route still fails closed because a saved
        // model continuation context is now required before any training.
        => await RunWithRepositoryOwnedNegativeDpoAsync(
            prompt,
            artifactRoot,
            negativeDpoRepositoryOwnedDpo,
            NegativeDpoGeneratorRepositoryOwnedModelCheckpointContext
                .Disabled,
            batchId,
            serverBaseUrl,
            learningDataRoot,
            ct);

    public async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>>
        RunWithRepositoryOwnedNegativeDpoAsync(
        string prompt,
        string artifactRoot,
        NegativeDpoGeneratorRepositoryOwnedDpoDatasetContext?
            negativeDpoRepositoryOwnedDpo,
        NegativeDpoGeneratorRepositoryOwnedModelCheckpointContext?
            negativeDpoRepositoryOwnedModel,
        string batchId = "",
        string serverBaseUrl = "https://models.local",
        string learningDataRoot = "",
        CancellationToken ct = default)
        => await RunCoreAsync(
            prompt,
            artifactRoot,
            batchId,
            serverBaseUrl,
            learningDataRoot,
            negativeDpoRepositoryOwnedDpo,
            negativeDpoRepositoryOwnedModel,
            ct);

    private async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> RunCoreAsync(
        string prompt,
        string artifactRoot,
        string batchId,
        string serverBaseUrl,
        string learningDataRoot,
        NegativeDpoGeneratorRepositoryOwnedDpoDatasetContext?
            negativeDpoRepositoryOwnedDpo,
        NegativeDpoGeneratorRepositoryOwnedModelCheckpointContext?
            negativeDpoRepositoryOwnedModel,
        CancellationToken ct,
        ProjectWikiRequestRoutingDecision? acceptedLearnedDecision = null,
        bool ordinaryLearnedEntry = false)
    {
        // The former preconditions of the former entry now live in one common place,
        // so that the new narrow entry physically cannot check less than this.
        var preconditions = ValidateRunPreconditions(artifactRoot, learningDataRoot, ct);
        // Any refusal of the preconditions is returned with the former code and the former text:
        // the meaning and the strictness of the checks did not change, only their place did.
        if (!preconditions.IsSuccess)
            return preconditions.MapError<ProjectWikiTrainingOrchestratorResult>();

        // The ordinary training entry, after the same checks, does not ask the static router.
        if (ordinaryLearnedEntry)
        {
            // There is no accepted decision: the refusal is named before the dispatch and before any topic choice.
            if (acceptedLearnedDecision is null)
                return OperationResult<ProjectWikiTrainingOrchestratorResult>.Fail(
                    "An accepted learned routing decision is required.",
                    "ACCEPTED_LEARNED_ROUTING_DECISION_REQUIRED");

            // The already made decision goes to the common dispatch. The static router does not replace it.
            return await ContinueWithRetainedDecisionAsync(
                acceptedLearnedDecision,
                prompt,
                artifactRoot,
                batchId,
                serverBaseUrl,
                negativeDpoRepositoryOwnedDpo,
                negativeDpoRepositoryOwnedModel,
                ct);
        }

        // The static topic choice by the request string remains exactly here and only
        // in the former entry without a learned decision: the ordinary training entry does not call it.
        var routed = _router.Route(prompt);
        if (!routed.IsSuccess)
            return routed.MapError<ProjectWikiTrainingOrchestratorResult>();

        // From here on both entries go through one and the same dispatch by an already ready decision and
        // pass one and the same actual arguments to the training branches; only
        // the source of the decision differs: the static router here, the stored decision there.
        return await DispatchTrainingByDecisionAsync(
            routed.Value!,
            artifactRoot,
            batchId,
            serverBaseUrl,
            negativeDpoRepositoryOwnedDpo,
            negativeDpoRepositoryOwnedModel,
            ct);
    }

    // The common preconditions of both entries: cancellation, the mandatory artifact root,
    // loading the training asset registry, the right to continue training and the absence
    // of rejected continuation candidates. The method is shared deliberately: this way the new entry
    // cannot weaken a single check of the former one.
    private static OperationResult<bool> ValidateRunPreconditions(
        string artifactRoot,
        string learningDataRoot,
        CancellationToken ct)
    {
        // Cancellation is checked first: cancelled work must not be continued.
        if (ct.IsCancellationRequested)
            return OperationResult<bool>.Fail("Training orchestration cancelled.", "TRAINING_ORCHESTRATION_CANCELLED");

        // The artifact root is mandatory: without it a training branch has nowhere to write.
        if (string.IsNullOrWhiteSpace(artifactRoot))
            return OperationResult<bool>.Fail("Artifact root is required.", "ARTIFACT_ROOT_REQUIRED");

        // The training data root is optional, but if it is named, the registry and the right
        // of continuation are checked in full, as before.
        if (!string.IsNullOrWhiteSpace(learningDataRoot))
        {
            // The training asset registry is read from the named root.
            var registry = ProjectWikiTrainingAssetRegistry.LoadFromDataRoot(learningDataRoot);
            // An unreadable registry is a refusal with the former registry error code.
            if (!registry.IsSuccess)
                return registry.MapError<bool>();

            // A separate gate: whether this registry is permitted to continue training.
            var continuationGate = registry.Value!.ValidateTrainingMayContinue();
            // A closed continuation gate is a refusal with its own reason.
            if (!continuationGate.IsSuccess)
                return continuationGate.MapError<bool>();

            // The rejected continuation candidates are listed separately.
            var rejectedContinuations = registry.Value.RejectedContinuationCandidates();
            // Even one rejected candidate forbids any training here.
            if (rejectedContinuations.Length > 0)
                return OperationResult<bool>.Fail(
                    $"Registry contains {rejectedContinuations.Length} rejected checkpoint continuation candidates.",
                    "REJECTED_CHECKPOINT_CONTINUATION_CANDIDATES");
        }

        // All preconditions are passed: the caller may go on to the dispatch.
        return OperationResult<bool>.Ok(true);
    }

    // The dispatch of the training branches by an ALREADY MADE decision. This is the former switch from
    // RunCoreAsync, moved without changing the branches and their arguments: it does not choose
    // the topic, it only executes the already chosen route kind.
    private async Task<OperationResult<ProjectWikiTrainingOrchestratorResult>> DispatchTrainingByDecisionAsync(
        ProjectWikiRequestRoutingDecision decision,
        string artifactRoot,
        string batchId,
        string serverBaseUrl,
        NegativeDpoGeneratorRepositoryOwnedDpoDatasetContext?
            negativeDpoRepositoryOwnedDpo,
        NegativeDpoGeneratorRepositoryOwnedModelCheckpointContext?
            negativeDpoRepositoryOwnedModel,
        CancellationToken ct)
    {
        // Below are the former training branches in their former form, by the route kind of the decision.
        return decision.RouteKind switch
        {
            ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining => FromRequestRouting(
                decision,
                await _requestRouting.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "project-wiki-request-routing-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.StackVersionTraining => FromStackAndVersion(
                decision,
                await _stackAndVersion.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "stack-version-classifier-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining => FromSystemBoundaryMapper(
                decision,
                await _systemBoundaryMapper.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "system-boundary-mapper-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining => FromCrossStackBusinessFlowGraph(
                decision,
                await _crossStackBusinessFlowGraph.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "cross-stack-business-flow-graph-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.CodeTraceTraining => FromCodeTrace(
                decision,
                await _codeTrace.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "code-trace-builder-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.EntityImpactTraining => FromEntityImpact(
                decision,
                await _entityImpact.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "entity-impact-mapper-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.DocumentationGeneratorTraining => FromDocumentationGenerator(
                decision,
                await _documentationGenerator.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "documentation-generator-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.QueryPlanningTraining => FromQueryPlanning(
                decision,
                await _queryPlanning.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "project-wiki-query-planning-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.AnswerComposerTraining => FromAnswerComposer(
                decision,
                await _answerComposer.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "project-wiki-answer-composer-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.ContextRoutingTraining => FromContextRouting(
                decision,
                await _contextRouting.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "wiki-context-routing-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.NegativeDpoTraining => FromNegativeDpo(
                decision,
                negativeDpoRepositoryOwnedDpo is null
                    ? await _negativeDpo.RunOneBatchAsync(
                        artifactRoot,
                        SelectBatchId(batchId, "negative-dpo-generator-batch-001"),
                        serverBaseUrl,
                        ct)
                    : await _negativeDpo.RunRepositoryOwnedBatchAsync(
                        negativeDpoRepositoryOwnedDpo,
                        negativeDpoRepositoryOwnedModel ??
                        NegativeDpoGeneratorRepositoryOwnedModelCheckpointContext
                            .Disabled,
                        artifactRoot,
                        SelectBatchId(batchId, "negative-dpo-generator-batch-001"),
                        serverBaseUrl,
                        ct)),
            ProjectWikiRequestRouteKind.AnswerVerifierTraining => FromAnswerVerifier(
                decision,
                await _answerVerifier.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "project-answer-verifier-batch-001"), serverBaseUrl, ct)),
            ProjectWikiRequestRouteKind.TraceAggregatorTraining => FromTraceAggregator(
                decision,
                await _traceAggregator.RunOneBatchAsync(artifactRoot, SelectBatchId(batchId, "wiki-trace-aggregator-batch-001"), serverBaseUrl, ct)),
            _ => OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
                decision,
                SelectBatchId(batchId, "no-training-batch"),
                decision.TargetUnitId,
                "REQUEST_ROUTE_NOT_TRAINING_PIPELINE",
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                null,
                "Route the request to the selected documentation, answer, validation, or main orchestrator path; do not run a training batch for this prompt.",
                Combine(decision.Warnings, ["training_orchestrator_rejected_non_training_route"])))
        };
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromRequestRouting(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<ProjectWikiRequestRoutingTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            run.RouteAccuracy,
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromStackAndVersion(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<StackAndVersionTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.RuntimeAccuracy, run.TargetFrameworkAccuracy, run.LanguageVersionAccuracy, run.ProjectStyleAccuracy),
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? [])));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromCodeTrace(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<CodeTraceBuilderTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.MethodRecall, run.CallEdgeRecall, run.ValueFlowRecall),
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromSystemBoundaryMapper(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<SystemBoundaryMapperTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.BoundaryEdgeAccuracy, run.UnknownBoundaryAccuracy, run.EvidenceGroundingRate),
            run.EvidenceGroundingRate,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromCrossStackBusinessFlowGraph(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<CrossStackBusinessFlowGraphTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.ClientToStoredProcedurePathRecall, run.ClientServerEdgeRecall, run.StoredProcedureEdgeRecall, run.EvidenceGroundingRate),
            run.EvidenceGroundingRate,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromEntityImpact(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<EntityImpactMapperTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.EvidenceRecall, run.TouchpointRecall),
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromDocumentationGenerator(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<DocumentationGeneratorTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            run.RequiredFieldCoverage,
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromQueryPlanning(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<ProjectWikiQueryPlanningTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.QueryPlanAccuracy, run.RequiredTouchpointRecall, run.MultiHopSequenceAccuracy, run.MissingEvidenceDetection),
            run.AverageAnswerReadinessScore,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromAnswerComposer(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<ProjectWikiAnswerComposerTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.ExactEvidenceAccuracy, run.CitationAccuracy, run.AnswerShapeAccuracy, run.MissingEvidenceAbstentionAccuracy),
            run.EvidenceGroundingSecondaryScore(),
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromContextRouting(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<ProjectWikiContextRoutingTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.RouteAccuracy, run.PreCheckAccuracy),
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromNegativeDpo(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<NegativeDpoGeneratorTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.ChosenRejectedSeparationRate, run.WrongAnnotationRate, run.EvidenceGroundingRate, run.RejectedDefectAccuracy, run.NegativeTypeCoverageRate),
            run.NegativeTypeCoverageRate,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.RepositoryOwnedModelCheckpointEvidence is not null ||
            value.DpoMetrics is null
                ? null
                : Path.Combine(
                    value.DpoMetrics.ResultRoot,
                    "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath,
            BuildRepositoryOwnedDpoDatasetEvidence(
                value.RepositoryOwnedDpoDataset),
            value.RepositoryOwnedModelCheckpointEvidence));
    }

    private static ProjectWikiRepositoryOwnedDpoDatasetEvidence?
        BuildRepositoryOwnedDpoDatasetEvidence(
            NegativeDpoGeneratorRepositoryOwnedDpoDatasetTrainingBatch?
                dataset)
        => dataset is null
            ? null
            : new ProjectWikiRepositoryOwnedDpoDatasetEvidence(
                dataset.Source,
                dataset.ManifestRelativePath,
                dataset.ManifestSha256,
                dataset.ReopenedProjectPairsSha256);

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromAnswerVerifier(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<ProjectAnswerVerifierTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.PassFailAccuracy, run.WarningSetAccuracy),
            run.AverageCitationAccuracy,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static OperationResult<ProjectWikiTrainingOrchestratorResult> FromTraceAggregator(
        ProjectWikiRequestRoutingDecision decision,
        OperationResult<WikiTraceAggregatorTrainingPipelineResult> result)
    {
        if (!result.IsSuccess)
            return result.MapError<ProjectWikiTrainingOrchestratorResult>();
        var value = result.Value!;
        var run = value.TrainingRun;
        return OperationResult<ProjectWikiTrainingOrchestratorResult>.Ok(new ProjectWikiTrainingOrchestratorResult(
            decision,
            value.BatchId,
            decision.TargetUnitId,
            run.Verdict,
            run.TrainingRowCount,
            run.HeldOutRowCount,
            Min(run.FailedUnitAccuracy, run.RemediationAccuracy, run.StopDecisionAccuracy),
            run.AverageConfidence,
            run.WrongAnnotationRate,
            run.CpuMilliseconds,
            run.PeakWorkingSetMb,
            run.ElapsedMilliseconds,
            value.Publication?.GeneratedCapabilityManifestPath,
            value.NextAction,
            Combine(decision.Warnings, value.Warnings, value.Publication?.Warnings ?? []),
            value.DpoMetrics?.FinalLoss,
            value.DpoMetrics?.FinalAccuracy,
            value.DpoMetrics?.FinalRewardMargin,
            value.DpoMetrics?.HeldOutLoss,
            value.DpoMetrics?.HeldOutAccuracy,
            value.DpoMetrics?.HeldOutRewardMargin,
            value.DpoMetrics is null ? null : Path.Combine(value.DpoMetrics.ResultRoot, "project-wiki-dpo-metric-summary.json"),
            value.DpoMetrics?.AverageCpuPercent,
            value.DpoMetrics?.TotalCpuTimeMs,
            value.DpoMetrics?.PeakWorkingSetMb,
            value.DpoMetrics?.TotalElapsedMs,
            value.DpoMetrics?.PairDiagnosticsPath));
    }

    private static string SelectBatchId(string requested, string fallback)
        => string.IsNullOrWhiteSpace(requested) ? fallback : requested;

    private string SelectBatchStrategyForUnit(string unitName)
        => unitName switch
        {
            "ProjectWikiRequestRouterUnit" => "build_50_project_wiki_request_routing_rows",
            "StackAndVersionClassifierUnit" => "build_50_stack_and_version_classifier_rows",
            "SystemBoundaryMapperUnit" => "build_50_system_boundary_mapper_rows",
            "CodeTraceBuilderUnit" => "build_50_code_trace_builder_rows",
            "EntityImpactMapperUnit" => "build_50_entity_impact_mapper_rows",
            "DocumentationGeneratorUnit" => "build_50_documentation_generator_rows",
            "NegativeDpoGenerator" => "build_50_negative_dpo_generator_rows",
            "CrossStackBusinessFlowGraphUnit" => "build_50_cross_stack_business_flow_graph_rows",
            "ProjectWikiQueryPlanningFlow" => "build_50_project_wiki_query_planning_rows",
            "ProjectWikiAnswerComposer" => "build_50_project_wiki_answer_composer_rows",
            "WikiContextRoutingUnit" => "build_50_wiki_context_routing_rows",
            "ProjectAnswerVerifier" => "build_50_project_answer_verifier_rows",
            "WikiTraceAggregator" => "build_50_wiki_trace_aggregator_rows",
            _ => "manual_architect_review_required"
        };

    private static double Min(params double[] values)
        => values.Length == 0 ? 0 : values.Min();

    private static string[] Combine(params string[][] groups)
        => groups.SelectMany(group => group).Where(item => !string.IsNullOrWhiteSpace(item)).Distinct(StringComparer.Ordinal).ToArray();
}

file static class ProjectWikiTrainingMetricExtensions
{
    public static double EvidenceGroundingSecondaryScore(this ProjectWikiAnswerComposerTrainingRunResult run)
        => (run.ExactEvidenceAccuracy + run.CitationAccuracy + run.AnswerShapeAccuracy + run.MissingEvidenceAbstentionAccuracy) / 4.0;
}
