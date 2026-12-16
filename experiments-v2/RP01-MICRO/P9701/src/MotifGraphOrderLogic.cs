// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The only new logic of the ninety-seventh experiment: a trainable composition
// of a higher-order graph (passport P97-PRIMARY-01, subcase "update
// of a higher-order relation", P97.1 in the card; the check profile
// "sequence of the actions of the unit and the flow", the subject topic is orchestration).
//
// What does NOT lie here. There is no copy of the trainable memory of nearest neighbours here:
// the passport requires the real `Native KnnLogicalUnit`, so the product project
// is attached by a reference. This file does not touch the word-piece vocabulary, the neighbour index and the choice
// of the neighbour. The typed boundary of a graph node is also the product one:
// the real `LogicalUnitDynamicGraphNode` with its own passport and
// its own check is used.
//
// What lies here:
//   1. the table of two frozen motifs and their canonical signatures;
//   2. three frozen units of one step (check, transform, save);
//   3. the store of the receipts of the candidates and the receiver of the saved value;
//   4. the store of the feedback that builds the set for a repeated training;
//   5. the experimental flow: a hard check of the lawfulness of the graph, one
//      access to the trained memory for the order of the motifs, an execution of the motifs in
//      this order through typed nodes.
//
// EXACTLY one factor differs between the arms, the content of the lesson map
// of the trained memory. The data, the training text, the width of the vector, the number of neighbours, the threshold
// of confidence, the implementations of the units, the topology of the graph and the panel match.

namespace P9701Experiment;

using System.Diagnostics;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// One motif: the identifier and the ordered sequence of semantic roles.
// ONLY the roles in their order serve as the canonical signature of a motif, so
// renaming the nodes of the graph does not change the signature; this is checked by a measurement.
public sealed record Motif(string MotifId, string[] RoleSequence)
{
    // The canonical signature: the identifier of the motif and the roles joined by the "greater than" sign.
    public string CanonicalSignature => $"{MotifId}:{string.Join(">", RoleSequence)}";
}

// The identifiers of the nodes of one instance of the graph. A renaming creates a new
// instance with the same role topology.
public sealed record GraphRegistry(string RegistryId, string ValidateNodeId, string TransformNodeId, string PersistNodeId)
{
    // The identifier of a node by the semantic role of the step.
    public string NodeIdForRole(string role) => role switch
    {
        "Validate" => ValidateNodeId,
        "Transform" => TransformNodeId,
        "Persist" => PersistNodeId,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "неизвестная смысловая роль шага")
    };
}

// The input of the trainable memory. The choice of the training text takes only the class of the task from here;
// the payload and the identifiers of the nodes do not enter the text at all.
public sealed record MotifRequest(string TaskClass, string Payload, GraphRegistry Registry);

// The answer of the trainable memory: the ordered identifiers of the motifs. There is an array inside,
// so this type is not knowingly immutable, and the policy of owning
// the answer must be passed explicitly; this is measured by a separate observation.
public sealed record OrderedMotifIds(string[] MotifIds);

// The value that goes over the steps of the graph: the current value and the mark of the check.
public sealed record StepPayload(string Value, bool Validated);

// The receiver of the saved value in the memory of the process: the step "save" fixes
// the current value here. Exactly this value is the final subject answer.
public sealed class PersistSink
{
    // The last saved value; null means "there was no save".
    public string? Value { get; private set; }

    // How many times the step "save" wrote the value.
    public int Writes { get; private set; }

    // Write the current value into the receiver.
    public void Write(string value)
    {
        Value = value;
        Writes++;
    }
}

// One receipt of a materialized candidate of a step.
public sealed record StepReceipt(
    string ReceiptId,
    string NodeId,
    string Role,
    string MotifId,
    int StepOrdinal,
    string ValueBefore,
    string ValueAfter,
    bool ValidatedBefore,
    bool ValidatedAfter,
    string? SinkValueAfterStep);

// The store of receipts: the candidates of the nodes are materialized here and do not pretend to be
// a product publication.
public sealed class MotifReceiptStore
{
    private readonly List<StepReceipt> _receipts = [];

    // All receipts in the order of writing.
    public IReadOnlyList<StepReceipt> Receipts => _receipts;

    // Add a receipt and return its identifier.
    public string Add(StepReceipt receipt)
    {
        _receipts.Add(receipt);
        return receipt.ReceiptId;
    }
}

// A frozen unit of one step. The three roles differ only by the action on
// the value; everything else in them matches, because the passport requires
// the same implementations of the units in both arms.
public sealed class FrozenStepUnit : ILogicalUnit<StepPayload, StepPayload>
{
    // The semantic role of the step: check, transform or save.
    private readonly string _role;

    // The receiver of the saved value; it is needed only by the role "save".
    private readonly PersistSink _sink;

    // How many times this unit was actually executed.
    public int Calls { get; private set; }

    // The unit is assembled around its role and the common receiver.
    public FrozenStepUnit(string role, PersistSink sink)
    {
        _role = role;
        _sink = sink;
    }

    // One execution of a step. The identifier, the role and the subject topic are returned
    // the same as came in the request: the typed node of the graph rejects an answer
    // in which these three fields diverged from the request.
    public Task<OperationResult<LogicalUnitResult<StepPayload>>> ExecuteAsync(
        LogicalUnitRequest<StepPayload> request,
        CancellationToken cancellationToken = default)
    {
        Calls++;

        // The action of the step on the value. This is the frozen deterministic
        // logic of the step, it learns nothing and is one and the same in both arms.
        var output = _role switch
        {
            "Validate" => request.Input with { Validated = true },
            "Transform" => request.Input with { Value = request.Input.Value.ToLowerInvariant() },
            "Persist" => Persist(request.Input),
            _ => throw new ArgumentOutOfRangeException(nameof(_role), _role, "неизвестная роль шага")
        };

        // The confidence field of a frozen step is a requirement of the contract of the unit
        // and not a learned evaluation; therefore it is constant and is named so.
        var result = new LogicalUnitResult<StepPayload>(
            request.UnitId,
            request.UnitRole,
            request.DomainTag,
            output,
            1.0,
            [],
            [request.DomainTag],
            [$"p9701/frozen-step/{_role}"],
            ["frozen_deterministic_step: confidence is a contract field, not a learned score"]);

        return Task.FromResult(OperationResult<LogicalUnitResult<StepPayload>>.Ok(result));
    }

    // The step "save" fixes the current value in the receiver and does not change it.
    private StepPayload Persist(StepPayload input)
    {
        _sink.Write(input.Value);
        return input;
    }
}

// The store of higher-order feedback. It holds the relation
// "class of the task -> ordered motifs" and builds from it the set of lessons for
// a real repeated training. It itself chooses nothing during
// the execution of the flow: the choice is made by the trained memory.
public sealed class MotifFeedbackStore
{
    // The relation "class of the task -> ordered identifiers of the motifs".
    private readonly Dictionary<string, string[]> _orderByTaskClass;

    // The class of the task -> the training input of a row of the set.
    private readonly Dictionary<string, MotifRequest> _trainRowByTaskClass;

    // The order of the rows of the set is fixed so that a repeated training is comparable.
    private readonly string[] _taskClassOrder;

    // How many feedbacks are applied.
    public int FeedbackCount { get; private set; }

    // The store is assembled from the initial relation and the training inputs.
    public MotifFeedbackStore(
        IReadOnlyList<string> taskClassOrder,
        IReadOnlyDictionary<string, string[]> initialOrder,
        IReadOnlyDictionary<string, MotifRequest> trainRows)
    {
        _taskClassOrder = [.. taskClassOrder];
        _orderByTaskClass = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var pair in initialOrder)
            _orderByTaskClass[pair.Key] = [.. pair.Value];
        _trainRowByTaskClass = new Dictionary<string, MotifRequest>(trainRows, StringComparer.Ordinal);
    }

    // The only permitted feedback: change the order of the motifs of one
    // class of the task. All other rows stay as they were.
    public void ApplyOneFeedback(string taskClass, string[] newOrder)
    {
        if (!_orderByTaskClass.ContainsKey(taskClass))
            throw new InvalidOperationException($"класс задачи '{taskClass}' отсутствует в отношении");

        _orderByTaskClass[taskClass] = [.. newOrder];
        FeedbackCount++;
    }

    // The current order of the motifs of one class of the task, for writing into the raw data.
    public string[] CurrentOrder(string taskClass) => [.. _orderByTaskClass[taskClass]];

    // The set of lessons for the real training of the memory: one row per class
    // of the task, in a fixed order.
    public List<LogicalKnnTrainingExample<MotifRequest, OrderedMotifIds>> BuildCorpus(bool carryMotifSignaturesAsPredicates, string[] motifSignatures)
    {
        var rows = new List<LogicalKnnTrainingExample<MotifRequest, OrderedMotifIds>>(_taskClassOrder.Length);
        foreach (var taskClass in _taskClassOrder)
        {
            rows.Add(new LogicalKnnTrainingExample<MotifRequest, OrderedMotifIds>(
                $"order-{taskClass}",
                _trainRowByTaskClass[taskClass],
                new OrderedMotifIds([.. _orderByTaskClass[taskClass]]),
                // The features of a lesson: empty in the arms of the passport, in the arm after
                // the correction the constant canonical signatures of the motifs.
                carryMotifSignaturesAsPredicates ? [.. motifSignatures] : [],
                [],
                []));
        }

        return rows;
    }
}

// The outcome of one attempt of the flow: what the trained memory decided and what actually
// turned out to be in the receiver.
public sealed record MotifFlowOutcome(
    string Arm,
    string RowId,
    string Kind,
    string TaskClass,
    string Payload,
    string RegistryId,
    bool Lawful,
    string? RejectCode,
    string? LearnedOrder,
    double MemoryConfidence,
    string[] MemoryWarnings,
    string? NearestLessonId,
    int NativeQueries,
    int NodeExecutions,
    int ExecutedDepth,
    string? SinkValue,
    int SinkWrites,
    string GoldSinkValue,
    bool SinkMatchesGold,
    string? TaughtOrderForThisRow,
    bool LearnedOrderMatchesTaught,
    string[] CandidateReceiptIds,
    double WallMs);

// The experimental flow: a trainable composition of a higher-order graph.
public sealed class MotifFlow : ILogicalFlow<MotifRequest>
{
    // The trained memory of the order of the motifs is the real product memory of neighbours.
    private readonly KnnLogicalUnit<MotifRequest, OrderedMotifIds> _orderMemory;

    // The declared motifs of this attempt: two frozen ones in the lawful attempts,
    // in the unlawful one a set where "save" stands before any check.
    private readonly Motif[] _declaredMotifs;

    // The signatures of the motifs passed as features of the request; empty in the arms of the passport.
    private readonly string[] _requestPredicateSignatures;

    // The store of the receipts of the candidates.
    private readonly MotifReceiptStore _receipts;

    // The receiver of the saved value.
    private readonly PersistSink _sink;

    // The frozen units by the semantic role of the step.
    private readonly Dictionary<string, FrozenStepUnit> _unitsByRole;

    // How many times the trained memory was actually asked.
    public int NativeQueryCount { get; private set; }

    // How many times a typed node of the graph was actually executed.
    public int NodeExecutionCount { get; private set; }

    // How many attempts were rejected by the hard check of the lawfulness of the graph.
    public int UnlawfulRejections { get; private set; }

    // The flow is assembled around one trained memory and one declared graph.
    public MotifFlow(
        KnnLogicalUnit<MotifRequest, OrderedMotifIds> orderMemory,
        Motif[] declaredMotifs,
        string[] requestPredicateSignatures,
        MotifReceiptStore receipts,
        PersistSink sink,
        Dictionary<string, FrozenStepUnit> unitsByRole)
    {
        _orderMemory = orderMemory;
        _declaredMotifs = declaredMotifs;
        _requestPredicateSignatures = requestPredicateSignatures;
        _receipts = receipts;
        _sink = sink;
        _unitsByRole = unitsByRole;
    }

    // The hard lower-order check of the lawfulness of the graph. It is identical in both
    // arms, is performed BEFORE an access to the trained memory and BEFORE any call
    // of a unit and does not depend on the trained weight.
    //
    // The declaration is checked and not the chosen order: ALL
    // permutations of the declared motifs are gone through, the roles are unfolded into one list, and
    // it is required that in EVERY permutation every "save" has
    // a preceding check. Therefore for the two lawful motifs the check
    // passes with any order and does not predetermine the training contrast, while a set where
    // "save" stands as a separate motif without a preceding check
    // is always rejected.
    public static string? FindUnlawfulDeclaration(Motif[] declaredMotifs)
    {
        foreach (var permutation in Permutations(declaredMotifs))
        {
            var seenValidate = false;
            foreach (var motif in permutation)
            {
                foreach (var role in motif.RoleSequence)
                {
                    if (role == "Validate")
                        seenValidate = true;
                    else if (role == "Persist" && !seenValidate)
                        return "INVALID_GRAPH_PERSIST_BEFORE_VALIDATE";
                }
            }
        }

        return null;
    }

    // A number is always turned into a string identically, regardless of the language of the system: otherwise
    // the decimal separator would depend on the settings of the machine, and the raw data
    // of one experiment could not be compared with the raw data of another.
    private static string Inv(double value) =>
        value.ToString("F4", System.Globalization.CultureInfo.InvariantCulture);

    // All permutations of the declared motifs. There are two motifs, so there are two of them.
    private static IEnumerable<Motif[]> Permutations(Motif[] source)
    {
        if (source.Length <= 1)
        {
            yield return source;
            yield break;
        }

        for (var i = 0; i < source.Length; i++)
        {
            var head = source[i];
            var rest = source.Where((_, index) => index != i).ToArray();
            foreach (var tail in Permutations(rest))
                yield return [head, .. tail];
        }
    }

    // One access of the flow over one row of the panel.
    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<MotifRequest> request,
        CancellationToken cancellationToken = default)
    {
        var clock = Stopwatch.StartNew();
        var metrics = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var evidence = new List<string>();
        var warnings = new List<string>();

        // Step 1. The hard check of the lawfulness of the declared graph.
        var unlawful = FindUnlawfulDeclaration(_declaredMotifs);
        if (unlawful is not null)
        {
            UnlawfulRejections++;
            clock.Stop();
            metrics["rejected_before_memory_query"] = "true";
            metrics["rejected_before_unit_call"] = "true";
            metrics["reject_code"] = unlawful;
            metrics["declared_motifs"] = string.Join(" ; ", _declaredMotifs.Select(motif => motif.CanonicalSignature));
            metrics["wall_ms"] = Inv(clock.Elapsed.TotalMilliseconds);
            return OperationResult<LogicalFlowResult>.Ok(new LogicalFlowResult(
                request.FlowId,
                request.ScenarioId,
                "REJECTED_UNLAWFUL_GRAPH",
                "Объявленный граф отвергнут проверкой нижнего порядка: шаг сохранения стоит до любой проверки.",
                EmptySummary(),
                metrics,
                ["p9701/unlawful-declaration"],
                [unlawful]));
        }

        // Step 2. One access to the trained memory for the order of the motifs.
        var memoryMetadata = _requestPredicateSignatures.Length == 0
            ? new Dictionary<string, object>()
            : new Dictionary<string, object> { ["predicate_ids"] = _requestPredicateSignatures };

        var memoryRequest = new LogicalUnitRequest<MotifRequest>(
            request.RunId,
            "p9701-motif-order-memory",
            "higher-order-motif-order-reader",
            "orchestration",
            request.Input,
            request.Flags,
            memoryMetadata);

        NativeQueryCount++;
        var memoryResult = await _orderMemory.ExecuteAsync(memoryRequest, cancellationToken).ConfigureAwait(false);
        if (!memoryResult.IsSuccess)
        {
            clock.Stop();
            metrics["memory_error_code"] = memoryResult.ErrorCode ?? "UNKNOWN";
            metrics["wall_ms"] = Inv(clock.Elapsed.TotalMilliseconds);
            return OperationResult<LogicalFlowResult>.Ok(new LogicalFlowResult(
                request.FlowId,
                request.ScenarioId,
                "MEMORY_REFUSED",
                "Обученная память отказала; отказ сохранён отказом, а не нулевой точностью.",
                EmptySummary(),
                metrics,
                ["p9701/memory-refusal"],
                [memoryResult.ErrorCode ?? "UNKNOWN"]));
        }

        var answer = memoryResult.Value!;
        var learnedOrder = answer.Output.MotifIds;
        metrics["learned_order"] = string.Join(",", learnedOrder);
        metrics["memory_confidence"] = Inv(answer.Confidence);
        metrics["nearest_lesson_id"] = answer.EvidenceIds.Length > 0 ? answer.EvidenceIds[0] : "none";
        warnings.AddRange(answer.Warnings);
        evidence.AddRange(answer.EvidenceIds);

        // Step 3. The execution of the motifs in the learned order through typed
        // nodes of the graph. The depth of the execution is the number of nodes actually executed.
        var payload = new StepPayload(request.Input.Payload, false);
        var receiptIds = new List<string>();
        var ordinal = 0;

        foreach (var motifId in learnedOrder)
        {
            var motif = _declaredMotifs.FirstOrDefault(candidate => candidate.MotifId == motifId);
            if (motif is null)
            {
                clock.Stop();
                metrics["unknown_motif_id"] = motifId;
                metrics["wall_ms"] = Inv(clock.Elapsed.TotalMilliseconds);
                return OperationResult<LogicalFlowResult>.Ok(new LogicalFlowResult(
                    request.FlowId,
                    request.ScenarioId,
                    "UNKNOWN_MOTIF",
                    "Обученная память вернула опознаватель мотива, которого нет в объявленном графе.",
                    EmptySummary(),
                    metrics,
                    ["p9701/unknown-motif"],
                    ["UNKNOWN_MOTIF_ID"]));
            }

            foreach (var role in motif.RoleSequence)
            {
                ordinal++;
                var nodeId = request.Input.Registry.NodeIdForRole(role);
                var node = BuildNode(nodeId, role, request.RunId, ordinal, motif.MotifId, receiptIds);

                var stepRequest = new LogicalUnitRequest<StepPayload>(
                    request.RunId,
                    nodeId,
                    $"frozen-step-{role.ToLowerInvariant()}",
                    "orchestration",
                    payload,
                    request.Flags,
                    new Dictionary<string, object>());

                NodeExecutionCount++;
                var stepResult = await node.ExecuteAsync(stepRequest, cancellationToken).ConfigureAwait(false);
                if (!stepResult.IsSuccess)
                {
                    clock.Stop();
                    metrics["node_error_code"] = stepResult.ErrorCode ?? "UNKNOWN";
                    metrics["node_error_node_id"] = nodeId;
                    metrics["wall_ms"] = Inv(clock.Elapsed.TotalMilliseconds);
                    return OperationResult<LogicalFlowResult>.Ok(new LogicalFlowResult(
                        request.FlowId,
                        request.ScenarioId,
                        "NODE_REFUSED",
                        "Типизированный узел графа отказал; отказ сохранён отказом.",
                        EmptySummary(),
                        metrics,
                        ["p9701/node-refusal"],
                        [stepResult.ErrorCode ?? "UNKNOWN"]));
                }

                // The candidates of the node are materialized; the value of the step is read from
                // the receipt written inside the projection of the candidate.
                var materialized = stepResult.Value!.Output.ToArray();
                if (materialized.Length != 1)
                {
                    clock.Stop();
                    metrics["candidate_count"] = materialized.Length.ToString();
                    return OperationResult<LogicalFlowResult>.Ok(new LogicalFlowResult(
                        request.FlowId,
                        request.ScenarioId,
                        "CANDIDATE_CARDINALITY",
                        "Узел вернул не одного кандидата.",
                        EmptySummary(),
                        metrics,
                        ["p9701/candidate-cardinality"],
                        ["CANDIDATE_CARDINALITY_UNEXPECTED"]));
                }

                payload = _lastStepOutput!;
                evidence.Add(materialized[0].CandidateId);
            }
        }

        clock.Stop();
        metrics["executed_depth"] = ordinal.ToString();
        metrics["sink_value"] = _sink.Value ?? "none";
        metrics["sink_writes"] = _sink.Writes.ToString();
        metrics["final_payload_value"] = payload.Value;
        metrics["final_payload_validated"] = payload.Validated ? "true" : "false";
        metrics["candidate_receipts"] = string.Join(",", receiptIds);
        metrics["wall_ms"] = Inv(clock.Elapsed.TotalMilliseconds);

        return OperationResult<LogicalFlowResult>.Ok(new LogicalFlowResult(
            request.FlowId,
            request.ScenarioId,
            "EXECUTED",
            $"Выученный порядок мотивов {string.Join(",", learnedOrder)}; в приёмнике осталось «{_sink.Value ?? "ничего"}».",
            EmptySummary(),
            metrics,
            [.. evidence.Distinct(StringComparer.Ordinal)],
            [.. warnings]));
    }

    // The output of the last executed step. It is needed because a typed node
    // gives out the list of candidates and not the value of the step itself.
    private StepPayload? _lastStepOutput;

    // The assembly of a typed node of the graph on top of a frozen unit of a step.
    // The passport of the node is declared diagnostic: the mark of being trained in the product
    // is linked with a published checkpoint, which an ordinary memory
    // of neighbours does not have, so a false "trained" is not claimed here.
    private LogicalUnitDynamicGraphNode<StepPayload, StepPayload> BuildNode(
        string nodeId,
        string role,
        string runId,
        int ordinal,
        string motifId,
        List<string> receiptIds)
    {
        var descriptor = new DynamicGraphNodeDescriptor(
            nodeId,
            "orchestration",
            nameof(StepPayload),
            nameof(StepPayload),
            IsTrained: false,
            DeterministicFinalAuthority: false,
            RuntimeSemanticQualityClaimed: false,
            AuthorityRole: "diagnostics_only",
            CheckpointRef: null,
            ManifestRef: null);

        var unit = _unitsByRole[role];

        return LogicalUnitDynamicGraphNodeFactory.CreateContextual<StepPayload, StepPayload>(
            descriptor,
            unit,
            (unitRequest, unitResult) =>
            {
                // The value of the step is remembered here, because the node gives out
                // only the list of candidates.
                _lastStepOutput = unitResult.Output;

                var receiptId = _receipts.Add(new StepReceipt(
                    $"{runId}|{ordinal}|{nodeId}",
                    nodeId,
                    role,
                    motifId,
                    ordinal,
                    unitRequest.Input.Value,
                    unitResult.Output.Value,
                    unitRequest.Input.Validated,
                    unitResult.Output.Validated,
                    role == "Persist" ? _sink.Value : null));
                receiptIds.Add(receiptId);

                var traceRef = $"p9701/trace/{runId}/{ordinal}";
                var candidate = new GraphNodeCandidate(
                    $"{runId}|{ordinal}|{nodeId}|candidate",
                    unitRequest.UnitId,
                    [unitRequest.UnitId],
                    $"p9701/frozen-step-unit/{role}",
                    [$"p9701/receipt/{receiptId}"],
                    nameof(StepPayload),
                    unitResult.Confidence,
                    null,
                    [$"p9701/provenance/frozen-step/{role}"],
                    $"p9701/path-order/{motifId}/{ordinal}",
                    "lawful_frozen_step",
                    "materialized_in_local_receipt_store",
                    [],
                    ["p9701/fixture/motif-order-two-classes"],
                    traceRef,
                    [traceRef],
                    [$"p9701/receipt/{receiptId}"],
                    "not_applicable:no_teacher_in_this_experiment",
                    $"p9701/learned-order/{runId}",
                    "not_applicable:single_sequential_run",
                    "not_applicable:no_winner_selection",
                    "not_applicable:no_dpo_pairs_in_this_experiment",
                    SemanticQualityClaimed: false);

                return OperationResult<IReadOnlyList<GraphNodeCandidate>>.Ok([candidate]);
            });
    }

    // A summary of the flow is obligatory by the contract but is not measured in this experiment:
    // the subject answer is the value in the receiver and not the summary.
    private static LogicalFlowSummary EmptySummary() => new(
        "p9701-not-measured",
        0,
        0.0,
        0.0,
        "not_measured_in_this_experiment",
        false,
        false,
        false,
        "none",
        0.0,
        "сводка потока этим опытом не измеряется",
        "предметный ответ опыта — значение в приёмнике, не поля сводки",
        0.0,
        0.0);
}
