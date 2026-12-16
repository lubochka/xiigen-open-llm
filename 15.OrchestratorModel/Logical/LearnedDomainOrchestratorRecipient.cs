// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

// This adapter connects a real product orchestrator to the admitted recipient contract
// when that orchestrator has no learning machine of its OWN.
//
// In plain terms, the connection composition asks the recipient for exactly one thing:
// "return your orchestrator". The first adapter obtains it from a real learning machine. The
// Wiki side has no learning machine at all: its entire composition has only one learning machine,
// the orchestration-plan machine, which is the FIRST connection's recipient. Wiki therefore needs
// a second adapter built from an existing real orchestrator that returns that exact instance.
//
// Deliberate exclusions and their reasons: it creates no orchestrator, stores no prepared
// answer, reads no request, and makes no decisions; only the orchestrator decides and answers. It
// can ONLY be built from a real orchestrator. No delegate or lambda participates, because a
// delegate boundary would admit a fake answer with one line and let the delivery check pass without
// a real recipient. This file does not affect the first adapter, which is built from a learning
// machine, or change its behavior.
public sealed class LearnedDomainOrchestratorRecipient : ILearnedDomainRecipient
{
    // Failure code: no real orchestrator was supplied, so there is nothing to connect. It is public so
    // callers can distinguish this specific failure reason from others.
    public const string OrchestratorRequiredErrorCode = "LEARNED_DOMAIN_RECIPIENT_ORCHESTRATOR_REQUIRED";

    // The recipient's real orchestrator. Only it answers requests; the adapter does not
    // contribute to the answer, and the orchestrator cannot change after construction.
    private readonly ILogicalOrchestrator _orchestrator;

    // Construction is restricted to the named factory below, preventing an empty adapter.
    private LearnedDomainOrchestratorRecipient(ILogicalOrchestrator orchestrator)
    {
        // Store the real orchestrator unchanged, without wrappers or additional behavior.
        _orchestrator = orchestrator;
    }

    // Build the adapter from an existing real product orchestrator.
    public static OperationResult<ILearnedDomainRecipient> Create(ILogicalOrchestrator orchestrator)
    {
        // A missing orchestrator is an invalid recipient, not a working path with an empty answer.
        if (orchestrator is null)
        {
            return OperationResult<ILearnedDomainRecipient>.Fail(
                "Настоящий дирижёр получателя обязателен.",
                OrchestratorRequiredErrorCode);
        }

        // Return the completed adapter; it adds no behavior to the orchestrator.
        return OperationResult<ILearnedDomainRecipient>.Ok(new LearnedDomainOrchestratorRecipient(orchestrator));
    }

    // The contract's only call returns the exact orchestrator used to construct the adapter.
    public Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
        // There is nothing to await: the orchestrator already exists, so return the completed result immediately.
        // Cancellation uses the same result envelope as all other outcomes.
        => ct.IsCancellationRequested
            ? Task.FromResult(OperationResult<ILogicalOrchestrator>.Fail("Отменено.", "CANCELLED"))
            : Task.FromResult(OperationResult<ILogicalOrchestrator>.Ok(_orchestrator));
}
