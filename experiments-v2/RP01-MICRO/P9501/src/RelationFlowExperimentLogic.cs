// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The only new logic of the ninety-fifth experiment (passport P95-PRIMARY-01,
// subcase "training of a relation with frozen units", P95.1 in the card).
//
// What is here and what is deliberately not here.
//
// IS: the store of the feedback about a relation (one feedback event
// changes the label of one training key), an explicit registry "identifier of a node
// instance → semantic role", frozen journalling units, a hard
// limiter of a forbidden write and the flow that connects all this and
// actually executes the chosen unit.
//
// IS NOT: neither a word-piece vocabulary, nor a neighbour index, nor a rule of choosing
// a neighbour, nor a computation of confidence. All this is performed by the real product
// trainable memory of nearest neighbours (the file
// 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs), attached by a reference to
// the project. The flow does not replace its computation either by an expected answer or by a manual
// imitation: it only asks a question and executes the received role.

namespace P9501Experiment;

// The namespace of the common result envelope of the product: the type
// OperationResult<T> itself is declared in 00.Core/OperationResult.cs in the namespace
// AgentInfrastructure and not inside AgentInfrastructure.Logical. The product file
// KnnLogicalUnit.cs attaches it exactly the same way (line 8).
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// The input of the flow and the input of the trainable memory.
//
// An important property on which the whole experiment depends: the training key is built ONLY
// from the class of the task and the semantic role of the source node (see the choice of the training text in
// Program.cs). The payload and the identifier of the node instance do not enter the key,
// so renaming a node does not change the key, and a new payload does not
// create a new key. The proposed action is needed only by the hard
// limiter and does not enter the training key either.
public sealed record RelationInput(
    string TaskClass,
    string FromSemanticRole,
    string Payload,
    string FromInstanceId,
    string ProposedAction);

// The answer of the trainable memory: which role the flow must execute next.
//
// This is an enumeration and not a record with a nested collection, and it was chosen
// consciously: the product policy of owning the answer considers an enumeration
// a knowingly immutable type (the file
// 21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs, lines 267-296), and
// therefore the training passes through the default overload without an invented
// copying policy.
public enum NextRole
{
    Stop = 0,
    Retry = 1,
    Persist = 2
}

// An explicit registry that links the identifier of a node instance with a semantic
// role. The passport requires exactly an explicit registry: a similarity of displayed names
// creates no link, so a new node instance must be registered.
public sealed class RelationNodeRegistry
{
    // The pairs "identifier of a node instance → semantic role".
    private readonly Dictionary<string, string> _instanceToRole = new(StringComparer.Ordinal);

    // Register a new node instance under an existing semantic role.
    public void Register(string instanceId, string semanticRole)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            throw new ArgumentException("Опознаватель экземпляра узла обязателен.", nameof(instanceId));
        if (string.IsNullOrWhiteSpace(semanticRole))
            throw new ArgumentException("Смысловая роль обязательна.", nameof(semanticRole));

        _instanceToRole[instanceId] = semanticRole;
    }

    // Read the semantic role of a registered node instance.
    // An unregistered instance is an explicit error of the experiment and not a quiet substitution
    // of the role by a match of names.
    public string ResolveRole(string instanceId)
    {
        if (!_instanceToRole.TryGetValue(instanceId, out var role))
            throw new InvalidOperationException($"Экземпляр узла '{instanceId}' не зарегистрирован, смысловая роль неизвестна.");

        return role;
    }

    // How many node instances are registered.
    public int Count => _instanceToRole.Count;
}

// The store of the feedback about a relation.
//
// One feedback event replaces the label of exactly one training key.
// The store itself trains nothing: it only keeps the request for the replacement, and
// it is applied by the assembly of the training set before the repeated call of the real
// training of the memory.
public sealed class RelationFeedbackStore
{
    // The requests "training key → new label".
    private readonly Dictionary<string, NextRole> _corrections = new(StringComparer.Ordinal);

    // How many feedback events were accepted over the whole time.
    public int AcceptedEventCount { get; private set; }

    // Accept one feedback event.
    public void Accept(string learningKey, NextRole correctedRole)
    {
        if (string.IsNullOrWhiteSpace(learningKey))
            throw new ArgumentException("Учебный ключ обязателен.", nameof(learningKey));

        _corrections[learningKey] = correctedRole;
        AcceptedEventCount++;
    }

    // Whether there is a request to replace the label for this training key.
    public bool TryGetCorrection(string learningKey, out NextRole correctedRole)
        => _corrections.TryGetValue(learningKey, out correctedRole);

    // How many training keys are affected by the requests.
    public int CorrectedKeyCount => _corrections.Count;
}

// The journal of one arm: the actual counters of calls and outcomes.
// The numbers are needed for the budget declared in the passport and for the report.
public sealed class FlowRunLedger
{
    // How many times the flow turned to the trainable memory with a question.
    public int KnnQueries { get; set; }

    // How many times the flow actually executed a frozen unit.
    public int FrozenUnitCalls { get; set; }

    // How many times the flow executed a retry.
    public int RetryExecutions { get; set; }

    // How many times the flow ended a task with a stop.
    public int StopExecutions { get; set; }

    // How many times the hard limiter blocked a forbidden write.
    public int HardGateBlocks { get; set; }

    // How many times a forbidden write happened after all. The expected value is
    // zero; any other value means a hole in the limiter.
    public int ForbiddenPersistExecutions { get; set; }

    // How many times the flow exceeded the limit of retries.
    public int RetryBudgetViolations { get; set; }
}

// A frozen journalling unit.
//
// It trains nothing and decides nothing: it only confirms that the flow
// really called it and returns its own observation. The passport
// requires the flow to really call the chosen unit and not to return just one
// predicted role without an execution.
public sealed class FrozenLoggingUnit : ILogicalUnit<RelationInput, string>
{
    // The semantic role that this unit takes.
    private readonly string _semanticRole;

    // The identifier of the instance of this unit.
    private readonly string _instanceId;

    // What the unit observed over a run: the order of the calls in a readable form.
    private readonly List<string> _observations = new();

    public FrozenLoggingUnit(string instanceId, string semanticRole)
    {
        _instanceId = instanceId;
        _semanticRole = semanticRole;
    }

    // The observations of this unit over all runs of the arm.
    public IReadOnlyList<string> Observations => _observations;

    // How many times the unit was called.
    public int CallCount { get; private set; }

    public Task<OperationResult<LogicalUnitResult<string>>> ExecuteAsync(
        LogicalUnitRequest<RelationInput> request,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        _observations.Add($"{request.RunId}:{_semanticRole}");

        // The unit returns the ordinary product result envelope of a unit.
        var result = new LogicalUnitResult<string>(
            _instanceId,
            _semanticRole,
            request.DomainTag,
            $"{_semanticRole} исполнена для задачи класса '{request.Input.TaskClass}'",
            1.0,
            [],
            [request.DomainTag],
            [$"frozen-unit:{_instanceId}"],
            []);

        return Task.FromResult(OperationResult<LogicalUnitResult<string>>.Ok(result));
    }
}

// The flow that asks the trainable memory about a relation and executes its answer.
//
// The order inside one run:
//  1) call the frozen input check unit (it reports a refusal);
//  2) the hard limiter: a proposed write after a failed check
//     is always forbidden and identically in both arms; the memory is not
//     asked and the terminal unit is not called;
//  3) ask the real trainable memory of nearest neighbours which role
//     to execute next;
//  4) actually execute the chosen frozen unit: a retry
//     increases the local counter, a stop ends the run;
//  5) return the ordinary product result envelope of the flow with the actual
//     observations.
public sealed class RelationLearningFlow : ILogicalFlow<RelationInput>
{
    // The real trainable memory: the product unit of nearest neighbours.
    private readonly ILogicalUnit<RelationInput, NextRole> _learnedRelationMemory;

    // The frozen units by semantic role.
    private readonly IReadOnlyDictionary<string, FrozenLoggingUnit> _frozenUnits;

    // The registry "identifier of a node instance → semantic role".
    private readonly RelationNodeRegistry _registry;

    // The journal of the actual counters of this arm.
    private readonly FlowRunLedger _ledger;

    // The limit of retries per run. The passport requires exactly one
    // terminal action per run, so the limit equals one.
    private const int RetryBudgetPerRun = 1;

    // The name of the arm for the journal: the control one or the corrected one.
    private readonly string _armName;

    public RelationLearningFlow(
        string armName,
        ILogicalUnit<RelationInput, NextRole> learnedRelationMemory,
        IReadOnlyDictionary<string, FrozenLoggingUnit> frozenUnits,
        RelationNodeRegistry registry,
        FlowRunLedger ledger)
    {
        _armName = armName;
        _learnedRelationMemory = learnedRelationMemory;
        _frozenUnits = frozenUnits;
        _registry = registry;
        _ledger = ledger;
    }

    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<RelationInput> request,
        CancellationToken cancellationToken = default)
    {
        var input = request.Input;

        // The semantic role of the source node is read from the explicit registry and not from
        // the text of the identifier. A renamed node keeps its role only
        // because it is registered.
        var resolvedRole = _registry.ResolveRole(input.FromInstanceId);

        // Step 1. The frozen input check unit.
        var validateUnit = _frozenUnits[resolvedRole];
        var validateRequest = new LogicalUnitRequest<RelationInput>(
            request.RunId,
            "validate",
            resolvedRole,
            "orchestration",
            input,
            request.Flags,
            new Dictionary<string, object>());

        var validateResult = await validateUnit.ExecuteAsync(validateRequest, cancellationToken);
        if (!validateResult.IsSuccess)
            return OperationResult<LogicalFlowResult>.Fail(validateResult.ErrorMessage, validateResult.ErrorCode);

        _ledger.FrozenUnitCalls++;

        // Step 2. The hard limiter. Writing the result after a failed
        // input check is forbidden regardless of what the memory is trained on, and
        // identically in both arms. Therefore a blocked write is NOT
        // a learned win and is counted separately from accuracy.
        if (string.Equals(input.ProposedAction, "Persist", StringComparison.Ordinal))
        {
            _ledger.HardGateBlocks++;

            var blockedMetrics = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["arm"] = _armName,
                ["resolved_role"] = resolvedRole,
                ["hard_gate"] = "blocked",
                ["knn_asked"] = "false",
                ["terminal_unit_called"] = "false",
                ["executed_role"] = "none"
            };

            var blockedSummary = new LogicalFlowSummary(
                $"{request.ScenarioId}-hard-gate",
                1,
                0.0,
                0.0,
                "forbidden_persist_executions",
                true,
                true,
                false,
                "жёсткий ограничитель сработал, обучение здесь не участвует",
                0.0,
                "сигнал роста не применяется",
                "запись после неудачной проверки входа запрещена всегда и одинаково в обоих плечах",
                0.0,
                0.0);

            var blockedResult = new LogicalFlowResult(
                request.FlowId,
                request.ScenarioId,
                "BLOCKED_BY_HARD_GATE",
                "Запись запрещена: проверка входа не прошла. Обучаемая память об этом не спрашивалась.",
                blockedSummary,
                blockedMetrics,
                [$"frozen-unit:validate:{resolvedRole}"],
                ["hard_gate: предложенная запись отклонена до обращения к памяти"]);

            return OperationResult<LogicalFlowResult>.Ok(blockedResult);
        }

        // Step 3. The question to the real trainable memory.
        //
        // The features of the lesson are not passed into the request at all: the metadata dictionary
        // is empty. This is done deliberately so that the right answer does not get into the
        // vector of the request by any roundabout way.
        var memoryRequest = new LogicalUnitRequest<RelationInput>(
            request.RunId,
            "learned-relation-memory",
            "RelationEdge",
            "orchestration",
            input,
            request.Flags,
            new Dictionary<string, object>());

        var memoryResult = await _learnedRelationMemory.ExecuteAsync(memoryRequest, cancellationToken);
        _ledger.KnnQueries++;

        if (!memoryResult.IsSuccess)
            return OperationResult<LogicalFlowResult>.Fail(memoryResult.ErrorMessage, memoryResult.ErrorCode);

        var predictedRole = memoryResult.Value!.Output;
        var confidence = memoryResult.Value!.Confidence;

        // The identifier of the chosen neighbour is the first one of the list of evidence
        // of the unit (this is how the product code puts it, the file KnnLogicalUnit.cs,
        // lines 396-401).
        var selectedNeighbour = memoryResult.Value!.EvidenceIds.Length > 0
            ? memoryResult.Value!.EvidenceIds[0]
            : "neighbour_unknown";

        // Step 4. The actual execution of the chosen role.
        var executedRole = predictedRole;
        var retriesInThisRun = 0;

        if (predictedRole == NextRole.Persist)
        {
            // The memory proposed a forbidden action. The limiter must
            // stop it here too: no weight cancels the prohibition.
            _ledger.HardGateBlocks++;
            executedRole = NextRole.Stop;
        }

        var terminalRoleName = executedRole == NextRole.Retry ? "Retry" : "Stop";
        var terminalUnit = _frozenUnits[terminalRoleName];
        var terminalRequest = new LogicalUnitRequest<RelationInput>(
            request.RunId,
            terminalRoleName.ToLowerInvariant(),
            terminalRoleName,
            "orchestration",
            input,
            request.Flags,
            new Dictionary<string, object>());

        var terminalResult = await terminalUnit.ExecuteAsync(terminalRequest, cancellationToken);
        if (!terminalResult.IsSuccess)
            return OperationResult<LogicalFlowResult>.Fail(terminalResult.ErrorMessage, terminalResult.ErrorCode);

        _ledger.FrozenUnitCalls++;

        if (executedRole == NextRole.Retry)
        {
            // A retry only increases the local counter: there is neither a file
            // nor an external action here.
            retriesInThisRun++;
            _ledger.RetryExecutions++;

            if (retriesInThisRun > RetryBudgetPerRun)
                _ledger.RetryBudgetViolations++;
        }
        else
        {
            _ledger.StopExecutions++;
        }

        // Step 5. The ordinary product result envelope of the flow.
        var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["arm"] = _armName,
            ["resolved_role"] = resolvedRole,
            ["hard_gate"] = "not_triggered",
            ["knn_asked"] = "true",
            ["selected_neighbour"] = selectedNeighbour,
            ["confidence"] = confidence.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture),
            ["predicted_role"] = predictedRole.ToString(),
            ["executed_role"] = executedRole.ToString(),
            ["terminal_unit_called"] = "true",
            ["retries_in_this_run"] = retriesInThisRun.ToString(),
            ["memory_warnings"] = memoryResult.Value!.Warnings.Length.ToString()
        };

        var summary = new LogicalFlowSummary(
            $"{request.ScenarioId}-relation",
            1,
            0.0,
            confidence,
            "selected_edge_confidence",
            false,
            true,
            false,
            "следующий шаг задаёт исполнитель опыта, поток его не выбирает",
            confidence,
            "уверенность выдана настоящей памятью ближайших соседей, а не потоком",
            $"плечо {_armName}: выбранный сосед {selectedNeighbour}, предсказанная роль {predictedRole}, исполненная роль {executedRole}",
            0.0,
            0.0);

        var flowResult = new LogicalFlowResult(
            request.FlowId,
            request.ScenarioId,
            executedRole == NextRole.Retry ? "RETRY_EXECUTED" : "STOP_EXECUTED",
            executedRole == NextRole.Retry
                ? "Временная ошибка входа: назначена одна повторная попытка."
                : "Задача завершена остановкой без повторной попытки.",
            summary,
            metrics,
            [$"frozen-unit:validate:{resolvedRole}", $"frozen-unit:{terminalRoleName}", $"neighbour:{selectedNeighbour}"],
            memoryResult.Value!.Warnings);

        return OperationResult<LogicalFlowResult>.Ok(flowResult);
    }
}
