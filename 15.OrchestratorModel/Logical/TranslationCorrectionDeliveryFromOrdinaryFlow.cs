// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;         // OperationResult<T>: the result envelope of this project.
using TranslationDomain;           // TranslationMachine, the output receipt, the intake.

// The agent algorithms project is opened ONLY through an alias. The operation result
// envelope is declared thirteen times in the solution, once per assembly, and they are not
// interchangeable: a direct "using" of both assemblies would give an ambiguous envelope type,
// not a shared type. Here the envelope is taken from the common infrastructure, as in all neighbouring
// files of this project, while the ordinary flow record and the answer examiner go through the alias.
using Aa = AgentAlgorithms;        // PreprocessedLearningData, InternalResultExaminer.

// This file is a PRODUCT CALLER: it is itself the "ordinary call" of the training correction delivery.
//
// What was broken, in human terms. The ordinary request flow already assembles a training pair:
// the internal answer actually produced on one side and the verified external answer on
// the other (22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs, class
// ExternalAiResultAdapter, method Adapt). On the other hand, the translation assembly has
// the intake of this correction (27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs),
// and behind it the existing adapter and the existing training receiver. But between the record
// of the ordinary flow and the intake there was NOT A SINGLE product caller: the intake
// was called only by test files. As long as there is no such caller, a correcting answer
// does not become a lesson on any ordinary request.
//
// What was broken as the SECOND layer and is being repaired here. When a caller appeared, it named
// the topic and the direction by free arguments and passed them to the intake as is. The topic
// is part of the address of the unit's exact memory, so a foreign topic led the lesson into a foreign cell:
// the delivery returned SUCCESS, while reading in the original topic gave the former wrong
// answer. The owner's observation of 14 November 2026 verbatim: with the topic "other" the delivery was
// accepted, the answer in the topic "general" remained "Анна не открыла дверь" (Anna did not open the door).
//
// What this file does now.
//   1. Accepts the RECEIPT of the shown output and takes from it the request, the shown answer,
//      the topic, the direction and the recipient's address. It no longer has any topic and direction
//      arguments of its own, so there is physically nothing to name a foreign topic with.
//   2. Makes a REAL decision of the answer examiner in this same call: the product
//      examiner judges exactly the shown answer by the named markers of the correct
//      answer. Previously the reason for the correction arrived as a ready string from the calling
//      side, and for the eighth row of the experiment it contained the negation "не" (not), whereas
//      what was actually lost is the OBJECT. Now the reason is built from what the examiner
//      really did not find.
//   3. Unpacks the ordinary flow record into simple values and hands them to the intake.
//
// Why this caller lives exactly here. The model orchestrator project already references
// BOTH assemblies, the agent algorithms one and the translation one, so the junction is written
// here and NOT A SINGLE new dependency between assemblies appears. The prohibition on linking
// the translation assembly with the agent algorithms assembly stays in force and is not violated:
// the translation assembly still knows nothing about the ordinary flow record and the answer
// examiner, and this calling side explicitly unpacks the record into simple values.
//
// Deliberate boundaries of this file.
//   * There is NO address admission logic of its own here. The receipt address comparison stands in the
//     intake; there must not be a second place of truth about one rule. This file only
//     unpacks the record into fields and returns the intake's refusal as is.
//   * There is NO global router and NO automatic teacher here. The decision
//     "deliver" and the named markers of the correct answer come from whoever knows
//     the request; this file does not guess them.
//   * There is NO memory of its own here: the write goes by the intake through the existing adapter into
//     the existing training receiver of the translation machine.
//   * There is NO check of the receipt's AUTHENTICITY and NO protection against a concurrent repeat here:
//     this is a separate contract under design, and this slice does not start it.
//
// Grounds: the work row "a correcting answer becomes a lesson of the translator" (internal
// number R34-FB, item Q22 in the file docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments/01-registry.md, anchor work-r34-fb), the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 106-feedback-and-transition-memory-plan-2026-10-30.md, sections q22-delivery and R34-FB,
// and line 2 of the owner's repair queue for 15 November 2026.

// TranslationCorrectionDeliveryFromOrdinaryFlow is the ordinary call that delivers a training correction
// from an ordinary flow record to the assigned translation unit.
public sealed class TranslationCorrectionDeliveryFromOrdinaryFlow
{
    // RecordRequiredErrorCode: there is no ordinary flow record at all, nothing to unpack.
    public const string RecordRequiredErrorCode = "ORDINARY_FLOW_RECORD_REQUIRED";

    // IssuedReceiptRequiredErrorCode: there is no receipt of the shown output, that is, there is nowhere
    // to take the lesson address and the shown answer from.
    public const string IssuedReceiptRequiredErrorCode = "ORDINARY_FLOW_ISSUED_RECEIPT_REQUIRED";

    // RequiredMarkersRequiredErrorCode: the meaning markers of the correct answer are not
    // named, so the examiner has nothing to judge the shown answer by.
    public const string RequiredMarkersRequiredErrorCode = "ORDINARY_FLOW_REQUIRED_MARKERS_REQUIRED";

    // ExaminerRefusedErrorCode: the product answer examiner was unable to reach a decision.
    public const string ExaminerRefusedErrorCode = "ORDINARY_FLOW_EXAMINER_REFUSED";

    // NeedsNoCorrectionErrorCode: the examiner did NOT find missing markers in the shown
    // answer, that is, there is nothing to correct and no lesson comes out of this.
    public const string NeedsNoCorrectionErrorCode = "ORDINARY_FLOW_SHOWN_ANSWER_NEEDS_NO_CORRECTION";

    // AllRequiredMarkersThreshold: the threshold "ALL named markers are mandatory". This is
    // the product examiner's own argument, not an edit of how it is built: with the default
    // threshold an answer with half of the markers found would pass as good, and
    // the lost object would remain unnoticed.
    private const double AllRequiredMarkersThreshold = 1.0;

    // _intake: the product intake of the translation assembly. It has no state of its own,
    // so it is created once and reused.
    private readonly TranslationOrdinaryFlowCorrectionIntake _intake = new();

    // _examiner: the product answer examiner from the agent algorithms assembly. It has no
    // state of its own either.
    private readonly Aa.InternalResultExaminer _examiner = new();

    // DeliverAsync accepts the receipt of the shown output and the ordinary flow record AS IT
    // IS, makes the examiner's decision, unpacks the record into simple values and
    // hands them to the intake of the translation assembly.
    public async Task<OperationResult<TranslationOrdinaryFlowDeliveryOutcome>> DeliverAsync(
        // machine — the translation machine that owns the designated trainable unit.
        TranslationMachine machine,
        // issuedReceipt — the record of the original issuance: shown answer, request, topic,
        // direction, the receiver address captured at issuance and the receiver version.
        TranslationIssuedAnswerReceipt issuedReceipt,
        // record: the ordinary flow record assembled by the training pair producer.
        Aa.PreprocessedLearningData record,
        // lessonId — the stable lesson identifier from the caller.
        string lessonId,
        // requiredMeaningMarkers: the named meaning markers of the correct answer by
        // which the examiner judges the shown answer. For the eighth row of the experiment these are
        // the negation AND the object: the negation alone is not enough, because it is also present in
        // the wrong answer.
        IReadOnlyList<string> requiredMeaningMarkers,
        // ct — the cancellation token, passed further on unchanged.
        CancellationToken ct = default)
    {
        // Without a receipt the lesson address would have to be named by an argument: this is exactly what is being repaired.
        if (issuedReceipt is null)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                "Квитанция показанной выдачи обязательна для доставки учебной правки.",
                IssuedReceiptRequiredErrorCode);

        // Without the record itself there is nothing to unpack.
        if (record is null)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                "Запись обычного потока обязательна для доставки учебной правки.",
                RecordRequiredErrorCode);

        // Without the named markers of the correct answer the examiner has nothing to judge the answer by.
        if (requiredMeaningMarkers is null || requiredMeaningMarkers.Count == 0)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Для записи '{lessonId}' не названы смысловые признаки правильного ответа: " +
                "решение проверяющего вынести нечем.",
                RequiredMarkersRequiredErrorCode);

        // The examiner's REAL decision is made here, in this same call, and judges
        // exactly the ACTUALLY shown answer by the named markers.
        var examination = _examiner.Examine(
            originalRequest: issuedReceipt.OriginalRequest,
            internalResponse: issuedReceipt.ShownAnswer,
            requiredPredicates: [.. requiredMeaningMarkers],
            arbiterConstraints: [],
            confidenceThreshold: AllRequiredMarkersThreshold);

        // The examiner's refusal is returned to the calling side in its own words. The envelope of its
        // assembly is not turned into the envelope of this assembly: they are not interchangeable, so
        // the reason is carried over as text, and the refusal code is set to our own.
        if (!examination.IsSuccess)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Проверяющий ответа не вынес решения по записи '{lessonId}': " +
                $"{examination.ErrorMessage} (его код отказа '{examination.ErrorCode}').",
                ExaminerRefusedErrorCode);

        // The examiner's decision is read in substance: whether external help is needed and exactly which
        // named markers are missing from the shown answer.
        var decision = examination.Value!;
        // If there are no missing markers, there is nothing to correct: the lesson would be a lie that
        // the shown answer is wrong.
        if (!decision.NeedsExternalAi || decision.MissingPredicates.Length == 0)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Проверяющий ответа не нашёл недостающих признаков в показанном ответе " +
                $"'{issuedReceipt.ShownAnswer}' записи '{lessonId}': исправлять нечего, " +
                "записи не делалось.",
                NeedsNoCorrectionErrorCode);

        // The provenance of the correction is built FROM THE DECISION of the examiner: it names exactly the
        // markers that the examiner did not find. The reason no longer arrives as a ready string from the calling
        // side, so it cannot contain a marker that is
        // in fact present in the answer.
        var provenance =
            "Проверяющий ответа продукта: в показанном ответе не найдены названные признаки: " +
            $"{string.Join(", ", decision.MissingPredicates)}; " +
            $"найдены: {(decision.PresentPredicates.Length == 0 ? "ни один" : string.Join(", ", decision.PresentPredicates))}.";

        // The record is unpacked into simple values by name. The rejected side is
        // the field of the internal answer actually produced, NOT the adapted text: the
        // adapted text holds the already corrected answer with a prefix, and teaching it
        // as wrong would mean recording a lesson with false provenance.
        return await _intake.AcceptAsync(
            machine,
            // The receipt is handed over whole: from it the intake takes the entire lesson address.
            issuedReceipt: issuedReceipt,
            // The record's domain is handed over as is: its suitability is judged by the intake.
            learningDomain: record.Domain,
            // The record's request is handed over ONLY for comparison with the receipt's request.
            recordOriginalRequest: record.OriginalRequest,
            // The rejected side is the internal answer ACTUALLY produced, verbatim.
            issuedInternalAnswer: record.InternalAttempt,
            // The accepted side is the external verified answer, verbatim, without the prefix.
            verifiedExternalAnswer: record.ExternalAnswer,
            // The signal kind is handed over as is: its suitability is judged by the intake.
            signalType: record.SignalType,
            // The lesson identifier comes from the calling side.
            lessonId: lessonId,
            // The provenance is the product examiner's decision made above.
            verificationProvenance: provenance,
            ct);
    }
}
