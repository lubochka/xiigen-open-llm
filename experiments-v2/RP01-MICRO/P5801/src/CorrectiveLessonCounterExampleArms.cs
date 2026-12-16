// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The second attempt of the fifty-eighth experiment: "did the feedback become a lesson or only
// a note about the state", the subcase "the lesson is built from the actual wrong answer",
// the check profile English→Russian.
//
// Why a second attempt. The first declared the hypothesis unconfirmed and itself explained
// the reason: from the prepared string of the corpus the product builder builds a DEGENERATE lesson,
// the very same right translation gets into the "rejected" side as into the
// "chosen" side. The arms turned out to be equal, and the measurement degenerated. This attempt makes the comparison
// non-degenerate on the axis where the factor really reaches, and separately proves
// why it does not reach the axis of the answer at all.
//
// What is NOT copied here. Nothing of the product is copied, because nothing that is needed
// is removed from the product: both the builder of training batches
// (27.TranslationDomain/TranslationStructuredBatchBuilder.cs) and the trained units
// (27.TranslationDomain/TranslationTrainedUnits.cs) exist and are called as the real ones.
// This file is only the measuring harness of the experiment: it assembles the arms through the product
// builder and computes one reading that is not and must not be in the product,
// the usability of the counterexample in a lesson.
//
// The product code, the first attempt, the cards of the experiments and the index of the experiments are not
// changed by this file by a single byte.
namespace P5801CorrectiveLessonCounterExample;

// The envelope of the result is taken from the assembly in which the contracts of the translation
// area are declared: the project has thirteen different declarations of this envelope, and they are not interchangeable.
using AgentInfrastructure;

// The contracts of the pair, the batch and the trained units are taken real, the product ones.
using TranslationDomain;

// CorrectiveRejectedSource names where the arm takes the "rejected" side
// of the corrective lesson from. This is the only factor of the experiment.
public enum CorrectiveRejectedSource
{
    // Arm A: the prepared string of the corpus. Exactly it gives a degenerate lesson.
    PreparedCorpusString,

    // Arm B: the actual wrong answer that the machine gave to this same request.
    ActualWrongOutput,

    // The control of the meter: the "rejected" side carries an explicit phrase note. Such a
    // note by the design of the product gets into the "CHOSEN" side of the lesson, and the trained
    // unit reads it, so the trained state MUST change. This arm is needed not
    // for a conclusion about the feedback but to prove: the meter sees a real difference
    // of the state when there is one, and so the equality of the states in arms A and B is a property
    // of the product and not a blindness of the meter.
    PhraseMarkerInstrumentControl
}

// CounterExampleVerdict is the reading of the axis "the content of the lesson" over one training row.
public sealed record CounterExampleVerdict(
    // The text that got into the "chosen" side of the lesson of the executor.
    string ChosenText,
    // The text that got into the "rejected" side of the lesson of the executor.
    string RejectedText,
    // The type of the refusal that the builder derived from the text of the "rejected" side.
    string RejectedType,
    // The main reading: whether the counterexample differs from the right answer. If not,
    // the lesson does not contain a counterexample at all, and there is nothing to train on a preference.
    bool CounterExampleIsUsable);

// CorrectiveLessonCounterExampleArms assembles the arms of the experiment and computes the usability of the counterexample.
public static class CorrectiveLessonCounterExampleArms
{
    // The string of the corpus for the "rejected" side, verbatim from the reference of the first attempt.
    public const string PreparedCorpusRejectedLine = "[WRONG: missing translation]";

    // The phrase note of the control of the meter. The form of the record is taken from the product parser
    // of notes: an opening bracket, the word PHRASE, a colon, the source, an arrow, the target.
    public const string InstrumentControlPhraseMarker = "[PHRASE: the window => окно]";

    // BuildRejectedSide composes the text of the "rejected" side for the chosen arm.
    public static OperationResult<string> BuildRejectedSide(
        CorrectiveRejectedSource source,
        string actualWrongOutput)
    {
        // Arm A does not look at the actual answer at all: it takes the ready string of the corpus.
        if (source == CorrectiveRejectedSource.PreparedCorpusString)
            return OperationResult<string>.Ok(PreparedCorpusRejectedLine);

        // The control of the meter adds a phrase note to the same ready string so that
        // exactly one added note tells it from arm A.
        if (source == CorrectiveRejectedSource.PhraseMarkerInstrumentControl)
            return OperationResult<string>.Ok(
                $"{InstrumentControlPhraseMarker} {PreparedCorpusRejectedLine}");

        // Arm B must receive a real wrong answer. Inventing one is forbidden:
        // an empty value is a refusal and not a reason to substitute something similar.
        if (string.IsNullOrWhiteSpace(actualWrongOutput))
            return OperationResult<string>.Fail(
                "Фактический ошибочный ответ не передан; выдумывать его запрещено.",
                "ACTUAL_WRONG_OUTPUT_REQUIRED");

        // The real wrong answer and the same note of the reason: the note is the same in both
        // arms, so exactly the presence of a text before it tells the arms apart.
        return OperationResult<string>.Ok($"{actualWrongOutput} {PreparedCorpusRejectedLine}");
    }

    // BuildCorrectiveBatch assembles a corrective lesson by the real product builder.
    public static OperationResult<TranslationLearningBatch> BuildCorrectiveBatch(
        string batchId,
        string sourceText,
        string goldTranslation,
        string rejectedSideText)
    {
        // A batch without a name is not addressable, and the product builder will refuse for the same reason.
        if (string.IsNullOrWhiteSpace(batchId))
            return OperationResult<TranslationLearningBatch>.Fail(
                "Имя учебной партии обязательно.", "BATCH_ID_REQUIRED");

        // Without a request and without a right answer a corrective lesson does not exist.
        if (string.IsNullOrWhiteSpace(sourceText) || string.IsNullOrWhiteSpace(goldTranslation))
            return OperationResult<TranslationLearningBatch>.Fail(
                "Корректирующему уроку нужны и запрос, и правильный перевод.",
                "SOURCE_AND_GOLD_REQUIRED");

        // The pair is assembled in the form that the product builder requires: the direction
        // English→Russian, the state of the check "ready for training", there are no check errors.
        var pair = new TranslationTrainReadyPair(
            Id: $"{batchId}-pair",
            Source: "simulation",
            Direction: "EN_RU",
            PairFamily: "feedback_correction",
            Prompt: "Переведи",
            ASide: sourceText,
            Chosen: goldTranslation,
            Rejected: rejectedSideText,
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            // This pair has no verified tense note, and this is an honest absence:
            // the subcase is about the feedback and not about the tense of a verb.
            VerifiedRuleTags: []);

        // The assembly is done by the real product builder; the experiment has no copy of these steps.
        try
        {
            // The mode of the signature is structural: the number of the pair does not get into the working key, so
            // the signature is assembled identically in both arms.
            var batch = TranslationStructuredBatchBuilder.BuildGeneralBatch(
                batchId,
                [pair],
                heldOut: false,
                signatureMode: TranslationSignatureMode.Structural);

            // The ready batch is given to the calling arm.
            return OperationResult<TranslationLearningBatch>.Ok(batch);
        }
        catch (InvalidOperationException failure)
        {
            // A refusal of the product builder is kept with its own text: it is itself
            // an observation of the experiment and not a reason to replace the data.
            return OperationResult<TranslationLearningBatch>.Fail(
                failure.Message, "PRODUCT_BUILDER_REFUSED");
        }
    }

    // MeasureCounterExample computes the axis "the content of the lesson": whether the lesson of the executor has
    // a usable counterexample, that is, whether the "rejected" side differs from the right answer.
    public static OperationResult<CounterExampleVerdict> MeasureCounterExample(
        TranslationLearningBatch batch,
        TranslationDirection direction)
    {
        // A batch without lessons has nothing to measure.
        if (batch is null || batch.Examples.Count == 0)
            return OperationResult<CounterExampleVerdict>.Fail(
                "В партии нет уроков.", "EMPTY_BATCH");

        // Exactly the lesson of the executor is needed: it carries the text of the translation on both sides.
        var unitId = TranslationUnitIds.ExecutorFor(direction);

        // The lesson of the executor is looked for by the name of its unit.
        var lesson = batch.Examples.FirstOrDefault(example =>
            string.Equals(example.UnitId, unitId, StringComparison.Ordinal));

        // The absence of a lesson of the executor is a real refusal of the measurement and not a zero reading.
        if (lesson is null)
            return OperationResult<CounterExampleVerdict>.Fail(
                $"В партии нет урока единицы '{unitId}'.", "EXECUTOR_LESSON_MISSING");

        // The texts of both sides are read from the lines of the lesson itself by the same parse by which
        // the trained unit reads them.
        var chosen = ReadTranslationText(lesson.ChosenOutputJson);
        var rejected = ReadTranslationText(lesson.RejectedOutputJson);

        // A counterexample is usable only when it DIFFERS from the right answer. Equality
        // means that the lesson presents the right answer as a "bad" one, and there is nothing to teach.
        var usable = !string.Equals(chosen, rejected, StringComparison.OrdinalIgnoreCase);

        // The reading is returned as a whole, together with both texts and the type of the refusal.
        return OperationResult<CounterExampleVerdict>.Ok(new CounterExampleVerdict(
            ChosenText: chosen,
            RejectedText: rejected,
            RejectedType: lesson.RejectedType,
            CounterExampleIsUsable: usable));
    }

    // ReadTranslationText obtains the text of the translation from the line of a lesson of one side.
    private static string ReadTranslationText(string? outputJson)
    {
        // An empty side carries no text.
        if (string.IsNullOrWhiteSpace(outputJson))
            return string.Empty;

        // The parse goes the same way in which the product unit reads its lessons.
        try
        {
            // The field of the text of the translation is called "Text" on both sides of the lesson of the executor.
            using var document = System.Text.Json.JsonDocument.Parse(outputJson);

            // The absence of the text field means an empty text and not a parse error.
            return document.RootElement.TryGetProperty("Text", out var text)
                ? text.GetString() ?? string.Empty
                : string.Empty;
        }
        catch (System.Text.Json.JsonException)
        {
            // An unreadable line of a lesson gives an empty text; the reason is visible in the evidence itself.
            return string.Empty;
        }
    }
}
