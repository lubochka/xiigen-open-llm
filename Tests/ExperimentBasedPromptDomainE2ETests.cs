// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Globalization;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;
using ProjectWikiDomain;
using TranslationDomain;
using Xunit.Abstractions;

// The identity type of the translation domain is named the same as its namespace,
// so it needs a short unambiguous name: without it the declaration of the trainable translation machine
// would be read as a namespace and would not compile.
using TranslationLearningDomain = global::TranslationDomain.TranslationDomain;

/// <summary>
/// FIX-E2E, the first small connection of the learned topic choice to a real separate
/// recipient.
///
/// What is checked here, in human terms. A separate topic choice memory is taught one lesson:
/// for the wording "select an approval ledger execution plan" it chooses the route
/// <c>TOPIC-ORCHESTRATION</c>. A separate recipient, a second, independent plan machine,
/// is taught exactly one retention lesson <c>10-a1</c> and can answer the task content
/// "validate payment approval ledger" with the body "Validate approval, then persist the ledger.".
/// The check looks at whether the task content reaches the recipient through the assistant's new entry and
/// whether the consumer refuses to call the recipient when the decision handoff is damaged.
///
/// What is NOT here and must not be. A prepared answer instead of the recipient, a literal of the body in
/// the product, a library instead of the machine, and the selector itself in the role of the recipient. The thin layer
/// below only COUNTS the calls and passes them on to the real machine; it does not return an answer of its
/// own. There is no evaluation of the quality of the topic choice on new wordings here either: this is a check
/// of delivery, not a new evaluation of generalisation.
/// </summary>
public sealed class ExperimentBasedPromptDomainE2ETests
{
    private readonly ITestOutputHelper _output;

    public ExperimentBasedPromptDomainE2ETests(ITestOutputHelper output) => _output = output;

    // ── verbatim data of the transfer card ───────────────────────────────────────────

    // The topic choice lesson: the user's wording and the learned route reference.
    private const string SelectorPairId = "E2E-T3";
    private const string SelectorPrompt = "select an approval ledger execution plan";
    private const string SelectorChosenTitle = "Endpoint dispatch";

    // The recipient's lesson: the verbatim plan retention lesson from the neighbouring check.
    private const string RecipientPairId = "10-a1";
    private const string RecipientFlowRef = "LAB-A";
    private const string RecipientTaskInput = "validate payment approval ledger";
    private const string RecipientChosenTitle = "Approval ledger plan";
    private const string RecipientExpectedBody = "Validate approval, then persist the ledger.";
    private const string RecipientRejectedBody = "Persist the ledger before validating approval.";

    // A route reference that the catalog does not bind to any handler. It is needed by the
    // negative case: the damaged decision handoff names precisely it.
    private const string UnknownFlowRef = "TOPIC-UNKNOWN-BINDING";

    // The harness mark: this is a laboratory labelled simulation, not an external generation.
    private const string FixtureSimulationMark = "simulation";

    // ── lessons assembled by the full contract of a pair ───────────────────────────────────

    // The topic choice lesson. The body of the positive target is the verbatim passport of the topic and the binding from
    // the card; the rejected side names the foreign topic of translation.
    private static OrchestrationTrainingPair SelectorLesson()
        => new(
            PairId: SelectorPairId,
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: SelectorPrompt,
            Chosen: new OrchestrationPlanChosen(
                FlowRef: LearnedDomainTargetCatalog.OrchestrationFlowRef,
                Title: SelectorChosenTitle,
                SourcePath: $"fixture://FIX-E2E/{SelectorPairId}",
                PlanText: $"domain={LearnedDomainTargetCatalog.OrchestrationDomainTag};binding={LearnedDomainTargetCatalog.OrchestrationBindingId}"),
            RejectedText: "domain=translation;binding=fbe-translation-v1",
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: LearnedDomainTargetCatalog.OrchestrationFlowRef,
            SourceBundleId: "FIX-E2E-topics-v1",
            IsHeldOut: false);

    // The recipient's lesson: the same full contract of a pair as in the plan retention check.
    private static OrchestrationTrainingPair RecipientLesson()
        => new(
            PairId: RecipientPairId,
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: RecipientTaskInput,
            Chosen: new OrchestrationPlanChosen(
                FlowRef: RecipientFlowRef,
                Title: RecipientChosenTitle,
                SourcePath: $"simulation:RETENTION/{RecipientPairId}",
                PlanText: RecipientExpectedBody),
            RejectedText: RecipientRejectedBody,
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: RecipientFlowRef,
            SourceBundleId: $"simulation:RETENTION/{RecipientPairId}",
            IsHeldOut: false);

    // ── verbatim data of part two: the real translation recipient ────────────

    // The topic choice lesson of the second connection: the user's wording and the learned reference
    // of the translation route. This is a SEPARATE selector memory with exactly one lesson of its own, not
    // an addition to the accepted memory of the first connection.
    private const string TranslationSelectorPairId = "E2E-T1";
    private const string TranslationSelectorPrompt = "translate a Russian greeting into English";

    // A test wording that is NOT in the selector's training. The memory chooses the topic by it.
    private const string TranslationExamPrompt = "translate a Russian greeting into English please";

    // The rejected side of the translation lesson is the passport of the foreign Wiki topic, as the card requires.
    private const string TranslationRejectedWikiPassport = "domain=project-wiki;binding=fbe-wiki-wt-v1";

    // The identifier of the training batch of the translation recipient.
    private const string TranslationFixtureBatchId = "FIX-E2E-TR-v1";

    // Two existing training rows of the direction "Russian -> English" from the original set.
    private const string TranslationRowOneId = "product-b001-001";
    private const string TranslationRowTwoId = "product-b001-002";

    // Additional task metadata for the translation path: source language, target language, topic.
    private const string TranslationSourceLanguage = "ru";
    private const string TranslationTargetLanguage = "en";
    private const string TranslationTopicDomain = "general";

    // The mark of the wrapper's fallback answer. If it is in the answer, nothing was really learned, and
    // the comparison of two reads would become a comparison of two stubs.
    private const string TranslationBootstrapFallbackMark = ":BOOTSTRAP]";

    // The topic choice lesson of translation: the same full contract of a pair as in the first connection.
    private static OrchestrationTrainingPair TranslationSelectorLesson()
        => new(
            PairId: TranslationSelectorPairId,
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: TranslationSelectorPrompt,
            Chosen: new OrchestrationPlanChosen(
                FlowRef: LearnedDomainTargetCatalog.TranslationFlowRef,
                Title: SelectorChosenTitle,
                SourcePath: $"fixture://FIX-E2E/{TranslationSelectorPairId}",
                PlanText: $"domain={LearnedDomainTargetCatalog.TranslationDomainTag};binding={LearnedDomainTargetCatalog.TranslationBindingId}"),
            RejectedText: TranslationRejectedWikiPassport,
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: LearnedDomainTargetCatalog.TranslationFlowRef,
            SourceBundleId: "FIX-E2E-topics-v1",
            IsHeldOut: false);

    // ── verbatim data of part three: the real Wiki recipient ─────────────────────

    // The topic choice lesson of the third connection: the training wording and the learned reference
    // of the Wiki route. This is a SEPARATE selector memory with exactly one lesson of its own, not an addition
    // to the accepted memories of the first two connections.
    private const string WikiSelectorPairId = "E2E-T2";
    private const string WikiSelectorPrompt = "train system boundary mapper using project evidence";

    // A test wording that is NOT in the selector's training. The memory chooses the topic by it.
    private const string WikiExamPrompt = "train system boundary mapper using project evidence now";

    // The rejected side of the Wiki lesson is the passport of the foreign orchestration topic. Section 3 of the
    // transfer card sets this verbatim: the rejected side of the second lesson is the orchestration passport.
    private const string WikiRejectedOrchestrationPassport = "domain=orchestration;binding=fbe-orchestration-ret-v1";

    // The task content of the Wiki path. A verbatim string from the table of test wordings
    // in section 3 of the transfer card; it was not invented here.
    private const string WikiTaskInput = "Train system boundary mapper on API project evidence.";

    // The project identifier in the REAL evidence index of the repository: precisely this value stands in
    // the project field of its entries, so the check of the project boundary of the answer agrees.
    private const string WikiProjectId = "llm_mvp_core-DpoImplementation";

    // The warning of the real Wiki routing unit when there is no trained snapshot. It
    // shows that the historical negative admission to training is preserved, not substituted.
    private const string WikiRoutingSnapshotMissingWarning = "request_routing_snapshot_missing";

    // The topic choice lesson of Wiki: the same full contract of a pair as in the first two connections.
    private static OrchestrationTrainingPair WikiSelectorLesson()
        => new(
            PairId: WikiSelectorPairId,
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: WikiSelectorPrompt,
            Chosen: new OrchestrationPlanChosen(
                FlowRef: LearnedDomainTargetCatalog.WikiFlowRef,
                Title: SelectorChosenTitle,
                SourcePath: $"fixture://FIX-E2E/{WikiSelectorPairId}",
                PlanText: $"domain={LearnedDomainTargetCatalog.WikiDomainTag};binding={LearnedDomainTargetCatalog.WikiBindingId}"),
            RejectedText: WikiRejectedOrchestrationPassport,
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: LearnedDomainTargetCatalog.WikiFlowRef,
            SourceBundleId: "FIX-E2E-topics-v1",
            IsHeldOut: false);

    // ── verbatim data of part four: ownership of the server metadata of the trace ────────

    // Forged values that the caller tries to slip in instead of the server ones. They are deliberately
    // unlike the catalog ones, so that a red result shows at once whose value reached the recipient.
    private const string ForgedBindingIdValue = "подделка-вызывающего-привязка";
    private const string ForgedPairIdValue = "подделка-вызывающего-пара";

    // Harmless additional task metadata: source language, target language and topic. The caller
    // has the right to pass such metadata, and the ninth comparison must let it through.
    private const string HarmlessSourceLanguageKey = "source_language";
    private const string HarmlessSourceLanguageValue = "ru";
    private const string HarmlessTargetLanguageKey = "target_language";
    private const string HarmlessTargetLanguageValue = "en";
    private const string HarmlessTopicDomainKey = "topic_domain";
    private const string HarmlessTopicDomainValue = "general";

    // A key SIMILAR to the server one but not equal to it. It is needed to prove that the comparison is narrow:
    // the refusal must fire on a verbatim match, not on a similar name.
    private const string HarmlessNearMissKey = "learned_domain_binding_id_note";
    private const string HarmlessNearMissValue = "пометка вызывающего рядом с серверным ключом";

    // The mark "nothing delivered". A string instead of an empty value is needed so that a red result
    // shows the binding value ACTUALLY delivered to the recipient, not only "not empty".
    private const string NothingDeliveredMark = "ничего не доставлено";

    // ── the deciding check: familiar task content reaches the real recipient ──

    /// <summary>
    /// The positive case. The assistant's new entry is called WITHOUT a given scenario and without
    /// a given topic: only the learned memory chooses the topic. The recipient's answer is read twice:
    /// directly from the recipient before the connection and the same answer through the assistant after the connection.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_DeliversKnownTaskToNativeRecipient()
    {
        // The directory of evidence and harness is found from the repository root, not from the build directory.
        var repositoryRoot = FindRepositoryRoot();
        var fixtureDirectory = FixtureDirectory(repositoryRoot);

        // The topic choice memory: exactly one lesson through real product training.
        var selector = await PrepareSelectorAsync(fixtureDirectory);

        // The recipient: a second, independent plan machine, exactly one retention lesson.
        var recipient = await PrepareRecipientAsync(fixtureDirectory);

        // The harness and its origin are saved for reuse.
        await WriteProvenanceAsync(fixtureDirectory, selector, recipient);

        // Both memories must hold exactly their own single lesson: otherwise the harness went astray.
        Assert.Equal(new[] { SelectorPairId }, selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { RecipientPairId }, recipient.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());

        // The FIRST read: the recipient's answer directly, before any connection.
        var direct = await recipient.GeneratePlanAsync(RecipientTaskInput);
        var directBody = ExtractPlanBody(direct.IsSuccess ? direct.Value!.PlanText : string.Empty);

        // The evidence of the first read is written BEFORE the deciding assertion: the observed value stays
        // on disk even if the run turns red.
        AppendObservation(
            repositoryRoot,
            "чтение 1 — ответ получателя НАПРЯМУЮ, до подключения",
            new[]
            {
                $"успех: {direct.IsSuccess}",
                $"код отказа: {(direct.IsSuccess ? "нет" : direct.ErrorCode)}",
                $"режим маршрута: {(direct.IsSuccess ? direct.Value!.RouteMode.ToString() : "нет")}",
                $"ссылка маршрута заземления: {(direct.IsSuccess ? direct.Value!.FlowGrounding?.FlowRef ?? "нет" : "нет")}",
                $"тело ответа (дословно): «{directBody ?? "нет"}»",
                $"полный текст плана:\n{(direct.IsSuccess ? direct.Value!.PlanText : "нет")}"
            });

        // The composition of the connection: the accepted selector, the server catalog and one admitted recipient.
        var catalog = LearnedDomainTargetCatalog.CreateFirstConnection();
        var counting = new CallCountingRecipient(recipient);
        var registrations = new[]
        {
            new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.OrchestrationBindingId,
                LearnedDomainTargetCatalog.OrchestrationDomainTag,
                LearnedDomainPayloadContract.PlainTaskText,
                AdaptRecipient(counting))
        };
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            registrations);
        Assert.True(assistant.IsSuccess, $"состав подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The call of the new entry: the scenario and the topic are NOT given by the caller.
        var request = new LearnedPromptDomainRequest(
            SelectorPrompt,
            RecipientTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal));
        var run = await assistant.Value!.RunAsync(request);

        // The SECOND read: the recipient's answer through the assistant.
        var throughAssistantBody = ExtractPlanBody(run.IsSuccess ? run.Value!.FinalHumanResult : string.Empty);
        var deliveredTaskInput = run.IsSuccess && run.Value!.Metrics.TryGetValue(
            LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey,
            out var delivered)
            ? delivered
            : null;

        // The evidence of the second read is also written BEFORE the deciding assertion.
        AppendObservation(
            repositoryRoot,
            "чтение 2 — тот же ответ получателя ЧЕРЕЗ помощника, после подключения",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"сценарий ответа: {(run.IsSuccess ? run.Value!.ScenarioId : "нет")}",
                $"поток ответа: {(run.IsSuccess ? run.Value!.SelectedFlowId : "нет")}",
                $"вердикт: {(run.IsSuccess ? run.Value!.OverallVerdict : "нет")}",
                $"доставленное содержимое задачи: «{deliveredTaskInput ?? "нет"}»",
                $"вызовов выдачи оркестратора получателя: {counting.GetOrchestratorCallCount}",
                $"вызовов самого получателя: {counting.RunCallCount}",
                $"тело ответа (дословно): «{throughAssistantBody ?? "нет"}»",
                $"полный ответ помощника:\n{(run.IsSuccess ? run.Value!.FinalHumanResult : "нет")}"
            });

        // The DECIDING assertion of the first read is a comparison BY VALUE. It stands first, so that
        // on any breakage the red result shows the expected body and the actual value, not only
        // the general refusal code: it is precisely the verbatim body of the recipient's answer that is the proof.
        Assert.Equal(Normalize(RecipientExpectedBody), directBody);

        // Supporting assertions of the first read: the route is chosen by the learned memory.
        Assert.True(direct.IsSuccess, $"получатель не ответил напрямую: {direct.ErrorCode} {direct.ErrorMessage}");
        Assert.Equal(GenerationRouteMode.LearnedFlowGrounding, direct.Value!.RouteMode);
        Assert.Equal(RecipientFlowRef, direct.Value!.FlowGrounding?.FlowRef);

        // The DECIDING assertion of the second read is the same comparison BY VALUE: the same answer
        // of the recipient must come through the assistant's new entry.
        Assert.Equal(Normalize(RecipientExpectedBody), throughAssistantBody);

        // Delivery is checked by the input that was passed, not by a general "success".
        Assert.Equal(RecipientTaskInput, deliveredTaskInput);

        // Supporting assertions of the second read: the container scenario and the recipient's verdict.
        Assert.True(run.IsSuccess, $"подключение не доставило задачу получателю: {run.ErrorCode} {run.ErrorMessage}");
        Assert.Equal(LearnedPromptDomainDispatchFlow.ScenarioId, run.Value!.ScenarioId);
        Assert.Equal(LearnedPromptDomainDispatchFlow.FlowId, run.Value!.SelectedFlowId);
        Assert.Equal(LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict, run.Value!.OverallVerdict);

        // The answer came from the real recipient: it was called exactly once.
        Assert.Equal(1, counting.GetOrchestratorCallCount);
        Assert.Equal(1, counting.RunCallCount);

        // The recipient really received the task content: its own answer repeats
        // the passed wording in its request line.
        Assert.Contains($"prompt={RecipientTaskInput}", run.Value!.FinalHumanResult, StringComparison.Ordinal);

        // The topic was chosen by the memory: the binding and the topic in the trace are exactly those that the catalog gave.
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationFlowRef,
            run.Value!.Metrics[LearnedPromptDomainDispatchFlow.FlowRefMetricKey]);
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationBindingId,
            run.Value!.Metrics[LearnedPromptDomainDispatchFlow.BindingIdMetricKey]);
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationDomainTag,
            run.Value!.Metrics[LearnedPromptDomainDispatchFlow.DomainTagMetricKey]);
        Assert.Equal(SelectorPairId, run.Value!.Metrics[LearnedPromptDomainDispatchFlow.PairIdMetricKey]);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ подключения:");
        _output.WriteLine($"  урок выбора темы: {SelectorPairId} «{SelectorPrompt}» -> {LearnedDomainTargetCatalog.OrchestrationFlowRef}");
        _output.WriteLine($"  урок получателя: {RecipientPairId} «{RecipientTaskInput}» -> {RecipientFlowRef}");
        _output.WriteLine($"  чтение 1 напрямую: «{directBody}»");
        _output.WriteLine($"  чтение 2 через помощника: «{throughAssistantBody}»");
        _output.WriteLine($"  вызовов получателя: выдача оркестратора {counting.GetOrchestratorCallCount}, запуск {counting.RunCallCount}");
    }

    /// <summary>
    /// The negative case. The damaged decision handoff names a route reference that
    /// the catalog does not bind to any handler: the three route references in it do not match.
    /// The consumer must refuse with the named code and must NOT call the recipient even once.
    /// Training and giving out a plan are not needed here: it is the admission seam itself that is checked.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_UnknownBindingDoesNotCallRecipient()
    {
        // The same directories of evidence and harness.
        var repositoryRoot = FindRepositoryRoot();
        var fixtureDirectory = FixtureDirectory(repositoryRoot);

        // The same two memories: the selector is needed for identifying the original state, the recipient for
        // proving that it was NOT called.
        var selector = await PrepareSelectorAsync(fixtureDirectory);
        var recipient = await PrepareRecipientAsync(fixtureDirectory);

        // The server catalog and a composition with one admitted recipient.
        var catalog = LearnedDomainTargetCatalog.CreateFirstConnection();
        var counting = new CallCountingRecipient(recipient);
        var dispatch = LearnedPromptDomainDispatchFlow.Create(
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(counting))
            });
        Assert.True(dispatch.IsSuccess, $"потребитель не собрался: {dispatch.ErrorCode} {dispatch.ErrorMessage}");

        // The named route reference is really unknown to the catalog: this is checked separately,
        // so that "an unknown binding" is a fact, not a word in the name of the check.
        var unknown = catalog.Resolve(UnknownFlowRef);
        Assert.False(unknown.IsSuccess, "ссылка маршрута отрицательного случая не должна быть связана каталогом");
        Assert.Equal(LearnedDomainTargetCatalog.FlowRefNotBoundErrorCode, unknown.ErrorCode);

        // The damaged decision handoff: the reference of the positive target names a route unknown to the
        // catalog, so the three route references do not match each other.
        var corrupted = new LearnedDomainHandoff(
            "learned-domain-negative-case",
            selector.LearnedDomainSourceCheckpointId,
            SelectorPairId,
            LearnedDomainTargetCatalog.OrchestrationFlowRef,
            LearnedDomainHandoff.UnresolvedServerOwnedTarget,
            LearnedDomainHandoff.UnresolvedServerOwnedTarget,
            new LearnedDomainDecisionStatus(
                LearnedDomainDecisionKind.LearnedRouteSelected,
                LearnedDomainTargetCatalog.OrchestrationFlowRef,
                LearnedDomainTargetCatalog.OrchestrationFlowRef,
                UnknownFlowRef));

        // The payload by itself is valid: the refusal must come from the admission, not from the payload.
        var payload = new LearnedPromptDomainRequest(
            SelectorPrompt,
            RecipientTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal));

        // A single pass of the admission over the damaged decision handoff.
        var dispatched = await dispatch.Value!.DispatchHandoffAsync(corrupted, payload, "run-negative-case");

        // The evidence of the negative case is written BEFORE the deciding assertion.
        AppendObservation(
            repositoryRoot,
            "отрицательный случай — неизвестная каталогу привязка у потребителя",
            new[]
            {
                $"успех: {dispatched.IsSuccess}",
                $"код отказа: {(dispatched.IsSuccess ? "нет" : dispatched.ErrorCode)}",
                $"сообщение отказа: {(dispatched.IsSuccess ? "нет" : dispatched.ErrorMessage)}",
                $"вызовов выдачи оркестратора получателя: {counting.GetOrchestratorCallCount}",
                $"вызовов самого получателя: {counting.RunCallCount}",
                $"ответ получателя: «{(dispatched.IsSuccess ? dispatched.Value!.FinalHumanResult : "нет")}»"
            });

        // The deciding assertions: a typed refusal with the named code and ZERO calls of the recipient.
        Assert.False(dispatched.IsSuccess, "повреждённая передача решения не должна доходить до получателя");
        Assert.Equal(LearnedPromptDomainDispatchFlow.RouteReferenceDisagreementErrorCode, dispatched.ErrorCode);
        Assert.Equal(0, counting.GetOrchestratorCallCount);
        Assert.Equal(0, counting.RunCallCount);

        // A human panel of the run.
        _output.WriteLine("ПАНЕЛЬ отрицательного случая:");
        _output.WriteLine($"  неизвестная каталогу ссылка маршрута: {UnknownFlowRef}");
        _output.WriteLine($"  код отказа потребителя: {dispatched.ErrorCode}");
        _output.WriteLine($"  вызовов получателя: выдача оркестратора {counting.GetOrchestratorCallCount}, запуск {counting.RunCallCount}");
    }

    // ── part two: the same learned choice reaches the real translator ───────

    /// <summary>
    /// The positive case of the second connection. An ordinary request without a given scenario and without
    /// a given topic goes through the assistant's public new entry and reaches the REAL translation
    /// machine. The deciding assertion is the verbatim equality of the answer read by two paths:
    /// first directly from the recipient before the connection, then through the assistant's entry after it.
    /// The expected body is not invented here: it is taken from the first, direct read of the recipient.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_DeliversKnownTaskToRealTranslationRecipient()
    {
        // The directories of evidence and harness are counted from the repository root, not from the build directory.
        var repositoryRoot = FindRepositoryRoot();
        var translationFixtureDirectory = TranslationFixtureDirectory(repositoryRoot);

        // The topic choice memory of the second connection: exactly one translation lesson.
        var selector = await PrepareTranslationSelectorAsync(translationFixtureDirectory);

        // The real translation recipient: the restored translation machine.
        var translationRecipient = await PrepareTranslationRecipientAsync(repositoryRoot, translationFixtureDirectory);

        // The recipient of the first connection also stands in the composition: it must remain uncalled.
        var orchestrationRecipient = await LoadFirstConnectionRecipientAsync(repositoryRoot);

        // The origin of the harness of the second connection is saved as a separate file.
        await WriteTranslationProvenanceAsync(translationFixtureDirectory, repositoryRoot, selector, translationRecipient);

        // The selector's memory must hold exactly its own single lesson: otherwise the harness went astray.
        Assert.Equal(new[] { TranslationSelectorPairId }, selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());

        // The task content is the original Russian side of the translator's first training row.
        var taskInput = TranslationLessonRows(repositoryRoot)[0].ASide;

        // The FIRST read: the translation recipient's answer directly, before any connection.
        var directAnswer = await ReadTranslationAnswerAsync(translationRecipient, taskInput);

        // The evidence of the first read is written BEFORE the deciding assertion: the observed value stays
        // on disk even if the run turns red.
        AppendTranslationObservation(
            repositoryRoot,
            "чтение 1 — ответ ПЕРЕВОДЧЕСКОГО получателя НАПРЯМУЮ, до подключения",
            new[]
            {
                $"содержимое задачи (дословно): «{taskInput}»",
                $"ответ получателя (дословно): «{directAnswer ?? "нет"}»",
                $"признак запасного ответа обёртки: {(directAnswer is not null && directAnswer.Contains(TranslationBootstrapFallbackMark, StringComparison.Ordinal) ? "есть" : "нет")}",
                $"номер версии состояния переводчика: {translationRecipient.CurrentStateVersion}"
            });

        // The composition of the connection: the accepted selector, a server catalog of two rows and TWO admitted
        // recipients. Both are real machines, wrapped only in call counters.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection();
        var countingTranslation = new CallCountingTranslationRecipient(translationRecipient);
        var countingOrchestration = new CallCountingRecipient(orchestrationRecipient);
        var registrations = new[]
        {
            new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.OrchestrationBindingId,
                LearnedDomainTargetCatalog.OrchestrationDomainTag,
                LearnedDomainPayloadContract.PlainTaskText,
                AdaptRecipient(countingOrchestration)),
            new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.TranslationBindingId,
                LearnedDomainTargetCatalog.TranslationDomainTag,
                LearnedDomainPayloadContract.PlainTaskText,
                AdaptRecipient(countingTranslation))
        };
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            registrations);
        Assert.True(assistant.IsSuccess, $"состав второго подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The call of the new entry: the scenario and the topic are NOT given by the caller; the translation direction
        // travels in the additional task metadata, as on the real translation path.
        var request = new LearnedPromptDomainRequest(
            TranslationExamPrompt,
            taskInput,
            TranslationTaskMetadata());
        var run = await assistant.Value!.RunAsync(request);

        // The SECOND read: the same answer of the recipient, but through the assistant.
        var throughAssistantAnswer = run.IsSuccess ? run.Value!.FinalHumanResult : null;
        var deliveredTaskInput = run.IsSuccess && run.Value!.Metrics.TryGetValue(
            LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey,
            out var delivered)
            ? delivered
            : null;

        // The evidence of the second read is also written BEFORE the deciding assertion.
        AppendTranslationObservation(
            repositoryRoot,
            "чтение 2 — тот же ответ ПЕРЕВОДЧЕСКОГО получателя ЧЕРЕЗ помощника, после подключения",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"проверочная формулировка (в обучении её нет): «{TranslationExamPrompt}»",
                $"доставленное содержимое задачи: «{deliveredTaskInput ?? "нет"}»",
                $"выбранная память ссылка маршрута: {ReadMetric(run, LearnedPromptDomainDispatchFlow.FlowRefMetricKey) ?? "нет"}",
                $"привязка из каталога: {ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}",
                $"тема из каталога: {ReadMetric(run, LearnedPromptDomainDispatchFlow.DomainTagMetricKey) ?? "нет"}",
                $"поток внутри получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey) ?? "нет"}",
                $"вердикт получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientVerdictMetricKey) ?? "нет"}",
                $"вызовов переводческого получателя: выдача оркестратора {countingTranslation.GetOrchestratorCallCount}, запуск {countingTranslation.RunCallCount}",
                $"вызовов оркестрационного получателя: выдача оркестратора {countingOrchestration.GetOrchestratorCallCount}, запуск {countingOrchestration.RunCallCount}",
                $"ответ через помощника (дословно): «{throughAssistantAnswer ?? "нет"}»"
            });

        // The condition that makes the comparison meaningful: the answer was really acquired. Without these two lines
        // an empty answer would match an empty one, and the equality would prove nothing.
        Assert.False(
            string.IsNullOrWhiteSpace(directAnswer),
            "настоящий переводческий получатель не дал ответа напрямую: усвоение не приобретено, подставлять ответ нельзя");
        Assert.DoesNotContain(TranslationBootstrapFallbackMark, directAnswer!, StringComparison.Ordinal);

        // The DECIDING assertion is the verbatim equality of the two reads BY VALUE. It stands first,
        // so that a red result shows the expected body and the actual value, not a general refusal code.
        Assert.Equal(directAnswer, throughAssistantAnswer);

        // Delivery is checked by the task content passed verbatim, not by "success".
        Assert.Equal(taskInput, deliveredTaskInput);

        // Supporting assertions: the topic was chosen by the memory, the binding was given by the catalog.
        Assert.True(run.IsSuccess, $"второе подключение не доставило задачу переводчику: {run.ErrorCode} {run.ErrorMessage}");
        Assert.Equal(LearnedDomainTargetCatalog.TranslationFlowRef, ReadMetric(run, LearnedPromptDomainDispatchFlow.FlowRefMetricKey));
        Assert.Equal(LearnedDomainTargetCatalog.TranslationBindingId, ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));
        Assert.Equal(LearnedDomainTargetCatalog.TranslationDomainTag, ReadMetric(run, LearnedPromptDomainDispatchFlow.DomainTagMetricKey));
        Assert.Equal(TranslationSelectorPairId, ReadMetric(run, LearnedPromptDomainDispatchFlow.PairIdMetricKey));

        // The answer came from the real translator: it was called exactly once.
        Assert.Equal(1, countingTranslation.GetOrchestratorCallCount);
        Assert.Equal(1, countingTranslation.RunCallCount);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ второго подключения — переводческий получатель:");
        _output.WriteLine($"  урок выбора темы: {TranslationSelectorPairId} «{TranslationSelectorPrompt}» -> {LearnedDomainTargetCatalog.TranslationFlowRef}");
        _output.WriteLine($"  проверочная формулировка: «{TranslationExamPrompt}»");
        _output.WriteLine($"  содержимое задачи: «{taskInput}»");
        _output.WriteLine($"  чтение 1 напрямую: «{directAnswer}»");
        _output.WriteLine($"  чтение 2 через помощника: «{throughAssistantAnswer}»");
        _output.WriteLine($"  вызовов переводчика: выдача оркестратора {countingTranslation.GetOrchestratorCallCount}, запуск {countingTranslation.RunCallCount}");
    }

    /// <summary>
    /// The negative case of the second connection. The learned TRANSLATION route reference must not
    /// call the orchestration recipient even once, although that one stands in the same composition. The deciding
    /// comparison here is also by value: the flow standing inside the answer must be that of the translation
    /// machine itself, not the flow of the plan machine; the counters confirm this by the number of calls.
    /// </summary>
    [Fact]
    public async Task LearnedTranslationDispatch_DoesNotCallOrchestrationRecipient()
    {
        // The same directories of evidence and harness.
        var repositoryRoot = FindRepositoryRoot();
        var translationFixtureDirectory = TranslationFixtureDirectory(repositoryRoot);

        // The same three participants: the topic choice memory and two real admitted recipients.
        var selector = await PrepareTranslationSelectorAsync(translationFixtureDirectory);
        var translationRecipient = await PrepareTranslationRecipientAsync(repositoryRoot, translationFixtureDirectory);
        var orchestrationRecipient = await LoadFirstConnectionRecipientAsync(repositoryRoot);

        // The task content is the same original Russian side of the first training row.
        var taskInput = TranslationLessonRows(repositoryRoot)[0].ASide;

        // A catalog of two rows and a composition with two admitted recipients.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection();
        var countingTranslation = new CallCountingTranslationRecipient(translationRecipient);
        var countingOrchestration = new CallCountingRecipient(orchestrationRecipient);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingOrchestration)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingTranslation))
            });
        Assert.True(assistant.IsSuccess, $"состав второго подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The two bindings are really different and both are known to the catalog: this is checked separately,
        // so that "a foreign recipient" is a fact of the composition, not a word in the name of the check.
        var orchestrationRow = catalog.Resolve(LearnedDomainTargetCatalog.OrchestrationFlowRef);
        var translationRow = catalog.Resolve(LearnedDomainTargetCatalog.TranslationFlowRef);
        Assert.True(orchestrationRow.IsSuccess, "каталог обязан связывать ссылку маршрута оркестрации");
        Assert.True(translationRow.IsSuccess, "каталог обязан связывать ссылку маршрута перевода");
        Assert.NotEqual(orchestrationRow.Value!.BindingId, translationRow.Value!.BindingId);

        // A single pass over the learned translation route reference.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            TranslationExamPrompt,
            taskInput,
            TranslationTaskMetadata()));

        // The evidence of the negative case is written BEFORE the deciding assertion.
        AppendTranslationObservation(
            repositoryRoot,
            "отрицательный случай второй части — чужой получатель оркестрации не вызван",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"привязка из каталога: {ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}",
                $"поток внутри получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey) ?? "нет"}",
                $"вызовов оркестрационного получателя: выдача оркестратора {countingOrchestration.GetOrchestratorCallCount}, запуск {countingOrchestration.RunCallCount}",
                $"вызовов переводческого получателя: выдача оркестратора {countingTranslation.GetOrchestratorCallCount}, запуск {countingTranslation.RunCallCount}"
            });

        // The DECIDING comparison BY VALUE: the answer was served by the flow of the translation machine itself.
        Assert.Equal(
            TranslationRoutingFlow.FlowId,
            ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey));

        // The second comparison by value: the binding is taken from the translation row of the catalog.
        Assert.Equal(
            LearnedDomainTargetCatalog.TranslationBindingId,
            ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));

        // Supporting assertions are the counters: the foreign recipient was not called even once,
        // and the right one was called exactly once.
        Assert.Equal(0, countingOrchestration.GetOrchestratorCallCount);
        Assert.Equal(0, countingOrchestration.RunCallCount);
        Assert.Equal(1, countingTranslation.GetOrchestratorCallCount);
        Assert.Equal(1, countingTranslation.RunCallCount);

        // A human panel of the run.
        _output.WriteLine("ПАНЕЛЬ отрицательного случая второй части:");
        _output.WriteLine($"  выученная ссылка маршрута: {LearnedDomainTargetCatalog.TranslationFlowRef}");
        _output.WriteLine($"  поток внутри получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey)}");
        _output.WriteLine($"  вызовов оркестрационного получателя: {countingOrchestration.RunCallCount}");
        _output.WriteLine($"  вызовов переводческого получателя: {countingTranslation.RunCallCount}");
    }

    // ── part three: the same learned choice reaches the real Wiki recipient ───

    /// <summary>
    /// The positive case of the third connection. An ordinary request without a given scenario and without
    /// a given topic goes through the assistant's public new entry and reaches the REAL
    /// Wiki orchestrator, assembled from its five real component parts on the real evidence
    /// index of the repository. The deciding assertion is the verbatim equality of the answer read by two
    /// paths: directly from the orchestrator before the connection and through the assistant's entry after it. The expected
    /// body is not invented here: it is taken from the first, direct read. The Wiki training path is
    /// not launched in the process, and its historical negative admission stays negative.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_DeliversKnownTaskToRealWikiRecipient()
    {
        // The directories of evidence and harness are counted from the repository root, not from the build directory.
        var repositoryRoot = FindRepositoryRoot();
        var wikiFixtureDirectory = WikiFixtureDirectory(repositoryRoot);

        // The topic choice memory of the third connection: exactly one Wiki lesson.
        var selector = await PrepareWikiSelectorAsync(wikiFixtureDirectory);

        // The REAL Wiki recipient: the product orchestrator of five real parts. There is no home-made
        // implementation of the orchestrator contract in its place: this is checked by the type below.
        var wikiOrchestrator = BuildRealWikiOrchestrator(repositoryRoot, out var evidenceRecordCount);

        // The type of the recipient instance is the product class, not a fake one: it is read right here.
        Assert.IsType<ProjectLocalWikiOrchestrator>(wikiOrchestrator);

        // The recipients of the first two connections also stand in the composition: they must remain
        // uncalled, because the memory chose the Wiki topic.
        var orchestrationRecipient = await LoadFirstConnectionRecipientAsync(repositoryRoot);
        var translationRecipient = await PrepareTranslationRecipientAsync(
            repositoryRoot,
            TranslationFixtureDirectory(repositoryRoot));

        // The origin of the harness of part three is saved as a separate file.
        await WriteWikiProvenanceAsync(wikiFixtureDirectory, selector, evidenceRecordCount);

        // The selector's memory must hold exactly its own single lesson: otherwise the harness went astray.
        Assert.Equal(new[] { WikiSelectorPairId }, selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());

        // The real Wiki admission to training is read BEFORE the connection: this is its historical snapshot.
        var admissionBefore = await ReadWikiTrainingAdmissionAsync(WikiExamPrompt);

        // The FIRST read: the answer of the real Wiki orchestrator directly, before any connection.
        var direct = await ReadWikiAnswerAsync(wikiOrchestrator, WikiTaskInput);

        // The evidence of the first read is written BEFORE the deciding assertion: the observed value stays
        // on disk even if the run turns red.
        AppendWikiObservation(
            repositoryRoot,
            "чтение 1 — ответ настоящего WIKI-получателя НАПРЯМУЮ, до подключения",
            new[]
            {
                $"тип экземпляра получателя: {wikiOrchestrator.GetType().FullName}",
                $"записей в настоящем указателе улик хранилища: {evidenceRecordCount}",
                $"содержимое задачи (дословно): «{WikiTaskInput}»",
                $"успех: {direct.IsSuccess}",
                $"код отказа: {(direct.IsSuccess ? "нет" : direct.ErrorCode)}",
                $"сообщение отказа: {(direct.IsSuccess ? "нет" : direct.ErrorMessage)}",
                $"вердикт самого дирижёра: {(direct.IsSuccess ? direct.Value!.OverallVerdict : "нет")}",
                $"поток внутри дирижёра: {(direct.IsSuccess ? direct.Value!.SelectedFlowId : "нет")}",
                $"ответ получателя (дословно): «{(direct.IsSuccess ? direct.Value!.FinalHumanResult : "нет")}»"
            });

        // The evidence of the historical admission to training is written in the same order, before the assertions.
        AppendWikiObservation(
            repositoryRoot,
            "настоящий допуск WIKI к обучению до подключения — отложенное решение",
            new[]
            {
                $"проверочная формулировка: «{WikiExamPrompt}»",
                $"решение прочитано: {admissionBefore is not null}",
                $"состояние решения: {(admissionBefore is null ? "нет" : admissionBefore.DecisionStatus.ToString())}",
                $"можно запускать целевой учебный прогон: {(admissionBefore is null ? "нет" : admissionBefore.CanStartTargetRunner.ToString())}",
                $"предупреждения: {(admissionBefore is null ? "нет" : string.Join(", ", admissionBefore.Warnings))}",
                $"причина решения: {(admissionBefore is null ? "нет" : admissionBefore.Reason)}"
            });

        // The composition of the connection: the accepted selector, a server catalog of THREE rows and three admitted
        // recipients. All three are real, wrapped only in call counters.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection();
        var countingWiki = new CallCountingDomainRecipient(AdaptOrchestratorRecipient(wikiOrchestrator));
        var countingOrchestration = new CallCountingRecipient(orchestrationRecipient);
        var countingTranslation = new CallCountingTranslationRecipient(translationRecipient);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingOrchestration)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingTranslation)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.WikiBindingId,
                    LearnedDomainTargetCatalog.WikiDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    countingWiki)
            });
        Assert.True(assistant.IsSuccess, $"состав третьего подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The call of the new entry: the scenario and the topic are NOT given by the caller. The Wiki path has no
        // additional task metadata, so both reads build an identical request by construction.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            WikiExamPrompt,
            WikiTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));

        // The SECOND read: the same answer of the recipient, but through the assistant.
        var throughAssistantAnswer = run.IsSuccess ? run.Value!.FinalHumanResult : null;
        var deliveredTaskInput = run.IsSuccess && run.Value!.Metrics.TryGetValue(
            LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey,
            out var delivered)
            ? delivered
            : null;

        // The real Wiki admission is read once more AFTER the pass: it must stay negative.
        var admissionAfter = await ReadWikiTrainingAdmissionAsync(WikiExamPrompt);

        // The evidence of the second read is also written BEFORE the deciding assertion.
        AppendWikiObservation(
            repositoryRoot,
            "чтение 2 — тот же ответ настоящего WIKI-получателя ЧЕРЕЗ помощника, после подключения",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"проверочная формулировка (в обучении её нет): «{WikiExamPrompt}»",
                $"доставленное содержимое задачи: «{deliveredTaskInput ?? "нет"}»",
                $"выбранная память ссылка маршрута: {ReadMetric(run, LearnedPromptDomainDispatchFlow.FlowRefMetricKey) ?? "нет"}",
                $"привязка из каталога: {ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}",
                $"тема из каталога: {ReadMetric(run, LearnedPromptDomainDispatchFlow.DomainTagMetricKey) ?? "нет"}",
                $"поток внутри получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey) ?? "нет"}",
                $"вердикт получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientVerdictMetricKey) ?? "нет"}",
                $"вызовов Wiki-получателя: выдача дирижёра {countingWiki.GetOrchestratorCallCount}, запуск {countingWiki.RunCallCount}",
                $"вызовов оркестрационного получателя: выдача оркестратора {countingOrchestration.GetOrchestratorCallCount}, запуск {countingOrchestration.RunCallCount}",
                $"вызовов переводческого получателя: выдача оркестратора {countingTranslation.GetOrchestratorCallCount}, запуск {countingTranslation.RunCallCount}",
                $"допуск к обучению после прохода: {(admissionAfter is null ? "нет" : admissionAfter.DecisionStatus.ToString())}; можно запускать целевой учебный прогон: {(admissionAfter is null ? "нет" : admissionAfter.CanStartTargetRunner.ToString())}",
                $"ответ через помощника (дословно): «{throughAssistantAnswer ?? "нет"}»"
            });

        // The conditions that make the comparison meaningful. Without them empty would match empty, and the equality
        // would prove nothing.
        Assert.True(direct.IsSuccess, $"настоящий Wiki-получатель не ответил напрямую: {direct.ErrorCode} {direct.ErrorMessage}");
        Assert.False(
            string.IsNullOrWhiteSpace(direct.Value!.FinalHumanResult),
            "настоящий Wiki-получатель дал пустой ответ напрямую: сравнивать два пустых значения нельзя");
        Assert.NotEqual(0, evidenceRecordCount);

        // The DECIDING assertion is the verbatim equality of the two reads BY VALUE. It stands first,
        // so that a red result shows the expected body and the actual value, not a general refusal code.
        Assert.Equal(direct.Value!.FinalHumanResult, throughAssistantAnswer);

        // Delivery is checked by the task content passed verbatim, not by "success".
        Assert.Equal(WikiTaskInput, deliveredTaskInput);

        // Supporting assertions: the topic was chosen by the memory, the binding was given by the catalog.
        Assert.True(run.IsSuccess, $"третье подключение не доставило задачу Wiki-получателю: {run.ErrorCode} {run.ErrorMessage}");
        Assert.Equal(LearnedDomainTargetCatalog.WikiFlowRef, ReadMetric(run, LearnedPromptDomainDispatchFlow.FlowRefMetricKey));
        Assert.Equal(LearnedDomainTargetCatalog.WikiBindingId, ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));
        Assert.Equal(LearnedDomainTargetCatalog.WikiDomainTag, ReadMetric(run, LearnedPromptDomainDispatchFlow.DomainTagMetricKey));
        Assert.Equal(WikiSelectorPairId, ReadMetric(run, LearnedPromptDomainDispatchFlow.PairIdMetricKey));

        // The answer came from the real Wiki recipient: it was called exactly once.
        Assert.Equal(1, countingWiki.GetOrchestratorCallCount);
        Assert.Equal(1, countingWiki.RunCallCount);

        // The Wiki training path was not launched, and its historical negative admission is preserved:
        // the real routing unit answers with a deferred decision both before the pass and after it.
        Assert.NotNull(admissionBefore);
        Assert.NotNull(admissionAfter);
        Assert.False(admissionBefore!.CanStartTargetRunner);
        Assert.False(admissionAfter!.CanStartTargetRunner);
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NoRoute, admissionBefore!.DecisionStatus);
        Assert.Equal(admissionBefore!.DecisionStatus, admissionAfter!.DecisionStatus);
        Assert.Contains(WikiRoutingSnapshotMissingWarning, admissionAfter!.Warnings);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ третьего подключения — настоящий Wiki-получатель:");
        _output.WriteLine($"  урок выбора темы: {WikiSelectorPairId} «{WikiSelectorPrompt}» -> {LearnedDomainTargetCatalog.WikiFlowRef}");
        _output.WriteLine($"  проверочная формулировка: «{WikiExamPrompt}»");
        _output.WriteLine($"  тип получателя: {wikiOrchestrator.GetType().FullName}; записей улик: {evidenceRecordCount}");
        _output.WriteLine($"  чтение 1 напрямую: «{direct.Value!.FinalHumanResult}»");
        _output.WriteLine($"  чтение 2 через помощника: «{throughAssistantAnswer}»");
        _output.WriteLine($"  допуск к обучению: {admissionBefore!.DecisionStatus} -> {admissionAfter!.DecisionStatus}, целевой учебный прогон запрещён");
    }

    /// <summary>
    /// The negative case of part three. The learned WIKI route reference must not call either
    /// the orchestration recipient or the translation one, although both stand in the same composition. The deciding
    /// comparison here is by value: the flow standing inside the answer must be that of the Wiki orchestrator itself;
    /// the counters confirm this by the number of calls.
    /// </summary>
    [Fact]
    public async Task LearnedWikiDispatch_DoesNotCallOrchestrationOrTranslationRecipient()
    {
        // The same directories of evidence and harness.
        var repositoryRoot = FindRepositoryRoot();
        var wikiFixtureDirectory = WikiFixtureDirectory(repositoryRoot);

        // The same four participants: the topic choice memory and three real admitted recipients.
        var selector = await PrepareWikiSelectorAsync(wikiFixtureDirectory);
        var wikiOrchestrator = BuildRealWikiOrchestrator(repositoryRoot, out _);
        var orchestrationRecipient = await LoadFirstConnectionRecipientAsync(repositoryRoot);
        var translationRecipient = await PrepareTranslationRecipientAsync(
            repositoryRoot,
            TranslationFixtureDirectory(repositoryRoot));

        // A catalog of three rows and a composition with three admitted recipients.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection();
        var countingWiki = new CallCountingDomainRecipient(AdaptOrchestratorRecipient(wikiOrchestrator));
        var countingOrchestration = new CallCountingRecipient(orchestrationRecipient);
        var countingTranslation = new CallCountingTranslationRecipient(translationRecipient);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingOrchestration)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingTranslation)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.WikiBindingId,
                    LearnedDomainTargetCatalog.WikiDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    countingWiki)
            });
        Assert.True(assistant.IsSuccess, $"состав третьего подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // All three bindings are really different and all three are known to the catalog: this is checked
        // separately, so that "a foreign recipient" is a fact of the composition, not a word in the name of the check.
        var orchestrationRow = catalog.Resolve(LearnedDomainTargetCatalog.OrchestrationFlowRef);
        var translationRow = catalog.Resolve(LearnedDomainTargetCatalog.TranslationFlowRef);
        var wikiRow = catalog.Resolve(LearnedDomainTargetCatalog.WikiFlowRef);
        Assert.True(orchestrationRow.IsSuccess, "каталог обязан связывать ссылку маршрута оркестрации");
        Assert.True(translationRow.IsSuccess, "каталог обязан связывать ссылку маршрута перевода");
        Assert.True(wikiRow.IsSuccess, "каталог обязан связывать ссылку маршрута Wiki");
        Assert.Equal(3, catalog.Count);
        Assert.Equal(
            3,
            new[] { orchestrationRow.Value!.BindingId, translationRow.Value!.BindingId, wikiRow.Value!.BindingId }
                .Distinct(StringComparer.Ordinal)
                .Count());

        // A single pass over the learned Wiki route reference.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            WikiExamPrompt,
            WikiTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));

        // The evidence of the negative case is written BEFORE the deciding assertion.
        AppendWikiObservation(
            repositoryRoot,
            "отрицательный случай третьей части — чужие получатели оркестрации и перевода не вызваны",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"привязка из каталога: {ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}",
                $"поток внутри получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey) ?? "нет"}",
                $"вызовов оркестрационного получателя: выдача оркестратора {countingOrchestration.GetOrchestratorCallCount}, запуск {countingOrchestration.RunCallCount}",
                $"вызовов переводческого получателя: выдача оркестратора {countingTranslation.GetOrchestratorCallCount}, запуск {countingTranslation.RunCallCount}",
                $"вызовов Wiki-получателя: выдача дирижёра {countingWiki.GetOrchestratorCallCount}, запуск {countingWiki.RunCallCount}"
            });

        // The DECIDING comparison BY VALUE: the answer was served by the flow of the Wiki orchestrator itself.
        Assert.Equal(
            ProjectLocalWikiOrchestrator.FlowId,
            ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey));

        // The second comparison by value: the binding is taken from the Wiki row of the catalog.
        Assert.Equal(
            LearnedDomainTargetCatalog.WikiBindingId,
            ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));

        // Supporting assertions are the counters: the foreign recipients were not called even once,
        // and the right one was called exactly once.
        Assert.Equal(0, countingOrchestration.GetOrchestratorCallCount);
        Assert.Equal(0, countingOrchestration.RunCallCount);
        Assert.Equal(0, countingTranslation.GetOrchestratorCallCount);
        Assert.Equal(0, countingTranslation.RunCallCount);
        Assert.Equal(1, countingWiki.GetOrchestratorCallCount);
        Assert.Equal(1, countingWiki.RunCallCount);

        // A human panel of the run.
        _output.WriteLine("ПАНЕЛЬ отрицательного случая третьей части:");
        _output.WriteLine($"  выученная ссылка маршрута: {LearnedDomainTargetCatalog.WikiFlowRef}");
        _output.WriteLine($"  поток внутри получателя: {ReadMetric(run, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey)}");
        _output.WriteLine($"  вызовов оркестрационного получателя: {countingOrchestration.RunCallCount}");
        _output.WriteLine($"  вызовов переводческого получателя: {countingTranslation.RunCallCount}");
        _output.WriteLine($"  вызовов Wiki-получателя: {countingWiki.RunCallCount}");
    }

    /// <summary>
    /// The debt of part two: a separate negative check of the comparison that the topics match. In a correctly
    /// assembled composition the recipient's topic and the catalog's topic match by construction, so this
    /// comparison is not covered by the two former checks. Here the recipient is registered with a FOREIGN
    /// topic under the RIGHT binding: the consumer must refuse with the named code and must not call the
    /// recipient even once.
    /// </summary>
    [Fact]
    public async Task LearnedWikiDispatch_ForeignDomainTagAtCorrectBindingIsRejected()
    {
        // The same directories of evidence and harness.
        var repositoryRoot = FindRepositoryRoot();
        var wikiFixtureDirectory = WikiFixtureDirectory(repositoryRoot);

        // The same topic choice memory and the same real Wiki recipient.
        var selector = await PrepareWikiSelectorAsync(wikiFixtureDirectory);
        var wikiOrchestrator = BuildRealWikiOrchestrator(repositoryRoot, out _);

        // A catalog of three rows; the Wiki binding in the composition is RIGHT, but the topic is foreign, the orchestration one.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection();
        var countingWiki = new CallCountingDomainRecipient(AdaptOrchestratorRecipient(wikiOrchestrator));
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.WikiBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    countingWiki)
            });
        Assert.True(assistant.IsSuccess, $"состав с чужой темой не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The topic divergence is a fact of the composition, not a word in the name of the check: for this
        // binding the catalog names the Wiki topic, while in the composition the orchestration topic stands under the same binding.
        var wikiRow = catalog.Resolve(LearnedDomainTargetCatalog.WikiFlowRef);
        Assert.True(wikiRow.IsSuccess, "каталог обязан связывать ссылку маршрута Wiki");
        Assert.Equal(LearnedDomainTargetCatalog.WikiBindingId, wikiRow.Value!.BindingId);
        Assert.NotEqual(LearnedDomainTargetCatalog.OrchestrationDomainTag, wikiRow.Value!.DomainTag);

        // A single pass over the learned Wiki route reference through the assistant's public entry.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            WikiExamPrompt,
            WikiTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));

        // The evidence of the negative case is written BEFORE the deciding assertion.
        AppendWikiObservation(
            repositoryRoot,
            "третья отрицательная проверка — чужая тема получателя при верной привязке",
            new[]
            {
                $"тема в каталоге для привязки {LearnedDomainTargetCatalog.WikiBindingId}: {wikiRow.Value!.DomainTag}",
                $"тема получателя в составе: {LearnedDomainTargetCatalog.OrchestrationDomainTag}",
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"вызовов Wiki-получателя: выдача дирижёра {countingWiki.GetOrchestratorCallCount}, запуск {countingWiki.RunCallCount}"
            });

        // The deciding assertions: a typed refusal with the named code and ZERO calls of the recipient.
        Assert.False(run.IsSuccess, "состав с чужой темой получателя не должен доходить до получателя");
        Assert.Equal(LearnedPromptDomainDispatchFlow.RecipientDomainTagMismatchErrorCode, run.ErrorCode);
        Assert.Equal(0, countingWiki.GetOrchestratorCallCount);
        Assert.Equal(0, countingWiki.RunCallCount);

        // A human panel of the run.
        _output.WriteLine("ПАНЕЛЬ третьей отрицательной проверки — сверка совпадения темы:");
        _output.WriteLine($"  тема каталога: {wikiRow.Value!.DomainTag}; тема состава: {LearnedDomainTargetCatalog.OrchestrationDomainTag}");
        _output.WriteLine($"  код отказа потребителя: {run.ErrorCode}");
        _output.WriteLine($"  вызовов получателя: выдача дирижёра {countingWiki.GetOrchestratorCallCount}, запуск {countingWiki.RunCallCount}");
    }

    // ── part four: ownership of the server metadata of the trace ────────────────────────

    /// <summary>
    /// The negative case of part four. In the additional task metadata the caller passes
    /// TWO server keys of the trace: the handler binding and the identifier of the learned pair.
    /// Choosing them is the right of the server: the binding is named by the catalog, the pair identifier is brought by the decision
    /// of the memory. The consumer must refuse with the named code BEFORE the single call of the recipient,
    /// so the recipient's counters stay at zero, and there is nothing to substitute in the delivered metadata.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_CallerSuppliedServerOwnedMetadataKeyIsRejected()
    {
        // The directories of evidence and harness are counted from the repository root, not from the build directory.
        var repositoryRoot = FindRepositoryRoot();
        var fixtureDirectory = FixtureDirectory(repositoryRoot);

        // The same two memories of the first connection: this check needs no training, the harness
        // is restored from the accepted checkpoints.
        var selector = await PrepareSelectorAsync(fixtureDirectory);
        var recipient = await PrepareRecipientAsync(fixtureDirectory);

        // The composition of the connection: the server catalog and one admitted recipient under a counter.
        var catalog = LearnedDomainTargetCatalog.CreateFirstConnection();
        var counting = new CallCountingRecipient(recipient);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(counting))
            });
        Assert.True(assistant.IsSuccess, $"состав подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The passed keys are really server ones, and the harmless one is not: this is read from the PRODUCT,
        // so that "a server key" is a fact of the contract, not a word in the name of the check.
        Assert.Contains(
            LearnedPromptDomainDispatchFlow.BindingIdMetricKey,
            LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys);
        Assert.Contains(
            LearnedPromptDomainDispatchFlow.PairIdMetricKey,
            LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys);
        Assert.DoesNotContain(
            HarmlessSourceLanguageKey,
            LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys);

        // The caller's additional task metadata: two server keys with forged
        // values and one harmless key next to them.
        var callerTaskMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [LearnedPromptDomainDispatchFlow.BindingIdMetricKey] = ForgedBindingIdValue,
            [LearnedPromptDomainDispatchFlow.PairIdMetricKey] = ForgedPairIdValue,
            [HarmlessSourceLanguageKey] = HarmlessSourceLanguageValue
        };

        // A single pass through the assistant's public entry: the scenario and the topic are not given.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            SelectorPrompt,
            RecipientTaskInput,
            callerTaskMetadata));

        // The binding actually delivered to the recipient is read from the counting layer, not from one's own
        // expectations. When the recipient was not called, the value stays the mark "nothing delivered".
        var deliveredBinding = DeliveredBindingOrNothing(counting);

        // The evidence of the negative case is written BEFORE the deciding comparison: the observed values
        // stay on disk even if the run turns red.
        AppendServerMetadataObservation(
            repositoryRoot,
            "отрицательный случай четвёртой части — вызывающий задал серверные ключи следа",
            new[]
            {
                $"переданная поддельная привязка: «{ForgedBindingIdValue}»",
                $"переданный поддельный опознаватель пары: «{ForgedPairIdValue}»",
                $"переданный безобидный ключ: {HarmlessSourceLanguageKey} = «{HarmlessSourceLanguageValue}»",
                $"серверные ключи по договору продукта: {string.Join(", ", LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys)}",
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"фактически доставленная получателю привязка: «{deliveredBinding}»",
                $"вызовов выдачи оркестратора получателя: {counting.GetOrchestratorCallCount}",
                $"вызовов самого получателя: {counting.RunCallCount}"
            });

        // The DECIDING comparison BY VALUE. The two facts are compared as one string so that
        // a red result shows BOTH actual values at once, the exact refusal code and the binding actually
        // delivered to the recipient, and not only the first of them. This is how two
        // different breakages are told apart: a removed refusal with the right write order delivers the catalog
        // binding to the recipient, while a removed refusal with the former order delivers the caller's forged binding.
        Assert.Equal(
            $"{LearnedPromptDomainDispatchFlow.ServerOwnedMetadataFromCallerErrorCode} | {NothingDeliveredMark}",
            $"{(run.IsSuccess ? "успех без отказа" : run.ErrorCode)} | {deliveredBinding}");

        // The same exact refusal code by a separate named comparison: the caller reads it too.
        Assert.False(run.IsSuccess, "серверный ключ от вызывающего не должен доходить до получателя");
        Assert.Equal(LearnedPromptDomainDispatchFlow.ServerOwnedMetadataFromCallerErrorCode, run.ErrorCode);

        // The refusal named precisely the server key that was passed, not a general "it did not work".
        Assert.Contains(LearnedPromptDomainDispatchFlow.BindingIdMetricKey, run.ErrorMessage, StringComparison.Ordinal);

        // Supporting assertions: the recipient was not called even once, and nothing was delivered to it.
        Assert.Equal(0, counting.GetOrchestratorCallCount);
        Assert.Equal(0, counting.RunCallCount);
        Assert.Null(counting.DeliveredRequest);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ отрицательного случая четвёртой части — владение серверными сведениями:");
        _output.WriteLine($"  вызывающий задал серверные ключи: {LearnedPromptDomainDispatchFlow.BindingIdMetricKey}, {LearnedPromptDomainDispatchFlow.PairIdMetricKey}");
        _output.WriteLine($"  код отказа потребителя: {run.ErrorCode}");
        _output.WriteLine($"  фактически доставлено получателю: {deliveredBinding}");
        _output.WriteLine($"  вызовов получателя: выдача оркестратора {counting.GetOrchestratorCallCount}, запуск {counting.RunCallCount}");
    }

    /// <summary>
    /// The positive case of part four. An ordinary request with harmless additional
    /// task metadata. The check reads the metadata dictionary ACTUALLY delivered to the recipient
    /// through the counting layer and compares by value: the server keys equal the values of the catalog and
    /// of the learned decision, while the harmless keys arrived unchanged. The layer does not invent values
    /// of its own: it remembers the request as is and passes it on to the real machine.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_ServerOwnedMetadataSurvivesCallerTaskMetadata()
    {
        // The same directories of evidence and harness.
        var repositoryRoot = FindRepositoryRoot();
        var fixtureDirectory = FixtureDirectory(repositoryRoot);

        // The same two memories of the first connection from the accepted checkpoints.
        var selector = await PrepareSelectorAsync(fixtureDirectory);
        var recipient = await PrepareRecipientAsync(fixtureDirectory);

        // The composition of the connection: the server catalog and one admitted recipient under a counter.
        var catalog = LearnedDomainTargetCatalog.CreateFirstConnection();
        var counting = new CallCountingRecipient(recipient);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(counting))
            });
        Assert.True(assistant.IsSuccess, $"состав подключения не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // Harmless additional task metadata. The last key is deliberately SIMILAR to the server one
        // but not equal to it: it proves that the ninth comparison is narrow and catches only a verbatim
        // match, not any name next to the server one.
        var callerTaskMetadata = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [HarmlessSourceLanguageKey] = HarmlessSourceLanguageValue,
            [HarmlessTargetLanguageKey] = HarmlessTargetLanguageValue,
            [HarmlessTopicDomainKey] = HarmlessTopicDomainValue,
            [HarmlessNearMissKey] = HarmlessNearMissValue
        };

        // The similar key is really not part of the server set: this is read from the product.
        Assert.DoesNotContain(HarmlessNearMissKey, LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys);

        // A single pass through the assistant's public entry: the scenario and the topic are not given.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            SelectorPrompt,
            RecipientTaskInput,
            callerTaskMetadata));

        // The request actually delivered to the recipient is read from the counting layer.
        var delivered = counting.DeliveredRequest;

        // The evidence is written BEFORE the deciding comparisons: the observed values stay on disk even if
        // the run turns red.
        AppendServerMetadataObservation(
            repositoryRoot,
            "положительный случай четвёртой части — фактически доставленный получателю словарь сведений",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"получатель получил запрос: {delivered is not null}",
                $"сценарий доставленного запроса: «{delivered?.ScenarioId ?? "нет"}»",
                $"содержимое задачи доставленного запроса: «{delivered?.UserRequest ?? "нет"}»",
                $"ключей в доставленном словаре сведений: {delivered?.Metadata?.Count.ToString() ?? "нет"}",
                $"доставленная ссылка маршрута: «{ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.FlowRefMetricKey) ?? "нет"}»",
                $"доставленная привязка: «{ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}»",
                $"доставленная тема: «{ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.DomainTagMetricKey) ?? "нет"}»",
                $"доставленный опознаватель пары: «{ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.PairIdMetricKey) ?? "нет"}»",
                $"доставленная исходная контрольная точка: «{ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.SourceCheckpointIdMetricKey) ?? "нет"}»",
                $"доставленный безобидный ключ {HarmlessSourceLanguageKey}: «{ReadDeliveredMetadata(delivered, HarmlessSourceLanguageKey) ?? "нет"}»",
                $"доставленный безобидный ключ {HarmlessTargetLanguageKey}: «{ReadDeliveredMetadata(delivered, HarmlessTargetLanguageKey) ?? "нет"}»",
                $"доставленный безобидный ключ {HarmlessTopicDomainKey}: «{ReadDeliveredMetadata(delivered, HarmlessTopicDomainKey) ?? "нет"}»",
                $"доставленный похожий на серверный ключ {HarmlessNearMissKey}: «{ReadDeliveredMetadata(delivered, HarmlessNearMissKey) ?? "нет"}»",
                $"вызовов выдачи оркестратора получателя: {counting.GetOrchestratorCallCount}",
                $"вызовов самого получателя: {counting.RunCallCount}"
            });

        // The condition that makes the comparison meaningful: something was really delivered to the recipient. Without it
        // the absent would be compared with the absent, and the equality would prove nothing.
        Assert.True(run.IsSuccess, $"подключение не доставило задачу получателю: {run.ErrorCode} {run.ErrorMessage}");
        Assert.NotNull(delivered);

        // The DECIDING comparison BY VALUE: the binding in the ACTUALLY delivered dictionary is the one that
        // the catalog chose. It stands first because it was precisely this binding that the defect substituted.
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationBindingId,
            ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));

        // The other four server keys are also compared by value, from the catalog and the learned decision.
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationFlowRef,
            ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.FlowRefMetricKey));
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationDomainTag,
            ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.DomainTagMetricKey));
        Assert.Equal(
            SelectorPairId,
            ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.PairIdMetricKey));
        Assert.Equal(
            selector.LearnedDomainSourceCheckpointId,
            ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.SourceCheckpointIdMetricKey));

        // The narrowness of the comparison by value: all four harmless keys arrived unchanged, including
        // the one similar to the server key.
        Assert.Equal(HarmlessSourceLanguageValue, ReadDeliveredMetadata(delivered, HarmlessSourceLanguageKey));
        Assert.Equal(HarmlessTargetLanguageValue, ReadDeliveredMetadata(delivered, HarmlessTargetLanguageKey));
        Assert.Equal(HarmlessTopicDomainValue, ReadDeliveredMetadata(delivered, HarmlessTopicDomainKey));
        Assert.Equal(HarmlessNearMissValue, ReadDeliveredMetadata(delivered, HarmlessNearMissKey));

        // There are no extra keys in the delivered dictionary: five server ones and four harmless ones.
        Assert.Equal(
            LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys.Count + callerTaskMetadata.Count,
            delivered!.Metadata.Count);

        // Supporting assertions: the recipient's scenario is taken from the catalog, the task content
        // is delivered verbatim, and the recipient was called exactly once.
        Assert.Equal(LearnedDomainTargetCatalog.OrchestrationBindingId, delivered!.ScenarioId);
        Assert.Equal(RecipientTaskInput, delivered!.UserRequest);
        Assert.Equal(1, counting.GetOrchestratorCallCount);
        Assert.Equal(1, counting.RunCallCount);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ положительного случая четвёртой части — владение серверными сведениями:");
        _output.WriteLine($"  безобидных ключей передано: {callerTaskMetadata.Count}; серверных ключей у продукта: {LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys.Count}");
        _output.WriteLine($"  доставленная привязка: {ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.BindingIdMetricKey)}");
        _output.WriteLine($"  доставленная тема: {ReadDeliveredMetadata(delivered, LearnedPromptDomainDispatchFlow.DomainTagMetricKey)}");
        _output.WriteLine($"  доставленный похожий ключ {HarmlessNearMissKey}: {ReadDeliveredMetadata(delivered, HarmlessNearMissKey)}");
        _output.WriteLine($"  вызовов получателя: выдача оркестратора {counting.GetOrchestratorCallCount}, запуск {counting.RunCallCount}");
    }

    // ── part five: the recipient's own trace metrics and evidence survive up to the answer ─────

    // An own metric of the observing recipient that does NOT conflict with any container key.
    // It shows that the recipient's layer is carried over and not discarded as a whole.
    private const string RecipientOwnNoteKey = "recipient_own_note";
    private const string RecipientOwnNoteValue = "родное показание получателя";

    // A foreign value that the observing recipient puts under the SERVER binding key.
    // It must not be in the container's answer: the server layer is written last.
    private const string ForgedRecipientBindingValue = "подделка-получателя-привязка";

    // The observing recipient's own evidence pointer: it shows that the evidence is not lost.
    private const string RecipientOwnEvidenceId = "recipient-evidence:пятая-часть";

    /// <summary>
    /// The positive case of part five. The container wrapper must CARRY the recipient's own trace
    /// metrics and its evidence pointer into its own answer. Earlier it assembled the metrics dictionary
    /// from scratch out of container keys only and passed an empty evidence list, so the translator's own
    /// metrics, the direction and the topic, which are read by the existing correction
    /// receipt, and the pointer of its adapter got lost at the boundary.
    ///
    /// The harness here is already the assigned one, the translation one: its answer carries exactly one evidence pointer and
    /// eight trace metrics of its own, so there is something to compare. The expected values are not invented:
    /// they are taken from the FIRST, direct read of the same recipient. This check does not start a second
    /// training: a compatible accepted state is restored from disk.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_RecipientOwnMetricsAndEvidenceSurviveContainerAnswer()
    {
        // The same directories of evidence and harness as in part two: its own state, without repeated training.
        var repositoryRoot = FindRepositoryRoot();
        var translationFixtureDirectory = TranslationFixtureDirectory(repositoryRoot);

        // The topic choice memory and the real translation recipient, both from accepted states.
        var selector = await PrepareTranslationSelectorAsync(translationFixtureDirectory);
        var translationRecipient = await PrepareTranslationRecipientAsync(repositoryRoot, translationFixtureDirectory);

        // The recipient of the first connection also stands in the composition: it must remain uncalled.
        var orchestrationRecipient = await LoadFirstConnectionRecipientAsync(repositoryRoot);

        // The task content is the original Russian side of the translator's first training row.
        var taskInput = TranslationLessonRows(repositoryRoot)[0].ASide;

        // The FIRST read: the FULL result of the recipient directly, before any connection. What is needed is
        // precisely the full result, not just the answer string: its trace metrics and evidence are compared.
        var direct = await ReadTranslationResultAsync(translationRecipient, taskInput);

        // The condition that makes the comparison meaningful: the recipient answered, and its answer carries its own result.
        Assert.True(direct.IsSuccess, $"настоящий переводческий получатель не ответил напрямую: {direct.ErrorCode} {direct.ErrorMessage}");
        Assert.NotNull(direct.Value!.FlowResult);

        // The own trace metrics and evidence of the recipient ITSELF, read from the recipient itself.
        var recipientMetrics = direct.Value!.FlowResult.Metrics;
        var recipientEvidenceIds = direct.Value!.FlowResult.EvidenceIds;

        // The composition of the connection: the accepted selector, a server catalog of two rows and two admitted
        // recipients. Both are real machines, wrapped only in call counters.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection();
        var countingTranslation = new CallCountingTranslationRecipient(translationRecipient);
        var countingOrchestration = new CallCountingRecipient(orchestrationRecipient);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingOrchestration)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingTranslation))
            });
        Assert.True(assistant.IsSuccess, $"состав пятой части не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The SECOND read: the same recipient, but through the assistant's public entry. The scenario and the topic
        // are not given by the caller; the translation direction travels in the additional task metadata.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            TranslationExamPrompt,
            taskInput,
            TranslationTaskMetadata()));

        // The evidence of the container's answer; a refused pass has none, and this is "no value".
        var containerEvidenceIds = run.IsSuccess ? run.Value!.EvidenceIds : null;

        // The evidence is written BEFORE the deciding comparisons: the observed values stay on disk even if
        // the run turns red.
        AppendRecipientMetricsObservation(
            repositoryRoot,
            "положительный случай пятой части — родные числа следа и улики получателя в ответе контейнера",
            new[]
            {
                $"успех: {run.IsSuccess}",
                $"код отказа: {(run.IsSuccess ? "нет" : run.ErrorCode)}",
                $"сообщение отказа: {(run.IsSuccess ? "нет" : run.ErrorMessage)}",
                $"родных чисел следа у получателя: {recipientMetrics.Count}",
                $"родных улик у получателя: {recipientEvidenceIds.Length}; перечислены: {string.Join(", ", recipientEvidenceIds)}",
                $"родное показание направления у получателя: «{ReadFlowMetric(recipientMetrics, TranslationIssuedAnswerReceipt.DirectionMetricKey) ?? "нет"}»",
                $"родное показание темы у получателя: «{ReadFlowMetric(recipientMetrics, TranslationIssuedAnswerReceipt.TopicMetricKey) ?? "нет"}»",
                $"направление в ответе контейнера: «{ReadMetric(run, TranslationIssuedAnswerReceipt.DirectionMetricKey) ?? "нет"}»",
                $"тема в ответе контейнера: «{ReadMetric(run, TranslationIssuedAnswerReceipt.TopicMetricKey) ?? "нет"}»",
                $"улик в ответе контейнера: {containerEvidenceIds?.Length.ToString() ?? "нет"}; перечислены: {(containerEvidenceIds is null ? "нет" : string.Join(", ", containerEvidenceIds))}",
                $"всего чисел следа в ответе контейнера: {(run.IsSuccess ? run.Value!.Metrics.Count.ToString() : "нет")}",
                $"привязка из каталога в ответе: «{ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}»",
                $"доставленное содержимое задачи: «{ReadMetric(run, LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey) ?? "нет"}»",
                $"вызовов переводческого получателя: выдача оркестратора {countingTranslation.GetOrchestratorCallCount}, запуск {countingTranslation.RunCallCount}",
                $"вызовов оркестрационного получателя: выдача оркестратора {countingOrchestration.GetOrchestratorCallCount}, запуск {countingOrchestration.RunCallCount}"
            });

        // The conditions that make the comparison meaningful. Without them the absent would be compared with the absent,
        // and the equality would prove nothing.
        Assert.True(run.IsSuccess, $"пятая часть не доставила задачу переводчику: {run.ErrorCode} {run.ErrorMessage}");
        Assert.NotEmpty(recipientMetrics);
        Assert.NotEmpty(recipientEvidenceIds);
        Assert.True(
            recipientMetrics.ContainsKey(TranslationIssuedAnswerReceipt.DirectionMetricKey),
            "родного показания направления у получателя нет: сравнивать нечего");

        // The DECIDING comparison 1 BY VALUE: the own metric of the direction reached the container's
        // answer with its ACTUAL value. Earlier this key was not in the answer at all.
        Assert.Equal(
            ReadFlowMetric(recipientMetrics, TranslationIssuedAnswerReceipt.DirectionMetricKey),
            ReadMetric(run, TranslationIssuedAnswerReceipt.DirectionMetricKey));

        // The DECIDING comparison 2 BY VALUE: the evidence of the container's answer is the evidence of the recipient.
        // Earlier an empty list was passed here, and the evidence pointer got lost at the wrapper.
        Assert.Equal(recipientEvidenceIds, containerEvidenceIds);

        // And it is non-empty because it is non-empty at the recipient itself: the equality of two empty
        // arrays would not prove this transfer.
        Assert.NotEmpty(containerEvidenceIds!);

        // The recipient's layer is carried over IN FULL: each of its own metrics stands in the container's
        // answer with its value. Not a single own key of the translator conflicts with
        // the container ones, so a full match of the values is expected here.
        Assert.All(recipientMetrics, pair => Assert.Equal(pair.Value, ReadMetric(run, pair.Key)));

        // Supporting assertions: the container keys are in place and did not suffer from the transfer.
        Assert.Equal(LearnedDomainTargetCatalog.TranslationBindingId, ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));
        Assert.Equal(LearnedDomainTargetCatalog.TranslationDomainTag, ReadMetric(run, LearnedPromptDomainDispatchFlow.DomainTagMetricKey));
        Assert.Equal(taskInput, ReadMetric(run, LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey));

        // The answer came from the real translator: it was called exactly once, the foreign one not even once.
        Assert.Equal(1, countingTranslation.RunCallCount);
        Assert.Equal(0, countingOrchestration.RunCallCount);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ пятой части — родные сведения следа и улики получателя:");
        _output.WriteLine($"  родных чисел следа у получателя: {recipientMetrics.Count}; в ответе контейнера всего: {run.Value!.Metrics.Count}");
        _output.WriteLine($"  направление: у получателя «{ReadFlowMetric(recipientMetrics, TranslationIssuedAnswerReceipt.DirectionMetricKey)}», в ответе «{ReadMetric(run, TranslationIssuedAnswerReceipt.DirectionMetricKey)}»");
        _output.WriteLine($"  улики: у получателя {recipientEvidenceIds.Length}, в ответе контейнера {containerEvidenceIds!.Length}");
        _output.WriteLine($"  перечень улик ответа: {string.Join(", ", containerEvidenceIds!)}");
    }

    /// <summary>
    /// The negative case of part five is ONE conflicting key. The recipient puts into its
    /// own trace metrics the SERVER binding key with a foreign value. The container must
    /// write the server layer LAST, so under this key the answer must hold the value of the
    /// catalog, not the value of the recipient; at the same time another, non-conflicting own metric
    /// of the recipient must be preserved.
    ///
    /// An honest light observing recipient stands here, as was already done for the call counter:
    /// this is a check of the DATA BOUNDARY, not of training, so a real model is not needed for it.
    /// The decision handoff is valid, the admission is passed in full, and the recipient is really called.
    /// </summary>
    [Fact]
    public async Task LearnedDispatch_ContainerKeyWinsOverConflictingRecipientMetric()
    {
        // The same directories of evidence and harness as in the first connection.
        var repositoryRoot = FindRepositoryRoot();
        var fixtureDirectory = FixtureDirectory(repositoryRoot);

        // The selector is needed only for identifying the accepted original state: giving out a plan takes no part
        // in this check, the decision handoff is fed to the consumer directly.
        var selector = await PrepareSelectorAsync(fixtureDirectory);

        // The observing recipient: its own trace metrics hold one SERVER key with a
        // foreign value and one harmless own metric next to it.
        var observing = new ConflictingMetricRecipient(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [LearnedPromptDomainDispatchFlow.BindingIdMetricKey] = ForgedRecipientBindingValue,
                [RecipientOwnNoteKey] = RecipientOwnNoteValue
            },
            new[] { RecipientOwnEvidenceId });

        // The conflicting key really belongs to the server: this is read from the product, not
        // declared by a word in the name of the check.
        Assert.Contains(LearnedPromptDomainDispatchFlow.BindingIdMetricKey, LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys);

        // The harmless own metric is NOT a server one: this is also read from the product.
        Assert.DoesNotContain(RecipientOwnNoteKey, LearnedPromptDomainDispatchFlow.ServerOwnedMetadataKeys);

        // The composition of the connection with one admitted observing recipient.
        var catalog = LearnedDomainTargetCatalog.CreateFirstConnection();
        var dispatch = LearnedPromptDomainDispatchFlow.Create(
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    observing)
            });
        Assert.True(dispatch.IsSuccess, $"потребитель пятой части не собрался: {dispatch.ErrorCode} {dispatch.ErrorMessage}");

        // A VALID decision handoff: the three route references match, the target comes unresolved,
        // the checkpoint is an accepted one. There must be no refusal: the recipient has to be called.
        var handoff = new LearnedDomainHandoff(
            "learned-domain-conflicting-metric-case",
            selector.LearnedDomainSourceCheckpointId,
            SelectorPairId,
            LearnedDomainTargetCatalog.OrchestrationFlowRef,
            LearnedDomainHandoff.UnresolvedServerOwnedTarget,
            LearnedDomainHandoff.UnresolvedServerOwnedTarget,
            new LearnedDomainDecisionStatus(
                LearnedDomainDecisionKind.LearnedRouteSelected,
                LearnedDomainTargetCatalog.OrchestrationFlowRef,
                LearnedDomainTargetCatalog.OrchestrationFlowRef,
                LearnedDomainTargetCatalog.OrchestrationFlowRef));

        // The payload is valid and carries no server keys: the ninth comparison looks at
        // the metadata of the CALLER, while the conflict of this check lives in the answer of the RECIPIENT.
        var payload = new LearnedPromptDomainRequest(
            SelectorPrompt,
            RecipientTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal));

        // A single pass of the admission over the valid decision handoff.
        var dispatched = await dispatch.Value!.DispatchHandoffAsync(handoff, payload, "run-conflicting-metric-case");

        // The evidence is written BEFORE the deciding comparisons.
        AppendRecipientMetricsObservation(
            repositoryRoot,
            "отрицательный случай пятой части — один конфликтующий серверный ключ в числах следа получателя",
            new[]
            {
                $"успех: {dispatched.IsSuccess}",
                $"код отказа: {(dispatched.IsSuccess ? "нет" : dispatched.ErrorCode)}",
                $"сообщение отказа: {(dispatched.IsSuccess ? "нет" : dispatched.ErrorMessage)}",
                $"конфликтующий ключ: «{LearnedPromptDomainDispatchFlow.BindingIdMetricKey}»",
                $"значение получателя под этим ключом: «{ForgedRecipientBindingValue}»",
                $"значение каталога под этим ключом: «{LearnedDomainTargetCatalog.OrchestrationBindingId}»",
                $"фактическое значение в ответе контейнера: «{ReadFlowMetric(dispatched.IsSuccess ? dispatched.Value!.Metrics : null, LearnedPromptDomainDispatchFlow.BindingIdMetricKey) ?? "нет"}»",
                $"неконфликтующее родное показание «{RecipientOwnNoteKey}» в ответе: «{ReadFlowMetric(dispatched.IsSuccess ? dispatched.Value!.Metrics : null, RecipientOwnNoteKey) ?? "нет"}»",
                $"улик в ответе контейнера: {(dispatched.IsSuccess ? dispatched.Value!.EvidenceIds.Length.ToString() : "нет")}",
                $"вызовов получателя: выдача оркестратора {observing.GetOrchestratorCallCount}, запуск {observing.RunCallCount}"
            });

        // The condition that makes the comparison meaningful: the recipient was really called and an answer was received.
        Assert.True(dispatched.IsSuccess, $"годная передача решения не дошла до получателя: {dispatched.ErrorCode} {dispatched.ErrorMessage}");
        Assert.Equal(1, observing.RunCallCount);

        // The DECIDING comparison 1 BY VALUE: under the conflicting key stands the SERVER value from the
        // catalog. This is the very priority of the second layer.
        Assert.Equal(
            LearnedDomainTargetCatalog.OrchestrationBindingId,
            ReadFlowMetric(dispatched.Value!.Metrics, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));

        // The recipient's foreign value did not appear in the answer in any form.
        Assert.NotEqual(
            ForgedRecipientBindingValue,
            ReadFlowMetric(dispatched.Value!.Metrics, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));

        // The DECIDING comparison 2 BY VALUE: the other, NON-conflicting own metric of the recipient
        // is preserved. Without it "the server wins" would be achieved by discarding the recipient's layer.
        Assert.Equal(
            RecipientOwnNoteValue,
            ReadFlowMetric(dispatched.Value!.Metrics, RecipientOwnNoteKey));

        // A supporting assertion: the recipient's evidence also arrived and was not replaced by an empty list.
        Assert.Equal(new[] { RecipientOwnEvidenceId }, dispatched.Value!.EvidenceIds);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ пятой части — один конфликтующий серверный ключ:");
        _output.WriteLine($"  ключ: {LearnedPromptDomainDispatchFlow.BindingIdMetricKey}");
        _output.WriteLine($"  получатель предлагал: «{ForgedRecipientBindingValue}»; каталог назначил: «{LearnedDomainTargetCatalog.OrchestrationBindingId}»");
        _output.WriteLine($"  в ответе контейнера стоит: «{ReadFlowMetric(dispatched.Value!.Metrics, LearnedPromptDomainDispatchFlow.BindingIdMetricKey)}»");
        _output.WriteLine($"  неконфликтующее родное показание сохранилось: «{ReadFlowMetric(dispatched.Value!.Metrics, RecipientOwnNoteKey)}»");
    }

    // ── part six: ONE memory of three topics and ONE composition of three recipients ───────────

    // The state folder of the part six harness. The accepted folders of the first five parts are not touched.
    private const string SharedCompositionFixtureFolder = "shared-composition";

    // The test wording of the orchestration topic from the table of test wordings in section 3
    // of the transfer card. It is not in the memory's training: the training wording ends with the word "plan".
    private const string OrchestrationExamPrompt = "select an approval ledger execution plan now";

    // The task content of the orchestration topic is a verbatim string of the same table of the transfer card.
    // The recipient's training content is shorter by the word "audit": this input is not in the training either.
    private const string OrchestrationExamTaskInput = "validate payment approval ledger audit";

    // The eight keys that the consumer writes as ITS OWN layer over the recipient's layer. The carry-over of the recipient's
    // own metrics is compared only on keys OUTSIDE this list: on keys of the same name
    // the server wins legitimately, and this is already proven by a separate check of part five.
    private static readonly string[] ContainerOwnedMetricKeys =
    [
        LearnedPromptDomainDispatchFlow.FlowRefMetricKey,
        LearnedPromptDomainDispatchFlow.DomainTagMetricKey,
        LearnedPromptDomainDispatchFlow.BindingIdMetricKey,
        LearnedPromptDomainDispatchFlow.PairIdMetricKey,
        LearnedPromptDomainDispatchFlow.SourceCheckpointIdMetricKey,
        LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey,
        LearnedPromptDomainDispatchFlow.RecipientVerdictMetricKey,
        LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey
    ];

    // The SINGLE source of truth about the exclusions from the comparison of the Wiki orchestrator's own metrics: the key
    // and the observed reason. From this array are computed both the subtraction during the comparison and the LIST
    // of exclusions with their COUNT in the harness origin file: these three things are mechanically linked
    // and cannot diverge. But the TEXT OF THE RULE in the origin file is typed by hand and is NOT mechanically
    // linked to the code: today it corresponds to the code, but on a future edit of the filter it may
    // diverge. This is a handwritten description checked by a human, not a derivation from the code.
    //
    // But the EXACT wording matters: BY CONSTRUCTION only inclusion follows from this, that is, the actually
    // excluded ones cannot go beyond the declared list. The EQUALITY of the two sets does NOT follow
    // by construction: the construction does not forbid declaring volatile a key that the recipient does not have.
    // The equality is held by an ASSERTION of the comparison (`Assert.Equal` of the declared list against
    // the actually excluded ones in `AssertWikiOwnMetricsCarried`), and this is proven by a run: the red
    // control with an invented key turned red exactly on it.
    //
    // The comparison rule is a DENY list, the same one by which the two other recipients are compared:
    // ALL the actual own metrics of the recipient are compared, except the container keys of the composition and except
    // those listed below. The container ones are subtracted BY AN EXPLICIT LIST OF EIGHT KEYS
    // (`ContainerOwnedMetricKeys`); today all of them carry the prefix "learned_domain_", but
    // the subtraction goes by the list, not by the prefix, so a ninth key with the same prefix
    // will NOT be subtracted. It is forbidden to enumerate the compared keys by an ALLOW list: such a list
    // would silently leave every new product metric without comparison, which is exactly the defect that
    // is closed here.
    //
    // Each row is entered BY OBSERVATION of two different values of one key in one run, not
    // by reasoning about which metric "must" be inconstant. The observation lies in the evidence
    // of the thirteenth attempt of the work.
    private static readonly (string Key, string Reason)[] WikiVolatileMetrics =
    [
        // The processor consumption is taken with a stopwatch on every call anew. The concrete values
        // are deliberately NOT written down here: a number frozen in the text would diverge from the live one on
        // the very next run, and this is the same defect of divergence between the declared and the actual that
        // this edit closes. The live values of the three reads are printed by the comparison boundary panel.
        ("wiki_query_trace_cpu_ms", "расход процессора измеряется секундомером на каждом вызове заново; два разных значения наблюдаются в каждом прогоне и печатаются в панели границы сверки"),

        // The elapsed time even more so: it differs even between two neighbouring calls.
        ("wiki_query_trace_elapsed_ms", "прошедшее время измеряется на каждом вызове заново; три чтения дают разные значения, и они печатаются в панели границы сверки"),

        // The memory peak depends on the state of the run environment, not on the content of the answer.
        ("wiki_query_trace_peak_ram_mb", "пик памяти зависит от состояния среды прогона, а не от содержания ответа; разные значения наблюдаются в каждом прогоне и печатаются в панели границы сверки")
    ];

    // Only the keys of the same list. A separate list is needed so that the subtraction during the comparison
    // reads as one line and so that the reason and the key cannot drift apart into different places.
    private static readonly string[] WikiVolatileMetricKeys =
        WikiVolatileMetrics.Select(metric => metric.Key).ToArray();

    /// <summary>
    /// Part six. The three former recipient checks assembled THREE SEPARATE single-topic harnesses:
    /// each had its own topic choice memory with one lesson. This proved neither that ONE
    /// memory is able to tell three topics apart, nor that ONE composition delivers the answers of three different
    /// recipients.
    ///
    /// Exactly this is checked here. One topic choice memory holds the three FORMER lessons; one
    /// composition holds the same three real recipients; one familiar request of each topic
    /// is read before the restore and after it. There are no new lessons, no new recipients and no new data
    /// sets here.
    ///
    /// The restore is the regular one: the topic choice memory and the two recipient memories are brought up ONLY
    /// by loading from disk, so "there was no new training" is true by construction, not by
    /// promise; for the plan memories this is additionally read from their own counter of training
    /// calls. The Wiki recipient keeps no state on disk: it is rebuilt from its own
    /// real evidence index of the repository, and this is its regular restore.
    /// </summary>
    [Fact]
    public async Task SharedComposition_ThreeTopicsAnswerThroughOneMemoryAndSurviveRestore()
    {
        // The directories of evidence and harness are counted from the repository root, not from the build directory.
        var repositoryRoot = FindRepositoryRoot();
        var sharedFixtureDirectory = SharedCompositionFixtureDirectory(repositoryRoot);

        // ONE topic choice memory for THREE former lessons. A ready state is reused;
        // if it is absent, there is one minimal preparation by three training calls of one lesson each.
        var selector = await PrepareSharedSelectorAsync(sharedFixtureDirectory);

        // The deciding condition that makes the whole check meaningful: this is really ONE memory with THREE
        // lessons, not three single-topic memories side by side. Without it the check would repeat the former three.
        Assert.Equal(
            new[] { TranslationSelectorPairId, WikiSelectorPairId, SelectorPairId }.Order(StringComparer.Ordinal).ToArray(),
            selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());

        // The recipient of the orchestration topic: the accepted plan memory of the first connection.
        var orchestrationRecipient = await LoadFirstConnectionRecipientAsync(repositoryRoot);

        // The recipient of the translation topic: the real restored translation machine.
        var translationRecipient = await PrepareTranslationRecipientAsync(
            repositoryRoot,
            TranslationFixtureDirectory(repositoryRoot));

        // The recipient of the Wiki topic: the real product orchestrator of five real parts.
        var wikiOrchestrator = BuildRealWikiOrchestrator(repositoryRoot, out var evidenceRecordCount);

        // The type of the Wiki recipient instance is the product class, not a fake one: it is read here.
        Assert.IsType<ProjectLocalWikiOrchestrator>(wikiOrchestrator);

        // The task content of the translation topic is the original Russian side of the first training row.
        var translationTaskInput = TranslationLessonRows(repositoryRoot)[0].ASide;

        // The origin of the part six harness is saved as a separate file.
        await WriteSharedCompositionProvenanceAsync(sharedFixtureDirectory, selector, evidenceRecordCount);

        // DIRECT READS, before any connection. The expected values are taken from here and are not
        // invented: each recipient is asked in the same way in which the product calls it.
        var directOrchestration = await ReadOrchestrationResultAsync(orchestrationRecipient, OrchestrationExamTaskInput);
        var directTranslation = await ReadTranslationResultAsync(translationRecipient, translationTaskInput);
        var directWiki = await ReadWikiAnswerAsync(wikiOrchestrator, WikiTaskInput);

        // The real Wiki admission to training is read BEFORE the connection: this is its historical snapshot.
        var admissionBefore = await ReadWikiTrainingAdmissionAsync(WikiExamPrompt);

        // The answer bodies of the orchestration topic are read by the same rule as in the neighbouring checks.
        var directOrchestrationBody = ExtractPlanBody(directOrchestration.IsSuccess ? directOrchestration.Value!.FinalHumanResult : string.Empty);

        // The evidence of the direct reads is written BEFORE the deciding assertions: the observed values stay on
        // disk even if the run turns red.
        AppendSharedCompositionObservation(
            repositoryRoot,
            "чтения 1 — три настоящих получателя НАПРЯМУЮ, до общего состава",
            new[]
            {
                $"уроков в ОДНОЙ памяти выбора темы: {selector.TrainedPairIds.Count}; перечислены: {string.Join(", ", selector.TrainedPairIds.Order(StringComparer.Ordinal))}",
                $"размер хранилища близких примеров памяти выбора темы: {selector.Mode1FlowGroundingKnnSize}; размер весов по темам: {selector.Mode1FlowGroundingWeightsSize}",
                $"вызовов обучения у памяти выбора темы: {selector.TrainOrchestrationBatchCallCount}",
                $"тема оркестрации: содержимое задачи «{OrchestrationExamTaskInput}»; успех {directOrchestration.IsSuccess}; тело ответа «{directOrchestrationBody ?? "нет"}»",
                $"тема перевода: содержимое задачи «{translationTaskInput}»; успех {directTranslation.IsSuccess}; ответ «{(directTranslation.IsSuccess ? directTranslation.Value!.FinalHumanResult : "нет")}»",
                $"признак запасного ответа обёртки перевода: {(directTranslation.IsSuccess && directTranslation.Value!.FinalHumanResult.Contains(TranslationBootstrapFallbackMark, StringComparison.Ordinal) ? "есть" : "нет")}",
                $"тема Wiki: содержимое задачи «{WikiTaskInput}»; успех {directWiki.IsSuccess}; записей в настоящем указателе улик {evidenceRecordCount}",
                $"ответ Wiki-получателя (дословно): «{(directWiki.IsSuccess ? directWiki.Value!.FinalHumanResult : "нет")}»",
                $"ВСЕ родные показания Wiki-получателя при прямом чтении: {(directWiki.IsSuccess ? HumanRecipientMetrics(directWiki.Value!.FlowResult.Metrics) : "нет")}",
                $"граница сверки показаний Wiki: фактических родных {(directWiki.IsSuccess ? CarriedRecipientMetrics(directWiki.Value!.FlowResult.Metrics).Count : 0)}; сверяется по значению {(directWiki.IsSuccess ? ComparableWikiMetrics(directWiki.Value!.FlowResult.Metrics).Count : 0)}; исключено как изменчивые {WikiVolatileMetrics.Length} ({string.Join(", ", WikiVolatileMetricKeys)}); объявленное и фактически исключённое берутся из одного перечня, но их РАВЕНСТВО не следует по построению — оно утверждается сверкой",
                "известная мелочь, не дрейф состояния: в заготовке состояния памяти выбора темы каждый прогон перезаписывает только поле времени выгрузки; содержание трёх уроков не меняется, и это принято как есть",
                $"допуск Wiki к обучению до подключения: {(admissionBefore is null ? "нет" : admissionBefore.DecisionStatus.ToString())}; можно запускать целевой учебный прогон: {(admissionBefore is null ? "нет" : admissionBefore.CanStartTargetRunner.ToString())}"
            });

        // The conditions that make the comparison meaningful. Without them empty would match empty, and the equality of the two
        // reads would prove nothing.
        Assert.True(directOrchestration.IsSuccess, $"получатель оркестрации не ответил напрямую: {directOrchestration.ErrorCode} {directOrchestration.ErrorMessage}");
        Assert.True(directTranslation.IsSuccess, $"переводческий получатель не ответил напрямую: {directTranslation.ErrorCode} {directTranslation.ErrorMessage}");
        Assert.True(directWiki.IsSuccess, $"Wiki-получатель не ответил напрямую: {directWiki.ErrorCode} {directWiki.ErrorMessage}");
        Assert.False(
            string.IsNullOrWhiteSpace(directTranslation.Value!.FinalHumanResult),
            "переводческий получатель дал пустой ответ: усвоение не приобретено, подставлять ответ нельзя");
        Assert.DoesNotContain(TranslationBootstrapFallbackMark, directTranslation.Value!.FinalHumanResult, StringComparison.Ordinal);
        Assert.False(
            string.IsNullOrWhiteSpace(directWiki.Value!.FinalHumanResult),
            "Wiki-получатель дал пустой ответ: сравнивать два пустых значения нельзя");
        Assert.NotEqual(0, evidenceRecordCount);

        // The body of the orchestration topic answer is the verbatim learned plan retention body, not a
        // string fitted to the product: the same lesson has already been accepted by the first connection.
        Assert.Equal(Normalize(RecipientExpectedBody), directOrchestrationBody);

        // ONE composition with the SAME three recipients and one topic choice memory.
        var before = BuildSharedComposition(selector, orchestrationRecipient, translationRecipient, wikiOrchestrator);

        // The request of the orchestration topic: the scenario and the topic are NOT given by the caller, the memory chooses the topic.
        var orchestrationBefore = await before.Assistant.RunAsync(new LearnedPromptDomainRequest(
            OrchestrationExamPrompt,
            OrchestrationExamTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));

        // A snapshot of the counters RIGHT after the first request: only this way is "its own called once, the two
        // foreign ones not even once" proven on EVERY request, not by the sum of three at the end.
        var countsAfterOrchestrationBefore = ReadSharedCompositionCallCounts(before);

        // The request of the translation topic: the direction and the topic travel in the additional task metadata.
        var translationBefore = await before.Assistant.RunAsync(new LearnedPromptDomainRequest(
            TranslationExamPrompt,
            translationTaskInput,
            TranslationTaskMetadata()));

        // A snapshot of the counters right after the second request.
        var countsAfterTranslationBefore = ReadSharedCompositionCallCounts(before);

        // The request of the Wiki topic: this path has no additional task metadata.
        var wikiBefore = await before.Assistant.RunAsync(new LearnedPromptDomainRequest(
            WikiExamPrompt,
            WikiTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));

        // A snapshot of the counters right after the third request.
        var countsAfterWikiBefore = ReadSharedCompositionCallCounts(before);

        // The body of the orchestration topic answer through the shared composition is read by the same rule.
        var orchestrationBodyBefore = ExtractPlanBody(orchestrationBefore.IsSuccess ? orchestrationBefore.Value!.FinalHumanResult : string.Empty);

        // The evidence of the three reads through ONE composition is also written BEFORE the deciding assertions.
        AppendSharedCompositionObservation(
            repositoryRoot,
            "чтения 2 — те же три ответа через ОДИН общий состав, до восстановления",
            new[]
            {
                $"тема оркестрации: успех {orchestrationBefore.IsSuccess}; код отказа {(orchestrationBefore.IsSuccess ? "нет" : orchestrationBefore.ErrorCode)}; ссылка маршрута {ReadMetric(orchestrationBefore, LearnedPromptDomainDispatchFlow.FlowRefMetricKey) ?? "нет"}; пара {ReadMetric(orchestrationBefore, LearnedPromptDomainDispatchFlow.PairIdMetricKey) ?? "нет"}; тело «{orchestrationBodyBefore ?? "нет"}»",
                $"счётчики после запроса темы оркестрации: {HumanCallCounts(countsAfterOrchestrationBefore)}",
                $"тема перевода: успех {translationBefore.IsSuccess}; код отказа {(translationBefore.IsSuccess ? "нет" : translationBefore.ErrorCode)}; ссылка маршрута {ReadMetric(translationBefore, LearnedPromptDomainDispatchFlow.FlowRefMetricKey) ?? "нет"}; пара {ReadMetric(translationBefore, LearnedPromptDomainDispatchFlow.PairIdMetricKey) ?? "нет"}; ответ «{(translationBefore.IsSuccess ? translationBefore.Value!.FinalHumanResult : "нет")}»",
                $"счётчики после запроса темы перевода: {HumanCallCounts(countsAfterTranslationBefore)}",
                $"тема Wiki: успех {wikiBefore.IsSuccess}; код отказа {(wikiBefore.IsSuccess ? "нет" : wikiBefore.ErrorCode)}; ссылка маршрута {ReadMetric(wikiBefore, LearnedPromptDomainDispatchFlow.FlowRefMetricKey) ?? "нет"}; пара {ReadMetric(wikiBefore, LearnedPromptDomainDispatchFlow.PairIdMetricKey) ?? "нет"}; ответ «{(wikiBefore.IsSuccess ? wikiBefore.Value!.FinalHumanResult : "нет")}»",
                $"счётчики после запроса темы Wiki: {HumanCallCounts(countsAfterWikiBefore)}",
                $"родных показаний получателя оркестрации дошло: {CarriedRecipientMetrics(directOrchestration.Value!.FlowResult.Metrics).Count}",
                $"родных показаний переводческого получателя дошло: {CarriedRecipientMetrics(directTranslation.Value!.FlowResult.Metrics).Count}; улик у него {directTranslation.Value!.FlowResult.EvidenceIds.Length}",
                $"улик Wiki-получателя: у него самого {directWiki.Value!.FlowResult.EvidenceIds.Length}; в ответе общего состава {(wikiBefore.IsSuccess ? wikiBefore.Value!.EvidenceIds.Length.ToString() : "нет")}",
                $"улик получателя оркестрации: у него самого {directOrchestration.Value!.FlowResult.EvidenceIds.Length}; в ответе общего состава {(orchestrationBefore.IsSuccess ? orchestrationBefore.Value!.EvidenceIds.Length.ToString() : "нет")}",
                $"ВСЕ родные показания Wiki-получателя в ответе состава ДО восстановления: {(wikiBefore.IsSuccess ? HumanRecipientMetrics(wikiBefore.Value!.Metrics) : "нет")}"
            });

        // The DECIDING assertions of the first three reads are comparisons BY VALUE. They stand first,
        // so that a red result shows the expected and the actual value, not a general refusal code.
        Assert.Equal(directOrchestrationBody, orchestrationBodyBefore);
        Assert.Equal(directTranslation.Value!.FinalHumanResult, translationBefore.IsSuccess ? translationBefore.Value!.FinalHumanResult : null);
        Assert.Equal(directWiki.Value!.FinalHumanResult, wikiBefore.IsSuccess ? wikiBefore.Value!.FinalHumanResult : null);

        // Supporting assertions: the three passes really succeeded.
        Assert.True(orchestrationBefore.IsSuccess, $"общий состав не доставил задачу получателю оркестрации: {orchestrationBefore.ErrorCode} {orchestrationBefore.ErrorMessage}");
        Assert.True(translationBefore.IsSuccess, $"общий состав не доставил задачу переводческому получателю: {translationBefore.ErrorCode} {translationBefore.ErrorMessage}");
        Assert.True(wikiBefore.IsSuccess, $"общий состав не доставил задачу Wiki-получателю: {wikiBefore.ErrorCode} {wikiBefore.ErrorMessage}");

        // ONE memory told three topics apart: each pass has its own route reference, its own binding,
        // its own catalog topic and ITS OWN lesson. The lesson pair here is the main witness of the separation.
        AssertTopicRouting(orchestrationBefore, LearnedDomainTargetCatalog.OrchestrationFlowRef, LearnedDomainTargetCatalog.OrchestrationBindingId, LearnedDomainTargetCatalog.OrchestrationDomainTag, SelectorPairId, OrchestrationExamTaskInput);
        AssertTopicRouting(translationBefore, LearnedDomainTargetCatalog.TranslationFlowRef, LearnedDomainTargetCatalog.TranslationBindingId, LearnedDomainTargetCatalog.TranslationDomainTag, TranslationSelectorPairId, translationTaskInput);
        AssertTopicRouting(wikiBefore, LearnedDomainTargetCatalog.WikiFlowRef, LearnedDomainTargetCatalog.WikiBindingId, LearnedDomainTargetCatalog.WikiDomainTag, WikiSelectorPairId, WikiTaskInput);

        // Each request reached exactly its own recipient and did not touch the two foreign ones: the counters grow
        // by one and only at the recipient whose topic is chosen.
        Assert.Equal(new SharedCompositionCallCounts(1, 1, 0, 0, 0, 0), countsAfterOrchestrationBefore);
        Assert.Equal(new SharedCompositionCallCounts(1, 1, 1, 1, 0, 0), countsAfterTranslationBefore);
        Assert.Equal(new SharedCompositionCallCounts(1, 1, 1, 1, 1, 1), countsAfterWikiBefore);

        // The recipients' own metrics and evidence arrived through the SHARED composition: this is a direct requirement
        // of the repair queue. The orchestration recipient has no evidence at all, so its carry-over
        // is proven by its five own metrics, not by a non-empty evidence list.
        AssertRecipientOwnMetricsCarried(directOrchestration.Value!.FlowResult.Metrics, orchestrationBefore);
        AssertRecipientOwnMetricsCarried(directTranslation.Value!.FlowResult.Metrics, translationBefore);
        Assert.Equal(directOrchestration.Value!.FlowResult.EvidenceIds, orchestrationBefore.Value!.EvidenceIds);
        Assert.Equal(directTranslation.Value!.FlowResult.EvidenceIds, translationBefore.Value!.EvidenceIds);
        Assert.NotEmpty(translationBefore.Value!.EvidenceIds);

        // For the Wiki recipient ALL its actual own metrics are compared, except the container
        // keys of the composition and except the three measurements proven to be volatile; the list is computed at
        // run time, and the completeness of the breakdown is asserted separately.
        AssertWikiOwnMetricsCarried(directWiki.Value!.FlowResult.Metrics, wikiBefore);
        Assert.Equal(directWiki.Value!.FlowResult.EvidenceIds, wikiBefore.Value!.EvidenceIds);
        Assert.NotEmpty(wikiBefore.Value!.EvidenceIds);

        // REGULAR RESTORE. The topic choice memory is saved by the real product
        // save and brought back up by a real load from disk.
        var saved = await selector.SaveCheckpointAsync(SharedSelectorCheckpointPath(sharedFixtureDirectory));
        Assert.True(saved.IsSuccess, $"сохранение общей памяти выбора темы не удалось: {saved.ErrorCode} {saved.ErrorMessage}");
        var restoredSelector = await LoadSharedSelectorAsync(sharedFixtureDirectory);

        // The two recipient memories are brought up ONLY by loading: there is no "train if it did not work" branch
        // here, so "there was no new training" is true by construction.
        var restoredOrchestrationRecipient = await LoadOrchestrationRecipientFromCheckpointAsync(repositoryRoot);
        var restoredTranslationRecipient = await LoadTranslationRecipientFromCheckpointAsync(repositoryRoot);

        // The Wiki recipient keeps no state on disk: its regular restore is a new
        // instance, assembled anew from the same real evidence index of the repository.
        var restoredWikiOrchestrator = BuildRealWikiOrchestrator(repositoryRoot, out var restoredEvidenceRecordCount);

        // The restored participants are really DIFFERENT instances, not the same references.
        Assert.NotSame(selector, restoredSelector);
        Assert.NotSame(orchestrationRecipient, restoredOrchestrationRecipient);
        Assert.NotSame(translationRecipient, restoredTranslationRecipient);
        Assert.NotSame(wikiOrchestrator, restoredWikiOrchestrator);

        // There was no new training at this step: for both restored plan memories
        // their own product counter of training calls equals zero.
        Assert.Equal(0, restoredSelector.TrainOrchestrationBatchCallCount);
        Assert.Equal(0, restoredOrchestrationRecipient.TrainOrchestrationBatchCallCount);

        // The restored topic choice memory holds the same three lessons, not a part of them.
        Assert.Equal(
            selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray(),
            restoredSelector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());

        // The restored state of the translator is the same state, not a newly trained one.
        Assert.Equal(translationRecipient.CurrentStateVersion, restoredTranslationRecipient.CurrentStateVersion);

        // The rebuilt Wiki recipient reads the same real evidence index of the repository.
        Assert.Equal(evidenceRecordCount, restoredEvidenceRecordCount);

        // A NEW composition of the restored participants and the same three requests.
        var after = BuildSharedComposition(restoredSelector, restoredOrchestrationRecipient, restoredTranslationRecipient, restoredWikiOrchestrator);
        Assert.NotSame(before.Assistant, after.Assistant);

        // The request of the orchestration topic after the restore.
        var orchestrationAfter = await after.Assistant.RunAsync(new LearnedPromptDomainRequest(
            OrchestrationExamPrompt,
            OrchestrationExamTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));
        var countsAfterOrchestrationAfter = ReadSharedCompositionCallCounts(after);

        // The request of the translation topic after the restore.
        var translationAfter = await after.Assistant.RunAsync(new LearnedPromptDomainRequest(
            TranslationExamPrompt,
            translationTaskInput,
            TranslationTaskMetadata()));
        var countsAfterTranslationAfter = ReadSharedCompositionCallCounts(after);

        // The request of the Wiki topic after the restore.
        var wikiAfter = await after.Assistant.RunAsync(new LearnedPromptDomainRequest(
            WikiExamPrompt,
            WikiTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)));
        var countsAfterWikiAfter = ReadSharedCompositionCallCounts(after);

        // The real Wiki admission is read once more AFTER all six passes: it must stay
        // negative, that is, a deferred decision without a permitted training run.
        var admissionAfter = await ReadWikiTrainingAdmissionAsync(WikiExamPrompt);

        // The body of the orchestration topic answer after the restore.
        var orchestrationBodyAfter = ExtractPlanBody(orchestrationAfter.IsSuccess ? orchestrationAfter.Value!.FinalHumanResult : string.Empty);

        // The evidence of the three reads after the restore is also written BEFORE the deciding assertions.
        AppendSharedCompositionObservation(
            repositoryRoot,
            "чтения 3 — те же три ответа через восстановленный состав, без нового обучения",
            new[]
            {
                $"вызовов обучения у восстановленной памяти выбора темы: {restoredSelector.TrainOrchestrationBatchCallCount}",
                $"вызовов обучения у восстановленного получателя оркестрации: {restoredOrchestrationRecipient.TrainOrchestrationBatchCallCount}",
                $"номер версии состояния переводчика: до восстановления {translationRecipient.CurrentStateVersion}, после {restoredTranslationRecipient.CurrentStateVersion}",
                $"записей в указателе улик Wiki: до восстановления {evidenceRecordCount}, после {restoredEvidenceRecordCount}",
                $"тема оркестрации: успех {orchestrationAfter.IsSuccess}; тело «{orchestrationBodyAfter ?? "нет"}»; совпало с чтением до восстановления: {string.Equals(orchestrationBodyBefore, orchestrationBodyAfter, StringComparison.Ordinal)}",
                $"счётчики после запроса темы оркестрации: {HumanCallCounts(countsAfterOrchestrationAfter)}",
                $"тема перевода: успех {translationAfter.IsSuccess}; ответ «{(translationAfter.IsSuccess ? translationAfter.Value!.FinalHumanResult : "нет")}»",
                $"счётчики после запроса темы перевода: {HumanCallCounts(countsAfterTranslationAfter)}",
                $"тема Wiki: успех {wikiAfter.IsSuccess}; ответ «{(wikiAfter.IsSuccess ? wikiAfter.Value!.FinalHumanResult : "нет")}»",
                $"счётчики после запроса темы Wiki: {HumanCallCounts(countsAfterWikiAfter)}",
                $"допуск Wiki к обучению после всех проходов: {(admissionAfter is null ? "нет" : admissionAfter.DecisionStatus.ToString())}; можно запускать целевой учебный прогон: {(admissionAfter is null ? "нет" : admissionAfter.CanStartTargetRunner.ToString())}",
                $"ВСЕ родные показания Wiki-получателя в ответе состава ПОСЛЕ восстановления: {(wikiAfter.IsSuccess ? HumanRecipientMetrics(wikiAfter.Value!.Metrics) : "нет")}"
            }
            // The comparison boundary is appended to the same evidence BEFORE the deciding assertions: on a red
            // run the scope of the comparison and the observed values will still stay on disk.
            .Concat(HumanWikiComparisonBoundary(directWiki.Value!.FlowResult.Metrics, wikiBefore, wikiAfter))
            .ToArray());

        // The DECIDING assertions of the restore are the same three answers BY VALUE, without new training.
        Assert.Equal(orchestrationBodyBefore, orchestrationBodyAfter);
        Assert.Equal(translationBefore.Value!.FinalHumanResult, translationAfter.IsSuccess ? translationAfter.Value!.FinalHumanResult : null);
        Assert.Equal(wikiBefore.Value!.FinalHumanResult, wikiAfter.IsSuccess ? wikiAfter.Value!.FinalHumanResult : null);

        // Supporting assertions: the three passes of the restored composition really succeeded.
        Assert.True(orchestrationAfter.IsSuccess, $"восстановленный состав не доставил задачу получателю оркестрации: {orchestrationAfter.ErrorCode} {orchestrationAfter.ErrorMessage}");
        Assert.True(translationAfter.IsSuccess, $"восстановленный состав не доставил задачу переводческому получателю: {translationAfter.ErrorCode} {translationAfter.ErrorMessage}");
        Assert.True(wikiAfter.IsSuccess, $"восстановленный состав не доставил задачу Wiki-получателю: {wikiAfter.ErrorCode} {wikiAfter.ErrorMessage}");

        // The restored memory told the same three topics apart in the same way as before the restore.
        AssertTopicRouting(orchestrationAfter, LearnedDomainTargetCatalog.OrchestrationFlowRef, LearnedDomainTargetCatalog.OrchestrationBindingId, LearnedDomainTargetCatalog.OrchestrationDomainTag, SelectorPairId, OrchestrationExamTaskInput);
        AssertTopicRouting(translationAfter, LearnedDomainTargetCatalog.TranslationFlowRef, LearnedDomainTargetCatalog.TranslationBindingId, LearnedDomainTargetCatalog.TranslationDomainTag, TranslationSelectorPairId, translationTaskInput);
        AssertTopicRouting(wikiAfter, LearnedDomainTargetCatalog.WikiFlowRef, LearnedDomainTargetCatalog.WikiBindingId, LearnedDomainTargetCatalog.WikiDomainTag, WikiSelectorPairId, WikiTaskInput);

        // And after the restore each request reached exactly its own recipient.
        Assert.Equal(new SharedCompositionCallCounts(1, 1, 0, 0, 0, 0), countsAfterOrchestrationAfter);
        Assert.Equal(new SharedCompositionCallCounts(1, 1, 1, 1, 0, 0), countsAfterTranslationAfter);
        Assert.Equal(new SharedCompositionCallCounts(1, 1, 1, 1, 1, 1), countsAfterWikiAfter);

        // The recipients' own metrics and evidence arrived through the restored composition as well.
        AssertRecipientOwnMetricsCarried(directOrchestration.Value!.FlowResult.Metrics, orchestrationAfter);
        AssertRecipientOwnMetricsCarried(directTranslation.Value!.FlowResult.Metrics, translationAfter);
        AssertWikiOwnMetricsCarried(directWiki.Value!.FlowResult.Metrics, wikiAfter);
        Assert.Equal(directTranslation.Value!.FlowResult.EvidenceIds, translationAfter.Value!.EvidenceIds);
        Assert.Equal(directWiki.Value!.FlowResult.EvidenceIds, wikiAfter.Value!.EvidenceIds);

        // The set of keys of the Wiki own metrics is identical in all three reads, and the three volatile
        // measurements are present in each as a number not less than zero. This catches the loss of a key, which
        // a comparison of values within one read would miss: a key that disappeared would simply drop out of
        // the computed list.
        AssertWikiMetricKeySetAndVolatileShape(directWiki.Value!.FlowResult.Metrics, wikiBefore, wikiAfter);

        // The real product unit of the routing decision answers this wording with
        // "no route": a positive admission does not exist, and the target training run is forbidden.
        //
        // The boundary of this assertion has to be named honestly. It is read by a side probe OUTSIDE the composition:
        // the admission reading helper creates ITS OWN new empty untrained unit, which the composition
        // cannot influence by construction. Therefore its two reads are identically constant, and about
        // "six passes of the shared composition" they prove nothing: the former wording "and after
        // six passes of the shared composition" was stronger than the proof and is removed here.
        //
        // That the narrow entry of the Wiki training composition accepts an already made decision and does not recompute
        // the topic anew is proven SEPARATELY, by the previous, already published part of this same card
        // (commit 64cbf5c29ba, the check of the training composition's refusal on an already made decision).
        Assert.NotNull(admissionBefore);
        Assert.NotNull(admissionAfter);
        Assert.False(admissionBefore!.CanStartTargetRunner);
        Assert.False(admissionAfter!.CanStartTargetRunner);
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NoRoute, admissionBefore!.DecisionStatus);
        Assert.Equal(admissionBefore!.DecisionStatus, admissionAfter!.DecisionStatus);
        Assert.Contains(WikiRoutingSnapshotMissingWarning, admissionAfter!.Warnings);

        // A human panel of the run for reading by eye.
        _output.WriteLine("ПАНЕЛЬ шестой части — ОДНА память трёх тем и ОДИН состав трёх получателей:");
        _output.WriteLine($"  уроков в одной памяти выбора темы: {selector.TrainedPairIds.Count} ({string.Join(", ", selector.TrainedPairIds.Order(StringComparer.Ordinal))})");
        _output.WriteLine($"  тема оркестрации: «{OrchestrationExamPrompt}» -> {LearnedDomainTargetCatalog.OrchestrationFlowRef}; тело «{orchestrationBodyAfter}»");
        _output.WriteLine($"  тема перевода: «{TranslationExamPrompt}» -> {LearnedDomainTargetCatalog.TranslationFlowRef}; ответ «{translationAfter.Value!.FinalHumanResult}»");
        _output.WriteLine($"  тема Wiki: «{WikiExamPrompt}» -> {LearnedDomainTargetCatalog.WikiFlowRef}; ответ «{wikiAfter.Value!.FinalHumanResult}»");
        _output.WriteLine($"  счётчики до восстановления: {HumanCallCounts(countsAfterWikiBefore)}");
        _output.WriteLine($"  счётчики после восстановления: {HumanCallCounts(countsAfterWikiAfter)}");
        _output.WriteLine($"  вызовов обучения после восстановления: память выбора темы {restoredSelector.TrainOrchestrationBatchCallCount}, получатель оркестрации {restoredOrchestrationRecipient.TrainOrchestrationBatchCallCount}");
        _output.WriteLine($"  допуск Wiki к обучению: {admissionBefore!.DecisionStatus} -> {admissionAfter!.DecisionStatus}, целевой учебный прогон запрещён");

        // The comparison boundary of the Wiki own metrics is printed to the panel as separate lines: without it
        // a reader of the evidence would not tell a comparison of sixteen metrics from a comparison of eight, and the proof
        // would remain unreadable on exactly the question that this edit closes.
        foreach (var boundaryLine in HumanWikiComparisonBoundary(directWiki.Value!.FlowResult.Metrics, wikiBefore, wikiAfter))
            _output.WriteLine(boundaryLine);
    }

    // ── auxiliary parts of the sixth check ──────────────────────────────────────

    // The call counters of the three recipients of one composition, taken at one moment. The record is needed so that
    // a red result shows ALL six observed numbers at once and does not fail on the first of them.
    private sealed record SharedCompositionCallCounts(
        int OrchestrationGetOrchestrator,
        int OrchestrationRun,
        int TranslationGetOrchestrator,
        int TranslationRun,
        int WikiGetOrchestrator,
        int WikiRun);

    // One composition of part six: the assistant and three call counters, one per recipient.
    private sealed record SharedComposition(
        LogicalOrchestratorAssistant Assistant,
        CallCountingRecipient Orchestration,
        CallCountingTranslationRecipient Translation,
        CallCountingDomainRecipient Wiki);

    // The harness directory of part six; created if absent. The accepted harnesses of the first five
    // parts lie next to it in their own directories and are not touched here.
    private static string SharedCompositionFixtureDirectory(string repositoryRoot)
    {
        // The path lies inside the harness directory of this work, as a separate folder of part six.
        var path = Path.Combine(repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", SharedCompositionFixtureFolder);

        // The directory is created once; an existing one is not overwritten.
        Directory.CreateDirectory(path);
        return path;
    }

    // The checkpoint path of the ONE shared topic choice memory.
    private static string SharedSelectorCheckpointPath(string fixtureDirectory)
        // The file name distinguishes the shared three-topic memory from the three former single-topic ones.
        => Path.Combine(fixtureDirectory, "shared-selector.checkpoint.json");

    // ONE topic choice memory for THREE FORMER lessons. A compatible saved state
    // is reused; if it is absent, there is ONE minimal preparation: three calls of the real
    // product training, each with ONE lesson and its own training batch identifier, into ONE
    // and the same memory, then a real save. Not a single new lesson is invented here.
    private static async Task<OrchestrationPlanMachine> PrepareSharedSelectorAsync(string fixtureDirectory)
    {
        // The three former lessons in the order in which the transfer card lists them.
        var lessons = new[] { TranslationSelectorLesson(), WikiSelectorLesson(), SelectorLesson() };

        // The identifiers of these three lessons, by which a compatible saved state is recognised.
        var expectedPairIds = lessons.Select(lesson => lesson.PairId).Order(StringComparer.Ordinal).ToArray();

        // The path of the saved state of the shared memory.
        var checkpointPath = SharedSelectorCheckpointPath(fixtureDirectory);

        // First an attempt to restore: there is no need to train the same thing anew.
        if (File.Exists(checkpointPath))
        {
            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(checkpointPath);

            // The state is accepted only when it holds exactly these three lessons, no more and no less.
            if (loaded.IsSuccess &&
                loaded.Value!.Machine.TrainedPairIds.Count == expectedPairIds.Length &&
                expectedPairIds.SequenceEqual(loaded.Value!.Machine.TrainedPairIds.Order(StringComparer.Ordinal), StringComparer.Ordinal))
            {
                return loaded.Value!.Machine;
            }
        }

        // The file does not exist or is incompatible: ONE minimal preparation of the three former lessons.
        var machine = new OrchestrationPlanMachine();

        // Each lesson is fed by a separate training call with the batch identifier from the card.
        foreach (var lesson in lessons)
        {
            // Real product training with one batch of one lesson.
            var trained = await machine.TrainOrchestrationBatchAsync(
                new OrchestrationTrainingBatch($"FIX-E2E/{lesson.PairId}", new[] { lesson }));

            // A training refusal is visible by its named reason, not by a general "it did not work".
            Assert.True(trained.IsSuccess, $"{lesson.PairId}: {trained.ErrorCode} {trained.ErrorMessage}");

            // The lesson is really learned by the first mode, not silently accepted.
            Assert.Equal(1, trained.Value!.Mode1RowsTrained);
        }

        // The preparation is minimal: exactly three training calls, not a single extra one.
        Assert.Equal(lessons.Length, machine.TrainOrchestrationBatchCallCount);

        // The state is saved for reuse by the following runs.
        var saved = await machine.SaveCheckpointAsync(checkpointPath);
        Assert.True(saved.IsSuccess, $"сохранение общей оснастки не удалось: {saved.ErrorCode} {saved.ErrorMessage}");
        return machine;
    }

    // The regular restore of the shared topic choice memory: ONLY a load from disk. There is deliberately no "train
    // if it did not work" branch here: otherwise "there was no new training" would become a promise.
    private static async Task<OrchestrationPlanMachine> LoadSharedSelectorAsync(string fixtureDirectory)
    {
        // The path of the saved state of the shared memory.
        var checkpointPath = SharedSelectorCheckpointPath(fixtureDirectory);

        // A real product load of the state from disk.
        var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(checkpointPath);

        // A load refusal is an unusable check environment, and it is visible by its named reason.
        Assert.True(loaded.IsSuccess, $"загрузка общей памяти выбора темы не удалась: {loaded.ErrorCode} {loaded.ErrorMessage}");
        return loaded.Value!.Machine;
    }

    // The regular restore of the orchestration topic recipient: ONLY a load of the accepted
    // checkpoint of the first connection. The file is read and NOT overwritten.
    private static async Task<OrchestrationPlanMachine> LoadOrchestrationRecipientFromCheckpointAsync(string repositoryRoot)
    {
        // The path of the accepted checkpoint of the first connection.
        var checkpointPath = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection", "recipient.checkpoint.json");

        // A real product load of the state from disk.
        var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(checkpointPath);

        // A load refusal is an unusable check environment, and it is visible by its named reason.
        Assert.True(loaded.IsSuccess, $"загрузка принятого получателя оркестрации не удалась: {loaded.ErrorCode} {loaded.ErrorMessage}");

        // Only a state with exactly the same single lesson as in the first connection is accepted.
        Assert.Equal(new[] { RecipientPairId }, loaded.Value!.Machine.TrainedPairIds.Order(StringComparer.Ordinal).ToArray());
        return loaded.Value!.Machine;
    }

    // The regular restore of the translation recipient: ONLY a load of the accepted
    // checkpoint of part two. There is no training on this path in any branch.
    private static async Task<TranslationMachine> LoadTranslationRecipientFromCheckpointAsync(string repositoryRoot)
    {
        // The path of the accepted checkpoint of part two.
        var checkpointPath = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient", "translation.checkpoint.json");

        // A real product load of the state from disk.
        var loaded = await TranslationMachine.LoadCheckpointAsync(checkpointPath);

        // A load refusal is an unusable check environment, and it is visible by its named reason.
        Assert.True(loaded.IsSuccess, $"загрузка принятого переводческого получателя не удалась: {loaded.ErrorCode} {loaded.ErrorMessage}");

        // An empty state carries no learning, and comparing two empty answers would be dishonest.
        Assert.True(loaded.Value!.Machine.CurrentStateVersion > 0, "восстановленное состояние переводчика пустое");
        return loaded.Value!.Machine;
    }

    // Assembling ONE composition from one topic choice memory and three real recipients. The server
    // catalog is taken with three rows; all three recipients are real and wrapped only in counters.
    private static SharedComposition BuildSharedComposition(
        OrchestrationPlanMachine selector,
        OrchestrationPlanMachine orchestrationRecipient,
        TranslationMachine translationRecipient,
        ProjectLocalWikiOrchestrator wikiOrchestrator)
    {
        // The server catalog of three rows: orchestration, translation and Wiki.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationTranslationAndWikiConnection();

        // The call counter of the orchestration recipient.
        var countingOrchestration = new CallCountingRecipient(orchestrationRecipient);

        // The call counter of the translation recipient.
        var countingTranslation = new CallCountingTranslationRecipient(translationRecipient);

        // The call counter of the Wiki recipient on top of the product adapter of the orchestrator.
        var countingWiki = new CallCountingDomainRecipient(AdaptOrchestratorRecipient(wikiOrchestrator));

        // The composition is assembled by ONE call of the product entry with three registrations.
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            new E2ENullSessionStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.OrchestrationBindingId,
                    LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingOrchestration)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    AdaptRecipient(countingTranslation)),
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.WikiBindingId,
                    LearnedDomainTargetCatalog.WikiDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    countingWiki)
            });

        // An unusable composition is visible at once by its named reason.
        Assert.True(assistant.IsSuccess, $"общий состав шестой части не собрался: {assistant.ErrorCode} {assistant.ErrorMessage}");

        // The catalog really knows three different rows: this is a fact of the composition, not a word in the name.
        Assert.Equal(3, catalog.Count);
        return new SharedComposition(assistant.Value!, countingOrchestration, countingTranslation, countingWiki);
    }

    // A snapshot of all six counters of the composition at one moment.
    private static SharedCompositionCallCounts ReadSharedCompositionCallCounts(SharedComposition composition)
        // The order of the fields is fixed: orchestration, translation, Wiki, the same as in the catalog.
        => new(
            composition.Orchestration.GetOrchestratorCallCount,
            composition.Orchestration.RunCallCount,
            composition.Translation.GetOrchestratorCallCount,
            composition.Translation.RunCallCount,
            composition.Wiki.GetOrchestratorCallCount,
            composition.Wiki.RunCallCount);

    // The human record of the counter snapshot for the evidence and the run panel.
    private static string HumanCallCounts(SharedCompositionCallCounts counts)
        // Each recipient has its own pair of numbers: the orchestrator handout and the run.
        => $"оркестрация {counts.OrchestrationGetOrchestrator}/{counts.OrchestrationRun}, " +
           $"перевод {counts.TranslationGetOrchestrator}/{counts.TranslationRun}, " +
           $"Wiki {counts.WikiGetOrchestrator}/{counts.WikiRun} (выдача оркестратора/запуск)";

    // The recipient's own metrics WITHOUT the eight container keys. The carry-over is compared precisely on
    // them: on keys of the same name the server layer wins legitimately.
    private static IReadOnlyDictionary<string, string> CarriedRecipientMetrics(
        IReadOnlyDictionary<string, string>? recipientMetrics)
        // An absent dictionary is "no own metrics", not an exception.
        => (recipientMetrics ?? new Dictionary<string, string>(StringComparer.Ordinal))
            .Where(pair => !ContainerOwnedMetricKeys.Contains(pair.Key, StringComparer.Ordinal))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    // ALL the own metrics of the recipient as one readable string, in the order of keys. It is needed so that
    // the observed values of each read go into the evidence BEFORE the deciding assertions: it is precisely by
    // them that the stability of a key is classified, not by reasoning about which key "must" be
    // constant. The container keys of the composition are not shown here: they do not belong to the recipient.
    private static string HumanRecipientMetrics(IReadOnlyDictionary<string, string>? recipientMetrics)
    {
        // The list is taken by the same subtraction of container keys by which the comparison goes too.
        var native = CarriedRecipientMetrics(recipientMetrics);

        // An empty list is also an observation, and it is visible in the evidence as is.
        return native.Count == 0
            ? "нет родных показаний"
            : $"{native.Count} шт.: " + string.Join(
                "; ",
                native
                    .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => $"{pair.Key}={pair.Value}"));
    }

    // One topic: the route reference, the binding and the topic came from the catalog, the pair from the chosen lesson,
    // the task content is delivered verbatim. A shared check is needed so that all six passes
    // read the same places, not six different ones.
    private static void AssertTopicRouting(
        OperationResult<LogicalAssistantRunResult> run,
        string expectedFlowRef,
        string expectedBindingId,
        string expectedDomainTag,
        string expectedPairId,
        string expectedTaskInput)
    {
        // The learned route reference: the memory chose it, not the caller.
        Assert.Equal(expectedFlowRef, ReadMetric(run, LearnedPromptDomainDispatchFlow.FlowRefMetricKey));

        // The handler binding: the server catalog assigned it.
        Assert.Equal(expectedBindingId, ReadMetric(run, LearnedPromptDomainDispatchFlow.BindingIdMetricKey));

        // The handler topic: the server catalog assigned it too.
        Assert.Equal(expectedDomainTag, ReadMetric(run, LearnedPromptDomainDispatchFlow.DomainTagMetricKey));

        // The chosen lesson: the main witness that ONE memory told three topics apart.
        Assert.Equal(expectedPairId, ReadMetric(run, LearnedPromptDomainDispatchFlow.PairIdMetricKey));

        // Delivery is checked by the task content passed verbatim, not by "success".
        Assert.Equal(expectedTaskInput, ReadMetric(run, LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey));
    }

    // The recipient's own metrics reached the answer of the shared composition with their ACTUAL values.
    private static void AssertRecipientOwnMetricsCarried(
        IReadOnlyDictionary<string, string>? recipientMetrics,
        OperationResult<LogicalAssistantRunResult> run)
    {
        // Only the non-conflicting own keys of the recipient are compared.
        var carried = CarriedRecipientMetrics(recipientMetrics);

        // Comparing an empty list is pointless: the equality would prove nothing.
        Assert.NotEmpty(carried);

        // Each own metric stands in the composition's answer with its value.
        Assert.All(carried, pair => Assert.Equal(pair.Value, ReadMetric(run, pair.Key)));
    }

    // Human lines about the BOUNDARY of the comparison of the Wiki own metrics: how many metrics came in
    // each of the three reads, whether the set of keys matched, what is excluded and by which observation,
    // how many are compared by value and how many are excluded in fact against the declared number.
    //
    // Why this is printed and not implied: a reader of the evidence must be able to tell a comparison
    // of sixteen metrics from a comparison of eight without reading the source of the check. The opacity of precisely
    // this boundary was the original defect: the assertion kept silent about what it does not check.
    // This is OUTPUT, not an assertion: the assertions stand separately and above.
    private static IReadOnlyList<string> HumanWikiComparisonBoundary(
        IReadOnlyDictionary<string, string>? directMetrics,
        OperationResult<LogicalAssistantRunResult> beforeRun,
        OperationResult<LogicalAssistantRunResult> afterRun)
    {
        // The three reads by the same expressions by which the assertions above compare them.
        var direct = CarriedRecipientMetrics(directMetrics);
        var before = CarriedRecipientMetrics(beforeRun.IsSuccess ? beforeRun.Value!.Metrics : null);
        var after = CarriedRecipientMetrics(afterRun.IsSuccess ? afterRun.Value!.Metrics : null);

        // The set of keys is considered matching only when all three lists are fully equal.
        var directKeys = direct.Keys.Order(StringComparer.Ordinal).ToArray();
        var keySetsMatch =
            directKeys.SequenceEqual(before.Keys.Order(StringComparer.Ordinal), StringComparer.Ordinal)
            && directKeys.SequenceEqual(after.Keys.Order(StringComparer.Ordinal), StringComparer.Ordinal);

        // The compared list is the same computation as in the assertion. The numbers of this panel are computed
        // twice per run: once for the evidence of the observation, once for the output of the run. These are two
        // independent calls over ALREADY read metric dictionaries, they do not call the recipient
        // again, so there can be no divergence between the two printouts.
        var comparable = ComparableWikiMetrics(directMetrics);

        // The actually excluded keys are exactly the set whose equality to the declared
        // list is asserted in the comparison. It is printed so that the reader sees the number that the
        // assertion holds. A counter of "unaccounted" ones is deliberately not here: it would be a constant
        // zero by construction and would read as a measurement, which it is not.
        var actuallyExcluded = direct.Keys
            .Where(key => !comparable.ContainsKey(key))
            .Order(StringComparer.Ordinal)
            .ToArray();

        // The container keys of the composition among the recipient's own metrics: their absence is also
        // an observation, and it is printed, not considered self-evident.
        var containerSeen = (directMetrics ?? new Dictionary<string, string>(StringComparer.Ordinal))
            .Keys
            .Where(key => ContainerOwnedMetricKeys.Contains(key, StringComparer.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        // The first lines of the boundary: the sizes of the three reads, the match of the key set and the container keys.
        var lines = new List<string>
        {
            $"  граница сверки родных показаний Wiki: фактических показаний — прямое чтение {direct.Count}, состав до восстановления {before.Count}, состав после восстановления {after.Count}; состав ключей во всех трёх чтениях {(keySetsMatch ? "СОВПАЛ" : "РАЗОШЁЛСЯ")}",
            $"  исключено как контейнерные ключи состава: {containerSeen.Length} из {ContainerOwnedMetricKeys.Length} возможных — {(containerSeen.Length == 0 ? "ни одного: ни одно имя показаний получателя не встречается в явном списке восьми контейнерных ключей, поэтому вычитание контейнерных ничего у него не отнимает; вычитание идёт по этому списку, а не по приставке «learned_domain_», которую все восемь сегодня несут" : string.Join(", ", containerSeen))}",
            $"  исключено как изменчивые: {WikiVolatileMetrics.Length}; по каждому ниже напечатаны наблюдённые значения всех трёх чтений"
        };

        // For each volatile key ALL three observed values and the number of distinct ones are printed.
        // Precisely the printed different values make the exclusion proven by OBSERVATION, not by
        // declaration. If there turns out to be only one distinct value, the exclusion must be reconsidered, and
        // in the panel this will be visible at once.
        foreach (var (key, reason) in WikiVolatileMetrics)
        {
            // The values are taken from the same three reads; the absence of a metric is printed as "нет" (none).
            var directValue = ReadFlowMetric(direct, key) ?? "нет";
            var beforeValue = ReadFlowMetric(before, key) ?? "нет";
            var afterValue = ReadFlowMetric(after, key) ?? "нет";

            // The number of distinct values is the very measure of the proven volatility of a key.
            var distinctCount = new[] { directValue, beforeValue, afterValue }
                .Distinct(StringComparer.Ordinal)
                .Count();

            // The human verdict on a key: volatility is observed, or a reconsideration is required.
            var verdict = distinctCount > 1
                ? "изменчивость НАБЛЮДЕНА"
                : "ВНИМАНИЕ: все три значения совпали, исключение надо пересмотреть";

            lines.Add($"    {key}: прямое {directValue} · до восстановления {beforeValue} · после восстановления {afterValue}; различных значений {distinctCount} — {verdict}; причина: {reason}");
        }

        // The summary of the boundary: how many are compared by value and how many are excluded in fact. The completeness of the breakdown
        // is not measured here but named as a consequence: it is held by the assertion that the
        // actually excluded keys equal the declared list of volatile ones.
        lines.Add($"  сверено по значению: {comparable.Count} показаний; исключено фактически {actuallyExcluded.Length}, объявлено {WikiVolatileMetrics.Length} — равенство этих двух множеств утверждается сверкой, и из него следует, что каждое фактическое показание либо сверено по значению, либо входит ровно в объявленные изменчивые");
        return lines;
    }

    // The own metrics of the Wiki recipient that MUST arrive through the composition with their values:
    // the ACTUAL keys of the recipient minus the container keys of the composition minus those proven volatile.
    // The list is computed at run time, not enumerated by literals: tomorrow's new product
    // metric will come under the comparison by itself and will not silently remain without it.
    private static IReadOnlyDictionary<string, string> ComparableWikiMetrics(
        IReadOnlyDictionary<string, string>? recipientMetrics)
        // The subtraction goes from the actual keys of the recipient, already cleared of the container ones.
        => CarriedRecipientMetrics(recipientMetrics)
            .Where(pair => !WikiVolatileMetricKeys.Contains(pair.Key, StringComparer.Ordinal))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

    // The own metrics of the Wiki recipient reached the answer of the shared composition with their ACTUAL
    // values, by the same deny list standard by which the orchestration recipient and the
    // translation recipient are compared. The former edition compared an allow list of eight keys but
    // declared three excluded: eight metrics silently remained without comparison, and the loss of any of
    // them would have gone unnoticed. Here the compared list is computed, not enumerated.
    private static void AssertWikiOwnMetricsCarried(
        IReadOnlyDictionary<string, string>? recipientMetrics,
        OperationResult<LogicalAssistantRunResult> run)
    {
        // The actual own metrics of the recipient without the container keys of the composition.
        var native = CarriedRecipientMetrics(recipientMetrics);

        // The compared list: the same actual keys minus those proven volatile.
        var comparable = ComparableWikiMetrics(recipientMetrics);

        // Comparing an empty list is pointless: the equality would prove nothing.
        Assert.NotEmpty(comparable);

        // THE DECLARED EQUALS THE ACTUAL, and this same assertion holds the completeness of the breakdown.
        //
        // The comparison goes against the ACTUALLY excluded keys, not against the length of the declared list:
        // otherwise declaring a non-existent key volatile would become a way to quietly take
        // anything out of the comparison after the fact. Such a declaration will make this list shorter than
        // the declared one, and the assertion will turn red.
        //
        // THE COMPLETENESS OF THE BREAKDOWN is a structural CONSEQUENCE of two working assertions, not a separate
        // check. The compared list by construction equals the actual keys minus the volatile ones, and
        // each of its values is compared by the assertion below. The actually excluded set is
        // exactly the actual keys that fell into the declared list, and it is asserted
        // equal to the WHOLE declared list right here. Hence any actual metric either
        // is compared by value or is exactly among the declared volatile ones: there is no third
        // state. A metric cannot be skipped silently: it can only be declared volatile, and this
        // is visible in the list, in the origin file and in the boundary panel.
        //
        // There is deliberately NO separate assertion "zero unaccounted" here. The former edition contained such
        // an assertion, but its list was empty for any input: the first filter left
        // only the volatile keys, the second threw them all out. It could not fail and at the same time
        // promised a guard that it did not keep: the same defect of divergence between the declared and
        // the actual that this check closes. It was removed as a false guard.
        var actuallyExcluded = native.Keys
            .Where(key => !comparable.ContainsKey(key))
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            WikiVolatileMetricKeys.Order(StringComparer.Ordinal).ToArray(),
            actuallyExcluded);

        // Each compared own metric stands in the composition's answer with its value.
        Assert.All(comparable, pair => Assert.Equal(pair.Value, ReadMetric(run, pair.Key)));
    }

    // The set of keys of the Wiki own metrics is identical in all THREE reads, and the three keys proven
    // volatile are still checked, for presence and for numeric form.
    //
    // Why the equality of sets: the completeness of the breakdown within one read would not have caught a key that
    // disappeared. It would have dropped out of the computed compared list as well, and the assertion would have stayed green on
    // an empty place. The loss can be caught only by comparing the set of keys between the reads.
    //
    // Why the numeric check of the volatile ones: an exclusion from the comparison BY VALUE is not an exclusion from
    // the check altogether. Otherwise the processor consumption could arrive empty or non-numeric, and the test would not
    // notice it: the same silent blindness, only moved into the list of exclusions.
    private static void AssertWikiMetricKeySetAndVolatileShape(
        IReadOnlyDictionary<string, string>? directMetrics,
        OperationResult<LogicalAssistantRunResult> beforeRun,
        OperationResult<LogicalAssistantRunResult> afterRun)
    {
        // Three reads with human names: a red result is named by them too.
        var readings = new (string Name, IReadOnlyDictionary<string, string> Metrics)[]
        {
            ("прямое чтение настоящего дирижёра", CarriedRecipientMetrics(directMetrics)),
            ("ответ состава до восстановления", CarriedRecipientMetrics(beforeRun.IsSuccess ? beforeRun.Value!.Metrics : null)),
            ("ответ состава после восстановления", CarriedRecipientMetrics(afterRun.IsSuccess ? afterRun.Value!.Metrics : null))
        };

        // The set of keys of the first read is the model for the other two. Therefore the first iteration of the loop
        // below compares the model with itself and is trivially true for the set of keys; the loop still
        // goes over all THREE reads, because the checks of the volatile keys, presence and numeric
        // form, must cover the direct read too, not only the two answers of the composition.
        var expectedKeys = readings[0].Metrics.Keys.Order(StringComparer.Ordinal).ToArray();

        // Comparing an empty set is pointless: the equality of two empty ones would prove nothing.
        Assert.NotEmpty(expectedKeys);

        foreach (var reading in readings)
        {
            // The set of keys matched: not a single metric disappeared and not a single one appeared.
            Assert.Equal(expectedKeys, reading.Metrics.Keys.Order(StringComparer.Ordinal).ToArray());

            // Each key declared volatile is checked here too, not only excluded.
            foreach (var volatileKey in WikiVolatileMetricKeys)
            {
                // Presence in EVERY read: what was excluded is the comparison of values, not the key itself.
                Assert.True(
                    reading.Metrics.ContainsKey(volatileKey),
                    $"{reading.Name}: изменчивого родного показания «{volatileKey}» нет вовсе");

                // Numeric form: an empty, non-numeric or negative measurement is a breakage, not
                // a legitimate volatility, and a red result must name the actual value.
                var measuredText = reading.Metrics[volatileKey];
                Assert.True(
                    double.TryParse(measuredText, NumberStyles.Float, CultureInfo.InvariantCulture, out var measured) && measured >= 0,
                    $"{reading.Name}: изменчивое родное показание «{volatileKey}» не разбирается как число не меньше нуля; фактически «{measuredText}»");
            }
        }
    }

    // A direct read of the FULL result of the orchestration recipient in the same way in which the product
    // calls it: the scenario is the binding from the catalog, the task content is the user input.
    private static async Task<OperationResult<LogicalOrchestratorResult>> ReadOrchestrationResultAsync(
        OrchestrationPlanMachine machine,
        string taskInput)
    {
        // The orchestrator is taken from the machine itself: it has no other entry.
        var orchestrator = await machine.GetOrchestratorAsync();

        // A refusal to hand out the orchestrator is carried over as is, with its named reason.
        if (!orchestrator.IsSuccess)
            return orchestrator.MapError<LogicalOrchestratorResult>();

        // An empty orchestrator on success is an unusable check environment, not a working path.
        if (orchestrator.Value is null)
            return OperationResult<LogicalOrchestratorResult>.Fail("Получатель не дал оркестратора.", "RECIPIENT_ORCHESTRATOR_REQUIRED");

        // The request is assembled the same way the connection consumer assembles it.
        var request = new LogicalOrchestratorRequest(
            "fbe-e2e-shared-orchestration-direct-read",
            LearnedDomainTargetCatalog.OrchestrationBindingId,
            taskInput,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>(StringComparer.Ordinal));

        // The single direct call of the real recipient; the result is given out in full.
        return await orchestrator.Value!.RunAsync(request);
    }

    // The origin of the part six harness: the simulation mark, the three former lessons of one memory and
    // the actual facts about the three real recipients.
    private static async Task WriteSharedCompositionProvenanceAsync(
        string fixtureDirectory,
        OrchestrationPlanMachine selector,
        int evidenceRecordCount)
    {
        // The record is assembled from the actual values, not from the expectations of the check.
        var provenance = new
        {
            mark = FixtureSimulationMark,
            purpose = "Шестая часть: ОДНА память выбора темы на три прежних урока и ОДИН состав трёх настоящих получателей, до и после штатного восстановления.",
            honest_boundary = "Это проверка переноса доставки и восстановления, а не новая оценка обобщения. Новых уроков, новых получателей и новых наборов данных здесь нет; три урока — прежние.",
            shared_selector = new
            {
                lesson_pair_ids = selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray(),
                train_calls_in_minimal_preparation = 3,
                source_checkpoint_id = selector.LearnedDomainSourceCheckpointId,
                mode1_grounding_knn_size = selector.Mode1FlowGroundingKnnSize,
                mode1_grounding_weights_size = selector.Mode1FlowGroundingWeightsSize,
                exam_prompts_not_in_train = new[] { OrchestrationExamPrompt, TranslationExamPrompt, WikiExamPrompt }
            },
            recipients = new
            {
                orchestration = new
                {
                    restored_from = "Tests/Fixtures/ExperimentFixes/v1/E2E/first-connection/recipient.checkpoint.json",
                    lesson_pair_id = RecipientPairId,
                    task_input = OrchestrationExamTaskInput,
                    own_evidence_ids_expected = 0
                },
                translation = new
                {
                    restored_from = "Tests/Fixtures/ExperimentFixes/v1/E2E/translation-recipient/translation.checkpoint.json",
                    lesson_row_ids = new[] { TranslationRowOneId, TranslationRowTwoId },
                    metadata = new { source_language = TranslationSourceLanguage, target_language = TranslationTargetLanguage, topic_domain = TranslationTopicDomain }
                },
                wiki = new
                {
                    instance_type = typeof(ProjectLocalWikiOrchestrator).FullName,
                    restored_from = "пересборка из настоящего указателя улик .xiigen/wiki-domain; состояния на диске этот получатель не держит",
                    project_id = WikiProjectId,
                    evidence_record_count = evidenceRecordCount,
                    task_input = WikiTaskInput,
                    training_admission_expectation = "deferred_no_route_without_trained_snapshot"
                }
            },
            restore = new
            {
                selector = "save plus fresh load",
                orchestration_and_translation = "load only; обучающей ветви в этом пути нет",
                wiki = "новый экземпляр из того же настоящего указателя улик",
                new_training_expected = 0
            },
            // The declared boundary of the comparison of the Wiki own metrics. The LIST of exclusions and their COUNT
            // are computed from the same single array by which the actual comparison goes,
            // so they cannot diverge from the code. The TEXT OF THE RULE below is a handwritten description
            // checked by a human: it is not mechanically linked to the code and may become outdated on a future edit
            // of the filter. By construction only inclusion follows; the EQUALITY of the declared
            // to the actually excluded is held by the assertion of the comparison, which is named in a separate field.
            wiki_metrics_comparison = new
            {
                rule = "сверяются ВСЕ фактические родные показания получателя, кроме контейнерных ключей состава и кроме перечисленных ниже изменчивых; контейнерные вычитаются по явному списку восьми ключей ContainerOwnedMetricKeys, сегодня все они несут приставку learned_domain_, но вычитание идёт по списку, а не по приставке, поэтому девятый ключ с той же приставкой вычтен не будет; перечень сверяемых ключей вычисляется во время прогона, а не перечислен литералами",
                declared_versus_actual_relation = "по построению следует только вложение фактически исключённых в объявленный перечень; равенство двух множеств утверждается сверкой и доказано красным контролем с выдуманным изменчивым ключом",
                comparable_key_list_is_computed_at_run_time = true,
                every_actual_key_is_accounted_for = "структурная гарантия, не отдельная проверка: сверяемый перечень по построению равен фактическим ключам минус объявленные изменчивые, а множество фактически исключённых ключей утверждается РАВНЫМ всему объявленному перечню; отсюда каждое фактическое показание либо сверено по значению, либо входит ровно в объявленные изменчивые, и молча пропустить показание нельзя",
                assertion_that_holds_the_guarantee = "равенство фактически исключённых ключей объявленному перечню изменчивых внутри AssertWikiOwnMetricsCarried (Assert.Equal по WikiVolatileMetricKeys против actuallyExcluded)",
                key_set_equality_across_readings = "состав ключей сверяется между тремя чтениями: прямое чтение дирижёра, ответ состава до восстановления, ответ состава после восстановления",
                volatile_keys_still_checked = "каждый изменчивый ключ обязан присутствовать во всех трёх чтениях и разбираться как число не меньше нуля",
                unstable_metrics_excluded_from_comparison = WikiVolatileMetrics
                    .Select(metric => new { key = metric.Key, reason = metric.Reason })
                    .ToArray(),
                unstable_metrics_excluded_count = WikiVolatileMetrics.Length
            }
        };

        // The text is written without extra escaping, so that a human can read it.
        var json = JsonSerializer.Serialize(provenance, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        // A record with the line breaks accepted for the evidence of this repository.
        await File.WriteAllTextAsync(
            Path.Combine(fixtureDirectory, "provenance.json"),
            json.Replace("\r\n", "\n") + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // The evidence of the observation of part six, of the shared composition and the restore, is written to its own directory
    // of the work attempt in the same way: separate parts do not erase each other's evidence.
    private static void AppendSharedCompositionObservation(string repositoryRoot, string title, IReadOnlyList<string> lines)
        // The evidence directory of the thirteenth attempt of the work; the first twelve are not touched.
        => AppendObservationBlock(
            Path.Combine(repositoryRoot, "artifacts", "fbe", "FIX-E2E", "attempt-0013"),
            title,
            lines);

    // Reading one trace metric from ANY metrics dictionary. It is needed so that a red result shows
    // the actual value and does not fail on an absent key or on a refused pass.
    private static string? ReadFlowMetric(IReadOnlyDictionary<string, string>? metrics, string key)
        // An absent dictionary and an absent key are "no value", not an exception.
        => metrics is not null && metrics.TryGetValue(key, out var value) ? value : null;

    // A direct read of the FULL result of the real translator in the same way in which the product
    // calls it. A separate reader is needed because the existing one gives out only the answer string, while
    // this part of the work needs the recipient's own trace metrics and evidence.
    private static async Task<OperationResult<LogicalOrchestratorResult>> ReadTranslationResultAsync(
        TranslationMachine machine,
        string inputText)
    {
        // The orchestrator is taken from the machine itself: it has no other entry.
        var orchestrator = await machine.GetOrchestratorAsync();

        // A refusal to hand out the orchestrator is carried over as is, with its named reason.
        if (!orchestrator.IsSuccess)
            return orchestrator.MapError<LogicalOrchestratorResult>();

        // An empty orchestrator on success is an unusable check environment, not a working path.
        if (orchestrator.Value is null)
            return OperationResult<LogicalOrchestratorResult>.Fail("Получатель не дал оркестратора.", "RECIPIENT_ORCHESTRATOR_REQUIRED");

        // The request is assembled the same way the connection consumer assembles it: the scenario is the binding from
        // the catalog, the text to translate is the task content, the direction is in the task metadata.
        var request = new LogicalOrchestratorRequest(
            "fbe-e2e-translation-full-read",
            LearnedDomainTargetCatalog.TranslationBindingId,
            inputText,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["source_language"] = TranslationSourceLanguage,
                ["target_language"] = TranslationTargetLanguage,
                ["topic_domain"] = TranslationTopicDomain
            });

        // The single direct call of the real translator; the result is given out in full.
        return await orchestrator.Value!.RunAsync(request);
    }

    // ── preparing the harness: reuse instead of repeated training ──────

    // The topic choice memory. If a compatible harness is already saved, it is restored without
    // repeated training; if there is no file, the lesson is given once and the state is saved.
    private static async Task<OrchestrationPlanMachine> PrepareSelectorAsync(string fixtureDirectory)
        => await PrepareMachineAsync(
            Path.Combine(fixtureDirectory, "selector.checkpoint.json"),
            SelectorLesson());

    // The recipient. The same preparation and the same reuse, but its own checkpoint:
    // this is a second, independent memory, not the same state.
    private static async Task<OrchestrationPlanMachine> PrepareRecipientAsync(string fixtureDirectory)
        => await PrepareMachineAsync(
            Path.Combine(fixtureDirectory, "recipient.checkpoint.json"),
            RecipientLesson());

    // The shared preparation of one memory: restore a compatible state or train once.
    private static async Task<OrchestrationPlanMachine> PrepareMachineAsync(
        string checkpointPath,
        OrchestrationTrainingPair lesson)
    {
        // First an attempt to restore: there is no need to train the same thing anew.
        if (File.Exists(checkpointPath))
        {
            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(checkpointPath);

            // A restored state is accepted only when it holds exactly this single lesson.
            if (loaded.IsSuccess &&
                loaded.Value!.Machine.TrainedPairIds.Count == 1 &&
                loaded.Value!.Machine.TrainedPairIds.Contains(lesson.PairId))
            {
                return loaded.Value!.Machine;
            }
        }

        // The file does not exist or is incompatible: one lesson through the real product training.
        var machine = new OrchestrationPlanMachine();
        var trained = await machine.TrainOrchestrationBatchAsync(
            new OrchestrationTrainingBatch($"FIX-E2E/{lesson.PairId}", new[] { lesson }));
        Assert.True(trained.IsSuccess, $"{lesson.PairId}: {trained.ErrorCode} {trained.ErrorMessage}");
        Assert.Equal(1, trained.Value!.Mode1RowsTrained);
        Assert.Equal(1, machine.TrainOrchestrationBatchCallCount);

        // The state is saved for reuse by the following runs.
        var saved = await machine.SaveCheckpointAsync(checkpointPath);
        Assert.True(saved.IsSuccess, $"сохранение оснастки не удалось: {saved.ErrorCode} {saved.ErrorMessage}");
        return machine;
    }

    // The origin of the harness: the simulation mark, two lessons and the actual profiles of the two memories.
    private static async Task WriteProvenanceAsync(
        string fixtureDirectory,
        OrchestrationPlanMachine selector,
        OrchestrationPlanMachine recipient)
    {
        // The record is assembled from the actual values, not from the expectations of the check.
        var provenance = new
        {
            mark = FixtureSimulationMark,
            purpose = "Первое подключение выученного выбора темы к настоящему отдельному получателю.",
            honest_boundary = "Лабораторная размеченная оснастка оркестрации. Это не внешняя генерация и не оценка обобщения.",
            selector = new
            {
                pair_id = SelectorPairId,
                prompt = SelectorPrompt,
                flow_ref = LearnedDomainTargetCatalog.OrchestrationFlowRef,
                chosen_plan_text = SelectorLesson().Chosen.PlanText,
                source_checkpoint_id = selector.LearnedDomainSourceCheckpointId,
                trained_pair_ids = selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray(),
                mode1_grounding_knn_size = selector.Mode1FlowGroundingKnnSize,
                mode1_grounding_weights_size = selector.Mode1FlowGroundingWeightsSize
            },
            recipient = new
            {
                pair_id = RecipientPairId,
                prompt = RecipientTaskInput,
                flow_ref = RecipientFlowRef,
                chosen_plan_text = RecipientExpectedBody,
                source_checkpoint_id = recipient.LearnedDomainSourceCheckpointId,
                trained_pair_ids = recipient.TrainedPairIds.Order(StringComparer.Ordinal).ToArray(),
                mode1_grounding_knn_size = recipient.Mode1FlowGroundingKnnSize,
                mode1_grounding_weights_size = recipient.Mode1FlowGroundingWeightsSize
            },
            catalog = new
            {
                flow_ref = LearnedDomainTargetCatalog.OrchestrationFlowRef,
                domain_tag = LearnedDomainTargetCatalog.OrchestrationDomainTag,
                binding_id = LearnedDomainTargetCatalog.OrchestrationBindingId
            }
        };

        // The text is written without extra escaping, so that a human can read it.
        var json = JsonSerializer.Serialize(provenance, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        // A record with the line breaks accepted for the evidence of this repository.
        await File.WriteAllTextAsync(
            Path.Combine(fixtureDirectory, "provenance.json"),
            json.Replace("\r\n", "\n") + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // ── preparing the part two harness: the translation recipient ──────────────────

    // The composition adapter: a real trainable machine of any domain is brought to the
    // named contract of an admitted recipient by the PRODUCT adapter. The check does not implement
    // a contract of its own: otherwise the admission seam would remain unchecked.
    private static ILearnedDomainRecipient AdaptRecipient<TDomain>(ILearningMachine<TDomain> machine)
    {
        // Assembling the adapter is an ordinary operation result, not an exception.
        var adapted = LearnedDomainMachineRecipient<TDomain>.Create(machine);

        // An unusable adapter is visible at once by its named reason.
        Assert.True(adapted.IsSuccess, $"переходник получателя не собрался: {adapted.ErrorCode} {adapted.ErrorMessage}");
        return adapted.Value!;
    }

    // Reading one trace metric from the assistant's answer. It is needed so that a red result shows
    // the actual value and does not fail on the empty answer of a refused pass.
    private static string? ReadMetric(OperationResult<LogicalAssistantRunResult> run, string key)
        // A refused pass carries no trace values; this is "no value", not an exception.
        => run.IsSuccess && run.Value!.Metrics.TryGetValue(key, out var value) ? value : null;

    // Reading one value from the metadata dictionary ACTUALLY delivered to the recipient. It is needed
    // so that a red result shows the actual value and does not fail on an absent key.
    private static string? ReadDeliveredMetadata(LogicalOrchestratorRequest? delivered, string key)
        // An undelivered request carries no values; this is "no value", not an exception.
        => delivered?.Metadata is not null && delivered.Metadata.TryGetValue(key, out var value)
            ? value as string
            : null;

    // The handler binding actually delivered to the recipient, or the mark "nothing delivered"
    // when the recipient was not called even once. A shared reader is needed so that the negative and the
    // positive checks read one and the same place, not two different ones.
    private static string DeliveredBindingOrNothing(CallCountingRecipient counting)
        // The absence of a delivered request is "nothing delivered", not an empty string.
        => ReadDeliveredMetadata(counting.DeliveredRequest, LearnedPromptDomainDispatchFlow.BindingIdMetricKey)
            ?? NothingDeliveredMark;

    // The harness directory of part two; created if absent. The accepted harness of the first
    // connection lies next to it in its own directory and is not touched here.
    private static string TranslationFixtureDirectory(string repositoryRoot)
    {
        // The path lies inside the harness directory of this work, as a separate folder of part two.
        var path = Path.Combine(repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient");

        // The directory is created once; an existing one is not overwritten.
        Directory.CreateDirectory(path);
        return path;
    }

    // The topic choice memory of the second connection: its own checkpoint, exactly one lesson.
    private static async Task<OrchestrationPlanMachine> PrepareTranslationSelectorAsync(string fixtureDirectory)
        => await PrepareMachineAsync(
            Path.Combine(fixtureDirectory, "topic-translation-selector.checkpoint.json"),
            TranslationSelectorLesson());

    // The recipient of the first connection in the role of a FOREIGN recipient. The accepted checkpoint
    // is read and NOT overwritten; if it is absent, the memory is prepared in process memory
    // and is not saved to disk, so that the accepted harness stays untouched.
    private static async Task<OrchestrationPlanMachine> LoadFirstConnectionRecipientAsync(string repositoryRoot)
    {
        // The path of the accepted checkpoint of the first connection.
        var checkpointPath = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection", "recipient.checkpoint.json");

        // First an attempt to restore the accepted state.
        if (File.Exists(checkpointPath))
        {
            var loaded = await OrchestrationPlanMachine.LoadCheckpointAsync(checkpointPath);

            // Only a state with exactly the same single lesson as in the first connection is accepted.
            if (loaded.IsSuccess &&
                loaded.Value!.Machine.TrainedPairIds.Count == 1 &&
                loaded.Value!.Machine.TrainedPairIds.Contains(RecipientPairId))
            {
                return loaded.Value!.Machine;
            }
        }

        // The file does not exist or is incompatible: the same single lesson through real training, without writing.
        var machine = new OrchestrationPlanMachine();
        var trained = await machine.TrainOrchestrationBatchAsync(
            new OrchestrationTrainingBatch($"FIX-E2E/{RecipientPairId}", new[] { RecipientLesson() }));
        Assert.True(trained.IsSuccess, $"{RecipientPairId}: {trained.ErrorCode} {trained.ErrorMessage}");
        return machine;
    }

    // The two assigned training rows of the translator are taken from the ORIGINAL set of the repository. The set
    // is only read: editing original sets is forbidden.
    private static IReadOnlyList<TranslationTrainReadyPair> TranslationLessonRows(string repositoryRoot)
    {
        // The path of the original set is given by the transfer card verbatim.
        var path = Path.Combine(
            repositoryRoot, "27.TranslationDomain", "TrainingData", "product-prompt-b001-all-directions-train-ready.jsonl");

        // The rows are parsed by the product parser, not by the check's own copy of the rules.
        var rows = TranslationStructuredBatchBuilder.ParseJsonl(File.ReadAllText(path, Encoding.UTF8));

        // Exactly the two named rows are selected, in the named order.
        var selected = new[] { TranslationRowOneId, TranslationRowTwoId }
            .Select(id => rows.SingleOrDefault(row => string.Equals(row.Id, id, StringComparison.Ordinal)))
            .ToArray();

        // The absence of a named row is an unusable check environment, not a reason to take another row.
        Assert.All(selected, row => Assert.NotNull(row));
        return selected.Select(row => row!).ToList();
    }

    // The additional task metadata of the translation path in the form that the new entry accepts.
    private static IReadOnlyDictionary<string, string> TranslationTaskMetadata()
        // The direction and the topic are given by the card: Russian source, English target, general topic.
        => new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["source_language"] = TranslationSourceLanguage,
            ["target_language"] = TranslationTargetLanguage,
            ["topic_domain"] = TranslationTopicDomain
        };

    // A direct read of the real translator's answer in the SAME way in which the product calls it:
    // through the machine's own orchestrator, with the same scenario and the same task metadata.
    private static async Task<string?> ReadTranslationAnswerAsync(TranslationMachine machine, string inputText)
    {
        // The orchestrator is taken from the machine itself: it has no other entry.
        var orchestrator = await machine.GetOrchestratorAsync();

        // A refusal to hand out the orchestrator is "no answer", not an exception.
        if (!orchestrator.IsSuccess || orchestrator.Value is null)
            return null;

        // The request is assembled the same way the connection consumer assembles it: the scenario is the binding
        // from the catalog, the text to translate is the task content, the direction is in the task metadata.
        var request = new LogicalOrchestratorRequest(
            "fbe-e2e-translation-direct-read",
            LearnedDomainTargetCatalog.TranslationBindingId,
            inputText,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["source_language"] = TranslationSourceLanguage,
                ["target_language"] = TranslationTargetLanguage,
                ["topic_domain"] = TranslationTopicDomain
            });

        // The single direct call of the real translator.
        var run = await orchestrator.Value!.RunAsync(request);

        // The answer is given out verbatim; a refusal turns into "no answer".
        return run.IsSuccess ? run.Value!.FinalHumanResult : null;
    }

    // The translation recipient. A compatible accepted state is restored without repeated
    // training; if it is absent, the learning is prepared ONCE by the real structured path.
    private static async Task<TranslationMachine> PrepareTranslationRecipientAsync(
        string repositoryRoot,
        string fixtureDirectory)
    {
        // Its own checkpoint of part two; the accepted files of the first connection are not touched.
        var checkpointPath = Path.Combine(fixtureDirectory, "translation.checkpoint.json");

        // The two assigned training rows and the test input of the direct read.
        var rows = TranslationLessonRows(repositoryRoot);
        var probeText = rows[0].ASide;

        // First an attempt to restore: there is no need to train the same thing anew.
        if (File.Exists(checkpointPath))
        {
            var restored = await TranslationMachine.LoadCheckpointAsync(checkpointPath);

            // The state is accepted only when it is non-empty AND the real answer has already been acquired:
            // the version number by itself does not prove learning.
            if (restored.IsSuccess && restored.Value!.Machine.CurrentStateVersion > 0)
            {
                var probe = await ReadTranslationAnswerAsync(restored.Value!.Machine, probeText);
                if (!string.IsNullOrWhiteSpace(probe) &&
                    !probe!.Contains(TranslationBootstrapFallbackMark, StringComparison.Ordinal))
                {
                    return restored.Value!.Machine;
                }
            }
        }

        // The file does not exist or the state is incompatible: one training batch by the shared batch builder.
        var batch = TranslationStructuredBatchBuilder.BuildGeneralBatch(
            TranslationFixtureBatchId,
            rows,
            heldOut: false,
            signatureMode: TranslationSignatureMode.ExactPair);

        // Training goes by the STRUCTURED path: the flat batch training in the source is a counter,
        // not training of a unit, and it gives no learning.
        var machine = new TranslationMachine();
        var trained = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(trained.IsSuccess, $"структурное обучение переводчика не удалось: {trained.ErrorCode} {trained.ErrorMessage}");

        // A real save of the state.
        var saved = await machine.SaveCheckpointAsync(checkpointPath);
        Assert.True(saved.IsSuccess, $"сохранение состояния переводчика не удалось: {saved.ErrorCode} {saved.ErrorMessage}");

        // A real FRESH load: from here on the loaded state works, not the one that did the training.
        var loaded = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
        Assert.True(loaded.IsSuccess, $"свежая загрузка состояния переводчика не удалась: {loaded.ErrorCode} {loaded.ErrorMessage}");
        return loaded.Value!.Machine;
    }

    // The origin of the part two harness: the simulation mark, two lessons and the actual profiles.
    private static async Task WriteTranslationProvenanceAsync(
        string fixtureDirectory,
        string repositoryRoot,
        OrchestrationPlanMachine selector,
        TranslationMachine translationRecipient)
    {
        // The two assigned training rows are read from the original set to record the origin.
        var rows = TranslationLessonRows(repositoryRoot);

        // The record is assembled from the actual values, not from the expectations of the check.
        var provenance = new
        {
            mark = FixtureSimulationMark,
            purpose = "Вторая часть: тот же выученный выбор темы доходит до настоящего переводческого получателя.",
            honest_boundary = "Точное совпадение сохранённого тела — договор повторного использования памяти, не обобщение переводчика.",
            selector = new
            {
                pair_id = TranslationSelectorPairId,
                train_prompt = TranslationSelectorPrompt,
                exam_prompt_not_in_train = TranslationExamPrompt,
                flow_ref = LearnedDomainTargetCatalog.TranslationFlowRef,
                chosen_plan_text = TranslationSelectorLesson().Chosen.PlanText,
                source_checkpoint_id = selector.LearnedDomainSourceCheckpointId,
                trained_pair_ids = selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray(),
                mode1_grounding_knn_size = selector.Mode1FlowGroundingKnnSize,
                mode1_grounding_weights_size = selector.Mode1FlowGroundingWeightsSize
            },
            translation_recipient = new
            {
                batch_id = TranslationFixtureBatchId,
                signature_mode = TranslationSignatureMode.ExactPair.ToString(),
                source_dataset = "27.TranslationDomain/TrainingData/product-prompt-b001-all-directions-train-ready.jsonl",
                row_ids = rows.Select(row => row.Id).ToArray(),
                directions = rows.Select(row => row.Direction).ToArray(),
                source_language = TranslationSourceLanguage,
                target_language = TranslationTargetLanguage,
                topic_domain = TranslationTopicDomain,
                state_version_after_fresh_load = translationRecipient.CurrentStateVersion,
                learning_route = "TranslationStructuredBatchBuilder.BuildGeneralBatch -> TranslationMachine.TrainStructuredBatchAsync -> SaveCheckpointAsync -> LoadCheckpointAsync"
            },
            catalog = new
            {
                rows_count = 2,
                orchestration = new
                {
                    flow_ref = LearnedDomainTargetCatalog.OrchestrationFlowRef,
                    domain_tag = LearnedDomainTargetCatalog.OrchestrationDomainTag,
                    binding_id = LearnedDomainTargetCatalog.OrchestrationBindingId
                },
                translation = new
                {
                    flow_ref = LearnedDomainTargetCatalog.TranslationFlowRef,
                    domain_tag = LearnedDomainTargetCatalog.TranslationDomainTag,
                    binding_id = LearnedDomainTargetCatalog.TranslationBindingId
                }
            }
        };

        // The text is written without extra escaping, so that a human can read it.
        var json = JsonSerializer.Serialize(provenance, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        // A record with the line breaks accepted for the evidence of this repository.
        await File.WriteAllTextAsync(
            Path.Combine(fixtureDirectory, "provenance.json"),
            json.Replace("\r\n", "\n") + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // The evidence of the observation of part two is appended to its own file of the current work attempt.
    private static void AppendTranslationObservation(string repositoryRoot, string title, IReadOnlyList<string> lines)
    {
        // The evidence directory of the current work attempt.
        var directory = Path.Combine(repositoryRoot, "artifacts", "fbe", "FIX-E2E", "attempt-0002");
        Directory.CreateDirectory(directory);

        // The evidence file of the observation of the two reads of part two.
        var path = Path.Combine(directory, "наблюдение-двух-чтений.md");

        // The empty line is put BEFORE a new block, not after it: this way the file does not end with
        // an empty line, as the evidence contract of this repository requires.
        var builder = new StringBuilder();
        if (File.Exists(path))
            builder.Append('\n');

        // The block is assembled with a human heading and a timestamp in universal time.
        builder.Append("## ").Append(title).Append('\n');
        builder.Append("Записано: ").Append(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")).Append(" по всемирному времени\n\n");
        foreach (var line in lines)
            builder.Append("- ").Append(line).Append('\n');

        // Appending to the same evidence file of the observation of the two reads.
        File.AppendAllText(
            path,
            builder.ToString().Replace("\r\n", "\n"),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // ── preparing the part three harness: the real Wiki recipient ────────────────

    // The composition adapter for a recipient WITHOUT a trainable machine of its own: the real orchestrator
    // is brought to the named contract of an admitted recipient by the PRODUCT adapter.
    // The check does not implement a contract of its own: otherwise the admission seam would remain unchecked.
    private static ILearnedDomainRecipient AdaptOrchestratorRecipient(ILogicalOrchestrator orchestrator)
    {
        // Assembling the adapter is an ordinary operation result, not an exception.
        var adapted = LearnedDomainOrchestratorRecipient.Create(orchestrator);

        // An unusable adapter is visible at once by its named reason.
        Assert.True(adapted.IsSuccess, $"переходник Wiki-получателя не собрался: {adapted.ErrorCode} {adapted.ErrorMessage}");
        return adapted.Value!;
    }

    // The harness directory of part three; created if absent. The accepted harnesses of the first two
    // connections lie next to it in their own directories and are not touched here.
    private static string WikiFixtureDirectory(string repositoryRoot)
    {
        // The path lies inside the harness directory of this work, as a separate folder of part three.
        var path = Path.Combine(repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "wiki-recipient");

        // The directory is created once; an existing one is not overwritten.
        Directory.CreateDirectory(path);
        return path;
    }

    // The topic choice memory of the third connection: its own checkpoint, exactly one lesson.
    private static async Task<OrchestrationPlanMachine> PrepareWikiSelectorAsync(string fixtureDirectory)
        => await PrepareMachineAsync(
            Path.Combine(fixtureDirectory, "topic-wiki-selector.checkpoint.json"),
            WikiSelectorLesson());

    // The REAL root of the Wiki domain of this repository. This is not a temporary folder of the check: here lies
    // the real evidence index of the project, by which the Wiki orchestrator answers.
    private static string WikiDomainRoot(string repositoryRoot)
        => Path.Combine(repositoryRoot, ".xiigen", "wiki-domain");

    // Assembling the REAL Wiki recipient from its five real component parts, in the same order
    // in which the product itself assembles it. One's own implementation of the interface must not be put in the orchestrator's
    // place: precisely the product class is created below, and the check reads its type.
    private static ProjectLocalWikiOrchestrator BuildRealWikiOrchestrator(
        string repositoryRoot,
        out int evidenceRecordCount)
    {
        // The root of the real Wiki domain of the repository.
        var wikiDomainRoot = WikiDomainRoot(repositoryRoot);

        // Part 1 of 5: the real evidence index of the project is read from disk and not made up.
        var evidenceIndex = ProjectEvidenceIndex.LoadFromWikiDomain(wikiDomainRoot);
        Assert.True(evidenceIndex.IsSuccess, $"настоящий указатель улик Wiki не загрузился: {evidenceIndex.ErrorCode} {evidenceIndex.ErrorMessage}");

        // How many evidence entries are really loaded: this number shows that the recipient is not empty.
        evidenceRecordCount = evidenceIndex.Value!.Records.Count;

        // Part 2 of 5: the real context builder on top of the same evidence index.
        var retriever = new WikiContextRetriever(evidenceIndex.Value!);

        // Part 3 of 5: the real query planning flow.
        var queryPlanningFlow = new ProjectWikiQueryPlanningFlow();

        // Part 4 of 5: the real answer unit.
        var modelUnit = new ProjectLocalWikiModelUnit();

        // Part 5 of 5: the real answer verifier.
        var verifier = new ProjectAnswerVerifier();

        // The real orchestrator is assembled from these five parts and two string parameters.
        return new ProjectLocalWikiOrchestrator(
            queryPlanningFlow,
            retriever,
            modelUnit,
            verifier,
            evidenceIndex.Value!,
            WikiProjectId,
            wikiDomainRoot);
    }

    // A direct read of the real Wiki orchestrator's answer in the SAME way in which the product calls it:
    // the binding from the catalog serves as the scenario, the task content is the user request,
    // the execution flags are not given. This way both reads build an identical request by construction.
    private static async Task<OperationResult<LogicalOrchestratorResult>> ReadWikiAnswerAsync(
        ProjectLocalWikiOrchestrator orchestrator,
        string taskInput)
        // The single direct call of the real recipient; the result is given out as is.
        => await orchestrator.RunAsync(new LogicalOrchestratorRequest(
            "fbe-e2e-wiki-direct-read",
            LearnedDomainTargetCatalog.WikiBindingId,
            taskInput,
            null,
            new Dictionary<string, object>(StringComparer.Ordinal)));

    // Reading the REAL Wiki admission to training. This is a separate product unit that decides on
    // the route of the request, and precisely it holds the historical negative admission: without a loaded
    // trained snapshot it defers the decision. Substituting "the gate is passed" is forbidden, so
    // the check reads its actual answer and does not replace it.
    private static async Task<ProjectWikiRequestRoutingDecision?> ReadWikiTrainingAdmissionAsync(string prompt)
    {
        // The unit is created without a trained snapshot, in exactly the same state as historically.
        var unit = new ProjectWikiRequestRoutingUnit();

        // The request to the unit is assembled by the unit's own input contract.
        var executed = await unit.ExecuteAsync(new LogicalUnitRequest<ProjectWikiRequestRoutingInput>(
            "fbe-e2e-wiki-training-admission",
            ProjectWikiRequestRoutingUnit.UnitId,
            ProjectWikiRequestRoutingUnit.UnitRole,
            ProjectWikiRequestRoutingUnit.DomainTag,
            new ProjectWikiRequestRoutingInput(prompt),
            new LogicalExecutionFlags(),
            new Dictionary<string, object>(StringComparer.Ordinal)));

        // A refusal of the unit is "the decision was not read", not an exception.
        return executed.IsSuccess ? executed.Value!.Output : null;
    }

    // The origin of the part three harness: the simulation mark, the selector's lesson and the actual
    // facts about the real recipient.
    private static async Task WriteWikiProvenanceAsync(
        string fixtureDirectory,
        OrchestrationPlanMachine selector,
        int evidenceRecordCount)
    {
        // The record is assembled from the actual values, not from the expectations of the check.
        var provenance = new
        {
            mark = FixtureSimulationMark,
            purpose = "Третья часть: тот же выученный выбор темы доходит до настоящего Wiki-получателя.",
            honest_boundary = "Ответ Wiki-дирижёра — его собственный путь ответа по уликам проекта. Это не положительный учебный прогон Wiki и не измеренное обучение.",
            selector = new
            {
                pair_id = WikiSelectorPairId,
                train_prompt = WikiSelectorPrompt,
                exam_prompt_not_in_train = WikiExamPrompt,
                flow_ref = LearnedDomainTargetCatalog.WikiFlowRef,
                chosen_plan_text = WikiSelectorLesson().Chosen.PlanText,
                rejected_text = WikiRejectedOrchestrationPassport,
                source_checkpoint_id = selector.LearnedDomainSourceCheckpointId,
                trained_pair_ids = selector.TrainedPairIds.Order(StringComparer.Ordinal).ToArray(),
                mode1_grounding_knn_size = selector.Mode1FlowGroundingKnnSize,
                mode1_grounding_weights_size = selector.Mode1FlowGroundingWeightsSize
            },
            wiki_recipient = new
            {
                instance_type = typeof(ProjectLocalWikiOrchestrator).FullName,
                assembled_from = new[]
                {
                    nameof(ProjectWikiQueryPlanningFlow),
                    nameof(WikiContextRetriever),
                    nameof(ProjectLocalWikiModelUnit),
                    nameof(ProjectAnswerVerifier),
                    nameof(ProjectEvidenceIndex)
                },
                project_id = WikiProjectId,
                wiki_domain_root = ".xiigen/wiki-domain",
                evidence_record_count = evidenceRecordCount,
                task_input = WikiTaskInput,
                training_admission_unit = ProjectWikiRequestRoutingUnit.UnitId,
                training_admission_expectation = "deferred_no_route_without_trained_snapshot"
            },
            catalog = new
            {
                rows_count = 3,
                wiki = new
                {
                    flow_ref = LearnedDomainTargetCatalog.WikiFlowRef,
                    domain_tag = LearnedDomainTargetCatalog.WikiDomainTag,
                    binding_id = LearnedDomainTargetCatalog.WikiBindingId
                }
            }
        };

        // The text is written without extra escaping, so that a human can read it.
        var json = JsonSerializer.Serialize(provenance, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        // A record with the line breaks accepted for the evidence of this repository.
        await File.WriteAllTextAsync(
            Path.Combine(fixtureDirectory, "provenance.json"),
            json.Replace("\r\n", "\n") + "\n",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // ── reading the answer by the same rule as in the plan retention check ──────────────

    // The answer body is read after the top route reference and the target title, as in the neighbouring
    // check: an identifier alone is not an answer.
    private static string? ExtractPlanBody(string planText)
    {
        // Empty text contains no body.
        if (string.IsNullOrEmpty(planText))
            return null;

        // The lines are compared identically on any kind of line break.
        var lines = planText.Replace("\r\n", "\n").Split('\n');

        // The top route reference marks the start of the serialized positive target.
        var flowRefIndex = Array.FindIndex(lines, line => line.StartsWith("FLOW_REF=", StringComparison.Ordinal));
        if (flowRefIndex < 0)
            return null;

        // The target title stands right after the reference; the body is everything below the title.
        var titleIndex = Array.FindIndex(lines, flowRefIndex, line => line.StartsWith("TITLE=", StringComparison.Ordinal));
        if (titleIndex < 0)
            return null;

        // The body is normalized by whitespace: the content is compared, not the layout of the lines.
        return Normalize(string.Join("\n", lines.Skip(titleIndex + 1)));
    }

    // Normalization by whitespace: the case and the content do not change.
    private static string Normalize(string text)
        => string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // ── places on disk: the repository root, the harness, the evidence ───────────────────────────

    // The repository root is searched for upwards from the build directory by the identifying agent file.
    private static string FindRepositoryRoot()
    {
        // The search starts from the directory in which the built test assembly lies.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb goes up to the root of the drive; the first directory with the agent file is the root.
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
                return directory.FullName;

            directory = directory.Parent;
        }

        // The root is not found: this is an unusable check environment, not a working path.
        throw new DirectoryNotFoundException("Корень хранилища с файлом AGENTS.md не найден от каталога сборки.");
    }

    // The harness directory of the first connection; created if absent.
    private static string FixtureDirectory(string repositoryRoot)
    {
        // The path is given by the transfer card verbatim.
        var path = Path.Combine(repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection");

        // The directory is created once; an existing one is not overwritten.
        Directory.CreateDirectory(path);
        return path;
    }

    // The evidence of the observation is appended, not overwritten: the stages of runs do not erase each other.
    //
    // Repair of the debt of the first connection. Earlier this method added a line break AT THE END of the file,
    // so after every run the file ended with an empty line, and before publication this
    // turned the whitespace gate red twice. Now the empty line is put BEFORE a new block, and the tail
    // of the file is normalized to exactly one line break. The former observations are preserved in full.
    private static void AppendObservation(string repositoryRoot, string title, IReadOnlyList<string> lines)
        // The evidence directory of the first attempt of the work; the order of writing itself is in the shared helper below.
        => AppendObservationBlock(
            Path.Combine(repositoryRoot, "artifacts", "fbe", "FIX-E2E", "attempt-0001"),
            title,
            lines);

    // The evidence of the observation of part four, of the ownership of the server metadata of the trace, is written to its own
    // directory of the work attempt, not to the directory of part one: separate parts do not mix evidence.
    private static void AppendServerMetadataObservation(string repositoryRoot, string title, IReadOnlyList<string> lines)
        // The evidence directory of the fourth attempt of the work; the order of writing itself is in the shared helper below.
        => AppendObservationBlock(
            Path.Combine(repositoryRoot, "artifacts", "fbe", "FIX-E2E", "attempt-0004"),
            title,
            lines);

    // The evidence of the observation of part three, of the Wiki recipient, is written to its own directory of the work attempt
    // in the same way as the evidence of part one: separate parts do not erase each other's evidence.
    private static void AppendWikiObservation(string repositoryRoot, string title, IReadOnlyList<string> lines)
        // The evidence directory of the third attempt of the work.
        => AppendObservationBlock(
            Path.Combine(repositoryRoot, "artifacts", "fbe", "FIX-E2E", "attempt-0003"),
            title,
            lines);

    // The evidence of the observation of part five, of the preservation of the recipient's own trace metrics and evidence, is written to
    // its own directory of the work attempt in the same way: separate parts do not erase each other's evidence.
    private static void AppendRecipientMetricsObservation(string repositoryRoot, string title, IReadOnlyList<string> lines)
        // The evidence directory of the fifth attempt of the work; the first four are not touched.
        => AppendObservationBlock(
            Path.Combine(repositoryRoot, "artifacts", "fbe", "FIX-E2E", "attempt-0005"),
            title,
            lines);

    // The shared order of writing one observation block, and this is where the repair of the file tail lives.
    private static void AppendObservationBlock(string directory, string title, IReadOnlyList<string> lines)
    {
        // The evidence directory is created if absent; an existing one is not overwritten.
        Directory.CreateDirectory(directory);

        // The evidence file of the observation of the two reads of this part of the work.
        var path = Path.Combine(directory, "наблюдение-двух-чтений.md");

        // The encoding of the evidence of this repository: UTF-8 without a byte order mark.
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        // The former contents are read in full and brought to Unix line breaks; trailing
        // line breaks are cut off, so that the file does not inherit an empty line from past runs.
        var existing = File.Exists(path)
            ? File.ReadAllText(path, encoding).Replace("\r\n", "\n").TrimEnd('\n')
            : string.Empty;

        // The block is assembled with a human heading and a timestamp in universal time.
        var builder = new StringBuilder();

        // Non-empty former contents are returned as is, and only AFTER them is the
        // separating empty line put: this way the separator ends up between the blocks, not at the end.
        if (existing.Length > 0)
            builder.Append(existing).Append("\n\n");

        // The human heading of the block.
        builder.Append("## ").Append(title).Append('\n');

        // The timestamp and an empty line before the list of observations.
        builder.Append("Записано: ").Append(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")).Append(" по всемирному времени\n\n");

        // Each observation is a separate line of the list; the last line closes the file.
        foreach (var line in lines)
            builder.Append("- ").Append(line).Append('\n');

        // A write of the whole, not an append: only this way can the tail of the former file be normalized.
        // After this write the file ends with exactly one line break.
        File.WriteAllText(path, builder.ToString().Replace("\r\n", "\n"), encoding);
    }

    // ── the thin layer of the check: counts the calls and passes them on ──────────────

    // This layer lives ONLY on the side of the check. It does not return an answer of its own: any
    // call goes to the real plan machine, and the layer only increases a counter. A layer
    // that answered by itself would be a fake recipient and an acceptance refusal.
    private sealed class CallCountingRecipient : ILearningMachine<OrchestrationPlanDomain>
    {
        private readonly OrchestrationPlanMachine _real;

        public CallCountingRecipient(OrchestrationPlanMachine real) => _real = real;

        // How many times the recipient was asked for its orchestrator.
        public int GetOrchestratorCallCount { get; private set; }

        // How many times the recipient was really run.
        public int RunCallCount { get; private set; }

        // The request that ACTUALLY reached the recipient by the last call. The layer only
        // REMEMBERS it and passes it on as is: it does not invent a single value of its own and
        // changes nothing in the request. This is needed so that the check reads the delivered metadata
        // dictionary at the recipient and does not retype the expectations on its own side.
        public LogicalOrchestratorRequest? DeliveredRequest { get; private set; }

        public Task<OperationResult<LearningBatchResult>> TrainBatchAsync(
            LearningBatch<OrchestrationPlanDomain> batch,
            CancellationToken ct = default)
            => _real.TrainBatchAsync(batch, ct);

        public Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(
            LearningEvaluationSet<OrchestrationPlanDomain> evalSet,
            CancellationToken ct = default)
            => _real.EvaluateAsync(evalSet, ct);

        public Task<OperationResult<LearningMachineExport>> ExportAsync(CancellationToken ct = default)
            => _real.ExportAsync(ct);

        public Task<OperationResult<bool>> ImportAsync(LearningMachineExport export, CancellationToken ct = default)
            => _real.ImportAsync(export, ct);

        public async Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
        {
            // The counter is increased before the real machine is called.
            GetOrchestratorCallCount++;

            // The orchestrator is taken from the real machine, not created here.
            var inner = await _real.GetOrchestratorAsync(ct);

            // A refusal of the real machine is carried over as is.
            if (!inner.IsSuccess)
                return inner;

            // The real orchestrator is wrapped in a run counter, which also only counts.
            return OperationResult<ILogicalOrchestrator>.Ok(new CallCountingOrchestrator(this, inner.Value!));
        }

        // A mark of one actual run of the recipient together with the request delivered to it.
        internal void NoteRun(LogicalOrchestratorRequest request)
        {
            // The run counter is increased.
            RunCallCount++;

            // The delivered request is remembered as is, without edits and without copying the values.
            DeliveredRequest = request;
        }
    }

    // A run counter around the recipient's real orchestrator. It does not answer anything itself either.
    private sealed class CallCountingOrchestrator : ILogicalOrchestrator
    {
        private readonly CallCountingRecipient _owner;
        private readonly ILogicalOrchestrator _inner;

        public CallCountingOrchestrator(CallCountingRecipient owner, ILogicalOrchestrator inner)
        {
            _owner = owner;
            _inner = inner;
        }

        public Task<OperationResult<LogicalOrchestratorResult>> RunAsync(
            LogicalOrchestratorRequest request,
            CancellationToken cancellationToken = default)
        {
            // The counter is increased before the real orchestrator is called, and the same call
            // remembers the request actually delivered.
            _owner.NoteRun(request);

            // The answer belongs entirely to the recipient's real orchestrator.
            return _inner.RunAsync(request, cancellationToken);
        }
    }

    // The same kind of thin layer for the real TRANSLATION machine. It does not return an answer of its own:
    // any call goes to the real translation machine, and the layer only increases a counter.
    // A separate class is needed because the translation domain is different, not because
    // the behaviour here is different.
    private sealed class CallCountingTranslationRecipient : ILearningMachine<TranslationLearningDomain>
    {
        private readonly TranslationMachine _real;

        public CallCountingTranslationRecipient(TranslationMachine real) => _real = real;

        // How many times the translator was asked for its orchestrator.
        public int GetOrchestratorCallCount { get; private set; }

        // How many times the translator was really run.
        public int RunCallCount { get; private set; }

        public Task<OperationResult<LearningBatchResult>> TrainBatchAsync(
            LearningBatch<TranslationLearningDomain> batch,
            CancellationToken ct = default)
            => _real.TrainBatchAsync(batch, ct);

        public Task<OperationResult<LearningEvaluationResult>> EvaluateAsync(
            LearningEvaluationSet<TranslationLearningDomain> evalSet,
            CancellationToken ct = default)
            => _real.EvaluateAsync(evalSet, ct);

        public Task<OperationResult<LearningMachineExport>> ExportAsync(CancellationToken ct = default)
            => _real.ExportAsync(ct);

        public Task<OperationResult<bool>> ImportAsync(LearningMachineExport export, CancellationToken ct = default)
            => _real.ImportAsync(export, ct);

        public async Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
        {
            // The counter is increased before the real machine is called.
            GetOrchestratorCallCount++;

            // The orchestrator is taken from the real translation machine, not created here.
            var inner = await _real.GetOrchestratorAsync(ct);

            // A refusal of the real machine is carried over as is.
            if (!inner.IsSuccess)
                return inner;

            // The real orchestrator is wrapped in a run counter, which also only counts.
            return OperationResult<ILogicalOrchestrator>.Ok(new CallCountingTranslationOrchestrator(this, inner.Value!));
        }

        // A mark of one actual run of the translator.
        internal void NoteRun() => RunCallCount++;
    }

    // A run counter around the translator's real orchestrator. It does not answer anything itself either.
    private sealed class CallCountingTranslationOrchestrator : ILogicalOrchestrator
    {
        private readonly CallCountingTranslationRecipient _owner;
        private readonly ILogicalOrchestrator _inner;

        public CallCountingTranslationOrchestrator(CallCountingTranslationRecipient owner, ILogicalOrchestrator inner)
        {
            _owner = owner;
            _inner = inner;
        }

        public Task<OperationResult<LogicalOrchestratorResult>> RunAsync(
            LogicalOrchestratorRequest request,
            CancellationToken cancellationToken = default)
        {
            // The counter is increased before the real orchestrator is called.
            _owner.NoteRun();

            // The answer belongs entirely to the translator's real orchestrator.
            return _inner.RunAsync(request, cancellationToken);
        }
    }

    // The same kind of thin layer for a recipient WITHOUT a trainable machine of its own, for Wiki.
    // It does not return an answer of its own: any call goes to the product adapter and further to
    // the real orchestrator, and the layer only increases a counter. A separate class is needed because
    // here the recipient's contract comes ready-made, not through a trainable machine.
    private sealed class CallCountingDomainRecipient : ILearnedDomainRecipient
    {
        private readonly ILearnedDomainRecipient _real;

        public CallCountingDomainRecipient(ILearnedDomainRecipient real) => _real = real;

        // How many times the recipient was asked for its orchestrator.
        public int GetOrchestratorCallCount { get; private set; }

        // How many times the recipient was really run.
        public int RunCallCount { get; private set; }

        public async Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
        {
            // The counter is increased before the product adapter is called.
            GetOrchestratorCallCount++;

            // The orchestrator is taken from the product adapter, not created here.
            var inner = await _real.GetOrchestratorAsync(ct);

            // A refusal of the adapter is carried over as is.
            if (!inner.IsSuccess)
                return inner;

            // The real orchestrator is wrapped in a run counter, which also only counts.
            return OperationResult<ILogicalOrchestrator>.Ok(new CallCountingDomainOrchestrator(this, inner.Value!));
        }

        // A mark of one actual run of the recipient.
        internal void NoteRun() => RunCallCount++;
    }

    // A run counter around the recipient's real orchestrator. It does not answer anything itself either.
    private sealed class CallCountingDomainOrchestrator : ILogicalOrchestrator
    {
        private readonly CallCountingDomainRecipient _owner;
        private readonly ILogicalOrchestrator _inner;

        public CallCountingDomainOrchestrator(CallCountingDomainRecipient owner, ILogicalOrchestrator inner)
        {
            _owner = owner;
            _inner = inner;
        }

        public Task<OperationResult<LogicalOrchestratorResult>> RunAsync(
            LogicalOrchestratorRequest request,
            CancellationToken cancellationToken = default)
        {
            // The counter is increased before the real orchestrator is called.
            _owner.NoteRun();

            // The answer belongs entirely to the recipient's real orchestrator.
            return _inner.RunAsync(request, cancellationToken);
        }
    }

    // The honest light observing recipient of part five. It learns nothing and chooses
    // nothing: it gives out its own trace metrics and evidence NAMED IN ADVANCE, in order to check
    // the DATA BOUNDARY, that is, what becomes of a server key of the same name in the recipient's answer. A real
    // model is not needed for this, as with the call counters above: it makes no decision of its own about the topic, the route
    // or the admission and takes no part in the positive cases of the connection.
    private sealed class ConflictingMetricRecipient : ILearnedDomainRecipient
    {
        // The own trace metrics that this recipient will return in its result.
        private readonly IReadOnlyDictionary<string, string> _ownMetrics;

        // The own evidence that this recipient will return in its result.
        private readonly string[] _ownEvidenceIds;

        public ConflictingMetricRecipient(IReadOnlyDictionary<string, string> ownMetrics, string[] ownEvidenceIds)
        {
            // The trace metrics named by the calling check are kept as is.
            _ownMetrics = ownMetrics;

            // The evidence named by the calling check is kept as is.
            _ownEvidenceIds = ownEvidenceIds;
        }

        // How many times the recipient was asked for its orchestrator.
        public int GetOrchestratorCallCount { get; private set; }

        // How many times the recipient was really run.
        public int RunCallCount { get; private set; }

        public Task<OperationResult<ILogicalOrchestrator>> GetOrchestratorAsync(CancellationToken ct = default)
        {
            // The counter is increased before the orchestrator is handed out.
            GetOrchestratorCallCount++;

            // The orchestrator gives out exactly the named trace metrics and evidence of this recipient.
            return Task.FromResult(OperationResult<ILogicalOrchestrator>.Ok(
                new ConflictingMetricOrchestrator(this, _ownMetrics, _ownEvidenceIds)));
        }

        // A mark of one actual run of the recipient.
        internal void NoteRun() => RunCallCount++;
    }

    // The orchestrator of the observing recipient. It assembles an ordinary orchestrator result with ITS OWN trace
    // metrics and evidence, so that the consumer reads them by the same path as at a real recipient.
    private sealed class ConflictingMetricOrchestrator : ILogicalOrchestrator
    {
        private readonly ConflictingMetricRecipient _owner;
        private readonly IReadOnlyDictionary<string, string> _ownMetrics;
        private readonly string[] _ownEvidenceIds;

        public ConflictingMetricOrchestrator(
            ConflictingMetricRecipient owner,
            IReadOnlyDictionary<string, string> ownMetrics,
            string[] ownEvidenceIds)
        {
            _owner = owner;
            _ownMetrics = ownMetrics;
            _ownEvidenceIds = ownEvidenceIds;
        }

        public Task<OperationResult<LogicalOrchestratorResult>> RunAsync(
            LogicalOrchestratorRequest request,
            CancellationToken cancellationToken = default)
        {
            // The counter is increased before the answer is assembled.
            _owner.NoteRun();

            // A summary of the ordinary form: the observer has no quality measurements and must not have any.
            var summary = new LogicalFlowSummary(
                "conflicting-metric-recipient-summary",
                1,
                0.0,
                1.0,
                "recipient_answered",
                false,
                true,
                false,
                "complete",
                1.0,
                "observing recipient answered with its own metrics",
                "",
                0,
                0);

            // The own result of the recipient's flow: its trace metrics and its evidence.
            var flowResult = new LogicalFlowResult(
                "conflicting-metric-recipient-flow",
                request.ScenarioId,
                "RECIPIENT_ANSWERED",
                "ответ получателя-наблюдателя",
                summary,
                _ownMetrics,
                _ownEvidenceIds,
                []);

            // The orchestrator result around this flow, assembled in the ordinary way.
            return Task.FromResult(OperationResult<LogicalOrchestratorResult>.Ok(new LogicalOrchestratorResult(
                request.ScenarioId,
                "conflicting-metric-recipient-flow",
                "RECIPIENT_ANSWERED",
                "ответ получателя-наблюдателя",
                request.Flags ?? new LogicalExecutionFlags(),
                flowResult)));
        }
    }

    // A session storage that stores nothing: the assistant needs it by contract, while this
    // check does not measure the session state.
    private sealed class E2ENullSessionStorage : ISessionStorage
    {
        public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
            => Task.FromResult(OperationResult<bool>.Ok(true));

        public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
            => Task.FromResult(OperationResult<AgentState>.Fail("Не сохраняется.", "NULL_STORAGE"));

        public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
            => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok((IReadOnlyList<string>)Array.Empty<string>()));
    }
}
