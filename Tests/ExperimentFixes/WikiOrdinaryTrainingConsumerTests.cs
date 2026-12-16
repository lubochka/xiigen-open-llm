// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using ProjectWikiDomain;

// The ordinary wiki entry reaches the real consumer of the code trace.
// The old stop before the training is not closed by this case.
public sealed class WikiOrdinaryTrainingConsumerTests
{
    [Fact]
    public async Task OrdinaryEntryReachesCodeTraceRunnerAndRefusalsDoNotCallIt()
    {
        // A row that the static choice leads into a wiki answer and not into a code trace.
        // The training entry must carry the decision already taken into the code trace branch.
        const string prompt = "Add a field to entity Order; ask wiki for readers writers validators and tests.";
        var staticRoute = new ProjectWikiRequestRouterUnit().Route(prompt);
        Assert.True(staticRoute.IsSuccess, staticRoute.ErrorMessage);
        Assert.Equal(ProjectWikiRequestRouteKind.WikiQuestionAnswer, staticRoute.Value!.RouteKind);

        // The decision is supplied by the caller. The gate is already passed. The entry does not set it itself.
        var accepted = new ProjectWikiRequestRoutingDecision(
            ProjectWikiRequestRouteKind.CodeTraceTraining,
            CodeTraceBuilderUnit.UnitId,
            "Caller-supplied learned decision whose held-out gate already passes.",
            0.96,
            ["source_text"],
            [])
        {
            DecisionStatus = ProjectWikiRequestRoutingDecisionStatus.Selected,
            GateEvidence = CreatePassingGateEvidence()
        };
        Assert.True(accepted.CanStartTargetRunner);
        Assert.Null(ProjectWikiRequestRoutingTrainableModel.DescribeEvaluationGateRefusal(accepted.GateEvidence));

        // The same state "chosen", but the gate in the evidence is not passed.
        var selectedWithoutPassingGate = new ProjectWikiRequestRoutingDecision(
            ProjectWikiRequestRouteKind.CodeTraceTraining,
            CodeTraceBuilderUnit.UnitId,
            "Caller-supplied selected decision whose held-out gate did not pass.",
            0.96,
            ["source_text"],
            [])
        {
            DecisionStatus = ProjectWikiRequestRoutingDecisionStatus.Selected,
            GateEvidence = CreatePassingGateEvidence(heldOutGatePassed: false)
        };
        Assert.NotNull(ProjectWikiRequestRoutingTrainableModel.DescribeEvaluationGateRefusal(selectedWithoutPassingGate.GateEvidence));

        // A real consumer. The batch observer is empty, so the body of the pipeline goes further.
        // The request to stop stands after the verdict and does not replace the call itself.
        var runner = new CodeTraceBuilderTrainingRunner
        {
            ReturnVerdictBeforeMetricCampaign = true
        };
        var codeTrace = new CodeTraceBuilderTrainingPipeline(runner: runner);
        Assert.Null(codeTrace.ObservedBatch);
        var orchestrator = new ProjectWikiTrainingOrchestrator(codeTrace: codeTrace);
        var artifactRoot = Path.Combine(Path.GetTempPath(), $"wiki-ordinary-training-consumer-{Guid.NewGuid():N}");

        // An empty artifact root refuses before the dispatch.
        var missingRoot = await orchestrator.RunAsync(accepted, prompt, "");
        Assert.False(missingRoot.IsSuccess);
        Assert.Equal("ARTIFACT_ROOT_REQUIRED", missingRoot.ErrorCode);
        Assert.Equal(0, runner.TrainAndEvaluateCallCount);

        // There is no accepted decision. The refusal is named before the dispatch.
        var missingDecision = await orchestrator.RunAsync(
            (ProjectWikiRequestRoutingDecision?)null,
            prompt,
            artifactRoot);
        Assert.False(missingDecision.IsSuccess);
        Assert.Equal("ACCEPTED_LEARNED_ROUTING_DECISION_REQUIRED", missingDecision.ErrorCode);
        Assert.Equal(0, runner.TrainAndEvaluateCallCount);

        // A chosen decision with a gate that is not passed does not reach the training branch.
        var gateRefusal = await orchestrator.RunAsync(
            selectedWithoutPassingGate,
            prompt,
            artifactRoot,
            "ordinary-consumer-should-not-train");
        Assert.True(gateRefusal.IsSuccess, gateRefusal.ErrorMessage);
        Assert.Equal("ROUTED_REQUEST_ROUTING_DECISION_EVALUATION_GATE_NOT_ADMITTED", gateRefusal.Value!.Verdict);
        Assert.Equal(0, gateRefusal.Value.TrainingRowCount);
        Assert.Equal(0, runner.TrainAndEvaluateCallCount);

        // An ordinary caller of the flow passes the accepted decision into the ordinary training entry.
        var adapter = new ProjectWikiTrainingFlowAdapter(orchestrator);
        var dispatched = await adapter.ExecuteAsync(new LogicalFlowRequest<string>(
            "run-ordinary-code-trace-consumer",
            ProjectWikiTrainingFlowAdapter.FlowId,
            ProjectWikiTrainingFlowAdapter.ScenarioId,
            prompt,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                ["artifact_root"] = artifactRoot,
                ["batch_id"] = "code-trace-builder-batch-001",
                ["server_base_url"] = "https://models.local",
                [ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey] = accepted
            }));

        // The consumer is called once. The counter is kept by its own body.
        Assert.True(dispatched.IsSuccess, dispatched.ErrorMessage);
        Assert.Equal(1, runner.TrainAndEvaluateCallCount);
        Assert.Equal("retained_request_routing_decision", dispatched.Value!.Metrics["route_decision_source"]);
        Assert.Equal(nameof(ProjectWikiRequestRouteKind.CodeTraceTraining), dispatched.Value.Metrics["route_kind"]);
        Assert.Equal("50", dispatched.Value.Metrics["training_row_count"]);
        Assert.Equal("50", dispatched.Value.Metrics["held_out_row_count"]);
        Assert.Equal("trained_not_published", dispatched.Value.Metrics["training_status"]);
        Assert.Equal("", dispatched.Value.Metrics["manifest_path"]);
        Assert.False(dispatched.Value.Metrics.ContainsKey("dpo_accuracy"));
        Assert.False(dispatched.Value.Metrics.ContainsKey("dpo_heldout_accuracy"));
        Assert.NotEqual("STOPPED_BEFORE_TRAIN", dispatched.Value.OverallVerdict);
        Assert.True(
            dispatched.Value.OverallVerdict is "CODE_TRACE_BUILDER_GATE_PASSED" or "CODE_TRACE_BUILDER_GATE_FAILED",
            dispatched.Value.OverallVerdict);
        if (dispatched.Value.OverallVerdict == "CODE_TRACE_BUILDER_GATE_PASSED")
            Assert.Contains("code_trace_runner_verdict_returned_before_metric_campaign", dispatched.Value.Warnings);
        else
            Assert.Contains("code_trace_gate_failed_publication_skipped", dispatched.Value.Warnings);
    }

    // The gate evidence with trusted thresholds. The passing is set by the caller.
    private static ProjectWikiRequestRoutingGateEvidence CreatePassingGateEvidence(bool heldOutGatePassed = true)
        => new(
            "request-routing-ordinary-consumer-eval",
            50,
            50,
            1.0,
            1.0,
            0.90,
            false,
            heldOutGatePassed,
            false,
            ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            ProjectWikiRequestRoutingTrainableModel.MinimumWrongAnnotationRate,
            ProjectWikiRequestRoutingTrainableModel.MinimumAverageConfidence,
            ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin,
            ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence,
            ["semantic_quality_claimed=false_publication_blocked_until_semantic_gate_exists"]);
}
