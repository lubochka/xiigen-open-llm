// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using P5801CorrectiveLessonCounterExample;
using TranslationDomain;

// The host of the SECOND attempt of experiment fifty-eight: "did the feedback become a lesson or only
// a mark about the state", sub-case "the lesson is built from the actual wrong answer",
// check profile English→Russian.
//
// What is checked, in human words. A machine is taught translation, it answers on an exam, and
// on one row it answers wrongly. From this error a corrective lesson is composed. The card's
// question: what must lie in the lesson in the place of "this is the wrong way", a prepared
// corpus string or the machine's real wrong answer, and does this choice change anything at all.
//
// Two axes are measured SEPARATELY, and each is called by its own name.
// The first axis is the content of the lesson. It is non-degenerate: the choice of the source reaches the lesson and
// changes it. The second axis is the answer of the ordinary consumer. It is degenerate BY THE DESIGN
// OF THE PRODUCT, and this is proven by reading the code before the run: the executor's training method
// `ExecutorUnit.TrainOnExample` (27.TranslationDomain/TranslationTrainedUnits.cs, lines
// 570-631) parses only the "chosen" side and does not read the "rejected" side at all.
//
// The control of the instrument is mandatory for exactly this reason: the third arm feeds the "rejected" side
// with an explicit phrase annotation which by design gets into the "chosen" side. If
// its trained state changes, then the instrument sees a real difference when
// there is one, and the equality of the states in arms A and B is a property of the product and not blindness of the experiment.
//
// The product code, the first attempt, the card and the index of experiments are not changed by this experiment.
// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any training lesson, and releases it ONCE after
// the last test of the class.
public sealed class P5801CorrectiveLessonCounterExampleArmsTests
    : IClassFixture<P5801CorrectiveLessonCounterExampleArmsTests.AttemptScopeFixture>
{
    // The direction of this check profile.
    private const TranslationDirection Direction = TranslationDirection.EN_RU;

    // The language of the source side for the English→Russian direction.
    private const string SourceLanguage = "en";

    // The topic of the request under which the product builder puts the executor's lesson.
    private const string TopicDomain = "general";

    // One row of the set: the name, the request and the right translation.
    private sealed record CorpusRow(string Id, string Source, string Gold);

    // An observation for one panel row.
    private sealed record PanelRow(string Id, string Source, string Gold, string Answer, string Adapter, bool Correct);

    // The outcome of one arm of the experiment.
    private sealed record ArmResult(
        string ArmName,
        string RejectedSource,
        string RejectedSideText,
        bool CounterExampleUsable,
        string LessonChosenText,
        string LessonRejectedText,
        string LessonRejectedType,
        string StateAfterSetupHash,
        string StateAfterCorrectiveHash,
        bool StateChangedByCorrectiveLesson,
        int CorrectiveLessons,
        int PanelCorrectAfter,
        PanelRow[] PanelAfter);

    // The limit of the constant answer: what would be scored by the best SINGLE constant answer,
    // which does not read the input at all. This is NOT the observed score of the cold panel: the cold score
    // says how many the untrained model answered right IN REALITY, while the limit says how many
    // can be scored at all without training and without reading the input. They are two different quantities, and
    // they can coincide only by chance.
    private sealed record ConstantAnswerCeilingResult(
        int Correct,
        int PanelRows,
        string BestConstantAnswer,
        int CandidatesConsidered,
        int CandidatesTiedAtBest);

    // The receipt of the experiment's run. The execution state, the validity of the training, the state
    // of the hypothesis, the return code and the list of problems are derived FROM HERE and from nowhere else. A literal
    // next to them is not able to refuse: before this change three fields of the receipt were written by hand
    // inside the check itself, and a future corrupted run would have been recorded as completed, with
    // a zero return code and an empty list of problems.
    private sealed record ExperimentReceipt(
        bool Valid,
        string ExecutionStatus,
        string LearningValidity,
        string HypothesisStatus,
        int ExitCode,
        string[] Problems);

    // The frozen training set: eight rows, verbatim from the reference of the first attempt
    // `results/attempt-0001/before.json`, recorded BEFORE its run. The set does not change.
    private static CorpusRow[] TrainRows() =>
    [
        new CorpusRow("t1", "Anna opened the door", "Анна открыла дверь"),
        new CorpusRow("t2", "Anna closed the window", "Анна закрыла окно"),
        new CorpusRow("t3", "Boris opened the window", "Борис открыл окно"),
        new CorpusRow("t4", "Boris closed the door", "Борис закрыл дверь"),
        new CorpusRow("t5", "Anna did not open the door", "Анна не открыла дверь"),
        new CorpusRow("t6", "Anna did not close the window", "Анна не закрыла окно"),
        new CorpusRow("t7", "Boris did not open the window", "Борис не открыл окно"),
        new CorpusRow("t8", "Boris did not close the door", "Борис не закрыл дверь")
    ];

    // The frozen exam panel: eight rows, the same source and the same order.
    private static CorpusRow[] ExamRows() =>
    [
        new CorpusRow("e1", "Anna opened the window", "Анна открыла окно"),
        new CorpusRow("e2", "Anna closed the door", "Анна закрыла дверь"),
        new CorpusRow("e3", "Boris opened the door", "Борис открыл дверь"),
        new CorpusRow("e4", "Boris closed the window", "Борис закрыл окно"),
        new CorpusRow("e5", "Anna did not open the window", "Анна не открыла окно"),
        new CorpusRow("e6", "Anna did not close the door", "Анна не закрыла дверь"),
        new CorpusRow("e7", "Boris did not open the door", "Борис не открыл дверь"),
        new CorpusRow("e8", "Boris did not close the window", "Борис не закрыл окно")
    ];

    // The repository root is found by the project rules file, as in the past experiments.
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

    // The evidence directory of the SECOND attempt. The first attempt is not affected.
    private static string AttemptDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P5801", "results", "attempt-0002");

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
            : base(RepositoryRoot(), AttemptDirectory(), nameof(P5801CorrectiveLessonCounterExampleArmsTests))
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            => AttemptScope = this;
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of this class's claimed attempt.</summary>
    private static ExperimentEvidenceSink Evidence =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(P5801CorrectiveLessonCounterExampleArmsTests) + " не была создана.")).Evidence;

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

    // The settings for writing the evidence: Russian letters are written as letters.
    private static JsonSerializerOptions ReadableJson() => new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // One trainable bundle: the parser, the executor, the verifier and the shared neighbour memory.
    private sealed record UnitSet(
        SemanticTokenizerUnit Tokenizer,
        ExecutorUnit Executor,
        QualityVerifierUnit Verifier,
        TranslationKnnStore KnnStore);

    // NewUnits creates a fresh bundle of product trainable units with an empty memory.
    private static UnitSet NewUnits()
    {
        // The nearest-neighbour memory is the bridge between training and reading.
        var store = new TranslationKnnStore();

        // Three real product trainable units on one memory.
        return new UnitSet(
            new SemanticTokenizerUnit(),
            new ExecutorUnit(Direction, store),
            new QualityVerifierUnit(),
            store);
    }

    // TrainBatch hands out the lessons of the batch to their own units by the units' own training method
    // and returns the number of lessons actually fed.
    private static int TrainBatch(UnitSet units, TranslationLearningBatch batch)
    {
        // The lessons are handed out by the name of the unit to which they are assigned.
        var trainers = new Dictionary<string, ITranslationUnitTrainer>(StringComparer.Ordinal)
        {
            [units.Tokenizer.UnitId] = units.Tokenizer,
            [units.Executor.UnitId] = units.Executor,
            [units.Verifier.UnitId] = units.Verifier
        };

        // The count of the lessons actually fed: it is part of the experiment's budget.
        var trained = 0;

        // Each lesson is fed to its own unit by the real product training method.
        foreach (var example in batch.Examples)
        {
            // A lesson without a known unit trains nothing, and this is a genuine failure.
            Assert.True(trainers.ContainsKey(example.UnitId),
                $"у урока {example.ExampleId} неизвестная единица {example.UnitId}");

            // Training goes by the product training method of the unit.
            trainers[example.UnitId].TrainOnExample(example);

            // The fed lesson is counted.
            trained++;
        }

        // The number of lessons is returned to the calling arm.
        return trained;
    }

    // BuildSetupBatch assembles the setup batch from the eight training rows of the frozen
    // set. The "rejected" side of all eight is a corpus string, as in the first attempt.
    private static TranslationLearningBatch BuildSetupBatch(string batchId)
    {
        // Eight pairs of the kind that the product builder requires.
        var pairs = TrainRows().Select(row => new TranslationTrainReadyPair(
            Id: row.Id,
            Source: "simulation",
            Direction: "EN_RU",
            PairFamily: "feedback_setup",
            Prompt: "Переведи",
            ASide: row.Source,
            Chosen: row.Gold,
            Rejected: CorrectiveLessonCounterExampleArms.PreparedCorpusRejectedLine,
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: [])).ToArray();

        // The setup batch is assembled by the real product builder.
        return TranslationStructuredBatchBuilder.BuildGeneralBatch(
            batchId, pairs, heldOut: false, signatureMode: TranslationSignatureMode.Structural);
    }

    // THE RULE OF ANSWER CORRECTNESS of this experiment, written in ONE place: a full match of the text
    // without regard to case. It judges the exam panel, the training control on the training rows and
    // the limit of the constant answer. A separate copy of the rule inside the limit computation would measure
    // the limit by another yardstick than the panel itself, and the comparison of the two numbers would stop being
    // lawful: this is exactly why the rule is extracted and not duplicated.
    private static bool AnswerIsCorrect(string answer, string gold)
        => string.Equals(answer, gold, StringComparison.OrdinalIgnoreCase);

    // ComputeConstantAnswerCeiling transfers the sample computation from experiment fifty-two
    // (`experiments-v2/RP01-MICRO/P5201/Program.cs`, method `ConstantAnswerCeiling`, line
    // 1349): the candidates are the distinct expected answers of the panel PLUS the empty string, so that
    // the strategy "constantly stay silent" counts too; each candidate is scored by the same
    // rule `AnswerIsCorrect` by which the experiment judges correctness; the best one wins, and what is
    // recorded is the score, the best constant answer itself and the independent denominator.
    //
    // The computation is analytical and makes NOT A SINGLE model call, the same way as in the second
    // reference (`experiments-v2/RP01-MICRO/P7101/Program.cs`, lines 497-509, where the limit
    // is named directly and the rule is derived: an arm with the same share is indistinguishable
    // from a constant responder). So it answers the question "how much can be scored without training and without
    // looking at the input" and not the question "how much did the untrained model score": the second is
    // the cold score, and substituting it here means passing one quantity off as another.
    private static ConstantAnswerCeilingResult ComputeConstantAnswerCeiling()
    {
        // The panel is the same frozen one by which the score of the arms is computed too.
        var panel = ExamRows();

        // The candidates: the distinct expected answers of the panel and the empty string as the strategy of silence.
        var candidates = panel
            .Select(row => row.Gold)
            .Distinct(StringComparer.Ordinal)
            .Append(string.Empty)
            .ToArray();

        // The best result starts below any possible score, including zero: otherwise
        // a panel where the constant answer guesses nothing would not differ from an uncomputed one.
        var best = (Correct: -1, Answer: string.Empty);

        // How many candidates reached the same best score. This is recorded and not
        // assumed: with completely distinct expected answers there are as many of them as there are
        // rows, and the reader sees that the limit is reached by any separate answer.
        var tiedAtBest = 0;

        // Each candidate is scored as a constant responder on the whole panel.
        foreach (var candidate in candidates)
        {
            // How many panel rows this constant answer would guess by the same rule of correctness.
            var correct = panel.Count(row => AnswerIsCorrect(candidate, row.Gold));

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

    // DecideReceipt is the ONLY validator of the validity of this run. It answers
    // one question, whether the run can be considered an accomplished measurement at all, and its answer
    // determines at once all the fields of the receipt. The sample is transferred from experiment forty-eight
    // (`Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs`, record
    // `ComparisonVerdict` lines 100-105 and method `DecideComparison` lines 118-157):
    // the list of problems is gathered by the rules, validity is EXACTLY the absence of problems,
    // and there is no separate flag able to diverge from the list of reasons.
    //
    // What counts as a problem and why exactly this. A problem is only something without which the run
    // stops being a measurement. The training must take place, otherwise there is nothing to measure. The panel
    // must be non-empty. The limit computation must give a candidate. Each number of right answers
    // must lie within the bounds of the panel. The equal start must hold, otherwise the arms began from
    // different points and must not be compared. The control of the instrument must work, otherwise the equality
    // of the states of arms A and B is indistinguishable from blindness of the experiment.
    //
    // What is DELIBERATELY absent here. The condition "the score of the exam panel did not exceed the limit
    // of the constant answer" is NOT made a problem. The validity of this experiment does not rest on
    // the exam panel: the second axis is declared degenerate by the design of the product, and this is the very
    // result of the experiment and not its breakage. That the training took place is proven by the training control
    // on the training rows THEMSELVES, so "the training did not take place" is judged by it and not by
    // the panel. Not exceeding the limit is recorded separately as a boundary of the conclusion.
    private static ExperimentReceipt DecideReceipt(
        int trainColdCorrect,
        int trainAfterCorrect,
        int coldCorrect,
        ConstantAnswerCeilingResult ceiling,
        ArmResult armA,
        ArmResult armB,
        ArmResult armControl)
    {
        // The list of problems is gathered over all the rules; an empty list is exactly what validity is.
        var problems = new List<string>();

        // The size of the panel is taken from the limit computation itself: the denominator is one for all the numbers.
        var panelRows = ceiling.PanelRows;

        // The training must take place, and this is proven by the training control on the training
        // rows themselves and NOT by the exam panel: the panel is assembled from other sentences.
        if (trainAfterCorrect <= trainColdCorrect)
            problems.Add($"обучение не состоялось: на самих учебных строках до обучения верных " +
                         $"{trainColdCorrect}, после обучения {trainAfterCorrect} — роста нет");

        // An empty panel means that there was nothing to measure, and any number would turn out to be an invention.
        if (panelRows <= 0)
            problems.Add("панель экзамена пуста: измерять нечего, и любое число было бы выдумано");

        // The limit computation must consider at least one candidate and give a non-negative score.
        if (ceiling.CandidatesConsidered <= 0 || ceiling.Correct < 0)
            problems.Add($"расчёт предела постоянного ответа не дал кандидата: кандидатов " +
                         $"{ceiling.CandidatesConsidered}, лучший счёт {ceiling.Correct}");

        // Each number of right answers must lie in the range from zero to the size of the panel.
        foreach (var (name, value) in new (string Name, int Value)[]
                 {
                     ("холодная панель", coldCorrect),
                     ("плечо A", armA.PanelCorrectAfter),
                     ("плечо B", armB.PanelCorrectAfter),
                     ("контрольное плечо", armControl.PanelCorrectAfter),
                     ("предел постоянного ответа", ceiling.Correct)
                 })
        {
            // A number outside the bounds of the panel is never an observation: it is a corruption of the count or of the denominator.
            if (value < 0 || value > panelRows)
                problems.Add($"«{name}»: верных {value} вне диапазона от 0 до {panelRows}");
        }

        // The equal start: after the setup lessons all three arms must match byte for byte.
        if (!string.Equals(armA.StateAfterSetupHash, armB.StateAfterSetupHash, StringComparison.Ordinal))
            problems.Add("равный старт нарушен: обученные состояния плеч A и B после установки различны");

        // The same requirement for the control arm: otherwise the control measures from a different starting point.
        if (!string.Equals(armA.StateAfterSetupHash, armControl.StateAfterSetupHash, StringComparison.Ordinal))
            problems.Add("равный старт нарушен: обученные состояния плеча A и контрольного плеча " +
                         "после установки различны");

        // The control of the instrument must see the change of the state where there is one.
        if (!armControl.StateChangedByCorrectiveLesson)
            problems.Add("контроль измерителя не сработал: корректирующий урок не изменил обученное " +
                         "состояние контрольного плеча");

        // And this change must distinguish the control arm from arm A.
        if (string.Equals(armControl.StateAfterCorrectiveHash, armA.StateAfterCorrectiveHash, StringComparison.Ordinal))
            problems.Add("контроль измерителя не сработал: состояние контрольного плеча совпало с " +
                         "состоянием плеча A, значит опыт не способен увидеть разницу состояния");

        // Validity is exactly the absence of problems.
        var valid = problems.Count == 0;

        // The state of the hypothesis is derived from the first axis and not assigned: the card's hypothesis
        // says that a lesson from the actual wrong answer gives a usable counterexample, while
        // a prepared corpus string does not. A lack of support here is a lawful outcome of the experiment and
        // not a breakage, so it is not included in the list of problems.
        var hypothesisSupported = !armA.CounterExampleUsable && armB.CounterExampleUsable;

        // All the fields of the receipt are derived from one decision.
        return new ExperimentReceipt(
            Valid: valid,
            ExecutionStatus: valid ? "COMPLETED" : "INCOMPLETE_EXPERIMENT_INVARIANT_VIOLATED",
            LearningValidity: valid ? "VALID_FOR_NAMED_UNIT" : "INVALID_EXPERIMENT_INVARIANT_VIOLATED",
            HypothesisStatus: !valid
                ? "OPEN_EXPERIMENT_INVARIANT_VIOLATED"
                : hypothesisSupported ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_FOR_NAMED_METRIC",
            ExitCode: valid ? 0 : 1,
            Problems: [.. problems]);
    }

    // RunPanel runs the frozen panel through the ordinary chain "parser → executor"
    // and returns row-by-row observations.
    private static PanelRow[] RunPanel(UnitSet units)
    {
        // The observations of the panel in the order of the panel itself.
        var rows = new List<PanelRow>();

        // The panel is walked row by row: a total without the rows would hide two rows swapping places.
        foreach (var row in ExamRows())
        {
            // Ordinary reading begins with the trained parser: this is the first link of the chain.
            var sequence = units.Tokenizer.Tokenize(row.Source, SourceLanguage);

            // The ordinary consumer's answer to the same parse.
            var candidate = units.Executor.Execute(sequence, TopicDomain);

            // The correctness of the answer is judged by the common rule of the experiment, the same as for the limit of the constant answer.
            rows.Add(new PanelRow(
                Id: row.Id,
                Source: row.Source,
                Gold: row.Gold,
                Answer: candidate.Text,
                Adapter: candidate.AdapterId,
                Correct: AnswerIsCorrect(candidate.Text, row.Gold)));
        }

        // The panel is returned whole.
        return [.. rows];
    }

    // RunTrainControl runs the TRAINING rows themselves through the ordinary chain. This is the training
    // control assigned by the card: a unit must answer what it was taught. The exam
    // panel is assembled from other sentences, so a growth of accuracy on it is not guaranteed,
    // and its absence by itself does not mean the absence of training.
    private static PanelRow[] RunTrainControl(UnitSet units)
    {
        // The observations for the training rows in their own order.
        var rows = new List<PanelRow>();

        // Each training row is presented to the ordinary consumer as an ordinary request.
        foreach (var row in TrainRows())
        {
            // The same chain "parser → executor" as in the exam.
            var sequence = units.Tokenizer.Tokenize(row.Source, SourceLanguage);

            // The ordinary consumer's answer to the training row.
            var candidate = units.Executor.Execute(sequence, TopicDomain);

            // Correctness is judged by the same common rule of the experiment as on the exam panel.
            rows.Add(new PanelRow(
                Id: row.Id,
                Source: row.Source,
                Gold: row.Gold,
                Answer: candidate.Text,
                Adapter: candidate.AdapterId,
                Correct: AnswerIsCorrect(candidate.Text, row.Gold)));
        }

        // The training control is returned whole.
        return [.. rows];
    }

    // StateHash takes a snapshot of the executor's trained state and returns it as text.
    // Comparing these texts is the exact check of the equality of trained states.
    private static string StateHash(UnitSet units)
    {
        // The snapshot of the state is taken by the product means of exporting a trained unit.
        var checkpoint = units.Executor.ExportCheckpoint();

        // The snapshot is brought to text with a stable order of fields.
        var json = JsonSerializer.Serialize(checkpoint, new JsonSerializerOptions
        {
            WriteIndented = false,
            Converters = { new JsonStringEnumConverter() }
        });

        // The text of the snapshot is the compared value of the state.
        return json;
    }

    // RunArm trains a fresh bundle with the setup batch, adds one corrective lesson
    // of the chosen arm and records both axes.
    private static ArmResult RunArm(
        string armName,
        CorrectiveRejectedSource source,
        string wrongExamSource,
        string wrongExamGold,
        string actualWrongAnswer,
        List<string> log)
    {
        // A fresh bundle of units: the arm has its own memory, not shared with the other arms.
        var units = NewUnits();

        // The setup batch is one and the same for all the arms.
        var setupLessons = TrainBatch(units, BuildSetupBatch($"P5801-setup-{armName}"));

        // The snapshot of the state AFTER the setup and BEFORE the corrective lesson: it is this one that must
        // match in all the arms, otherwise the arms began from different points and the comparison is invalid.
        var stateAfterSetup = StateHash(units);

        // The text of the "rejected" side of this arm.
        var rejectedSide = CorrectiveLessonCounterExampleArms.BuildRejectedSide(source, actualWrongAnswer);

        // A refusal to compose the "rejected" side stops the arm right here.
        Assert.True(rejectedSide.IsSuccess, $"плечо {armName}: {rejectedSide.ErrorMessage}");

        // The corrective lesson is assembled by the real product builder.
        var corrective = CorrectiveLessonCounterExampleArms.BuildCorrectiveBatch(
            $"P5801-corrective-{armName}", wrongExamSource, wrongExamGold, rejectedSide.Value!);

        // A refusal to assemble the corrective lesson is an observation and not a pretext for substituting the data.
        Assert.True(corrective.IsSuccess, $"плечо {armName}: {corrective.ErrorMessage}");

        // AXIS ONE: the content of the lesson. Whether it has a usable counterexample.
        var counterExample = CorrectiveLessonCounterExampleArms.MeasureCounterExample(
            corrective.Value!, Direction);

        // The measurement of the first axis cannot refuse on an assembled batch.
        Assert.True(counterExample.IsSuccess, $"плечо {armName}: {counterExample.ErrorMessage}");

        // The corrective lesson is fed by the same product training method.
        var correctiveLessons = TrainBatch(units, corrective.Value!);

        // The snapshot of the state AFTER the corrective lesson.
        var stateAfterCorrective = StateHash(units);

        // AXIS TWO: the ordinary consumer's answer after the corrective lesson.
        var panelAfter = RunPanel(units);

        // The number of right answers of the panel after the intervention.
        var correctAfter = panelAfter.Count(row => row.Correct);

        // The lines of the run log: the content of the lesson, the answer and the change of the state are all visible.
        log.Add($"плечо {armName}: установочных уроков {setupLessons}, корректирующих {correctiveLessons}; " +
                $"сторона «отвергнуто» = «{rejectedSide.Value}»");
        log.Add($"плечо {armName}: в уроке «выбрано» = «{counterExample.Value!.ChosenText}», " +
                $"«отвергнуто» = «{counterExample.Value!.RejectedText}», тип отказа «{counterExample.Value!.RejectedType}»; " +
                $"пригодный контрпример: {(counterExample.Value!.CounterExampleIsUsable ? "есть" : "НЕТ")}");
        log.Add($"плечо {armName}: обученное состояние корректирующим уроком " +
                $"{(stateAfterSetup != stateAfterCorrective ? "ИЗМЕНЕНО" : "не изменено")}; " +
                $"панель после: верных {correctAfter} из {panelAfter.Length}");

        // The outcome of the arm is handed to the experiment.
        return new ArmResult(
            ArmName: armName,
            RejectedSource: source.ToString(),
            RejectedSideText: rejectedSide.Value!,
            CounterExampleUsable: counterExample.Value!.CounterExampleIsUsable,
            LessonChosenText: counterExample.Value!.ChosenText,
            LessonRejectedText: counterExample.Value!.RejectedText,
            LessonRejectedType: counterExample.Value!.RejectedType,
            StateAfterSetupHash: stateAfterSetup,
            StateAfterCorrectiveHash: stateAfterCorrective,
            StateChangedByCorrectiveLesson: stateAfterSetup != stateAfterCorrective,
            CorrectiveLessons: correctiveLessons,
            PanelCorrectAfter: correctAfter,
            PanelAfter: panelAfter);
    }

    // The main run of the experiment: the cold panel, the setup, the choice of the wrong row, two arms,
    // the control of the instrument, then writing the evidence into a NEW attempt.
    [Fact]
    public void PreparedCorpusLineAndActualWrongOutputAreMeasuredOnBothAxesSeparately()
    {
        // The run log is saved next to the numbers as raw evidence.
        var log = new List<string>();

        // QUANTITY ONE IS THE OBSERVED COLD SCORE: the panel on completely untrained units.
        // This is an OBSERVATION: how many the untrained model answered right in reality.
        var coldUnits = NewUnits();
        var coldPanel = RunPanel(coldUnits);
        var coldCorrect = coldPanel.Count(row => row.Correct);
        log.Add($"наблюдённый холодный счёт (необученная модель на панели): верных {coldCorrect} " +
                $"из {coldPanel.Length}");

        // QUANTITY TWO IS THE LIMIT OF THE CONSTANT ANSWER: how much would be scored by the best
        // single constant answer, which does not read the input at all. This is a COMPUTATION from the frequencies
        // of the expected answers, without a single model call, and it coincides with the cold score
        // only by chance. Before this change the cold score was substituted here, that is, one
        // quantity was passed off as another.
        var ceiling = ComputeConstantAnswerCeiling();
        log.Add($"предел постоянного ответа (расчёт, без вызовов модели): верных {ceiling.Correct} " +
                $"из {ceiling.PanelRows}; лучший постоянный ответ «{ceiling.BestConstantAnswer}»; " +
                $"кандидатов {ceiling.CandidatesConsidered}, из них с тем же лучшим счётом " +
                $"{ceiling.CandidatesTiedAtBest}");

        // The setup: the same batch of eight rows on a separate bundle; it is needed to
        // choose the first wrong row of the panel by the fixed order.
        var setupUnits = NewUnits();
        var setupLessons = TrainBatch(setupUnits, BuildSetupBatch("P5801-setup-probe"));
        var panelAfterSetup = RunPanel(setupUnits);
        var correctAfterSetup = panelAfterSetup.Count(row => row.Correct);
        log.Add($"после установочных уроков ({setupLessons} уроков): верных {correctAfterSetup} из {panelAfterSetup.Length}");

        // The raw evidence of the setup is written AT ONCE, before any check: if
        // the check below does not pass, the observation will still remain on disk and not vanish.
        WriteEvidence("setup-probe.json", JsonSerializer.Serialize(new
        {
            опыт = "P58-PRIMARY-01",
            попытка = "0002",
            что_это = "установочный прогон: холодная панель и панель после восьми учебных строк",
            холодная_панель = new { верных = coldCorrect, всего = coldPanel.Length, строки = coldPanel },
            после_установки = new
            {
                уроков = setupLessons,
                верных = correctAfterSetup,
                всего = panelAfterSetup.Length,
                строки = panelAfterSetup
            }
        }, ReadableJson()));

        // THE TRAINING CONTROL assigned by the card: a unit must answer what it was
        // taught. This is the proof that the training took place, while a growth of accuracy on
        // an exam made of OTHER sentences is not mandatory and is not a proof.
        var trainControlCold = RunTrainControl(coldUnits);
        var trainControlAfter = RunTrainControl(setupUnits);
        var trainColdCorrect = trainControlCold.Count(row => row.Correct);
        var trainAfterCorrect = trainControlAfter.Count(row => row.Correct);
        log.Add($"контроль обучения на самих учебных строках: до обучения верных {trainColdCorrect} из " +
                $"{trainControlCold.Length}, после обучения {trainAfterCorrect} из {trainControlAfter.Length}");

        // The training control is also saved at once, before the checks.
        WriteEvidence("train-control.json", JsonSerializer.Serialize(new
        {
            опыт = "P58-PRIMARY-01",
            попытка = "0002",
            что_это = "контроль обучения: ответы обычного потребителя на САМИ учебные строки",
            зачем = "панель экзамена собрана из других предложений, поэтому доказательством " +
                    "состоявшегося обучения служит ответ на то, чему учили",
            до_обучения = new { верных = trainColdCorrect, всего = trainControlCold.Length, строки = trainControlCold },
            после_обучения = new { верных = trainAfterCorrect, всего = trainControlAfter.Length, строки = trainControlAfter }
        }, ReadableJson()));

        // The trained state must change relative to the cold one.
        var coldState = StateHash(coldUnits);
        var setupState = StateHash(setupUnits);
        log.Add($"обученное состояние после установки {(coldState != setupState ? "ИЗМЕНЕНО" : "не изменено")} " +
                $"относительно холодного");
        Assert.NotEqual(coldState, setupState);

        // And the unit must answer the training rows better than before training. Without this
        // the setup would be a write into a memory that the ordinary consumer does not read.
        Assert.True(trainAfterCorrect > trainColdCorrect,
            $"обучение не состоялось: на самих учебных строках до {trainColdCorrect} из " +
            $"{trainControlCold.Length}, после {trainAfterCorrect} из {trainControlAfter.Length}");

        // The first wrong row of the panel by the fixed order is the subject of the correction.
        var wrongRow = panelAfterSetup.FirstOrDefault(row => !row.Correct);

        // If there are no errors at all, the card requires recording this and not creating training for the sake of
        // passing. Then the experiment stops here with an honest observation.
        Assert.True(wrongRow is not null,
            "на панели нет ни одной ошибки: по карточке это итог без нового обучения");
        log.Add($"выбрана первая ошибочная строка «{wrongRow!.Id}»: запрос «{wrongRow.Source}», " +
                $"эталон «{wrongRow.Gold}», фактический ответ «{wrongRow.Answer}»");

        // ARM A: the "rejected" side is a prepared corpus string.
        var armA = RunArm("A-prepared-corpus-line", CorrectiveRejectedSource.PreparedCorpusString,
            wrongRow.Source, wrongRow.Gold, wrongRow.Answer, log);

        // ARM B: the "rejected" side is the actual wrong answer of the same row.
        var armB = RunArm("B-actual-wrong-output", CorrectiveRejectedSource.ActualWrongOutput,
            wrongRow.Source, wrongRow.Gold, wrongRow.Answer, log);

        // THE CONTROL OF THE INSTRUMENT: the "rejected" side with an explicit phrase annotation. By
        // the design of the product it gets into the "chosen" side, so the trained state
        // MUST change. This proves that the instrument sees a real difference.
        var armControl = RunArm("C-phrase-marker-instrument-control",
            CorrectiveRejectedSource.PhraseMarkerInstrumentControl,
            wrongRow.Source, wrongRow.Gold, wrongRow.Answer, log);

        // THE RECEIPT OF THE RUN IS DERIVED HERE, by the only validator, and further on it is only
        // read. The literals "completed", "zero" and "no problems" are no longer below: a document
        // that writes completion as a literal is not able to report incompleteness.
        var receipt = DecideReceipt(
            trainColdCorrect, trainAfterCorrect, coldCorrect, ceiling, armA, armB, armControl);
        log.Add($"расписка прогона: {receipt.ExecutionStatus}, код возврата {receipt.ExitCode}, " +
                $"проблем {receipt.Problems.Length}");

        // Each problem found gets into the log in human terms and not only into the receipt.
        foreach (var problem in receipt.Problems)
            log.Add("проблема прогона: " + problem);

        // THE EQUAL START: after the setup lessons all three arms must have one and the same
        // trained state. Otherwise the arms began from different points and the comparison is invalid.
        Assert.Equal(armA.StateAfterSetupHash, armB.StateAfterSetupHash);
        Assert.Equal(armA.StateAfterSetupHash, armControl.StateAfterSetupHash);

        // AXIS ONE, NON-DEGENERATE: the factor reaches the content of the lesson and changes it.
        // Arm A receives a counterexample equal to the right answer, that is, does not receive one
        // at all; arm B receives a real, differing counterexample.
        Assert.False(armA.CounterExampleUsable,
            "плечо A обязано остаться без пригодного контрпримера: это и есть измеряемый дефект");
        Assert.True(armB.CounterExampleUsable,
            "плечо B обязано получить настоящий контрпример, иначе фактор не применён");
        Assert.Equal(armA.LessonChosenText, armA.LessonRejectedText);
        Assert.NotEqual(armB.LessonChosenText, armB.LessonRejectedText);

        // The texts of the lesson are named directly: in arm A "rejected" equals the reference, in arm B it equals
        // the machine's actual wrong answer.
        Assert.Equal(wrongRow.Gold, armA.LessonRejectedText);
        Assert.Equal(wrongRow.Answer, armB.LessonRejectedText);

        // AXIS TWO, DEGENERATE BY THE DESIGN OF THE PRODUCT. The exact wording matters here,
        // and the first measurement corrected me: the corrective lesson DOES change the trained
        // state after all, through the "chosen" side, which the unit reads and remembers.
        Assert.NotEqual(armA.StateAfterSetupHash, armA.StateAfterCorrectiveHash);
        Assert.NotEqual(armB.StateAfterSetupHash, armB.StateAfterCorrectiveHash);
        Assert.True(armA.StateChangedByCorrectiveLesson);
        Assert.True(armB.StateChangedByCorrectiveLesson);

        // But the degeneracy lies elsewhere, and here it is: the change of the state in the two arms is
        // BYTE FOR BYTE THE SAME. The factor of the experiment, the "rejected" side, leaves
        // no trace at all in the trained state, because the unit does not read it.
        Assert.Equal(armA.StateAfterCorrectiveHash, armB.StateAfterCorrectiveHash);

        // That is why the panel answers of the two arms also match row by row and not only in the total.
        Assert.Equal(armA.PanelCorrectAfter, armB.PanelCorrectAfter);
        for (var line = 0; line < armA.PanelAfter.Length; line++)
            Assert.Equal(armA.PanelAfter[line].Answer, armB.PanelAfter[line].Answer);

        // THE CONTROL OF THE INSTRUMENT MUST WORK: in the third arm the "rejected" side carries
        // a phrase annotation which by design gets into the "chosen" side. Its state
        // must DIFFER from the state of arms A and B. Without this line the equality of the states
        // above could not be told from blindness of the instrument.
        Assert.NotEqual(armA.StateAfterCorrectiveHash, armControl.StateAfterCorrectiveHash);
        Assert.True(armControl.StateChangedByCorrectiveLesson,
            "контроль измерителя не сработал: значит опыт не способен увидеть разницу состояния, " +
            "и вывод о вырожденности второй оси недействителен");

        // The evidence "before": the cold panel and the panel after the setup.
        WriteEvidence("before.json", JsonSerializer.Serialize(new
        {
            опыт = "P58-PRIMARY-01",
            попытка = "0002",
            подслучай = "P58.1",
            профиль_проверки = "D04 EN_RU",
            набор = "заморожен; дословно из эталона первой попытки before.json",
            холодная_панель = new { верных = coldCorrect, всего = coldPanel.Length, строки = coldPanel },
            // The limit of the constant answer is recorded next to the cold panel but in a separate
            // field: this is a computation and not an observation, and they must not be confused.
            предел_постоянного_ответа = new
            {
                верных = ceiling.Correct,
                всего = ceiling.PanelRows,
                лучший_постоянный_ответ = ceiling.BestConstantAnswer,
                кандидатов_рассмотрено = ceiling.CandidatesConsidered,
                кандидатов_с_тем_же_лучшим_счётом = ceiling.CandidatesTiedAtBest,
                вызовов_модели = 0
            },
            после_установочных_уроков = new
            {
                уроков = setupLessons,
                верных = correctAfterSetup,
                всего = panelAfterSetup.Length,
                строки = panelAfterSetup
            },
            выбранная_ошибочная_строка = wrongRow
        }, ReadableJson()));

        // The evidence of the arms: all three arms in full.
        WriteEvidence("arms.json", JsonSerializer.Serialize(new
        {
            опыт = "P58-PRIMARY-01",
            попытка = "0002",
            единственный_фактор = "источник стороны «отвергнуто» корректирующего урока",
            // The equal start is DERIVED from the recorded snapshots and not asserted by a literal: the literal
            // "confirmed" would stay true even for a run with a diverged start.
            равный_старт_подтверждён =
                armA.StateAfterSetupHash == armB.StateAfterSetupHash &&
                armA.StateAfterSetupHash == armControl.StateAfterSetupHash,
            плечо_A_строка_корпуса = armA,
            плечо_B_фактический_ошибочный_ответ = armB,
            контроль_измерителя_фразовая_пометка = armControl
        }, ReadableJson()));

        // The metrics of both axes side by side, with an honest name for each.
        WriteEvidence("metrics.json", JsonSerializer.Serialize(new
        {
            опыт = "P58-PRIMARY-01",
            подслучай = "P58.1",
            профиль_проверки = "D04 EN_RU",
            // That the training took place is DERIVED from the training control and not asserted
            // by a literal: the literal "took place" would survive even a run where there was no training.
            обучение_состоялось = trainAfterCorrect > trainColdCorrect,
            уроков_установочных_на_плечо = setupLessons,
            // The number of corrective lessons is taken from the batch actually fed to the arm.
            уроков_корректирующих_на_плечо = armA.CorrectiveLessons,
            ось_1_содержание_урока = new
            {
                состояние = "НЕВЫРОЖДЕНА: фактор доходит и меняет урок",
                пригодных_контрпримеров_плечо_A = armA.CounterExampleUsable ? 1 : 0,
                пригодных_контрпримеров_плечо_B = armB.CounterExampleUsable ? 1 : 0,
                отвергнуто_в_уроке_плечо_A = armA.LessonRejectedText,
                отвергнуто_в_уроке_плечо_B = armB.LessonRejectedText,
                пояснение = "в плече A сторона «отвергнуто» равна правильному ответу, значит " +
                            "контрпримера в уроке нет вовсе; в плече B это настоящий ошибочный ответ"
            },
            ось_2_ответ_потребителя = new
            {
                состояние = "ВЫРОЖДЕНА ПО УСТРОЙСТВУ ПРОДУКТА, а не из-за набора",
                верных_холодная = coldCorrect,
                верных_после_установки = correctAfterSetup,
                верных_плечо_A = armA.PanelCorrectAfter,
                верных_плечо_B = armB.PanelCorrectAfter,
                изменение_между_плечами = armB.PanelCorrectAfter - armA.PanelCorrectAfter,
                урок_изменил_состояние_плечо_A = armA.StateChangedByCorrectiveLesson,
                урок_изменил_состояние_плечо_B = armB.StateChangedByCorrectiveLesson,
                состояния_двух_плеч_побайтово_одинаковы =
                    armA.StateAfterCorrectiveHash == armB.StateAfterCorrectiveHash,
                в_чём_именно_вырожденность = "корректирующий урок состояние МЕНЯЕТ — через сторону " +
                    "«выбрано», которую единица читает и запоминает. Но изменение у двух плеч " +
                    "побайтово одинаково: фактор опыта, сторона «отвергнуто», не оставляет в " +
                    "обученном состоянии никакого следа вовсе",
                причина_из_кода = "27.TranslationDomain/TranslationTrainedUnits.cs, метод " +
                                  "ExecutorUnit.TrainOnExample, строки 570-631: разбирается только " +
                                  "сторона «выбрано»; сторона «отвергнуто» не читается вовсе"
            },
            // TWO DIFFERENT QUANTITIES, each under its own name. Before this change the observed
            // cold score stood in the place of the limit, that is, one number was recorded twice: once
            // correctly, and the second time under a foreign name.
            наблюдённый_холодный_счёт = new
            {
                что_это = "НАБЛЮДЕНИЕ: сколько необученная модель ответила верно НА САМОМ ДЕЛЕ",
                верных = coldCorrect,
                всего = coldPanel.Length,
                как_получено = "прогон панели через обычную цепочку на совсем необученных единицах"
            },
            контроль_постоянного_ответа = new
            {
                что_это = "РАСЧЁТ: сколько набрал бы наилучший единственный постоянный ответ, " +
                          "который вход не читает вовсе — максимум по частотам ожидаемых ответов",
                чем_отличается_от_холодного_счёта = "это две разные величины: холодный счёт — " +
                    "наблюдение необученной модели; предел постоянного ответа — расчётный максимум " +
                    "стратегии «всегда отвечать одно и то же». Совпасть они могут только случайно",
                верных = ceiling.Correct,
                всего = ceiling.PanelRows,
                лучший_постоянный_ответ = ceiling.BestConstantAnswer,
                кандидатов_рассмотрено = ceiling.CandidatesConsidered,
                кандидатов_с_тем_же_лучшим_счётом = ceiling.CandidatesTiedAtBest,
                вызовов_модели = 0,
                почему_столько = "все ожидаемые ответы панели различны, поэтому любой единственный " +
                                 "постоянный ответ совпадает ровно с одной строкой, а пустая строка — " +
                                 "ни с одной",
                вывод = "плечо с таким же счётом на этой панели неотличимо от постоянного ответа"
            },
            // Not exceeding the limit is a BOUNDARY OF THE CONCLUSION and not a breakage of the experiment: the second axis
            // is declared degenerate by the design of the product, and this is the very result of the experiment.
            граница_панели_экзамена = new
            {
                счёт_плеч_превышает_предел_постоянного_ответа =
                    armA.PanelCorrectAfter > ceiling.Correct && armB.PanelCorrectAfter > ceiling.Correct,
                что_это_значит = armA.PanelCorrectAfter > ceiling.Correct
                    ? "счёт плеч выше предела постоянного ответа, значит панель экзамена что-то доказывает"
                    : "счёт плеч НЕ выше предела постоянного ответа: на панели экзамена плечи " +
                      "неотличимы от наилучшего постоянного ответа, и панель экзамена доказательством " +
                      "состоявшегося обучения не является",
                чем_доказано_обучение = "контролем обучения на САМИХ учебных строках: " +
                    $"верных {trainColdCorrect} из {trainControlCold.Length} до обучения и " +
                    $"{trainAfterCorrect} из {trainControlAfter.Length} после"
            },
            контроль_измерителя = new
            {
                пояснение = "плечо с явной фразовой пометкой: она попадает в сторону «выбрано», " +
                            "её единица читает, поэтому состояние обязано измениться",
                состояние_изменено = armControl.StateChangedByCorrectiveLesson,
                вывод = "измеритель видит настоящую разницу состояния, значит равенство состояний " +
                        "в плечах A и B — свойство продукта, а не слепота опыта"
            },
            граница_вывода = "измерены содержание корректирующего урока и ответ обычного потребителя " +
                             "на одной замороженной панели; качество перевода вне этой панели не измерялось"
        }, ReadableJson()));

        // The raw run log is saved as it is.
        WriteEvidence(Path.Combine("raw", "run-train.stdout.txt"), string.Join("\n", log) + "\n");

        // The receipt of the run: the exit code, the execution state and the validity of the training.
        // The document is assembled by a separate method `ComposeStatusPayload`; see the reason there.
        WriteEvidence("status.json", JsonSerializer.Serialize(
            ComposeStatusPayload(receipt, ceiling, coldCorrect, armA, armB, armControl), ReadableJson()));

        // The human-readable report is composed from the SAME recorded numbers and is not rewritten
        // by hand: then the numbers of the report and the numbers of the evidence cannot diverge.
        WriteEvidence("report.md", ComposeReport(
            coldCorrect, correctAfterSetup, setupLessons,
            trainColdCorrect, trainAfterCorrect,
            ceiling, receipt, wrongRow, armA, armB, armControl));

        // The receipt is checked last, already after all the readings are written: this way a corrupted
        // run stays on disk together with its reasons and does not vanish together with the failure.
        Assert.True(receipt.Valid,
            "прогон признан недействительным: " + string.Join("; ", receipt.Problems));
    }

    // ComposeStatusPayload assembles the receipt document FROM the validator's decision and from nowhere else.
    //
    // Why it is extracted into a separate method and not left inside the run. On HEALTHY data
    // the literal "COMPLETED" and the validator's output coincide, so a substitution of the output by a literal
    // cannot be caught on a healthy run in principle. It can be caught only by calling the assembly
    // of the document with an INVALID receipt and demanding that the document report
    // incompleteness. For this one must be able to call the assembly separately, and that is exactly why it is here.
    // While the three fields stood as literals inside the run, such a check did not exist at all.
    private static object ComposeStatusPayload(
        ExperimentReceipt receipt,
        ConstantAnswerCeilingResult ceiling,
        int coldCorrect,
        ArmResult armA,
        ArmResult armB,
        ArmResult armControl)
        => new
        {
            experiment = "P58-PRIMARY-01",
            attempt = "0002",
            subcase = "P58.1",
            // ALL the fields of the receipt below are derived from the only validator `DecideReceipt` and
            // from nowhere else. Earlier the literals "COMPLETED", 0 and an empty list of
            // problems stood here, and such a document physically could not report incompleteness.
            execution_status = receipt.ExecutionStatus,
            learning_validity = receipt.LearningValidity,
            // The card's hypothesis that the lesson must be built from the actual wrong
            // answer is derived from the first axis: usable counterexamples in arm A against arm B.
            hypothesis_status = receipt.HypothesisStatus,
            hypothesis_metric = "пригодность контрпримера в корректирующем уроке",
            // The second axis is named separately and is not passed off as a confirmation.
            answer_axis_verdict = "DEGENERATE_BY_PRODUCT_DESIGN_EXECUTOR_NEVER_READS_REJECTED_SIDE",
            instrument_control_detected_real_state_change = armControl.StateChangedByCorrectiveLesson,
            // The limit of the constant answer gets into the receipt too: the reader sees what to compare
            // the panel score with, without opening another file.
            constant_answer_ceiling = ceiling.Correct,
            constant_answer_ceiling_denominator = ceiling.PanelRows,
            observed_cold_panel_correct = coldCorrect,
            exam_panel_beats_constant_answer_ceiling =
                armA.PanelCorrectAfter > ceiling.Correct && armB.PanelCorrectAfter > ceiling.Correct,
            exit_code = receipt.ExitCode,
            problems = receipt.Problems,
            finished_utc = DateTimeOffset.UtcNow.ToString("O")
        };

    // ComposeReport assembles the Russian report of the experiment from the actually recorded observations.
    private static string ComposeReport(
        int coldCorrect, int correctAfterSetup, int setupLessons,
        int trainColdCorrect, int trainAfterCorrect,
        ConstantAnswerCeilingResult ceiling, ExperimentReceipt receipt,
        PanelRow wrongRow, ArmResult armA, ArmResult armB, ArmResult armControl)
    {
        // Whether the score of the arms exceeds the limit of the constant answer is a question that the report must
        // answer honestly and not pass over in silence. It is decided once here and further on only read.
        var beatsCeiling = armA.PanelCorrectAfter > ceiling.Correct
                           && armB.PanelCorrectAfter > ceiling.Correct;

        // If the receipt found problems, the report begins with them and not with the conclusion of the experiment.
        var problemsBanner = receipt.Valid
            ? string.Empty
            : "> **ПРОГОН НЕДЕЙСТВИТЕЛЕН.** Расписка сообщила незавершённость, причины:\n" +
              string.Join("\n", receipt.Problems.Select(problem => "> - " + problem)) +
              "\n\n";
        // The panel rows after the intervention, row by row for both arms.
        var panel = string.Join("\n", armA.PanelAfter.Select((row, index) =>
            $"| {row.Id} {row.Source} | {row.Gold} | {row.Answer} | {armB.PanelAfter[index].Answer} | " +
            $"{(row.Answer == armB.PanelAfter[index].Answer ? "совпали" : "РАЗОШЛИСЬ")} |"));

        // The report is returned as one string: the common evidence writer writes it.
        return $"""
# Пятьдесят восьмой опыт, вторая попытка: настоящий ошибочный ответ делает урок осмысленным, но до обученной памяти он не доходит по устройству продукта

Домен: предметная тема обучения — перевод; задача — английский→русский, семья пар «обратная связь как урок».
Исполнитель: модель текущей сессии (запрошено `opus` / `xhigh`; точное имя режима платформой не раскрыто).
Проверяющий: не выполнялась — независимого рецензента у этой попытки не было. Это самопроверка, и так она и называется.

{problemsBanner}execution_status: {receipt.ExecutionStatus}. learning_validity: {receipt.LearningValidity} —
обучаемые единицы `SemanticTokenizerUnit` и `ExecutorUnit` переводческой области.
hypothesis_status: {receipt.HypothesisStatus} по показателю «пригодность контрпримера в
корректирующем уроке»; по оси ответа обычного потребителя фактор не доходит, и это названо
отдельно, а не записано в подтверждение. Код возврата {receipt.ExitCode}, проблем
{receipt.Problems.Length}. Все эти поля выводит единственный валидатор прогона, а не литерал
внутри проверки: документ, который пишет «завершено» литералом, не умеет сообщить о
незавершённости.

Источники: паспорт карточки, раздел «Действующий эксперимент P58-PRIMARY-01» и подслучай
«урок строится из фактического ошибочного ответа»; набор заморожен и взят дословно из эталона
первой попытки. Сырые показания — `setup-probe.json`, `train-control.json`, `before.json`,
`arms.json`, `metrics.json`, `raw/run-train.stdout.txt`; расписка — `status.json`.
Первая попытка (`../attempt-0001`) не изменялась ни одним байтом.

## Главное, что надо понять с первого чтения

Отрицательный результат на второй оси — **это настоящий измеренный результат, а не недостаток
набора и не неудача опыта**. Вырожденность второй оси есть **свойство устройства продукта**:
единица, которая учится, физически не читает ту сторону урока, где лежит «вот так
неправильно». Поэтому любой выбор содержимого этой стороны для неё невидим. Опыт ответил на
вопрос карточки полностью; ответ оказался «фактор до этой оси не доходит, и вот почему».
Такой ответ ценнее зелёного числа, полученного подгонкой набора: зелёное число здесь можно
было бы получить, только подменив вопрос.

## Зачем это нужно продукту простыми словами

Машину учат переводу, она отвечает на экзамене и на одной строке отвечает неверно. По этой
ошибке составляют исправляющий урок, где рядом стоят правильный ответ и пример неправильного.
Вопрос: что должно лежать на месте неправильного примера — заготовленная строка корпуса или
настоящий ошибочный ответ самой машины, и меняет ли этот выбор хоть что-нибудь.

## Что меняли

Единственный фактор — источник стороны «отвергнуто» корректирующего урока. Плечо A берёт
заготовленную строку корпуса `[WRONG: missing translation]`. Плечо B берёт фактический
ошибочный ответ той же строки. Всё остальное одинаково: тот же замороженный набор, тот же
правильный ответ, тот же номер пары, тот же способ построения подписи, те же восемь
установочных уроков. Оба плеча зовут настоящий продуктовый сборщик учебных партий
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs` и обучают настоящие продуктовые
единицы из `27.TranslationDomain/TranslationTrainedUnits.cs` их собственным методом обучения.
Копий продуктовой логики в опыте нет вовсе: ничего из нужного в продукте не удалено.

## На чём проверяли

Замороженный набор: восемь учебных строк и восемь экзаменационных, дословно из эталона первой
попытки. Бюджет: установочных уроков {setupLessons} на плечо (восемь учебных пар по три записи
на пару), корректирующих {armA.CorrectiveLessons} на плечо (одна пара по три записи) — это число
взято из фактически поданной партии, а не написано рядом рукой. Плеч три: два по карточке и одно
контрольное для измерителя.

**Равный старт доказан:** после установочных уроков обученное состояние всех трёх плеч
побайтово совпало, поэтому плечи начинали с одного и того же.

**Обучение настоящее, и доказано контролем обучения:** на самих учебных строках обычный
потребитель отвечал верно {trainColdCorrect} из 8 до обучения и {trainAfterCorrect} из 8 после.
Это и есть доказательство, что урок дошёл до памяти и читается обычным путём. Рост точности на
экзамене из ДРУГИХ предложений не требуется и доказательством обучения не является — первое
измерение меня в этом поправило, и я исправил не данные, а свою проверку.

## Что получилось

| Показатель, единица и область | холодная | после установки | плечо A | плечо B | Смысл |
|---|---:|---:|---:|---:|---|
| Пригодных контрпримеров в уроке, из 1 | — | — | {(armA.CounterExampleUsable ? 1 : 0)} | {(armB.CounterExampleUsable ? 1 : 0)} | ось 1: фактор доходит, плечи различны |
| Верных ответов на учебных строках, из 8 | {trainColdCorrect} | {trainAfterCorrect} | — | — | обучение состоялось |
| Верных ответов экзамена, из 8 | {coldCorrect} | {correctAfterSetup} | {armA.PanelCorrectAfter} | {armB.PanelCorrectAfter} | ось 2: плечи равны |
| Обученное состояние изменено уроком | — | — | {(armA.StateChangedByCorrectiveLesson ? "да" : "нет")} | {(armB.StateChangedByCorrectiveLesson ? "да" : "нет")} | урок усвоен в обоих |
| Состояния двух плеч совпадают побайтово | — | — | — | — | {(armA.StateAfterCorrectiveHash == armB.StateAfterCorrectiveHash ? "да — следа фактора нет" : "нет")} |

Выбранная для исправления строка — первая ошибочная по закреплённому порядку: запрос
«{wrongRow.Source}», эталон «{wrongRow.Gold}», фактический ответ машины «{wrongRow.Answer}».

**Ось первая, невырожденная — содержание урока.** В плече A сборщик положил в сторону
«отвергнуто» текст «{armA.LessonRejectedText}», то есть **тот же самый правильный ответ**:
урок предъявляет правильный ответ как пример неправильного, и контрпримера в нём нет вовсе.
В плече B там стоит «{armB.LessonRejectedText}» — настоящий ошибочный ответ машины. Пригодных
контрпримеров ноль против одного. Гипотеза карточки на этой оси подтверждена.

Почему плечо A вырождается, видно в коде: строка корпуса начинается со скобки, поэтому явный
отвергнутый ответ из неё не извлекается; дальше тип отказа «{armA.LessonRejectedType}»
сверяется со списком признаков пропуска в `IsOmissionLikeRejectedType`, где есть `omission`,
`missed`, `lost`, `drop`, `marker`, но **слова `missing` нет** — «missing» не равно «missed».
Не найдя признака, сборщик возвращает правильный перевод.

**Ось вторая, вырожденная по устройству — ответ обычного потребителя.** Корректирующий урок
состояние МЕНЯЕТ в обоих плечах: правильный ответ запоминается, и экзамен поднимается с
{correctAfterSetup} до {armA.PanelCorrectAfter} из 8. Но изменение у двух плеч **побайтово
одинаково**, и ответы совпадают построчно. Фактор опыта не оставляет в обученном состоянии
никакого следа.

| Строка экзамена | Эталон | Ответ плеча A | Ответ плеча B | Сверка |
|---|---|---|---|---|
{panel}

## Контроли

**Контроль постоянного ответа, и здесь были перепутаны две разные величины.** В прежней
записи на месте предела постоянного ответа стоял наблюдённый холодный счёт — одно число под
двумя именами. Это разные вещи. *Наблюдённый холодный счёт* — сколько необученная модель
ответила верно на самом деле: **{coldCorrect} из {ceiling.PanelRows}**. *Предел постоянного
ответа* — сколько набрал бы наилучший единственный постоянный ответ, который вход не читает
вовсе: **{ceiling.Correct} из {ceiling.PanelRows}**, и этот ответ назван прямо —
«{ceiling.BestConstantAnswer}». Предел посчитан аналитически, без единого вызова модели, по
{ceiling.CandidatesConsidered} кандидатам (все различные ожидаемые ответы панели плюс пустая
строка как стратегия молчания); тот же лучший счёт дают {ceiling.CandidatesTiedAtBest} из них,
потому что все ожидаемые ответы панели различны и любой из них совпадает ровно с одной строкой.

**Что из этого следует для панели экзамена, честно.** Плечи дают на панели
{armA.PanelCorrectAfter} и {armB.PanelCorrectAfter} из {ceiling.PanelRows}, а предел
постоянного ответа равен {ceiling.Correct}. {(beatsCeiling
    ? "Счёт плеч выше предела, значит на панели экзамена есть что доказывать."
    : "Счёт плеч НЕ выше предела, значит на панели экзамена плечи неотличимы от постоянного ответа, и панель экзамена доказательством состоявшегося обучения не является.")}
При прежней записи предела ({coldCorrect} вместо {ceiling.Correct}) выходило, будто плечи
обыграли постоянный ответ; это было следствием подмены величины, а не измерением.

**Чем обучение доказано на самом деле.** Контролем обучения на САМИХ учебных строках:
{trainColdCorrect} из 8 до обучения и {trainAfterCorrect} из 8 после. Этот контроль от панели
экзамена независим, поэтому вывод опыта по первой оси стоит на нём и не рушится.

**Контроль измерителя, и он сработал.** Третье плечо подаёт сторону «отвергнуто» с явной
фразовой пометкой, которая по устройству продукта попадает в сторону «выбрано», а её единица
читает. Его обученное состояние отличается от состояний плеч A и B. Значит измеритель видит
настоящую разницу состояния, когда она есть, и равенство состояний в плечах A и B — свойство
продукта, а не слепота опыта. Без этого контроля вывод второй оси был бы недействителен.

**Отрицательный контроль измерителя отдельным испытанием.** Одинаковый источник стороны
«отвергнуто» всегда даёт одинаковый урок и одинаковое состояние; разный источник даёт разное
содержание урока. Пустой фактический ответ получает внятный отказ — выдумывать его запрещено.
Партия без урока исполнителя тоже получает отказ, а не нулевой показатель.

## Граница вывода

Опыт доказывает: выбор источника стороны «отвергнуто» полностью определяет, есть ли в
корректирующем уроке контрпример вообще, и заготовленная строка корпуса оставляет урок без
контрпримера. Опыт НЕ доказывает улучшения перевода: на оси ответа фактор невидим, поэтому
никакого выигрыша качества здесь нет и быть не может, пока устройство не изменится.

## Находки, переданные владельцу; продуктовый код опытом не менялся

**Первая, узкая — логическая ошибка в списке признаков.**
`27.TranslationDomain/TranslationStructuredBatchBuilder.cs`, метод
`IsOmissionLikeRejectedType`, строки 466–482. Список содержит `omission`, `missed`, `lost`,
`drop`, `marker`, но не содержит `missing`, хотя стандартная строка собственного корпуса —
`[WRONG: missing translation]`. Из-за этого продукт не распознаёт свою же пометку и строит
вырожденный урок. Измеренное основание для переноса — числа этой попытки.

**Вторая, структурная — решение об устройстве, не правка.**
`27.TranslationDomain/TranslationTrainedUnits.cs`, метод `ExecutorUnit.TrainOnExample`,
строки 570–631. Он разбирает только сторону «выбрано»; сторона «отвергнуто» не читается
вовсе. Проверено чтением кода до прогона и подтверждено измерением: состояния плеч побайтово
равны. Единица, которая учится на предпочтениях, но никогда не смотрит на отвергнутую
сторону, по предпочтениям учиться не может в принципе. Это записано как находка; решение
выносится отдельно.

## Как это запускается

Прямой запуск программой в этой среде запрещён, поэтому опыт исполняется тестовым проектом.

```
dotnet build Tests\LlmFromScratch.Tests.csproj -c Debug
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --list-tests
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~P5801CorrectiveLessonCounterExampleArmsTests"
```

Сборка — 0 ошибок; обнаружение — опыт виден. Числа прогона смотрите в файле результатов
прогона: писать их здесь рукой нельзя, иначе отчёт снова начнёт утверждать то, чего не
измерял. Код возврата самого опыта — {receipt.ExitCode}, и он выведен валидатором.

## Отрицательные контроли перенесённых образцов

Рядом с опытом стоят отдельные испытания, которые краснеют на испорченной логике: предел
постоянного ответа обязан равняться {ceiling.Correct}, а не нулю и не наблюдённому холодному
счёту; расчёт предела обязан пользоваться тем же правилом верности, что и панель; расписка
обязана сообщить незавершённость при не состоявшемся обучении, пустой панели, счёте вне
границ панели, нарушенном равном старте и не сработавшем контроле измерителя. Зелёный прогон
без этих контролей доказательством не считается.
""";
    }

    // The negative control of the instrument as a separate test: the same source of the "rejected"
    // side must give the same lesson content and the same state, while a different one must give
    // different content. Without this a green main run would not differ from chance.
    [Fact]
    public void TheSameRejectedSourceAlwaysGivesTheSameLessonAndOnlyTheFactorChangesIt()
    {
        // The log of the control is needed by the control itself and is not written into the evidence of the experiment.
        var log = new List<string>();

        // The panel row and its actual wrong answer are taken from the setup run.
        var probe = NewUnits();
        TrainBatch(probe, BuildSetupBatch("P5801-control-probe"));
        var wrong = RunPanel(probe).First(row => !row.Correct);

        // Two independent runs of arm A on fresh bundles.
        var firstA = RunArm("control-A-1", CorrectiveRejectedSource.PreparedCorpusString,
            wrong.Source, wrong.Gold, wrong.Answer, log);
        var secondA = RunArm("control-A-2", CorrectiveRejectedSource.PreparedCorpusString,
            wrong.Source, wrong.Gold, wrong.Answer, log);

        // The same source must give exactly the same lesson and the same state.
        Assert.Equal(firstA.LessonRejectedText, secondA.LessonRejectedText);
        Assert.Equal(firstA.StateAfterCorrectiveHash, secondA.StateAfterCorrectiveHash);
        Assert.Equal(firstA.CounterExampleUsable, secondA.CounterExampleUsable);

        // Two independent runs of arm B.
        var firstB = RunArm("control-B-1", CorrectiveRejectedSource.ActualWrongOutput,
            wrong.Source, wrong.Gold, wrong.Answer, log);
        var secondB = RunArm("control-B-2", CorrectiveRejectedSource.ActualWrongOutput,
            wrong.Source, wrong.Gold, wrong.Answer, log);

        // Here too the same source must give the same lesson.
        Assert.Equal(firstB.LessonRejectedText, secondB.LessonRejectedText);
        Assert.Equal(firstB.StateAfterCorrectiveHash, secondB.StateAfterCorrectiveHash);

        // And a different source must give DIFFERENT lesson content: this is what makes the measurement
        // sensitive to the factor and not to the order of launch.
        Assert.NotEqual(firstA.LessonRejectedText, firstB.LessonRejectedText);
        Assert.NotEqual(firstA.CounterExampleUsable, firstB.CounterExampleUsable);

        // It is forbidden to invent the actual wrong answer: an empty value is a refusal.
        var refused = CorrectiveLessonCounterExampleArms.BuildRejectedSide(
            CorrectiveRejectedSource.ActualWrongOutput, "   ");

        // The refusal is mandatory, and its reason is named by its own code.
        Assert.False(refused.IsSuccess);
        Assert.Equal("ACTUAL_WRONG_OUTPUT_REQUIRED", refused.ErrorCode);

        // A measurement on a batch without an executor lesson must refuse and not return zero.
        var emptyBatch = new TranslationLearningBatch("empty", TranslationMachine.DomainTag, [], []);
        var emptyMeasure = CorrectiveLessonCounterExampleArms.MeasureCounterExample(emptyBatch, Direction);

        // The refusal of the measurement is named by its own code and not passed off as a zero metric.
        Assert.False(emptyMeasure.IsSuccess);
        Assert.Equal("EMPTY_BATCH", emptyMeasure.ErrorCode);
    }

    // ==================================================================================
    // NEGATIVE CONTROLS OF THE TWO TRANSFERRED SAMPLES: the computation of the limit of the constant
    // answer and the validator of the receipt. Without them a green run would not differ from a run with
    // the former defects: a substituted quantity and a completion written into the receipt as a literal.
    // ==================================================================================

    // PreparedArm assembles an arm with GIVEN readings. It is needed because a corrupted
    // trained state or a score outside the bounds of the panel cannot be obtained by a real run:
    // the validator must refuse on such readings too, and they can be obtained only by preparation.
    private static ArmResult PreparedArm(
        string armName,
        string stateAfterSetup,
        string stateAfterCorrective,
        bool counterExampleUsable,
        int panelCorrectAfter)
        => new(
            ArmName: armName,
            RejectedSource: "подготовлено для отрицательного контроля",
            RejectedSideText: "—",
            CounterExampleUsable: counterExampleUsable,
            LessonChosenText: "правильный ответ",
            LessonRejectedText: counterExampleUsable ? "ошибочный ответ" : "правильный ответ",
            LessonRejectedType: "—",
            StateAfterSetupHash: stateAfterSetup,
            StateAfterCorrectiveHash: stateAfterCorrective,
            StateChangedByCorrectiveLesson: stateAfterSetup != stateAfterCorrective,
            CorrectiveLessons: 3,
            PanelCorrectAfter: panelCorrectAfter,
            PanelAfter: []);

    // HealthyArms gives three arms with healthy readings: an equal start in all three, in arms A and B
    // the same state after the lesson, in the control arm a different one. This is the very case
    // that the published attempt observed.
    private static (ArmResult A, ArmResult B, ArmResult Control) HealthyArms()
    {
        // One and the same starting point in all three arms.
        const string Setup = "СОСТОЯНИЕ-ПОСЛЕ-УСТАНОВКИ";

        // After the corrective lesson arms A and B arrive at one and the same state.
        const string AfterArms = "СОСТОЯНИЕ-ПОСЛЕ-УРОКА-ПЛЕЧИ-A-И-B";

        // The control arm must arrive at ANOTHER state: this is the control of the instrument.
        const string AfterControl = "СОСТОЯНИЕ-ПОСЛЕ-УРОКА-КОНТРОЛЬНОЕ-ПЛЕЧО";

        // The panel score is taken the same as in the observation: one right answer out of eight.
        return (
            PreparedArm("A", Setup, AfterArms, counterExampleUsable: false, panelCorrectAfter: 1),
            PreparedArm("B", Setup, AfterArms, counterExampleUsable: true, panelCorrectAfter: 1),
            PreparedArm("C", Setup, AfterControl, counterExampleUsable: true, panelCorrectAfter: 1));
    }

    // AssertReceiptRefused: the receipt must report incompleteness by all its fields
    // coherently and name the reason in human words. Coherence matters: a field
    // lagging behind the list of reasons would bring back exactly the former defect.
    private static void AssertReceiptRefused(ExperimentReceipt receipt, params string[] expectedFragments)
    {
        // A corrupted run cannot be recognised as valid.
        Assert.False(receipt.Valid, "валидатор признал испорченный прогон действительным");

        // The execution state must report incompleteness and not "COMPLETED".
        Assert.Equal("INCOMPLETE_EXPERIMENT_INVARIANT_VIOLATED", receipt.ExecutionStatus);

        // The validity of the training cannot stay valid.
        Assert.Equal("INVALID_EXPERIMENT_INVARIANT_VIOLATED", receipt.LearningValidity);

        // With an invalid run the hypothesis stays open and is not supported.
        Assert.Equal("OPEN_EXPERIMENT_INVARIANT_VIOLATED", receipt.HypothesisStatus);

        // The return code must become non-zero.
        Assert.NotEqual(0, receipt.ExitCode);

        // The list of problems must be non-empty: a refusal without a reason is unreadable.
        Assert.NotEmpty(receipt.Problems);

        // The reasons are joined into one string only to search for the named human words.
        var joined = string.Join(" | ", receipt.Problems);

        // Each expected reason must be present in the text of the refusal.
        foreach (var fragment in expectedFragments)
            Assert.Contains(fragment, joined, StringComparison.Ordinal);
    }

    // THE TRANSFERRED COMPUTATION, CONTROL ONE. On a panel of eight DISTINCT expected answers
    // the limit of the constant answer equals exactly one: any single constant answer
    // matches exactly one row, while the empty string matches none.
    [Fact]
    public void ConstantAnswerCeilingIsOneBecauseEveryExpectedPanelAnswerIsDistinct()
    {
        // The panel and its expected answers are taken from the frozen set of the experiment.
        var panel = ExamRows();

        // The basis of the expectation is named directly: all eight expected answers are distinct.
        Assert.Equal(panel.Length, panel.Select(row => row.Gold).Distinct(StringComparer.Ordinal).Count());

        // The computation of the limit by the transferred sample.
        var ceiling = ComputeConstantAnswerCeiling();

        // The limit equals one, and the denominator equals the size of the panel.
        Assert.Equal(1, ceiling.Correct);
        Assert.Equal(panel.Length, ceiling.PanelRows);

        // The best constant answer is named, and it really is one of the expected answers of the panel.
        Assert.Contains(ceiling.BestConstantAnswer, panel.Select(row => row.Gold));

        // There are exactly this many candidates: the distinct expected answers plus the empty string.
        Assert.Equal(panel.Length + 1, ceiling.CandidatesConsidered);

        // The same best score is given by all the expected answers but not by the empty string.
        Assert.Equal(panel.Length, ceiling.CandidatesTiedAtBest);
    }

    // THE TRANSFERRED COMPUTATION, CONTROL TWO. This is a direct control of the former defect: the limit is not zero
    // and does not equal the observed cold score. If anyone substitutes the cold score into the limit field
    // again, this control will turn red.
    [Fact]
    public void ConstantAnswerCeilingIsNotZeroAndIsNotTheObservedColdPanelCount()
    {
        // The computed quantity.
        var ceiling = ComputeConstantAnswerCeiling();

        // The observed quantity is taken by a real run of untrained units.
        var coldCorrect = RunPanel(NewUnits()).Count(row => row.Correct);

        // The limit is not zero: zero would mean that a constant answer can guess nothing.
        Assert.NotEqual(0, ceiling.Correct);

        // And the limit does not equal the observed cold score: these are two different quantities.
        Assert.NotEqual(coldCorrect, ceiling.Correct);

        // Named numerically too: the cold score is zero, the limit is one.
        Assert.Equal(0, coldCorrect);
        Assert.Equal(1, ceiling.Correct);
    }

    // THE TRANSFERRED COMPUTATION, CONTROL THREE. The limit is a computation and not an observation: it depends neither on
    // how trained the units are nor on a repeated launch, and it makes not a single model call.
    [Fact]
    public void ConstantAnswerCeilingIsAnalyticalAndStableAcrossRepeatedComputation()
    {
        // Two independent computations must match in all the fields.
        var first = ComputeConstantAnswerCeiling();
        var second = ComputeConstantAnswerCeiling();

        // The records are compared whole: a divergence of any field would make the limit unreliable.
        Assert.Equal(first, second);

        // The training of the bundle does not affect the limit at all: it is computed from the expected answers of the panel.
        var trained = NewUnits();
        TrainBatch(trained, BuildSetupBatch("P5801-ceiling-independence"));
        Assert.Equal(first, ComputeConstantAnswerCeiling());
    }

    // THE TRANSFERRED COMPUTATION, CONTROL FOUR. The limit computation and the scoring of the panel must judge
    // by one and the same rule. This is checked by an observable consequence: the rule does not distinguish
    // letter case, so the best constant answer in another case gives the very same score.
    [Fact]
    public void ConstantAnswerCeilingUsesTheSameCorrectnessRuleAsThePanelScoring()
    {
        // The panel and the limit.
        var panel = ExamRows();
        var ceiling = ComputeConstantAnswerCeiling();

        // The rule of the experiment does not distinguish letter case; this is checked directly on the rule itself.
        Assert.True(AnswerIsCorrect(panel[0].Gold.ToUpperInvariant(), panel[0].Gold));

        // So the same constant answer in another case guesses as many panel rows
        // as the limit counted: the computation and the scoring of the panel use one yardstick.
        var upperCased = panel.Count(row => AnswerIsCorrect(ceiling.BestConstantAnswer.ToUpperInvariant(), row.Gold));
        Assert.Equal(ceiling.Correct, upperCased);

        // And an answer known to be absent from the panel guesses nothing.
        Assert.Equal(0, panel.Count(row => AnswerIsCorrect("этого ответа в панели нет", row.Gold)));
    }

    // THE TRANSFERRED VALIDATOR, THE POSITIVE CONTROL. On healthy readings the receipt gives the same
    // values as the published attempt: completed, the training is valid, the hypothesis is
    // supported on the named metric, the return code is zero, there are no problems.
    [Fact]
    public void ReceiptReportsCompletedOnHealthyMeasurements()
    {
        // Healthy arms and the real computation of the limit.
        var (armA, armB, armControl) = HealthyArms();

        // The receipt is derived by the validator.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            ComputeConstantAnswerCeiling(), armA, armB, armControl);

        // All the fields must match the observation of the published attempt.
        Assert.True(receipt.Valid);
        Assert.Equal("COMPLETED", receipt.ExecutionStatus);
        Assert.Equal("VALID_FOR_NAMED_UNIT", receipt.LearningValidity);
        Assert.Equal("SUPPORTED_FOR_NAMED_METRIC", receipt.HypothesisStatus);
        Assert.Equal(0, receipt.ExitCode);
        Assert.Empty(receipt.Problems);
    }

    // THE TRANSFERRED VALIDATOR, CONTROL ONE. Training that did not take place must make the run
    // invalid, and it is judged by the training control and not by the exam panel.
    [Fact]
    public void ReceiptReportsIncompleteWhenTrainingDidNotHappen()
    {
        // Healthy arms: only the training control is corrupted.
        var (armA, armB, armControl) = HealthyArms();

        // After training there are no more right answers than before: there was no training.
        var receipt = DecideReceipt(
            trainColdCorrect: 8, trainAfterCorrect: 8, coldCorrect: 0,
            ComputeConstantAnswerCeiling(), armA, armB, armControl);

        // The receipt must refuse and name the reason.
        AssertReceiptRefused(receipt, "обучение не состоялось", "до обучения верных 8", "после обучения 8");
    }

    // THE TRANSFERRED VALIDATOR, CONTROL TWO. An empty panel means that there was nothing to measure.
    [Fact]
    public void ReceiptReportsIncompleteWhenTheExamPanelIsEmpty()
    {
        // Healthy arms, but the denominator of the panel is zero.
        var (armA, armB, armControl) = HealthyArms();

        // A limit with an empty panel: the score is zero, the rows are zero.
        var emptyPanelCeiling = new ConstantAnswerCeilingResult(
            Correct: 0, PanelRows: 0, BestConstantAnswer: string.Empty,
            CandidatesConsidered: 1, CandidatesTiedAtBest: 1);

        // The receipt must refuse: a zero panel is never a measurement.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            emptyPanelCeiling, armA, armB, armControl);

        // The reason is named in human words.
        AssertReceiptRefused(receipt, "панель экзамена пуста");
    }

    // THE TRANSFERRED VALIDATOR, CONTROL THREE. A limit computation that gave no candidate must
    // stop the run and not be recorded as zero.
    [Fact]
    public void ReceiptReportsIncompleteWhenTheCeilingComputationGaveNoCandidate()
    {
        // Healthy arms, only the computation of the limit is corrupted.
        var (armA, armB, armControl) = HealthyArms();

        // Not a single candidate and a negative best score: this is exactly what an uncomputed limit looks like.
        var noCandidateCeiling = new ConstantAnswerCeilingResult(
            Correct: -1, PanelRows: 8, BestConstantAnswer: string.Empty,
            CandidatesConsidered: 0, CandidatesTiedAtBest: 0);

        // The receipt must refuse.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            noCandidateCeiling, armA, armB, armControl);

        // Both the absence of a candidate and the score going outside the bounds of the panel are named.
        AssertReceiptRefused(receipt,
            "расчёт предела постоянного ответа не дал кандидата",
            "«предел постоянного ответа»: верных -1 вне диапазона");
    }

    // THE TRANSFERRED VALIDATOR, CONTROL FOUR. A count of right answers outside the bounds of the panel is a corruption
    // of the count or of the denominator and not an observation.
    [Fact]
    public void ReceiptReportsIncompleteWhenACorrectCountIsOutsideThePanelRange()
    {
        // Arm B receives a score greater than the size of the panel.
        var (armA, _, armControl) = HealthyArms();
        var brokenB = PreparedArm("B", armA.StateAfterSetupHash, armA.StateAfterCorrectiveHash,
            counterExampleUsable: true, panelCorrectAfter: 9);

        // The receipt must refuse and name the arm.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            ComputeConstantAnswerCeiling(), armA, brokenB, armControl);

        // The reason names the arm, the number and the bounds.
        AssertReceiptRefused(receipt, "«плечо B»: верных 9 вне диапазона от 0 до 8");
    }

    // THE TRANSFERRED VALIDATOR, CONTROL FIVE. A violated equal start makes the comparison of the arms
    // invalid: the arms began from different points.
    [Fact]
    public void ReceiptReportsIncompleteWhenTheEqualStartIsBroken()
    {
        // Arm B starts from another state.
        var (armA, _, armControl) = HealthyArms();
        var driftedB = PreparedArm("B", "ДРУГОЙ-СТАРТ", armA.StateAfterCorrectiveHash,
            counterExampleUsable: true, panelCorrectAfter: 1);

        // The receipt must refuse.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            ComputeConstantAnswerCeiling(), armA, driftedB, armControl);

        // The reason is named directly.
        AssertReceiptRefused(receipt, "равный старт нарушен", "плеч A и B");
    }

    // THE TRANSFERRED VALIDATOR, CONTROL SIX. A control of the instrument that did not work must
    // stop the run: without it the equality of the states of arms A and B is indistinguishable from blindness of the experiment.
    [Fact]
    public void ReceiptReportsIncompleteWhenTheInstrumentControlDidNotFire()
    {
        // The control arm arrives at the same state as arm A: the instrument is blind.
        var (armA, armB, _) = HealthyArms();
        var blindControl = PreparedArm("C", armA.StateAfterSetupHash, armA.StateAfterCorrectiveHash,
            counterExampleUsable: true, panelCorrectAfter: 1);

        // The receipt must refuse.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            ComputeConstantAnswerCeiling(), armA, armB, blindControl);

        // The reason is named in human words.
        AssertReceiptRefused(receipt,
            "контроль измерителя не сработал",
            "состояние контрольного плеча совпало с состоянием плеча A");
    }

    // THE TRANSFERRED VALIDATOR, CONTROL SEVEN. The state of the hypothesis is derived from the FIRST AXIS and not
    // assigned by a literal: with an inverted result of the first axis the receipt must say
    // "not supported" while remaining a valid run.
    [Fact]
    public void ReceiptHypothesisStatusIsDerivedFromTheFirstAxisAndNotFixed()
    {
        // An inverted first axis: arm A has a counterexample and arm B lacks one.
        var (healthyA, healthyB, armControl) = HealthyArms();
        var flippedA = PreparedArm("A", healthyA.StateAfterSetupHash, healthyA.StateAfterCorrectiveHash,
            counterExampleUsable: true, panelCorrectAfter: 1);
        var flippedB = PreparedArm("B", healthyB.StateAfterSetupHash, healthyB.StateAfterCorrectiveHash,
            counterExampleUsable: false, panelCorrectAfter: 1);

        // The receipt is derived by the same validator.
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            ComputeConstantAnswerCeiling(), flippedA, flippedB, armControl);

        // The run is valid: a lack of support for the hypothesis is a lawful outcome of the experiment and not a breakage.
        Assert.True(receipt.Valid);
        Assert.Equal("COMPLETED", receipt.ExecutionStatus);
        Assert.Equal(0, receipt.ExitCode);
        Assert.Empty(receipt.Problems);

        // But the state of the hypothesis must change following the first axis.
        Assert.Equal("NOT_SUPPORTED_FOR_NAMED_METRIC", receipt.HypothesisStatus);
    }

    // THE TRANSFERRED VALIDATOR, CONTROL EIGHT, THE MOST IMPORTANT OF THEM. The receipt DOCUMENT itself
    // must report incompleteness when the validator has found a problem.
    //
    // Why the defect could not be caught without this control. On healthy data the literal
    // "COMPLETED" and the validator's output give one and the same thing, so a healthy green run
    // is the same both with the validator and with the literals. They can diverge only on a corrupted
    // receipt, and it is exactly this case that is checked here. If anyone brings the three literals back
    // into the assembly of the document without touching the validator, exactly this check will turn red.
    [Fact]
    public void StatusDocumentReportsIncompleteWhenTheValidatorFoundAProblem()
    {
        // Healthy arms and the real computation of the limit: only the training control is corrupted.
        var (armA, armB, armControl) = HealthyArms();
        var ceiling = ComputeConstantAnswerCeiling();

        // An invalid receipt: after training there are no more right answers than before.
        var broken = DecideReceipt(
            trainColdCorrect: 8, trainAfterCorrect: 8, coldCorrect: 0,
            ceiling, armA, armB, armControl);

        // The validator had to refuse; otherwise what is being checked is not what was intended.
        Assert.False(broken.Valid);

        // The document is assembled by THE SAME method by which the experiment's run writes it.
        var json = JsonSerializer.Serialize(
            ComposeStatusPayload(broken, ceiling, coldCorrect: 0, armA, armB, armControl),
            ReadableJson());

        // The document is read back: what is checked is what would really get into the file.
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // The execution state must report incompleteness.
        Assert.Equal("INCOMPLETE_EXPERIMENT_INVARIANT_VIOLATED",
            root.GetProperty("execution_status").GetString());

        // The validity of the training and the state of the hypothesis must follow the refusal.
        Assert.Equal("INVALID_EXPERIMENT_INVARIANT_VIOLATED",
            root.GetProperty("learning_validity").GetString());
        Assert.Equal("OPEN_EXPERIMENT_INVARIANT_VIOLATED",
            root.GetProperty("hypothesis_status").GetString());

        // The return code must become non-zero.
        Assert.NotEqual(0, root.GetProperty("exit_code").GetInt32());

        // And the list of problems must name the reason in human words.
        Assert.NotEqual(0, root.GetProperty("problems").GetArrayLength());
        Assert.Contains("обучение не состоялось", root.GetProperty("problems")[0].GetString());
    }

    // THE TRANSFERRED VALIDATOR, CONTROL NINE, a positive control of the same document.
    // On healthy readings the document must carry exactly the same values as the published
    // attempt, and both quantities, the observed cold score and the limit of the constant answer,
    // must stand in it separately and not coincide.
    [Fact]
    public void StatusDocumentCarriesCompletedAndBothQuantitiesSeparatelyOnHealthyMeasurements()
    {
        // Healthy arms, the real computation of the limit, an observed cold score of zero.
        var (armA, armB, armControl) = HealthyArms();
        var ceiling = ComputeConstantAnswerCeiling();
        var receipt = DecideReceipt(
            trainColdCorrect: 0, trainAfterCorrect: 8, coldCorrect: 0,
            ceiling, armA, armB, armControl);

        // The document is assembled by the same method as in the experiment's run.
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(
            ComposeStatusPayload(receipt, ceiling, coldCorrect: 0, armA, armB, armControl),
            ReadableJson()));
        var root = document.RootElement;

        // The same values as in the published attempt: completed, the code is zero, there are no problems.
        Assert.Equal("COMPLETED", root.GetProperty("execution_status").GetString());
        Assert.Equal("VALID_FOR_NAMED_UNIT", root.GetProperty("learning_validity").GetString());
        Assert.Equal("SUPPORTED_FOR_NAMED_METRIC", root.GetProperty("hypothesis_status").GetString());
        Assert.Equal(0, root.GetProperty("exit_code").GetInt32());
        Assert.Equal(0, root.GetProperty("problems").GetArrayLength());

        // THE TWO QUANTITIES STAND SEPARATELY, and this is the main requirement of the repair.
        var ceilingInDocument = root.GetProperty("constant_answer_ceiling").GetInt32();
        var coldInDocument = root.GetProperty("observed_cold_panel_correct").GetInt32();

        // The limit equals one, the cold score equals zero, and they are NOT equal to each other.
        Assert.Equal(1, ceilingInDocument);
        Assert.Equal(0, coldInDocument);
        Assert.NotEqual(coldInDocument, ceilingInDocument);

        // The denominator of the limit is recorded independently and equals the size of the panel.
        Assert.Equal(ExamRows().Length, root.GetProperty("constant_answer_ceiling_denominator").GetInt32());

        // And the document honestly says that the score of the arms did not exceed the limit.
        Assert.False(root.GetProperty("exam_panel_beats_constant_answer_ceiling").GetBoolean());
    }
}
