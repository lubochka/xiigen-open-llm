// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// This file lives in the project Wiki domain: in the same place as the admitting unit and the training flow.
namespace ProjectWikiDomain;

// The project's common response wrapper: every result is returned in it, without exceptions for logic.
using AgentInfrastructure;

// The contracts of the hierarchy levels: the unit, the flow, their requests, responses and execution flags.
using AgentInfrastructure.Logical;

// The ordinary training caller: the only place in the product that asks the real admitting unit
// for the route decision and passes THIS SAME decision into the already
// existing narrow entry of the training flow.
//
// What was wrong before this file. The narrow entry of the training flow adapter already
// existed, and it already had the key of the stored decision declared, but in the product NOBODY
// wrote this key: both former cases called the orchestrator's narrow entry directly from tests,
// bypassing the ordinary path. Therefore an ordinary training request in the product always went into
// the former branch of the adapter, that is, the topic was chosen by the static router by the words of the
// request string, even when the trained state of the admitting unit was loaded.
//
// What this class deliberately does NOT do. It does not declare a new metadata key, does not introduce
// a decision type of its own, does not contain a second router and does not choose the topic by any word
// of the request string. The decision is made entirely by the admitting unit; here it is only
// carried over as is. Substituting "the gate is passed" or any other expected
// value is impossible here: the decision field is not read, not compared and not rewritten.
//
// Architectural boundary. This class itself is not a trainable unit and does not become a new level
// of the hierarchy: it is product wiring between two already existing
// permitted levels, the admitting unit of the ILogicalUnit level and the training flow
// of the ILogicalFlow level.
public sealed class ProjectWikiOrdinaryTrainingCaller
{
    // The identifying name of the ordinary caller for logs and reports.
    public const string CallerId = "project-wiki-ordinary-training-caller";

    // The real admitting route selection unit: it is exactly what decides whether the request is admitted.
    private readonly ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision> _requestRoutingUnit;

    // The already existing training flow adapter: its narrow entry accepts a ready decision.
    private readonly ILogicalFlow<string> _trainingFlow;

    // Both dependencies arrive through their contracts and not through concrete types: this way
    // a real loaded unit and a real product flow can be put in their place.
    public ProjectWikiOrdinaryTrainingCaller(
        // The admitting route selection unit: a real loaded unit is put here.
        ILogicalUnit<ProjectWikiRequestRoutingInput, ProjectWikiRequestRoutingDecision>? requestRoutingUnit = null,
        // The training flow: a real adapter with its own training orchestrator is put here.
        ILogicalFlow<string>? trainingFlow = null)
    {
        // Without a passed unit the ordinary product unit without a loaded state is taken:
        // it honestly answers "there is no trained snapshot" and does not invent a route.
        _requestRoutingUnit = requestRoutingUnit ?? new ProjectWikiRequestRoutingUnit();

        // Without a passed flow the ordinary product adapter with its own orchestrator is taken.
        _trainingFlow = trainingFlow ?? new ProjectWikiTrainingFlowAdapter();
    }

    // One ordinary training request: ask the admitting unit for a decision, put this
    // decision under the existing key and call the existing adapter.
    //
    // The arguments repeat the form of the orchestrator's already existing narrow entry, so no request
    // type of its own appears here. The trained state snapshot is passed as a separate
    // argument: it is exactly what makes the admitting unit loaded.
    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        // The run id: links the admitting unit's decision and the flow's answer in one trace.
        string runId,
        // The programmer's request string: the task content, not the source of the route choice.
        string prompt,
        // The artifact root: it is required and checked by the training flow adapter itself.
        string artifactRoot,
        // The trained state snapshot: it is exactly what makes the admitting unit loaded.
        ProjectWikiRequestRoutingModelSnapshot? loadedRoutingModelSnapshot = null,
        // The training batch id: the adapter itself will replace an empty value with its own mark.
        string batchId = "",
        // The model server address: the same default value as in the adapter.
        string serverBaseUrl = "https://models.local",
        // The training data root: needed only by the branches that read the training registry.
        string learningDataRoot = "",
        // The cancellation flag: a cancelled request asks nothing and calls nothing.
        CancellationToken cancellationToken = default)
    {
        // Cancellation is checked at the start in the same way and with the same reason code as in
        // the training flow adapter: a cancelled request asks nothing and calls nothing.
        if (cancellationToken.IsCancellationRequested)
            // A cancelled request is returned with the former reason code and calls no one.
            return OperationResult<LogicalFlowResult>.Fail("Cancelled.", "CANCELLED");

        // An empty request string is deliberately NOT checked here. This check is already made by the
        // admitting unit itself with its own reason code, and the artifact root is checked by the adapter. A second
        // check of the same kind would make their own branches unreachable through this path and
        // would replace their reason codes with its own.
        var admission = await _requestRoutingUnit.ExecuteAsync(
            // The request to the admitting unit: its own identifying set plus the request
            // string and the trained state snapshot. Nothing else interferes in the decision.
            new LogicalUnitRequest<ProjectWikiRequestRoutingInput>(
                // The run id is carried over unchanged so that the decision and the flow can be linked.
                runId,
                // The identifying names are taken from the unit itself, not invented here.
                ProjectWikiRequestRoutingUnit.UnitId,
                // The unit's role is its own constant; here it is only carried over.
                ProjectWikiRequestRoutingUnit.UnitRole,
                // The subject topic tag is also its own constant, without rewriting.
                ProjectWikiRequestRoutingUnit.DomainTag,
                // The input of the admitting unit: the request string and, if there is one, the trained state
                // snapshot. From this it computes the features, the scores, the margin and the confidence itself.
                new ProjectWikiRequestRoutingInput(prompt, loadedRoutingModelSnapshot),
                // Default execution flags: none of them changes the decision.
                new LogicalExecutionFlags(),
                // This caller does not pass any metadata of its own to the admitting unit.
                new Dictionary<string, object>(StringComparer.Ordinal)),
            // The cancellation flag is passed to the admitting unit so that cancellation works inside it as well.
            cancellationToken);

        // A refusal of the admitting unit itself is returned to the caller with the former code and the former
        // text: substituting a static topic choice for the refusal is forbidden here.
        if (!admission.IsSuccess)
            // The refusal is carried over as is: neither the reason code nor the text is substituted here.
            return admission.MapError<LogicalFlowResult>();

        // The decision is taken from the product AS IS: neither the state, nor the gate evidence, nor the route
        // kind, nor the target is read for substitution or overwritten. A deferred decision
        // is carried over as deferred, an admitted one as admitted.
        var retainedRoutingDecision = admission.Value!.Output;

        // The metadata of an ordinary request to the adapter. The key of the stored decision is the very one
        // already declared in the adapter; no key of its own appears here.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            // The artifact root: it is required and checked by the adapter itself.
            ["artifact_root"] = artifactRoot,

            // The training batch id is carried over as is; the adapter itself will replace an empty value.
            ["batch_id"] = batchId,

            // The model server address is carried over as is; the adapter itself will replace an empty value.
            ["server_base_url"] = serverBaseUrl,

            // The training data root is carried over as is; the adapter itself will replace an empty value.
            ["learning_data_root"] = learningDataRoot,

            // THE MAIN LINE OF THIS FILE: exactly the typed decision that the admitting unit
            // made is put under the already existing key of the stored decision.
            // It is by this key that the adapter takes the narrow entry instead of the former branch with
            // a static topic choice by the words of the request string.
            [ProjectWikiTrainingFlowAdapter.RetainedRoutingDecisionMetadataKey] = retainedRoutingDecision
        };

        // A call of the already existing adapter through the ordinary product entry. The adapter's answer
        // is returned to the caller unchanged, together with its metrics and warnings.
        return await _trainingFlow.ExecuteAsync(
            // An ordinary flow request: the same kind of request with which everyone else uses the flow.
            new LogicalFlowRequest<string>(
                // The same run id that was given to the admitting unit.
                runId,
                // The identifying names of the flow and the scenario are taken from the adapter itself.
                ProjectWikiTrainingFlowAdapter.FlowId,
                // The scenario name is also a constant of the adapter; here it is only carried over.
                ProjectWikiTrainingFlowAdapter.ScenarioId,
                // The request string goes into the flow as the task content, not as the source of the route.
                prompt,
                // Default execution flags, as for the admitting unit.
                new LogicalExecutionFlags(),
                // The metadata with the stored decision under the existing key.
                metadata),
            // The same cancellation flag is passed to the flow so that cancellation works inside it as well.
            cancellationToken);
    }
}
