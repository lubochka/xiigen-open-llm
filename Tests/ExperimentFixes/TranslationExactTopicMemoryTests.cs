// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "the known meanings of a word do not overwrite
// each other" (the assignment FIX-P51-TOPIC of section 3 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 105-late-learning-transfer-plan-2026-10-30.md; the basis is the experiment about the topic
// of a word P51-PRIMARY-01, subcase P51.1).
//
// What is checked here, in human terms. The translator keeps an exact memory
// "this source text is translated so". The address of a cell was formerly ONLY
// the text of the source. So the lesson "bank in the finance topic is банк" (financial bank) and the lesson
// "bank in the river topic is берег" (river bank) landed in one cell: the second lesson overwrote
// the first one, and a request in the finance topic was answered "берег" (river bank), that is, the
// opposite known meaning was given out as the right one. The topic took no part in the reading
// at all, although it came in the request and was even passed to the reading method.
//
// The fix chosen by the plan: the address of a cell becomes the PAIR "topic and
// source". Both lessons about one word live side by side, the request chooses its own
// cell. The topic is not guessed from the text: it already comes in the request.
//
// What this transfer does NOT prove (the boundaries are stated directly):
//   * it does not introduce a general ban on translating an unfamiliar topic. The pair "topic and
//     source" removes only the conflict of the exact memory; on a many-word
//     source the phrases, the words and the nearest neighbours can still give out
//     an answer, because they are not separated by the topic;
//   * a reading of an already known translation is a preservation and a repeated
//     use of the memory and not a generalisation to unseen sentences;
//   * the limit of the constant answer on the main panel is 1 of 4: one who always
//     answers with one and the same string gets no more than one right
//     outcome, so 4 of 4 is not reached by guessing.

namespace LlmFromScratch.Tests;

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;
using Xunit;

// A set of checks of the exact memory addressed by the pair "topic and source".
public sealed class TranslationExactTopicMemoryTests
{
    // The assignment and the attempt: the launcher directory and the readings directory are named by them.
    private const string FixId = "FIX-P51-TOPIC";
    private const string AttemptId = "attempt-0001";

    // The direction of the transfer: from English to Russian, as in the experiment about the topic of a word.
    private const string SourceLanguage = "en";
    private const string TargetLanguage = "ru";

    // The direction of the executor whose exact memory this transfer edits.
    private const TranslationDirection Direction = TranslationDirection.EN_RU;

    // The sign of a refusal to translate: the bootstrap wrapper. It is NOT accepted as a translation.
    private const string BootstrapMarker = "[EN_RU:BOOTSTRAP]";

    // The common settings of parsing the training examples: enumerations are written as words.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of the readings files: a readable indentation and Russian text as it is.
    private static readonly JsonSerializerOptions ReceiptJson = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // A lesson is a source text, a topic and the right translation.
    private sealed record Lesson(string ExampleId, string Source, string Topic, string Target);

    // A panel row is a source text, a topic and an independent reference.
    // The reference is read ONLY by an assertion and only after the actual
    // answer is received, so it cannot get into the answer itself.
    private sealed record PanelRow(string Code, string Source, string Topic, string? Gold);

    // The three lessons assigned by the plan in the assigned order. The unfamiliar topic is
    // NOT part of the training: otherwise a refusal on it would stop being a refusal.
    private static readonly Lesson[] MainLessons =
    [
        new("P51-TOPIC-t1", "bank", "finance", "банк"),
        new("P51-TOPIC-t2", "bank", "river",   "берег"),
        new("P51-TOPIC-t3", "file", "general", "файл")
    ];

    // The control lessons of the topic swap: the topics are exchanged ONLY in the two lessons about
    // "bank", the third lesson, about "file", is not touched. This is the only differing
    // factor of the second check.
    private static readonly Lesson[] SwappedTopicLessons =
    [
        new("P51-TOPIC-t1", "bank", "river",   "банк"),
        new("P51-TOPIC-t2", "bank", "finance", "берег"),
        new("P51-TOPIC-t3", "file", "general", "файл")
    ];

    // The panel of four checks. For the row of the unfamiliar topic the reference is a refusal, so
    // it has no independent text of a translation: a specific translation for this row
    // is forbidden by the plan.
    private static readonly PanelRow[] Panel =
    [
        new("E1", "bank", "finance", "банк"),
        new("E2", "bank", "river",   "берег"),
        new("E3", "file", "general", "файл"),
        new("E4", "bank", "unknown", null)
    ];

    // The retentions repeat the first three inputs of the panel with the same references. These are
    // REPEATED readings of already known lessons and not three new independent
    // tasks, and in the report they are called exactly so.
    private static readonly PanelRow[] Retentions =
    [
        new("C1", "bank", "finance", "банк"),
        new("C2", "bank", "river",   "берег"),
        new("C3", "file", "general", "файл")
    ];

    // ── Check 1: training, retention and a fresh load ────────────────────
    //
    // The budget of this check assigned by the plan: 3 lessons of the executor in one
    // batch, 18 readings of the ordinary flow, one save, one fresh
    // load. External models, preference training, generation, hidden
    // warm-up and retries: zero. The inner actions of the tokenizer and of the
    // verifier inside these readings are nested operations of the same 18 readings and
    // not an absence of computations.
    [Fact]
    public async Task TopicExactMemory_LearnsRetainsAndFreshLoads()
    {
        // The ordinary product machine is used and not a constructor with a substituted flow.
        var machine = new TranslationMachine();

        // ── Cold readings: 4 accesses before any training ──────────────────
        // A cold machine knows nothing, so a refusal is expected here on all
        // four rows. This is a starting point and not a requirement on the product.
        var cold = new Dictionary<string, (string Text, string AdapterId)>();
        foreach (var row in Panel)
            cold[row.Code] = await ReadThroughOrdinaryFlowAsync(machine, row);

        // Not a single cold row can be right: there is no memory yet.
        foreach (var row in Panel)
            Assert.StartsWith(BootstrapMarker, cold[row.Code].Text, StringComparison.Ordinal);

        // ── Training: three lessons in ONE batch by the ordinary path ──────────────────
        var trainResult = await machine.TrainStructuredBatchAsync(
            BuildBatch("P51-TOPIC-main-v1", MainLessons));
        Assert.True(trainResult.IsSuccess, trainResult.ErrorMessage);

        // The batch must report exactly three trained rows: not one is lost.
        Assert.Equal(MainLessons.Length, trainResult.Value!.RowsTrained);

        // ── Readings after the training: 4 rows of the panel ───────────────────────────
        // This group of assertions stands FIRST deliberately: it is precisely here that
        // the defect itself is visible. Before the change a request in the finance topic was answered "берег" (river bank) instead of
        // "банк" (financial bank), and a red run must fail on this value and not on the
        // version number of the save format.
        var afterTraining = new Dictionary<string, (string Text, string AdapterId)>();
        foreach (var row in Panel)
            afterTraining[row.Code] = await ReadThroughOrdinaryFlowAsync(machine, row);

        // All four rows must observe their reference: three translations and a refusal.
        AssertPanelFullyCorrect(afterTraining, "после обучения");

        // ── Retentions: 3 repeated readings of known lessons ───────────────────
        var retentionAfterTraining = new Dictionary<string, (string Text, string AdapterId)>();
        foreach (var row in Retentions)
            retentionAfterTraining[row.Code] = await ReadThroughOrdinaryFlowAsync(machine, row);

        // Not one known lesson is lost by a repeated reading.
        AssertRetentionsHeld(retentionAfterTraining, "после обучения");

        // ── The three lessons must lie at THREE different addresses ──────────────────
        // This is the core of the transfer: formerly there were two addresses, because the second
        // lesson about "bank" overwrote the first one.
        var trainedState = ReadExecutorState(machine);
        Assert.Equal(TranslationExactTopicMemoryVersions.ContextualTopic, trainedState.ExactSourceKeyVersion);
        Assert.NotNull(trainedState.TopicSourceMap);
        Assert.Equal(MainLessons.Length, trainedState.TopicSourceMap!.Count);

        // The old source map must be empty in version 2: there must be one
        // authoritative set and not two competing ones.
        Assert.Empty(trainedState.ExactSourceMap);

        // Each lesson must be found by its own pair "topic and source".
        foreach (var lesson in MainLessons)
            Assert.Contains(
                trainedState.TopicSourceMap!,
                entry => entry.TopicDomain == lesson.Topic &&
                         entry.Source == lesson.Source &&
                         entry.Target == lesson.Target);

        // ── Saving the checkpoint ────────────────────────────────────
        var checkpointPath = Path.Combine(
            Path.GetTempPath(), $"p51-topic-{Guid.NewGuid():N}.json");
        try
        {
            var save = await machine.SaveCheckpointAsync(checkpointPath);
            Assert.True(save.IsSuccess, save.ErrorMessage);

            // The saved file must be non-empty and parseable: an empty
            // serialization would look like a successful save of nothing.
            Assert.True(new FileInfo(checkpointPath).Length > 0, "файл контрольной точки пуст");
            var savedJson = await File.ReadAllTextAsync(checkpointPath);
            var parsed = JsonSerializer.Deserialize<TranslationMachineCheckpoint>(
                savedJson, TranslationCheckpointJsonOptions.Standard);
            Assert.NotNull(parsed);

            // Precisely three topic records of the needed direction must lie in the file.
            var savedExecutor = parsed!.Executors.Single(entry => entry.Direction == Direction);
            Assert.Equal(MainLessons.Length, savedExecutor.TopicSourceMap?.Count);

            // ── A fresh load: a NEW machine object, zero training ──────────
            var load = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
            Assert.True(load.IsSuccess, load.ErrorMessage);
            var restored = load.Value!.Machine;

            // The loaded machine is another object and not the very same reference.
            Assert.NotSame(machine, restored);

            // ── Readings of the restored machine: 4 rows of the panel ──────────────
            var afterFreshLoad = new Dictionary<string, (string Text, string AdapterId)>();
            foreach (var row in Panel)
                afterFreshLoad[row.Code] = await ReadThroughOrdinaryFlowAsync(restored, row);

            // The restored machine must answer the same as the trained one.
            AssertPanelFullyCorrect(afterFreshLoad, "после свежей загрузки");

            // ── Retentions of the restored machine: 3 repeated readings ────────
            var retentionAfterFreshLoad = new Dictionary<string, (string Text, string AdapterId)>();
            foreach (var row in Retentions)
                retentionAfterFreshLoad[row.Code] = await ReadThroughOrdinaryFlowAsync(restored, row);

            // Not one known lesson is lost by the new reading process.
            AssertRetentionsHeld(retentionAfterFreshLoad, "после свежей загрузки");

            // The three addresses must survive in the state of the restored machine.
            var restoredState = ReadExecutorState(restored);
            Assert.Equal(MainLessons.Length, restoredState.TopicSourceMap?.Count);
            Assert.Empty(restoredState.ExactSourceMap);

            // ── A refusal of the import does not erase the memory ACCEPTED BY TRAINING ──────────
            // This check stands here and not as a separate check exactly by the
            // assignment of the plan: a substituted saved state is imported
            // "into the already trained main machine". A separate check would require
            // a third batch and three more lessons, that is, it would go beyond the
            // assigned training budget. Here the training and the flow readings are zero.
            var fingerprintBeforeRefusal = CanonicalExecutorFingerprint(machine);

            // An old save: version 1 with a non-empty source map without a topic.
            var refusal = machine.ImportCheckpoint(BuildLegacyCheckpointWithSourceOnlyMemory());
            Assert.False(refusal.IsSuccess);
            Assert.Equal("CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED", refusal.ErrorCode);

            // The canonical content of the states must stay the same byte for
            // byte. The temporal field of the export time mark is excluded from the comparison
            // explicitly: otherwise the fingerprint would change by itself.
            var fingerprintAfterRefusal = CanonicalExecutorFingerprint(machine);
            Assert.Equal(fingerprintBeforeRefusal, fingerprintAfterRefusal);

            // The former model must not be replaced with a new empty instance, so
            // the three trained addresses must stay in place.
            Assert.Equal(MainLessons.Length, ReadExecutorState(machine).TopicSourceMap?.Count);

            // The readings in a separate file: the proof of a non-destructive refusal.
            WriteReceipt("import-refusal-does-not-erase-memory.json", new
            {
                назначение = FixId,
                состояние_машины = "обучена тремя уроками обычным путём в этой же проверке",
                обучения_для_этой_проверки = 0,
                чтений_потока_для_этой_проверки = 0,
                старое_сохранение = "версия 1, карта источника без темы: bank -> берег",
                ожидаемый_код_отказа = "CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED",
                наблюдаемый_код_отказа = refusal.ErrorCode,
                отпечаток_до_попытки = Sha256OfText(fingerprintBeforeRefusal),
                отпечаток_после_попытки = Sha256OfText(fingerprintAfterRefusal),
                отпечатки_совпали = string.Equals(
                    fingerprintBeforeRefusal, fingerprintAfterRefusal, StringComparison.Ordinal),
                исключено_из_сравнения = "временное поле отметки времени выгрузки ExportedAtUtc",
                адресов_точной_памяти_осталось = ReadExecutorState(machine).TopicSourceMap?.Count ?? 0,
                смысл =
                    "Отказ импорта оставил принятую обучением модель без изменений. " +
                    "Утраченную тему нельзя восстановить из пары «bank → берег», поэтому " +
                    "приписывание темы general, угадывание темы по переводу и скрытое " +
                    "переобучение запрещены."
            });

            // The readings: the actual answers and the actual paths at all three
            // stages. The references are here only for reading by a human: the assertions
            // above are already performed, and the readings file does not affect them.
            WriteReceipt("main-panel-receipt.json", new
            {
                назначение = FixId,
                бюджет_назначенный = new { партии = 2, уроки = 6, чтения_потока = 22 },
                бюджет_этой_проверки = new { партии = 1, уроки = 3, чтения_потока = 18, сохранений = 1, свежих_загрузок = 1 },
                обученных_строк_сообщено = trainResult.Value!.RowsTrained,
                разных_адресов_после_трёх_записей = trainedState.TopicSourceMap!.Count,
                версия_адреса_точной_памяти = trainedState.ExactSourceKeyVersion,
                старая_карта_источника_пуста = trainedState.ExactSourceMap.Count == 0,
                предел_постоянного_ответа_на_панели = ConstantAnswerCeiling(),
                до_обучения = DescribeStage(Panel, cold),
                после_обучения = DescribeStage(Panel, afterTraining),
                удержания_после_обучения = DescribeStage(Retentions, retentionAfterTraining),
                после_свежей_загрузки = DescribeStage(Panel, afterFreshLoad),
                удержания_после_свежей_загрузки = DescribeStage(Retentions, retentionAfterFreshLoad),
                тематические_записи_в_файле = savedExecutor.TopicSourceMap!
                    .Select(entry => new { entry.TopicDomain, entry.Source, entry.Target })
                    .ToList(),
                граница_вывода =
                    "Пара «тема и источник» снимает конфликт точной памяти и ничего не " +
                    "доказывает о выборе среди остальных путей отката. Глобальный запрет " +
                    "перевода неизвестной темы НЕ заявляется."
            });
        }
        finally
        {
            // The temporary checkpoint file is deleted with any outcome.
            if (File.Exists(checkpointPath)) File.Delete(checkpointPath);
        }
    }

    // ── Check 2: the control of the topic swap ──────────────────────────────────────
    //
    // The budget assigned by the plan: 3 more lessons and 4 readings. If the topics
    // of the two lessons about "bank" are exchanged, the correctness must fall from 4 of 4 to 2 of 4.
    // This proves that the answer is really taken from the recorded lesson and
    // not from a text fitted to the reference.
    [Fact]
    public async Task TopicLabels_ControlChangesKnownAnswers()
    {
        // A fresh machine: the control must not see the memory of the first check.
        var machine = new TranslationMachine();

        // Training with the same three lessons but with the topics of "bank" exchanged.
        var trainResult = await machine.TrainStructuredBatchAsync(
            BuildBatch("P51-TOPIC-control-v1", SwappedTopicLessons));
        Assert.True(trainResult.IsSuccess, trainResult.ErrorMessage);
        Assert.Equal(SwappedTopicLessons.Length, trainResult.Value!.RowsTrained);

        // Four readings of the same panel with the same references.
        var actual = new Dictionary<string, (string Text, string AdapterId)>();
        foreach (var row in Panel)
            actual[row.Code] = await ReadThroughOrdinaryFlowAsync(machine, row);

        // The finance topic now holds "берег" (river bank): the answer must become WRONG.
        Assert.Equal("берег", actual["E1"].Text);
        Assert.NotEqual("банк", actual["E1"].Text);

        // The river topic now holds "банк" (financial bank): the answer must become WRONG.
        Assert.Equal("банк", actual["E2"].Text);
        Assert.NotEqual("берег", actual["E2"].Text);

        // The lesson about "file" had no topics exchanged: it must survive.
        Assert.Equal("файл", actual["E3"].Text);

        // The unfamiliar topic must give the same refusal as before.
        Assert.StartsWith(BootstrapMarker, actual["E4"].Text, StringComparison.Ordinal);

        // The full correctness falls exactly to 2 of 4: "file" and the refusal survived.
        var correct = Panel.Count(row => IsRowCorrect(row, actual[row.Code].Text));
        Assert.Equal(2, correct);

        // The readings of the control: the exchanged topics and the actual answers to them.
        WriteReceipt("topic-swap-control-receipt.json", new
        {
            назначение = FixId,
            бюджет_этой_проверки = new { партии = 1, уроки = 3, чтения_потока = 4 },
            переставленные_уроки = SwappedTopicLessons
                .Select(lesson => new { lesson.Source, lesson.Topic, lesson.Target })
                .ToList(),
            фактические_ответы = DescribeStage(Panel, actual),
            верных_исходов = correct,
            верных_исходов_без_перестановки = Panel.Length,
            смысл =
                "Перестановка тем у двух уроков про одно слово роняет полную " +
                "правильность с 4 из 4 до 2 из 4. Значит ответ действительно берётся " +
                "из записанного урока, а не из подогнанного под эталон текста."
        });
    }

    // ── Cheap checks of the save format: zero training ────────────────────
    //
    // These four checks work on CONSTRUCTED state records and train
    // nothing. They check that the load refuses BEFORE the accepted
    // model is changed and gives the refusal code assigned by the plan.
    [Theory]
    // An unknown version of the exact memory address: the product is not able to read it.
    [InlineData("unknown_version", "CHECKPOINT_EXACT_SOURCE_SCHEMA_UNSUPPORTED")]
    // A repeated address after normalisation: two records claim one cell.
    [InlineData("duplicate_key", "CHECKPOINT_EXACT_SOURCE_KEY_DUPLICATE")]
    // A version mismatch: the old version is declared, while the topic map is non-empty.
    [InlineData("version_mismatch", "CHECKPOINT_EXACT_SOURCE_STATE_INVALID")]
    // Two non-empty authoritative maps at once: the old one and the new one.
    [InlineData("both_maps_non_empty", "CHECKPOINT_EXACT_SOURCE_STATE_INVALID")]
    public void ExactTopicMemorySchema_RejectsBrokenStateWithAssignedCode(
        string caseName,
        string expectedErrorCode)
    {
        // A constructed state record: no training is performed for any case.
        var checkpoint = BuildBrokenCheckpoint(caseName);

        // A load into a clean machine must refuse with the assigned code.
        var machine = new TranslationMachine();
        var import = machine.ImportCheckpoint(checkpoint);

        Assert.False(import.IsSuccess, $"случай {caseName} обязан быть отвергнут");
        Assert.Equal(expectedErrorCode, import.ErrorCode);

        // The readings of a cheap check: zero training, the observed refusal code.
        WriteReceipt($"cheap-schema-check-{caseName}.json", new
        {
            назначение = FixId,
            случай = caseName,
            обучения_выполнено = 0,
            чтений_потока_выполнено = 0,
            ожидаемый_код_отказа = expectedErrorCode,
            наблюдаемый_код_отказа = import.ErrorCode,
            наблюдаемое_сообщение = import.ErrorMessage
        });
    }

    // ── An old save with a non-empty source map REFUSES deliberately ───
    //
    // This is a tightening of compatibility assigned by the plan and not an omission.
    // A lost topic cannot be restored from the pair "bank → берег" (river bank): attributing
    // the topic "general", guessing it from the translation or secretly retraining
    // is forbidden, because any of these actions would call an invented topic
    // a verified training fact.
    // There is zero training here: the case is checked on a constructed state record.
    // The proof that such a refusal does not erase the memory ACCEPTED BY TRAINING
    // is performed inside the first check on the already trained machine, so as not to
    // spend a third batch of lessons above the assigned training budget.
    [Fact]
    public void LegacySourceOnlyMemory_IsRefusedWithContextRequiredCode()
    {
        // An old save: version 1 with a non-empty source map without a topic.
        var legacy = BuildLegacyCheckpointWithSourceOnlyMemory();

        // The import must refuse with the assigned code "the topic context is needed".
        var machine = new TranslationMachine();
        var import = machine.ImportCheckpoint(legacy);
        Assert.False(import.IsSuccess);
        Assert.Equal("CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED", import.ErrorCode);

        // The readings: the observed refusal code and the zero training expense.
        WriteReceipt("legacy-source-only-refusal.json", new
        {
            назначение = FixId,
            обучения_выполнено = 0,
            чтений_потока_выполнено = 0,
            старое_сохранение = "версия 1, карта источника без темы: bank -> берег",
            ожидаемый_код_отказа = "CHECKPOINT_EXACT_SOURCE_CONTEXT_REQUIRED",
            наблюдаемый_код_отказа = import.ErrorCode,
            наблюдаемое_сообщение = import.ErrorMessage,
            смысл =
                "Это намеренное ужесточение совместимости, назначенное планом. " +
                "Утраченную тему нельзя восстановить из пары «bank → берег», поэтому " +
                "приписывание темы general, угадывание темы по переводу и скрытое " +
                "переобучение запрещены."
        });
    }

    // ── An old save with an EMPTY source map is carried over ─────────────
    //
    // An empty old map contains no lost topics, so it can be accepted
    // as an empty topic map. No training is performed meanwhile.
    [Fact]
    public void LegacyEmptyMemory_LoadsAsEmptyContextualMemoryWithoutTraining()
    {
        // An old save of an untrained executor: both maps are empty.
        var legacy = BuildLegacyCheckpointWithEmptyMemory();

        // The import must pass: there is nothing to carry over and nothing to lose.
        var machine = new TranslationMachine();
        var import = machine.ImportCheckpoint(legacy);
        Assert.True(import.IsSuccess, import.ErrorMessage);

        // The topic memory must stay empty: there was no training.
        var state = ReadExecutorState(machine);
        Assert.Empty(state.TopicSourceMap ?? []);
        Assert.Empty(state.ExactSourceMap);
    }

    // ── Common auxiliary actions ──────────────────────────────────────

    // ReadThroughOrdinaryFlowAsync performs ONE reading by the ordinary product
    // path: the orchestrator, the launch, the translation routing flow, the trained
    // adapter. The actual identifier of the adapter is returned next to the
    // text, as the plan requires.
    private static async Task<(string Text, string AdapterId)> ReadThroughOrdinaryFlowAsync(
        TranslationMachine machine,
        PanelRow row)
    {
        // The orchestrator is taken from the machine itself: there are no roundabout paths.
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        // An ordinary request carries the source text, the languages and the TOPIC.
        var result = await orchestrator.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"p51-topic-{row.Code}-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: row.Source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLanguage,
                ["target_language"] = TargetLanguage,
                ["topic_domain"] = row.Topic
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // The identifier of the adapter is read from the metrics of the flow and not guessed.
        var adapterId = result.Value!.FlowResult.Metrics.TryGetValue("adapter_id", out var id)
            ? id
            : "НЕ_СООБЩЁН";

        return (result.Value!.FinalHumanResult, adapterId);
    }

    // IsRowCorrect compares the actual answer with the independent reference of the row.
    // For the row of the unfamiliar topic it is precisely a refusal that is the right outcome.
    private static bool IsRowCorrect(PanelRow row, string actual)
        => row.Gold is null
            ? actual.StartsWith(BootstrapMarker, StringComparison.Ordinal)
            : string.Equals(actual, row.Gold, StringComparison.Ordinal);

    // AssertPanelFullyCorrect requires all four rows of the panel to be right.
    private static void AssertPanelFullyCorrect(
        IReadOnlyDictionary<string, (string Text, string AdapterId)> actual,
        string stage)
    {
        foreach (var row in Panel)
        {
            var observed = actual[row.Code].Text;

            if (row.Gold is null)
            {
                // The unfamiliar topic: a specific translation for this row is forbidden.
                Assert.StartsWith(BootstrapMarker, observed, StringComparison.Ordinal);
                continue;
            }

            // A known topic: precisely the needed text is required, the bootstrap wrapper
            // is NOT accepted as a translation.
            Assert.DoesNotContain(BootstrapMarker, observed);
            Assert.Equal(row.Gold, observed);
        }

        // The full correctness of the panel at this stage must be 4 of 4.
        var correct = Panel.Count(row => IsRowCorrect(row, actual[row.Code].Text));
        Assert.True(
            correct == Panel.Length,
            $"стадия «{stage}»: верных исходов {correct} из {Panel.Length}");
    }

    // AssertRetentionsHeld requires that a repeated reading of known lessons
    // return the same translations: not one lesson is lost.
    private static void AssertRetentionsHeld(
        IReadOnlyDictionary<string, (string Text, string AdapterId)> actual,
        string stage)
    {
        foreach (var row in Retentions)
        {
            var observed = actual[row.Code].Text;
            Assert.DoesNotContain(BootstrapMarker, observed);
            Assert.Equal(row.Gold, observed);
        }

        // What is retained must be 3 of 3.
        var held = Retentions.Count(row => IsRowCorrect(row, actual[row.Code].Text));
        Assert.True(
            held == Retentions.Length,
            $"стадия «{stage}»: удержано {held} из {Retentions.Length}");
    }

    // DescribeStage puts together the actual answers and the actual paths of one stage
    // next to the independent reference of each row. The reference is read only after
    // the actual answer is received and cannot get into the answer itself.
    private static IReadOnlyList<object> DescribeStage(
        IReadOnlyList<PanelRow> rows,
        IReadOnlyDictionary<string, (string Text, string AdapterId)> actual)
        => rows.Select(row => (object)new
        {
            код = row.Code,
            источник = row.Source,
            тема = row.Topic,
            эталон = row.Gold ?? "отказ; конкретный перевод для этой строки запрещён",
            фактический_ответ = actual[row.Code].Text,
            фактический_путь_ответа = actual[row.Code].AdapterId,
            верно = IsRowCorrect(row, actual[row.Code].Text)
        }).ToList();

    // ConstantAnswerCeiling computes the limit of one who always answers with one and the
    // same string. It is set by the plan equal to 1 of 4, and this number is checked and not
    // rewritten: otherwise 4 of 4 could be obtained by guessing.
    private static int ConstantAnswerCeiling()
    {
        // All the reference strings of the panel plus the bootstrap wrapper are enumerated.
        var candidates = Panel
            .Select(row => row.Gold)
            .Where(gold => gold is not null)
            .Select(gold => gold!)
            .Append(BootstrapMarker + " bank")
            .Distinct(StringComparer.Ordinal);

        // The best constant answer is taken: how many rows it covers.
        var best = candidates
            .Select(constant => Panel.Count(row => IsRowCorrect(row, constant)))
            .Max();

        // The limit assigned by the plan must match the computed one.
        Assert.Equal(1, best);
        return best;
    }

    // Sha256OfText gives a short fingerprint of a text for the readings file.
    private static string Sha256OfText(string text)
        => Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    // ReceiptDirectory is the readings directory of this attempt inside the launcher directory.
    private static string ReceiptDirectory() => AllowedReceiptDirectory.Value;

    // The repository root: a climb from the build directory of the tests to the directory with the launchers of the experiments.
    private static string? RepositoryRootOrNull()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "experiments-v2", "_runners")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }

    // Where this run is permitted to write the readings. The decision is made by the common evidence
    // sink ONCE per run, by one fact: whether the repository tracks files
    // inside the assigned readings directory. While the directory is not published, the run writes into
    // it and stays in the repository: this is a record of the experiment. After the publication the same run
    // becomes a verification one and visibly moves to the ignored test results directory.
    private static readonly Lazy<string> AllowedReceiptDirectory = new(() =>
    {
        var root = RepositoryRootOrNull();

        // The root is not found: the readings are written next to the build, and this is visible by the path.
        if (root is null)
        {
            var fallback = Path.Combine(AppContext.BaseDirectory, $"{FixId}-{AttemptId}", "receipts");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        // The readings directory of this attempt assigned by the card.
        var declared = Path.Combine(root, "experiments-v2", "_runners", $"{FixId}-{AttemptId}", "receipts");

        // The permitted directory is given by the sink, which also reports the kind of the run and the exact path.
        return ExperimentFixes.ExperimentEvidenceSink
            .ForDeclaredDirectory(root, declared)
            .EnsureWriteRootDirectory();
    });

    // WriteReceipt writes one readings file in the UTF-8 encoding without a byte order
    // mark and only with a Unix line break.
    private static void WriteReceipt(string fileName, object payload)
    {
        // The path is made up of the readings directory of this attempt and the file name.
        var path = Path.Combine(ReceiptDirectory(), fileName);

        // Windows line breaks are replaced, otherwise the whitespace check before a
        // commit complains about the carriage return.
        var json = JsonSerializer.Serialize(payload, ReceiptJson)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }

    // BuildBatch builds a batch of lessons exactly by the real form of the experiment about the topic of a word.
    private static TranslationLearningBatch BuildBatch(string batchId, IReadOnlyList<Lesson> lessons)
    {
        // The signature is built by the domain's real tokenizer and not by an invented string.
        var tokenizer = new TranslationSemanticTokenizer();

        var examples = lessons.Select(lesson => new TranslationLearningExample(
            ExampleId: lesson.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            // The input carries the source, the source language and the TOPIC of the lesson.
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(lesson.Source, SourceLanguage, lesson.Topic), LessonJson),
            // The output carries the translation and a confidence of 0.95 without dictionaries and phrases.
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(lesson.Target, 0.95, null, null), LessonJson),
            // The rejected variant is the mark of an absent translation assigned by the plan.
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null, null), LessonJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: tokenizer.Tokenize(lesson.Source, SourceLanguage).Signature,
            SourceId: "p51-simulation-v1",
            // Not one row is held out: all three train.
            HeldOut: false)).ToList();

        return new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["p51-simulation-v1"]);
    }

    // ReadExecutorState exports the state of the executor of the needed direction.
    private static ExecutorUnitCheckpoint ReadExecutorState(TranslationMachine machine)
    {
        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        return export.Value!.Executors.Single(entry => entry.Direction == Direction);
    }

    // CanonicalExecutorFingerprint gives a fingerprint of the accepted trained
    // content of the executor states and the memory pairs. The temporal field of the export
    // time mark is excluded EXPLICITLY: otherwise the fingerprint would change by itself.
    private static string CanonicalExecutorFingerprint(TranslationMachine machine)
    {
        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);

        // The projection: only the executor states and the memory pairs, without the export time.
        var projection = new
        {
            executors = export.Value!.Executors,
            knn = export.Value!.KnnStore,
            identities = export.Value!.StructuredTrainingIdentities
        };

        return JsonSerializer.Serialize(projection, TranslationCheckpointJsonOptions.Standard);
    }

    // BuildBrokenCheckpoint builds a state record with one named defect.
    private static TranslationMachineCheckpoint BuildBrokenCheckpoint(string caseName)
    {
        // A real export of a clean machine is taken as the basis, so that all the other
        // fields are known to be right and exactly one defect is checked.
        var baseline = new TranslationMachine().ExportCheckpoint();
        Assert.True(baseline.IsSuccess, baseline.ErrorMessage);

        var executors = baseline.Value!.Executors
            .Select(executor => executor.Direction != Direction
                ? executor
                : caseName switch
                {
                    // A version that the product does not know.
                    "unknown_version" => executor with
                    {
                        ExactSourceKeyVersion = 99,
                        TopicSourceMap = []
                    },
                    // One and the same cell twice after the normalisation of the address.
                    "duplicate_key" => executor with
                    {
                        ExactSourceKeyVersion = TranslationExactTopicMemoryVersions.ContextualTopic,
                        ExactSourceMap = [],
                        TopicSourceMap =
                        [
                            new ExecutorTopicSourceMapEntryCheckpoint("finance", "bank", "банк"),
                            new ExecutorTopicSourceMapEntryCheckpoint("finance", "bank", "берег")
                        ]
                    },
                    // The old version is declared, while the topic map is non-empty.
                    "version_mismatch" => executor with
                    {
                        ExactSourceKeyVersion = TranslationExactTopicMemoryVersions.LegacySourceOnly,
                        ExactSourceMap = [],
                        TopicSourceMap =
                        [
                            new ExecutorTopicSourceMapEntryCheckpoint("finance", "bank", "банк")
                        ]
                    },
                    // Two non-empty authoritative maps at the same time.
                    "both_maps_non_empty" => executor with
                    {
                        ExactSourceKeyVersion = TranslationExactTopicMemoryVersions.ContextualTopic,
                        ExactSourceMap = [new ExecutorStringMapEntryCheckpoint("bank", "берег")],
                        TopicSourceMap =
                        [
                            new ExecutorTopicSourceMapEntryCheckpoint("finance", "bank", "банк")
                        ]
                    },
                    _ => throw new ArgumentOutOfRangeException(nameof(caseName), caseName, "неизвестный случай")
                })
            .ToList();

        return baseline.Value! with { HasStructuredTraining = true, Executors = executors };
    }

    // BuildLegacyCheckpointWithSourceOnlyMemory builds an old save where
    // the exact memory is addressed by the source only and there is no topic in it.
    private static TranslationMachineCheckpoint BuildLegacyCheckpointWithSourceOnlyMemory()
        => BuildLegacyCheckpoint([new ExecutorStringMapEntryCheckpoint("bank", "берег")]);

    // BuildLegacyCheckpointWithEmptyMemory builds an old save of an untrained
    // executor: the old map is empty, there is nothing to lose.
    private static TranslationMachineCheckpoint BuildLegacyCheckpointWithEmptyMemory()
        => BuildLegacyCheckpoint([]);

    // BuildLegacyCheckpoint marks ALL the executor states with the old address
    // version and puts the passed old map into the needed direction.
    private static TranslationMachineCheckpoint BuildLegacyCheckpoint(
        IReadOnlyList<ExecutorStringMapEntryCheckpoint> legacyExactSourceMap)
    {
        var baseline = new TranslationMachine().ExportCheckpoint();
        Assert.True(baseline.IsSuccess, baseline.ErrorMessage);

        var executors = baseline.Value!.Executors
            .Select(executor => executor with
            {
                // The old address version and an absent topic map:
                // this is exactly how a file written before this transfer looks.
                ExactSourceKeyVersion = TranslationExactTopicMemoryVersions.LegacySourceOnly,
                TopicSourceMap = null,
                ExactSourceMap = executor.Direction == Direction
                    ? legacyExactSourceMap
                    : []
            })
            .ToList();

        return baseline.Value! with { HasStructuredTraining = true, Executors = executors };
    }
}

// The version numbers of the exact memory address, called by human names.
// The product type of the address is closed inside the translation domain, so the checks
// keep the same two numbers separately and compare them with the observed field.
internal static class TranslationExactTopicMemoryVersions
{
    // The old address: only the text of the source. This is how files before the transfer look.
    internal const int LegacySourceOnly = 1;

    // The new address: the pair "topic and source".
    internal const int ContextualTopic = 2;
}
