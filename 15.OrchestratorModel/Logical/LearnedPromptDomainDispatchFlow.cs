// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ProjectWikiDomain;
using TranslationDomain;

// This file is the consumer of the typed decision handoff: the first small wiring
// of the learned topic choice to a real separate recipient.
//
// What it does, in human terms. The container scenario receives the user's
// wording and the task content. It gives the wording to the selector's learned memory and
// gets that memory's route decision. It verifies the decision; the binding of the route to a handler it
// takes from the server-side catalog; and only after all comparisons does it give the TASK CONTENT
// to the real recipient through the recipient's own orchestrator. No match means a typed
// refusal and ZERO recipient calls.
//
// What it DELIBERATELY does not do. It does not choose the topic by the words of the request, does not
// extract identifiers from the printed plan text, does not substitute a canned answer for
// the recipient and does not treat "success" as the recipient's answer.

// The payload contract that the handler accepts. There is deliberately no zero value:
// an undeclared contract must not look like permission.
public enum LearnedDomainPayloadContract
{
    // The handler accepts the task content as ordinary non-empty task text.
    PlainTaskText = 1
}

// One admitted recipient entry. This is the composition, not the catalog: the catalog says WHICH binding
// is admitted for a learned route reference, while the entry says WHO answers by this binding.
public sealed record LearnedDomainRecipientRegistration(
    // The binding by which the composition finds this recipient.
    string BindingId,
    // The recipient's topic. It must match the topic returned by the catalog.
    string DomainTag,
    // The payload contract that this recipient accepts.
    LearnedDomainPayloadContract AcceptedPayloadContract,
    // The recipient itself: a real learning machine called through its own orchestrator.
    //
    // The field holds a NAMED recipient contract without a subject-domain parameter. Previously a learning
    // machine of exactly one subject domain stood here, and a second, translation machine
    // could not be put into the composition at all. This does not let a forgery in: the contract is
    // implemented only by an adapter that is built from a real learning machine.
    ILearnedDomainRecipient Recipient);

public sealed class LearnedPromptDomainDispatchFlow : ILogicalFlow<LogicalOrchestratorRequest>
{
    // Identity of this flow.
    public const string FlowId = "learned-prompt-domain-dispatch-flow";

    // The container scenario. It is NOT the target topic: the topic inside the container is chosen
    // only by the selector's restored learned memory.
    public const string ScenarioId = "learned-prompt-domain-dispatch";

    // The only key under which the typed payload travels in the request
    // metadata. One key and not a set of scattered strings, so that the task content
    // cannot be pieced together from text.
    public const string PayloadMetadataKey = "learned_domain_payload";

    // Trace mark of how the scenario was selected: the container scenario is not set by the user,
    // so the selection cannot be described by the mark "explicit" or "adaptive".
    public const string ScenarioSelectionModeValue = "learned-topic";

    // The key of the same trace mark in the request metadata. Historically the key is written
    // by the assistant; here it is named as a constant so that the comparison below and the tests read one string.
    public const string ScenarioSelectionModeMetadataKey = "scenario_selection_mode";

    // Keys of the trace metrics. They are public because by them a test reads the DELIVERED
    // task content and the chosen binding instead of retyping them as literals of its own.
    public const string FlowRefMetricKey = "learned_domain_flow_ref";
    public const string DomainTagMetricKey = "learned_domain_domain_tag";
    public const string BindingIdMetricKey = "learned_domain_binding_id";
    public const string PairIdMetricKey = "learned_domain_pair_id";
    public const string SourceCheckpointIdMetricKey = "learned_domain_source_checkpoint_id";
    public const string DeliveredTaskInputMetricKey = "learned_domain_delivered_task_input";
    public const string RecipientVerdictMetricKey = "learned_domain_recipient_verdict";
    public const string RecipientFlowIdMetricKey = "learned_domain_recipient_flow_id";

    // Server-owned trace keys: exactly these five keys the consumer itself puts into the recipient's metadata,
    // from the learned decision and from the catalog's answer. The list is declared by ONE owner and in
    // a definite order: both the comparison below and the key named in the refusal follow it, so
    // the named reason does not depend on the order of the caller's dictionary.
    private static readonly string[] ServerOwnedMetadataKeyList =
    [
        // The learned route reference: it is named by the memory, not by the caller.
        FlowRefMetricKey,
        // The handler binding: it is chosen by the server-side catalog.
        BindingIdMetricKey,
        // The handler topic: it too is chosen by the catalog.
        DomainTagMetricKey,
        // Identifier of the found learned pair: it belongs to the memory's decision.
        PairIdMetricKey,
        // The selector's source checkpoint: it is captured by the composition at assembly.
        SourceCheckpointIdMetricKey
    ];

    // The same list, public and read-only. It is public because by it a test
    // reads the ownership boundary FROM THE PRODUCT instead of retyping five strings as literals of its own.
    public static IReadOnlyList<string> ServerOwnedMetadataKeys => ServerOwnedMetadataKeyList;

    // Verdict of a successful connection: the answer was received from the real recipient.
    public const string RecipientAnsweredVerdict = "LEARNED_DOMAIN_RECIPIENT_ANSWERED";

    // Refusal codes. Each one is public because by it the caller and a test distinguish
    // exactly this reason and not a general "it did not work".
    public const string SelectorRequiredErrorCode = "LEARNED_DOMAIN_SELECTOR_REQUIRED";
    public const string CatalogRequiredErrorCode = "LEARNED_DOMAIN_CATALOG_REQUIRED";
    public const string RecipientsRequiredErrorCode = "LEARNED_DOMAIN_RECIPIENTS_REQUIRED";
    public const string RequestRequiredErrorCode = "LEARNED_DOMAIN_REQUEST_REQUIRED";
    public const string PayloadMissingErrorCode = "LEARNED_DOMAIN_PAYLOAD_MISSING";
    public const string PayloadPromptTransportMismatchErrorCode = "LEARNED_DOMAIN_PAYLOAD_PROMPT_TRANSPORT_MISMATCH";
    public const string ScenarioSelectionModeMismatchErrorCode = "LEARNED_DOMAIN_SCENARIO_SELECTION_MODE_MISMATCH";
    public const string HandoffMissingErrorCode = "LEARNED_DOMAIN_HANDOFF_MISSING";
    public const string RouteNotLearnedErrorCode = "LEARNED_DOMAIN_ROUTE_NOT_LEARNED";
    public const string RouteReferenceDisagreementErrorCode = "LEARNED_DOMAIN_ROUTE_REFERENCE_DISAGREEMENT";
    public const string TargetMustArriveUnresolvedErrorCode = "LEARNED_DOMAIN_TARGET_MUST_ARRIVE_UNRESOLVED";
    public const string SourceCheckpointMismatchErrorCode = "LEARNED_DOMAIN_SOURCE_CHECKPOINT_MISMATCH";
    public const string RecipientNotBoundErrorCode = "LEARNED_DOMAIN_RECIPIENT_NOT_BOUND";
    public const string RecipientDomainTagMismatchErrorCode = "LEARNED_DOMAIN_RECIPIENT_DOMAIN_TAG_MISMATCH";
    public const string PayloadContractMismatchErrorCode = "LEARNED_DOMAIN_PAYLOAD_CONTRACT_MISMATCH";

    // Refusal code: the caller tried to set a server-owned trace key in the task
    // metadata. The refusal is named by a separate code so that the caller and a test distinguish exactly
    // this reason and not a general "it did not work"; the passed key must not be silently overwritten: in this
    // wiring an attempt to decide for the server already gets a named refusal.
    public const string ServerOwnedMetadataFromCallerErrorCode = "LEARNED_DOMAIN_SERVER_OWNED_METADATA_FROM_CALLER";
    public const string RecipientResultRequiredErrorCode = "LEARNED_DOMAIN_RECIPIENT_RESULT_REQUIRED";
    public const string CancelledErrorCode = "CANCELLED";

    // The selector: the same product plan machine whose learned memory chooses the route. Its plan
    // output has no interface of its own in the project, so it is this very machine that stands here.
    private readonly OrchestrationPlanMachine _selector;

    // The accepted identity of the selector's source state, captured when the composition was assembled. If
    // the selector is trained further later, its identity will move ahead and stop matching the accepted one:
    // then the decision handoff does not reach the recipient.
    private readonly string _acceptedSourceCheckpointId;

    // The server-side catalog: the only source of the binding of a route to a handler.
    private readonly LearnedDomainTargetCatalog _catalog;

    // The composition of admitted recipients by binding.
    private readonly IReadOnlyDictionary<string, LearnedDomainRecipientRegistration> _recipients;

    // Creation only through the named assembly: there will be no empty or incomplete composition.
    private LearnedPromptDomainDispatchFlow(
        OrchestrationPlanMachine selector,
        string acceptedSourceCheckpointId,
        LearnedDomainTargetCatalog catalog,
        IReadOnlyDictionary<string, LearnedDomainRecipientRegistration> recipients)
    {
        // We store the selector of the accepted state.
        _selector = selector;

        // We store the identity of the accepted source state as of the composition assembly.
        _acceptedSourceCheckpointId = acceptedSourceCheckpointId;

        // We store the catalog of bindings.
        _catalog = catalog;

        // We store the composition of admitted recipients.
        _recipients = recipients;
    }

    // Composition assembly: the accepted selector, the catalog and the admitted recipients.
    public static OperationResult<LearnedPromptDomainDispatchFlow> Create(
        OrchestrationPlanMachine selector,
        LearnedDomainTargetCatalog catalog,
        IReadOnlyList<LearnedDomainRecipientRegistration> recipients)
    {
        // Without a selector there is nothing to choose the route with.
        if (selector is null)
            return OperationResult<LearnedPromptDomainDispatchFlow>.Fail("Селектор обязателен.", SelectorRequiredErrorCode);

        // Without a catalog there is nothing to bind the learned route reference to a handler with.
        if (catalog is null)
            return OperationResult<LearnedPromptDomainDispatchFlow>.Fail("Каталог обязателен.", CatalogRequiredErrorCode);

        // Without at least one admitted recipient there is no one to connect.
        if (recipients is null || recipients.Count == 0)
            return OperationResult<LearnedPromptDomainDispatchFlow>.Fail("Нужен хотя бы один допущенный получатель.", RecipientsRequiredErrorCode);

        // The composition is built by binding; a repeated binding is an unusable composition, not "the last one wins".
        var byBinding = new Dictionary<string, LearnedDomainRecipientRegistration>(StringComparer.Ordinal);
        foreach (var registration in recipients)
        {
            // A null entry, an empty binding, an empty topic or a null recipient is an unusable composition.
            if (registration is null ||
                string.IsNullOrWhiteSpace(registration.BindingId) ||
                string.IsNullOrWhiteSpace(registration.DomainTag) ||
                registration.Recipient is null ||
                !byBinding.TryAdd(registration.BindingId, registration))
            {
                return OperationResult<LearnedPromptDomainDispatchFlow>.Fail("Состав получателей негоден.", RecipientsRequiredErrorCode);
            }
        }

        // The identity of the accepted source state is captured exactly once, at assembly.
        return OperationResult<LearnedPromptDomainDispatchFlow>.Ok(new LearnedPromptDomainDispatchFlow(
            selector,
            selector.LearnedDomainSourceCheckpointId,
            catalog,
            byBinding));
    }

    // IssuingTranslationMachine returns the translation machine admitted by this binding,
    // if the recipient is assembled from exactly that machine. A test wrapper is not a machine and does not get here.
    public TranslationMachine? IssuingTranslationMachine(string bindingId)
    {
        // Without a binding it is unknown which recipient answered this request.
        if (string.IsNullOrWhiteSpace(bindingId))
            return null;

        // The binding is looked up in this dispatcher's composition, not in the whole process.
        if (!_recipients.TryGetValue(bindingId, out var registration) || registration.Recipient is null)
            return null;

        // The machine is taken only when the adapter holds a real translation machine.
        if (registration.Recipient is LearnedDomainMachineRecipient<TranslationDomain> recipient &&
            recipient.Machine is TranslationMachine issuingMachine)
            // This is the instance that answered, not a later loaded copy of the same version.
            return issuingMachine;

        // Another recipient by this binding is not a translation machine.
        return null;
    }

    // Container pass: the user's wording -> the decision of the learned memory -> comparisons ->
    // the real recipient.
    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<LogicalOrchestratorRequest> request,
        CancellationToken cancellationToken = default)
    {
        // Cancellation is returned in the same result envelope as all other outcomes.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalFlowResult>.Fail("Отменено.", CancelledErrorCode);

        // Without a request and without its input there is nothing to work with.
        if (request is null || request.Input is null)
            return OperationResult<LogicalFlowResult>.Fail("Запрос обязателен.", RequestRequiredErrorCode);

        // The typed payload is read under ONE key and only as a typed
        // record: there is no text parsing here.
        if (request.Input.Metadata is null ||
            !request.Input.Metadata.TryGetValue(PayloadMetadataKey, out var rawPayload) ||
            rawPayload is not LearnedPromptDomainRequest payload)
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Типизированная полезная нагрузка под ключом '{PayloadMetadataKey}' обязательна.",
                PayloadMissingErrorCode);
        }

        // The user's wording in the payload and in the request must be one and the same:
        // this way a distortion of the original wording along the way becomes a refusal, not a quiet substitution.
        if (!string.Equals(payload.UserPrompt, request.Input.UserRequest, StringComparison.Ordinal))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                "Формулировка пользователя в полезной нагрузке и в запросе не совпадают.",
                PayloadPromptTransportMismatchErrorCode);
        }

        // Trace comparison: the container works only when the scenario was selected as a container one
        // by the learned topic. If request preparation ever brings back the former static
        // preselection or the ordinary adaptive path, the wiring must refuse and not keep silent.
        if (!request.Input.Metadata.TryGetValue(ScenarioSelectionModeMetadataKey, out var rawMode) ||
            rawMode is not string selectionMode ||
            !string.Equals(selectionMode, ScenarioSelectionModeValue, StringComparison.Ordinal))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Способ выбора сценария обязан быть '{ScenarioSelectionModeValue}'.",
                ScenarioSelectionModeMismatchErrorCode);
        }

        // The topic is chosen ONLY by the selector's learned memory, and only by the user's wording.
        var generated = await _selector.GeneratePlanAsync(payload.UserPrompt, cancellationToken);

        // The selector's refusal is carried over as is: the consumer has no interpretation of its own.
        if (!generated.IsSuccess)
            return generated.MapError<LogicalFlowResult>();

        // No decision handoff means there was no learned decision about the recipient.
        if (generated.Value!.Handoff is null)
        {
            return OperationResult<LogicalFlowResult>.Fail(
                "Выученного решения о получателе на этом маршруте нет.",
                HandoffMissingErrorCode);
        }

        // Next comes the common seam of admission and recipient call, the same as for a decision handoff
        // that came from elsewhere.
        return await DispatchHandoffAsync(generated.Value!.Handoff!, payload, request.RunId, cancellationToken);
    }

    // The common seam: admission of the decision handoff and the recipient call. It is public because
    // a damaged decision handoff is supposed to be tested directly at the consumer: without
    // training, without plan output and without a recipient call.
    public async Task<OperationResult<LogicalFlowResult>> DispatchHandoffAsync(
        LearnedDomainHandoff handoff,
        LearnedPromptDomainRequest payload,
        string runId,
        CancellationToken cancellationToken = default)
    {
        // Cancellation is checked before any comparison and before any call.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalFlowResult>.Fail("Отменено.", CancelledErrorCode);

        // Without a decision handoff, a payload or a decision status there is nothing to admit.
        if (handoff is null || payload is null || handoff.Decision is null)
            return OperationResult<LogicalFlowResult>.Fail("Передача решения обязательна.", HandoffMissingErrorCode);

        // Comparison 1: the decision is learned and selected. An unfilled or negative kind of decision
        // is not permission to call the recipient.
        if (handoff.Decision.Kind != LearnedDomainDecisionKind.LearnedRouteSelected)
        {
            return OperationResult<LogicalFlowResult>.Fail(
                "Выученная память маршрут не выбрала.",
                RouteNotLearnedErrorCode);
        }

        // Comparison 2: equality of the three route references. The consumer compares them ITSELF and does not
        // trust the summary flag: the grounding reference, the pair reference and the positive target reference
        // must name one and the same route, and that same route must stand in the handoff key.
        //
        // Why this is a separate comparison. Without it the consumer would take the reference that happens
        // to be in the catalog and would call the real recipient by a decision assembled from
        // different places. Then the answer would look like proof of the transfer without being one.
        if (!RouteReferencesAgree(handoff))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                "Три ссылки маршрута в передаче решения не совпадают между собой.",
                RouteReferenceDisagreementErrorCode);
        }

        // Comparison 3: the target must arrive UNRESOLVED. Choosing the handler is the catalog's right;
        // a handoff that arrives with an already chosen binding chooses the handler for the server.
        if (!string.Equals(handoff.TargetDomainTag, LearnedDomainHandoff.UnresolvedServerOwnedTarget, StringComparison.Ordinal) ||
            !string.Equals(handoff.TargetBindingId, LearnedDomainHandoff.UnresolvedServerOwnedTarget, StringComparison.Ordinal))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                "Тема и привязка обработчика обязаны прийти нерешёнными: их решает каталог.",
                TargetMustArriveUnresolvedErrorCode);
        }

        // Comparison 4: the source state checkpoint matches the one accepted in the composition.
        if (!string.Equals(handoff.SourceCheckpointId, _acceptedSourceCheckpointId, StringComparison.Ordinal))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Исходная контрольная точка '{handoff.SourceCheckpointId}' не совпадает с принятой '{_acceptedSourceCheckpointId}'.",
                SourceCheckpointMismatchErrorCode);
        }

        // Comparison 5: the binding is taken from the catalog by the already learned route reference.
        var resolved = _catalog.Resolve(handoff.FlowRef);

        // The catalog's refusal is carried over as is: the named reason is preserved.
        if (!resolved.IsSuccess)
            return resolved.MapError<LogicalFlowResult>();

        // Comparison 6: for the binding from the catalog the composition has an admitted recipient.
        if (!_recipients.TryGetValue(resolved.Value!.BindingId, out var registration))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Для привязки '{resolved.Value!.BindingId}' допущенного получателя нет.",
                RecipientNotBoundErrorCode);
        }

        // Comparison 7: the topic of the admitted recipient matches the topic from the catalog.
        if (!string.Equals(registration.DomainTag, resolved.Value!.DomainTag, StringComparison.Ordinal))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Тема получателя '{registration.DomainTag}' не совпадает с темой каталога '{resolved.Value!.DomainTag}'.",
                RecipientDomainTagMismatchErrorCode);
        }

        // Comparison 8: the task content fits the contract of the chosen handler.
        if (!PayloadFitsContract(payload, registration.AcceptedPayloadContract))
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Содержимое задачи не подходит договору '{registration.AcceptedPayloadContract}'.",
                PayloadContractMismatchErrorCode);
        }

        // Comparison 9: the caller does NOT set server-owned trace keys. These five keys are filled by the server
        // (the learned decision and the catalog), so a server-owned key passed by the caller gets
        // a named refusal, not a quiet overwriting of the catalog value. The comparison is narrow: it looks
        // ONLY at the server-owned keys, while harmless task metadata (language, direction, translation
        // topic and others) it lets through as before.
        var callerSuppliedServerOwnedKey = FindServerOwnedMetadataKey(payload);

        // The refusal comes BEFORE the single recipient call, so the recipient is not called even once.
        if (callerSuppliedServerOwnedKey is not null)
        {
            return OperationResult<LogicalFlowResult>.Fail(
                $"Ключ '{callerSuppliedServerOwnedKey}' принадлежит серверу: вызывающий задавать его не вправе.",
                ServerOwnedMetadataFromCallerErrorCode);
        }

        // Cancellation is checked once more immediately before the single recipient call.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalFlowResult>.Fail("Отменено.", CancelledErrorCode);

        // The recipient is called through its own orchestrator: first it hands that orchestrator over.
        var orchestrator = await registration.Recipient.GetOrchestratorAsync(cancellationToken);

        // The recipient's refusal when handing over the orchestrator is carried over as is.
        if (!orchestrator.IsSuccess)
            return orchestrator.MapError<LogicalFlowResult>();

        // A null orchestrator on success is an unusable recipient result, not a working path.
        if (orchestrator.Value is null)
            return OperationResult<LogicalFlowResult>.Fail("Получатель не дал оркестратора.", RecipientResultRequiredErrorCode);

        // The recipient's trace metadata: it shows who was called and by which decision. The dictionary
        // is assembled in two layers, and the order of the layers here is a SECOND LAYER OF PROTECTION, not decoration.
        var recipientMetadata = new Dictionary<string, object>(StringComparer.Ordinal);

        // Layer 1: the caller's task metadata is carried over as is, without interpretation.
        foreach (var item in payload.TaskMetadata ?? new Dictionary<string, string>(StringComparer.Ordinal))
            recipientMetadata[item.Key] = item.Value;

        // Layer 2: the server-owned trace keys are written LAST, over the caller's layer. The ninth
        // comparison above would already not have let a server-owned key from the caller through; this order holds
        // the ownership boundary also in case that comparison is ever weakened or moved.

        // The learned route reference by which the handler was chosen.
        recipientMetadata[FlowRefMetricKey] = handoff.FlowRef;

        // The handler binding obtained from the catalog.
        recipientMetadata[BindingIdMetricKey] = resolved.Value!.BindingId;

        // The handler topic obtained from the catalog.
        recipientMetadata[DomainTagMetricKey] = resolved.Value!.DomainTag;

        // Identifier of the found learned pair.
        recipientMetadata[PairIdMetricKey] = handoff.PairId;

        // The selector's source checkpoint.
        recipientMetadata[SourceCheckpointIdMetricKey] = handoff.SourceCheckpointId;

        // The recipient is given the TASK CONTENT, not the topic selection wording. The binding from the catalog
        // serves as the recipient's scenario, so that the consumer stays neutral to the topic.
        var recipientRequest = new LogicalOrchestratorRequest(
            string.IsNullOrWhiteSpace(runId) ? handoff.RunId : runId,
            resolved.Value!.BindingId,
            payload.TaskInput,
            null,
            recipientMetadata);

        // The single recipient call of the whole pass.
        var recipientResult = await orchestrator.Value!.RunAsync(recipientRequest, cancellationToken);

        // The recipient's refusal is carried over as is.
        if (!recipientResult.IsSuccess)
            return recipientResult.MapError<LogicalFlowResult>();

        // An empty answer on success is an unusable recipient result.
        if (recipientResult.Value is null)
            return OperationResult<LogicalFlowResult>.Fail("Получатель не дал результата.", RecipientResultRequiredErrorCode);

        // We assemble the container answer: the human answer is the recipient's ACTUAL answer.
        return OperationResult<LogicalFlowResult>.Ok(BuildFlowResult(handoff, payload, resolved.Value!, recipientResult.Value!));
    }

    // Comparison of the equality of the three route references plus the decision handoff key. Moved out into
    // a separate step so that it cannot get "lost" inside a long condition.
    private static bool RouteReferencesAgree(LearnedDomainHandoff handoff)
    {
        // The grounding reference must match the decision handoff key.
        if (!string.Equals(handoff.FlowRef, handoff.Decision.GroundingFlowRef, StringComparison.Ordinal))
            return false;

        // The found pair's reference must match the grounding reference.
        if (!string.Equals(handoff.Decision.GroundingFlowRef, handoff.Decision.PairFlowRef, StringComparison.Ordinal))
            return false;

        // The positive target reference must match the pair reference.
        if (!string.Equals(handoff.Decision.PairFlowRef, handoff.Decision.ChosenFlowRef, StringComparison.Ordinal))
            return false;

        // An empty route reference does not count as agreement: there would be nothing to agree on.
        return !string.IsNullOrWhiteSpace(handoff.FlowRef);
    }

    // Search for a server-owned trace key among the caller's task metadata. Returns
    // the first server-owned key found, or null when there are no such keys.
    private static string? FindServerOwnedMetadataKey(LearnedPromptDomainRequest payload)
    {
        // Empty task metadata is enough: there is nothing set on the server's behalf.
        if (payload.TaskMetadata is null || payload.TaskMetadata.Count == 0)
            return null;

        // The iteration goes over the server list in its declared order, not over the caller's
        // dictionary: this way the key named in the refusal is the same for any order of the metadata.
        foreach (var serverOwnedKey in ServerOwnedMetadataKeyList)
        {
            // The comparison is literal, as in the recipient's metadata dictionary. A key in another spelling
            // does not overwrite the server value, so there is no reason to refuse on it: the comparison
            // must stay narrow.
            foreach (var item in payload.TaskMetadata)
            {
                // A match is found: there is nothing more to search for, the refusal reason is already named.
                if (StringComparer.Ordinal.Equals(item.Key, serverOwnedKey))
                    return serverOwnedKey;
            }
        }

        // There are no server-owned keys among the task metadata: the comparison is passed, there will be no refusal.
        return null;
    }

    // Check of the payload contract of the chosen handler.
    private static bool PayloadFitsContract(LearnedPromptDomainRequest payload, LearnedDomainPayloadContract contract)
        // Plain task text must be non-empty: with empty task content there is nothing to deliver.
        => contract == LearnedDomainPayloadContract.PlainTaskText && !string.IsNullOrWhiteSpace(payload.TaskInput);

    // Assembly of the container answer around the recipient's actual answer.
    private static LogicalFlowResult BuildFlowResult(
        LearnedDomainHandoff handoff,
        LearnedPromptDomainRequest payload,
        LearnedDomainTarget target,
        LogicalOrchestratorResult recipientResult)
    {
        // The trace metrics are assembled in TWO LAYERS, and the order of the layers here is PROTECTION OF THE
        // OWNERSHIP BOUNDARY, not decoration. The recipient's metadata dictionary above is assembled in the same order:
        // first what is foreign as is, then our own on top. Previously this dictionary was built from scratch out of the
        // container keys alone, and the recipient's native trace metrics (the Wiki evidence index,
        // the translation direction, topic and state version) were lost at the wrapper, although
        // the existing correction receipt reads them.
        var metrics = new Dictionary<string, string>(StringComparer.Ordinal);

        // Layer 1: the recipient's native trace metrics are carried over AS IS: without interpretation, without
        // renaming and without selection. The container has no opinion of its own about the recipient's metrics;
        // an empty recipient answer gives an empty layer naturally, not by force.
        foreach (var item in recipientResult.FlowResult?.Metrics ?? new Dictionary<string, string>(StringComparer.Ordinal))
            metrics[item.Key] = item.Value;

        // Layer 2: the container keys are written LAST, over the recipient's layer. On
        // a name collision the server value wins: the five route keys belong
        // to the learned decision and the catalog, so a recipient key of the same name does not replace them.

        // The learned route reference.
        metrics[FlowRefMetricKey] = handoff.FlowRef;

        // The handler topic from the catalog.
        metrics[DomainTagMetricKey] = target.DomainTag;

        // The handler binding from the catalog.
        metrics[BindingIdMetricKey] = target.BindingId;

        // The found learned pair.
        metrics[PairIdMetricKey] = handoff.PairId;

        // The selector's source checkpoint.
        metrics[SourceCheckpointIdMetricKey] = handoff.SourceCheckpointId;

        // The task content delivered verbatim to the recipient.
        metrics[DeliveredTaskInputMetricKey] = payload.TaskInput;

        // The verdict of the recipient itself.
        metrics[RecipientVerdictMetricKey] = recipientResult.OverallVerdict;

        // The flow that the recipient chose inside itself.
        metrics[RecipientFlowIdMetricKey] = recipientResult.SelectedFlowId;

        // Brief summary of the pass; there are no quality measurements here and there must not be any.
        var summary = new LogicalFlowSummary(
            "learned-prompt-domain-dispatch-summary",
            1,
            0.0,
            1.0,
            "recipient_invoked",
            false,
            true,
            false,
            "complete",
            1.0,
            "learned route delivered to the bound recipient",
            "",
            0,
            0);

        // The container answer: the human answer is exactly what the recipient answered.
        return new LogicalFlowResult(
            FlowId,
            ScenarioId,
            RecipientAnsweredVerdict,
            recipientResult.FinalHumanResult,
            summary,
            metrics,
            // The evidence is the recipient's own evidence index. Previously an empty list stood here, and
            // the Wiki recipient's evidence index was lost at the wrapper. An empty array remains only
            // when the recipient itself has no evidence: naturally, not by force.
            recipientResult.FlowResult?.EvidenceIds ?? [],
            recipientResult.Warnings);
    }
}
