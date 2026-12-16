// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using AgentInfrastructure;

// Ledger of completed answer deliveries and the path from normal delivery to addressed correction.
//
// Why this is needed, in plain terms. The addressed-correction coordinator can already deliver a lesson to
// the unit that answered without affecting its neighbors. Before this change, however, no product
// path led to it: normal answer delivery to the user remembered nothing about itself, so when
// a confirmed correction arrived, there was no source for its addressee. In the experiment, this yielded exactly
// half correct addresses (1 out of 2) and one change to UNRELATED memory, because the recipient
// was guessed from registration order.
//
// What this ledger does. Exactly two things named in the transfer card:
//   1) at normal delivery, records WHICH unit was selected and WHICH answer was actually
//      shown to the user;
//   2) when a confirmed correction arrives for THIS delivery, forwards it with the selected
//      recipient to the ALREADY EXISTING addressed-correction coordinator.
//
// What this IS architecturally. This is DETERMINISTIC PLUMBING
// within an already authorized unit path: it records the delivery fact and forwards material.
//
// What this is NOT, explicitly stated:
//   * it is NOT a trainable block: the ledger learns no weights or preference
//     counters; the native training block behind the correction-writer boundary handles training;
//   * it does NOT select the recipient: the normal delivery path SELECTED the recipient; the ledger merely recorded
//     its identity and verified that the answering object is the registered owner;
//   * it is NOT proof of byte-for-byte trained-state preservation: state identity is
//     COMPOSED here from the owner's registry identity and then only COMPARED;
//   * it is NOT a trainable-block checkpoint: a delivery record is not a saved model,
//     and does not conceal the nearest-neighbor block's lack of native save/load support.

// Recorded delivery: who answered, what question was asked, and exactly what the user saw.
//
// The selected unit reference is stored as an OBJECT, not just a name: two owners commonly
// share a role name, which therefore cannot serve as an address. The object always distinguishes them.
//
// Delivery identity `DeliveryId` addresses THIS PARTICULAR delivery, not the flow that produced it.
// One flow can deliver an answer several times in one run, and each delivery must have
// its own identity; otherwise a confirmed correction reaches the last delivery instead of the one
// the user corrected. This exact case was observed: of two deliveries within one run,
// only the second remained accessible.
//
// Original question, raw unit answer, and text shown to the user are THREE separate
// fields. The original question and raw answer together form the owner's previous training example,
// from which the lesson writer constructs the corrected example. The displayed text is what the person
// actually saw: that answer plus presentation explanations, and it is unsuitable for training.
public sealed record AnsweredDelivery<TOutput>(
    string RunId,
    string DeliveryId,
    AddressedCorrectionOwnerIdentity Owner,
    ILogicalUnit<string, TOutput> SelectedUnit,
    string OriginalQuery,
    TOutput UnitAnswer,
    string ShownText,
    // Actual input predicates of the answer the user saw. Null means the producer did not
    // supply them (unknown). An empty array means the producer supplied a known-empty context.
    string[]? InputPredicateIds);

// Delivery-recording boundary. Project rule 2: the delivery point depends on an interface, not a
// specific ledger, so it can be checked both with and without one.
public interface IAnsweredDeliveryLedger<TOutput>
{
    // Record one completed answer delivery to the user.
    //
    // The delivery point creates the delivery identity and must distinguish each delivery,
    // rather than using one identity for the whole flow. Original question, raw unit answer, and displayed text arrive
    // separately because the trainer needs the first two, while confirmation needs the third.
    OperationResult<AnsweredDelivery<TOutput>> RecordDelivery(
        string runId,
        string deliveryId,
        ILogicalUnit<string, TOutput> selectedUnit,
        string answeredUnitId,
        string answeredUnitRole,
        string answeredDomainTag,
        string originalQuery,
        TOutput unitAnswer,
        string shownText,
        string[]? inputPredicateIds);
}

// Delivery ledger that brings a confirmed correction to the selected recipient.
public sealed class KnnAnsweredDeliveryLedger<TOutput> : IAnsweredDeliveryLedger<TOutput>
{
    // Ledger refusal codes. Each names exactly one reason why a delivery was not recorded
    // or a correction was not delivered.
    public const string RunRequiredErrorCode = "ANSWERED_DELIVERY_RUN_REQUIRED";
    public const string DeliveryRequiredErrorCode = "ANSWERED_DELIVERY_ID_REQUIRED";
    public const string SelectedUnitRequiredErrorCode = "ANSWERED_DELIVERY_SELECTED_UNIT_REQUIRED";
    public const string AnsweredIdentityRequiredErrorCode = "ANSWERED_DELIVERY_IDENTITY_REQUIRED";
    public const string ShownAnswerRequiredErrorCode = "ANSWERED_DELIVERY_SHOWN_ANSWER_REQUIRED";
    public const string OriginalQueryRequiredErrorCode = "ANSWERED_DELIVERY_ORIGINAL_QUERY_REQUIRED";
    public const string ShownTextRequiredErrorCode = "ANSWERED_DELIVERY_SHOWN_TEXT_REQUIRED";
    public const string InputPredicateElementRequiredErrorCode = "ANSWERED_DELIVERY_INPUT_PREDICATE_ELEMENT_REQUIRED";
    public const string DuplicateDeliveryErrorCode = "ANSWERED_DELIVERY_DUPLICATE_DELIVERY_ID";
    public const string UnknownAnsweringOwnerErrorCode = "ANSWERED_DELIVERY_UNKNOWN_ANSWERING_OWNER";
    public const string ForeignAnsweringObjectErrorCode = "ANSWERED_DELIVERY_FOREIGN_ANSWERING_OBJECT";
    public const string AnsweredDomainMismatchErrorCode = "ANSWERED_DELIVERY_DOMAIN_MISMATCH";
    public const string AnsweredRoleMismatchErrorCode = "ANSWERED_DELIVERY_ROLE_MISMATCH";
    public const string FeedbackRequiredErrorCode = "ANSWERED_DELIVERY_FEEDBACK_REQUIRED";
    public const string CorrectedMaterialRequiredErrorCode = "ANSWERED_DELIVERY_CORRECTED_MATERIAL_REQUIRED";
    public const string UnknownDeliveryErrorCode = "ANSWERED_DELIVERY_UNKNOWN_DELIVERY";
    public const string CancelledErrorCode = "ANSWERED_DELIVERY_CANCELLED";

    // Owner directory: the source of the answering unit's LIVE identity for the ledger.
    private readonly IAddressedCorrectionOwnerDirectory<TOutput> _directory;

    // The existing addressed-correction coordinator. The ledger does NOT replace or rewrite it.
    private readonly KnnAddressedCorrectionCoordinator<TOutput> _coordinator;

    // Recorded deliveries keyed by the composite "run and delivery identity."
    private readonly Dictionary<string, AnsweredDelivery<TOutput>> _deliveries = new(StringComparer.Ordinal);

    // Lock for ledger reads and writes: delivery and correction arrive through different paths.
    private readonly object _gate = new();

    // The ledger is assembled from an owner directory and the existing coordinator: it has no trained
    // state of its own and must not have any.
    public KnnAnsweredDeliveryLedger(
        IAddressedCorrectionOwnerDirectory<TOutput> directory,
        KnnAddressedCorrectionCoordinator<TOutput> coordinator)
    {
        // The directory is required: without it, the answering owner's live version cannot be determined.
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        // The coordinator is required: it, rather than the ledger, delivers the lesson to the owner's memory.
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
    }

    // Record a delivery: which unit was selected and which answer was actually shown.
    public OperationResult<AnsweredDelivery<TOutput>> RecordDelivery(
        string runId,
        string deliveryId,
        ILogicalUnit<string, TOutput> selectedUnit,
        string answeredUnitId,
        string answeredUnitRole,
        string answeredDomainTag,
        string originalQuery,
        TOutput unitAnswer,
        string shownText,
        string[]? inputPredicateIds)
    {
        // The run is required: it is the first half of the future correction's address.
        if (string.IsNullOrWhiteSpace(runId))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Опознание запуска обязательно.", RunRequiredErrorCode);

        // Delivery identity is required: the correction uses it to find this exact delivery.
        if (string.IsNullOrWhiteSpace(deliveryId))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Опознание выдачи обязательно.", DeliveryRequiredErrorCode);

        // The selected unit object is required: it distinguishes two owners with the same role name.
        if (selectedUnit is null)
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Объект выбранной единицы обязателен.", SelectedUnitRequiredErrorCode);

        // The answering unit's identity, role, and domain are required: this is the lesson address.
        if (string.IsNullOrWhiteSpace(answeredUnitId) ||
            string.IsNullOrWhiteSpace(answeredUnitRole) ||
            string.IsNullOrWhiteSpace(answeredDomainTag))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Опознание ответившей единицы обязательно.", AnsweredIdentityRequiredErrorCode);

        // The unit's raw answer is required: recording a delivery without its answer is meaningless.
        if (unitAnswer is null)
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Показанный ответ обязателен.", ShownAnswerRequiredErrorCode);

        // The original question is required: without it, the lesson writer cannot assemble a training example.
        if (string.IsNullOrWhiteSpace(originalQuery))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                "Исходный вопрос выдачи обязателен.",
                OriginalQueryRequiredErrorCode);

        // The text shown to the user is required: it is exactly what the person confirms.
        if (string.IsNullOrWhiteSpace(shownText))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                "Показанный пользователю текст обязателен.",
                ShownTextRequiredErrorCode);

        // A supplied context is stored as this delivery's own array. Null stays null: that is
        // unknown, not an empty context invented here. A null element is not a predicate.
        string[]? ownedInputPredicates = null;
        if (inputPredicateIds is not null)
        {
            // Walk the supplied predicates before copying so a hole is a named refusal.
            for (var predicateIndex = 0; predicateIndex < inputPredicateIds.Length; predicateIndex++)
            {
                // A missing element would make the stored context disagree with what was supplied.
                if (inputPredicateIds[predicateIndex] is null)
                    return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                        $"Фактический входной контекст выдачи содержит пустой признак на месте {predicateIndex}.",
                        InputPredicateElementRequiredErrorCode);
            }

            // Own array, including a separate empty array when the producer supplied known-empty.
            ownedInputPredicates = new string[inputPredicateIds.Length];
            // Copy the same predicate strings. The caller's array is not the stored one.
            Array.Copy(inputPredicateIds, ownedInputPredicates, ownedInputPredicates.Length);
        }

        // Read the answering owner's live identity through the NORMAL unit-registry read path.
        var resolved = _directory.ResolveLatestOwnerById(answeredUnitId);

        // An unknown owner causes immediate refusal: an address that does not exist cannot be recorded.
        if (!resolved.IsSuccess || resolved.Value is null)
            return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                $"Ответившего владельца '{answeredUnitId}' в справочнике нет: {resolved.ErrorMessage}",
                UnknownAnsweringOwnerErrorCode);

        // Take the owner descriptor and its executable object from ONE directory record.
        var live = resolved.Value.Descriptor;

        // The answering object must be THE SAME object registered under this name.
        // This proves addressed delivery on the delivery side: compare the actual object that
        // answered, not a record about the owner.
        if (!ReferenceEquals(resolved.Value.Unit, selectedUnit))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                $"Ответ выдал объект, который не совпадает с зарегистрированным владельцем '{answeredUnitId}'.",
                ForeignAnsweringObjectErrorCode);

        // The answer domain must match the live owner's domain: domain is part of the binding.
        if (!string.Equals(live.DomainTag, answeredDomainTag, StringComparison.Ordinal))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                $"Владелец '{answeredUnitId}' живёт в домене '{live.DomainTag}', а ответ помечен доменом '{answeredDomainTag}'.",
                AnsweredDomainMismatchErrorCode);

        // The role is the position the owner occupies. A different role means a different addressee.
        if (!string.Equals(live.UnitRole, answeredUnitRole, StringComparison.Ordinal))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                $"Владелец '{answeredUnitId}' занимает роль '{live.UnitRole}', а ответ помечен ролью '{answeredUnitRole}'.",
                AnsweredRoleMismatchErrorCode);

        // Compose the selected owner identity from the live registry record.
        //
        // Take the ranking-principle catalogue profile as equal to the owner's domain: the coordinator
        // requires this equality, which is also the product invariant of a trained
        // unit that rejects a catalogue with a different profile.
        var owner = new AddressedCorrectionOwnerIdentity(
            live.DomainTag,
            live.DomainTag,
            live.UnitId,
            live.UnitRole,
            live.Version,
            live.RegistrationOrder,
            ComposeTrainedStateIdentity(live));

        // The delivery record stores the owner identity, owner object, original question, raw unit
        // answer, and text shown to the user.
        var delivery = new AnsweredDelivery<TOutput>(
            runId,
            deliveryId,
            owner,
            selectedUnit,
            originalQuery,
            unitAnswer,
            shownText,
            ownedInputPredicates);

        // Store the record under a composite key using unambiguous encoding, not string concatenation.
        lock (_gate)
        {
            // Record key for this delivery.
            var key = ComposeDeliveryRecordKey(runId, deliveryId);

            // An occupied key causes a NAMED REFUSAL, not silent replacement of the previous record.
            //
            // Why. The previous behavior silently replaced the record, leaving the latest delivery as the
            // address. With two deliveries in one run, this lost the first address: a user-confirmed
            // correction of the first delivery reached the second's recipient, changing
            // UNRELATED memory. A lost address must be visible as refusal, not look like success.
            if (_deliveries.ContainsKey(key))
                return OperationResult<AnsweredDelivery<TOutput>>.Fail(
                    $"Выдача '{deliveryId}' запуска '{runId}' уже запомнена, поэтому вторая запись " +
                    "под тем же опознанием стёрла бы адрес прежней выдачи. Точка выдачи обязана " +
                    "давать каждой выдаче своё опознание.",
                    DuplicateDeliveryErrorCode);

            // Fill the unused key with this delivery's record; the record never changes afterward.
            _deliveries.Add(key, delivery);
        }

        // Return a separate predicate snapshot. Editing that array does not rewrite the stored row.
        return OperationResult<AnsweredDelivery<TOutput>>.Ok(SnapshotReturnedPredicates(delivery));
    }

    // Find a recorded delivery. A missing record is a named refusal, not null.
    public OperationResult<AnsweredDelivery<TOutput>> FindDelivery(string runId, string deliveryId)
    {
        // The run is required: without it, the record key cannot be composed.
        if (string.IsNullOrWhiteSpace(runId))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Опознание запуска обязательно.", RunRequiredErrorCode);

        // Delivery identity is required for the same reason.
        if (string.IsNullOrWhiteSpace(deliveryId))
            return OperationResult<AnsweredDelivery<TOutput>>.Fail("Опознание выдачи обязательно.", DeliveryRequiredErrorCode);

        // Read the ledger under the same lock used for writing.
        lock (_gate)
        {
            // Return a separate predicate snapshot. The stored row keeps its own array.
            if (_deliveries.TryGetValue(ComposeDeliveryRecordKey(runId, deliveryId), out var delivery))
                return OperationResult<AnsweredDelivery<TOutput>>.Ok(SnapshotReturnedPredicates(delivery));
        }

        // Explicitly report a missing delivery: there is nothing to correct, and the addressee must not be guessed.
        return OperationResult<AnsweredDelivery<TOutput>>.Fail(
            $"Выдача '{deliveryId}' запуска '{runId}' не запомнена, поэтому адресата исправления взять неоткуда.",
            UnknownDeliveryErrorCode);
    }

    // Forward a confirmed correction for THIS delivery to the existing coordinator.
    public async Task<OperationResult<AddressedCorrectionReceipt>> ApplyConfirmedCorrectionAsync(
        string runId,
        string deliveryId,
        string feedbackId,
        string correctedExampleId,
        TOutput correctedAnswer,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation through the shared envelope before any work.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<AddressedCorrectionReceipt>.Fail("Отменено.", CancelledErrorCode);

        // User feedback identity is required: it is the second half of the delivery key.
        if (string.IsNullOrWhiteSpace(feedbackId))
            return OperationResult<AddressedCorrectionReceipt>.Fail("Опознание обращения обязательно.", FeedbackRequiredErrorCode);

        // Correction material is required: an empty lesson has nothing to teach.
        if (string.IsNullOrWhiteSpace(correctedExampleId) || correctedAnswer is null)
            return OperationResult<AddressedCorrectionReceipt>.Fail("Материал исправления обязателен.", CorrectedMaterialRequiredErrorCode);

        // Read the delivery to which the correction relates from the ledger.
        var found = FindDelivery(runId, deliveryId);

        // An unrecorded delivery stops correction delivery: both memories remain unchanged.
        if (!found.IsSuccess || found.Value is null)
            return found.MapError<AddressedCorrectionReceipt>();

        // Take the selected recipient from the delivery record, not the user's query text.
        var owner = found.Value.Owner;

        // Compose actual answer identity from the same record: this is the lesson address.
        var evidence = new AddressedCorrectionResponseEvidence(
            found.Value.RunId,
            owner.UnitId,
            owner.DomainTag,
            owner.Version,
            owner.RegistrationOrder,
            owner.TrainedStateIdentity);

        // Original training example for this delivery: the question the unit answered, its raw answer,
        // and the text shown to the user. This reaches the lesson writer, so the question no longer
        // comes from the writer's fields.
        // The material carries this delivery's own context array, not the caller's.
        // Null stays unknown. A known-empty delivery gets another empty array, not null.
        string[]? materialContext = null;
        if (found.Value.InputPredicateIds is not null)
        {
            // Separate array for the material so a later edit does not rewrite the ledger row.
            materialContext = new string[found.Value.InputPredicateIds.Length];
            // The predicates are the ones recorded for this delivery.
            Array.Copy(found.Value.InputPredicateIds, materialContext, materialContext.Length);
        }

        var answeredMaterial = new AddressedCorrectionAnsweredMaterial<TOutput>(
            found.Value.DeliveryId,
            found.Value.OriginalQuery,
            found.Value.UnitAnswer,
            found.Value.ShownText,
            materialContext);

        // Assemble the addressed-delivery request from exactly the recorded delivery and incoming material.
        var request = new AddressedCorrection<TOutput>(
            found.Value.RunId,
            feedbackId,
            owner,
            evidence,
            answeredMaterial,
            correctedExampleId,
            correctedAnswer);

        // The ALREADY EXISTING coordinator takes over: training and publication belong to it.
        return await _coordinator.ApplyAsync(request, cancellationToken).ConfigureAwait(false);
    }

    // Hand back the stored delivery with a separate copy of its predicate array.
    // One array copy is enough. Null on an old record stays null and is not turned into empty.
    private static AnsweredDelivery<TOutput> SnapshotReturnedPredicates(AnsweredDelivery<TOutput> stored)
    {
        // No array was stored. The same record still says unknown, not known-empty.
        if (stored.InputPredicateIds is null)
            return stored;

        // Separate array of the same length, including a separate empty array.
        var snapshot = new string[stored.InputPredicateIds.Length];
        // Copy the stored predicate strings. The returned array is not the stored array.
        Array.Copy(stored.InputPredicateIds, snapshot, snapshot.Length);
        // The caller receives this snapshot. The dictionary row keeps the array it stored.
        return stored with { InputPredicateIds = snapshot };
    }

    // Composite delivery-record key. Encode fields unambiguously: declare field length before
    // its bytes, so a separator within a value cannot shift field boundaries.
    private static string ComposeDeliveryRecordKey(string runId, string deliveryId)
    {
        // The stream purpose specifically names an answer-delivery record.
        var writer = new UnambiguousFieldEncoding.Writer("knn-answered-delivery-record-key");
        // The run and delivery identity together form the record key.
        writer.WriteField(runId)
              .WriteField(deliveryId);
        // The field fingerprint serves as the dictionary key.
        return writer.Digest();
    }

    // Trained-state identity for the delivery record.
    //
    // It is COMPOSED from the owner's live registry identity and then only compared
    // by the coordinator. It does NOT prove byte-for-byte trained-state preservation and
    // is NOT a trainable-block checkpoint.
    private static string ComposeTrainedStateIdentity(LogicalUnitDescriptor live)
    {
        // The stream purpose specifically names the answering owner's state identity.
        var writer = new UnambiguousFieldEncoding.Writer("knn-answered-delivery-state-identity");
        // The identity includes the owner's name, role, domain, version, and registration sequence.
        writer.WriteField(live.UnitId)
              .WriteField(live.UnitRole)
              .WriteField(live.DomainTag)
              .WriteField(live.Version)
              .WriteField(live.RegistrationOrder.ToString(System.Globalization.CultureInfo.InvariantCulture));
        // The field fingerprint is the opaque state-identity string.
        return writer.Digest();
    }
}
