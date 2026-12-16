// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace OrchestratorModel.Logical;

using AgentInfrastructure;         // OperationResult<T>: the result envelope of this project.
using AgentInfrastructure.Logical; // The request and the result of the ordinary orchestrator of logical flows.
using TranslationDomain;           // TranslationMachine, the output receipt, the delivery outcome.

// The agent algorithms project is opened ONLY through an alias. The operation result envelope
// is declared thirteen times in the solution, once per assembly, and they are not interchangeable: a direct
// "using" of both assemblies would give an ambiguous envelope type, not a shared type. Here the envelope
// is taken from the common infrastructure, as in all neighbouring files of this project, while the producer
// of the ordinary flow's training pair goes through the alias.
using Aa = AgentAlgorithms;        // ExternalAiRequestPackage, PreprocessedLearningData, ExternalAiResultAdapter.

// This file is the APPLICATION POINT OF TRANSLATION CONFIRMATION: a handler that at output takes
// the receipt of the shown answer and remembers it, and on confirmation of THE SAME output takes from
// the confirmation the corrected text with its grounds and hands them to the already existing delivery
// adapter.
//
// What was broken, in human terms. Between the ordinary flow record and the translation unit there already
// stand two ready halves: the product delivery caller
// (15.OrchestratorModel/Logical/TranslationCorrectionDeliveryFromOrdinaryFlow.cs) and the intake
// of the translation assembly (27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs). But the
// live product had no CONFIRMATION HANDLER that would call this caller: all three
// explicit creations of the adapter were in one test file, and the output receipt with the record
// of the ordinary flow was assembled by the training harness itself. The product receipt snapshot
// TranslationIssuedAnswerReceipt.FromOrdinaryIssuance also had not a single product
// caller. As long as there is no such handler, a correcting answer does not become a translator lesson
// on any ordinary confirmation from the application.
//
// What this file does now.
//   1. At output it runs ONE ordinary answer along the same product path as any user
//      request: the translation machine's orchestrator and an ordinary logical orchestrator request.
//   2. At once it takes the receipt of the shown output with the PRODUCT snapshot and REMEMBERS it under
//      the output identifier. This is exactly the link that was missing: without a remembered receipt
//      a confirmation could not refer to the very same output.
//   3. On confirmation it finds the receipt of EXACTLY THAT output by its identifier, assembles the ordinary
//      flow record with the REAL training pair producer and hands the receipt and the record
//      to the existing delivery adapter, returning its outcome as is.
//
// Why this application point lives exactly here. The model orchestrator project already references BOTH
// the agent algorithms assembly AND the translation assembly, so the junction is written here and NOT A SINGLE new
// dependency between assemblies appears. The ordinary flow record (PreprocessedLearningData)
// lives in the agent algorithms assembly, and dragging it into the translation assembly is forbidden. Rejected
// routes: (1) put the handler into 27.TranslationDomain: this would require a reference to the agent
// algorithms assembly, which is forbidden; (2) add receipt memory inside the existing
// delivery adapter: its own declared boundary says directly "there is NO memory of its own
// here", and a second place of truth must not be started; (3) keep the receipts in the translation machine itself:
// that is the server-side immutable catalog and authenticity contract under design, and it is NOT part
// of this slice.
//
// Deliberate boundaries of this file.
//   * There is NO translation memory of its own here: a lesson is written only through the existing delivery
//     adapter, and that one goes only through the existing intake and the existing training receiver.
//     The remembered receipts are service state about the output's provenance, not a new memory
//     of translations: nobody reads a single translation from them.
//   * There is NO address admission logic of its own here: the lesson address comparison stands in the intake
//     of the translation assembly, and there must not be a second place of truth about one rule. The intake's
//     refusal is returned to the calling side as is, without rewriting the code and the text.
//   * There is NO check of the receipt's AUTHENTICITY here, and there is also NO protection against a concurrent
//     repeat of one lesson identifier. The receipt memory below proves only that
//     the confirmation refers to an output produced by THIS SAME object in this same process; it
//     does not prove the provenance of the receipt and does not make the delivery of one lesson identifier
//     happen only once. The server-side immutable catalog of issued and test records, claiming the key
//     before training and concurrent identical requests remain a separate contract under design,
//     and this slice does NOT start it.
//   * WHETHER THE OUTPUT BELONGS TO THE MACHINE is checked here, and it is checked by INSTANCE IDENTITY within
//     one instance of this handler: at output, next to the receipt, the very translation machine
//     by which the answer was shown is remembered, and on confirmation the presented machine
//     must be THE SAME object. The comparison goes neither by state version nor by topic: the topic and
//     the direction are already fixed by the receipt, while the intake of the translation assembly compares versions
//     non-strictly ("not newer than the current one"), so with EQUAL versions a foreign machine passed its admission and
//     was trained instead of the output's owner. The owner's observation of 15 November 2026 verbatim: two
//     independently prepared machines, one topic, both with initial version 2; the answer was shown by the first,
//     the confirmation was presented to the second, it returned success, and after the lesson the first still had
//     "Анна не открыла дверь" (Anna did not open the door; version 2), while the second now had "Анна не открыла окно" (Anna did not open the window; version 3).
//   * This is NOT a protection against forging the output identifier: whoever has a reference to THIS SAME machine and
//     this same identifier will still pass the comparison, because the receipt's authenticity is not checked
//     here. The non-strict version comparison in the intake is also NOT changed by this slice.
//   * A debt, named directly and NOT repaired by this slice: the reference to the translation machine that lies next to
//     the receipt prolongs the life of this machine, and the receipt memory evicts nothing: it has no limit,
//     no expiry and no eviction.
//   * There is NO global router and NO automatic teacher here: the decision "confirm"
//     is made by the calling side, which knows the request.
//   * External AI is not called at all: the confirmed correct answer comes from the calling
//     side of the confirmation, not from any external service.
//
// Basis: the work item "a correcting answer becomes a translator lesson" (internal number
// R34-FB, item Q22 in the file docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 01-registry.md, anchor work-r34-fb), card docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments/106-feedback-and-transition-memory-plan-2026-10-30.md, section
// q22-delivery, paragraph "The next edit", and line 2 of the owner's repair queue for 15 November
// 2026 (file docs/plans/replanning-possible-diffs/fixes-based-on-experiments/audits/
// 2026-11-15/repair-plan.md, section "Where to connect").

// TranslationOrdinaryConfirmation is the product record of a translation CONFIRMATION from the application.
//
// Why this record is needed, in human terms. The confirmation brings two things that the product cannot get
// from anywhere else: the correct answer named by the confirming party, and the meaning markers
// of the correct answer by which the product examiner will judge the shown answer. Together with
// them come five values needed by the REAL training pair producer of the ordinary flow.
//
// Why all five values come from the calling side and do not stand as literals in the product. If
// the product declares them as its own constants and a test declares the same constants as its own, then
// the caller's real settings will remain uncovered: substituting a value inside the seam will not turn
// a single test red. This is exactly the defect that an independent review found on 15 November in a neighbouring
// work item, so here the values are taken from the actual confirmation.
public sealed record TranslationOrdinaryConfirmation(
    // ConfirmedCorrectAnswer: the confirmed correct answer, the accepted side of the future lesson.
    string ConfirmedCorrectAnswer,
    // RequiredMeaningMarkers: the named meaning markers of the correct answer. By them the product
    // examiner judges the SHOWN answer. For the eighth row of the experiment these are the negation AND the object:
    // the negation alone is not enough, because it is also present in the wrong answer.
    IReadOnlyList<string> RequiredMeaningMarkers,
    // CompiledLogicalStructure: the logical structure of the request as the ordinary flow
    // assembled it. The pair producer extracts the record's local meaning markers from it.
    string CompiledLogicalStructure,
    // ShownAnswerConfidence: the confidence with which the shown answer was produced. The pair
    // producer keeps it in the request for external help.
    double ShownAnswerConfidence,
    // MissingCompetence: the reason for the missing coverage in human words: exactly what the
    // shown answer lacked in the opinion of the confirming party.
    string MissingCompetence,
    // RequiredAnswerShape: the expected shape of the answer, that is, which answer can be adapted
    // back into the ordinary flow at all.
    string RequiredAnswerShape,
    // ArbiterConstraints: the named arbiter constraints. The pair producer checks only those
    // rules that are named here, and marks the record with an arbiter refusal on a violation.
    IReadOnlyList<string> ArbiterConstraints);

// TranslationOrdinaryIssuance: the outcome of one ordinary output through this application point: exactly what
// was shown to the user and from which address this answer was obtained.
public sealed record TranslationOrdinaryIssuance(
    // DeliveryId: the identifier of this output. By it the confirmation finds ITS receipt.
    string DeliveryId,
    // ShownAnswer — the answer ACTUALLY shown to the user, verbatim.
    string ShownAnswer,
    // IssuedLessonAddress: the address of the lesson cell, CAPTURED at output: the recipient and the topic together.
    string IssuedLessonAddress,
    // ReceiverStateVersion: the number of the published state version that served this output.
    long ReceiverStateVersion);

// TranslationOrdinaryConfirmationApplication: the application point of translation confirmation: an output that
// remembers its receipt, and the confirmation of the same output through the existing delivery adapter.
public sealed class TranslationOrdinaryConfirmationApplication
{
    // MachineRequiredErrorCode: the translation machine is not named, that is, there is nowhere to produce
    // or deliver and no one to ask about the recipient.
    public const string MachineRequiredErrorCode = "ORDINARY_CONFIRMATION_MACHINE_REQUIRED";

    // RequestRequiredErrorCode: the user's request is empty, that is, there is nothing to produce, and the future
    // lesson will have no address.
    public const string RequestRequiredErrorCode = "ORDINARY_CONFIRMATION_REQUEST_REQUIRED";

    // DeliveryIdRequiredErrorCode: the output identifier is empty, so a confirmation would later be
    // unable to point to THIS output.
    public const string DeliveryIdRequiredErrorCode = "ORDINARY_CONFIRMATION_DELIVERY_ID_REQUIRED";

    // DuplicateDeliveryIdErrorCode: this output identifier is already taken by another receipt.
    // It must not be silently overwritten: the confirmation of the former output would go to a foreign address.
    public const string DuplicateDeliveryIdErrorCode = "ORDINARY_CONFIRMATION_DELIVERY_ID_ALREADY_ISSUED";

    // UnknownDeliveryIdErrorCode: the confirmation names an output that this application point did not
    // produce. There is nowhere to take a receipt from, and guessing the last output is forbidden.
    public const string UnknownDeliveryIdErrorCode = "ORDINARY_CONFIRMATION_DELIVERY_ID_IS_UNKNOWN";

    // ReceiverIsNotTheIssuingMachineErrorCode: the confirmation was presented NOT to the translation machine
    // that showed this answer. The presented machine must not be trained: the lesson would go into the memory of
    // a foreign translator, and the owner of the shown answer would be left with the former error.
    public const string ReceiverIsNotTheIssuingMachineErrorCode =
        "ORDINARY_CONFIRMATION_RECEIVER_IS_NOT_THE_ISSUING_MACHINE";

    // ConfirmationRequiredErrorCode: there is no confirmation record at all, so neither the correct
    // answer, nor the markers, nor the pair producer settings exist.
    public const string ConfirmationRequiredErrorCode = "ORDINARY_CONFIRMATION_REQUIRED";

    // ConfirmedAnswerRequiredErrorCode: the confirmed correct answer is empty, that is, the lesson has
    // no accepted side.
    public const string ConfirmedAnswerRequiredErrorCode = "ORDINARY_CONFIRMATION_ANSWER_REQUIRED";

    // RequiredMarkersRequiredErrorCode: the meaning markers of the correct answer are not named, so
    // the product examiner has nothing to judge the shown answer by.
    public const string RequiredMarkersRequiredErrorCode = "ORDINARY_CONFIRMATION_REQUIRED_MARKERS_REQUIRED";

    // ShownReceiptRequiredErrorCode: there is no receipt of the shown output, nothing to remember.
    // It is brought by the caller of the common dispatcher, not by this handler through a second run.
    public const string ShownReceiptRequiredErrorCode = "ORDINARY_CONFIRMATION_SHOWN_RECEIPT_REQUIRED";

    // PairProducerRefusedErrorCode: the real training pair producer did not assemble the ordinary
    // flow record. This code is named in addition to the eight listed in the work order: the producer's
    // refusal branch exists in its own contract (an empty external answer, an empty domain),
    // and by Rule 1 of the project it must not be silently lost. The producer's own result envelope belongs to
    // another assembly, so the reason is carried over as text, and the refusal code is set to our own.
    public const string PairProducerRefusedErrorCode = "ORDINARY_CONFIRMATION_PAIR_PRODUCER_REFUSED";

    // _delivery: the ALREADY EXISTING product caller of the training correction delivery. All writing goes
    // only through it; this application point has no translation memory of its own.
    private readonly TranslationCorrectionDeliveryFromOrdinaryFlow _delivery = new();

    // _pairProducer: the REAL training pair producer of the ordinary flow from the agent algorithms
    // assembly. It has no state of its own, so it is created once and reused.
    private readonly Aa.ExternalAiResultAdapter _pairProducer = new();

    // _issuedReceipts: the produced outputs under their identifiers: each one holds BOTH the receipt AND
    // the translation machine by which the answer was shown. This is service memory of output provenance,
    // not a translation memory: nobody reads translations from it.
    private readonly Dictionary<string, IssuedAnswerOwnership> _issuedReceipts =
        new(StringComparer.Ordinal);

    // _issuedReceiptsLock: the lock of the receipt memory: an output and a confirmation may come from different
    // threads of execution, and the dictionary must be changed under the lock.
    private readonly object _issuedReceiptsLock = new();

    // IssueAsync produces ONE ordinary answer along the product path, takes the receipt of the shown output
    // with the product snapshot and REMEMBERS it under the identifier of this output.
    public async Task<OperationResult<TranslationOrdinaryIssuance>> IssueAsync(
        // machine: the translation machine that answers the request and to which the recipient belongs.
        TranslationMachine machine,
        // userRequest: the user's request verbatim, as it was asked.
        string userRequest,
        // topicDomain: the topic in which the request was asked. The topic is part of the address of the unit's exact memory.
        string topicDomain,
        // sourceLanguage: the source language of the request.
        string sourceLanguage,
        // targetLanguage: the language into which the translation is requested.
        string targetLanguage,
        // runId: the run identifier with which the ordinary orchestrator serves this request.
        string runId,
        // deliveryId: the identifier of THIS output, by which the confirmation will find its receipt.
        string deliveryId,
        // ct — the cancellation token, passed further on unchanged.
        CancellationToken ct = default)
    {
        // Without a translation machine there is nothing to answer with, and the recipient of the future lesson does not exist.
        if (machine is null)
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "Машина перевода обязательна для обычной выдачи ответа.", MachineRequiredErrorCode);

        // Without a user request there is nothing to produce, and the future lesson will have no address.
        if (string.IsNullOrWhiteSpace(userRequest))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "Запрос пользователя обязателен для обычной выдачи ответа.", RequestRequiredErrorCode);

        // Without an output identifier a confirmation could not point to exactly this output.
        if (string.IsNullOrWhiteSpace(deliveryId))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "Опознаватель выдачи обязателен: без него подтверждение нельзя отнести к этой выдаче.",
                DeliveryIdRequiredErrorCode);

        // Whether the identifier is taken is checked BEFORE calling the orchestrator: otherwise the output would already
        // have happened, and it would be impossible to remember it.
        if (AlreadyIssued(deliveryId))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                $"Опознаватель выдачи '{deliveryId}' уже занят квитанцией другой выдачи: " +
                "перезапись увела бы подтверждение прежней выдачи по чужому адресу.",
                DuplicateDeliveryIdErrorCode);

        // The orchestrator is provided by the translation machine itself: the product has no other entry.
        var orchestrator = await machine.GetOrchestratorAsync(ct);
        // The orchestrator's refusal is returned to the calling side with its own code, without rewriting.
        if (!orchestrator.IsSuccess)
            return orchestrator.MapError<TranslationOrdinaryIssuance>();

        // The request is assembled in exactly the same ordinary way in which the product serves any translation:
        // its direction is set by the languages, its topic by the request topic.
        var request = new LogicalOrchestratorRequest(
            // The run identifier comes from the calling side and is not invented here.
            RunId: runId,
            // The scenario is the same translation routing scenario as for any ordinary request.
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            // The user's request is passed verbatim.
            UserRequest: userRequest,
            // The run flags are the ordinary ones: this application point does not turn on anything special.
            Flags: new LogicalExecutionFlags(),
            // The request metadata names the languages and the topic: by them the flow chooses the direction and the address.
            Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["source_language"] = sourceLanguage,
                ["target_language"] = targetLanguage,
                ["topic_domain"] = topicDomain
            });

        // The product's ordinary answer is obtained by ONE orchestrator call: there is no second run here.
        var issued = await orchestrator.Value!.RunAsync(request, ct);
        // The ordinary path's refusal is returned to the calling side with its own code, without rewriting.
        if (!issued.IsSuccess)
            return issued.MapError<TranslationOrdinaryIssuance>();

        // The receipt is taken by the PRODUCT snapshot: the product takes all its fields from this answer's
        // own metrics, not from the arguments of the calling side.
        var captured = TranslationIssuedAnswerReceipt.FromOrdinaryIssuance(userRequest, issued.Value!);
        // The snapshot's refusal is returned to the calling side with ITS OWN code: someone else's code is not rewritten here.
        if (!captured.IsSuccess)
            return captured.MapError<TranslationOrdinaryIssuance>();

        // The receipt is read into a local value once: after that it is only remembered and read.
        var receipt = captured.Value!;

        // The receipt is remembered under the output identifier TOGETHER with the machine that showed this answer:
        // without a remembered machine a confirmation could not tell the output's owner from a foreign
        // translator. The repeated check of whether the identifier is taken stands INSIDE the lock, because between
        // the first check and this write another thread could have slipped in.
        if (!TryRemember(deliveryId, machine, receipt))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                $"Опознаватель выдачи '{deliveryId}' был занят другой выдачей во время этой: " +
                "квитанция не запомнена, перезаписи не делалось.",
                DuplicateDeliveryIdErrorCode);

        // What goes out is the shown answer and the address captured AT OUTPUT, together with the recipient's version.
        return OperationResult<TranslationOrdinaryIssuance>.Ok(new TranslationOrdinaryIssuance(
            DeliveryId: deliveryId,
            ShownAnswer: receipt.ShownAnswer,
            IssuedLessonAddress: receipt.IssuedLessonAddress,
            ReceiverStateVersion: receipt.ReceiverStateVersion));
    }

    // ConfirmCorrectedAnswerAsync finds the receipt of EXACTLY THAT output, assembles the ordinary
    // flow record with the real pair producer and hands them to the existing delivery adapter.
    public async Task<OperationResult<TranslationOrdinaryFlowDeliveryOutcome>> ConfirmCorrectedAnswerAsync(
        // machine — the translation machine that owns the designated trainable unit.
        TranslationMachine machine,
        // deliveryId: the identifier of the output being confirmed. The receipt is taken EXACTLY by it.
        string deliveryId,
        // confirmation: the confirmation record: the correct answer, its markers and the settings of
        // the training pair producer, which came from the calling side.
        TranslationOrdinaryConfirmation confirmation,
        // lessonId — the stable lesson identifier from the caller.
        string lessonId,
        // ct — the cancellation token, passed further on unchanged.
        CancellationToken ct = default)
    {
        // Without a translation machine there is nowhere to deliver, and the lesson recipient does not exist.
        if (machine is null)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                "Машина перевода обязательна для подтверждения исправленного ответа.",
                MachineRequiredErrorCode);

        // Without an output identifier it is unknown exactly which output is being confirmed.
        if (string.IsNullOrWhiteSpace(deliveryId))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                "Опознаватель выдачи обязателен для подтверждения: иначе квитанцию брать неоткуда.",
                DeliveryIdRequiredErrorCode);

        // Without a confirmation record there is neither a correct answer, nor markers, nor settings.
        if (confirmation is null)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Запись подтверждения обязательна для записи '{lessonId}': исправлять нечем.",
                ConfirmationRequiredErrorCode);

        // Without a confirmed correct answer the accepted side of the lesson does not exist.
        if (string.IsNullOrWhiteSpace(confirmation.ConfirmedCorrectAnswer))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Подтверждение записи '{lessonId}' не несёт правильного ответа: " +
                "годной стороны урока не существует, записи не делалось.",
                ConfirmedAnswerRequiredErrorCode);

        // Without the named markers of the correct answer the product examiner has nothing to judge the answer by.
        if (confirmation.RequiredMeaningMarkers is null || confirmation.RequiredMeaningMarkers.Count == 0)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Подтверждение записи '{lessonId}' не называет смысловых признаков правильного " +
                "ответа: решение проверяющего вынести нечем, записи не делалось.",
                RequiredMarkersRequiredErrorCode);

        // The remembered output is taken EXACTLY by the identifier of this output: the last remembered one is not
        // suitable, because the lesson would go to the address of a foreign output.
        if (!TryFindIssuance(deliveryId, out var issuance))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Выдача '{deliveryId}' этой точкой приложения не производилась: квитанцию показанной " +
                "выдачи брать неоткуда, записи не делалось.",
                UnknownDeliveryIdErrorCode);

        // THE OWNERSHIP OF THE OUTPUT is compared BEFORE any write: before the training pair is assembled and before
        // delivery. The comparison goes by instance identity: the presented machine must be THE SAME object
        // by which the answer was shown. State versions must not be compared here: two independently
        // prepared machines sometimes have equal ones, and it was precisely on equal versions that a foreign machine
        // passed the intake's admission and was trained instead of the output's owner.
        if (!ReferenceEquals(issuance!.IssuingMachine, machine))
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Подтверждение записи '{lessonId}' предъявлено не тому переводчику: ответ выдачи " +
                $"'{deliveryId}' показал ДРУГОЙ экземпляр машины перевода (адрес урока той выдачи " +
                $"'{issuance.Receipt.IssuedLessonAddress}', версия получателя при выдаче " +
                $"{issuance.Receipt.ReceiverStateVersion}), а подтверждение предъявлено машине с " +
                $"текущей версией состояния {machine.CurrentStateVersion}. Урок ушёл бы в память " +
                "чужого переводчика, а владелец показанного ответа остался бы с прежней ошибкой, " +
                "поэтому записи не делалось.",
                ReceiverIsNotTheIssuingMachineErrorCode);

        // The receipt is read into a local value once: after that it is only unpacked into the package.
        var receipt = issuance.Receipt;

        // The request for external help is assembled in the same form as in the ordinary flow. The rejected
        // side of the package is the ACTUALLY shown answer from the receipt, not an invented text.
        var package = new Aa.ExternalAiRequestPackage(
            // The request is taken FROM THE RECEIPT: this is the lesson address, and it does not arrive as an argument.
            receipt.OriginalRequest,
            // The logical structure of the request comes from the calling side of the confirmation.
            confirmation.CompiledLogicalStructure,
            // The internal attempt is the ACTUALLY shown answer from the receipt, verbatim.
            receipt.ShownAnswer,
            // The confidence of the shown answer comes from the calling side of the confirmation.
            confirmation.ShownAnswerConfidence,
            // The reason for the missing coverage comes from the calling side of the confirmation.
            confirmation.MissingCompetence,
            // The expected answer shape comes from the calling side of the confirmation.
            confirmation.RequiredAnswerShape,
            // The arbiter constraints come from the calling side of the confirmation.
            [.. confirmation.ArbiterConstraints]);

        // The ordinary flow record is assembled by the REAL training pair producer: the accepted side is
        // the confirmed correct answer, the domain is translation.
        var produced = _pairProducer.Adapt(
            package, confirmation.ConfirmedCorrectAnswer, TranslationMachine.DomainTag);

        // The producer's refusal is returned to the calling side in its own words. The envelope of its assembly
        // is not turned into the envelope of this assembly: they are not interchangeable, so the reason is carried
        // over as text, and the refusal code is set to our own.
        if (!produced.IsSuccess)
            return OperationResult<TranslationOrdinaryFlowDeliveryOutcome>.Fail(
                $"Производитель учебной пары не собрал запись обычного потока для записи " +
                $"'{lessonId}': {produced.ErrorMessage} (его код отказа '{produced.ErrorCode}').",
                PairProducerRefusedErrorCode);

        // Delivery goes ONLY through the existing product caller: the receipt and the record
        // are handed to it as is, and its outcome is returned without rewriting.
        return await _delivery.DeliverAsync(
            machine,
            // The receipt is handed over whole: the entire lesson address is taken from it.
            receipt,
            // The ordinary flow record is handed over as it is: the delivery caller does the unpacking.
            produced.Value!,
            // The lesson identifier comes from the calling side.
            lessonId,
            // The named markers of the correct answer come from the confirmation.
            confirmation.RequiredMeaningMarkers,
            ct);
    }

    // AcceptShownIssuance remembers an ALREADY shown output of the common dispatcher at this same owner.
    // There is no second translation run here: the answer has already been shown, the receipt has already been taken by the caller.
    public OperationResult<TranslationOrdinaryIssuance> AcceptShownIssuance(
        // machine: the machine instance by which this answer was shown.
        TranslationMachine machine,
        // deliveryId: the identifier of this output. The confirmation will find the receipt by it.
        string deliveryId,
        // receipt: the receipt taken from the shown answer and from the delivered task text.
        TranslationIssuedAnswerReceipt receipt)
    {
        // Without a machine it is unknown whose answer this is, and the instance identity comparison would be empty.
        if (machine is null)
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "Машина перевода обязательна для запоминания показанной выдачи.",
                MachineRequiredErrorCode);

        // Without an identifier a confirmation could not later point to exactly this output.
        if (string.IsNullOrWhiteSpace(deliveryId))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "Опознаватель выдачи обязателен: без него квитанцию показанного ответа не найти.",
                DeliveryIdRequiredErrorCode);

        // Without a receipt there is nothing to remember: the address, the topic and the version must not be invented.
        if (receipt is null)
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "Квитанция показанной выдачи обязательна: иначе подтверждение относилось бы не к ответу.",
                ShownReceiptRequiredErrorCode);

        // An empty source request in the receipt is not delivered task text.
        if (string.IsNullOrWhiteSpace(receipt.OriginalRequest))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "В квитанции нет доставленного текста задачи: адрес урока брать неоткуда.",
                ShownReceiptRequiredErrorCode);

        // An empty shown answer means that nothing was shown to the user.
        if (string.IsNullOrWhiteSpace(receipt.ShownAnswer))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                "В квитанции нет показанного ответа: исправлять было бы нечего.",
                ShownReceiptRequiredErrorCode);

        // A taken identifier is not overwritten: otherwise the former output would go to a foreign address.
        if (AlreadyIssued(deliveryId))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                $"Опознаватель выдачи '{deliveryId}' уже занят квитанцией другой выдачи.",
                DuplicateDeliveryIdErrorCode);

        // The receipt is remembered together with the machine that showed the answer. The version inside the receipt
        // is not replaced by the machine's current version: the caller captured it at the moment of output.
        if (!TryRemember(deliveryId, machine, receipt))
            return OperationResult<TranslationOrdinaryIssuance>.Fail(
                $"Опознаватель выдачи '{deliveryId}' был занят другой выдачей во время записи.",
                DuplicateDeliveryIdErrorCode);

        // What goes out is the same kind of output as on the direct path: the answer, the address and the version of the receipt.
        return OperationResult<TranslationOrdinaryIssuance>.Ok(new TranslationOrdinaryIssuance(
            DeliveryId: deliveryId,
            ShownAnswer: receipt.ShownAnswer,
            IssuedLessonAddress: receipt.IssuedLessonAddress,
            ReceiverStateVersion: receipt.ReceiverStateVersion));
    }

    // ReadShownReceipt returns the remembered receipt of this output without training the machine.
    public OperationResult<TranslationIssuedAnswerReceipt> ReadShownReceipt(
        // deliveryId: the identifier of the output whose receipt is to be read.
        string deliveryId)
    {
        // Without an identifier it is unknown which output to read.
        if (string.IsNullOrWhiteSpace(deliveryId))
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                "Опознаватель выдачи обязателен для чтения квитанции.",
                DeliveryIdRequiredErrorCode);

        // Exactly this output is looked up. The last remembered one is not put in its place.
        if (!TryFindIssuance(deliveryId, out var issuance) || issuance is null)
            return OperationResult<TranslationIssuedAnswerReceipt>.Fail(
                $"Выдача '{deliveryId}' этим владельцем не запоминалась.",
                UnknownDeliveryIdErrorCode);

        // What is handed out is the receipt taken at the moment of output, not one assembled anew.
        return OperationResult<TranslationIssuedAnswerReceipt>.Ok(issuance.Receipt);
    }

    // AlreadyIssued answers whether this output identifier is already taken by a remembered receipt.
    private bool AlreadyIssued(string deliveryId)
    {
        // The receipt memory is read under the lock: another thread of execution may be changing it.
        lock (_issuedReceiptsLock)
            // True means that a receipt with this output identifier is already remembered.
            return _issuedReceipts.ContainsKey(deliveryId);
    }

    // TryRemember remembers the receipt TOGETHER with the machine that owns the output under the identifier of this
    // output and refuses to overwrite someone else's remembered output.
    private bool TryRemember(
        string deliveryId, TranslationMachine issuingMachine, TranslationIssuedAnswerReceipt receipt)
    {
        // The receipt memory is changed under the lock: otherwise two outputs could write one key.
        lock (_issuedReceiptsLock)
            // The add returns false if the key is already taken, and does not overwrite someone else's output.
            return _issuedReceipts.TryAdd(deliveryId, new IssuedAnswerOwnership(issuingMachine, receipt));
    }

    // TryFindIssuance finds the remembered output of EXACTLY the output whose identifier is named:
    // its receipt and its owner machine together.
    private bool TryFindIssuance(string deliveryId, out IssuedAnswerOwnership? issuance)
    {
        // The receipt memory is read under the lock: another thread of execution may be changing it.
        lock (_issuedReceiptsLock)
            // The lookup goes strictly by the named identifier: the last remembered one is not substituted.
            return _issuedReceipts.TryGetValue(deliveryId, out issuance);
    }

    // IssuedAnswerOwnership: one remembered output: the receipt of the shown answer AND the instance
    // of the translation machine by which this answer was shown.
    //
    // Why both halves lie in ONE record. Two separate stores could diverge: the output's owner
    // would be determined by one key and the receipt by another, and the divergence would give exactly
    // the same addressing error that is being repaired here.
    private sealed record IssuedAnswerOwnership(
        // IssuingMachine: the instance of the translation machine that SHOWED this answer. The comparison on
        // confirmation goes by the identity of this instance, not by the state version and not by the topic.
        TranslationMachine IssuingMachine,
        // Receipt: the receipt of the shown output, taken by the product snapshot at the moment of output.
        TranslationIssuedAnswerReceipt Receipt);
}
