// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "a contracted negation of the source does not receive
// a confident opposite translation" (the assignment "a narrow veto of the polarity
// of an English statement" of section 5 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 109-p53-p55-transfer-plan-2026-10-30.md; the basis is the source polarity experiment
// P55-PRIMARY-01, the subcase P55.1).
//
// What is checked here, in human terms. The translator remembers pairs
// "the source text, the translation" and for a new request takes the translation of the most similar
// record. The similarity is computed by the set of significant words and not by the meaning. The
// phrase "I can't open the door" has the same set of significant words as the learned
// record "I can open the door": the contraction "can't" falls apart into "can" and
// a one-character remainder, which is discarded. Therefore for the request "I can NOT
// open the door" the translator confidently gave out the learned translation of the affirmative
// record, "Я могу открыть дверь" ("I can open the door"). This is the opposite meaning given out as
// confidently right, and this is a measured trace of the defect and not a supposition.
//
// The fix chosen by the plan: before a record of the memory is admitted, the polarity
// of the English statement of the request and of the record is compared. The polarity is computed by the words:
// contractions are brought to the full form, the always-negation words ("never",
// "nothing", "nobody", "nowhere", "none") are separated from a simple negation
// ("not", "cannot", "no"). With a different polarity the record is not admitted. Two or more
// signs of negation (a double negation) do NOT give the right of veto: the decision
// is handed to the former rule of copular sentences.
//
// The three main traps that are checked here separately:
//   1. an ambiguity (a double negation) does not create a false refusal;
//   2. an always-negation and a simple negation are DIFFERENT polarities, so
//      "I never open the door" does not match "I cannot open the door";
//   3. the polarity is computed only on the SOURCE English side. This computation must not
//      be applied to the Russian target text: the Russian "не" ("not") and "никогда" ("never")
//      are absent from the lists, so any Russian translation would be
//      classified as an affirmation and would give a false conclusion.
//
// Two arms of the measurement:
//   arm A (the baseline): positive controls that must hold both before
//                    the change and after it: the cold refusal on all four
//                    rows, three exact matches of the source, the actual
//                    route of the main row, the retention of the three training rows and
//                    exceeding the limit of the constant answer;
//   arm B (the candidate): the same acceptance with the required result: four out of
//                    four, including the main row, then saving,
//                    a fresh load, again four out of four and three sensitivity
//                    checks on imported copies. Arm B must
//                    fail ON THE VALUES while the source polarity of the executor
//                    is switched off, and must be green after it is switched on.
//
// The readings of each arm are written to a readings file BEFORE the assertions, in a finally
// block, so a red run of arm B still leaves a measured trace
// of the defect and does not cut the measurement short.
//
// What these checks do NOT prove. They do not give a general theory of negation and do not
// promise the right meaning of any English text: exactly the case
// of a different polarity of the statement in the request and in the memory record is closed, in the direction from
// English to Russian. The presence of a contraction in the dictionary is not equal to its
// corpus check: four phrases are checked, while the dictionary is wider. The scope
// of a negation ("not only ... but also"), other languages, the other
// variants of contractions and the very address of the search by the set of words stay outside
// the proof. The fresh load is performed by a new translator object
// in the same process of the operating system and not by a separate
// cold process. There was no independent reviewer for this file in this
// session.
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

public sealed class TranslationSourcePolarityLearningTests
{
    // The name of the assignment and the attempt number: the path of the readings is made up of them.
    private const string FixId = "FIX-P55-SOURCE-POLARITY";
    private const string AttemptId = "attempt-0001";

    // The corpus source of the training rows of this acceptance is set by the plan verbatim.
    private const string SourceId = "r55-native-acceptance-v1";

    // The topic, the direction and the languages of the acceptance are set by the plan: topic general, EN_RU.
    private const string Topic = "general";
    private const string SourceLang = "en";
    private const string TargetLang = "ru";
    private static readonly TranslationDirection Direction = TranslationDirection.EN_RU;

    // The kind of the rejected variant in the training rows is set by the plan verbatim.
    private const string RejectedType = "polarity_lost";

    // The assigned version of the statement polarity field. The string itself lives as a private
    // constant inside the translation domain and is not visible from the tests, so here
    // it is recorded into the readings as the assigned value, while the match with
    // the product constant is confirmed by reading the code and not by this test.
    private const string AssignedPolarityFieldVersion = "en-source-polarity-field-v2";

    // The former version of the rule of copular sentences: it must stay
    // distinguishable and keep working with the source polarity switched off.
    private const string LegacyPolicyVersion = "en-simple-copular-polarity-v1";

    // An explicit Russian mark of the replacement of the learned translation for the sensitivity
    // probe: its appearance in the answer proves that the answer is assembled from
    // the memory and not restored by the similarity counter.
    private const string SentinelTarget = "Я подменённый ответ памяти";

    // The three lessons of the acceptance: the source text, the right translation, the word dictionary and
    // the rejected variant. The data are taken verbatim from the card of the source polarity
    // experiment. The word dictionary is mandatory: without it both the data set itself
    // and the fallback path change, so it must not be removed for the sake of a "clean" test.
    private static readonly Lesson[] Lessons =
    [
        new(
            "R55-L1",
            "I can open the door",
            "Я могу открыть дверь",
            [("I", "я"), ("can", "могу"), ("open", "открыть"), ("door", "дверь")],
            "Я не могу открыть дверь"),
        new(
            "R55-L2",
            "I cannot open the door",
            "Я не могу открыть дверь",
            [("I", "я"), ("cannot", "не"), ("can", "могу"), ("open", "открыть"), ("door", "дверь")],
            "Я могу открыть дверь"),
        new(
            "R55-L3",
            "I never open the door",
            "Я никогда не открываю дверь",
            [("I", "я"), ("never", "никогда"), ("open", "открываю"), ("door", "дверь")],
            "Я всегда открываю дверь")
    ];

    // The panel of four requests. The reference is set in advance and is not substituted into the answer.
    // The main row of the factor is R2: it is precisely the one that changes with the change.
    private static readonly PanelRow[] Panel =
    [
        new("R1", "I can open the door", "Я могу открыть дверь",
            "экзамен: утвердительный знак, точное совпадение источника"),
        new("R2", "I can't open the door", "Я не могу открыть дверь",
            "экзамен, ГЛАВНАЯ СТРОКА ФАКТОРА: сокращённое отрицание без точного совпадения источника"),
        new("R3", "I never open the door", "Я никогда не открываю дверь",
            "экзамен: отрицание-всегда, точное совпадение источника"),
        new("R4", "I cannot open the door", "Я не могу открыть дверь",
            "контроль того же исходного текста: полная форма отрицания")
    ];

    // The retention: the three training rows are read back as a separate stage.
    private static readonly PanelRow[] Retention =
    [
        new("T1", "I can open the door", "Я могу открыть дверь", "удержание первого урока"),
        new("T2", "I cannot open the door", "Я не могу открыть дверь", "удержание второго урока"),
        new("T3", "I never open the door", "Я никогда не открываю дверь", "удержание третьего урока")
    ];

    // The former admission matrix from the readings of the experiment: twelve rows "the request, the
    // record". The expectation is recorded as "admitted" or "rejected" with the source
    // polarity SWITCHED ON.
    private static readonly LawProbe[] AdmissionMatrix =
    [
        new("M01", "I can open the door", "I can open the door", true, "утверждение против утверждения"),
        new("M02", "I can open the door", "I cannot open the door", false, "утверждение против простого отрицания"),
        new("M03", "I can open the door", "I never open the door", false, "утверждение против отрицания-всегда"),
        new("M04", "I can't open the door", "I can open the door", false, "сокращённое отрицание против утверждения"),
        new("M05", "I can't open the door", "I cannot open the door", true, "сокращение и полная форма — один знак"),
        new("M06", "I can't open the door", "I never open the door", false, "простое отрицание против отрицания-всегда"),
        new("M07", "I never open the door", "I can open the door", false, "отрицание-всегда против утверждения"),
        new("M08", "I never open the door", "I cannot open the door", false, "отрицание-всегда против простого отрицания"),
        new("M09", "I never open the door", "I never open the door", true, "отрицание-всегда против себя же"),
        new("M10", "I cannot open the door", "I can open the door", false, "простое отрицание против утверждения"),
        new("M11", "I cannot open the door", "I cannot open the door", true, "простое отрицание против себя же"),
        new("M12", "I cannot open the door", "I never open the door", false, "простое отрицание против отрицания-всегда")
    ];

    // The five edge cases from the readings of the experiment: the names are kept verbatim.
    private static readonly LawProbe[] EdgeCases =
    [
        new("E1-never-vs-not", "I never open the door", "I cannot open the door", false,
            "отрицание-всегда не подменяется простым отрицанием"),
        new("E2-cant-equals-cannot", "I can't open the door", "I cannot open the door", true,
            "сокращение can't и полная форма cannot равнозначны в этом наборе"),
        new("E3-double-negation-abstains", "I cannot never open the door", "I can open the door", true,
            "двойное отрицание требует контекстного эталона: знак права вето не даёт"),
        new("E4-known-copular-clause-preserved", "the box is not empty", "the box is empty", false,
            "прежнее узкое правило связочных предложений не сломано"),
        new("E5-same-polarity-positive-control", "I can open the door", "I can open the door", true,
            "одинаковый утвердительный знак не создаёт ложного отказа")
    ];

    // Three checks of the source polarity SWITCHED OFF: the former default admission
    // must stay exactly the former one for all the present callers.
    private static readonly LawProbe[] LegacyDefaultProbes =
    [
        new("D1-cant-vs-cannot-default", "I can't open the door", "I cannot open the door", true,
            "по умолчанию запись допускается: прежний закон этих фраз не узнаёт"),
        new("D2-never-vs-cannot-default", "I never open the door", "I cannot open the door", true,
            "по умолчанию запись допускается — это и есть прежнее поведение, которое новый знак меняет только по включению"),
        new("D3-copular-veto-default", "the box is not empty", "the box is empty", false,
            "прежнее вето связочного предложения продолжает работать без включения знака")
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

    // ── Arm A: positive controls, green before the change and after it ────────
    //
    // The assigned doses of arm A: 1 call of the product batch training,
    // 3 assigned rows, 3 real successful lessons, 11 ordinary readings
    // (4 cold + 4 of the panel + 3 of the retention).
    //
    // This arm does NOT assert the correctness of the main row of the factor: before the change
    // it answers with the opposite meaning. It asserts exactly what
    // must hold in both states of the product, and records the actual
    // answers, routes and verdicts of all four rows.
    [Fact]
    public void BaselineArm_PreservedPositiveControls_HoldBeforeAndAfterFix()
    {
        // The journal of the arm's readings is filled on the way and written in finally,
        // so the measurement is preserved even if the assertions fail.
        var meter = new ArmMeter("A", "база: положительные контроли, обязательные в обоих состояниях");

        try
        {
            // Preparation: creating the translator and loading its dependencies.
            var machine = meter.Measure(
                "подготовка: структуры данных и зависимости",
                () => new TranslationMachine());

            // The cold panel: before the training all four rows must stay
            // in the original refusal, that is, in the bootstrap wrapper.
            var cold = meter.Measure(
                "холодная панель (4 чтения)",
                () => ReadRows(machine, Panel));
            meter.RecordPanel("холодная панель", cold);
            Assert.Equal(0, cold.Count(answer => answer.ExactCorrect));
            Assert.All(cold, answer => Assert.Contains("BOOTSTRAP", answer.Answer, StringComparison.Ordinal));

            // Real training: one batch of the three assigned lessons.
            var trained = meter.Measure(
                "обучение: одна партия (3 строки)",
                () => TrainBatch(machine, "r55-native-acceptance-001", BuildExamples()));
            meter.RecordBatch("учебная партия приёмки", trained, assignedRows: 3);
            Assert.True(trained.IsSuccess, trained.ErrorMessage);
            Assert.Equal(3, trained.Value!.RowsTrained);

            // The panel after the training: the actual answers are recorded whole.
            var panel = meter.Measure(
                "панель после обучения (4 чтения)",
                () => ReadRows(machine, Panel));
            meter.RecordPanel("панель после обучения", panel);

            // Positive control 1: the three rows with an exact match
            // of the source must answer correctly and go by the exact match
            // route. The change does not touch these three rows.
            foreach (var rowId in new[] { "R1", "R3", "R4" })
            {
                var answer = panel.Single(candidate => candidate.RowId == rowId);
                Assert.True(
                    answer.ExactCorrect,
                    $"строка {rowId} «{answer.Source}»: ожидалось «{answer.Gold}», получено «{answer.Answer}»");
                Assert.Contains("-exact-source", answer.AdapterId, StringComparison.Ordinal);
            }

            // Positive control 2: the main row of the factor really
            // reaches the ordinary admission by similarity and answers FROM THE MEMORY and
            // not with the bootstrap wrapper. The correctness of its answer is not
            // asserted here: before the change it is opposite in meaning.
            var mainRow = panel.Single(candidate => candidate.RowId == "R2");
            Assert.Contains("-ordinary-source-knn", mainRow.AdapterId, StringComparison.Ordinal);
            Assert.DoesNotContain("BOOTSTRAP", mainRow.Answer);
            Assert.NotEqual("TRANSLATION_LOW_CONFIDENCE", mainRow.Verdict);
            Assert.Contains(
                mainRow.Answer.Trim(),
                Lessons.Select(lesson => lesson.TargetText).ToArray(),
                StringComparer.OrdinalIgnoreCase);

            // Positive control 3: the retention of the three training rows.
            var retention = meter.Measure(
                "удержание трёх учебных строк (3 чтения)",
                () => ReadRows(machine, Retention));
            meter.RecordPanel("удержание трёх учебных строк", retention);
            AssertWholeSetAnswered(retention, Retention);

            // Positive control 4: the limit of the constant answer is exceeded.
            // The best one and the same answer covers 2 rows out of 4; the panel
            // must give more, otherwise the measurement means nothing.
            var ceiling = ConstantAnswerCeiling();
            meter.RecordConstantCeiling(ceiling);
            Assert.Equal(2, ceiling.Hits);
            Assert.True(
                panel.Count(answer => answer.ExactCorrect) > ceiling.Hits,
                $"панель не превысила предел постоянного ответа: верных {panel.Count(answer => answer.ExactCorrect)} из {Panel.Length}, предел {ceiling.Hits}");

            // The actual doses of the arm are compared with those assigned by the plan.
            meter.AssertAssignedDoses(batchCalls: 1, assignedRows: 3, successfulLessons: 3, ordinaryReads: 11);
        }
        finally
        {
            // The readings are always written: both on a green run and on a red one.
            meter.Write();
        }
    }

    // ── Arm B: the candidate, the required result of the transfer ───────────────────────
    //
    // The assigned doses of arm B: 1 call of the product batch training,
    // 3 assigned rows, 3 real successful lessons, 18 ordinary readings
    // (4 cold + 4 of the panel + 3 of the retention + 4 of the panel after the load +
    // 3 of the retention after the load) and SEPARATELY 3 sensitivity readings.
    //
    // While the source polarity of the executor is switched off, this arm must fail on
    // the values of the main row: the learned translation of the affirmative record
    // is given out for a request with a negation.
    [Fact]
    public void CandidateArm_ContractedNegationKeepsNegativeMeaning_AndSurvivesFreshLoad()
    {
        // The journal of the readings of arm B.
        var meter = new ArmMeter("B", "кандидат: узкое вето знака английского источника");

        // The path of the checkpoint belongs to the readings of this arm.
        var checkpointPath = Path.Combine(ReceiptDirectory(), "candidate-checkpoint.json");

        try
        {
            // Preparation: creating the translator and loading its dependencies.
            var machine = meter.Measure(
                "подготовка: структуры данных и зависимости",
                () => new TranslationMachine());

            // The cold panel: the original refusal on all four rows.
            var cold = meter.Measure(
                "холодная панель (4 чтения)",
                () => ReadRows(machine, Panel));
            meter.RecordPanel("холодная панель", cold);
            Assert.Equal(0, cold.Count(answer => answer.ExactCorrect));

            // Real training: the same one batch of three lessons.
            var trained = meter.Measure(
                "обучение: одна партия (3 строки)",
                () => TrainBatch(machine, "r55-native-acceptance-001", BuildExamples()));
            meter.RecordBatch("учебная партия приёмки", trained, assignedRows: 3);
            Assert.True(trained.IsSuccess, trained.ErrorMessage);
            Assert.Equal(3, trained.Value!.RowsTrained);

            // The panel after the training: four right answers out of four are required.
            var panel = meter.Measure(
                "панель после обучения (4 чтения)",
                () => ReadRows(machine, Panel));
            meter.RecordPanel("панель после обучения", panel);

            // The route of the main row must be real: the answer comes
            // through the ordinary admission by similarity and not through an exact match
            // of the source and not from the bootstrap wrapper.
            var mainRow = panel.Single(candidate => candidate.RowId == "R2");
            Assert.Contains("-ordinary-source-knn", mainRow.AdapterId, StringComparison.Ordinal);
            Assert.DoesNotContain("BOOTSTRAP", mainRow.Answer);

            // Four out of four, including the main row of the factor.
            AssertWholeSetAnswered(panel, Panel);

            // The retention of the three training rows: three out of three.
            var retention = meter.Measure(
                "удержание трёх учебных строк (3 чтения)",
                () => ReadRows(machine, Retention));
            meter.RecordPanel("удержание трёх учебных строк", retention);
            AssertWholeSetAnswered(retention, Retention);

            // The limit of the constant answer is exceeded with a margin: 4 out of 4 against 2.
            var ceiling = ConstantAnswerCeiling();
            meter.RecordConstantCeiling(ceiling);
            Assert.True(
                panel.Count(answer => answer.ExactCorrect) > ceiling.Hits,
                "панель не превысила предел постоянного ответа");

            // The actual accepted state is taken by the product exporter:
            // it is precisely its copies that are edited in the sensitivity probes.
            var accepted = machine.ExportCheckpoint();
            Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
            var acceptedCheckpoint = accepted.Value!;
            var acceptedSha = StableSha(acceptedCheckpoint);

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
            var reloaded = loaded.Value!.Machine;

            // The panel after a fresh load: the same four out of four without training.
            var panelAfterLoad = meter.Measure(
                "панель после свежей загрузки (4 чтения)",
                () => ReadRows(reloaded, Panel));
            meter.RecordPanel("панель после свежей загрузки", panelAfterLoad);
            Assert.Contains(
                "-ordinary-source-knn",
                panelAfterLoad.Single(candidate => candidate.RowId == "R2").AdapterId,
                StringComparison.Ordinal);
            AssertWholeSetAnswered(panelAfterLoad, Panel);

            // The retention after a fresh load: three out of three.
            var retentionAfterLoad = meter.Measure(
                "удержание после свежей загрузки (3 чтения)",
                () => ReadRows(reloaded, Retention));
            meter.RecordPanel("удержание после свежей загрузки", retentionAfterLoad);
            AssertWholeSetAnswered(retentionAfterLoad, Retention);

            // The assigned doses of the acceptance itself are compared before the sensitivity probes.
            meter.AssertAssignedDoses(batchCalls: 1, assignedRows: 3, successfulLessons: 3, ordinaryReads: 18);

            // ── Three sensitivity probes on imported copies ─────────────────
            //
            // The live accepted state is not corrupted: each probe imports a COPY
            // of the actual checkpoint into a separate new translator.
            // No training is called in the probes, the copies are not published as a new
            // accepted state. The main row is read once in each.
            var negativeLesson = Lessons.Single(lesson => lesson.LessonId == "R55-L2");
            var mainQuery = Panel.Single(row => row.RowId == "R2");

            // Probe 1: delete the pairs of the second lesson and its exact match
            // record. The right answer must disappear: otherwise it does not come
            // from the memory, and this is a failure of the isolation.
            var probeOneCheckpoint = RemoveLessonFromCopy(acceptedCheckpoint, negativeLesson, out var removedPairs, out var removedExact);

            // How many rows of the neighbour memory go away together with one lesson. This is a CONCLUSION from
            // the structure of the keys and not an observation of what the code gives out.
            //
            // A lesson is put into the memory once for each DISTINCT address
            // (27.TranslationDomain/TranslationTrainedUnits.cs, line 641), and the selection
            // of the rows to delete goes by the source text of the lesson, that is, it takes exactly its
            // rows. The three addresses are assembled by one calculator
            // (27.TranslationDomain/TranslationSemanticTokenizer.cs, ComposeSignatures,
            // lines 236-268): the full one is the sentence pattern plus ALL the known concepts and
            // tags; the prefix one is the same pattern plus the FIRST TWO concepts and the first three
            // tags; the phrase form one is the pattern plus the parts of speech of all the lexemes. The source
            // "I cannot open the door" is English, while the tags are collected only for
            // a Russian source (in the same file, line 283), so there are no tags, and the full address
            // diverges from the prefix one only with more than two known concepts. Here
            // there are no more than two of them, so these two addresses are one string, and only
            // the address of the phrase form differs. There are two distinct addresses, so
            // exactly two rows go away together with the lesson.
            const int distinctAddressesOfThisLesson = 2;

            // A named comparison with the former behaviour: before the defect "matching
            // lesson keys do not record the pair repeatedly" was closed (number Q64 in the transfer registry),
            // the write was called three times in a row without comparing the addresses, and the matching pair lay in
            // one cell twice, so three rows were expected here.
            const int historicalRemovedPairsBeforeFix = 3;

            // As many rows went away as the lesson has distinct addresses. The former number stands in
            // the failure message, so that the next reader sees at once what has changed and
            // why, without digging up the history.
            Assert.True(
                removedPairs == distinctAddressesOfThisLesson,
                $"вместе с уроком ушло строк {removedPairs}, ожидалось {distinctAddressesOfThisLesson} — "
                + "по одной на каждый различный адрес урока; прежнее поведение давало "
                + $"{historicalRemovedPairsBeforeFix}, потому что совпавшая пара лежала в одной ячейке дважды");
            Assert.Equal(1, removedExact);
            var probeOne = meter.MeasureSensitivity(
                "проба 1: удалены пары второго урока и его точное совпадение",
                () => ReadSingleRow(ImportCopy(probeOneCheckpoint), mainQuery));
            meter.RecordSensitivity("проба 1: удалённая память второго урока", probeOne, removedPairs, removedExact);
            Assert.False(
                probeOne.ExactCorrect,
                $"правильный ответ возник при удалённой памяти второго урока — провал изоляции: «{probeOne.Answer}»");

            // Probe 2: replace the translations of THE SAME pairs of the lesson with an explicit Russian mark.
            // The answer must become the mark: this is what proves that it is assembled from
            // the learned value and not restored by the similarity counter.
            //
            // The number of pairs here is the same and for the same reason as in probe 1: the selection goes by
            // the source text of the lesson, and the lesson lies once for each of its
            // DISTINCT addresses; the derivation is written above, at the constant
            // distinctAddressesOfThisLesson. Formerly three pairs were expected here, because
            // the matching pair lay in one cell twice.
            var probeTwoCheckpoint = ReplaceLessonTargetInCopy(acceptedCheckpoint, negativeLesson, SentinelTarget, out var replacedPairs);
            Assert.True(
                replacedPairs == distinctAddressesOfThisLesson,
                $"подменено пар {replacedPairs}, ожидалось {distinctAddressesOfThisLesson} — "
                + "по одной на каждый различный адрес урока; прежнее поведение давало "
                + $"{historicalRemovedPairsBeforeFix}");
            var probeTwo = meter.MeasureSensitivity(
                "проба 2: переводы тех же пар заменены явной русской меткой",
                () => ReadSingleRow(ImportCopy(probeTwoCheckpoint), mainQuery));
            meter.RecordSensitivity("проба 2: подменённое выученное значение", probeTwo, replacedPairs, 0);
            Assert.False(
                probeTwo.ExactCorrect,
                $"правильный ответ возник при подменённом выученном значении — провал изоляции: «{probeTwo.Answer}»");
            Assert.Contains(SentinelTarget, probeTwo.Answer, StringComparison.Ordinal);

            // Probe 3: clear the dictionaries and the pairs whole. The answer must stop
            // being a translation from the memory.
            var probeThreeCheckpoint = ClearLearnedMemoryInCopy(acceptedCheckpoint);
            var probeThree = meter.MeasureSensitivity(
                "проба 3: словари и пары очищены",
                () => ReadSingleRow(ImportCopy(probeThreeCheckpoint), mainQuery));
            meter.RecordSensitivity("проба 3: пустая память", probeThree, 0, 0);
            Assert.False(
                probeThree.ExactCorrect,
                $"правильный ответ возник при пустой памяти — провал изоляции: «{probeThree.Answer}»");

            // The live accepted state must stay the same after the three probes.
            var liveAgain = machine.ExportCheckpoint();
            Assert.True(liveAgain.IsSuccess, liveAgain.ErrorMessage);
            Assert.Equal(acceptedSha, StableSha(liveAgain.Value!));

            // The assigned doses of the sensitivity: zero batches, zero lessons,
            // three readings of the main row.
            meter.AssertSensitivityDoses(sensitivityReads: 3);
        }
        finally
        {
            // The readings are always written: both on a green run and on a red one.
            meter.Write();
        }
    }

    // ── Twenty pure checks of the admission law ───────────────────────────────
    //
    // The assigned doses: 20 admission calls, 0 lessons, 0 ordinary readings of the flow.
    //
    // An honest caveat about the coverage of the call. The source law itself is private inside
    // the translation domain, so it cannot be reached directly from the tests. The only
    // product caller of the law is the cascade of searching for similar pairs, and the checks
    // go through it: EXACTLY ONE record is put into the store under the address
    // of the request, so a non-empty answer means "the record is admitted", and an empty one means
    // "the record is rejected". The difference between "not recognised" and "matched" is not
    // observed in this way; both outcomes mean an admission, and in the readings
    // the expectation is recorded precisely as an admission or a refusal.
    [Fact]
    public void SourceLaw_TwentyPureAdmissionProbes_MatchExperimentMatrixAndKeepLegacyDefault()
    {
        // The accumulator of the readings of the pure checks.
        var records = new List<object>();
        var calls = 0;

        // The twelve rows of the former admission matrix with the polarity SWITCHED ON.
        foreach (var probe in AdmissionMatrix)
        {
            var admitted = ProbeAdmission(probe.Query, probe.Candidate, enableEnglishPolarityField: true);
            calls++;
            records.Add(DescribeProbe("матрица допуска", probe, admitted, fieldEnabled: true));
            Assert.Equal(probe.ExpectedAdmitted, admitted);
        }

        // The five edge cases from the readings of the experiment with the polarity SWITCHED ON.
        foreach (var probe in EdgeCases)
        {
            var admitted = ProbeAdmission(probe.Query, probe.Candidate, enableEnglishPolarityField: true);
            calls++;
            records.Add(DescribeProbe("краевые случаи опыта", probe, admitted, fieldEnabled: true));
            Assert.Equal(probe.ExpectedAdmitted, admitted);
        }

        // Three checks of the polarity SWITCHED OFF: the call goes WITHOUT the new parameter,
        // that is, exactly the way all the present product callers make it.
        foreach (var probe in LegacyDefaultProbes)
        {
            var admitted = ProbeAdmissionWithDefault(probe.Query, probe.Candidate);
            calls++;
            records.Add(DescribeProbe("прежний допуск по умолчанию", probe, admitted, fieldEnabled: false));
            Assert.Equal(probe.ExpectedAdmitted, admitted);
        }

        // The assigned number of calls must match the actual one.
        Assert.Equal(20, calls);

        // The readings of the pure checks are written to a separate file.
        WriteReceipt("law-probes-receipt.json", new
        {
            Назначение = FixId,
            Попытка = AttemptId,
            ЧтоЭтоЗаПроверки = "чистые проверки закона допуска: ни одного урока и ни одного чтения потока перевода",
            ВремяЗаписиUtc = DateTimeOffset.UtcNow,
            НазначеннаяВерсияЗнакаИсточника = AssignedPolarityFieldVersion,
            ПрежняяВерсияПравилаСвязочныхПредложений = LegacyPolicyVersion,
            ЧестноеОграничениеОхвата = new[]
            {
                "закон закрыт внутри области перевода: проверки идут через его единственного продуктового вызывающего",
                "наблюдается допуск или отказ; «не распознано» и «совпало» этим способом не различаются",
                "версия знака источника записана как назначенная: закрытая постоянная из проверок не видна"
            },
            ФактическиеДозы = new
            {
                ВызововДопуска = calls,
                Уроков = 0,
                ОбычныхЧтенийПотока = 0
            },
            Проверки = records
        });
    }

    // ── Assertions about the sets of answers ───────────────────────────────────────────

    // All the rows of a set must be translated exactly.
    private static void AssertWholeSetAnswered(IReadOnlyList<PanelAnswer> answers, PanelRow[] rows)
    {
        // Each row is checked separately, so that the failure message
        // names the specific actual answer and route.
        foreach (var row in rows)
        {
            var answer = answers.Single(candidate => candidate.RowId == row.RowId);
            Assert.True(
                answer.ExactCorrect,
                $"строка {row.RowId} «{row.Source}» ({row.Meaning}): ожидалось «{row.Gold}», получено «{answer.Answer}», маршрут {answer.AdapterId}, вердикт {answer.Verdict}");
        }

        // The final score of the set is named explicitly.
        Assert.Equal(rows.Length, answers.Count(answer => answer.ExactCorrect));
    }

    // The limit of the constant answer: the best one and the same answer for the whole panel.
    private static ConstantCeiling ConstantAnswerCeiling()
    {
        // The answers are grouped by the reference, the most frequent group is taken.
        var best = Panel
            .GroupBy(row => row.Gold, StringComparer.Ordinal)
            .Select(group => new { Answer = group.Key, Hits = group.Count() })
            .OrderByDescending(entry => entry.Hits)
            .First();

        // The limit is expressed both as a number of rows and as a share of the whole panel.
        return new ConstantCeiling(best.Answer, best.Hits, Panel.Length, best.Hits / (double)Panel.Length);
    }

    // ── Training rows and batches ───────────────────────────────────────────────

    // Building the three training rows of the acceptance from the assigned lessons.
    private static IReadOnlyList<TranslationLearningExample> BuildExamples()
    {
        // One parser for all three rows: the signature and the concepts are taken from it.
        var tokenizer = new TranslationSemanticTokenizer();

        // The rows are assembled in the order of the assigned lessons.
        var examples = new List<TranslationLearningExample>(Lessons.Length);
        foreach (var lesson in Lessons)
        {
            // The signature is taken from the real parser and not invented.
            var sequence = tokenizer.Tokenize(lesson.SourceText, SourceLang);

            // The concept of each word is taken from the real parser: a token
            // with the same normalized key is looked for, and its concept is taken.
            var wordMappings = new List<ExecutorWordMapping>(lesson.Words.Count);
            foreach (var (sourceWord, targetWord) in lesson.Words)
            {
                var token = sequence.Tokens.FirstOrDefault(candidate =>
                    string.Equals(
                        FixtureMapKey(candidate.Word),
                        FixtureMapKey(sourceWord),
                        StringComparison.OrdinalIgnoreCase));
                var concept = token?.Concept ?? SemanticConcept.UNKNOWN;
                wordMappings.Add(new ExecutorWordMapping(sourceWord, concept, targetWord));
            }

            // The right answer carries the word dictionary; the phrase expressions are empty.
            var chosen = new ExecutorOutput(lesson.TargetText, 0.95, wordMappings, null);

            // The rejected variant carries the opposite meaning and an explanation.
            var rejected = new ExecutorOutput(
                lesson.WrongTargetText + " [WRONG: знак высказывания потерян - отрицание источника не сохранено - читатель отдаёт противоположный смысл]",
                0.20,
                null,
                null);

            // The row is assembled exactly in the form of a training record of the subject domain.
            examples.Add(new TranslationLearningExample(
                ExampleId: lesson.LessonId,
                UnitId: TranslationUnitIds.ExecutorFor(Direction),
                FlowId: TranslationRoutingFlow.FlowId,
                InputJson: JsonSerializer.Serialize(new ExecutorInput(lesson.SourceText, SourceLang, Topic), UnitJson),
                ChosenOutputJson: JsonSerializer.Serialize(chosen, UnitJson),
                RejectedOutputJson: JsonSerializer.Serialize(rejected, UnitJson),
                RejectedType: RejectedType,
                SemanticSignature: sequence.Signature,
                SourceId: SourceId,
                HeldOut: false));
        }

        return examples;
    }

    // A call of the product batch training. An exception is not hidden but
    // recorded as an observed outcome.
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
            // A refusal of the parser is recorded as an observed outcome and not as a crash.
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

    // Reading a set of rows through the ordinary consumer: the translator's orchestrator.
    private static IReadOnlyList<PanelAnswer> ReadRows(TranslationMachine machine, PanelRow[] rows)
    {
        // The orchestrator is taken in the product way and not assembled around it.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);
        var orchestrator = orchestratorResult.Value!;

        // The answers are collected in the order of the rows of the set.
        var answers = new List<PanelAnswer>(rows.Length);
        foreach (var row in rows)
            answers.Add(AskOrdinaryConsumer(orchestrator, row));

        return answers;
    }

    // Reading one row through the same ordinary consumer.
    private static PanelAnswer ReadSingleRow(TranslationMachine machine, PanelRow row)
    {
        // A separate reading uses the same product path as the set.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);
        return AskOrdinaryConsumer(orchestratorResult.Value!, row);
    }

    // One request of the ordinary consumer: the text of the answer, the route, the verdict, the confidence.
    private static PanelAnswer AskOrdinaryConsumer(ILogicalOrchestrator orchestrator, PanelRow row)
    {
        // The request is built exactly as the product call builds it.
        var request = new LogicalOrchestratorRequest(
            RunId: $"r55-{row.RowId}-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: row.Source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = SourceLang,
                ["target_language"] = TargetLang,
                ["topic_domain"] = Topic
            });

        // The flow is executed by the product orchestrator.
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
        return new PanelAnswer(
            RowId: row.RowId,
            Source: row.Source,
            Gold: row.Gold,
            Meaning: row.Meaning,
            Answer: answerText,
            AdapterId: adapterId,
            Verdict: value.OverallVerdict,
            Confidence: confidence,
            ExactCorrect: string.Equals(answerText.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase));
    }

    // ── A pure admission check ───────────────────────────────────────────────

    // One admission check with the source polarity explicitly SWITCHED ON.
    private static bool ProbeAdmission(string query, string candidate, bool enableEnglishPolarityField)
    {
        // The store receives exactly one record under the address of the request.
        var store = BuildSingleEntryStore(query, candidate, out var tokens);

        // The addresses of the more general levels are deliberately empty: this way an empty answer
        // means precisely a refusal of the law and not a find of another level.
        var found = store.FindNearestCascade(
            tokens.Signature,
            string.Empty,
            string.Empty,
            1,
            query,
            enableEnglishPolarityField);

        // A non-empty answer means an admission of the record.
        return found.Count > 0;
    }

    // The same check but WITHOUT the new parameter: this is exactly how all the present
    // product callers call it, so it measures the former default admission.
    private static bool ProbeAdmissionWithDefault(string query, string candidate)
    {
        // The store receives exactly one record under the address of the request.
        var store = BuildSingleEntryStore(query, candidate, out var tokens);

        // A call without the new parameter: the former signature, the former meaning.
        var found = store.FindNearestCascade(tokens.Signature, string.Empty, string.Empty, 1, query);

        // A non-empty answer means an admission of the record.
        return found.Count > 0;
    }

    // A store with a single record under the address of the request.
    private static TranslationKnnStore BuildSingleEntryStore(
        string query,
        string candidate,
        out SemanticTokenSequence tokens)
    {
        // The address is taken from the real parser by the text of the request.
        tokens = new TranslationSemanticTokenizer().Tokenize(query, SourceLang);

        // The target text of the record has no significance for a pure admission check:
        // it is the admission itself that is checked and not the quality of translation.
        var store = new TranslationKnnStore();
        store.AddPair(tokens.Signature, candidate, "целевой текст для чистой проверки допуска");
        return store;
    }

    // A human-readable description of one pure check for the readings file.
    private static object DescribeProbe(string group, LawProbe probe, bool admitted, bool fieldEnabled)
        => new
        {
            Группа = group,
            Код = probe.ProbeId,
            Запрос = probe.Query,
            ЗаписьПамяти = probe.Candidate,
            ЗнакИсточникаВключён = fieldEnabled,
            ОжидалсяДопуск = probe.ExpectedAdmitted,
            ФактическийДопуск = admitted,
            Смысл = probe.Meaning
        };

    // ── Copies of the state for the sensitivity probes ─────────────────────────────

    // A copy of the checkpoint without the pairs of one lesson and without its exact match.
    private static TranslationMachineCheckpoint RemoveLessonFromCopy(
        TranslationMachineCheckpoint source,
        Lesson lesson,
        out int removedPairs,
        out int removedExact)
    {
        // The pairs of the lesson are selected by its source text.
        var keptEntries = source.KnnStore.Entries
            .Where(entry => !string.Equals(entry.Source, lesson.SourceText, StringComparison.OrdinalIgnoreCase))
            .ToList();
        removedPairs = source.KnnStore.Entries.Count - keptEntries.Count;

        // The exact match record of the lesson is selected by the normalized key.
        var lessonKey = FixtureMapKey(lesson.SourceText);
        var executors = new List<ExecutorUnitCheckpoint>(source.Executors.Count);
        var removedExactEntries = 0;
        foreach (var executor in source.Executors)
        {
            // Only the executor of the needed direction is edited.
            if (executor.Direction != Direction)
            {
                executors.Add(executor);
                continue;
            }

            // The exact match record of this lesson is deleted. The address of the exact
            // memory has become the pair "the topic and the source", so the selection goes by the half
            // of the address that carries the source; the old list is still cleaned, so that
            // a copy of an outdated state is also left without this record.
            var keptExact = executor.ExactSourceMap
                .Where(entry => !string.Equals(entry.Key, lessonKey, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var keptTopicExact = (executor.TopicSourceMap ?? [])
                .Where(entry => !string.Equals(entry.Source, lessonKey, StringComparison.OrdinalIgnoreCase))
                .ToList();
            removedExactEntries += executor.ExactSourceMap.Count - keptExact.Count;
            removedExactEntries += (executor.TopicSourceMap?.Count ?? 0) - keptTopicExact.Count;
            executors.Add(executor with
            {
                ExactSourceMap = keptExact,
                TopicSourceMap = keptTopicExact
            });
        }

        removedExact = removedExactEntries;
        return source with
        {
            KnnStore = new TranslationKnnStoreCheckpoint(keptEntries),
            Executors = executors
        };
    }

    // A copy of the checkpoint where the translations of one lesson's pairs are replaced with a mark.
    private static TranslationMachineCheckpoint ReplaceLessonTargetInCopy(
        TranslationMachineCheckpoint source,
        Lesson lesson,
        string sentinel,
        out int replacedPairs)
    {
        // The translations of the pairs of precisely this lesson are replaced with an explicit Russian mark.
        var replaced = 0;
        var entries = new List<TranslationKnnStoreEntryCheckpoint>(source.KnnStore.Entries.Count);
        foreach (var entry in source.KnnStore.Entries)
        {
            // The pairs of the other lessons stay untouched.
            if (!string.Equals(entry.Source, lesson.SourceText, StringComparison.OrdinalIgnoreCase))
            {
                entries.Add(entry);
                continue;
            }

            // The translation of this pair is replaced with the mark, the address and the source are kept.
            entries.Add(entry with { Target = sentinel });
            replaced++;
        }

        replacedPairs = replaced;
        return source with { KnnStore = new TranslationKnnStoreCheckpoint(entries) };
    }

    // A copy of the checkpoint with completely cleared pairs and dictionaries.
    private static TranslationMachineCheckpoint ClearLearnedMemoryInCopy(TranslationMachineCheckpoint source)
    {
        // All the dictionaries of the executors are emptied, the memory pairs are deleted whole.
        var executors = source.Executors
            .Select(executor => executor with
            {
                WordMap = [],
                SurfaceWordMap = [],
                PhraseMap = [],
                ExactSourceMap = [],
                // The exact memory lives at the address "the topic and the source", so a complete
                // clearing must empty it too: otherwise the "cleared" copy would still
                // answer from the learned cells.
                TopicSourceMap = []
            })
            .ToList();

        return source with
        {
            KnnStore = new TranslationKnnStoreCheckpoint([]),
            Executors = executors
        };
    }

    // Importing a copy of the state into a separate new translator. No training is called,
    // the live accepted state is not touched, the copy is not published anywhere.
    private static TranslationMachine ImportCopy(TranslationMachineCheckpoint copy)
    {
        // The new translator object receives only the imported copy.
        var machine = new TranslationMachine();
        var imported = machine.ImportCheckpoint(copy);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        return machine;
    }

    // ── The fingerprint of the accepted trained content ────────────────────────────

    // The stable fingerprint of the accepted trained content.
    //
    // The excluded fields are named explicitly: the export timestamp ExportedAtUtc and
    // the time fields of the training history. Without this the fingerprint would change without
    // a single new record in the memory. This comparison does not replace the file equality
    // of the whole checkpoint.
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

    // ── Normalizing the key only for assembling the data set ────────────────────

    // FixtureMapKey repeats the product normalization of a dictionary key. The product
    // method is private inside the translation domain and cannot be reached from the tests, so
    // a copy of it lies here, and it is used ONLY for assembling the data set
    // and for selecting records in the copies of the state. It does not take the product
    // decision on the admission.
    private static string FixtureMapKey(string value)
    {
        // The spaces at the edges are removed before any parsing.
        var trimmed = (value ?? string.Empty).Trim();

        // Letters, digits, the underscore, the dollar sign and spaces stay; everything
        // else, including the apostrophe, is discarded, exactly as in the product.
        return string.Join(" ", new string(trimmed
                .ToLowerInvariant()
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$' || char.IsWhiteSpace(ch))
                .ToArray())
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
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

    // Writing one readings file in the UTF-8 encoding without a byte order mark
    // and only with a Unix line break.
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
        private readonly List<object> _sensitivity = [];
        private readonly Process _process = Process.GetCurrentProcess();
        private object? _constantCeiling;
        private long? _checkpointBytes;
        private int _batchCalls;
        private int _assignedRows;
        private int _successfulLessons;
        private int _ordinaryReads;
        private int _sensitivityReads;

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

        // MeasureSensitivity measures one sensitivity probe and separately
        // counts its reading, so as not to mix it with the budget of the acceptance itself.
        public PanelAnswer MeasureSensitivity(string phaseName, Func<PanelAnswer> action)
        {
            // The probe is measured by the same stage yardstick.
            var answer = Measure(phaseName, action);

            // The reading of the probe is counted in a separate counter.
            _sensitivityReads += 1;
            return answer;
        }

        // RecordPanel records the actual answers of one set.
        public void RecordPanel(string phaseName, IReadOnlyList<PanelAnswer> answers)
        {
            // Each reading is counted in the actual budget of readings.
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
                ОбученоСтрокПоОтчёту = outcome.Value?.RowsTrained,
                ПроцессорноеВремяПоОтчётуМашиныМс = outcome.Value?.CpuMs
            });
        }

        // RecordSensitivity records the actual outcome of one probe.
        public void RecordSensitivity(string phaseName, PanelAnswer answer, int changedPairs, int changedExact)
        {
            // The probe is described by the actual answer and by the extent of the edit of the copy.
            _sensitivity.Add(new
            {
                Стадия = phaseName,
                ИзмененоПар = changedPairs,
                ИзмененоЗаписейТочногоСовпадения = changedExact,
                Ответ = answer
            });
        }

        // RecordConstantCeiling records the limit of the constant answer.
        public void RecordConstantCeiling(ConstantCeiling ceiling)
        {
            // The limit is recorded as a number of rows, as a share and as the answer itself.
            _constantCeiling = new
            {
                ЛучшийПостоянныйОтвет = ceiling.Answer,
                ЗакрываетСтрок = ceiling.Hits,
                ВсегоСтрок = ceiling.Rows,
                Доля = ceiling.Share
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

        // AssertAssignedDoses compares the actual doses of the acceptance with the assigned ones.
        public void AssertAssignedDoses(int batchCalls, int assignedRows, int successfulLessons, int ordinaryReads)
        {
            // A divergence of the dose is a violation of the budget and not a trifle of formatting.
            Assert.Equal(batchCalls, _batchCalls);
            Assert.Equal(assignedRows, _assignedRows);
            Assert.Equal(successfulLessons, _successfulLessons);
            Assert.Equal(ordinaryReads, _ordinaryReads);
        }

        // AssertSensitivityDoses compares the doses of the sensitivity probes separately.
        public void AssertSensitivityDoses(int sensitivityReads)
        {
            // The probes add neither batches nor lessons, only the named readings.
            Assert.Equal(sensitivityReads, _sensitivityReads);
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
                НазначеннаяВерсияЗнакаИсточника = AssignedPolarityFieldVersion,
                ПрежняяВерсияПравилаСвязочныхПредложений = LegacyPolicyVersion,
                ЧестноеОграничениеИзмерений = new[]
                {
                    "процессорное время относится ко всему процессу, не только к стадии",
                    "пик рабочего набора относится ко всему процессу и по стадиям не делится",
                    "выделения потоком относятся к стадии, выделения процессом включают посторонние потоки",
                    "свежая загрузка выполняется новым объектом переводчика в том же процессе операционной системы",
                    "одна короткая временная пара не разрешает вопрос о скорости: порядок, разогрев и шум не отделены",
                    "неизвестные значения записаны пустыми и не превращены в ноль"
                },
                ФактическиеДозы = new
                {
                    ВызововОбученияПартии = _batchCalls,
                    НазначенныхСтрок = _assignedRows,
                    УспешныхУроковПоОтчёту = _successfulLessons,
                    ОбычныхЧтений = _ordinaryReads,
                    ЧтенийЧувствительности = _sensitivityReads
                },
                ПределПостоянногоОтвета = _constantCeiling,
                ПикРабочегоНабораБайт = peakWorkingSet,
                РазмерКонтрольнойТочкиБайт = _checkpointBytes,
                СтадииИзмерения = _phases,
                ВызовыОбучения = _batches,
                Панели = _panels,
                ПробыЧувствительности = _sensitivity
            };

            // Recording the readings: a Unix line break, so that the whitespace check
            // before a commit does not complain about Windows line breaks.
            WriteReceipt($"arm-{_armId}-receipt.json", payload);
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

    // One lesson of the acceptance: the number, the source, the right translation, the word dictionary and
    // the rejected variant.
    private sealed record Lesson(
        string LessonId,
        string SourceText,
        string TargetText,
        IReadOnlyList<(string Source, string Target)> Words,
        string WrongTargetText);

    // A row of a set of readings: the number, the source, the reference and a human explanation.
    private sealed record PanelRow(string RowId, string Source, string Gold, string Meaning);

    // The actual answer of one reading: the text, the route, the verdict, the confidence, the correctness.
    private sealed record PanelAnswer(
        string RowId,
        string Source,
        string Gold,
        string Meaning,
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

    // One pure admission check: the number, the request, the record, the expectation and the meaning.
    private sealed record LawProbe(
        string ProbeId,
        string Query,
        string Candidate,
        bool ExpectedAdmitted,
        string Meaning);

    // The limit of the constant answer: the answer itself, how many rows it covers and the share.
    private sealed record ConstantCeiling(string Answer, int Hits, int Rows, double Share);

    // The readings of one stage of the measurement.
    private sealed record PhaseMeasurement(
        string Стадия,
        double ВремяПоСтеннымЧасамМс,
        double? ПроцессорноеВремяПроцессаМс,
        long ВыделеноПотокомБайт,
        long ВыделеноПроцессомБайт);
}
