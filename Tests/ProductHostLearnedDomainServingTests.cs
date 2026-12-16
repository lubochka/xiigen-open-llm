// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ContinuousLearning;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using OrchestratorModel.Logical;
using ProductHost.CapabilityServing;
using ProductHost.LearnedDomainServing;
using Xunit.Abstractions;

/// <summary>
/// This test reads ONE familiar request through a REAL server brought up and looks at whether
/// it reached a real recipient. The server is brought up ONLY with the four paths of the learned profile:
/// the profile of the generated capability is not configured at all, so the proof cannot
/// be confused with an answer of the existing entry.
///
/// What this test CONSCIOUSLY does not do. It neither trains nor saves a single checkpoint:
/// only the already accepted state of the harness is used. It does not read the answer by a second
/// request: the verdict of the recipient must stand in THE SAME answer. And it does not compare "successful":
/// values are compared: the chosen lesson, the binding, the topic and the task content delivered verbatim.
///
/// WHAT IT DOES NOT COVER is named directly, so that the green is not read wider than what was done:
/// (a) the orchestration topic is checked through the server and, by a separate request, the Wiki recipient: in the same
///     answer stand its own verdict and the record read from the opened evidence index.
///     The translation recipient is admitted into the composition but did not answer through a call;
/// (b) the load, simultaneous calls and the cancellation of a call were not checked, although the cancellation code
///     is declared both in the composition and in the entry;
/// (c) the behaviour with a generated profile that is fit AT THE SAME TIME is not checked: its harness
///     is declared private inside another test, and this slice does not edit other tests.
/// </summary>
[Collection(ProductHostEnvironmentCollection.Name)]
public sealed class ProductHostLearnedDomainServingTests
{
    private readonly ITestOutputHelper _output;

    public ProductHostLearnedDomainServingTests(ITestOutputHelper output) => _output = output;

    // The test wording of the orchestration topic. The value is taken verbatim from the accepted harness
    // of part six: Tests/ExperimentBasedPromptDomainE2ETests.cs, line 1653. This wording is NOT in the training
    // of the memory: the training one ends with the word "plan" (in the same file, line 51), so
    // a match of the topic here means a transfer of what has already been learned and not repeated learning.
    private const string OrchestrationExamPrompt = "select an approval ledger execution plan now";

    // The task content of the orchestration topic; verbatim from the same place, line 1657. The training content
    // of the recipient is shorter by the word "audit", and this input is not in the training either.
    private const string OrchestrationExamTaskInput = "validate payment approval ledger audit";

    // The identifier of the lesson that the common topic selection memory must choose for this wording.
    // Verbatim from the same place, line 50; the same lesson is submitted to the common memory (in the same file, line 2124), and
    // the same expectation is already pinned by a green test of part six (in the same file, line 1891).
    private const string OrchestrationSelectorPairId = "E2E-T3";

    // The OWN verdict of the recipient of the orchestration topic. This value belongs to the recipient
    // itself: it is set by the product orchestrator of the orchestration plan
    // (42.ProjectWikiDomain/OrchestrationPlanOrchestrator.cs, lines 65 and 75). It has no public
    // constant, so the string is given here verbatim together with its address.
    //
    // Why TWO verdicts are compared and not one. The reading "the recipient's verdict" carries the verdict
    // of the recipient ITSELF, while the field "the verdict of the pass" carries the verdict of the connection
    // container (LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict). The first proves that the answer
    // was given precisely by the recipient of the orchestration topic and not by another admitted recipient; the second that
    // the container reached the state "the recipient answered". Both stand in ONE answer.
    private const string OrchestrationRecipientOwnVerdict = "ORCHESTRATION_PLAN_GENERATED";

    // The verbatim body of the learned plan retention lesson. The value is taken from the accepted harness:
    // Tests/ExperimentBasedPromptDomainE2ETests.cs, line 59; the same body is already pinned by a green
    // test of part six (in the same file, line 1823). It proves that the answer came from
    // the LOADED state and not from a common template.
    private const string OrchestrationRecipientLearnedBody = "Validate approval, then persist the ledger.";

    // The test wording of the Wiki topic. Verbatim from the accepted common harness
    // Tests/Fixtures/ExperimentFixes/v1/E2E/shared-composition/provenance.json, the list
    // exam_prompts_not_in_train. This wording is not in the common memory: the training pair E2E-T2
    // ends with the word "evidence" (shared-selector.checkpoint.json).
    private const string WikiExamPrompt = "train system boundary mapper using project evidence now";

    // The task content of the Wiki topic. Verbatim from the same harness, the field task_input of the recipient wiki.
    private const string WikiExamTaskInput = "Train system boundary mapper on API project evidence.";

    // The identifier of the Wiki lesson in the already saved common topic selection memory.
    private const string WikiSelectorPairId = "E2E-T2";

    // The Wiki orchestrator's own verdict when the check of its answer is passed. The value is set by
    // the orchestrator itself (42.ProjectWikiDomain/ProjectLocalWikiOrchestrator.cs, the branch passed).
    private const string WikiRecipientOwnVerdict = "PROJECT_WIKI_ANSWER_READY";

    // The record of the evidence index that the former readings of the same task content brought up
    // first from the opened root .xiigen/wiki-domain. The identifier is verbatim from
    // evidence/evidence-index.jsonl.
    private const string WikiSavedEvidenceId =
        "workleft:workleft-02-teaching-chinese-model-md:md:0003:13-08-26-workleft-02-2-2";

    // The fingerprint of the same saved chunk. It is written in the body of the index record and gets into
    // the human-readable answer only if the recipient read the opened composition and not a template.
    private const string WikiSavedEvidenceBodyMark =
        "source_sha256=76ef57a9a6b2fcc0bd2035122539c2b2422c395c0898db68476d0c65a1d2e45b";

    // The documentation version of the same saved index record.
    private const string WikiSavedDocumentationVersion = "workleft-rag-2026-08-16";

    // The name of the evidence file of this run. The evidence is written BEFORE the decisive assertions, so that the observed
    // values stay on disk even if the run turns red.
    private const string EvidenceFileName = "decisive-run-observations.md";

    // The name of the environment variable by which the evidence directory is redirected to the evidence folder of the current slice.
    //
    // Why it is needed. The default path leads into the TRACKED artifact of this series. When another
    // slice runs these tests (for example, to prove that its change did not break
    // the serving), the evidence would be appended to someone else's published file. This is how what was
    // published has already been spoiled twice. The variable gives the run its own output directory; it does not change the meaning of
    // the tests themselves, only the path of the write changes.
    private const string EvidenceRootVariableName = "ORDINARY_LEARNED_DOMAIN_SERVING_EVIDENCE_ROOT";

    [Fact(Timeout = 600_000)]
    public async Task RestoredLearnedDomains_AnswerThroughRealHostEntry_WithRecipientVerdictInTheSameResponse()
    {
        // The root of the repository: the paths of the state are counted from it and not from the build directory.
        var repositoryRoot = FindRepositoryRoot();

        // The four paths of the already ACCEPTED state. Not one of them is overwritten by this test.
        var selectorCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "shared-composition", "shared-selector.checkpoint.json");
        var orchestrationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection", "recipient.checkpoint.json");
        var translationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient", "translation.checkpoint.json");
        var wikiDomainRoot = Path.Combine(repositoryRoot, ".xiigen", "wiki-domain");

        // The conditions of the environment's meaningfulness: without the accepted state there would be nothing to check.
        Assert.True(File.Exists(selectorCheckpoint), $"нет принятой памяти выбора темы: {selectorCheckpoint}");
        Assert.True(File.Exists(orchestrationCheckpoint), $"нет принятого получателя оркестрации: {orchestrationCheckpoint}");
        Assert.True(File.Exists(translationCheckpoint), $"нет принятого переводческого получателя: {translationCheckpoint}");
        Assert.True(Directory.Exists(wikiDomainRoot), $"нет настоящего корня Wiki-домена: {wikiDomainRoot}");

        // The profile of the generated capability is removed from the environment for the time of this run and at the end
        // is returned as it was: the decisive condition is that the server is brought up ONLY by the learned profile.
        var savedCapabilityStateRoot = Environment.GetEnvironmentVariable(
            CapabilityServingHostConfiguration.StateRootEnvironmentName);
        Environment.SetEnvironmentVariable(CapabilityServingHostConfiguration.StateRootEnvironmentName, null);

        try
        {
            // The real server is brought up with exactly the four arguments of the learned profile. The first two
            // pairs are given by separate words, the second two through the equals sign: both
            // accepted forms of the setting are checked by one launch.
            await using var app = ProductHost.Program.CreateHost(
            [
                LearnedDomainServingHostConfiguration.SelectorCheckpointArgumentName,
                selectorCheckpoint,
                LearnedDomainServingHostConfiguration.OrchestrationRecipientCheckpointArgumentName,
                orchestrationCheckpoint,
                $"{LearnedDomainServingHostConfiguration.TranslationRecipientCheckpointArgumentName}={translationCheckpoint}",
                $"{LearnedDomainServingHostConfiguration.WikiRootArgumentName}={wikiDomainRoot}"
            ]);

            // The server really starts: this is a real launch and not a call of a handler.
            await app.StartAsync();

            try
            {
                // The only published loopback address; it is checked by the same rules
                // as in the existing test of this server.
                var address = ResolveSingleLoopbackAddress(app);

                // The client talks to the server for real, through the HTTP stack.
                using var client = new HttpClient { BaseAddress = address };

                // THE READINESS of the learned entry: the numbers of the composition and the honest flags of the boundaries.
                using var readiness = await client.GetAsync(LearnedDomainAspNetEndpointMapper.ReadinessPath);
                var readinessBody = await readiness.Content.ReadAsStringAsync();

                // ONE familiar request. The caller does not pass the scenario, the topic, the binding and the checkpoint:
                // there are exactly two strings in the body.
                using var response = await client.PostAsJsonAsync(
                    LearnedDomainAspNetEndpointMapper.ExecutionPath,
                    new
                    {
                        userPrompt = OrchestrationExamPrompt,
                        taskInput = OrchestrationExamTaskInput
                    });
                var responseBody = await response.Content.ReadAsStringAsync();

                // The contract of the existing entry is not replaced: its path is not mapped on this server.
                using var generatedEntry = await client.PostAsJsonAsync(
                    CapabilityServingAspNetEndpointMapper.ExecutionPath,
                    new
                    {
                        userRequest = "этот путь на обученном профиле отображён быть не должен",
                        scenarioId = LearnedPromptDomainDispatchFlow.ScenarioId
                    });

                // The answers are parsed once; further on only the values are read.
                using var readinessJson = JsonDocument.Parse(readinessBody);
                using var responseJson = JsonDocument.Parse(responseBody);
                var readinessRoot = readinessJson.RootElement;
                var responseRoot = responseJson.RootElement;

                // The observed values of all the decisive places are read defensively: an absent key is
                // "no value" and not an exception. Otherwise a red run would fail on the key instead of
                // showing the expected and the actual value.
                var observedVerdict = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.RecipientVerdictMetricKey);
                var observedPairId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.PairIdMetricKey);
                var observedBindingId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.BindingIdMetricKey);
                var observedDomainTag = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.DomainTagMetricKey);
                var observedFlowRef = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.FlowRefMetricKey);
                var observedDeliveredTaskInput = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey);
                var observedSourceCheckpointId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.SourceCheckpointIdMetricKey);
                var observedOverallVerdict = ReadString(responseRoot, "overallVerdict");
                var observedFinalHumanResult = ReadString(responseRoot, "finalHumanResult");
                var observedScenarioId = ReadString(responseRoot, "scenarioId");

                // The evidence is written BEFORE the assertions: the observations stay on disk with any outcome.
                WriteObservations(
                    repositoryRoot,
                    "решающий прогон — один знакомый запрос через настоящий сервер",
                    new[]
                    {
                        $"адрес сервера: {address}",
                        $"профиль генерируемой способности настроен: нет (переменная среды снята на время прогона)",
                        $"готовность: положение {(int)readiness.StatusCode}; тело {readinessBody}",
                        $"обращение: положение {(int)response.StatusCode}",
                        $"собственный вердикт получателя в показаниях: «{observedVerdict ?? "нет значения"}»; ожидалось «{OrchestrationRecipientOwnVerdict}»",
                        $"вердикт контейнера подключения: «{ReadString(responseRoot, "overallVerdict") ?? "нет значения"}»; ожидалось «{LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict}»",
                        $"выбранный урок: «{observedPairId ?? "нет значения"}»; ожидалось «{OrchestrationSelectorPairId}»",
                        $"привязка обработчика: «{observedBindingId ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.OrchestrationBindingId}»",
                        $"тема обработчика: «{observedDomainTag ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.OrchestrationDomainTag}»",
                        $"ссылка маршрута: «{observedFlowRef ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.OrchestrationFlowRef}»",
                        $"доставленное содержимое задачи: «{observedDeliveredTaskInput ?? "нет значения"}»; ожидалось «{OrchestrationExamTaskInput}»",
                        $"исходная контрольная точка селектора: «{observedSourceCheckpointId ?? "нет значения"}»",
                        $"вердикт прохода: «{observedOverallVerdict ?? "нет значения"}»",
                        $"сценарий: «{observedScenarioId ?? "нет значения"}»",
                        $"человеческий ответ получателя (дословно): «{observedFinalHumanResult ?? "нет значения"}»",
                        $"путь существующего входа генерируемой способности: положение {(int)generatedEntry.StatusCode}; ожидалось 404",
                        "опознаватель проекта Wiki берётся из имени каталога, который содержит настроенный корень Wiki, и ОТЛИЧАЕТСЯ от дословной строки принятой оснастки; ни одно решающее утверждение от него не зависит",
                        "агентские сессии на этом входе не сохраняются: это объявлено числом готовности и строкой границы"
                    });

                // THE DECISIVE assertions are comparisons BY VALUE. They stand first, so that a red run
                // shows the expected and the actual value and not a general refusal code.
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                // The answer came from the REAL recipient of the orchestration topic: in THE SAME answer stands
                // its OWN verdict. Another admitted recipient would have put its own one here,
                // so this comparison distinguishes the recipients and not only the success of the pass.
                Assert.Equal(OrchestrationRecipientOwnVerdict, observedVerdict);

                // The lesson was chosen by the loaded memory: the main witness that it was precisely the memory that decided.
                Assert.Equal(OrchestrationSelectorPairId, observedPairId);

                // The binding and the topic were assigned by the catalogue on the server side and not by the caller.
                Assert.Equal(LearnedDomainTargetCatalog.OrchestrationBindingId, observedBindingId);
                Assert.Equal(LearnedDomainTargetCatalog.OrchestrationDomainTag, observedDomainTag);
                Assert.Equal(LearnedDomainTargetCatalog.OrchestrationFlowRef, observedFlowRef);

                // The delivery is checked by the task content passed verbatim and not by the word "successful".
                Assert.Equal(OrchestrationExamTaskInput, observedDeliveredTaskInput);

                // The verdict of the pass and the scenario are the product values of the connection container.
                Assert.Equal(LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict, observedOverallVerdict);
                Assert.Equal(LearnedPromptDomainDispatchFlow.ScenarioId, observedScenarioId);

                // An empty answer carries no learning: an answer must not be substituted for the recipient.
                Assert.False(string.IsNullOrWhiteSpace(observedFinalHumanResult), "получатель дал пустой ответ");

                // The answer is the LEARNED plan retention body from the loaded state and not a common
                // template: the comparison goes by the verbatim body of the accepted lesson.
                Assert.Contains(OrchestrationRecipientLearnedBody, observedFinalHumanResult!, StringComparison.Ordinal);

                // The contract of the existing entry is neither replaced nor faked: its path is not mapped.
                Assert.Equal(HttpStatusCode.NotFound, generatedEntry.StatusCode);

                // The readiness flags in the BODY of the answer are all negative: this is a delivery of a saved
                // capability and not the readiness of the product, training or the quality of the model.
                Assert.True(responseRoot.GetProperty("learnedDomainServingReady").GetBoolean());
                Assert.False(responseRoot.GetProperty("productReady").GetBoolean());
                Assert.False(responseRoot.GetProperty("performsTraining").GetBoolean());
                Assert.False(responseRoot.GetProperty("dpoReady").GetBoolean());
                Assert.False(responseRoot.GetProperty("teacherReady").GetBoolean());
                Assert.False(responseRoot.GetProperty("sessionPersistenceAvailable").GetBoolean());

                // The same flags in the HEADERS of the answer: the server's guard works on the new entry too.
                Assert.Equal("false", Assert.Single(response.Headers.GetValues("X-XIIGen-Product-Ready")));
                Assert.Equal("false", Assert.Single(response.Headers.GetValues("X-XIIGen-Performs-Training")));
                Assert.Equal("false", Assert.Single(response.Headers.GetValues("X-XIIGen-DPO-Ready")));
                Assert.Equal("false", Assert.Single(response.Headers.GetValues("X-XIIGen-Teacher-Ready")));

                // THE READINESS: the choice of the recipient is a fact of the composition and not a word in the name of the entry.
                Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
                Assert.True(readinessRoot.GetProperty("learnedDomainServingReady").GetBoolean());
                Assert.False(readinessRoot.GetProperty("productReady").GetBoolean());
                Assert.False(readinessRoot.GetProperty("performsTraining").GetBoolean());
                Assert.False(readinessRoot.GetProperty("dpoReady").GetBoolean());
                Assert.False(readinessRoot.GetProperty("teacherReady").GetBoolean());
                Assert.False(readinessRoot.GetProperty("sessionPersistenceAvailable").GetBoolean());
                Assert.Equal(3, readinessRoot.GetProperty("admittedRecipientCount").GetInt32());
                Assert.Equal(3, readinessRoot.GetProperty("catalogRowCount").GetInt32());

                // The identity of the decisive state in the answer and in the readiness is one and the same.
                Assert.Equal(
                    readinessRoot.GetProperty("selectorSourceCheckpointId").GetString(),
                    observedSourceCheckpointId);

                // The human-readable panel of the run: the expected and the actual side by side.
                _output.WriteLine("решающий прогон обученного входа");
                _output.WriteLine($"  собственный вердикт получателя: ожидалось «{OrchestrationRecipientOwnVerdict}», получено «{observedVerdict}»");
                _output.WriteLine($"  вердикт контейнера подключения: ожидалось «{LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict}», получено «{observedOverallVerdict}»");
                _output.WriteLine($"  выбранный урок: ожидалось «{OrchestrationSelectorPairId}», получено «{observedPairId}»");
                _output.WriteLine($"  привязка: ожидалось «{LearnedDomainTargetCatalog.OrchestrationBindingId}», получено «{observedBindingId}»");
                _output.WriteLine($"  доставлено дословно: ожидалось «{OrchestrationExamTaskInput}», получено «{observedDeliveredTaskInput}»");
                _output.WriteLine($"  ответ получателя: «{observedFinalHumanResult}»");
                _output.WriteLine($"  путь существующего входа: {(int)generatedEntry.StatusCode} (ожидалось 404)");
            }
            finally
            {
                // The server is stopped in any case: a hanging listener would spoil the neighbouring runs.
                await app.StopAsync();
            }
        }
        finally
        {
            // The environment variable is returned exactly to its former state.
            Environment.SetEnvironmentVariable(
                CapabilityServingHostConfiguration.StateRootEnvironmentName,
                savedCapabilityStateRoot);
        }
    }

    /// <summary>
    /// A negative case of the same work: serving an already accepted state does NOT train, and an error
    /// of the native load must NOT switch the server to another profile. When the profile
    /// of the learned entry is configured but the state is unfit or is given by half, the server must
    /// honestly NOT come up, with a named reason. It is forbidden to start quietly with one generated entry or
    /// to come up with the learned entry without some of the recipients.
    ///
    /// What this case does NOT prove is named honestly: it checks three unfit settings with
    /// the profile of the generated capability NOT configured. It does not check the behaviour with a generated
    /// profile that is fit AT THE SAME TIME: the harness of the generated profile is declared private
    /// inside the test of the existing entry, and this slice does not edit other tests.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public async Task BrokenLearnedState_StopsStartupWithNamedReason_InsteadOfSilentlySwitchingProfile()
    {
        // The root of the repository: the paths of the state are counted from it.
        var repositoryRoot = FindRepositoryRoot();

        // The fit paths of three of the four values of the profile; only the first will be substituted.
        var orchestrationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection", "recipient.checkpoint.json");
        var translationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient", "translation.checkpoint.json");
        var wikiDomainRoot = Path.Combine(repositoryRoot, ".xiigen", "wiki-domain");

        // An EXISTING file that is knowingly NOT a saved state. An ordinary file of the repository
        // is taken, so that this test does not create a single temporary file.
        var existingNonCheckpointFile = Path.Combine(repositoryRoot, "AGENTS.md");

        // A knowingly absent path inside the existing evidence directory of this slice.
        var missingCheckpointFile = Path.Combine(
            repositoryRoot, "artifacts", "ordinary-learned-domain-serving-entry", "no-such-checkpoint.json");

        // The conditions of meaningfulness: the substitute file exists, and the absent one really does not.
        Assert.True(File.Exists(existingNonCheckpointFile), $"нет файла для подмены: {existingNonCheckpointFile}");
        Assert.False(File.Exists(missingCheckpointFile), $"файл подмены не должен существовать: {missingCheckpointFile}");

        // The profile of the generated capability is removed for the time of the run and is returned at the end.
        var savedCapabilityStateRoot = Environment.GetEnvironmentVariable(
            CapabilityServingHostConfiguration.StateRootEnvironmentName);
        Environment.SetEnvironmentVariable(CapabilityServingHostConfiguration.StateRootEnvironmentName, null);

        // The observations are collected into a list and written into the evidence BEFORE the decisive assertions.
        var observed = new List<string>();

        try
        {
            // Case 1 of 3: all four paths are given, but the topic selection memory is not a state.
            var brokenContent = await CaptureStartupFailureAsync(
            [
                LearnedDomainServingHostConfiguration.SelectorCheckpointArgumentName,
                existingNonCheckpointFile,
                LearnedDomainServingHostConfiguration.OrchestrationRecipientCheckpointArgumentName,
                orchestrationCheckpoint,
                $"{LearnedDomainServingHostConfiguration.TranslationRecipientCheckpointArgumentName}={translationCheckpoint}",
                $"{LearnedDomainServingHostConfiguration.WikiRootArgumentName}={wikiDomainRoot}"
            ]);

            // The observation of case 1 is recorded verbatim: the kind of the exception and its text.
            observed.Add($"случай 1 — негодное содержимое состояния: {DescribeFailure(brokenContent)}");

            // Case 2 of 3: only a half of the profile is given, two paths out of four.
            var incompleteProfile = await CaptureStartupFailureAsync(
            [
                LearnedDomainServingHostConfiguration.SelectorCheckpointArgumentName,
                orchestrationCheckpoint,
                $"{LearnedDomainServingHostConfiguration.WikiRootArgumentName}={wikiDomainRoot}"
            ]);

            // The observation of case 2.
            observed.Add($"случай 2 — неполный профиль (2 из 4): {DescribeFailure(incompleteProfile)}");

            // Case 3 of 3: all four paths are given, but one state file is not on disk.
            var missingFile = await CaptureStartupFailureAsync(
            [
                LearnedDomainServingHostConfiguration.SelectorCheckpointArgumentName,
                missingCheckpointFile,
                LearnedDomainServingHostConfiguration.OrchestrationRecipientCheckpointArgumentName,
                orchestrationCheckpoint,
                $"{LearnedDomainServingHostConfiguration.TranslationRecipientCheckpointArgumentName}={translationCheckpoint}",
                $"{LearnedDomainServingHostConfiguration.WikiRootArgumentName}={wikiDomainRoot}"
            ]);

            // The observation of case 3.
            observed.Add($"случай 3 — отсутствующий файл состояния: {DescribeFailure(missingFile)}");

            // The evidence is written BEFORE the assertions: the observations stay on disk with any outcome.
            WriteObservations(
                repositoryRoot,
                "отрицательный случай — ошибка родной загрузки не переключает профиль",
                observed);

            // THE DECISIVE ONE: in not one case did the server come up. A null reference would mean that
            // the application was created, that is, that the profile was silently replaced by another.
            Assert.NotNull(brokenContent);
            Assert.NotNull(incompleteProfile);
            Assert.NotNull(missingFile);

            // The unfit CONTENT of the state is named as the reason of the learned entry: this is a refusal of building
            // the composition and not a general "it did not work out" and not a move to another profile.
            Assert.Equal(
                LearnedDomainServingCompositionRoot.SelectorRestoreFailedErrorCode,
                brokenContent!.Message);

            // An incomplete profile and an absent file are a refusal of the CONFIGURATION, by the same kind
            // of exception with which the server refuses today too on an unfit generated profile.
            Assert.IsType<ArgumentException>(incompleteProfile);
            Assert.IsType<ArgumentException>(missingFile);

            // A human panel of the run.
            _output.WriteLine("отрицательный случай обученного входа");
            _output.WriteLine($"  негодное содержимое: {DescribeFailure(brokenContent)}");
            _output.WriteLine($"  неполный профиль: {DescribeFailure(incompleteProfile)}");
            _output.WriteLine($"  отсутствующий файл: {DescribeFailure(missingFile)}");
        }
        finally
        {
            // The environment variable is returned exactly to its former state.
            Environment.SetEnvironmentVariable(
                CapabilityServingHostConfiguration.StateRootEnvironmentName,
                savedCapabilityStateRoot);
        }
    }

    /// <summary>
    /// The choice of the server profile is made AT THE ENTRY of the launch: before the environment of the replay
    /// verification is prepared and before the profile of the generated capability is resolved. The learned branch does not use
    /// the replay verification capability at all, so a present but UNFIT setting
    /// of the replay verification must not stop a launch that does not need someone else's state.
    ///
    /// Exactly two cases are checked: the learned profile with an unfit setting of the replay verification,
    /// where the application is created and the familiar request answers with the former decisive values; and a full
    /// absence of profiles, where the former configuration refusal stays, as today.
    /// </summary>
    [Fact(Timeout = 600_000)]
    public async Task LearnedProfileOnly_StartsDespiteInvalidReplayVerificationSetting_AndKeepsDecisiveValues()
    {
        // The root of the repository: the paths of the state are counted from it.
        var repositoryRoot = FindRepositoryRoot();

        // The same four paths of the already accepted state as in the decisive case.
        var selectorCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "shared-composition", "shared-selector.checkpoint.json");
        var orchestrationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection", "recipient.checkpoint.json");
        var translationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient", "translation.checkpoint.json");
        var wikiDomainRoot = Path.Combine(repositoryRoot, ".xiigen", "wiki-domain");

        // The former values of two environment variables are kept and returned in the finally block.
        var savedCapabilityStateRoot = Environment.GetEnvironmentVariable(
            CapabilityServingHostConfiguration.StateRootEnvironmentName);
        var savedReplayKey = Environment.GetEnvironmentVariable(
            ServerOwnedLogicalCapabilityReplayVerificationComposition.HmacKeyEnvironmentName);

        // The profile of the generated capability is removed: only the learned profile is configured.
        Environment.SetEnvironmentVariable(CapabilityServingHostConfiguration.StateRootEnvironmentName, null);

        // The setting of the replay verification is PRESENT and knowingly UNFIT: this is not an empty value, that
        // is, the former launch logic did refuse on it and did not consider the setting absent.
        Environment.SetEnvironmentVariable(
            ServerOwnedLogicalCapabilityReplayVerificationComposition.HmacKeyEnvironmentName,
            "эта-настройка-проверки-повторов-заведомо-негодна");

        // The observations are collected and written into the evidence BEFORE the decisive assertions.
        var observed = new List<string>();

        try
        {
            // Case 2 of 2 is performed first, while the server is not up: there is not a single profile.
            Environment.SetEnvironmentVariable(
                ServerOwnedLogicalCapabilityReplayVerificationComposition.HmacKeyEnvironmentName,
                null);
            var withoutAnyProfile = Record.Exception(() => ProductHost.Program.CreateHostFromProcessEnvironment([]));

            // The observation of the case without profiles.
            observed.Add($"без профилей: {DescribeFailure(withoutAnyProfile)}");

            // The unfit setting of the replay verification is returned to its place for case 1.
            Environment.SetEnvironmentVariable(
                ServerOwnedLogicalCapabilityReplayVerificationComposition.HmacKeyEnvironmentName,
                "эта-настройка-проверки-повторов-заведомо-негодна");

            // Case 1 of 2: the application is created by THE SAME launch entry as in live use.
            await using var app = ProductHost.Program.CreateHostFromProcessEnvironment(
            [
                LearnedDomainServingHostConfiguration.SelectorCheckpointArgumentName,
                selectorCheckpoint,
                LearnedDomainServingHostConfiguration.OrchestrationRecipientCheckpointArgumentName,
                orchestrationCheckpoint,
                $"{LearnedDomainServingHostConfiguration.TranslationRecipientCheckpointArgumentName}={translationCheckpoint}",
                $"{LearnedDomainServingHostConfiguration.WikiRootArgumentName}={wikiDomainRoot}"
            ]);

            // The server starts for real.
            await app.StartAsync();

            try
            {
                // The same single loopback address and the same familiar request.
                using var client = new HttpClient { BaseAddress = ResolveSingleLoopbackAddress(app) };
                using var response = await client.PostAsJsonAsync(
                    LearnedDomainAspNetEndpointMapper.ExecutionPath,
                    new
                    {
                        userPrompt = OrchestrationExamPrompt,
                        taskInput = OrchestrationExamTaskInput
                    });

                // The answer is parsed once; further on only the values are read.
                using var responseJson = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                var responseRoot = responseJson.RootElement;

                // The same decisive places are read by the same defensive rule.
                var observedVerdict = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.RecipientVerdictMetricKey);
                var observedPairId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.PairIdMetricKey);
                var observedBindingId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.BindingIdMetricKey);
                var observedDeliveredTaskInput = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey);
                var observedOverallVerdict = ReadString(responseRoot, "overallVerdict");

                // The observations of case 1.
                observed.Add($"обученный профиль при негодной настройке проверки повторов: приложение создано, обращение {(int)response.StatusCode}");
                observed.Add($"собственный вердикт получателя: «{observedVerdict ?? "нет значения"}»; ожидалось «{OrchestrationRecipientOwnVerdict}»");
                observed.Add($"вердикт контейнера подключения: «{observedOverallVerdict ?? "нет значения"}»; ожидалось «{LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict}»");
                observed.Add($"выбранный урок: «{observedPairId ?? "нет значения"}»; ожидалось «{OrchestrationSelectorPairId}»");
                observed.Add($"привязка обработчика: «{observedBindingId ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.OrchestrationBindingId}»");
                observed.Add($"доставленное содержимое задачи: «{observedDeliveredTaskInput ?? "нет значения"}»; ожидалось «{OrchestrationExamTaskInput}»");

                // The evidence is written BEFORE the assertions.
                WriteObservations(
                    repositoryRoot,
                    "выбор профиля на входе запуска — негодная настройка проверки повторов не останавливает обученный вход",
                    observed);

                // THE DECISIVE assertions are comparisons BY VALUE.
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(OrchestrationRecipientOwnVerdict, observedVerdict);
                Assert.Equal(LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict, observedOverallVerdict);
                Assert.Equal(OrchestrationSelectorPairId, observedPairId);
                Assert.Equal(LearnedDomainTargetCatalog.OrchestrationBindingId, observedBindingId);
                Assert.Equal(OrchestrationExamTaskInput, observedDeliveredTaskInput);

                // Without profiles the former configuration refusal stays the former kind of exception.
                Assert.NotNull(withoutAnyProfile);
                Assert.IsType<ArgumentException>(withoutAnyProfile);

                // A human panel of the run.
                _output.WriteLine("выбор профиля на входе запуска");
                _output.WriteLine($"  без профилей: {DescribeFailure(withoutAnyProfile)}");
                _output.WriteLine($"  обученный профиль при негодной настройке проверки повторов: обращение {(int)response.StatusCode}, урок «{observedPairId}»");
            }
            finally
            {
                // The server is stopped in any case.
                await app.StopAsync();
            }
        }
        finally
        {
            // Both environment variables are returned exactly to their former state.
            Environment.SetEnvironmentVariable(
                CapabilityServingHostConfiguration.StateRootEnvironmentName,
                savedCapabilityStateRoot);
            Environment.SetEnvironmentVariable(
                ServerOwnedLogicalCapabilityReplayVerificationComposition.HmacKeyEnvironmentName,
                savedReplayKey);
        }
    }

    /// <summary>
    /// One ordinary request of the Wiki topic through the same real server and the same four paths of the already
    /// opened full composition. The request must reach the Wiki recipient: in the same answer stand
    /// its own verdict and a chunk of the state read from the opened evidence index.
    /// The readiness number "three" is not this proof. The translation recipient is not called by this
    /// request and is not asserted here. There is no training.
    /// </summary>
    [Fact(Timeout = 600_000)]
    public async Task SavedWikiComposition_AnswersThroughRealHostEntry_WithRecipientVerdictAndReadState()
    {
        // The root of the repository: the paths of the state are counted from it and not from the build directory.
        var repositoryRoot = FindRepositoryRoot();

        // The same four paths of the already accepted full composition. Not one is overwritten by this test.
        var selectorCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "shared-composition", "shared-selector.checkpoint.json");
        var orchestrationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "first-connection", "recipient.checkpoint.json");
        var translationCheckpoint = Path.Combine(
            repositoryRoot, "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient", "translation.checkpoint.json");
        var wikiDomainRoot = Path.Combine(repositoryRoot, ".xiigen", "wiki-domain");

        // The conditions of meaningfulness: without the accepted state there would be no reading to check.
        Assert.True(File.Exists(selectorCheckpoint), $"нет принятой памяти выбора темы: {selectorCheckpoint}");
        Assert.True(File.Exists(orchestrationCheckpoint), $"нет принятого получателя оркестрации: {orchestrationCheckpoint}");
        Assert.True(File.Exists(translationCheckpoint), $"нет принятого переводческого получателя: {translationCheckpoint}");
        Assert.True(Directory.Exists(wikiDomainRoot), $"нет настоящего корня Wiki-домена: {wikiDomainRoot}");

        // The profile of the generated capability is removed for the time of the run and returned at the end.
        var savedCapabilityStateRoot = Environment.GetEnvironmentVariable(
            CapabilityServingHostConfiguration.StateRootEnvironmentName);
        Environment.SetEnvironmentVariable(CapabilityServingHostConfiguration.StateRootEnvironmentName, null);

        try
        {
            // The real server is brought up with the same four arguments of the learned profile.
            await using var app = ProductHost.Program.CreateHost(
            [
                LearnedDomainServingHostConfiguration.SelectorCheckpointArgumentName,
                selectorCheckpoint,
                LearnedDomainServingHostConfiguration.OrchestrationRecipientCheckpointArgumentName,
                orchestrationCheckpoint,
                $"{LearnedDomainServingHostConfiguration.TranslationRecipientCheckpointArgumentName}={translationCheckpoint}",
                $"{LearnedDomainServingHostConfiguration.WikiRootArgumentName}={wikiDomainRoot}"
            ]);

            // The server really starts: this is a real launch and not a call of a handler.
            await app.StartAsync();

            try
            {
                // The only published loopback address.
                var address = ResolveSingleLoopbackAddress(app);

                // The client talks to the server for real, through the HTTP stack.
                using var client = new HttpClient { BaseAddress = address };

                // ONE familiar request of the Wiki topic. The caller does not pass the scenario, the topic and the binding.
                using var response = await client.PostAsJsonAsync(
                    LearnedDomainAspNetEndpointMapper.ExecutionPath,
                    new
                    {
                        userPrompt = WikiExamPrompt,
                        taskInput = WikiExamTaskInput
                    });
                var responseBody = await response.Content.ReadAsStringAsync();

                // The answer is parsed once; further on only the values are read.
                using var responseJson = JsonDocument.Parse(responseBody);
                var responseRoot = responseJson.RootElement;

                // The decisive places are read defensively: an absent key is "no value".
                var observedVerdict = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.RecipientVerdictMetricKey);
                var observedPairId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.PairIdMetricKey);
                var observedBindingId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.BindingIdMetricKey);
                var observedDomainTag = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.DomainTagMetricKey);
                var observedFlowRef = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.FlowRefMetricKey);
                var observedRecipientFlowId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.RecipientFlowIdMetricKey);
                var observedDeliveredTaskInput = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey);
                var observedSourceCheckpointId = ReadMetric(responseRoot, LearnedPromptDomainDispatchFlow.SourceCheckpointIdMetricKey);
                var observedWikiDomainRoot = ReadMetric(responseRoot, "wiki_domain_root");
                var observedDocumentationVersion = ReadMetric(responseRoot, "documentation_version");
                var observedOverallVerdict = ReadString(responseRoot, "overallVerdict");
                var observedFinalHumanResult = ReadString(responseRoot, "finalHumanResult");
                var observedScenarioId = ReadString(responseRoot, "scenarioId");
                var observedEvidenceIds = ReadStringArray(responseRoot, "evidenceIds");

                // The evidence is written BEFORE the assertions: the observations stay on disk with any outcome.
                WriteObservations(
                    repositoryRoot,
                    "один знакомый запрос темы Wiki через настоящий сервер — вердикт получателя и прочитанное состояние",
                    new[]
                    {
                        $"адрес сервера: {address}",
                        $"обращение: положение {(int)response.StatusCode}",
                        $"собственный вердикт Wiki-получателя: «{observedVerdict ?? "нет значения"}»; ожидалось «{WikiRecipientOwnVerdict}»",
                        $"вердикт контейнера подключения: «{observedOverallVerdict ?? "нет значения"}»; ожидалось «{LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict}»",
                        $"выбранный урок: «{observedPairId ?? "нет значения"}»; ожидалось «{WikiSelectorPairId}»",
                        $"привязка обработчика: «{observedBindingId ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.WikiBindingId}»",
                        $"тема обработчика: «{observedDomainTag ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.WikiDomainTag}»",
                        $"ссылка маршрута: «{observedFlowRef ?? "нет значения"}»; ожидалось «{LearnedDomainTargetCatalog.WikiFlowRef}»",
                        $"поток внутри получателя: «{observedRecipientFlowId ?? "нет значения"}»; ожидалось «{ProjectWikiDomain.ProjectLocalWikiOrchestrator.FlowId}»",
                        $"доставленное содержимое задачи: «{observedDeliveredTaskInput ?? "нет значения"}»; ожидалось «{WikiExamTaskInput}»",
                        $"исходная контрольная точка селектора: «{observedSourceCheckpointId ?? "нет значения"}»",
                        $"корень Wiki, прочитанный получателем: «{observedWikiDomainRoot ?? "нет значения"}»; ожидался открытый корень «{wikiDomainRoot}»",
                        $"версия документации прочитанной записи: «{observedDocumentationVersion ?? "нет значения"}»; ожидалось «{WikiSavedDocumentationVersion}»",
                        $"улик в ответе: {observedEvidenceIds.Length}; ожидалась запись «{WikiSavedEvidenceId}»",
                        $"человеческий ответ получателя содержит сохранённый отпечаток: {(observedFinalHumanResult?.Contains(WikiSavedEvidenceBodyMark, StringComparison.Ordinal) == true ? "да" : "нет")}",
                        $"обучение в этом проходе: {(responseRoot.TryGetProperty("performsTraining", out var trains) && trains.ValueKind == JsonValueKind.False ? "нет" : "значение не ложно")}",
                        $"человеческий ответ получателя (дословно): «{observedFinalHumanResult ?? "нет значения"}»"
                    });

                // The answer came over the network and is parsed as a successful pass.
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                // The own verdict belongs to the Wiki orchestrator and not to the orchestration recipient.
                Assert.Equal(WikiRecipientOwnVerdict, observedVerdict);

                // The lesson was chosen by the loaded common memory: this is a Wiki pair and not an orchestration pair.
                Assert.Equal(WikiSelectorPairId, observedPairId);

                // The binding and the topic were assigned by the catalogue on the server side.
                Assert.Equal(LearnedDomainTargetCatalog.WikiBindingId, observedBindingId);
                Assert.Equal(LearnedDomainTargetCatalog.WikiDomainTag, observedDomainTag);
                Assert.Equal(LearnedDomainTargetCatalog.WikiFlowRef, observedFlowRef);

                // Inside the answer stands the flow of the Wiki orchestrator itself.
                Assert.Equal(ProjectWikiDomain.ProjectLocalWikiOrchestrator.FlowId, observedRecipientFlowId);

                // The delivery is checked by the task content passed verbatim.
                Assert.Equal(WikiExamTaskInput, observedDeliveredTaskInput);

                // The verdict of the pass and the scenario are the values of the connection container.
                Assert.Equal(LearnedPromptDomainDispatchFlow.RecipientAnsweredVerdict, observedOverallVerdict);
                Assert.Equal(LearnedPromptDomainDispatchFlow.ScenarioId, observedScenarioId);

                // The answer carries a chunk read from the opened evidence index and not an empty template.
                Assert.False(string.IsNullOrWhiteSpace(observedFinalHumanResult), "Wiki-получатель дал пустой ответ");
                Assert.Contains(WikiSavedEvidenceBodyMark, observedFinalHumanResult, StringComparison.Ordinal);
                Assert.Contains(WikiSavedEvidenceId, observedFinalHumanResult, StringComparison.Ordinal);

                // The same saved record stands in the evidence list of the same answer.
                Assert.Contains(WikiSavedEvidenceId, observedEvidenceIds);

                // The root that the recipient read is that very opened root of the composition.
                Assert.Equal(wikiDomainRoot, observedWikiDomainRoot);

                // The documentation version is taken from the same saved index record.
                Assert.Equal(WikiSavedDocumentationVersion, observedDocumentationVersion);

                // This pass trained nothing.
                Assert.False(responseRoot.GetProperty("performsTraining").GetBoolean());

                // A human panel of the run.
                _output.WriteLine("запрос темы Wiki через настоящий сервер");
                _output.WriteLine($"  собственный вердикт получателя: ожидалось «{WikiRecipientOwnVerdict}», получено «{observedVerdict}»");
                _output.WriteLine($"  выбранный урок: ожидалось «{WikiSelectorPairId}», получено «{observedPairId}»");
                _output.WriteLine($"  прочитанная запись указателя: «{WikiSavedEvidenceId}»");
                _output.WriteLine($"  сохранённый отпечаток в ответе: «{WikiSavedEvidenceBodyMark}»");
            }
            finally
            {
                // The server is stopped in any case: a hanging listener would spoil the neighbouring runs.
                await app.StopAsync();
            }
        }
        finally
        {
            // The environment variable is returned exactly to its former state.
            Environment.SetEnvironmentVariable(
                CapabilityServingHostConfiguration.StateRootEnvironmentName,
                savedCapabilityStateRoot);
        }
    }

    // An attempt to bring up the server with the given arguments. It returns the launch exception or a null
    // reference if the server was assembled after all; the assembled application is closed in this case.
    private static async Task<Exception?> CaptureStartupFailureAsync(string[] args)
    {
        // The created application is declared in advance: on an unexpected success it has to be closed.
        Microsoft.AspNetCore.Builder.WebApplication? created = null;

        // The exception is intercepted without a taxonomy of its own: what matters is the fact itself and its text.
        var exception = Record.Exception(() => created = ProductHost.Program.CreateHost(args));

        // An unexpected success is a leak of a listener, so the application is closed at once.
        if (created is not null)
            await created.DisposeAsync();

        // What goes outside is the intercepted exception, or a null reference on success.
        return exception;
    }

    // A human-readable record of one launch outcome: the kind of the exception and its text, or "the server came up".
    private static string DescribeFailure(Exception? exception)
        // A null reference means that the launch did NOT fail, and this is precisely the forbidden outcome.
        => exception is null
            ? "сервер поднялся (запрещённый исход: профиль молча подменён)"
            : $"{exception.GetType().Name}: {exception.Message}";

    // Reading one number of the trace from the answer. An absent key is "no value" and not an exception:
    // this way a red run shows the expected and the actual and does not fail on the parsing.
    private static string? ReadMetric(JsonElement root, string key)
        => root.TryGetProperty("metrics", out var metrics) &&
           metrics.ValueKind == JsonValueKind.Object &&
           metrics.TryGetProperty(key, out var value) &&
           value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // Reading one top-level string of the answer by the same defensive rule.
    private static string? ReadString(JsonElement root, string propertyName)
        => root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // Reading a list of top-level strings. An absent field or a non-list is an empty list,
    // so that a red run shows the absence of the expected evidence and does not fail on the parsing.
    private static string[] ReadStringArray(JsonElement root, string propertyName)
    {
        // There is no field or it is not a list: there is nothing from which to read separate strings.
        if (!root.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.Array)
            return [];

        // The strings are collected only from string elements; another value is skipped.
        var items = new List<string>();
        foreach (var item in value.EnumerateArray())
        {
            // A non-string element of the list does not count as evidence.
            if (item.ValueKind != JsonValueKind.String)
                continue;

            // A null reference is not put into the list.
            var text = item.GetString();
            if (text is not null)
                items.Add(text);
        }

        // The ready list of observed strings goes outside.
        return items.ToArray();
    }

    // The only published loopback address: the same rule as in the existing
    // test of this server.
    private static Uri ResolveSingleLoopbackAddress(Microsoft.AspNetCore.Builder.WebApplication app)
    {
        // The server is taken from the composition of the application and not guessed by the port.
        var server = app.Services.GetRequiredService<IServer>();

        // The list of published addresses must be declared by the server.
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses
            ?? throw new InvalidOperationException("ProductHost did not publish an address.");

        // There must be exactly one address: a second listener would mean a foreign setting.
        var published = Assert.Single(addresses);

        // The address string is parsed as an absolute link.
        var address = new Uri(published, UriKind.Absolute);

        // The scheme must be ordinary HTTP: this local entry offers no encryption.
        Assert.Equal(Uri.UriSchemeHttp, address.Scheme);

        // The host must be the numeric loopback address and not an external name.
        Assert.True(IPAddress.TryParse(address.Host, out var ipAddress));
        Assert.True(IPAddress.IsLoopback(ipAddress));

        // The port must be chosen by the kernel: a zero port would mean an unfinished binding.
        Assert.True(address.Port > 0);
        return address;
    }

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

    // The evidence is appended and not overwritten: the runs do not erase each other's observations.
    private static void WriteObservations(string repositoryRoot, string title, IReadOnlyList<string> lines)
    {
        // The evidence directory of this slice; it is created once, an existing one is not overwritten. If
        // the environment variable is set, the write goes into its directory, and the tracked artifact of the series stays
        // untouched; without the variable the path is the former one, that is, nothing changes by default.
        var redirected = Environment.GetEnvironmentVariable(EvidenceRootVariableName);
        var directory = string.IsNullOrWhiteSpace(redirected)
            ? Path.Combine(repositoryRoot, "artifacts", "ordinary-learned-domain-serving-entry")
            : redirected;
        Directory.CreateDirectory(directory);

        // The evidence file of this run.
        var path = Path.Combine(directory, EvidenceFileName);

        // The block is assembled in memory: a header with the time, then the observed strings.
        var builder = new StringBuilder();

        // An empty line is put BEFORE a new block, so that the tail of the file stays even.
        if (File.Exists(path) && new FileInfo(path).Length > 0)
            builder.Append('\n');

        // The header of the block names the observation and the time of the run by the clock of universal time.
        builder.Append("## ").Append(title).Append(" — ")
            .Append(DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))
            .Append(" UTC\n\n");

        // Each observed string is written as a separate item of the list.
        foreach (var line in lines)
            builder.Append("- ").Append(line).Append('\n');

        // The appending goes without a byte order mark: this way the whitespace gate stays green.
        File.AppendAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
