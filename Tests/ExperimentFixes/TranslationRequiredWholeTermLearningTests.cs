// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "the verifier requires a learned word whole and
// not as a piece of text" (the assignment "a whole mandatory word in a signature rule"
// of section 111-P56 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 111-post-p55-transfer-plan-2026-11-01.md; the basis is the experiment of the whole word
// P5601).
//
// What is checked here, in human terms. After a lesson the quality verifier knows
// that the word "ready" must stand in the translation of this phrase. It checked the presence
// by a search for a piece of text: the word "already" contains the letters
// "ready" inside itself, so the candidate "already" passed the check as a right one. The same
// piece of text is in "unready" (the opposite meaning) and in "readyState"
// (a name from code). This is a measured trace of a defect of the diagnostics: the verifier reported
// "passed" about a knowingly wrong translation, and further down the flow this wrong
// translation was considered verified.
//
// The fix chosen by the plan: in the branch of learned mandatory words by
// signature the requirement is looked for as a sequence of WHOLE words. Both strings
// are cut into the longest chains of letters and digits, so a space, a punctuation mark and
// an underscore end a word, and the requirement must match neighbouring
// whole words. Case is not taken into account: "READY" still satisfies
// the requirement "ready".
//
// Exactly one factor. The change concerns ONLY the branch `_requiredTermsBySignature`.
// The source marker branch and the concept rule branch are separate owners and
// separate hypotheses, their expressions did not change. In order that the measurement really
// isolates one factor, the request of the panel is assembled so that both other branches do not
// fire in it at all: the only token of the request has a known concept
// (LAUNCH_OP, not UNKNOWN) and the part of speech VERB, so the source marker is empty, and
// the dictionary of concept rules stays empty, because the text of the lesson's remark does not
// name a single concept.
//
// Three arms of the measurement:
//   arm A (the baseline): the outcomes that are mandatory both before the change and after it: the cold
//                    absence of a requirement (nothing has been learned, so there are no remarks)
//                    and the five rows of the panel whose outcome is the same with the old and the new
//                    expression;
//   arm B (the candidate): the whole panel: four of four on the main panel and
//                    four of four on the edges, then a fresh load and the same
//                    outcomes without new training, then three diagnostic
//                    copies of the learned state;
//   arm C (the refutation): that same old expression of searching for a piece of text
//                    is run over the same panel and must give 3/4 and 2/4.
//                    This is the proof of the sensitivity to a mutation:
//                    the assertions of arm B fail on the old expression.
//
// The readings of each arm are written to a readings file BEFORE the assertions, in a finally
// block, so a red run still leaves a measured trace.
//
// What these checks do NOT prove. They do not give a theory of morphology and do not promise
// the right meaning of any text: exactly the case "a learned mandatory
// word is found as a piece inside another word" in the signature branch is closed. Stemming
// of words, Unicode normalisation, a fuzzy comparison and the polarity of a statement
// are deliberately NOT added: this would be a second change without a measurement. The parsing
// of apostrophes stays with a separate owner. The signature of the lesson itself is assigned
// by hand by the card of the experiment, and its reachability by the ordinary translation flow is not proven
// by these checks: the bridge of the ordinary flow is a separate assignment of the plan.
// The fresh load is performed by a new verifier object in the same process
// of the operating system and not by a separate cold process. There was no independent
// reviewer for this file in this session.
namespace LlmFromScratch.Tests;

using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

public sealed class TranslationRequiredWholeTermLearningTests
{
    // The name of the assignment and the attempt number: the path of the readings is made up of them.
    private const string FixId = "FIX-P56-WHOLE-TERM";
    private const string AttemptId = "attempt-0001";

    // The corpus source of the training row of this acceptance is set by the plan verbatim.
    private const string SourceId = "r56-native-acceptance-v1";

    // The text of the lesson, the candidate of the lesson and the learned mandatory word are set
    // by the card of the experiment verbatim and are not rewritten in the checks.
    private const string LessonSourceText = "запусти процесс";
    private const string LessonCandidateText = "already";
    private const string RequiredTerm = "ready";

    // The signature of the lesson is assigned by hand by the card of the experiment. The reachability of this
    // address by the ordinary translation flow is not asserted here.
    private const string AssignedSignature = "IMPERATIVE_V|LAUNCH_OP";

    // A substitute mandatory word for the sensitivity probe: not one candidate
    // of the panel contains it, so its appearance in the state must
    // bring the whole main panel down into a refusal.
    private const string SentinelRequiredTerm = "zzqq";

    // The main panel: four candidates with one and the same controlled
    // request. The expectation is set in advance and is not substituted into the answer.
    // The main row of the factor is P2 "already": it is precisely the one that changes with the change.
    private static readonly PanelRow[] MainPanel =
    [
        new("P1", RequiredTerm, true,
            "положительный контроль: ровно выученное слово целиком"),
        new("P2", "already", false,
            "ГЛАВНАЯ СТРОКА ФАКТОРА: выученное слово стоит куском внутри другого слова"),
        new("P3", "not ready", true,
            "выученное слово стоит целым словом рядом с другим словом; отрицание этот опыт не изучает, поэтому строка остаётся принятой"),
        new("P4", "", false,
            "пустой кандидат не несёт выученного слова")
    ];

    // The edges: four candidates that check the word boundaries and the case.
    private static readonly PanelRow[] EdgePanel =
    [
        new("E1", "READY", true,
            "регистр не учитывается: верхний регистр удовлетворяет требование"),
        new("E2", "ready.", true,
            "знак препинания заканчивает слово, поэтому требование найдено"),
        new("E3", "readyState", false,
            "имя из кода: выученное слово стоит куском, целым словом не стоит"),
        new("E4", "unready", false,
            "противоположный смысл: выученное слово стоит куском, целым словом не стоит")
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

    // The settings of writing the readings file: with indentation, so that a human reads it
    // with the eyes without additional processing.
    private static readonly JsonSerializerOptions ReceiptJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Arm A: the outcomes mandatory both before the change and after it ────────────────
    //
    // The assigned doses of arm A: 1 real lesson of the product unit,
    // 16 direct checks (8 cold + 8 after the lesson).
    //
    // This arm does NOT assert the outcome of the main row of the factor: before the change it
    // answers "passed" about a wrong translation. It asserts exactly what
    // must hold in both states of the product.
    [Fact]
    public void BaselineArm_OutcomesThatMustHoldBeforeAndAfterFix()
    {
        // The journal of the arm's readings is filled on the way and written in finally.
        var meter = new ArmMeter("A", "база: исходы, обязательные в обоих состояниях продукта");

        try
        {
            // Preparation: creating the product unit of the quality verifier.
            var unit = meter.Measure("подготовка: продуктовая единица проверяющего", () => new QualityVerifierUnit());

            // The cold panel: nothing has been learned, so there are no requirements and all
            // eight candidates must pass without remarks. This is the isolation:
            // later refusals can come only from the learned state.
            var cold = meter.Measure("холодная панель (8 прямых проверок)", () => ReadAllRows(unit));
            meter.RecordPanel("холодная панель", cold);
            Assert.All(cold, answer => Assert.True(
                answer.Pass,
                $"строка {answer.RowId}: до обучения требований нет, но проверяющий дал отказ: {string.Join("; ", answer.Issues)}"));
            Assert.Equal(0, cold.Count(answer => answer.SignatureIssueRaised));

            // Real training: one call of the product training of the unit.
            var lesson = meter.Measure("обучение: один настоящий урок единицы", () => TrainLesson(unit));
            meter.RecordLesson("учебная строка приёмки", lesson);
            Assert.True(lesson.Stored, "урок не записал обязательное слово в состояние проверяющего");
            Assert.Equal(new[] { RequiredTerm }, lesson.StoredRequiredTerms);

            // The panel after the lesson: the actual outcomes are recorded whole.
            var after = meter.Measure("панель после урока (8 прямых проверок)", () => ReadAllRows(unit));
            meter.RecordPanel("панель после урока", after);

            // The positive control: the five rows whose outcome is the same with the old and the new
            // expression must hold here too.
            foreach (var rowId in new[] { "P1", "P3", "P4", "E1", "E2" })
            {
                var row = AllRows().Single(candidate => candidate.RowId == rowId);
                var answer = after.Single(candidate => candidate.RowId == rowId);
                Assert.Equal(row.ExpectedPass, answer.Pass);
            }

            // The isolation of the factor: both other branches of the verifier stay silent
            // in this panel, so each remark came from the signature branch.
            Assert.All(after, answer => Assert.All(
                answer.Issues,
                issue => Assert.Contains("for signature", issue, StringComparison.Ordinal)));

            // The actual doses of the arm are compared with those assigned by the plan.
            meter.AssertAssignedDoses(lessons: 1, directVerifyCalls: 16);
        }
        finally
        {
            // The readings are always written: both on a green run and on a red one.
            meter.Write();
        }
    }

    // ── Arm B: the candidate, the required result of the transfer ───────────────────────
    //
    // The assigned doses of arm B: 1 real lesson of the product unit,
    // 24 direct checks (8 cold + 8 after the lesson + 8 after the fresh load)
    // and SEPARATELY 12 sensitivity checks (3 copies over 4 main rows).
    //
    // On the old expression of searching for a piece of text this arm must fail on
    // the values of the rows "already", "readyState" and "unready".
    [Fact]
    public void CandidateArm_LearnedTermMustMatchWholeWords_AndSurvivesFreshLoad()
    {
        // The journal of the readings of arm B.
        var meter = new ArmMeter("B", "кандидат: выученное обязательное слово ищется целыми словами");

        try
        {
            // Preparation: creating the product unit of the quality verifier.
            var unit = meter.Measure("подготовка: продуктовая единица проверяющего", () => new QualityVerifierUnit());

            // The cold panel: without learned requirements there can be no refusals.
            var cold = meter.Measure("холодная панель (8 прямых проверок)", () => ReadAllRows(unit));
            meter.RecordPanel("холодная панель", cold);
            Assert.Equal(0, cold.Count(answer => answer.SignatureIssueRaised));

            // Real training: the same one lesson.
            var lesson = meter.Measure("обучение: один настоящий урок единицы", () => TrainLesson(unit));
            meter.RecordLesson("учебная строка приёмки", lesson);
            Assert.True(lesson.Stored, "урок не записал обязательное слово в состояние проверяющего");

            // The panel after the lesson: four of four are required on the main
            // panel and four of four on the edges.
            var after = meter.Measure("панель после урока (8 прямых проверок)", () => ReadAllRows(unit));
            meter.RecordPanel("панель после урока", after);
            AssertPanelMatchesOracle(after, MainPanel, "основная панель после урока");
            AssertPanelMatchesOracle(after, EdgePanel, "края после урока");

            // The loss of right outcomes must be zero: not one row
            // that was accepted correctly before the change has become wrong.
            Assert.Equal(0, after.Count(answer =>
                !answer.MatchesOracle && OldSubstringOutcomeMatchesOracle(answer.RowId)));

            // The actual accepted state is taken by the product exporter:
            // it is precisely its copies that are edited in the sensitivity probes.
            var accepted = ExportCheckpoint(unit);
            Assert.Single(accepted.RequiredTermsBySignature);
            Assert.Equal(AssignedSignature, accepted.RequiredTermsBySignature[0].Key);

            // One fresh load: a NEW verifier object receives only the
            // exported state and not a single lesson. This is not a separate
            // cold process of the operating system, and this is recorded honestly.
            var reloaded = meter.Measure(
                "свежая загрузка состояния новым объектом проверяющего",
                () =>
                {
                    var fresh = new QualityVerifierUnit();
                    ImportCheckpoint(fresh, accepted);
                    return fresh;
                });

            // The panel after the fresh load: the same outcomes without new training.
            var afterLoad = meter.Measure("панель после свежей загрузки (8 прямых проверок)", () => ReadAllRows(reloaded));
            meter.RecordPanel("панель после свежей загрузки", afterLoad);
            AssertPanelMatchesOracle(afterLoad, MainPanel, "основная панель после свежей загрузки");
            AssertPanelMatchesOracle(afterLoad, EdgePanel, "края после свежей загрузки");

            // The learned rule after the load must be the very same.
            var afterLoadState = ExportCheckpoint(reloaded);
            Assert.Equal(new[] { RequiredTerm }, afterLoadState.RequiredTermsBySignature[0].Values);

            // The assigned doses of the acceptance itself are compared before the sensitivity probes.
            meter.AssertAssignedDoses(lessons: 1, directVerifyCalls: 24);

            // ── Three diagnostic copies of the learned state ─────────────────
            //
            // The live accepted state is not corrupted: each probe imports a COPY
            // of the exported state into a separate new verifier object.
            // No training is called in the probes.

            // Copy 1: the dictionary of mandatory words by signature is deleted whole.
            // The refusals must disappear: otherwise they do not come from the learned
            // state, and this is a failure of the isolation.
            var withoutDictionary = accepted with { RequiredTermsBySignature = [] };
            var probeOne = meter.MeasureSensitivity(
                "проба 1: словарь обязательных слов по signature удалён",
                () => ReadMainRows(ImportCopy(withoutDictionary)));
            meter.RecordSensitivity("проба 1: удалённый словарь требований", probeOne);
            Assert.All(probeOne, answer => Assert.True(
                answer.Pass,
                $"строка {answer.RowId}: отказ сохранился при удалённом словаре требований — провал изоляции"));

            // Copy 2: the same requirement is replaced with a substitute word. The whole
            // main panel must go into a refusal: this proves that the
            // requirement is read from the learned state and not written into the code.
            var withSentinel = accepted with
            {
                RequiredTermsBySignature =
                [
                    new QualityVerifierStringListCheckpoint(AssignedSignature, [SentinelRequiredTerm])
                ]
            };
            var probeTwo = meter.MeasureSensitivity(
                "проба 2: обязательное слово заменено подменным значением",
                () => ReadMainRows(ImportCopy(withSentinel)));
            meter.RecordSensitivity("проба 2: подменённое обязательное слово", probeTwo);
            Assert.All(probeTwo, answer => Assert.False(
                answer.Pass,
                $"строка {answer.RowId}: кандидат прошёл подменное требование «{SentinelRequiredTerm}» — требование берётся не из состояния"));

            // Copy 3: the state is left as the original one. The main panel must
            // reproduce the same four of four.
            var probeThree = meter.MeasureSensitivity(
                "проба 3: состояние оставлено исходным",
                () => ReadMainRows(ImportCopy(accepted)));
            meter.RecordSensitivity("проба 3: исходное состояние", probeThree);
            AssertPanelMatchesOracle(probeThree, MainPanel, "основная панель на исходной копии");

            // The assigned doses of the sensitivity: zero lessons, 12 checks.
            meter.AssertSensitivityDoses(sensitivityVerifyCalls: 12);
        }
        finally
        {
            // The readings are always written: both on a green run and on a red one.
            meter.Write();
        }
    }

    // ── Arm C: the refutation, the old expression fails on this same panel ─────
    //
    // The assigned doses: zero lessons and zero product checks. Here
    // exactly one former product expression of checking the presence of a
    // requirement is executed, a case-insensitive search for a piece of text, and it is measured how many
    // rows of the panel it covers correctly.
    //
    // This is the proof of the sensitivity to a mutation: on the former expression the assertions of arm B
    // fail precisely on the named rows and do not pass.
    // The copy of the former expression does NOT replace the product code here and is not
    // a stub: it serves as the reference of the refutation.
    [Fact]
    public void OldSubstringLogic_FailsTheSameOracle_ProvingTheNewAssertionsAreMutationSensitive()
    {
        // The outcomes of the former expression are counted for each row separately.
        var records = new List<object>();
        var mainCorrect = 0;
        var edgeCorrect = 0;

        // The main panel: the former expression covers only three rows correctly.
        foreach (var row in MainPanel)
        {
            var oldPass = OldSubstringContains(row.CandidateText, RequiredTerm);
            if (oldPass == row.ExpectedPass) mainCorrect++;
            records.Add(DescribeOldOutcome("основная панель", row, oldPass));
        }

        // The edges: the former expression covers only two rows correctly.
        foreach (var row in EdgePanel)
        {
            var oldPass = OldSubstringContains(row.CandidateText, RequiredTerm);
            if (oldPass == row.ExpectedPass) edgeCorrect++;
            records.Add(DescribeOldOutcome("края", row, oldPass));
        }

        // The measured readings of the experiment: the main panel 3 of 4, the edges 2 of 4.
        Assert.Equal(3, mainCorrect);
        Assert.Equal(2, edgeCorrect);

        // The named rows must flip: it is precisely they that prove that
        // the assertions of arm B are sensitive to a return of the former expression.
        foreach (var rowId in new[] { "P2", "E3", "E4" })
        {
            var row = AllRows().Single(candidate => candidate.RowId == rowId);
            Assert.True(
                OldSubstringContains(row.CandidateText, RequiredTerm),
                $"строка {rowId}: прежнее выражение обязано было ошибочно принять «{row.CandidateText}»");
            Assert.False(
                row.ExpectedPass,
                $"строка {rowId}: ожидание панели обязано быть отказом");
        }

        // The readings of the refutation are written to a separate file.
        WriteReceipt("mutation-oracle-receipt.json", new
        {
            Назначение = FixId,
            Попытка = AttemptId,
            ЧтоЭтоЗаПроверка = "опровержение: прежнее продуктовое выражение поиска куска текста прогнано по той же панели",
            ВремяЗаписиUtc = DateTimeOffset.UtcNow,
            ВыученноеОбязательноеСлово = RequiredTerm,
            ПрежнееВыражение = "candidateText.Contains(required, StringComparison.OrdinalIgnoreCase)",
            НовоеВыражение = "требование совпадает как последовательность целых слов (буквы и цифры), регистр не учитывается",
            ЧестноеОграничение = new[]
            {
                "это копия прежнего выражения в проверках: продуктовый код она не заменяет и заглушкой не является",
                "сравнение идёт по тем же восьми строкам панели и тому же выученному слову",
                "ни одного урока и ни одной продуктовой проверки здесь не выполняется"
            },
            ФактическиеИсходы = new
            {
                ОсновнаяПанельВерно = mainCorrect,
                ОсновнаяПанельВсего = MainPanel.Length,
                КраяВерно = edgeCorrect,
                КраяВсего = EdgePanel.Length
            },
            Строки = records
        });
    }

    // ── Assertions about the sets of outcomes ───────────────────────────────────────────

    // All the rows of a set must match the expectation set in advance.
    private static void AssertPanelMatchesOracle(
        IReadOnlyList<VerifyAnswer> answers,
        PanelRow[] rows,
        string panelName)
    {
        // Each row is checked separately, so that the failure message
        // names the specific actual outcome and the verifier's remarks.
        foreach (var row in rows)
        {
            var answer = answers.Single(candidate => candidate.RowId == row.RowId);
            Assert.True(
                answer.Pass == row.ExpectedPass,
                $"{panelName}, строка {row.RowId} «{row.CandidateText}» ({row.Meaning}): ожидалось {(row.ExpectedPass ? "принято" : "отказ")}, получено {(answer.Pass ? "принято" : "отказ")}, замечания: {string.Join("; ", answer.Issues)}");
        }

        // The final score of the set is named explicitly.
        Assert.Equal(rows.Length, answers.Count(answer =>
            rows.Any(row => row.RowId == answer.RowId) && answer.MatchesOracle));
    }

    // The former expression run over one row: whether its outcome matched the
    // expectation of the panel. It is used to count the loss of right outcomes.
    private static bool OldSubstringOutcomeMatchesOracle(string rowId)
    {
        // The row is looked for in the combined panel by its number.
        var row = AllRows().Single(candidate => candidate.RowId == rowId);
        return OldSubstringContains(row.CandidateText, RequiredTerm) == row.ExpectedPass;
    }

    // A copy of the former product expression of checking the presence of a requirement.
    // It serves as the reference of the refutation and does not replace the product code.
    private static bool OldSubstringContains(string candidateText, string required)
        => candidateText.Contains(required, StringComparison.OrdinalIgnoreCase);

    // A human-readable description of one outcome of the former expression for the readings.
    private static object DescribeOldOutcome(string panel, PanelRow row, bool oldPass)
        => new
        {
            Панель = panel,
            Код = row.RowId,
            Кандидат = row.CandidateText,
            ОжидалсяИсход = row.ExpectedPass ? "принято" : "отказ",
            ИсходПрежнегоВыражения = oldPass ? "принято" : "отказ",
            ПрежнееВыражениеВерно = oldPass == row.ExpectedPass,
            Смысл = row.Meaning
        };

    // ── The training row and its record into the state ────────────────────────────────

    // One real lesson of the product unit of the quality verifier.
    private static LessonOutcome TrainLesson(QualityVerifierUnit unit)
    {
        // The right answer of the lesson is taken from the card of the experiment verbatim: a score of 0.42,
        // one remark, a refusal and a hint of a correction.
        var chosen = new VerifierOutput(
            Score: 0.42,
            Issues: [$"expected '{RequiredTerm}'"],
            Pass: false,
            CorrectionHint: RequiredTerm);

        // The rejected variant carries the defect itself: the candidate is accepted as a right one.
        var rejected = new VerifierOutput(
            Score: 0.95,
            Issues: [],
            Pass: true,
            CorrectionHint: null);

        // The row is assembled exactly in the form of a training record of the subject domain.
        var example = new TranslationLearningExample(
            ExampleId: "R56-L1",
            UnitId: TranslationUnitIds.QualityVerifier,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new VerifierInput(LessonSourceText, LessonCandidateText), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, UnitJson),
            RejectedType: "required_term_substring_accepted",
            SemanticSignature: AssignedSignature,
            SourceId: SourceId,
            HeldOut: false);

        // The product path of training the unit is called directly.
        unit.TrainOnExample(example);

        // The actual record into the state is read by the product exporter.
        var state = ExportCheckpoint(unit);
        var entry = state.RequiredTermsBySignature
            .FirstOrDefault(row => string.Equals(row.Key, AssignedSignature, StringComparison.Ordinal));
        return new LessonOutcome(
            Stored: entry is not null,
            StoredRequiredTerms: entry?.Values.ToArray() ?? []);
    }

    // ── Direct checks through the product method Verify ────────────────────────

    // The request of the panel: one and the same controlled set of tokens for all the rows.
    //
    // It is assembled so that both other branches of the verifier stay silent in it: the token
    // has the known concept LAUNCH_OP and the part of speech VERB, so the source marker
    // is empty and its branch is skipped whole.
    private static SemanticTokenSequence BuildControlledQuery()
        => new(
            Pattern: SentencePattern.IMPERATIVE_V,
            Tokens:
            [
                new SemanticToken(
                    Word: "запусти",
                    Lemma: "запустить",
                    Pos: TranslationPos.VERB,
                    Role: "IMPERATIVE",
                    Concept: SemanticConcept.LAUNCH_OP)
            ],
            PosBigrams: [],
            Signature: AssignedSignature,
            PrefixSignature: AssignedSignature,
            StructureSignature: "IMPERATIVE_V|VERB",
            RuleTags: []);

    // The combined panel: the main rows and the edges in one order.
    private static PanelRow[] AllRows() => [.. MainPanel, .. EdgePanel];

    // Reading all eight rows of the panel through the product method Verify.
    private static IReadOnlyList<VerifyAnswer> ReadAllRows(QualityVerifierUnit unit)
        => ReadRows(unit, AllRows());

    // Reading only the four main rows: this is how the sensitivity probes are counted.
    private static IReadOnlyList<VerifyAnswer> ReadMainRows(QualityVerifierUnit unit)
        => ReadRows(unit, MainPanel);

    // Reading a set of rows: one and the same request, different candidates.
    private static IReadOnlyList<VerifyAnswer> ReadRows(QualityVerifierUnit unit, PanelRow[] rows)
    {
        // The request is assembled once: the factor is isolated on the text of the candidate.
        var query = BuildControlledQuery();

        // The outcomes are collected in the order of the rows of the set.
        var answers = new List<VerifyAnswer>(rows.Length);
        foreach (var row in rows)
        {
            // The product check method is called directly, without copies of the unit.
            var result = unit.Verify(row.CandidateText, query);
            answers.Add(new VerifyAnswer(
                RowId: row.RowId,
                CandidateText: row.CandidateText,
                ExpectedPass: row.ExpectedPass,
                Pass: result.Pass,
                Score: result.Score,
                Issues: result.Issues,
                SignatureIssueRaised: result.Issues.Any(issue =>
                    issue.Contains("for signature", StringComparison.Ordinal)),
                MatchesOracle: result.Pass == row.ExpectedPass));
        }

        return answers;
    }

    // ── Narrow access to the existing internal state methods ──────────────
    //
    // The export and the import of the unit's state are declared internal for their area.
    // The plan permits a narrow access by exact names and forbids adding
    // a public mutable interface for the sake of the checks, so there are exactly two
    // calls by exact names here and nothing more.

    // The export of the actual state by the product method of the unit.
    private static QualityVerifierUnitCheckpoint ExportCheckpoint(QualityVerifierUnit unit)
    {
        // The method is looked for by its exact name in the unit itself.
        var method = typeof(QualityVerifierUnit).GetMethod(
            "ExportCheckpoint",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        // The result is cast to the public state record.
        var exported = method!.Invoke(unit, null);
        Assert.NotNull(exported);
        return (QualityVerifierUnitCheckpoint)exported!;
    }

    // The import of the state by the product method of the unit.
    private static void ImportCheckpoint(QualityVerifierUnit unit, QualityVerifierUnitCheckpoint checkpoint)
    {
        // The method is looked for by its exact name in the unit itself.
        var method = typeof(QualityVerifierUnit).GetMethod(
            "ImportCheckpoint",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);

        // The import is performed exactly by the product path of restoring the state.
        method!.Invoke(unit, [checkpoint]);
    }

    // The import of a copy of the state into a separate new object of the unit. Training is not
    // called, the live accepted state is not touched.
    private static QualityVerifierUnit ImportCopy(QualityVerifierUnitCheckpoint copy)
    {
        // The new object receives only the imported copy of the state.
        var unit = new QualityVerifierUnit();
        ImportCheckpoint(unit, copy);
        return unit;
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
        private readonly List<object> _lessons = [];
        private readonly List<object> _sensitivity = [];
        private readonly Process _process = Process.GetCurrentProcess();
        private int _lessonCount;
        private int _directVerifyCalls;
        private int _sensitivityVerifyCalls;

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
                ВыделеноПотокомБайт: GC.GetAllocatedBytesForCurrentThread() - allocatedStart));

            return value;
        }

        // MeasureSensitivity measures one sensitivity probe and counts
        // its checks separately, so as not to mix them with the budget of the acceptance itself.
        public IReadOnlyList<VerifyAnswer> MeasureSensitivity(
            string phaseName,
            Func<IReadOnlyList<VerifyAnswer>> action)
        {
            // The probe is measured by the same stage yardstick.
            var answers = Measure(phaseName, action);

            // The checks of the probe are counted in a separate counter.
            _sensitivityVerifyCalls += answers.Count;
            return answers;
        }

        // RecordPanel records the actual outcomes of one set.
        public void RecordPanel(string phaseName, IReadOnlyList<VerifyAnswer> answers)
        {
            // Each check is counted in the actual budget of checks.
            _directVerifyCalls += answers.Count;
            _panels.Add(new
            {
                Стадия = phaseName,
                СовпалоСОжиданием = answers.Count(answer => answer.MatchesOracle),
                ВсегоПроверок = answers.Count,
                Исходы = answers
            });
        }

        // RecordLesson records the actual outcome of one lesson.
        public void RecordLesson(string phaseName, LessonOutcome outcome)
        {
            // The actual doses are counted by the observed outcome and not by the plan.
            _lessonCount += 1;
            _lessons.Add(new
            {
                Стадия = phaseName,
                ТребованиеЗаписано = outcome.Stored,
                ЗаписанныеТребования = outcome.StoredRequiredTerms
            });
        }

        // RecordSensitivity records the actual outcome of one probe.
        public void RecordSensitivity(string phaseName, IReadOnlyList<VerifyAnswer> answers)
        {
            // The probe is described by the actual outcomes of the main panel.
            _sensitivity.Add(new
            {
                Стадия = phaseName,
                ПринятоСтрок = answers.Count(answer => answer.Pass),
                ВсегоПроверок = answers.Count,
                Исходы = answers
            });
        }

        // AssertAssignedDoses compares the actual doses of the acceptance with the assigned ones.
        public void AssertAssignedDoses(int lessons, int directVerifyCalls)
        {
            // A divergence of the dose is a violation of the budget and not a trifle of formatting.
            Assert.Equal(lessons, _lessonCount);
            Assert.Equal(directVerifyCalls, _directVerifyCalls);
        }

        // AssertSensitivityDoses compares the doses of the sensitivity probes separately.
        public void AssertSensitivityDoses(int sensitivityVerifyCalls)
        {
            // The probes do not add a single lesson, only the named checks.
            Assert.Equal(sensitivityVerifyCalls, _sensitivityVerifyCalls);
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
                НазначенныйSignatureУрока = AssignedSignature,
                ВыученноеОбязательноеСлово = RequiredTerm,
                ЧестноеОграничениеИзмерений = new[]
                {
                    "процессорное время относится ко всему процессу, не только к стадии",
                    "пик рабочего набора относится ко всему процессу и по стадиям не делится",
                    "свежая загрузка выполняется новым объектом проверяющего в том же процессе операционной системы",
                    "signature урока назначен вручную: достижимость этого адреса обычным потоком перевода здесь не доказана",
                    "одна короткая временная пара не разрешает вопрос о скорости: порядок, разогрев и шум не отделены",
                    "неизвестные значения записаны пустыми и не превращены в ноль"
                },
                ФактическиеДозы = new
                {
                    Уроков = _lessonCount,
                    ПрямыхПроверок = _directVerifyCalls,
                    ПроверокЧувствительности = _sensitivityVerifyCalls
                },
                ПикРабочегоНабораБайт = peakWorkingSet,
                СтадииИзмерения = _phases,
                Уроки = _lessons,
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

    // A panel row: the number, the text of the candidate, the expected outcome and a human
    // explanation of why this row stands in the panel.
    private sealed record PanelRow(
        string RowId,
        string CandidateText,
        bool ExpectedPass,
        string Meaning);

    // The actual outcome of one direct check.
    private sealed record VerifyAnswer(
        string RowId,
        string CandidateText,
        bool ExpectedPass,
        bool Pass,
        double Score,
        IReadOnlyList<string> Issues,
        bool SignatureIssueRaised,
        bool MatchesOracle);

    // The observed outcome of one lesson: whether a requirement was recorded and which one.
    private sealed record LessonOutcome(bool Stored, IReadOnlyList<string> StoredRequiredTerms);

    // The readings of one stage of the measurement.
    private sealed record PhaseMeasurement(
        string Стадия,
        double ВремяПоСтеннымЧасамМс,
        double? ПроцессорноеВремяПроцессаМс,
        long ВыделеноПотокомБайт);
}
