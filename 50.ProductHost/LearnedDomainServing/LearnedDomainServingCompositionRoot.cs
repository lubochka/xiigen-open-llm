// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProductHost.LearnedDomainServing;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;
using ProjectWikiDomain;
using TranslationDomain;

// The translator's domain is named the same as its namespace, so the simple name
// would be ambiguous. The alias removes the ambiguity without introducing a type of its own.
using TranslationDomainModel = global::TranslationDomain.TranslationDomain;

// This assembly brings up ALREADY ACCEPTED trained state from disk and assembles the connection
// composition from it with the existing product factory. It has no domain logic of its own at all.
//
// What it does, in human terms. It loads the saved topic choice memory and two
// saved recipient states with the real product loads; it rebuilds
// the Wiki recipient from its five real parts, as the product itself does; it takes the
// binding catalog of three rows on the server side; and it gives all this to the ONE existing
// product entry of composition assembly. It passes the request to the existing typed entry
// of the assistant, and nothing more.
//
// What it DELIBERATELY does not do and why. It does not train and does not save a single
// checkpoint: otherwise "serving the accepted state" would become new training. It does not choose the topic by
// the words of the request, does not hold a second choice memory, does not assign the recipient and does not substitute
// a prepared answer: the topic is chosen only by the loaded memory, the recipient is assigned only by
// the catalog, and only the real recipient answers. It does not write adapters of its own to the
// recipients: it takes the two product ones.
public sealed class LearnedDomainServingCompositionRoot
{
    // The boundary of this endpoint in one line. It names both what the endpoint does NOT do and the fact
    // that agent sessions are not persisted at it: a person must see this and not have to read it out of the code.
    public const string ServingBoundary =
        "restored_learned_domain_routing_to_real_recipients_only_loopback_no_session_persistence_" +
        "no_training_no_teacher_no_dpo_no_product_ready";

    // Refusal code: there is no configuration of the learned endpoint, and without the state paths there is nothing to assemble the composition from.
    public const string ConfigurationRequiredErrorCode = "LEARNED_DOMAIN_SERVING_CONFIGURATION_REQUIRED";

    // Refusal code: the session storage contract was not passed, while the product composition factory requires it.
    public const string StorageRequiredErrorCode = "LEARNED_DOMAIN_SERVING_STORAGE_REQUIRED";

    // Refusal code: the saved topic choice memory was not restored.
    public const string SelectorRestoreFailedErrorCode = "LEARNED_DOMAIN_SERVING_SELECTOR_RESTORE_FAILED";

    // Refusal code: the saved state of the orchestration topic recipient was not restored.
    public const string OrchestrationRecipientRestoreFailedErrorCode =
        "LEARNED_DOMAIN_SERVING_ORCHESTRATION_RECIPIENT_RESTORE_FAILED";

    // Refusal code: the saved state of the translation recipient was not restored.
    public const string TranslationRecipientRestoreFailedErrorCode =
        "LEARNED_DOMAIN_SERVING_TRANSLATION_RECIPIENT_RESTORE_FAILED";

    // Refusal code: the Wiki recipient was not rebuilt from the real root of its domain.
    public const string WikiRecipientRestoreFailedErrorCode =
        "LEARNED_DOMAIN_SERVING_WIKI_RECIPIENT_RESTORE_FAILED";

    // Refusal code: the product composition factory refused; its own reason is carried over as is.
    public const string CompositionFailedErrorCode = "LEARNED_DOMAIN_SERVING_COMPOSITION_FAILED";

    // Refusal code: there is no request at all.
    public const string RequestRequiredErrorCode = "LEARNED_DOMAIN_SERVING_REQUEST_REQUIRED";

    // Refusal code: the user's wording is empty or longer than permissible.
    public const string UserPromptInvalidErrorCode = "LEARNED_DOMAIN_SERVING_USER_PROMPT_INVALID";

    // Refusal code: the task content is empty or longer than permissible.
    public const string TaskInputInvalidErrorCode = "LEARNED_DOMAIN_SERVING_TASK_INPUT_INVALID";

    // The refusal code of the session storage: this endpoint does not persist sessions and honestly says so instead
    // of returning success as if the saving had happened.
    public const string SessionPersistenceUnavailableErrorCode =
        "LEARNED_DOMAIN_SERVING_SESSION_PERSISTENCE_UNAVAILABLE";

    // The refusal code of cancellation: the same as in all the other paths of this server.
    public const string CancelledErrorCode = "CANCELLED";

    // The length limit of both request strings. It has the same meaning as in the existing endpoint: a protection
    // against unlimited input, not a measurement of quality.
    private const int MaximumRequestLength = 32_768;

    // The assembled assistant: the only owner of the typed entry of the connection.
    private readonly LogicalOrchestratorAssistant _assistant;

    // The admitted recipients in the declared order of the catalog. The field is needed for an honest number
    // of recipients in the readiness: "the choice of a recipient" must be a fact of the composition and not a word.
    private readonly IReadOnlyList<LearnedDomainRecipientRegistration> _recipients;

    // The number of rows of the server-side catalog; it is read from the catalog itself and not set by hand.
    private readonly int _catalogRowCount;

    // The identity of the source state of the topic choice memory, taken from the loaded memory itself.
    private readonly string _selectorSourceCheckpointId;

    // The counter of calls to the typed entry of the assistant; it serves only the trace, not quality.
    private long _assistantInvocationCount;

    // Creation only through the named assembly below: there will be no incomplete composition.
    private LearnedDomainServingCompositionRoot(
        LogicalOrchestratorAssistant assistant,
        IReadOnlyList<LearnedDomainRecipientRegistration> recipients,
        int catalogRowCount,
        string selectorSourceCheckpointId)
    {
        // We store the assembled assistant; it must not be changed after the assembly.
        _assistant = assistant;

        // We store the list of admitted recipients for an honest number in the readiness.
        _recipients = recipients;

        // We store the number of catalog rows, read from the catalog itself.
        _catalogRowCount = catalogRowCount;

        // We store the identity of the source state of the topic choice memory.
        _selectorSourceCheckpointId = selectorSourceCheckpointId;
    }

    // The container scenario of the connection; it is read from the product and not retyped here.
    public string ScenarioId => LearnedPromptDomainDispatchFlow.ScenarioId;

    // How many real recipients are admitted to the composition. Three is a fact of the assembly.
    public int RecipientCount => _recipients.Count;

    // How many rows there are in the binding catalog on the server side.
    public int CatalogRowCount => _catalogRowCount;

    // The identity of the source state of the topic choice memory: it shows which state decides.
    public string SelectorSourceCheckpointId => _selectorSourceCheckpointId;

    // How many times the typed entry of the assistant was called during the life of this composition.
    public long AssistantInvocationCount => Interlocked.Read(ref _assistantInvocationCount);

    // The bindings of the admitted recipients in the declared order: the readiness needs the open list.
    public IReadOnlyList<string> AdmittedBindingIds =>
        // The list is built from the same composition that the product calls and not from a second list.
        _recipients.Select(registration => registration.BindingId).ToArray();

    // Assembling the composition from the already accepted state on disk.
    public static async Task<OperationResult<LearnedDomainServingCompositionRoot>> CreateAsync(
        LearnedDomainServingHostConfiguration configuration,
        ISessionStorage storage,
        CancellationToken cancellationToken = default)
    {
        // Cancellation is returned in the same result envelope as all other outcomes.
        if (cancellationToken.IsCancellationRequested)
            return Failed("Отменено.", CancelledErrorCode);

        // Without the configuration it is unknown which state to serve.
        if (configuration is null)
            return Failed("Настройка обученного входа обязательна.", ConfigurationRequiredErrorCode);

        // Without the session storage contract the product composition factory will refuse with its own code.
        if (storage is null)
            return Failed("Договор хранилища сессий обязателен.", StorageRequiredErrorCode);

        // Step 1 of 6: the REAL product load of the saved topic choice memory from disk.
        var selector = await OrchestrationPlanMachine.LoadCheckpointAsync(
            configuration.SelectorCheckpointPath,
            cancellationToken);

        // A load refusal is visible by a named reason and not by a general "it did not work".
        if (!selector.IsSuccess || selector.Value is null)
        {
            return Failed(
                $"Память выбора темы не восстановилась: {selector.ErrorCode} {selector.ErrorMessage}",
                SelectorRestoreFailedErrorCode);
        }

        // Step 2 of 6: the same real load for the state of the orchestration topic recipient.
        var orchestrationRecipient = await OrchestrationPlanMachine.LoadCheckpointAsync(
            configuration.OrchestrationRecipientCheckpointPath,
            cancellationToken);

        // A load refusal of the recipient is also named by a separate reason.
        if (!orchestrationRecipient.IsSuccess || orchestrationRecipient.Value is null)
        {
            return Failed(
                $"Получатель темы оркестрации не восстановился: {orchestrationRecipient.ErrorCode} {orchestrationRecipient.ErrorMessage}",
                OrchestrationRecipientRestoreFailedErrorCode);
        }

        // Step 3 of 6: the real product load of the translation recipient's state.
        var translationRecipient = await TranslationMachine.LoadCheckpointAsync(
            configuration.TranslationRecipientCheckpointPath,
            cancellationToken);

        // A load refusal of the translation state is named by its own reason.
        if (!translationRecipient.IsSuccess || translationRecipient.Value is null)
        {
            return Failed(
                $"Переводческий получатель не восстановился: {translationRecipient.ErrorCode} {translationRecipient.ErrorMessage}",
                TranslationRecipientRestoreFailedErrorCode);
        }

        // Step 4 of 6: the Wiki recipient is rebuilt from the real root of its domain.
        var wikiRecipient = BuildWikiRecipient(configuration.WikiDomainRoot);

        // A refusal to rebuild the Wiki recipient is named by its own reason.
        if (!wikiRecipient.IsSuccess || wikiRecipient.Value is null)
        {
            return Failed(
                $"Wiki-получатель не пересобрался: {wikiRecipient.ErrorCode} {wikiRecipient.ErrorMessage}",
                WikiRecipientRestoreFailedErrorCode);
        }

        // The adapter of the orchestration topic recipient is THE PRODUCT ONE, none of our own is written here.
        var orchestrationAdapter = LearnedDomainMachineRecipient<OrchestrationPlanDomain>.Create(
            orchestrationRecipient.Value!.Machine);

        // A refusal of the adapter assembly is carried over with its own named reason.
        if (!orchestrationAdapter.IsSuccess || orchestrationAdapter.Value is null)
        {
            return Failed(
                $"Переходник получателя темы оркестрации не собрался: {orchestrationAdapter.ErrorCode}",
                OrchestrationRecipientRestoreFailedErrorCode);
        }

        // The adapter of the translation recipient is the same product one, only with another domain.
        var translationAdapter = LearnedDomainMachineRecipient<TranslationDomainModel>.Create(
            translationRecipient.Value!.Machine);

        // A refusal of the adapter assembly is carried over with its own named reason.
        if (!translationAdapter.IsSuccess || translationAdapter.Value is null)
        {
            return Failed(
                $"Переходник переводческого получателя не собрался: {translationAdapter.ErrorCode}",
                TranslationRecipientRestoreFailedErrorCode);
        }

        // Step 5 of 6: the server-side binding catalog of three rows, by the product factory.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection();

        // Three records of the composition: each names the binding, the topic and the payload contract. The choice
        // between them is made by the loaded memory and not by the order of this list.
        var recipients = new[]
        {
            // The record of the orchestration topic recipient.
            new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.OrchestrationBindingId,
                LearnedDomainTargetCatalog.OrchestrationDomainTag,
                LearnedDomainPayloadContract.PlainTaskText,
                orchestrationAdapter.Value!),

            // The record of the translation recipient.
            new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.TranslationBindingId,
                LearnedDomainTargetCatalog.TranslationDomainTag,
                LearnedDomainPayloadContract.PlainTaskText,
                translationAdapter.Value!),

            // The record of the Wiki recipient.
            new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.WikiBindingId,
                LearnedDomainTargetCatalog.WikiDomainTag,
                LearnedDomainPayloadContract.PlainTaskText,
                wikiRecipient.Value!)
        };

        // Step 6 of 6: the composition is assembled by ONE call of the existing product entry.
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            storage,
            selector.Value!.Machine,
            catalog,
            recipients);

        // A refusal of the product factory is carried over with its own reason in the human text.
        if (!assistant.IsSuccess || assistant.Value is null)
        {
            return Failed(
                $"Продуктовая фабрика состава отказала: {assistant.ErrorCode} {assistant.ErrorMessage}",
                CompositionFailedErrorCode);
        }

        // The finished composition is returned together with the numbers that a person reads in the endpoint's readiness.
        return OperationResult<LearnedDomainServingCompositionRoot>.Ok(
            new LearnedDomainServingCompositionRoot(
                assistant.Value!,
                recipients,
                catalog.Count,
                selector.Value!.Machine.LearnedDomainSourceCheckpointId));
    }

    // The pass of one call: the wording chooses the topic, the task content goes to the recipient.
    public async Task<OperationResult<LogicalAssistantRunResult>> ExecuteAsync(
        LearnedDomainServingRequest request,
        CancellationToken cancellationToken = default)
    {
        // Cancellation is returned in the same result envelope as all other outcomes.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalAssistantRunResult>.Fail("Отменено.", CancelledErrorCode);

        // Without a request there is nothing to work with.
        if (request is null)
            return OperationResult<LogicalAssistantRunResult>.Fail("Запрос обязателен.", RequestRequiredErrorCode);

        // An empty or too long user's wording is an unusable input.
        if (string.IsNullOrWhiteSpace(request.UserPrompt) || request.UserPrompt.Length > MaximumRequestLength)
            return OperationResult<LogicalAssistantRunResult>.Fail("Формулировка пользователя негодна.", UserPromptInvalidErrorCode);

        // Empty or too long task content is also an unusable input.
        if (string.IsNullOrWhiteSpace(request.TaskInput) || request.TaskInput.Length > MaximumRequestLength)
            return OperationResult<LogicalAssistantRunResult>.Fail("Содержимое задачи негодно.", TaskInputInvalidErrorCode);

        // The call counter grows BEFORE the call: it shows the fact of the call even on a refusal.
        Interlocked.Increment(ref _assistantInvocationCount);

        // The only call of the existing typed entry of the assistant. This endpoint does not set the scenario, the topic,
        // the binding and the checkpoint: the memory and the catalog decide them. The server trace
        // keys are not passed at all: the dictionary of additional task metadata is empty.
        return await _assistant.RunAsync(
            new LearnedPromptDomainRequest(
                request.UserPrompt,
                request.TaskInput,
                new Dictionary<string, string>(StringComparer.Ordinal)),
            cancellationToken);
    }

    // The session storage of this endpoint: it keeps no sessions and does not offer to keep them.
    //
    // Why this is NOT a fake of the transfer. The product composition factory requires the contract of the agent
    // session storage because OTHER paths of the assistant use it. The trained decision about the topic
    // comes from the choice memory loaded from disk, the assignment of the recipient from the catalog on
    // the server side, and the answer from the real recipient; none of these three places touches the session
    // storage. Saving a session here honestly refuses with a named code and does not
    // return success as if the write had happened; the list of sessions tells the truth: it is empty.
    public static ISessionStorage CreateSessionStateAbsentStorage()
        // A separate named assembly is needed so that the caller does not create a storage of its own.
        => new SessionStateAbsentStorage();

    // Assembling the real Wiki recipient from its five real parts, exactly in the order
    // in which the product itself assembles it. An implementation of one's own must not be put in place of the orchestrator:
    // it is precisely the product class that is created below.
    private static OperationResult<ILearnedDomainRecipient> BuildWikiRecipient(string wikiDomainRoot)
    {
        // Part 1 of 5: the real evidence index of the project is read from disk and not made up.
        var evidenceIndex = ProjectEvidenceIndex.LoadFromWikiDomain(wikiDomainRoot);

        // A refusal to read the evidence index is carried over with its own reason.
        if (!evidenceIndex.IsSuccess || evidenceIndex.Value is null)
        {
            return OperationResult<ILearnedDomainRecipient>.Fail(
                $"Указатель улик Wiki не загрузился: {evidenceIndex.ErrorCode} {evidenceIndex.ErrorMessage}",
                WikiRecipientRestoreFailedErrorCode);
        }

        // Part 2 of 5: the real context builder on top of the same evidence index.
        var retriever = new WikiContextRetriever(evidenceIndex.Value!);

        // Part 3 of 5: the real query planning flow.
        var queryPlanningFlow = new ProjectWikiQueryPlanningFlow();

        // Part 4 of 5: the real answer unit.
        var modelUnit = new ProjectLocalWikiModelUnit();

        // Part 5 of 5: the real answer verifier.
        var verifier = new ProjectAnswerVerifier();

        // The default project identifier is taken from the NAME of the configured Wiki directory and is not
        // baked in as a string: the orchestrator uses it once as the default value of a report
        // field and overrides it with the request's metadata. The outdated name of a test rig directory does not get
        // into the product.
        var projectId = ResolveProjectIdFromWikiRoot(wikiDomainRoot);

        // The real product orchestrator is assembled from five parts and two string parameters.
        var orchestrator = new ProjectLocalWikiOrchestrator(
            queryPlanningFlow,
            retriever,
            modelUnit,
            verifier,
            evidenceIndex.Value!,
            projectId,
            wikiDomainRoot);

        // The adapter to the recipient contract is THE PRODUCT ONE, none of our own is written here.
        return LearnedDomainOrchestratorRecipient.Create(orchestrator);
    }

    // The default project identifier: the name of the directory that CONTAINS the configured Wiki root.
    private static string ResolveProjectIdFromWikiRoot(string wikiDomainRoot)
    {
        // The Wiki root lies inside the hidden domain directory, and that one inside the project directory.
        var hiddenDomainDirectory = Directory.GetParent(wikiDomainRoot);

        // The project directory is the parent of the hidden domain directory, if there is one.
        var projectDirectory = hiddenDomainDirectory?.Parent;

        // The name of the project directory is what serves as the identifier; at an unexpected depth the root itself is taken.
        return projectDirectory?.Name
               ?? hiddenDomainDirectory?.Name
               ?? Path.GetFileName(wikiDomainRoot);
    }

    // A short builder of a composition assembly refusal: human text plus the named reason code.
    private static OperationResult<LearnedDomainServingCompositionRoot> Failed(string message, string code)
        // The refusal travels in the same result envelope as success: this path throws no exceptions.
        => OperationResult<LearnedDomainServingCompositionRoot>.Fail(message, code);

    // The agent session storage that this endpoint does not have. It does not pretend to have saved anything.
    private sealed class SessionStateAbsentStorage : ISessionStorage
    {
        // Saving honestly refuses with a named code: there is no success without a write here.
        public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
            // The refusal is returned as a ready result: there is nothing to wait for, no write takes place.
            => Task.FromResult(OperationResult<bool>.Fail(
                "Этот вход агентских сессий не сохраняет.",
                SessionPersistenceUnavailableErrorCode));

        // Reading a session refuses with the same named code: there is nothing to read, because nothing is written.
        public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
            // The refusal is returned as a ready result, without accessing the disk.
            => Task.FromResult(OperationResult<AgentState>.Fail(
                "Этот вход агентских сессий не сохраняет.",
                SessionPersistenceUnavailableErrorCode));

        // The list of sessions tells the TRUTH: there are no saved sessions, and an empty list means exactly that.
        public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
            // Success with an empty list is not a promise here but an observable fact of this endpoint.
            => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));
    }
}

// The request of the learned endpoint: exactly two strings. The caller does NOT pass the scenario, the topic, the binding,
// the checkpoint or a ready admission decision: otherwise it would choose the topic in place of the memory.
public sealed record LearnedDomainServingRequest(
    // The user's wording: only by it does the loaded memory choose the topic.
    string UserPrompt,
    // The task content: it is exactly what is delivered to the chosen real recipient.
    string TaskInput);
