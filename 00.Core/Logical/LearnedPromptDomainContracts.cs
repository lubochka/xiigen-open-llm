// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

// This file defines only the contracts for the first small connection from learned subject selection
// to a real, separate recipient. It makes no decisions and invokes no handlers.
//
// The two records below in plain terms: the first is the external input, comprising the user's
// wording from which memory selects the subject, and separate task contents to
// deliver to the selected handler. The second is memory's decision, handed over as typed data
// instead of parsing printed plan text.
//
// Deliberately absent from these records are a reference subject, a desired handler binding, and
// a caller-selected checkpoint. Including them would let the caller choose
// the subject or handler for memory, making the transfer invalid.

// The first connection's request: user wording selects the subject, task contents
// go to the selected handler, and additional task information is passed separately.
public sealed record LearnedPromptDomainRequest(
    // The user's wording. Learned memory selects the subject from this alone; task
    // contents do not participate in subject selection.
    string UserPrompt,
    // Task contents to pass to the selected subject handler.
    string TaskInput,
    // Additional task information, such as language or direction. Neither a reference answer nor
    // a desired binding belongs here.
    IReadOnlyDictionary<string, string> TaskMetadata);

// The learned memory's decision kind. Zero deliberately means "memory has not decided",
// so an uninitialized record cannot appear to authorize a recipient call.
public enum LearnedDomainDecisionKind
{
    // Memory selected no route: no learned grounding or learned pair was found.
    NotLearned = 0,

    // Memory selected a route, and all three route references named the same route.
    LearnedRouteSelected = 1
}

// Decision status carries both the decision kind and all three route references verbatim,
// so the consumer can compare them ITSELF instead of trusting a single aggregate flag.
public sealed record LearnedDomainDecisionStatus(
    // The learned memory's decision kind.
    LearnedDomainDecisionKind Kind,
    // The route reference returned by learned request grounding.
    string GroundingFlowRef,
    // The route reference of the learned pair that was found.
    string PairFlowRef,
    // The route reference of the found pair's positive target.
    string ChosenFlowRef);

// The admitted recipient contract. The consumer needs only this from the recipient:
// obtain its OWN orchestrator and invoke the real machine through it.
//
// Why a separate contract without a subject parameter? The admission record previously held
// the recipient as a learning machine for exactly one subject, preventing a second, translation
// machine from being included because it has a different subject. A named contract without a
// type parameter removes that restriction WITHOUT admitting fakes: it is an
// interface whose sole adapter is constructed only from a real learning machine.
//
// Deliberate exclusions: no delegate, lambda, or prepared answer. A delegate boundary
// would admit a fake answer with one line, while the transfer card explicitly forbids substituting
// a library or fake answer for the recipient.
public interface ILearnedDomainRecipient
{
    // Return the recipient's own orchestrator. The contract neither promises nor carries its own answer:
    // only the real machine answers through its orchestrator.
    Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default);
}

// Typed handoff of the decision from learned subject selection to the consumer.
public sealed record LearnedDomainHandoff(
    // Run identifier linking the trace of one request from selection through the answer.
    string RunId,
    // The selector's source checkpoint identifier, naming the trained state
    // that made the decision. The consumer checks it against the state admitted in the composition.
    string SourceCheckpointId,
    // Identifier of the learned pair found. Used for tracing and analysis, not selection.
    string PairId,
    // The learned route reference. This is the only permitted key for looking up
    // a handler binding; request words are not a key.
    string FlowRef,
    // The handler's subject, populated by the server-side catalog, not memory or the caller.
    string TargetDomainTag,
    // The handler binding, also populated by the catalog; the handoff producer must leave
    // this field unresolved.
    string TargetBindingId,
    // Decision status together with the three route references.
    LearnedDomainDecisionStatus Decision)
{
    // The "unresolved" value for both target fields. The handoff producer must use
    // this exact value: choosing the handler belongs to the server-side catalog, not memory.
    public const string UnresolvedServerOwnedTarget = "unresolved-server-owned-target";
}
