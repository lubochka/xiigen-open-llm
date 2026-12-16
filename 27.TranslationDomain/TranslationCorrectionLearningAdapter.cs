// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

// This file delivers a VERIFIED correction to an existing translation unit.
//
// What was broken, in plain terms. When arbiters verify an external answer and accept it,
// the product constructs a training pair from it: the accepted side and rejected side
// (22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs, line 232). That pair is then
// RETURNED to the caller as data, and that is all. The designated trainable translation
// unit did not receive it, so the correcting answer never became a lesson: the model did not
// change its answer, however many corrections it received.
//
// What this file does. It converts one verified correction into one lesson in the shape
// read by the EXISTING training recipient, then passes it to the EXISTING receiver for
// batch training on structured translation-machine examples
// (TranslationMachine.TrainStructuredBatchAsync). There is no new translation memory here.
//
// Deliberate boundaries of this file.
//   * This is NOT a general feedback mechanism. It delivers a pair to ONE named translation
//     unit and knows nothing about other domains or other forms of feedback.
//   * There is NO global router and NO automatic teacher here. Binding
//     a user request to a domain recipient belongs to another owner, and
//     this file does not create it: the caller decides to deliver.
//   * There is NO separate memory, vocabulary, or store here: every write goes
//     through the designated unit's existing training receiver.
//   * There is NO dependency on the agent-algorithms assembly here. The operation-result
//     envelope is declared in thirteen assemblies in this solution, one per assembly, and they are not
//     interchangeable. This adapter therefore accepts simple values and a direction
//     enum rather than another assembly's record: the caller performs conversion explicitly.
//   * Redelivery of one lesson identifier remains an EXPLICITLY OPEN assumption:
//     the recipient's contract for rewriting one identifier has not yet been specified, and
//     silently merging by text instead of identifier is forbidden. Idempotency
//     is not a property established by the previous experiment.
//
// Basis: docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 106-feedback-and-transition-memory-plan-2026-10-30.md, section R34-FB.

// TranslationVerifiedCorrection is one verified correction of a translation unit's
// answer. It is the adapter input: everything needed to turn a refusal into a real lesson.
public sealed record TranslationVerifiedCorrection(
    // LessonId is the stable lesson identifier. The caller supplies it, and
    // it remains unchanged when the same correction is delivered again.
    string LessonId,
    // Direction is the translation direction, identifying exactly which unit learns.
    TranslationDirection Direction,
    // TopicDomain is the query topic. It forms part of the unit's exact-memory address, so it
    // comes from the request and is never guessed.
    string TopicDomain,
    // SourceText is the user's original request in the source language.
    string SourceText,
    // ActualRejectedAnswer is the answer ACTUALLY delivered and rejected by verification.
    // Neither the untranslated source nor a diagnostic candidate belongs here:
    // the lesson's rejected side must be what the product actually answered.
    string ActualRejectedAnswer,
    // VerifiedCorrectAnswer is the verified correct answer. Without it, there is no correction.
    string VerifiedCorrectAnswer,
    // VerifiedAnswerConfidence is the confidence stated by verification ITSELF. The training
    // recipient currently does not read this field, so it does not claim execution
    // confidence; substituting a constant from the previous experiment's training fixture
    // is forbidden.
    double VerifiedAnswerConfidence,
    // VerificationProvenance describes verification provenance in human terms: who
    // rejected the answer and for what stated reason.
    string VerificationProvenance);

// TranslationCorrectionLearningAdapter is a bounded adapter from a verified
// correction to a training batch for the designated translation unit.
public sealed class TranslationCorrectionLearningAdapter
{
    // CorrectionRequiredErrorCode: no correction exists at all.
    public const string CorrectionRequiredErrorCode = "CORRECTION_REQUIRED";

    // LessonIdRequiredErrorCode: the lesson lacks a stable identifier.
    public const string LessonIdRequiredErrorCode = "CORRECTION_LESSON_ID_REQUIRED";

    // SourceTextRequiredErrorCode: no original request means no lesson address.
    public const string SourceTextRequiredErrorCode = "CORRECTION_SOURCE_TEXT_REQUIRED";

    // WithoutVerifiedAnswerErrorCode: verification refusal WITHOUT verified correct
    // text. This is an incomplete correction and produces no lesson.
    public const string WithoutVerifiedAnswerErrorCode = "CORRECTION_WITHOUT_VERIFIED_ANSWER";

    // RejectedAnswerRequiredErrorCode: the actually delivered rejected answer is not specified.
    public const string RejectedAnswerRequiredErrorCode = "CORRECTION_REJECTED_ANSWER_REQUIRED";

    // ProvenanceRequiredErrorCode: verification provenance is not specified.
    public const string ProvenanceRequiredErrorCode = "VERIFICATION_PROVENANCE_REQUIRED";

    // RejectedEqualsVerifiedErrorCode: the rejected side equals the verified correct side,
    // so there is nothing to correct and no lesson can be formed.
    public const string RejectedEqualsVerifiedErrorCode = "REJECTED_EQUALS_VERIFIED_ANSWER";

    // RejectedAnswerSubstitutedBySourceErrorCode: the untranslated source replaces
    // the delivered answer. This exact substitution appeared in the previous experiment's training
    // builder, and the training recipient does not read that side at all. Accepting it silently
    // would therefore record a lesson with false provenance.
    public const string RejectedAnswerSubstitutedBySourceErrorCode = "REJECTED_ANSWER_SUBSTITUTED_BY_SOURCE";

    // UnknownReceiverErrorCode: this machine has no training recipient with the specified
    // unit identifier. The batch receiver silently skips such a row and declares
    // the batch successful, so recipient existence is checked BEFORE writing.
    public const string UnknownReceiverErrorCode = "UNKNOWN_LEARNING_RECEIVER";

    // LessonNotAppliedErrorCode: the batch was accepted, but the designated unit is not among
    // those promoted: the lesson did not reach its recipient.
    public const string LessonNotAppliedErrorCode = "CORRECTION_LESSON_NOT_APPLIED";

    // VerifiedCorrectionSourceId is the stable source name for this adapter's training
    // rows. It enters trained-row identities in the state snapshot, so saved
    // state shows that the lesson came from a verified correction.
    public const string VerifiedCorrectionSourceId = "VERIFIED-CORRECTION";

    // RejectedTypeCategory is the short name for the rejected side's refusal category.
    private const string RejectedTypeCategory = "verified_external_correction";

    // LessonJson configures training-text serialization. Enums are written as names exactly
    // as the training recipient reads them; otherwise its parsing would refuse them.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // BuildLesson constructs ONE lesson from a verified correction and writes NOTHING.
    // All admission checks happen here, before any write to unit memory.
    public OperationResult<TranslationLearningExample> BuildLesson(TranslationVerifiedCorrection correction)
    {
        // Without the correction itself, there is nothing to construct.
        if (correction is null)
            return OperationResult<TranslationLearningExample>.Fail(
                "Подтверждённая коррекция обязательна.", CorrectionRequiredErrorCode);

        // Without a stable identifier, the lesson cannot be recognized or delivered again.
        if (string.IsNullOrWhiteSpace(correction.LessonId))
            return OperationResult<TranslationLearningExample>.Fail(
                "У подтверждённой коррекции нет устойчивого опознавателя урока.", LessonIdRequiredErrorCode);

        // Without the original request, the lesson has no address: both exact memory and
        // the structural signature are built from it.
        if (string.IsNullOrWhiteSpace(correction.SourceText))
            return OperationResult<TranslationLearningExample>.Fail(
                "У подтверждённой коррекции нет исходного запроса.", SourceTextRequiredErrorCode);

        // Verification refusal alone, WITHOUT verified correct text, creates no lesson. It is
        // an incomplete correction, not a negative lesson.
        if (string.IsNullOrWhiteSpace(correction.VerifiedCorrectAnswer))
            return OperationResult<TranslationLearningExample>.Fail(
                $"Коррекция '{correction.LessonId}' не несёт проверенного правильного ответа: " +
                "это незавершённая коррекция, и урока из неё нет.",
                WithoutVerifiedAnswerErrorCode);

        // The rejected side must be specified: without it, lesson provenance is unknown.
        if (string.IsNullOrWhiteSpace(correction.ActualRejectedAnswer))
            return OperationResult<TranslationLearningExample>.Fail(
                $"Коррекция '{correction.LessonId}' не называет фактически выданного отвергнутого ответа.",
                RejectedAnswerRequiredErrorCode);

        // Verification provenance must be specified; otherwise the lesson cannot be distinguished from
        // an unverified edit.
        if (string.IsNullOrWhiteSpace(correction.VerificationProvenance))
            return OperationResult<TranslationLearningExample>.Fail(
                $"Коррекция '{correction.LessonId}' не называет происхождения проверки.",
                ProvenanceRequiredErrorCode);

        // First kind of substitution: the rejected side matches the verified correct side.
        // There is nothing to correct, and a lesson here would falsely claim provenance.
        if (TextsMatch(correction.ActualRejectedAnswer, correction.VerifiedCorrectAnswer))
            return OperationResult<TranslationLearningExample>.Fail(
                $"В коррекции '{correction.LessonId}' отвергнутый ответ совпадает с проверенным " +
                "правильным: исправлять нечего, и урока из этого нет.",
                RejectedEqualsVerifiedErrorCode);

        // Second kind of substitution: the untranslated source replaces the delivered answer.
        if (TextsMatch(correction.ActualRejectedAnswer, correction.SourceText))
            return OperationResult<TranslationLearningExample>.Fail(
                $"В коррекции '{correction.LessonId}' на месте отвергнутого ответа стоит непереведённый " +
                "источник, а не действительно выданный ответ.",
                RejectedAnswerSubstitutedBySourceErrorCode);

        // Obtain the structural signature from the EXISTING product parser of the same
        // text: reading will look for the lesson at this address.
        var sequence = new TranslationSemanticTokenizer()
            .Tokenize(correction.SourceText, SourceLanguageOf(correction.Direction));

        // Lesson input in the shape parsed by the training recipient.
        var input = new ExecutorInput(
            correction.SourceText,
            SourceLanguageOf(correction.Direction),
            correction.TopicDomain);

        // The lesson's accepted side: the verified correct answer and verification's OWN confidence.
        // The correction carries no word or phrase mappings, and none may be invented.
        var chosen = new ExecutorOutput(
            correction.VerifiedCorrectAnswer,
            correction.VerifiedAnswerConfidence,
            null,
            null);

        // The lesson's rejected side: the answer ACTUALLY delivered, verbatim. Confidence
        // is zero here because the rejected answer has no stated number and the training
        // recipient does not read this field at all; inventing a number for a neat record is forbidden.
        var rejected = new ExecutorOutput(correction.ActualRejectedAnswer, 0.0, null, null);

        return OperationResult<TranslationLearningExample>.Ok(new TranslationLearningExample(
            // The lesson identifier comes from the caller and is not rewritten.
            ExampleId: correction.LessonId,
            // The lesson recipient is the executor unit for the named direction.
            UnitId: TranslationUnitIds.ExecutorFor(correction.Direction),
            // The flow is the same one in which this unit answers requests.
            FlowId: TranslationRoutingFlow.FlowId,
            // Input, accepted side, and rejected side as text, as read by the recipient.
            InputJson: JsonSerializer.Serialize(input, LessonJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, LessonJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, LessonJson),
            // The refusal category carries both a short name and human-readable verification provenance:
            // the saved lesson shows who rejected the previous answer and why.
            RejectedType: $"{RejectedTypeCategory}: {correction.VerificationProvenance}",
            // The working key is the existing parser's signature, without provenance segments.
            SemanticSignature: sequence.Signature,
            // Training-row source: a verified correction, not a corpus.
            SourceId: VerifiedCorrectionSourceId,
            // The lesson is for training, not held out for measurement.
            HeldOut: false,
            // The correction has no training-pair number: its provenance is answer
            // verification, not a corpus row. The field stays empty rather than receiving a guess.
            PairId: null,
            // The adapter does NOT declare the key shape: the signature came directly from the product
            // parser, and the receiver infers the shape from the data itself. Declaring a version here
            // would assert something about the key that the adapter did not check.
            KeySchemaVersion: null));
    }

    // DeliverAsync delivers a verified correction to the designated unit through its
    // OWN existing receiver for batch training on structured examples.
    public async Task<OperationResult<LearningBatchResult>> DeliverAsync(
        TranslationMachine machine,
        TranslationVerifiedCorrection correction,
        CancellationToken ct = default)
    {
        // Without a translation machine, there is nowhere to deliver the correction.
        if (machine is null)
            return OperationResult<LearningBatchResult>.Fail(
                "Машина перевода обязательна для доставки коррекции.", CorrectionRequiredErrorCode);

        // All correction admission checks occur BEFORE any write to unit memory.
        var lesson = BuildLesson(correction);
        // Return admission refusal unchanged: no writes have occurred.
        if (!lesson.IsSuccess)
            return lesson.MapError<LearningBatchResult>();

        // Recipient existence is ALSO checked before writing. The batch receiver silently skips a row
        // with an unknown recipient and declares the batch successful, so
        // without this check, "delivery" would succeed without training anything.
        if (!machine.HasStructuredTrainerFor(lesson.Value!.UnitId))
            return OperationResult<LearningBatchResult>.Fail(
                $"У этой машины перевода нет получателя обучения '{lesson.Value.UnitId}', поэтому " +
                $"коррекция '{correction.LessonId}' не доставлена: записи не делалось.",
                UnknownReceiverErrorCode);

        // A batch containing exactly one training row: the adapter delivers one correction.
        var batch = new TranslationLearningBatch(
            BatchId: $"{VerifiedCorrectionSourceId}-{correction.LessonId}",
            DomainTag: TranslationMachine.DomainTag,
            Examples: [lesson.Value],
            SourceIds: [VerifiedCorrectionSourceId]);

        // Write ONLY through the translation machine's existing training receiver.
        var trained = await machine.TrainStructuredBatchAsync(batch, ct);
        // Return receiver refusal to the caller with its own code, without rewriting it.
        if (!trained.IsSuccess)
            return trained;

        // Final factual check: the designated unit must appear among
        // those promoted. An accepted batch without a promoted unit means the lesson did not reach
        // its recipient, and such delivery must not be called successful.
        if (!trained.Value!.PromotedUnitIds.Contains(lesson.Value.UnitId, StringComparer.Ordinal))
            return OperationResult<LearningBatchResult>.Fail(
                $"Партия коррекции '{correction.LessonId}' принята, но единица " +
                $"'{lesson.Value.UnitId}' в числе продвинутых не названа: урок до получателя не дошёл.",
                LessonNotAppliedErrorCode);

        return trained;
    }

    // TextsMatch compares two texts as human answers: ignoring surrounding whitespace and
    // case. This comparison is ONLY for substitution admission checks; no silent merging of
    // lessons by text instead of identifier occurs here.
    private static bool TextsMatch(string left, string right)
        => string.Equals(
            (left ?? string.Empty).Trim(),
            (right ?? string.Empty).Trim(),
            StringComparison.OrdinalIgnoreCase);

    // SourceLanguageOf names the source language of the given direction using a two-letter code.
    // The selection lists enum values explicitly rather than parsing enum names: a name is
    // human-readable text and must not determine product behavior.
    private static string SourceLanguageOf(TranslationDirection direction)
        => direction switch
        {
            // Russian source.
            TranslationDirection.RU_EN => "ru",
            // English source.
            TranslationDirection.EN_RU => "en",
            // Hebrew source.
            TranslationDirection.HE_EN => "he",
            // English source for Hebrew.
            TranslationDirection.EN_HE => "en",
            // Spanish source.
            TranslationDirection.ES_EN => "es",
            // English source for Spanish.
            TranslationDirection.EN_ES => "en",
            // An unknown direction supplies no source language: guessing here would
            // misrepresent the data and give the parser the wrong language.
            _ => string.Empty
        };
}
