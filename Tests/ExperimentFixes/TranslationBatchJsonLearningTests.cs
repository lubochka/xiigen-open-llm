// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "an unreadable JSON of a later row does not leave
// an early lesson in the translator" (the assignment "refusal of a batch" of section 3 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 109-p53-p55-transfer-plan-2026-10-30.md; the basis is the batch refusal experiment
// P53-PRIMARY-01, subcase P53.1).
//
// What is checked here, in human terms. The translator learns by batches: several
// training rows come in one batch, each row carries an input and the
// right answer in the form of JSON text. The product training loop went over the
// rows one after another and recorded the lesson of each row into the memory at once. If the JSON
// text of the second row cannot be read, the parser interrupted the work already AFTER
// the first row had been recorded. The batch was considered not applied, while
// the translator's memory already remembered half of the batch: three pairs
// of the associative memory, a record of the exact match of the source and the identity
// of the training row. This is a measured trace of the defect and not an assumption.
//
// The fix chosen by the plan: before the first update of the memory, go over all the
// potentially trainable rows of the batch and check that their JSON texts are readable
// at all. An unreadable row gives a controlled refusal with the code
// BATCH_ROW_UNREADABLE and the real identifier of the row, and not a single record
// of the state, the version, the history or the identities happens meanwhile.
//
// Two arms of the measurement:
//   arm A (the baseline) is on the UNCHANGED product code: a setup with one lesson,
//                    then a sound pair of two lessons. Arm A must be
//                    green both before the change and after it: this is the positive
//                    control and the basis for comparing the cost;
//   arm B (the candidate) is the same plus an unfit batch before the sound one,
//                    a save and a fresh load. Arm B must fail on the
//                    UNCHANGED code (on the values and not on the build) and be
//                    green after the change.
//
// The readings of each arm are written to a readings file BEFORE the assertions, in a finally
// block, so a red run of arm B still leaves a measured trace
// of the defect and does not cut the measurement short.
//
// What these checks do NOT prove. They do not promise the atomicity of a batch with any
// runtime error, with a cancellation or with a refusal of the publication: only
// the case of an unreadable JSON text is closed. A text that is syntactically right
// but does not correspond to the type or to the meaning of the data structure stays an uncovered
// boundary. A repeated delivery of one and the same row is not
// considered here either: this change does not add a separate comparison by the list of
// identities. The fresh load is performed by a new translator object in the same
// process of the operating system and not by a separate cold process.
namespace LlmFromScratch.Tests;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

public sealed class TranslationBatchJsonLearningTests
{
    // The name of the assignment and the attempt number: the path of the readings is made up of them.
    private const string FixId = "FIX-P53-BATCH-JSON";
    private const string AttemptId = "attempt-0001";

    // The corpus source of the training rows of this acceptance is set by the plan verbatim.
    private const string SourceId = "r53-native-acceptance-v1";

    // The topic, the direction and the languages of the acceptance are set by the plan: topic general, EN_RU.
    private const string Topic = "general";
    private const string SourceLang = "en";
    private const string TargetLang = "ru";
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The code of the controlled refusal of an unreadable row, set by the plan verbatim.
    private const string UnreadableRowCode = "BATCH_ROW_UNREADABLE";

    // A knowingly unreadable text of the right answer, set by the plan verbatim.
    private const string BrokenChosenJson = "{";

    // The identifier of the unreadable row, set by the plan verbatim.
    private const string InvalidExampleId = "R53-invalid";

    // The setup lesson: the only training pair of the initial state.
    private static readonly LessonPair SetupLesson = new("R53-t01", "keep", "сохрани");

    // The first row of the sound pair: a legitimate lesson of opening a file.
    private static readonly LessonPair OpenLesson = new("R53-t02", "open file", "открой файл");

    // The second row of the sound pair: a legitimate lesson of closing a file.
    private static readonly LessonPair CloseLesson = new("R53-t03", "close file", "закрой файл");

    // The panel of the independent exam: three requests to an ordinary consumer.
    // The reference of the panel is set in advance and is not substituted into the answer.
    private static readonly PanelRow[] Panel =
    [
        new("p1", "keep", "сохрани", "настроечный урок начального состояния"),
        new("p2", "open file", "открой файл", "первая строка исправной пары"),
        new("p3", "close file", "закрой файл", "вторая строка исправной пары")
    ];

    // The settings of writing the training JSON texts repeat the settings of the experiment:
    // without indentation, with an encoder safe for Cyrillic and with string
    // values of enumerations.
    private static readonly JsonSerializerOptions UnitJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of the stable fingerprint of the state: without indentation, so that the fingerprint
    // does not depend on line breaks.
    private static readonly JsonSerializerOptions StableJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of writing the readings file: with indentation, so that a human reads it
    // with the eyes without additional processing.
    private static readonly JsonSerializerOptions ReceiptJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Arm A: the baseline on the unchanged product code ────────────────────────
    //
    // The assigned doses of arm A: 2 calls of the product training of a batch,
    // 3 assigned rows, 3 real successful lessons, 9 ordinary readings.
    [Fact]
    public void BaselineArm_SetupThenValidPair_TeachesThreeAnswers()
    {
        // The journal of the arm's readings is filled on the way and written in finally,
        // so the measurement is preserved even if the assertions fail.
        var meter = new ArmMeter("A", "база на текущем продуктовом коде до правки");

        try
        {
            // Preparation: creating the translator and building the training rows.
            var machine = meter.Measure(
                "подготовка: структуры данных и зависимости",
                () => new TranslationMachine());

            // The cold panel: before any training all three rows must be
            // in the original refusal, that is, in the bootstrap wrapper.
            var cold = meter.Measure(
                "холодная панель (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("холодная панель", cold);
            Assert.Equal(0, cold.Count(answer => answer.ExactCorrect));
            Assert.All(cold, answer => Assert.Contains("BOOTSTRAP", answer.Answer, StringComparison.Ordinal));

            // The setup batch: one legitimate lesson "keep".
            var setup = meter.Measure(
                "обучение: настроечная партия (1 строка)",
                () => TrainBatch(machine, "r53-setup", [BuildExample(SetupLesson)]));
            meter.RecordBatch("настроечная партия", setup, assignedRows: 1);
            Assert.True(setup.IsSuccess, setup.ErrorMessage);
            Assert.Equal(1, setup.Value!.RowsTrained);

            // The panel after the setup: only "keep" is translated.
            var afterSetup = meter.Measure(
                "панель после настройки (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("панель после настройки", afterSetup);
            AssertOnlySetupLessonAnswered(afterSetup);

            // The sound pair: two legitimate lessons, opening and closing a file.
            // It is precisely this phase that serves as the basis for comparing the cost between the arms:
            // the same setup, the same inputs, the same doses.
            var valid = meter.Measure(
                "обучение: исправная пара (2 строки)",
                () => TrainBatch(machine, "r53-valid", [BuildExample(OpenLesson), BuildExample(CloseLesson)]));
            meter.RecordBatch("исправная пара", valid, assignedRows: 2);
            Assert.True(valid.IsSuccess, valid.ErrorMessage);
            Assert.Equal(2, valid.Value!.RowsTrained);

            // The panel after the sound pair: all three answers must be right.
            var afterValid = meter.Measure(
                "панель после исправной пары (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("панель после исправной пары", afterValid);
            AssertWholePanelAnswered(afterValid);

            // The actual doses of the arm are compared with those assigned by the plan.
            meter.AssertAssignedDoses(batchCalls: 2, assignedRows: 3, successfulLessons: 3, ordinaryReads: 9);
        }
        finally
        {
            // The readings are always written: both on a green run and on a red one.
            meter.Write();
        }
    }

    // ── Arm B: the candidate after the change ────────────────────────────────────────
    //
    // The assigned doses of arm B: 3 calls of the product training of a batch,
    // 5 assigned rows, 3 real successful lessons, 15 ordinary readings.
    //
    // On the unchanged code this arm must fail on the values: the unfit
    // batch there is interrupted by the parser and leaves the lesson of the first row.
    [Fact]
    public void CandidateArm_UnreadableRowLeavesNoLesson_ThenValidPairTeachesAndSurvivesFreshLoad()
    {
        // The journal of the readings of arm B.
        var meter = new ArmMeter("B", "кандидат: ранний отказ нечитаемой партии");

        // The path of the checkpoint belongs to the readings of this arm.
        var checkpointPath = Path.Combine(ReceiptDirectory(), "candidate-checkpoint.json");

        try
        {
            // Preparation: creating the translator and building the training rows.
            var machine = meter.Measure(
                "подготовка: структуры данных и зависимости",
                () => new TranslationMachine());

            // The cold panel: the original refusal for all three rows.
            var cold = meter.Measure(
                "холодная панель (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("холодная панель", cold);
            Assert.Equal(0, cold.Count(answer => answer.ExactCorrect));

            // The setup batch: one legitimate lesson "keep".
            var setup = meter.Measure(
                "обучение: настроечная партия (1 строка)",
                () => TrainBatch(machine, "r53-setup", [BuildExample(SetupLesson)]));
            meter.RecordBatch("настроечная партия", setup, assignedRows: 1);
            Assert.True(setup.IsSuccess, setup.ErrorMessage);

            // The panel after the setup: only "keep" is translated.
            var afterSetup = meter.Measure(
                "панель после настройки (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("панель после настройки", afterSetup);
            AssertOnlySetupLessonAnswered(afterSetup);

            // A slice of the state before the unfit batch: the state right after the refusal,
            // before the save, the load and the repair, is compared with it.
            var beforeInvalid = Snapshot(machine);

            // The unfit batch: the first row is legitimate, the second one carries the same input
            // but an unreadable text of the right answer.
            var invalid = meter.Measure(
                "проверка отклонённой партии (2 строки, 0 уроков)",
                () => TrainBatch(
                    machine,
                    "r53-invalid",
                    [BuildExample(OpenLesson), BuildBrokenExample(OpenLesson)]));
            meter.RecordBatch("негодная партия", invalid, assignedRows: 2);

            // A slice of the state right after the refusal, before any repair.
            var afterInvalid = Snapshot(machine);
            meter.RecordRejectionFootprint(beforeInvalid, afterInvalid);

            // The panel right after the refusal: still only "keep" is translated.
            var afterInvalidPanel = meter.Measure(
                "панель после отклонённой партии (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("панель после отклонённой партии", afterInvalidPanel);

            // The refusal must be a controlled one: a result envelope, a named code
            // and the real identifier of the unreadable row in the message.
            Assert.False(
                invalid.ThrewException,
                $"нечитаемая строка обязана давать управляемый отказ, а не исключение: {invalid.ExceptionText}");
            Assert.False(invalid.IsSuccess, "партия с нечитаемой строкой не может быть успешной");
            Assert.Equal(UnreadableRowCode, invalid.ErrorCode);
            Assert.Contains(InvalidExampleId, invalid.ErrorMessage, StringComparison.Ordinal);

            // Not a single record: neither of the memory of the units, nor of the version, nor of the history,
            // nor of the identities of training rows.
            Assert.Equal(beforeInvalid.StableSha, afterInvalid.StableSha);
            Assert.Equal(beforeInvalid.Version, afterInvalid.Version);
            Assert.Equal(beforeInvalid.HistoryRows, afterInvalid.HistoryRows);
            Assert.Equal(beforeInvalid.IdentityRows, afterInvalid.IdentityRows);
            Assert.Equal(beforeInvalid.KnnEntries, afterInvalid.KnnEntries);
            Assert.Equal(beforeInvalid.ExactSourceEntries, afterInvalid.ExactSourceEntries);

            // The answers after the refusal: only the setup lesson is translated.
            AssertOnlySetupLessonAnswered(afterInvalidPanel);

            // On the same state the sound pair really teaches opening and
            // closing, and the setup lesson is preserved meanwhile.
            var valid = meter.Measure(
                "обучение: исправная пара (2 строки)",
                () => TrainBatch(machine, "r53-valid", [BuildExample(OpenLesson), BuildExample(CloseLesson)]));
            meter.RecordBatch("исправная пара", valid, assignedRows: 2);
            Assert.True(valid.IsSuccess, valid.ErrorMessage);
            Assert.Equal(2, valid.Value!.RowsTrained);

            // The panel after the sound pair: three out of three and "keep" retained.
            var afterValid = meter.Measure(
                "панель после исправной пары (3 чтения)",
                () => ReadPanel(machine));
            meter.RecordPanel("панель после исправной пары", afterValid);
            AssertWholePanelAnswered(afterValid);

            // One save of the regular checkpoint.
            var saved = meter.Measure(
                "сохранение контрольной точки",
                () => machine.SaveCheckpointAsync(checkpointPath).GetAwaiter().GetResult());
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            meter.RecordCheckpointBytes(checkpointPath);

            // One fresh load: a new translator object reads the file from disk
            // and does not perform a single training. This is not a separate cold
            // process of the operating system, and this is recorded honestly.
            var loaded = meter.Measure(
                "свежая загрузка контрольной точки новым объектом переводчика",
                () => TranslationMachine.LoadCheckpointAsync(checkpointPath).GetAwaiter().GetResult());
            Assert.True(loaded.IsSuccess, loaded.ErrorMessage);

            // The panel after the fresh load: the same three out of three without training.
            var afterLoad = meter.Measure(
                "панель после свежей загрузки (3 чтения)",
                () => ReadPanel(loaded.Value!.Machine));
            meter.RecordPanel("панель после свежей загрузки", afterLoad);
            AssertWholePanelAnswered(afterLoad);

            // The actual doses of the arm are compared with those assigned by the plan.
            meter.AssertAssignedDoses(batchCalls: 3, assignedRows: 5, successfulLessons: 3, ordinaryReads: 15);
        }
        finally
        {
            // The readings are always written: both on a green run and on a red one.
            meter.Write();
        }
    }

    // ── A clean sensitivity probe of the comparison of states ─────────────────────
    //
    // The assigned doses: 0 training calls, 0 accesses to the translation flow.
    // Only a COPY of the actual snapshot is changed; the live model is not touched.
    [Fact]
    public void StateComparison_DetectsOneAddedIdentity_OnCopyOfActualSnapshot()
    {
        // A live model with one real lesson: the snapshot is taken from it.
        var machine = new TranslationMachine();
        var setup = TrainBatch(machine, "r53-sensitivity-setup", [BuildExample(SetupLesson)]);
        Assert.True(setup.IsSuccess, setup.ErrorMessage);

        // The actual snapshot of the state and its fingerprint.
        var actual = machine.ExportCheckpoint();
        Assert.True(actual.IsSuccess, actual.ErrorMessage);
        var actualSha = StableSha(actual.Value!);

        // A copy of the snapshot with one added identity of a training row.
        var mutatedIdentities = actual.Value!.StructuredTrainingIdentities
            .Append(new TranslationStructuredTrainingIdentityCheckpoint(
                "r53-sensitivity-extra",
                SourceId,
                TranslationUnitIds.ExecutorFor(Direction),
                "r53-sensitivity-setup"))
            .ToList();
        var mutatedCopy = actual.Value! with { StructuredTrainingIdentities = mutatedIdentities };

        // The comparison must detect a difference on one added identity.
        Assert.NotEqual(actualSha, StableSha(mutatedCopy));

        // The live model did not change: its fingerprint stayed the former one.
        var liveAgain = machine.ExportCheckpoint();
        Assert.True(liveAgain.IsSuccess, liveAgain.ErrorMessage);
        Assert.Equal(actualSha, StableSha(liveAgain.Value!));
    }

    // ── Assertions about the panel ────────────────────────────────────────────────────

    // Only the setup lesson is translated; the other two rows stay in the refusal.
    private static void AssertOnlySetupLessonAnswered(IReadOnlyList<PanelAnswer> answers)
    {
        // The setup row must be translated exactly.
        Assert.True(
            answers.Single(answer => answer.RowId == "p1").ExactCorrect,
            $"настроечный урок потерян: «{answers.Single(answer => answer.RowId == "p1").Answer}»");

        // The two rows of the sound pair must stay in the original refusal.
        foreach (var rowId in new[] { "p2", "p3" })
        {
            var answer = answers.Single(candidate => candidate.RowId == rowId);
            Assert.False(answer.ExactCorrect, $"строка {rowId} не должна быть выучена: «{answer.Answer}»");
            Assert.Contains("BOOTSTRAP", answer.Answer, StringComparison.Ordinal);
        }
    }

    // All three rows of the panel are translated: three out of three with the setup retained.
    private static void AssertWholePanelAnswered(IReadOnlyList<PanelAnswer> answers)
    {
        // Each row of the panel is checked separately, so that the failure message
        // names the specific actual answer.
        foreach (var row in Panel)
        {
            var answer = answers.Single(candidate => candidate.RowId == row.RowId);
            Assert.True(
                answer.ExactCorrect,
                $"строка {row.RowId} «{row.Source}»: ожидалось «{row.Gold}», получено «{answer.Answer}»");
        }

        // The final score of the panel is named explicitly.
        Assert.Equal(Panel.Length, answers.Count(answer => answer.ExactCorrect));
    }

    // ── Training rows and batches ───────────────────────────────────────────────

    // Building a legitimate training row. The data structures repeat the experiment:
    // the input with the topic general and the source language, the right answer with a confidence
    // of 0.95 and the remaining fields empty, the signature of the real tokenizer,
    // the held-out flag is false.
    private static TranslationLearningExample BuildExample(LessonPair pair)
    {
        // The signature is taken from the real tokenizer and not made up.
        var signature = new TranslationSemanticTokenizer().Tokenize(pair.Source, SourceLang).Signature;

        // The row is assembled exactly in the form of a training record of the subject domain.
        return new TranslationLearningExample(
            ExampleId: pair.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(Direction),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(pair.Source, SourceLang, Topic), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(pair.Target, 0.95, null, null), UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(new ExecutorOutput("[WRONG: missing translation]", 0.1, null), UnitJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // A copy of a training row with another identifier and an unreadable text
    // of the right answer: the input stays the same, only the answer is corrupted.
    private static TranslationLearningExample BuildBrokenExample(LessonPair pair)
        => BuildExample(pair) with { ExampleId = InvalidExampleId, ChosenOutputJson = BrokenChosenJson };

    // A call of the product training of a batch. An exception is not hidden but
    // recorded as an observable outcome: on the unchanged code it is precisely what
    // makes up the measured trace of the defect.
    private static BatchOutcome TrainBatch(
        TranslationMachine machine,
        string batchId,
        IReadOnlyList<TranslationLearningExample> examples)
    {
        // The batch is assembled from the passed rows with a common corpus source.
        var batch = new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: [SourceId]);

        try
        {
            // The product training path is called directly, without copies of what is being trained.
            var result = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            return new BatchOutcome(
                IsSuccess: result.IsSuccess,
                ErrorCode: result.ErrorCode,
                ErrorMessage: result.ErrorMessage,
                Value: result.Value,
                ThrewException: false,
                ExceptionText: "");
        }
        catch (Exception ex)
        {
            // The original behaviour: the parser interrupts the batch with an exception.
            return new BatchOutcome(
                IsSuccess: false,
                ErrorCode: "",
                ErrorMessage: "",
                Value: null,
                ThrewException: true,
                ExceptionText: $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    // ── Ordinary readings through the product flow ────────────────────────────────

    // Reading the whole panel through the ordinary consumer: the translator's orchestrator.
    private static IReadOnlyList<PanelAnswer> ReadPanel(TranslationMachine machine)
    {
        // The orchestrator is taken in the product way and not assembled around it.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        // The answers are collected in the order of the panel rows.
        var answers = new List<PanelAnswer>(Panel.Length);
        foreach (var row in Panel)
        {
            // The request is built exactly as the product call builds it.
            var request = new LogicalOrchestratorRequest(
                RunId: $"r53-{row.RowId}-{Guid.NewGuid():N}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: row.Source,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = SourceLang,
                    ["target_language"] = TargetLang,
                    ["topic_domain"] = Topic
                });

            var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
            Assert.True(run.IsSuccess, run.ErrorMessage);
            var value = run.Value!;

            // The service readings of the answer are read from the metrics of the flow.
            var metrics = value.FlowResult?.Metrics ?? new Dictionary<string, string>(StringComparer.Ordinal);
            var adapterId = metrics.TryGetValue("adapter_id", out var adapter) ? adapter : "не сообщено";
            var confidence = metrics.TryGetValue("confidence", out var raw) &&
                double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 0.0;

            // The reference is not substituted into the answer: the actual text is compared.
            var answerText = value.FinalHumanResult ?? string.Empty;
            answers.Add(new PanelAnswer(
                RowId: row.RowId,
                Source: row.Source,
                Gold: row.Gold,
                Answer: answerText,
                AdapterId: adapterId,
                Verdict: value.OverallVerdict,
                Confidence: confidence,
                ExactCorrect: string.Equals(answerText.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase)));
        }

        return answers;
    }

    // ── Slice and comparison of states ────────────────────────────────────────────

    // A slice of the accepted trained content of the live model.
    private static StateSnapshot Snapshot(TranslationMachine machine)
    {
        // The snapshot is taken by the product state exporter.
        var exported = machine.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var checkpoint = exported.Value!;

        // The executor of the needed direction is parsed separately: it is precisely its
        // memory that the training of this acceptance edits.
        var executor = checkpoint.Executors.FirstOrDefault(entry => entry.Direction == Direction);

        return new StateSnapshot(
            StableSha: StableSha(checkpoint),
            Version: checkpoint.Version,
            HistoryRows: checkpoint.TrainingHistory.Count,
            IdentityRows: checkpoint.StructuredTrainingIdentities?.Count ?? 0,
            KnnEntries: checkpoint.KnnStore.Entries.Count,
            ExactSourceEntries: executor?.ExactSourceMap.Count ?? 0,
            WordMapEntries: executor?.WordMap.Count ?? 0,
            PhraseMapEntries: executor?.PhraseMap.Count ?? 0);
    }

    // The stable fingerprint of the accepted trained content.
    //
    // The excluded fields are named explicitly: the export time mark ExportedAtUtc and
    // the time fields of the training history CpuMs, PeakRamMb, ElapsedMs. Without this
    // the fingerprint would change without a single new record into the memory. File
    // equality of the whole checkpoint is not replaced by this comparison.
    private static string StableSha(TranslationMachineCheckpoint checkpoint)
    {
        // A projection of the state: only the accepted trained content.
        var projection = new
        {
            checkpoint.Version,
            checkpoint.AccuracyAfterLastBatch,
            checkpoint.HasStructuredTraining,
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
            История = checkpoint.TrainingHistory
                .Select(entry => new
                {
                    entry.BatchId,
                    entry.RowsTrained,
                    entry.AccuracyBefore,
                    entry.AccuracyAfter,
                    entry.RewardMargin,
                    entry.PromotedUnitIds
                })
                .ToArray(),
            Опознания = checkpoint.StructuredTrainingIdentities
        };

        // The fingerprint is taken from the stable text of the projection.
        var text = JsonSerializer.Serialize(projection, StableJson);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    // ── The path of the readings ────────────────────────────────────────────────────────

    // The readings directory of this attempt inside the directory of launchers.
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
    // inside the assigned readings directory.
    //
    // Why this is needed here. The assigned readings directory of this attempt is already published:
    // its files are tracked by the repository. So each following run overwrote the
    // published readings. While the directory is not published, the run writes into it and stays
    // in the repository: this is a record of the experiment. After the publication the same run becomes a verification
    // one and visibly moves to the ignored test results directory.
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

    // ── The meter of an arm ──────────────────────────────────────────────────────

    // ArmMeter is the meter of one arm. Each stage is measured by a separate
    // line; an unknown value stays empty and does not turn into zero.
    private sealed class ArmMeter
    {
        private readonly string _armId;
        private readonly string _description;
        private readonly List<PhaseMeasurement> _phases = [];
        private readonly List<object> _panels = [];
        private readonly List<object> _batches = [];
        private readonly Process _process = Process.GetCurrentProcess();
        private object? _rejectionFootprint;
        private long? _checkpointBytes;
        private int _batchCalls;
        private int _assignedRows;
        private int _successfulLessons;
        private int _ordinaryReads;

        // An arm is created with a human-readable description of its purpose.
        public ArmMeter(string armId, string description)
        {
            _armId = armId;
            _description = description;
        }

        // Measure performs one stage and records its readings as a separate line.
        public T Measure<T>(string phaseName, Func<T> action)
        {
            // The initial readings of the measurement window.
            var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
            var processAllocatedStart = GC.GetTotalAllocatedBytes(precise: false);
            var cpuStart = ReadProcessorTime();
            var watch = Stopwatch.StartNew();

            // The stage itself is performed synchronously in the same thread, otherwise
            // the per-thread allocations could not be attributed to this stage.
            var value = action();

            // The final readings of the measurement window.
            watch.Stop();
            var cpuEnd = ReadProcessorTime();

            _phases.Add(new PhaseMeasurement(
                Стадия: phaseName,
                ВремяПоСтеннымЧасамМс: Math.Round(watch.Elapsed.TotalMilliseconds, 3),
                ПроцессорноеВремяПроцессаМс: cpuStart is null || cpuEnd is null
                    ? null
                    : Math.Round((cpuEnd.Value - cpuStart.Value).TotalMilliseconds, 3),
                ВыделеноПотокомБайт: GC.GetAllocatedBytesForCurrentThread() - allocatedStart,
                ВыделеноПроцессомБайт: GC.GetTotalAllocatedBytes(precise: false) - processAllocatedStart));

            return value;
        }

        // RecordPanel records the actual answers of the panel of one stage.
        public void RecordPanel(string phaseName, IReadOnlyList<PanelAnswer> answers)
        {
            // Each reading of the panel is counted in the actual budget of readings.
            _ordinaryReads += answers.Count;
            _panels.Add(new
            {
                Стадия = phaseName,
                ВерныхОтветов = answers.Count(answer => answer.ExactCorrect),
                ВсегоЧтений = answers.Count,
                Ответы = answers
            });
        }

        // RecordBatch records the actual outcome of one call of training a batch.
        public void RecordBatch(string phaseName, BatchOutcome outcome, int assignedRows)
        {
            // The actual doses are counted by the observed outcome and not by the plan.
            _batchCalls += 1;
            _assignedRows += assignedRows;
            _successfulLessons += outcome.Value?.RowsTrained ?? 0;
            _batches.Add(new
            {
                Стадия = phaseName,
                НазначеноСтрок = assignedRows,
                Успех = outcome.IsSuccess,
                КодОтказа = outcome.ErrorCode,
                СообщениеОтказа = outcome.ErrorMessage,
                ВыброшеноИсключение = outcome.ThrewException,
                ТекстИсключения = outcome.ExceptionText,
                ОбученоСтрокПоОтчёту = outcome.Value?.RowsTrained
            });
        }

        // RecordRejectionFootprint records the trace of a rejected batch in the memory.
        public void RecordRejectionFootprint(StateSnapshot before, StateSnapshot after)
        {
            // The comparison shows what exactly the refusal left in the live state.
            _rejectionFootprint = new
            {
                ОтпечатокСовпал = string.Equals(before.StableSha, after.StableSha, StringComparison.Ordinal),
                ВерсияДо = before.Version,
                ВерсияПосле = after.Version,
                СтрокИсторииДо = before.HistoryRows,
                СтрокИсторииПосле = after.HistoryRows,
                ОпознанийДо = before.IdentityRows,
                ОпознанийПосле = after.IdentityRows,
                ПарПамятиДо = before.KnnEntries,
                ПарПамятиПосле = after.KnnEntries,
                ЗаписейТочногоИсточникаДо = before.ExactSourceEntries,
                ЗаписейТочногоИсточникаПосле = after.ExactSourceEntries,
                ЗаписейСловаряДо = before.WordMapEntries,
                ЗаписейСловаряПосле = after.WordMapEntries
            };
        }

        // RecordCheckpointBytes records the actual size of the checkpoint.
        public void RecordCheckpointBytes(string checkpointPath)
        {
            // The size is read from disk: this is an observed value and not an estimate.
            _checkpointBytes = File.Exists(checkpointPath)
                ? new FileInfo(checkpointPath).Length
                : null;
        }

        // AssertAssignedDoses compares the actual doses of the arm with the assigned ones.
        public void AssertAssignedDoses(int batchCalls, int assignedRows, int successfulLessons, int ordinaryReads)
        {
            // A divergence of the dose is a violation of the budget and not a trifle of formatting.
            Assert.Equal(batchCalls, _batchCalls);
            Assert.Equal(assignedRows, _assignedRows);
            Assert.Equal(successfulLessons, _successfulLessons);
            Assert.Equal(ordinaryReads, _ordinaryReads);
        }

        // Write writes the readings file of the arm. It is always called, including when
        // the assertions fail, so that a red run preserves the measurement.
        public void Write()
        {
            // The peak of the working set relates to the whole process and is not divided by stages.
            long? peakWorkingSet;
            try
            {
                _process.Refresh();
                peakWorkingSet = _process.PeakWorkingSet64;
            }
            catch (PlatformNotSupportedException)
            {
                peakWorkingSet = null;
            }

            var payload = new
            {
                Назначение = FixId,
                Попытка = AttemptId,
                Плечо = _armId,
                ЧтоЭтоЗаПлечо = _description,
                ВремяЗаписиUtc = DateTimeOffset.UtcNow,
                ЧестноеОграничениеИзмерений = new[]
                {
                    "процессорное время относится ко всему процессу, не только к стадии",
                    "пик рабочего набора относится ко всему процессу и по стадиям не делится",
                    "выделения потоком относятся к стадии, выделения процессом включают посторонние потоки",
                    "свежая загрузка выполняется новым объектом переводчика в том же процессе операционной системы",
                    "неизвестные значения записаны пустыми и не превращены в ноль"
                },
                ФактическиеДозы = new
                {
                    ВызововОбученияПартии = _batchCalls,
                    НазначенныхСтрок = _assignedRows,
                    УспешныхУроковПоОтчёту = _successfulLessons,
                    ОбычныхЧтений = _ordinaryReads
                },
                ПикРабочегоНабораБайт = peakWorkingSet,
                РазмерКонтрольнойТочкиБайт = _checkpointBytes,
                СтадииИзмерения = _phases,
                ВызовыОбучения = _batches,
                СледОтклонённойПартии = _rejectionFootprint,
                Панели = _panels
            };

            // Recording the readings: a Unix line break, so that the whitespace check
            // before a commit does not complain about Windows line breaks.
            var path = Path.Combine(ReceiptDirectory(), $"arm-{_armId}-receipt.json");
            var json = JsonSerializer.Serialize(payload, ReceiptJson)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace("\r", "\n", StringComparison.Ordinal);
            if (!json.EndsWith('\n')) json += "\n";
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        // ReadProcessorTime reads the processor time of the process; on a platform without
        // this capability it returns an empty value instead of zero.
        private TimeSpan? ReadProcessorTime()
        {
            try
            {
                _process.Refresh();
                return _process.TotalProcessorTime;
            }
            catch (PlatformNotSupportedException)
            {
                return null;
            }
        }
    }

    // ── Data records ────────────────────────────────────────────────────────

    // A training pair: the identifier of the row, the source and the right translation.
    private sealed record LessonPair(string ExampleId, string Source, string Target);

    // A panel row: the identifier, the source, the reference and a human explanation.
    private sealed record PanelRow(string RowId, string Source, string Gold, string Meaning);

    // An actual answer of the panel: the text, the route, the verdict, the confidence, the correctness.
    private sealed record PanelAnswer(
        string RowId,
        string Source,
        string Gold,
        string Answer,
        string AdapterId,
        string Verdict,
        double Confidence,
        bool ExactCorrect);

    // The observed outcome of one call of training a batch.
    private sealed record BatchOutcome(
        bool IsSuccess,
        string ErrorCode,
        string ErrorMessage,
        LearningBatchResult? Value,
        bool ThrewException,
        string ExceptionText);

    // A slice of the accepted trained content and its counters.
    private sealed record StateSnapshot(
        string StableSha,
        string Version,
        int HistoryRows,
        int IdentityRows,
        int KnnEntries,
        int ExactSourceEntries,
        int WordMapEntries,
        int PhraseMapEntries);

    // The readings of one stage of the measurement.
    private sealed record PhaseMeasurement(
        string Стадия,
        double ВремяПоСтеннымЧасамМс,
        double? ПроцессорноеВремяПроцессаМс,
        long ВыделеноПотокомБайт,
        long ВыделеноПроцессомБайт);
}
