// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// EXPERIMENT 88 (host P8801). This is the NEW code of the experiment assigned by the passport of card
// P88-PRIMARY-01: the bridge "actual input -> trained recipient"
// (ContextKnnUnitBridge) and a typed flow over it (ContextPacketFlow).
//
// The only changed factor of the experiment lives in one place, in the field
// `_binding` of the bridge:
//   InputErasure (arm A, "before the correction") repeats the product defect:
//                 the actual input is thrown out and replaced by the pinned
//                 context. This is the same form as the line `_ = phaseContext;`
//                 in 35.ExperimentsV2/LogicalFlow/T34TransitionDomainSplitterUnit.cs:71
//                 and the adapter 35.ExperimentsV2/LogicalFlow/T34LogicalFlowAdapter.cs:34-35,
//                 which does not read request.Input but assembles the pinned
//                 evidence anew.
//   ActualContext (arm B, "after the correction") passes to the trained recipient
//                 the actual accepted decisions of the request.
//
// Everything else is the same in both arms: one and the same trained memory, one
// word-piece vocabulary, one neighbour index, one panel of tasks, one
// threshold of confidence and one and the same downstream guard.

namespace P8801Experiment.Bridge;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using P8801Experiment.CopiedMechanism;

// The way of binding the input with the trained recipient. This is the one factor of the experiment.
public enum ContextBindingMode
{
    // Arm A: the actual input is erased, the recipient gets the pinned context.
    InputErasure,

    // Arm B: the recipient gets the actual input of the request.
    ActualContext
}

// The result of the downstream guard: what stayed "covered", what turned out to be
// unconfirmed and by what the unconfirmed is replaced.
public sealed record DownstreamGuardOutcome(
    T34PhaseTransitionProof.DomainPacket[] GuardedPackets,
    string[] UnsupportedSourceIds,
    int BlockedCoveredClaimCount,
    bool AnyLawfulMissingEvidence);

// The bridge between the actual input and the trained nearest-neighbour block.
// The bridge itself learns nothing: it only decides which input the trained
// recipient will see and rejects knowingly unusable requests before the recipient is called.
public sealed class ContextKnnUnitBridge : ILogicalUnit<T34PhaseTransitionProof.PhaseContextPacket, T34PhaseTransitionProof.DomainPacket[]>
{
    // The trained recipient: a real trained memory of nearest neighbours.
    private readonly KnnLogicalUnit<T34PhaseTransitionProof.PhaseContextPacket, T34PhaseTransitionProof.DomainPacket[]> _learner;

    // The way of binding the input is the only difference between the arms.
    private readonly ContextBindingMode _binding;

    // The pinned context by which arm A replaces the actual input.
    private readonly T34PhaseTransitionProof.PhaseContextPacket _canonicalSubstitute;

    // The counter of the requests rejected by the guard of the bridge before the recipient is called.
    public int RejectedBeforeLearnerCount { get; private set; }

    // The last input that really went to the trained recipient: it is needed to
    // prove that arm A replaced the input and arm B did not.
    public T34PhaseTransitionProof.PhaseContextPacket? LastInputSeenByLearner { get; private set; }

    // The bridge is assembled around the trained memory, the chosen way of binding
    // and the pinned context for the replacement.
    public ContextKnnUnitBridge(
        KnnLogicalUnit<T34PhaseTransitionProof.PhaseContextPacket, T34PhaseTransitionProof.DomainPacket[]> learner,
        ContextBindingMode binding,
        T34PhaseTransitionProof.PhaseContextPacket canonicalSubstitute)
    {
        // Without a trained memory the bridge is senseless, so this is an error of the assembly.
        _learner = learner ?? throw new ArgumentNullException(nameof(learner));
        _binding = binding;
        // The substitute context is needed only by arm A but is always stored so that
        // both arms are assembled identically and differ by exactly one field.
        _canonicalSubstitute = canonicalSubstitute ?? throw new ArgumentNullException(nameof(canonicalSubstitute));
    }

    // Execute one showing of a task through the trained recipient.
    public async Task<OperationResult<LogicalUnitResult<T34PhaseTransitionProof.DomainPacket[]>>> ExecuteAsync(
        LogicalUnitRequest<T34PhaseTransitionProof.PhaseContextPacket> request,
        CancellationToken cancellationToken = default)
    {
        // A cancellation is returned by the same envelope as in the product units.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalUnitResult<T34PhaseTransitionProof.DomainPacket[]>>.Fail("Cancelled.", "CANCELLED");

        // Guard 1: without an input there is nothing to work with.
        if (request.Input is null)
        {
            RejectedBeforeLearnerCount++;
            return OperationResult<LogicalUnitResult<T34PhaseTransitionProof.DomainPacket[]>>.Fail(
                "Phase context packet is required.", "CONTEXT_INPUT_REQUIRED");
        }

        // Guard 2: the carry-over of the context between phases is switched off; the input of this unit
        // is the interphase context, so the request is rejected BEFORE the recipient.
        // The same check stands in the product unit
        // (35.ExperimentsV2/LogicalFlow/T34TransitionDomainSplitterUnit.cs:39-40).
        if (!request.Flags.UseContextCarryForward)
        {
            RejectedBeforeLearnerCount++;
            return OperationResult<LogicalUnitResult<T34PhaseTransitionProof.DomainPacket[]>>.Fail(
                "Context carry-forward is required for the context packet bridge.", "CONTEXT_CARRY_FORWARD_REQUIRED");
        }

        // Guard 3: an empty list of accepted decisions is an absence of a task and
        // not a task with an empty answer. It is rejected BEFORE the recipient, identically
        // in both arms, because the actual input is checked and not the substituted one.
        if (request.Input.DecisionsMade is null || request.Input.DecisionsMade.Length == 0)
        {
            RejectedBeforeLearnerCount++;
            return OperationResult<LogicalUnitResult<T34PhaseTransitionProof.DomainPacket[]>>.Fail(
                "Phase context packet carries no decisions, so there is nothing to carry forward.", "CONTEXT_DECISIONS_REQUIRED");
        }

        // THE ONLY FACTOR OF THE EXPERIMENT: which input the trained recipient will see.
        var inputForLearner = _binding == ContextBindingMode.InputErasure
            // Arm A: the actual input is thrown out, the pinned context is substituted.
            ? _canonicalSubstitute
            // Arm B: the actual input of the request is passed to the recipient.
            : request.Input;

        // Remember what really went to the recipient: this is the proof of the substitution.
        LastInputSeenByLearner = inputForLearner;

        // The request to the trained recipient is assembled by the same envelope, only
        // the input field changes, everything else is carried over without changes.
        var learnerRequest = new LogicalUnitRequest<T34PhaseTransitionProof.PhaseContextPacket>(
            request.RunId,
            request.UnitId,
            request.UnitRole,
            request.DomainTag,
            inputForLearner,
            request.Flags,
            request.Metadata);

        // The real call of the trained memory of nearest neighbours.
        return await _learner.ExecuteAsync(learnerRequest, cancellationToken).ConfigureAwait(false);
    }

    // The downstream guard: no packet stays "covered" if its
    // source is absent in the ACTUAL input. The guard is the same in both arms,
    // so arm A receives an explicit refusal instead of a false success.
    public static DownstreamGuardOutcome ApplyDownstreamGuard(
        T34PhaseTransitionProof.PhaseContextPacket actualInput,
        T34PhaseTransitionProof.DomainPacket[] packets)
    {
        // The confirmed sources are exactly those present in the actual input.
        var supported = new HashSet<string>(actualInput.DecisionsMade ?? [], StringComparer.Ordinal);

        // The list of unconfirmed sources is assembled without repetitions.
        var unsupported = new List<string>();

        // How many "covered" claims the guard removed.
        var blocked = 0;

        // The output of the guard: the same packets but with a lawful refusal instead of a false coverage.
        var guarded = new List<T34PhaseTransitionProof.DomainPacket>(packets.Length);

        // Every packet is checked by its own list of sources.
        foreach (var packet in packets)
        {
            // The sources of this packet that are not in the actual input.
            var missing = (packet.SourceIds ?? [])
                .Where(sourceId => !supported.Contains(sourceId))
                .ToArray();

            // All sources are confirmed: the packet passes as it is.
            if (missing.Length == 0)
            {
                guarded.Add(packet);
                continue;
            }

            // The unconfirmed sources are remembered for the report.
            foreach (var missingSource in missing)
                if (!unsupported.Contains(missingSource, StringComparer.Ordinal))
                    unsupported.Add(missingSource);

            // The "covered" claim is removed: it does not rest on the actual input.
            if (string.Equals(packet.CoverageStatus, "covered", StringComparison.Ordinal))
                blocked++;

            // Instead of a false coverage comes an explicit lawful refusal with the reason named.
            guarded.Add(packet with
            {
                CoverageStatus = "missing_evidence",
                ReasonForInclusion = $"Source ids not present in the actual input: {string.Join(", ", missing)}."
            });
        }

        // The outcome of the guard: the packets after the check, the unconfirmed sources,
        // the number of removed claims and the mark that a refusal happened at all.
        return new DownstreamGuardOutcome(
            [.. guarded],
            [.. unsupported],
            blocked,
            unsupported.Count > 0);
    }
}

// A typed flow over the bridge: it receives the interphase context, returns
// the actual trained packets, the list of sources and the list of unconfirmed
// sources. The flow contains no training: it connects the unit and the guard.
public sealed class ContextPacketFlow : ILogicalFlow<T34PhaseTransitionProof.PhaseContextPacket>
{
    // The name of the flow of the experiment.
    public const string FlowId = "flow-p8801-context-packet-v1";

    // The name of the scenario of the experiment.
    public const string ScenarioId = "p8801-unit-context-consumption";

    // The bridge with the chosen way of binding the input.
    private readonly ContextKnnUnitBridge _bridge;

    // The flow is assembled around one bridge.
    public ContextPacketFlow(ContextKnnUnitBridge bridge)
    {
        // Without the bridge the flow cannot call the recipient.
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
    }

    // The last packets after the guard: the program of the experiment needs them for the raw data.
    public DownstreamGuardOutcome? LastGuardOutcome { get; private set; }

    // The last confidence returned by the trained recipient.
    public double LastConfidence { get; private set; }

    // Execute one showing of a task through the bridge and the downstream guard.
    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<T34PhaseTransitionProof.PhaseContextPacket> request,
        CancellationToken cancellationToken = default)
    {
        // A cancellation is returned by the same envelope.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalFlowResult>.Fail("Cancelled.", "CANCELLED");

        // The flow answers only for its own name so that it cannot be substituted.
        if (!string.Equals(request.FlowId, FlowId, StringComparison.Ordinal))
            return OperationResult<LogicalFlowResult>.Fail($"Unsupported flow id '{request.FlowId}'.", "UNSUPPORTED_FLOW_ID");

        // The request to the unit is assembled from the request of the flow without a change of the input:
        // the decision about the substitution is made by the bridge and not by the flow.
        var unitRequest = new LogicalUnitRequest<T34PhaseTransitionProof.PhaseContextPacket>(
            request.RunId,
            "unit-p8801-context-knn-bridge-v1",
            "transition_domain_splitter",
            "phase3_to_phase4_transition",
            request.Input,
            request.Flags,
            request.Metadata);

        // The call of the bridge: the only factor of the experiment lives inside it.
        var unitResult = await _bridge.ExecuteAsync(unitRequest, cancellationToken).ConfigureAwait(false);

        // A refusal of the unit or of the guard of the bridge is returned as a refusal of the flow.
        if (!unitResult.IsSuccess)
            return OperationResult<LogicalFlowResult>.Fail(unitResult.ErrorMessage, unitResult.ErrorCode);

        // The confidence of the recipient is kept as it is, without renaming it into accuracy.
        LastConfidence = unitResult.Value!.Confidence;

        // The downstream guard compares the sources with the ACTUAL input of the flow.
        var guard = ContextKnnUnitBridge.ApplyDownstreamGuard(request.Input, unitResult.Value!.Output);

        // The outcome of the guard is kept for the raw data of the experiment.
        LastGuardOutcome = guard;

        // The human verdict of the flow: are all sources of the answer confirmed.
        var verdict = guard.AnyLawfulMissingEvidence ? "missing_evidence" : "supported";

        // The description of the run is filled with the actual values without conjectures.
        var summary = new LogicalFlowSummary(
            FlowId,
            1,
            0.0,
            LastConfidence,
            "learned_packet_source_supported",
            false,
            !guard.AnyLawfulMissingEvidence,
            false,
            guard.AnyLawfulMissingEvidence ? "repair-input-binding" : "none",
            0.0,
            "no scaling signal measured",
            "P8801 context-packet flow over one trained KNN consumer.",
            0.0,
            0.0);

        // The numbers of the flow: how many packets, how many sources are not confirmed,
        // how many "covered" claims the guard removed, what confidence the recipient has.
        var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["packet_count"] = guard.GuardedPackets.Length.ToString(),
            ["unsupported_source_count"] = guard.UnsupportedSourceIds.Length.ToString(),
            ["blocked_covered_claims"] = guard.BlockedCoveredClaimCount.ToString(),
            ["learned_confidence"] = LastConfidence.ToString("0.####"),
            ["source_ids"] = string.Join(";", guard.GuardedPackets.SelectMany(packet => packet.SourceIds ?? []))
        };

        // The answer of the flow: the verdict, the human line of the result, the numbers and the references.
        var result = new LogicalFlowResult(
            FlowId,
            ScenarioId,
            verdict,
            guard.AnyLawfulMissingEvidence
                ? $"Источник ответа отсутствует в фактическом входе: {string.Join(", ", guard.UnsupportedSourceIds)}. Заявка «покрыто» снята."
                : "Все источники ответа присутствуют в фактическом входе.",
            summary,
            metrics,
            unitResult.Value!.EvidenceIds,
            unitResult.Value!.Warnings);

        return OperationResult<LogicalFlowResult>.Ok(result);
    }
}
