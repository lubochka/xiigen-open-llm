// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

// This adapter connects a real learning machine for ANY subject to the
// admitted recipient contract.
//
// In plain terms, the connection composition holds recipients under one contract
// without a subject type parameter; otherwise an orchestration-plan machine and a
// translation machine could not share one composition because their subjects differ. The adapter
// accepts the real machine and forwards its only call: "return your orchestrator".
//
// Deliberate exclusions and their reasons: it creates no orchestrator, stores no prepared
// answer, reads no request, and makes no decisions. It can ONLY be built from a real learning
// machine: a delegate or lambda would allow a fake answer to be inserted with one
// line, making the delivery check pass without a real recipient.
public sealed class LearnedDomainMachineRecipient<TDomain> : ILearnedDomainRecipient
{
    // Failure code: no real learning machine was supplied, so there is nothing to connect.
    public const string MachineRequiredErrorCode = "LEARNED_DOMAIN_RECIPIENT_MACHINE_REQUIRED";

    // The recipient's real learning machine. Only this machine answers requests.
    private readonly ILearningMachine<TDomain> _machine;

    // Machine is the exact learning machine used to construct the adapter.
    // The confirmation owner needs this instance: verification uses object identity,
    // not a matching state version.
    public ILearningMachine<TDomain> Machine =>
        // Return the stored machine without copying or substituting it.
        _machine;

    // Construction is restricted to the named factory below, preventing an empty adapter.
    private LearnedDomainMachineRecipient(ILearningMachine<TDomain> machine)
    {
        // Store the real machine; it cannot change after construction.
        _machine = machine;
    }

    // Build the adapter from a real learning machine.
    public static OperationResult<ILearnedDomainRecipient> Create(ILearningMachine<TDomain> machine)
    {
        // A missing machine is an invalid recipient, not a working path with an empty answer.
        if (machine is null)
        {
            return OperationResult<ILearnedDomainRecipient>.Fail(
                "Настоящая обучаемая машина получателя обязательна.",
                MachineRequiredErrorCode);
        }

        // Return the completed adapter; it adds no behavior to the machine.
        return OperationResult<ILearnedDomainRecipient>.Ok(new LearnedDomainMachineRecipient<TDomain>(machine));
    }

    // The contract's only call is forwarded unchanged to the real machine.
    public Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
        // The adapter rewrites neither failure nor success: the entire result belongs to the machine.
        => _machine.GetOrchestratorAsync(ct);
}
