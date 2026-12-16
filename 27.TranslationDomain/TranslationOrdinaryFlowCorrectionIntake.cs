// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

// This file is the product INTAKE POINT for a training correction that arrived from the ordinary flow.
//
// What was broken, in human terms. The ordinary flow already assembles a training pair from
// the internal answer that was actually issued and the verified external answer
// (22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs, class ExternalAiResultAdapter,
// method Adapt). But the assembled record is simply RETURNED to the caller — and that is all.
// The translation unit never received it. On the other side stood the confirmed-correction
// adapter (TranslationCorrectionLearningAdapter), which can carry one correction through to
// the existing training receiver, but in the live product nobody called it: only the check
// files called it. Between the two finished halves there was no joint, and so not one
// correcting answer ever became a lesson of the translator.
//
// What was broken in the SECOND layer and is repaired here. Once the joint appeared, the topic
// and direction were named by the caller as free arguments, and nobody cross-checked them. The
// topic is part of the address of the unit's exact memory: a lesson is laid down by it and looked
// up by it on reading. So a caller that named a FOREIGN non-empty topic received SUCCESS,
// the lesson went into a foreign cell, and reading in the original topic returned the previous
// wrong answer. The owner's observation of 14 November 2026, verbatim: with the topic "other" the
// delivery returned success, while the answer in the topic "general" stayed "Анна не открыла дверь" (Anna did not open the door).
//
// What this file does now. It accepts the RECEIPT of the shown issuance — a record of what
// the product actually showed the user — and takes the topic, the direction, the request and
// the shown answer FROM IT, not from the caller's arguments. Before any write into the memory
// it cross-checks the lesson address captured at issuance against the address composed from the
// topic and direction named in the receipt. On a divergence a named failure is returned whose
// text carries BOTH addresses, and no memory is changed at all.
//
// The deliberate boundaries of this file.
//   * The input is PLAIN values plus a receipt of its own assembly, not a foreign record. The
//     agent-algorithms assembly and this translation assembly do not reference each other, and
//     no such reference appears here: the operation-result envelope is declared thirteen times
//     in the decision, one per assembly, and those envelopes are not interchangeable. Splitting
//     the ordinary-flow record into plain values is done by the caller explicitly.
//   * There is NO global router here and NO automatic teacher: the decision
//     to "deliver" is taken by the caller.
//   * There is NO large contract for the AUTHENTICITY of the receipt here and NO protection
//     against a concurrent replay. The cross-check below proves the CONSISTENCY of the parts of
//     one receipt, not its provenance: a caller that forges both halves of the address
//     consistently is not detected by this cross-check. A server-side immutable catalogue of
//     issued and verification records, key leasing before training and concurrent identical
//     requests remain a contract still being designed, and this slice does not begin it.
//   * Repeated delivery of one lesson identifier stays an EXPLICITLY OPEN assumption:
//     the receiver's contract for writing one identifier twice has not been named yet.
//
// Grounds: the work row "a correcting answer becomes a lesson of the translator" (internal
// number R34-FB, item Q22 in the file docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments/01-registry.md, anchor work-r34-fb), the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 106-feedback-and-transition-memory-plan-2026-10-30.md, sections q22-delivery and R34-FB,
// and row 2 of the owner's repair queue of 15 November 2026 (the file
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/2026-11-15/
// repair-plan.md).

// TranslationIssuedAnswerReceipt — THE RECORD OF THE ORIGINAL ISSUANCE: exactly what the product
// showed the user and at which address that answer was obtained.
//
// Why this record is needed, in human terms. The lesson address is not only the trainable unit
// but also the request topic: the unit's exact memory is addressed by the pair "topic and source text".
// While the topic was named by the caller, a lesson could be laid down in the wrong place, and
// reading did not find it there. This record fixes five facts of one issuance together, so that
// the confirmation point takes them from there and not from arguments.
//
// The record must be assembled by the PRODUCT through its own FromOrdinaryIssuance capture: it
// reads only the ordinary answer's own metrics. The record keeps its public constructor, because
// the authenticity of the receipt is not part of this slice; the consistency cross-check of its
// parts stands at the intake point.
public sealed record TranslationIssuedAnswerReceipt(
    // OriginalRequest — the user's request verbatim, exactly as it was asked.
    string OriginalRequest,
    // ShownAnswer — the answer ACTUALLY shown to the user, verbatim.
    string ShownAnswer,
    // TopicDomain — the topic in which the request was asked and the answer shown. The topic is
    // part of the address of the unit's exact memory, so it is part of the address, not a remark.
    string TopicDomain,
    // Direction — the translation direction the answer was issued with, that is, which exact
    // unit answered and which one will learn.
    TranslationDirection Direction,
    // IssuedLessonAddress — the address of the lesson cell CAPTURED at issuance: receiver and
    // topic together. It is kept as a separate field instead of being computed from the fields
    // above, and that is exactly why substituting a single topic becomes a visible divergence.
    string IssuedLessonAddress,
    // ReceiverStateVersion — the number of the published state version that served
    // this request. It shows which receiver state the user saw.
    long ReceiverStateVersion)
{
    // IssuanceRequiredErrorCode — there is no ordinary issuance result at all, nothing to capture.
    public const string IssuanceRequiredErrorCode = "RECEIPT_ISSUANCE_REQUIRED";

    // RequestRequiredErrorCode — the user request is empty, that is, the lesson has no address.
    public const string RequestRequiredErrorCode = "RECEIPT_REQUEST_REQUIRED";

    // ShownAnswerRequiredErrorCode — there is no shown answer, so there is nothing to correct.
    public const string ShownAnswerRequiredErrorCode = "RECEIPT_SHOWN_ANSWER_REQUIRED";

    // DirectionMetricMissingErrorCode — the ordinary answer did not name the translation direction,
    // that is, for this issuance it is unknown which unit answered.
    public const string DirectionMetricMissingErrorCode = "RECEIPT_DIRECTION_METRIC_MISSING";

    // TopicMetricMissingErrorCode — the ordinary answer did not name the request topic, that is,
    // half of the memory address is unknown for this issuance.
    public const string TopicMetricMissingErrorCode = "RECEIPT_TOPIC_METRIC_MISSING";

    // StateVersionMetricMissingErrorCode — the ordinary answer did not name the state version
    // that served it.
    public const string StateVersionMetricMissingErrorCode = "RECEIPT_STATE_VERSION_METRIC_MISSING";

    // DirectionMetricKey — the name of the ordinary answer's metric in which the flow reports
    // the chosen translation direction. The word is verbatim the one the routing flow itself
    // uses to label that metric.
    public const string DirectionMetricKey = "direction";

    // TopicMetricKey — the name of the ordinary answer's metric in which the flow reports the
    // request topic that served this issuance.
    public const string TopicMetricKey = "topic_domain";

    // FromOrdinaryIssuance captures a receipt from the result of the product's ORDINARY answer.
    // All five facts are taken from the product's own metrics and from its human-readable
    // answer field; not one of them arrives as an argument from the caller.
    public static OperationResult<TranslationIssuedAnswerReceipt> FromOrdinaryIssuance(
        // userRequest — the user request that caused this issuance.
        string userRequest,
        // issuedResult — the result of the product's ordinary answer together with its own metrics.
        LogicalOrchestratorResult issuedResult)
    {
        // Without an ordinary issuance result there is nothing to capture a receipt from.
        if (issuedResult is null)
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                "Результат обычной выдачи обязателен для снятия квитанции.",
                IssuanceRequiredErrorCode);

        // Without the user request the lesson would have no address: both the exact memory and
        // the structural signature are built from it.
        if (string.IsNullOrWhiteSpace(userRequest))
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                "Запрос пользователя обязателен для квитанции показанной выдачи.",
                RequestRequiredErrorCode);

        // The shown answer is taken from the result's human-readable field: that is exactly what
        // the user saw, and exactly that becomes the rejected side of the lesson.
        var shownAnswer = issuedResult.FinalHumanResult;
        // Without a shown answer there is nothing to correct and no rejected side exists.
        if (string.IsNullOrWhiteSpace(shownAnswer))
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                "Обычная выдача не показала ответа, поэтому исправлять нечего.",
                ShownAnswerRequiredErrorCode);

        // The ordinary answer's metrics are read once: there is no second read.
        var metrics = issuedResult.FlowResult?.Metrics;
        // Without the metrics neither the direction, nor the topic, nor the state version is known.
        if (metrics is null)
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                "Обычная выдача не несёт показаний, поэтому адрес выдачи неизвестен.",
                DirectionMetricMissingErrorCode);

        // The direction is named by the product itself through its metric, not by the caller.
        if (!metrics.TryGetValue(DirectionMetricKey, out var directionText) ||
            !Enum.TryParse<TranslationDirection>(directionText, ignoreCase: false, out var direction) ||
            // Cross-checking back by name protects against a numeric value in the metric: the
            // enumeration name must match verbatim, otherwise the direction is not recognized.
            !string.Equals(direction.ToString(), directionText, StringComparison.Ordinal))
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                $"Обычная выдача не назвала направления перевода в показании " +
                $"'{DirectionMetricKey}', поэтому получатель урока по ней неизвестен.",
                DirectionMetricMissingErrorCode);

        // The topic is named by the product itself through its metric: it is half of the address.
        if (!metrics.TryGetValue(TopicMetricKey, out var topicDomain) ||
            string.IsNullOrWhiteSpace(topicDomain))
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                $"Обычная выдача не назвала темы запроса в показании '{TopicMetricKey}', " +
                "поэтому половина адреса памяти по ней неизвестна.",
                TopicMetricMissingErrorCode);

        // The state version is named by the product itself through its request metric.
        if (!metrics.TryGetValue(TranslationMachine.StateVersionMetricKey, out var versionText) ||
            !long.TryParse(
                versionText,
                System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,
                out var stateVersion))
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                $"Обычная выдача не назвала версии состояния в показании " +
                $"'{TranslationMachine.StateVersionMetricKey}'.",
                StateVersionMetricMissingErrorCode);

        // The lesson cell address is composed by the PRODUCT once, here, from the issuance metrics.
        var issuedAddress = ComposeLessonAddress(direction, topicDomain);

        // The receipt is assembled: all five facts came from the product's own metrics.
        return OperationResult<TranslationIssuedAnswerReceipt>.Ok(
            new TranslationIssuedAnswerReceipt(
                OriginalRequest: userRequest,
                ShownAnswer: shownAnswer,
                TopicDomain: topicDomain,
                Direction: direction,
                IssuedLessonAddress: issuedAddress,
                ReceiverStateVersion: stateVersion));
    }

    // ComposeLessonAddress names the lesson cell address in human text: receiver
    // and topic together. The topic is canonicalized by THE SAME product rule
    // that addresses the unit's exact memory, so "General" and "general" give one
    // address and no divergence arises from a different spelling.
    internal static string ComposeLessonAddress(TranslationDirection direction, string? topicDomain)
        // The receiver comes from the product rule for unit names, the topic from the address rule.
        => $"{TranslationUnitIds.ExecutorFor(direction)}@" +
            $"{TranslationExactSourceKey.NormalizeTopicDomain(topicDomain)}";
}

// TranslationOrdinaryFlowDeliveryOutcome — the outcome of delivering a training correction from
// the ordinary flow. Besides the training batch result it names the ADDRESS at which the lesson
// was written and the RECORDED reason for the correction, so that both a human and a check can
// see where exactly the lesson went and why the answer was rejected.
public sealed record TranslationOrdinaryFlowDeliveryOutcome(
    // Batch — the training batch outcome of the designated unit, as the receiver returned it.
    LearningBatchResult Batch,
    // IssuedLessonAddress — the lesson cell address captured at issuance and used for the
    // write: receiver and topic together.
    string IssuedLessonAddress,
    // RecordedVerificationProvenance — the provenance of the correction in human words,
    // written into the lesson: who rejected the answer and for which named reason.
    string RecordedVerificationProvenance);

// TranslationOrdinaryFlowCorrectionIntake — the intake point for an ordinary-flow training
// correction for the designated translation unit.
public sealed class TranslationOrdinaryFlowCorrectionIntake
{
    // MachineRequiredErrorCode — no translation machine was named, so there is nowhere to deliver.
    public const string MachineRequiredErrorCode = "FEEDBACK_MACHINE_REQUIRED";

    // IssuedReceiptRequiredErrorCode — there is no receipt of the shown issuance, that is, the
    // lesson address could only come from the caller's arguments. That is exactly how a lesson
    // used to go to a foreign address, so without a receipt there is no delivery.
    public const string IssuedReceiptRequiredErrorCode = "FEEDBACK_ISSUED_RECEIPT_REQUIRED";

    // ReceiptAddressMismatchErrorCode — the address captured at issuance did not match the
    // address composed from the topic and direction named in the receipt. That is precisely
    // a substitution of the lesson address: the topic or the receiver in the receipt is not the
    // one the answer was actually shown under.
    public const string ReceiptAddressMismatchErrorCode =
        "FEEDBACK_RECEIPT_ADDRESS_IS_NOT_THE_ISSUED_ADDRESS";

    // ReceiptForeignReceiverErrorCode — the state version in the receipt is newer than the
    // current version of this machine, that is, this receiver never served such an issuance.
    public const string ReceiptForeignReceiverErrorCode = "FEEDBACK_RECEIPT_IS_NOT_FROM_THIS_RECEIVER";

    // ReceiptRequestMismatchErrorCode — the request in the receipt is not the one the training
    // record was assembled from: the receipt of one issuance is attached to the check of another.
    public const string ReceiptRequestMismatchErrorCode =
        "FEEDBACK_RECEIPT_REQUEST_IS_NOT_THE_RECORD_REQUEST";

    // ReceiptAnswerMismatchErrorCode — the rejected side of the record is not equal to the answer
    // actually shown in the receipt, so the lesson would teach something else than was issued.
    public const string ReceiptAnswerMismatchErrorCode =
        "FEEDBACK_RECEIPT_ANSWER_IS_NOT_THE_ISSUED_ANSWER";

    // ArbiterRejectionSignalErrorCode — the signal type says the external answer was rejected
    // by the arbiter. That is a warning record, not an eligible training pair: its good
    // side is the text of the rejection reason, and teaching the translator with it would write
    // a lesson with false content.
    public const string ArbiterRejectionSignalErrorCode = "FEEDBACK_SIGNAL_IS_ARBITER_REJECTION";

    // NotALearningPairSignalErrorCode — the signal type is not named an eligible training pair
    // and is not a known arbiter rejection either. An unknown signal type must not be accepted
    // silently: this intake point has verified nothing about such content.
    public const string NotALearningPairSignalErrorCode = "FEEDBACK_SIGNAL_IS_NOT_A_LEARNING_PAIR";

    // ForeignDomainErrorCode — the record's domain is not the translation one, that is, the
    // lesson is addressed to a foreign receiver and does not belong to the translation unit.
    public const string ForeignDomainErrorCode = "FEEDBACK_DOMAIN_IS_NOT_TRANSLATION";

    // WithoutExternalAnswerErrorCode — there is no verified external answer, that is, the lesson
    // has no good side at all.
    public const string WithoutExternalAnswerErrorCode = "FEEDBACK_WITHOUT_EXTERNAL_ANSWER";

    // IssuedAnswerRequiredErrorCode — the internal answer actually issued is empty, that is,
    // the lesson has no rejected side at all.
    public const string IssuedAnswerRequiredErrorCode = "FEEDBACK_ISSUED_ANSWER_REQUIRED";

    // ArbiterRejectedSignalType — the ordinary-flow signal type for an external answer
    // rejected by the arbiter. The word is verbatim the one the ordinary-flow pair producer
    // uses to label the record.
    public const string ArbiterRejectedSignalType = "external_answer_rejected_by_arbiter";

    // LearningPairSignalType — the ordinary-flow signal type for an eligible training pair.
    // The word is verbatim the one the ordinary-flow pair producer uses to label the record.
    public const string LearningPairSignalType = "external_answer_adapted_for_dpo";

    // _delivery — the ALREADY EXISTING confirmed-correction adapter. Every write goes
    // only through it; this intake point has no memory of its own.
    private readonly TranslationCorrectionLearningAdapter _delivery = new();

    // AcceptAsync accepts the receipt of the shown issuance and the plain values of the
    // ordinary-flow record, and delivers the correction to the designated translation unit. It
    // runs all of its admission checks BEFORE calling the adapter, before any write into memory.
    //
    // There are NO LONGER topic and direction arguments here: both are taken from the receipt.
    public async Task<OperationResult<TranslationOrdinaryFlowDeliveryOutcome>> AcceptAsync(
        // machine — the translation machine that owns the designated trainable unit.
        TranslationMachine machine,
        // issuedReceipt — the record of the original issuance: shown answer, request, topic,
        // direction, the receiver address captured at issuance and the receiver version.
        TranslationIssuedAnswerReceipt issuedReceipt,
        // learningDomain — the domain of the ordinary-flow record: who this correction is for.
        string learningDomain,
        // recordOriginalRequest — the request from the ordinary-flow record. It is needed ONLY
        // for cross-checking against the receipt's request; it never becomes the lesson address.
        string recordOriginalRequest,
        // issuedInternalAnswer — the rejected side of the ordinary-flow record. It must
        // match the answer actually shown, taken from the receipt.
        string issuedInternalAnswer,
        // verifiedExternalAnswer — the verified external answer, the good side of the lesson.
        string verifiedExternalAnswer,
        // signalType — the ordinary-flow signal type: an eligible pair or an arbiter rejection.
        string signalType,
        // lessonId — the stable lesson identifier from the caller.
        string lessonId,
        // verificationProvenance — the provenance of the verification in human words.
        string verificationProvenance,
        // ct — the cancellation token, passed further on unchanged.
        CancellationToken ct = default)
    {
        // Without a translation machine there is nowhere to deliver and nobody to ask about the receiver.
        if (machine is null)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                "Машина перевода обязательна для приёма учебной правки.", MachineRequiredErrorCode);

        // Without the receipt of the shown issuance the lesson address would have to come from
        // the caller — and that was the hole through which a lesson went into a foreign topic.
        if (issuedReceipt is null)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Для записи '{lessonId}' не названа квитанция показанной выдачи: адрес урока " +
                "брать неоткуда, записи не делалось.",
                IssuedReceiptRequiredErrorCode);

        // The lesson address is recomposed from the topic and direction named in the receipt and
        // cross-checked against the address CAPTURED at issuance. A divergence means the topic or
        // the receiver in the receipt is not the one the answer was actually shown under.
        var claimedAddress = TranslationIssuedAnswerReceipt.ComposeLessonAddress(
            issuedReceipt.Direction, issuedReceipt.TopicDomain);
        // The failure text carries BOTH addresses, so a human sees the divergence at once.
        if (!string.Equals(claimedAddress, issuedReceipt.IssuedLessonAddress, StringComparison.Ordinal))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Адрес урока записи '{lessonId}' не совпадает с адресом показанной выдачи: " +
                $"при выдаче снят '{issuedReceipt.IssuedLessonAddress}', а доставка называет " +
                $"'{claimedAddress}'. Записи не делалось.",
                ReceiptAddressMismatchErrorCode);

        // The state version in the receipt cannot be newer than the receiver's current version:
        // this machine has not served such an issuance yet, so the receipt is not its own.
        if (issuedReceipt.ReceiverStateVersion > machine.CurrentStateVersion)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Квитанция записи '{lessonId}' называет версию получателя " +
                $"{issuedReceipt.ReceiverStateVersion}, а у этой машины перевода текущая версия " +
                $"{machine.CurrentStateVersion}: такую выдачу этот получатель не обслуживал, " +
                "записи не делалось.",
                ReceiptForeignReceiverErrorCode);

        // The receipt's request and the rejected side are read into non-empty local values
        // ONCE: after that they are compared and go into the lesson without a second read, and
        // an empty value does not pretend to be named text.
        var receiptRequest = issuedReceipt.OriginalRequest ?? string.Empty;
        var receiptShownAnswer = issuedReceipt.ShownAnswer ?? string.Empty;
        var recordRequest = recordOriginalRequest ?? string.Empty;
        var recordRejectedAnswer = issuedInternalAnswer ?? string.Empty;

        // The receipt's request and the record's request must be one request: otherwise the
        // check of one issuance is attached to the receipt of another.
        if (!string.Equals(receiptRequest.Trim(), recordRequest.Trim(), StringComparison.Ordinal))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Запрос квитанции записи '{lessonId}' не тот, по которому собрана учебная " +
                $"запись: в квитанции '{receiptRequest}', в записи " +
                $"'{recordRequest}'. Записи не делалось.",
                ReceiptRequestMismatchErrorCode);

        // The record's rejected side must be THE VERY answer that was shown: otherwise the
        // lesson would mark as wrong a text other than the one the product actually issued.
        if (!string.Equals(
                receiptShownAnswer.Trim(), recordRejectedAnswer.Trim(), StringComparison.Ordinal))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Отвергнутая сторона записи '{lessonId}' не равна фактически показанному " +
                $"ответу: показано '{receiptShownAnswer}', в записи " +
                $"'{recordRejectedAnswer}'. Записи не делалось.",
                ReceiptAnswerMismatchErrorCode);

        // An arbiter rejection is checked before the eligibility of the sides, because for such
        // a record the good side is the text of the rejection reason, not a translation:
        // accepting it, the product would learn a lie.
        if (string.Equals(signalType, ArbiterRejectedSignalType, StringComparison.Ordinal))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Запись '{lessonId}' помечена отказом арбитра, а не пригодной учебной парой: " +
                "урока из неё нет, записи не делалось.",
                ArbiterRejectionSignalErrorCode);

        // Any other signal type than an eligible pair is likewise not accepted: this intake
        // point has verified nothing about its content, and it must not be taught silently.
        if (!string.Equals(signalType, LearningPairSignalType, StringComparison.Ordinal))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Вид сигнала '{signalType}' записи '{lessonId}' не назван пригодной учебной парой: " +
                "записи не делалось.",
                NotALearningPairSignalErrorCode);

        // A foreign domain means a foreign receiver: the translation unit is not the addressee
        // of such a correction, and it must not be delivered here.
        if (!string.Equals(learningDomain, TranslationMachine.DomainTag, StringComparison.Ordinal))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Область '{learningDomain}' записи '{lessonId}' не переводческая " +
                $"('{TranslationMachine.DomainTag}'): записи не делалось.",
                ForeignDomainErrorCode);

        // Without a verified external answer the lesson has no good side at all.
        if (string.IsNullOrWhiteSpace(verifiedExternalAnswer))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Запись '{lessonId}' не несёт внешнего проверенного ответа: записи не делалось.",
                WithoutExternalAnswerErrorCode);

        // Without the answer actually issued the lesson has no rejected side at all.
        if (string.IsNullOrWhiteSpace(issuedInternalAnswer))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Запись '{lessonId}' не называет фактически выданного внутреннего ответа: " +
                "записи не делалось.",
                IssuedAnswerRequiredErrorCode);

        // This intake point does NOT itself check for a rejected side substituted by the
        // untranslated source: that admission check already stands in the adapter, and repeating
        // it here would create a second place of truth about one and the same rule. The value
        // is passed into the adapter as it is, and its failure code is handed to the caller
        // without rewriting.
        var correction = new TranslationVerifiedCorrection(
            // The lesson identifier arrives from the caller and is not rewritten.
            LessonId: lessonId,
            // The direction is taken FROM THE RECEIPT: guessing the receiver is forbidden, and
            // the caller no longer names it.
            Direction: issuedReceipt.Direction,
            // The topic is taken FROM THE RECEIPT: it is half of the unit's exact memory address.
            TopicDomain: issuedReceipt.TopicDomain,
            // The original request is taken FROM THE RECEIPT: it is the lesson address.
            SourceText: receiptRequest,
            // The rejected side is the answer ACTUALLY shown, verbatim.
            ActualRejectedAnswer: recordRejectedAnswer,
            // The good side is the verified external answer, verbatim.
            VerifiedCorrectAnswer: verifiedExternalAnswer,
            // The ordinary-flow record carries no verification confidence number at all, so
            // zero stands here as the absence of a named number. Substituting a constant
            // value from the test harness here would declare a confidence that the
            // verification never named.
            VerifiedAnswerConfidence: 0.0,
            // The provenance of the verification in human words: who rejected the answer and why.
            VerificationProvenance: verificationProvenance);

        // The write goes ONLY through the existing confirmed-correction adapter, and that adapter
        // writes only through the existing batch-training receiver of the translation machine.
        var delivered = await _delivery.DeliverAsync(machine, correction, ct);
        // The adapter's failure is handed to the caller with its own code, without rewriting.
        if (!delivered.IsSuccess)
            return delivered.MapError<TranslationOrdinaryFlowDeliveryOutcome>();

        // The outcome names the address the lesson was written at and the recorded reason for the correction.
        return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Ok(
            new TranslationOrdinaryFlowDeliveryOutcome(
                Batch: delivered.Value!,
                IssuedLessonAddress: issuedReceipt.IssuedLessonAddress,
                RecordedVerificationProvenance: verificationProvenance));
    }
}
