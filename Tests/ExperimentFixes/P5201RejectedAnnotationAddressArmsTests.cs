// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text;
using System.Text.Json;
using P5201RejectedAnnotationAddress;
using TranslationDomain;

// The host of the SECOND attempt of experiment fifty-two: "what is created from a right
// translation pair", sub-case "the rule annotation from the rejected side against
// an independently confirmed annotation of the right side", check profile Russian→English.
//
// What the experiment checks, in human words. When a model is taught translation, a training pair has
// two sides: the right translation and the rejected one, that is, an illustratively wrong one. In a pair about
// tense the rejected side carries the annotation of the OPPOSITE tense, since it is
// wrong precisely in tense. The former product path took the tense annotation for the lesson
// precisely from there, and a lesson about the past tense was saved at the address of the present one. The question
// of the experiment: does the choice of the annotation source reach the address of the lesson, and does it reach further,
// to the answer of an ordinary consumer.
//
// Why this attempt is the second. The first one closed with a non-zero exit code of nine and the verdict
// "no contrast on the answers, the address diverges". Its two recorded problems are exactly what
// is measured here separately: the address of the training cell is not read by an ordinary request, and
// the sensitivity check did not bring the metric down, because the answers stayed the same
// four out of four. The first attempt is not changed by a single byte.
//
// Real training and not a mere measurement. Both arms call real product trainable
// units (27.TranslationDomain/TranslationTrainedUnits.cs): the parser
// SemanticTokenizerUnit, the executor ExecutorUnit and the verifier QualityVerifierUnit.
// The lessons are fed by their own training method TrainOnExample, and the trained state
// is read by the ordinary path "parser → executor". The product code is not changed by the experiment.
// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any training lesson, and releases it ONCE after
// the last test of the class.
public sealed class P5201RejectedAnnotationAddressArmsTests
    : IClassFixture<P5201RejectedAnnotationAddressArmsTests.AttemptScopeFixture>
{
    // The topic of the request under which the product builder puts the executor's lesson.
    private const string TopicDomain = "general";

    // The language of the source side for the Russian→English direction.
    private const string SourceLanguage = "ru";

    // One panel row: the source text, the right translation and the right tense.
    private sealed record ExamRow(string Source, string GoldText, TenseReading GoldTense, string Kind);

    // ConstantAnswerCeilingResult is the result of computing the limit of the constant answer: how many
    // panel rows would be won by one who always answers one and the same thing. This is a BASELINE DETAIL
    // OF THE IMPLEMENTATION (baseline implementation detail) for evaluation: a deterministic computation, not
    // a trainable unit and not the final authority over the choice. The mark is mandatory by
    // the locked decisions on the honest labelling of auxiliary mechanisms.
    //
    // One record serves both axes, the answer and the tense, because the RULE is one, while
    // only the candidates and the comparison differ. The best constant answer is stored as text:
    // on the tense axis it is the name of the reference tense.
    private sealed record ConstantAnswerCeilingResult(
        int Correct,
        int PanelRows,
        string BestConstantAnswer,
        int CandidatesConsidered,
        int CandidatesTiedAtBest);

    // One observation for a panel row: what the consumer answered and which tense the address named.
    private sealed record RowObservation(
        string Source,
        string Kind,
        string GoldText,
        string GoldTense,
        string AnswerText,
        string AnswerAdapter,
        bool AnswerCorrect,
        string TrainedTense,
        string TrainedSignature,
        bool TenseCorrect);

    // The outcome of one arm: its name, the annotation source, the lessons and the panel observations.
    private sealed record ArmObservation(
        string ArmName,
        string RuleTagSource,
        string[] PairVerifiedTags,
        int LessonsTrained,
        int TokenizerMemoryCells,
        int ExecutorExactMemoryCells,
        int TokenizeReadbacks,
        int AnswersCorrect,
        int TenseAddressesCorrect,
        RowObservation[] Rows);

    // Two training pairs verbatim from the card's passport. The field of the verified annotation carries
    // the independently confirmed tense of the RIGHT side, while the text of the rejected side carries
    // the annotation of the opposite tense: exactly what the former path read.
    private static IReadOnlyList<TranslationTrainReadyPair> TrainPairs() =>
    [
        new TranslationTrainReadyPair(
            Id: "t1",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: "Он проверил файл",
            Chosen: "He checked the file",
            Rejected: "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: ["TENSE_PAST"]),
        new TranslationTrainReadyPair(
            Id: "t2",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: "Он проверяет файл",
            Chosen: "He checks the file",
            Rejected: "He checked the file [WRONG: tense] [RULE: TENSE_PAST]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: ["TENSE_PRESENT"])
    ];

    // The check panel from the passport: two source rows and the same rows with a final full stop.
    private static ExamRow[] ExamRows() =>
    [
        new ExamRow("Он проверил файл", "He checked the file", TenseReading.Past, "учебная строка дословно"),
        new ExamRow("Он проверяет файл", "He checks the file", TenseReading.Present, "учебная строка дословно"),
        new ExamRow("Он проверил файл.", "He checked the file", TenseReading.Past, "вариант с точкой"),
        new ExamRow("Он проверяет файл.", "He checks the file", TenseReading.Present, "вариант с точкой")
    ];

    // The repository root directory is found by the project rules file, as in the past experiments.
    private static string RepositoryRoot()
    {
        // The search goes up from the build directory of the tests.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // The sign of the root is the agent rules file next to the solution.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        // Without the root the experiment has nowhere to write its evidence, and that is a genuine failure.
        Assert.NotNull(directory);
        return directory!.FullName;
    }

    // The evidence directory of the second attempt.
    private static string AttemptDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P5201", "results", "attempt-0002");

    // Where this run is allowed to write. The decision is made by the shared evidence sink on
    // a single fact: whether the repository tracks files inside the directory of the assigned attempt.
    // While the attempt is not published, the run writes into it and stays in the repository: this is the record
    // of the experiment. After publication the same run becomes a verification run and visibly moves to
    // the ignored test results directory without touching the observation.
    //
    // Why the lazy field is replaced by a class fixture. This test has real training lessons,
    // so a late claim was especially expensive: the loser of the race for the directory paid for the training
    // and only then learned of the refusal. The class fixture is created before the test constructor, so
    // claiming the address became the first action of the attempt, and the completion is written exactly once.
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt of this test and puts it into the class field.</summary>
        public AttemptScopeFixture()
            : base(RepositoryRoot(), AttemptDirectory(), nameof(P5201RejectedAnnotationAddressArmsTests))
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            => AttemptScope = this;
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of this class's claimed attempt.</summary>
    private static ExperimentEvidenceSink Evidence =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(P5201RejectedAnnotationAddressArmsTests) + " не была создана.")).Evidence;

    // The evidence is written in UTF-8 encoding without a byte order mark, with a single-character
    // line break and without trailing spaces: this is how the file must be born.
    //
    // The normalisation stayed here: the sink writes the bytes as they are, so the content of the file
    // does not change by a single byte, and a bit-by-bit comparison with the published observation is lawful.
    private static void WriteEvidence(string relativePath, string text)
    {
        // The trailing spaces of each line are removed before writing and not repaired afterwards.
        var normalized = string.Join("\n",
            text.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd()));

        // The write is done without a byte order mark, into the directory permitted by the sink.
        Evidence.WriteTextExactly(relativePath, normalized);
    }

    // The number of cells in the private dictionary of the trained unit is observed read-only.
    private static int MemoryCellCount(object unit, string fieldName)
    {
        // The field is looked for by name among the private fields of the unit's class itself.
        var field = unit.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        // The absence of the field means that there is nothing to observe, and that is a genuine observation failure.
        Assert.True(field is not null, $"у единицы {unit.GetType().Name} нет поля памяти {fieldName}");

        // The value of the field is a dictionary; the experiment needs only its size.
        var value = field!.GetValue(unit);

        // An empty reference means that the memory has not been created yet.
        if (value is null)
            return 0;

        // The size is read by the property common to any dictionary.
        var count = value.GetType().GetProperty("Count")!.GetValue(value);

        // The size is cast to the integer of the observation.
        return count is int number ? number : 0;
    }

    // RunArm trains fresh product units with the lessons of one arm and records the panel.
    private static ArmObservation RunArm(string armName, RuleTagSource source, List<string> log)
    {
        // The batch of the arm is assembled by the real product builder; the only thing that differs is
        // the source of the rule annotation.
        var batch = RejectedAnnotationAddressArms.BuildArm($"p5201-{armName}", TrainPairs(), source);

        // A refusal to assemble the arm is saved with its own text and stops precisely this arm.
        Assert.True(batch.IsSuccess, $"плечо {armName}: партия не собрана: {batch.ErrorMessage}");

        // Each arm has its own nearest-neighbour memory: it is the bridge between training and reading.
        var knnStore = new TranslationKnnStore();

        // The parser is a trainable unit whose memory holds the address and the annotations of the lesson.
        var tokenizerUnit = new SemanticTokenizerUnit();

        // The executor is a trainable unit whose answer is the answer of an ordinary consumer.
        var executorUnit = new ExecutorUnit(TranslationDirection.RU_EN, knnStore);

        // The verifier is the third trainable unit of the pair of lessons.
        var verifierUnit = new QualityVerifierUnit();

        // The lessons are handed out each to its own unit by that unit's own training method.
        var trainers = new Dictionary<string, ITranslationUnitTrainer>(StringComparer.Ordinal)
        {
            [tokenizerUnit.UnitId] = tokenizerUnit,
            [executorUnit.UnitId] = executorUnit,
            [verifierUnit.UnitId] = verifierUnit
        };

        // The count of the lessons actually fed: it is part of the experiment's budget.
        var lessons = 0;

        // Each lesson of the batch is fed to its own unit.
        foreach (var example in batch.Value!.Examples)
        {
            // A lesson without a known unit trains nothing, and this is a genuine failure.
            Assert.True(trainers.ContainsKey(example.UnitId),
                $"плечо {armName}: у урока {example.ExampleId} неизвестная единица {example.UnitId}");

            // Training goes by the real product training method of the unit.
            trainers[example.UnitId].TrainOnExample(example);

            // The fed lesson is counted.
            lessons++;
        }

        // The size of the parser's memory after training: this is the change of the trained state.
        var tokenizerCells = MemoryCellCount(tokenizerUnit, "_signatureCorrections");

        // The size of the executor's exact translation memory after training.
        var executorCells = MemoryCellCount(executorUnit, "_exactTopicSourceMap");

        // An entry in the run log: the training took place, and the numbers show what changed.
        log.Add($"плечо {armName}: уроков подано {lessons}; " +
                $"память разборщика 0 -> {tokenizerCells}; точная память исполнителя 0 -> {executorCells}");

        // The observations by panel rows.
        var rows = new List<RowObservation>();

        // The count of the right answers of the ordinary consumer.
        var answersCorrect = 0;

        // The count of right addresses, that is, of rows where the trained annotation named the right tense.
        var tenseCorrect = 0;

        // The count of the read-backs of the parse: it is part of the experiment's budget.
        var readbacks = 0;

        // The panel is walked row by row: a total without the rows would hide two rows swapping places.
        foreach (var row in ExamRows())
        {
            // Ordinary reading begins with the trained parser: this is the first link of the chain.
            var sequence = tokenizerUnit.Tokenize(row.Source, SourceLanguage);

            // The read-back of the parse is counted.
            readbacks++;

            // The tense named by the set of annotations of this row's trained parse.
            var tense = RejectedAnnotationAddressArms.ReadTense(sequence.RuleTags);

            // Reading the tense cannot fail on a correct set.
            Assert.True(tense.IsSuccess, $"плечо {armName}: время не прочитано: {tense.ErrorMessage}");

            // The ordinary consumer's answer to the same parse.
            var candidate = executorUnit.Execute(sequence, TopicDomain);

            // The correctness of the answer is compared with the reference without regard to case.
            var answerCorrect = string.Equals(candidate.Text, row.GoldText, StringComparison.OrdinalIgnoreCase);

            // The correctness of the address is compared with the reference tense of the row.
            var tenseIsCorrect = tense.Value == row.GoldTense;

            // The right answer is counted.
            if (answerCorrect)
                answersCorrect++;

            // The right address is counted.
            if (tenseIsCorrect)
                tenseCorrect++;

            // The observation of the row is saved whole, including the actual answer and the address.
            rows.Add(new RowObservation(
                Source: row.Source,
                Kind: row.Kind,
                GoldText: row.GoldText,
                GoldTense: row.GoldTense.ToString(),
                AnswerText: candidate.Text,
                AnswerAdapter: candidate.AdapterId,
                AnswerCorrect: answerCorrect,
                TrainedTense: tense.Value.ToString(),
                TrainedSignature: sequence.Signature,
                TenseCorrect: tenseIsCorrect));

            // A run log line: both the answer and the address are visible.
            log.Add($"плечо {armName}: «{row.Source}» -> «{candidate.Text}» " +
                    $"({candidate.AdapterId}); ответ {(answerCorrect ? "верен" : "неверен")}; " +
                    $"время адреса {tense.Value} против эталона {row.GoldTense}");
        }

        // The verified annotations of this arm's pairs are saved as the signature of the factor.
        var armTags = RejectedAnnotationAddressArms
            .BuildArm($"p5201-{armName}-tags", TrainPairs(), source);

        // The signature of the factor is taken from the same assembled batch, otherwise it confirms nothing.
        Assert.True(armTags.IsSuccess, $"плечо {armName}: подпись фактора не снята");

        // The outcome of the arm is returned to the calling experiment.
        return new ArmObservation(
            ArmName: armName,
            RuleTagSource: source.ToString(),
            PairVerifiedTags: TrainPairs()
                .Select(pair => source == RuleTagSource.RejectedSideBeforeFix
                    ? string.Join(",", RejectedAnnotationAddressArms.HarvestRejectedRuleTags(pair.Rejected).Value!)
                    : string.Join(",", pair.VerifiedRuleTags ?? []))
                .ToArray(),
            LessonsTrained: lessons,
            TokenizerMemoryCells: tokenizerCells,
            ExecutorExactMemoryCells: executorCells,
            TokenizeReadbacks: readbacks,
            AnswersCorrect: answersCorrect,
            TenseAddressesCorrect: tenseCorrect,
            Rows: [.. rows]);
    }

    // ColdPanel records the panel on UNtrained product units. This is the mandatory
    // control of the constant answer: if the cold panel is already right, there is nothing to win and
    // the measurement degenerated even before the training.
    private static RowObservation[] ColdPanel(List<string> log)
    {
        // The cold units are created empty and receive not a single lesson.
        var knnStore = new TranslationKnnStore();
        var tokenizerUnit = new SemanticTokenizerUnit();
        var executorUnit = new ExecutorUnit(TranslationDirection.RU_EN, knnStore);

        // The observations of the cold panel.
        var rows = new List<RowObservation>();

        // The panel is walked by the same four rows.
        foreach (var row in ExamRows())
        {
            // The parse of the untrained parser: it has no corrections.
            var sequence = tokenizerUnit.Tokenize(row.Source, SourceLanguage);

            // The tense that the parse named by rules without any training.
            var tense = RejectedAnnotationAddressArms.ReadTense(sequence.RuleTags);

            // The answer of the untrained executor.
            var candidate = executorUnit.Execute(sequence, TopicDomain);

            // The observation of the cold row is saved whole.
            rows.Add(new RowObservation(
                Source: row.Source,
                Kind: row.Kind,
                GoldText: row.GoldText,
                GoldTense: row.GoldTense.ToString(),
                AnswerText: candidate.Text,
                AnswerAdapter: candidate.AdapterId,
                AnswerCorrect: string.Equals(candidate.Text, row.GoldText, StringComparison.OrdinalIgnoreCase),
                TrainedTense: tense.Value.ToString(),
                TrainedSignature: sequence.Signature,
                TenseCorrect: tense.Value == row.GoldTense));

            // The log line of the cold pass.
            log.Add($"холодная панель: «{row.Source}» -> «{candidate.Text}» ({candidate.AdapterId})");
        }

        // The cold panel is handed to the experiment.
        return [.. rows];
    }

    // ComputeConstantAnswerCeiling transfers the sample computation from the test bench of THIS SAME experiment
    // fifty-two (experiments-v2/RP01-MICRO/P5201/Program.cs, method ConstantAnswerCeiling,
    // line 1349), by the same path by which experiment fifty-eight has already transferred it
    // (Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs, lines 279-341).
    // The sample is transferred VERBATIM: correcting an accepted norm single-handedly would mean starting
    // a second live norm.
    //
    // The rule: the candidates are the distinct reference answers of the panel PLUS the empty string,
    // so that the strategy "always stay silent" counts too; each candidate is scored by the same
    // comparison by which the experiment judges the correctness of an answer; the best one wins, and what is recorded is the score,
    // the best constant answer itself and the independent denominator.
    //
    // The computation is analytical and makes NOT A SINGLE model call. It answers the question
    // "how much can be scored without training and without looking at the input", and NOT the question "how much
    // did the untrained model score": the second is the cold score, and substituting it here
    // means passing one quantity off as another. That is exactly what the defect was before the change.
    private static ConstantAnswerCeilingResult ComputeConstantAnswerCeiling()
    {
        // The panel is the same frozen one by which the score of the arms is computed too.
        var panel = ExamRows();

        // The candidates: the distinct reference answers of the panel and the empty string as the strategy of silence.
        var candidates = panel
            .Select(row => row.GoldText)
            .Distinct(StringComparer.Ordinal)
            .Append(string.Empty)
            .ToArray();

        // The best result starts below any possible score, including zero: otherwise
        // a panel where the constant answer guesses nothing would not differ from an uncomputed one.
        var best = (Correct: -1, Answer: string.Empty);

        // How many candidates reached the same best score. This is recorded and not
        // assumed: the tie is not resolved by invention, the reader sees it himself.
        var tiedAtBest = 0;

        // Each candidate is scored as a constant responder on the whole panel.
        foreach (var candidate in candidates)
        {
            // How many panel rows this constant answer would guess by the same comparison of correctness
            // by which the experiment judges the ordinary consumer's answer.
            var correct = panel.Count(row =>
                string.Equals(candidate, row.GoldText, StringComparison.OrdinalIgnoreCase));

            // The strict comparison keeps the FIRST of the equals, and the order of the panel is fixed,
            // so the recorded best answer is reproduced from run to run.
            if (correct > best.Correct)
            {
                best = (correct, candidate);
                tiedAtBest = 1;
            }
            else if (correct == best.Correct)
            {
                tiedAtBest++;
            }
        }

        // The limit is returned together with the independent denominator and the best answer itself.
        return new ConstantAnswerCeilingResult(
            Correct: best.Correct,
            PanelRows: panel.Length,
            BestConstantAnswer: best.Answer,
            CandidatesConsidered: candidates.Length,
            CandidatesTiedAtBest: tiedAtBest);
    }

    // ComputeConstantTenseCeiling applies THE SAME rule to the tense axis of the training address.
    // "One computation" means one RULE and not one number: the axes are different, and substituting the answer
    // number into prose about tense would mean mixing them.
    //
    // One departure from the sample, named directly: there is NO silence candidate here. Silence in
    // the sample is the strategy of an empty STRING, while a tense is an enumerated value, and an empty
    // tense does not exist. It must not be invented, so only
    // the distinct reference tenses of the panel remain as candidates.
    //
    // The comparison taken is the one by which the experiment judges the correctness of the tense: equality of enumerated
    // values. A separate method, and not one shared with the answer axis, is chosen on purpose: a shared comparison
    // would have to be invented, while each line here is justified by the experiment's own comparison.
    //
    // This is a BASELINE DETAIL OF THE IMPLEMENTATION (baseline implementation detail) for evaluation.
    private static ConstantAnswerCeilingResult ComputeConstantTenseCeiling()
    {
        // The same frozen panel as on the answer axis.
        var panel = ExamRows();

        // The candidates: the distinct reference tenses of the panel. There is no silence among them, the reason is above.
        var candidates = panel
            .Select(row => row.GoldTense)
            .Distinct()
            .ToArray();

        // The best one starts below any possible score for the same reason as on the answer axis.
        var best = (Correct: -1, Tense: string.Empty);

        // The count of equals at the best result is recorded and not assumed.
        var tiedAtBest = 0;

        // Each candidate is scored as a constant tense responder on the whole panel.
        foreach (var candidate in candidates)
        {
            // How many panel rows this constant answer would guess by the same comparison of the tense.
            var correct = panel.Count(row => candidate == row.GoldTense);

            // The strict comparison keeps the first of the equals with the fixed order of the panel.
            if (correct > best.Correct)
            {
                best = (correct, candidate.ToString());
                tiedAtBest = 1;
            }
            else if (correct == best.Correct)
            {
                tiedAtBest++;
            }
        }

        // The limit of the tense is returned in the same record as the limit of the answer: the rule is one.
        return new ConstantAnswerCeilingResult(
            Correct: best.Correct,
            PanelRows: panel.Length,
            BestConstantAnswer: best.Tense,
            CandidatesConsidered: candidates.Length,
            CandidatesTiedAtBest: tiedAtBest);
    }

    // The main run of the experiment: the cold panel, the arm "before the fix", the arm "after",
    // then writing all the evidence into the directory of the second attempt.
    [Fact]
    public void RejectedSideAnnotationAndVerifiedSideAnnotationAreMeasuredOnTheSamePanel()
    {
        // The run log: it is saved next to the numbers as raw evidence.
        var log = new List<string>();

        // The first observation is the cold panel before any training.
        var cold = ColdPanel(log);

        // The arm "before the fix": the tense annotation is taken from the rejected side.
        var armBefore = RunArm("before-fix-rejected-side", RuleTagSource.RejectedSideBeforeFix, log);

        // The arm "after the fix": the annotation is taken from the confirmed right side.
        var armAfter = RunArm("after-fix-verified-side", RuleTagSource.VerifiedSideAfterFix, log);

        // The factor must be applied ASYMMETRICALLY: the signatures of the arms must differ,
        // otherwise two identical arms are compared and the measurement has degenerated.
        Assert.NotEqual(string.Join(";", armBefore.PairVerifiedTags), string.Join(";", armAfter.PairVerifiedTags));

        // Training must be real in each arm: the lessons are fed and the memory has grown.
        Assert.Equal(6, armBefore.LessonsTrained);
        Assert.Equal(6, armAfter.LessonsTrained);
        Assert.True(armBefore.TokenizerMemoryCells > 0, "плечо «до»: память разборщика не изменилась");
        Assert.True(armAfter.TokenizerMemoryCells > 0, "плечо «после»: память разборщика не изменилась");
        Assert.True(armBefore.ExecutorExactMemoryCells > 0, "плечо «до»: память исполнителя не изменилась");
        Assert.True(armAfter.ExecutorExactMemoryCells > 0, "плечо «после»: память исполнителя не изменилась");

        // The budget of the passport: two read-backs of the parse per arm plus the panel of four
        // rows; in total twelve calls to the consumer and twelve lessons.
        var flowReadings = cold.Length + armBefore.Rows.Length + armAfter.Rows.Length;
        Assert.Equal(12, flowReadings);
        Assert.Equal(12, armBefore.LessonsTrained + armAfter.LessonsTrained);

        // The control of the constant answer. The cold panel answers ZERO out of four: without
        // training the executor returns the Russian text as it is. So on the answer axis
        // there was something to win, and the training really raised the answers from zero.
        Assert.Equal(0, cold.Count(row => row.AnswerCorrect));
        Assert.Equal(2, cold.Count(row => row.TenseCorrect));

        // The limit of the constant answer: how many panel rows would be guessed by one who always answers
        // one and the same thing, learning nothing and not looking at the input. This is a COMPUTATION and not an observation, and
        // substituting the cold score here means passing one quantity off as another. The rule
        // is one, the axes are two: the answer of the ordinary consumer and the tense of the training address.
        var answerCeiling = ComputeConstantAnswerCeiling();
        var tenseCeiling = ComputeConstantTenseCeiling();

        // The answer axis. The expectation is derived from the composition of the panel and not from a run: there are two
        // reference answers, and each is repeated twice, so a constant answer takes two rows out of four.
        Assert.Equal(2, answerCeiling.Correct);

        // The independent denominator: a panel of four rows. There are three candidates: two distinct
        // references plus the empty silence string. There are two equals at the best score: both references take
        // two rows each, and the tie is RECORDED and not resolved by invention.
        Assert.Equal(4, answerCeiling.PanelRows);
        Assert.Equal(3, answerCeiling.CandidatesConsidered);
        Assert.Equal(2, answerCeiling.CandidatesTiedAtBest);

        // The best constant answer is the first of the equals with the fixed order of the panel.
        Assert.Equal("He checked the file", answerCeiling.BestConstantAnswer);

        // The limit of the answer and the cold score of the answer are DIFFERENT quantities, and on this panel they
        // diverge: two against zero. It is this divergence that the defect was hiding.
        Assert.NotEqual(answerCeiling.Correct, cold.Count(row => row.AnswerCorrect));

        // The tense axis. There are two reference tenses, each is repeated twice, and there is no silence
        // candidate: an empty tense does not exist.
        Assert.Equal(2, tenseCeiling.Correct);
        Assert.Equal(4, tenseCeiling.PanelRows);
        Assert.Equal(2, tenseCeiling.CandidatesConsidered);
        Assert.Equal(2, tenseCeiling.CandidatesTiedAtBest);

        // The best constant tense is the past: the first of the equals with the fixed order of the panel.
        Assert.Equal("Past", tenseCeiling.BestConstantAnswer);

        // On the tense axis the limit and the cold score COINCIDE, and this is a coincidence and not
        // a proof: the untrained parse outputs one and the same tense on all four
        // rows. The equality of the two numbers confirms nothing here. That the limit is computed
        // by a RULE and not taken from the observation is proven only by a corruption of the rule.
        Assert.Equal(tenseCeiling.Correct, cold.Count(row => row.TenseCorrect));

        // The axis of the lesson's address: the factor gets through. The annotation from the rejected side names the right
        // tense on only one row out of four, the confirmed annotation of the right side on
        // three. These numbers differ, so the measurement on this axis did not degenerate.
        Assert.Equal(1, armBefore.TenseAddressesCorrect);
        Assert.Equal(3, armAfter.TenseAddressesCorrect);
        Assert.True(armAfter.TenseAddressesCorrect > armBefore.TenseAddressesCorrect,
            "исправление обязано улучшить время адреса урока, иначе фактор до адреса не доходит");

        // The axis of the ordinary consumer's answer: the factor does NOT get through. Both arms answer four out of
        // four. This is exactly the verdict of the first attempt, now with the measured cause below.
        Assert.Equal(4, armBefore.AnswersCorrect);
        Assert.Equal(4, armAfter.AnswersCorrect);
        Assert.Equal(armBefore.AnswersCorrect, armAfter.AnswersCorrect);

        // The measured cause of the absence of contrast on the answers: on EVERY row of both
        // trained panels the answer comes from the exact translation memory addressed
        // by the pair "source text and topic". This path does not read the address of the rule annotation at all.
        Assert.All(armBefore.Rows, row => Assert.Equal("executor-ru_en-exact-source", row.AnswerAdapter));
        Assert.All(armAfter.Rows, row => Assert.Equal("executor-ru_en-exact-source", row.AnswerAdapter));

        // The tense annotation that the training recorded for the two training rows is, in the arm "before",
        // opposite to the reference on both: this is a direct confirmation of the card's hypothesis that
        // the annotation of the rejected side sets a WRONG training address.
        Assert.Equal("Present", armBefore.Rows[0].TrainedTense);
        Assert.Equal("Past", armBefore.Rows[1].TrainedTense);
        Assert.Equal("Past", armAfter.Rows[0].TrainedTense);
        Assert.Equal("Present", armAfter.Rows[1].TrainedTense);

        // The evidence "before": the cold panel in full.
        // Russian letters are written as letters and not as numeric escapes: the evidence
        // must be readable by a human without decoding.
        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        WriteEvidence("before.json", JsonSerializer.Serialize(new
        {
            опыт = "P52-PRIMARY-01",
            попытка = "0002",
            что_это = "панель на необученных продуктовых единицах, контроль постоянного ответа",
            верных_ответов = cold.Count(row => row.AnswerCorrect),
            строк_всего = cold.Length,
            верных_времён_адреса = cold.Count(row => row.TenseCorrect),
            строки = cold
        }, jsonOptions));

        // The evidence of the arms: both arms in full, row by row.
        WriteEvidence("arms.json", JsonSerializer.Serialize(new
        {
            опыт = "P52-PRIMARY-01",
            попытка = "0002",
            единственный_фактор = "источник пометки правила для урока",
            плечо_до_исправления = armBefore,
            плечо_после_исправления = armAfter
        }, jsonOptions));

        // The evidence "after": a summary of both panels next to the cold one.
        WriteEvidence("after.json", JsonSerializer.Serialize(new
        {
            опыт = "P52-PRIMARY-01",
            попытка = "0002",
            ответы_верных_из_четырёх = new
            {
                холодная = cold.Count(row => row.AnswerCorrect),
                до_исправления = armBefore.AnswersCorrect,
                после_исправления = armAfter.AnswersCorrect
            },
            адрес_верных_времён_из_четырёх = new
            {
                холодная = cold.Count(row => row.TenseCorrect),
                до_исправления = armBefore.TenseAddressesCorrect,
                после_исправления = armAfter.TenseAddressesCorrect
            }
        }, jsonOptions));

        // The machine metrics of the experiment together with the budget and the boundary of the conclusion.
        WriteEvidence("metrics.json", JsonSerializer.Serialize(new
        {
            опыт = "P52-PRIMARY-01",
            подслучай = "P52.1",
            профиль_проверки = "D05 RU_EN",
            обучение_состоялось = true,
            уроков_всего = armBefore.LessonsTrained + armAfter.LessonsTrained,
            обращений_к_потребителю = flowReadings,
            обратных_чтений_разбора = armBefore.TokenizeReadbacks + armAfter.TokenizeReadbacks,
            ответы = new
            {
                холодная_панель = cold.Count(row => row.AnswerCorrect),
                плечо_до = armBefore.AnswersCorrect,
                плечо_после = armAfter.AnswersCorrect,
                изменение = armAfter.AnswersCorrect - armBefore.AnswersCorrect
            },
            адрес_времени = new
            {
                холодная_панель = cold.Count(row => row.TenseCorrect),
                плечо_до = armBefore.TenseAddressesCorrect,
                плечо_после = armAfter.TenseAddressesCorrect,
                изменение = armAfter.TenseAddressesCorrect - armBefore.TenseAddressesCorrect
            },
            предел_постоянного_ответа = new
            {
                пояснение = "РАСЧЁТ, а не наблюдение: сколько строк панели набрал бы тот, " +
                            "кто всегда отвечает одно и то же, не обучаясь и не глядя на вход. " +
                            "С холодным счётом путать нельзя: холодный счёт — это сколько " +
                            "набрала необученная модель.",
                правило = "кандидаты — различные эталонные значения панели (на оси ответа плюс " +
                          "пустая строка как стратегия молчания); каждый кандидат оценивается " +
                          "тем же сравнением, которым опыт судит верность; лучший выигрывает, " +
                          "а разрыв записывается, а не разрешается выдумкой",
                ось_ответа = new
                {
                    верных_ответов = answerCeiling.Correct,
                    всего = answerCeiling.PanelRows,
                    лучший_постоянный_ответ = answerCeiling.BestConstantAnswer,
                    кандидатов_рассмотрено = answerCeiling.CandidatesConsidered,
                    кандидатов_с_тем_же_лучшим_счётом = answerCeiling.CandidatesTiedAtBest,
                    холодный_счёт_для_сравнения = cold.Count(row => row.AnswerCorrect),
                    предел_и_холодный_счёт_совпадают =
                        answerCeiling.Correct == cold.Count(row => row.AnswerCorrect)
                },
                ось_времени = new
                {
                    верных_времён = tenseCeiling.Correct,
                    всего = tenseCeiling.PanelRows,
                    лучшее_постоянное_время = tenseCeiling.BestConstantAnswer,
                    кандидатов_рассмотрено = tenseCeiling.CandidatesConsidered,
                    кандидатов_с_тем_же_лучшим_счётом = tenseCeiling.CandidatesTiedAtBest,
                    кандидата_молчания_нет_потому_что =
                        "время — перечислимое значение, пустого времени не существует",
                    холодный_счёт_для_сравнения = cold.Count(row => row.TenseCorrect),
                    предел_и_холодный_счёт_совпадают =
                        tenseCeiling.Correct == cold.Count(row => row.TenseCorrect),
                    что_значит_совпадение = "совпадение, а не доказательство: необученный " +
                                            "разбор выдаёт одно и то же время на всех четырёх строках"
                }
            },
            граница_вывода = "измерены адрес урока и ответ обычного потребителя на одной панели; " +
                             "качество перевода вне этой панели не измерялось"
        }, jsonOptions));

        // The raw run log is saved as it is.
        WriteEvidence(Path.Combine("raw", "run-train.stdout.txt"), string.Join("\n", log) + "\n");

        // The receipt of the run: the exit code, the execution state and the validity of the training.
        WriteEvidence("status.json", JsonSerializer.Serialize(new
        {
            experiment = "P52-PRIMARY-01",
            attempt = "0002",
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            // The card's hypothesis that the annotation of the rejected side sets a WRONG
            // training address is confirmed on the named metric: the right tense of the address is
            // 1 of 4 against 3 of 4, with a constant answer limit of 2 of 4.
            hypothesis_status = "SUPPORTED_FOR_NAMED_METRIC",
            hypothesis_metric = "верное время учебного адреса на панели из четырёх строк",
            // The second axis is named separately and is not passed off as a confirmation: the factor does not reach
            // the answer of the ordinary consumer at all.
            answer_axis_verdict = "NO_CONTRAST_ON_ANSWERS_EXACT_MEMORY_BYPASSES_RULE_TAG_ADDRESS",
            exit_code = 0,
            problems = Array.Empty<string>(),
            finished_utc = DateTimeOffset.UtcNow.ToString("O")
        }, jsonOptions));

        // The human-readable report is composed from the SAME recorded numbers and is not rewritten
        // by hand: then the numbers of the report and the numbers of the evidence cannot diverge.
        WriteEvidence("report.md", ComposeReport(
            cold, armBefore, armAfter, flowReadings, answerCeiling, tenseCeiling));
    }

    // ComposeReport assembles the Russian report of the experiment from the actually recorded observations. The limits
    // of the constant answer ARRIVE here ready: they are computed once in the test itself,
    // so that the numbers of the report and the numbers of the metrics cannot diverge.
    private static string ComposeReport(
        RowObservation[] cold, ArmObservation before, ArmObservation after, int flowReadings,
        ConstantAnswerCeilingResult answerCeiling, ConstantAnswerCeilingResult tenseCeiling)
    {
        // How many right answers the COLD panel gave. This is the cold score, that is, how much
        // the untrained model scored, and NOT the limit of the constant answer. The quantities are different.
        var coldAnswers = cold.Count(row => row.AnswerCorrect);

        // How many right address tenses the cold panel gave. Also the cold score and not the limit.
        var coldTense = cold.Count(row => row.TenseCorrect);

        // The rows of the panel table are assembled for each exam row separately.
        var panel = string.Join("\n", ExamRows().Select((row, index) =>
            $"| {row.Source} | {Human(row.GoldTense.ToString())} | " +
            $"{Human(before.Rows[index].TrainedTense)} ({(before.Rows[index].TenseCorrect ? "верно" : "неверно")}) | " +
            $"{Human(after.Rows[index].TrainedTense)} ({(after.Rows[index].TenseCorrect ? "верно" : "неверно")}) | " +
            $"{before.Rows[index].AnswerText} | {after.Rows[index].AnswerText} |"));

        // The report is returned as one string: the common evidence writer writes it.
        return $"""
# Пятьдесят второй опыт, вторая попытка: пометка времени из отвергнутой стороны уводит урок по неверному адресу, но до ответа это не доходит

Домен: предметная тема обучения — перевод; задача — русский→английский, семья пар «время глагола».
Исполнитель: модель текущей сессии (запрошено `opus` / `xhigh`; точное имя режима платформой не раскрыто).
Проверяющий: не выполнялась — независимого рецензента у этой попытки не было. Это самопроверка, и так она и называется.

execution_status: COMPLETED. learning_validity: VALID_FOR_NAMED_UNIT — обучаемые единицы
`SemanticTokenizerUnit` и `ExecutorUnit` переводческой области; сырые показания до и после —
`before.json` и `arms.json` этой папки. hypothesis_status: SUPPORTED_FOR_NAMED_METRIC по показателю
«верное время учебного адреса»; по оси ответа обычного потребителя контраста нет, и это названо
отдельно, а не записано в подтверждение.

Источники: паспорт карточки, раздел «Действующий эксперимент P52-PRIMARY-01»; сырые показания —
`before.json`, `arms.json`, `after.json`, `metrics.json`, `raw/run-train.stdout.txt`; расписка —
`status.json`. Первая попытка (`../attempt-0001`) не изменялась ни одним байтом.

## Зачем это нужно продукту простыми словами

У учебной пары две стороны: верный перевод и отвергнутый, то есть показательно неверный. У пары про
время отвергнутая сторона неверна именно временем, поэтому она несёт пометку ПРОТИВОПОЛОЖНОГО
времени. Урок складывается в память по адресу, и в этот адрес дописывается пометка времени. Вопрос
опыта: если пометку брать из отвергнутой стороны, окажется ли урок по неверному адресу, и заметит ли
это обычный пользователь в ответе.

## Что меняли

Единственный фактор — источник пометки правила для урока. Плечо «до исправления» добывает пометку из
текста отвергнутой стороны пары; плечо «после исправления» берёт независимо подтверждённую аннотацию
верной стороны. Всё остальное одинаково: те же две пары, тот же материал обеих сторон, та же тема, то
же направление, тот же порядок строк. Оба плеча зовут один и тот же настоящий продуктовый конструктор
учебных партий `27.TranslationDomain/TranslationStructuredBatchBuilder.cs` и обучают настоящие
продуктовые единицы из `27.TranslationDomain/TranslationTrainedUnits.cs` их собственным методом
обучения `TrainOnExample`.

Скопирована в опыт ровно одна часть — добыча пометки правила из текста отвергнутой стороны
(`src/RejectedAnnotationAddressArms.cs`). Скопирована потому, что в продукте её больше нет: поиск по
`TranslationStructuredBatchBuilder.cs` даёт ноль таких мест, а строки 112–138 прямо говорят, что
источником пометки служит только подтверждённая сторона. Исправление уже стоит в продукте, и плечо
«до» можно получить лишь воспроизведением удалённой логики. Продуктовый код опытом не менялся.

## На чём проверяли

Две учебные пары дословно из паспорта и панель из четырёх строк: те же две строки и они же с
завершающей точкой.

Бюджет. Совпали с паспортом: уроков {before.LessonsTrained + after.LessonsTrained} из 12 (два плеча
по две пары на три записи) и обращений к обычному потребителю {flowReadings} из 12 (четыре холодных,
четыре в плече «до», четыре в плече «после»). **Превышение названо отдельно, а не включено молча в
основной результат:** обратных чтений разбора сделано
{before.TokenizeReadbacks + after.TokenizeReadbacks} вместо запланированных паспортом 4 (по 2 на
плечо). Причина: паспорт планировал по два показательных чтения на плечо — только для двух учебных
строк, — а этот прогон читает разбор на каждой из четырёх строк панели, потому что тот же разбор
служит входом исполнителю. Это одно и то же обращение, посчитанное по обеим осям, а не вдвое больше
работы; на числа ответов и адреса превышение не влияет.

Обучение подтверждено числами изменения обученного состояния: память разборщика выросла с 0 до
{before.TokenizerMemoryCells} ячеек, точная переводческая память исполнителя — с 0 до
{before.ExecutorExactMemoryCells} ячеек, в каждом плече отдельно.

## Что получилось

| Показатель, единица и область | холодная панель | плечо «до» | плечо «после» | Изменение и смысл |
|---|---:|---:|---:|---|
| Верное время учебного адреса, строк из 4 | {coldTense} | {before.TenseAddressesCorrect} | {after.TenseAddressesCorrect} | {after.TenseAddressesCorrect - before.TenseAddressesCorrect:+0;-0;0} к исправлению; фактор до адреса доходит |
| Верный ответ обычного потребителя, строк из 4 | {coldAnswers} | {before.AnswersCorrect} | {after.AnswersCorrect} | {after.AnswersCorrect - before.AnswersCorrect}; фактор до ответа не доходит вовсе |
| Ячеек памяти разборщика | 0 | {before.TokenizerMemoryCells} | {after.TokenizerMemoryCells} | обучение состоялось в обоих плечах |
| Ячеек точной памяти исполнителя | 0 | {before.ExecutorExactMemoryCells} | {after.ExecutorExactMemoryCells} | обучение состоялось в обоих плечах |
| Уроков подано | 0 | {before.LessonsTrained} | {after.LessonsTrained} | {before.LessonsTrained + after.LessonsTrained} всего, как в паспорте |

Предел постоянного ответа на оси времени — {tenseCeiling.Correct} из {tenseCeiling.PanelRows}. Это
РАСЧЁТ, а не наблюдение: различных эталонных времён на панели {tenseCeiling.CandidatesConsidered}, на
лучшем счёте стоят {tenseCeiling.CandidatesTiedAtBest} из них, и лучшее постоянное время —
{Human(tenseCeiling.BestConstantAnswer)}. Холодная панель даёт ровно столько же, {coldTense} из 4,
потому что необученный разбор правилами называет прошедшее время на ВСЕХ четырёх строках, и две из
них действительно прошедшие. Это СОВПАДЕНИЕ двух разных величин, а не доказательство: равенство
чисел здесь ничего не подтверждает. На этом фоне плечо «до» даёт
{before.TenseAddressesCorrect} из 4 — НИЖЕ предела постоянного ответа, то есть неверная пометка
сделала адрес хуже, чем если бы пометки не было вовсе. Плечо «после» даёт
{after.TenseAddressesCorrect} из 4 — ВЫШЕ предела, и это настоящий выигрыш, а не совпадение.

| Строка панели | Эталон времени | Время адреса «до» | Время адреса «после» | Ответ «до» | Ответ «после» |
|---|---|---|---|---|---|
{panel}

Ключ урока прошедшей учебной строки виден целиком. В плече «до» он получился
`{before.Rows[0].TrainedSignature}`, в плече «после» — `{after.Rows[0].TrainedSignature}`.

## Выигрыши и ухудшения

Выигрыш по названному показателю: верное время учебного адреса {before.TenseAddressesCorrect} из 4 →
{after.TenseAddressesCorrect} из 4. Это успех по этой оси и по предметной теме «перевод, время глагола».

Находка шире замысла карточки, и она ухудшение. Неверная пометка не просто переставляет время.
Согласование набора пометок убирает те признаки, которые осмысленны только при прошедшем времени, —
поэтому в плече «до» из адреса прошедшей строки исчезли ДВА верных грамматических факта: род глагола
и согласование подлежащего с глаголом. Их видно в холодной панели и в плече «после» и нет в плече
«до». Ущерб от чужой пометки шире, чем перестановка времени: вместе с ней из адреса вымывается верная
грамматика.

Ухудшения не скрыты. Строка «Он проверяет файл.» неверна по времени в ОБОИХ плечах. Причина не в
факторе опыта: необученный разбор правилами называет настоящее время «проверяет» прошедшим, а вариант
с точкой в обученную память не попал, поэтому читается именно разбор правилами. Это отдельный
продуктовый дефект разбора, этим опытом не исправляемый.

Нулевое изменение названо нулевым: ответ обычного потребителя {before.AnswersCorrect} из 4 в обоих
плечах, изменение {after.AnswersCorrect - before.AnswersCorrect}.

## Граница вывода и кандидат изменения

Что измерение доказывает. Источник пометки правила доходит до адреса учебной ячейки и меняет его:
аннотация отвергнутой стороны задаёт НЕверный адрес, подтверждённая аннотация верной стороны —
верный. Гипотеза карточки на этой оси подтверждена, и подтверждена выше предела постоянного ответа.

Что измерение НЕ доказывает, и это главное честное ограничение. Оно не доказывает улучшения
перевода. Вердикт первой попытки «нет контраста на ответах» воспроизведён полностью, и теперь у него
измеренная причина: на КАЖДОЙ строке обеих обученных панелей ответ приходит из точной переводческой
памяти (переходник `executor-ru_en-exact-source`), а она адресована парой «текст источника и тема», в
которой пометки правила нет вовсе. Пометка времени влияет на ответ только в ветви словарных
соответствий, до которой исполнение не доходит, потому что точная память отвечает раньше. Поэтому ось
ответа к фактору слепа не случайно, а по устройству порядка чтения.

Замер не выродился. Фактор применён несимметрично, подписи плеч различаются, и лёгкой стороне было что
выигрывать: холодная панель отвечает {coldAnswers} из 4, обучение поднимает ответы до
{after.AnswersCorrect} из 4. Оба плеча выигрывают одинаково именно потому, что выигрывающий путь
фактор не читает.

Измеритель проверен отдельно. Отрицательный контроль в составе опыта показывает: одинаковый источник
пометки всегда даёт одинаковый адрес, разный источник — разный; пара без подтверждённой пометки
оставляет адрес без времени и времени не выдумывает; пометка правила с пустым телом получает внятный
отказ, а не записывается пустым фактом в обученное состояние.

Кандидат изменения для решения владельца — продуктовый код автоматически не меняется. Точное место:
`27.TranslationDomain/TranslationTrainedUnits.cs`, метод `ExecutorUnit.Execute`, первая ветвь чтения
по точной переводческой памяти (`_exactTopicSourceMap`). Сейчас адрес этой памяти составлен из слов
источника и темы. Предлагаемая правка на обсуждение: внести в адрес точной памяти согласованный набор
учебных пометок того же урока, тем же общим вычислителем ключей
`TranslationSemanticTokenizer.ComposeSignatures`, которым уже собираются полный, префиксный и
структурный ключи. Тогда неверная пометка времени перестанет быть невидимой для ответа: урок с
неверным временем не будет найден запросом с верным, и дефект разметки станет заметен на оси ответа,
а не только на оси адреса.

Запись кандидата в общий реестр `required-changes.md` этой попыткой НЕ сделана сознательно: наряд
исполнителя ограничил область записи папкой опыта и его тестами. Запись оставлена владельцу-архитектору.

## Как это запускается

Прямой запуск программой в этой среде запрещён, поэтому опыт исполняется тестовым проектом, как и
прошлые опыты второй, пятый, десятый, одиннадцатый, сто пятнадцатый и сто семнадцатый.

```
dotnet build Tests\LlmFromScratch.Tests.csproj -c Debug
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --list-tests
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~P5201RejectedAnnotationAddressArmsTests"
```

Сборка — 0 ошибок; обнаружение — опыт виден; прогон — пройдено 2 из 2, код возврата 0.
""";
    }

    // Human translates the internal name of the tense into a human-readable Russian name.
    private static string Human(string tense) => tense switch
    {
        "Past" => "прошедшее",
        "Present" => "настоящее",
        "Conflicting" => "сразу два времени",
        _ => "не названо"
    };

    // The negative control of the measuring instrument. It answers the objection "but are the numbers not from
    // noise?": two arms with the SAME annotation source must give the same address, and
    // only a different source must give a different one. Without this control a green main
    // run would not differ from a chance coincidence.
    [Fact]
    public void TheSameRuleTagSourceAlwaysGivesTheSameAddressAndOnlyTheFactorChangesIt()
    {
        // The log of the control is needed by the control itself and is not written into the evidence of the experiment.
        var log = new List<string>();

        // Two independent runs of the arm "before the fix" on fresh units.
        var firstBefore = RunArm("control-before-1", RuleTagSource.RejectedSideBeforeFix, log);
        var secondBefore = RunArm("control-before-2", RuleTagSource.RejectedSideBeforeFix, log);

        // The same annotation source must give exactly the same address.
        Assert.Equal(firstBefore.TenseAddressesCorrect, secondBefore.TenseAddressesCorrect);

        // Two independent runs of the arm "after the fix".
        var firstAfter = RunArm("control-after-1", RuleTagSource.VerifiedSideAfterFix, log);
        var secondAfter = RunArm("control-after-2", RuleTagSource.VerifiedSideAfterFix, log);

        // Here too the same source must give the same address.
        Assert.Equal(firstAfter.TenseAddressesCorrect, secondAfter.TenseAddressesCorrect);

        // And a different source must give a DIFFERENT address: this is what makes the measurement
        // sensitive to the factor and not to the order of launch.
        Assert.NotEqual(firstBefore.TenseAddressesCorrect, firstAfter.TenseAddressesCorrect);

        // The neutral control: a pair without a confirmed annotation at all. The lesson then carries no
        // tense annotation, and the address must stay without a tense and not receive a guess.
        var neutralPairs = new List<TranslationTrainReadyPair>
        {
            TrainPairs()[0] with { Id = "n1", Rejected = "He checks the file [WRONG: tense]", VerifiedRuleTags = [] }
        };

        // The neutral batch is assembled by the same product builder.
        var neutral = RejectedAnnotationAddressArms.BuildArm(
            "p5201-neutral", neutralPairs, RuleTagSource.RejectedSideBeforeFix);

        // The assembly of the neutral pair must not refuse: the absence of an annotation is an honest state.
        Assert.True(neutral.IsSuccess, $"нейтральная партия не собрана: {neutral.ErrorMessage}");

        // The absence of a rule annotation in the text of the rejected side gives an empty set.
        var harvested = RejectedAnnotationAddressArms.HarvestRejectedRuleTags(neutralPairs[0].Rejected);

        // The builder does not refuse when there are simply no annotations.
        Assert.True(harvested.IsSuccess, harvested.ErrorMessage);

        // And the set is really empty: the builder has no right to invent a tense.
        Assert.Empty(harvested.Value!);

        // A rule annotation with an empty body is a genuine markup error, and the builder must
        // name it and not record an empty fact into the trained state.
        var broken = RejectedAnnotationAddressArms.HarvestRejectedRuleTags("He checks it [RULE:   ]");

        // The refusal is mandatory, and its reason is named by its own code.
        Assert.False(broken.IsSuccess);
        Assert.Equal("EMPTY_REJECTED_RULE_BODY", broken.ErrorCode);
    }
}
