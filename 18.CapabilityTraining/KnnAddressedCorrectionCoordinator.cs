// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Globalization;
using System.Text;
using AgentInfrastructure;

// Addressed delivery of a corrective lesson to the selected memory owner.
//
// Why this is needed, in plain terms. When a user corrects an answer, the corrective lesson must
// reach exactly the trained unit that gave that answer. Previously, this link was missing:
// the correction went "somewhere," and when two owners had identical query text, the correct
// addressee was guessed from registration order. In the experiment, this produced exactly half correct addresses
// (1 out of 2) and one change to UNRELATED memory. This component takes the owner identity from the actual
// answer and delivers the lesson to that owner without affecting its neighbors.
//
// What this IS architecturally. This is DETERMINISTIC PLUMBING
// within an already authorized unit path: it compares identities and forwards material. Training
// remains the responsibility of the native training component behind IAddressedCorrectionWriter.
//
// What this is NOT, explicitly stated:
//   * it is NOT a trainable component or trained recipient selection: this plumbing learns nothing, not a single
//     weight or preference counter; it does NOT select the recipient, but VERIFIES it against the identity
//     of the actual answer. The route that selected the recipient may be trained, but it
//     belongs to another owner and is absent from this plumbing;
//   * it is NOT general admission of domain ranking functions: no principle catalogue is
//     created, enabled, or read here, and the existing path without addressed delivery remains
//     byte-for-byte unchanged; this file changes no line of the trained unit;
//   * it is NOT proof of byte-for-byte state preservation: this plumbing only
//     CARRIES and COMPARES state identity, without computing it. There is deliberately no new public state fingerprint
//     here: the complete state carrier belongs to its own owner and remains an open item;
//   * it does NOT restore "publication + marker" atomicity: it only guarantees that
//     the marker does not appear before successful publication. The "publication succeeded, marker not
//     written" window returns refusal and remains an open part of the lifecycle owner's work.
//     The added completed-training outcome record does NOT close this window and is not a
//     resumption subsystem: it only preserves the observed stage so that repeating the same
//     material does not pay for training twice or look like either success or a complete rollback.

// Selected owner identity: the binding of domain, model, and model version.
//
// Each field is named so a lesson cannot be delivered merely "by some name." The domain identifies
// the lesson's subject area; the profile identifies which ranking-principle catalogue is allowed for this
// owner; the unit identity and role identify the exact model that answered; version and registration
// sequence identify the exact state of that model that answered. State identity arrives externally
// as an opaque string: this plumbing compares it but does not compute it.
public sealed record AddressedCorrectionOwnerIdentity(
    string DomainTag,
    string Profile,
    string UnitId,
    string UnitRole,
    string Version,
    long RegistrationOrder,
    string TrainedStateIdentity);

// Identity of the actual answer to which the correction relates.
//
// This is the lesson's address. It comes from an answer already delivered, not the query text: identical query
// text for two owners is normal and cannot serve as an address.
public sealed record AddressedCorrectionResponseEvidence(
    string RunId,
    string AnsweredUnitId,
    string AnsweredDomainTag,
    string AnsweredVersion,
    long AnsweredRegistrationOrder,
    string AnsweredStateIdentity);

// Original training example from the delivery that received a correction.
//
// Why this is needed, in plain terms. The lesson writer needs more than WHO to teach and WHAT to teach:
// it also needs the QUESTION that received the answer being corrected. Without the question, the corrected lesson
// cannot be assembled; there is nothing to train on. Before this change, the question existed only in the check, where
// the writer held it in a field; the product has no such field and cannot have one, because the question
// belongs to a particular delivery, not the writer.
//
// Why the unit's raw answer and text shown to the user are separate. The raw answer is
// the trained unit's own output, and it is the training example's previous answer. The displayed
// text is what the person actually saw: that answer plus presentation explanations. Only
// the former is suitable for training, and only the latter for user confirmation; mixing them
// would train the unit on its own presentation explanations.
public sealed record AddressedCorrectionAnsweredMaterial<TOutput>(
    string DeliveryId,
    string OriginalQuery,
    TOutput UnitAnswer,
    string ShownText,
    // Actual input predicates of the delivery the user saw.
    // Null means the context was not supplied and is UNKNOWN. An empty array is a
    // known-empty context. Those two are not the same, and neither is filled from the
    // corrected answer or from an older row that happens to share the question text.
    string[]? InputPredicateIds = null);

// Request for addressed delivery of one corrective lesson.
//
// The run and feedback, together with the owner identity, form the composite delivery key, by which
// the same lesson submitted again is recognized as already applied.
//
// Delivery material is required: it brings the original training example to the lesson writer.
public sealed record AddressedCorrection<TOutput>(
    string RunId,
    string FeedbackId,
    AddressedCorrectionOwnerIdentity Owner,
    AddressedCorrectionResponseEvidence ResponseEvidence,
    AddressedCorrectionAnsweredMaterial<TOutput> AnsweredMaterial,
    string CorrectedExampleId,
    TOutput CorrectedAnswer);

// A trained corrected owner that has NOT yet been published.
//
// It exists as a separate component so expensive training is not repeated after failed
// publication: the already paid-for candidate remains with the caller alongside the refusal.
public sealed record AddressedCorrectionCandidate<TOutput>(
    AddressedCorrectionOwnerIdentity Owner,
    ILogicalUnit<string, TOutput> CorrectedUnit,
    string NextVersion);

// Receipt of a completed addressed delivery.
//
// It is durable: its presence on disk means "this lesson has already been applied." Fields before and after
// publication are separate, so the receipt shows which version answered and which version
// was published.
//
// The material binding is a separate field so repeats are recognized by UNCHANGED
// material, not just the composite key. The key carries the run, feedback, and owner position,
// but neither the original question nor corrected answer: without the binding, repeating the same feedback
// with a DIFFERENT corrected answer would return the old successful receipt and appear successful.
public sealed record AddressedCorrectionReceipt(
    string DeliveryKey,
    string RunId,
    string FeedbackId,
    string DomainTag,
    string Profile,
    string UnitId,
    string UnitRole,
    string SelectedVersion,
    long SelectedRegistrationOrder,
    string PublishedVersion,
    long PublishedRegistrationOrder,
    string CorrectedExampleId,
    // Fingerprint of this confirmation's unchanged material. An absent value means
    // UNKNOWN contents of the earlier confirmation; this is how the first receipt format is read,
    // which had no such field at all. Unknown contents are NOT reconstructed from the new
    // request: a reconstructed binding would present unrelated payload as confirmed equality.
    string? MaterialBinding)
{
    // Flag meaning "this receipt was read from disk, not created now." It is NOT written to the file:
    // disk stores the fact of application, not information about who reread it.
    public bool ReusedCompletedDelivery { get; init; }

    // True only when this file format's material binding includes the delivery's input context.
    // A v1 receipt has no binding. A v2 receipt's binding describes only the fields it already
    // stored. Neither is written as an extra line: the format name on the first line is the branch.
    // False does not mean the context was empty.
    public bool MaterialBindingIncludesInputContext { get; init; }
}

// Outcome record for ALREADY COMPLETED training whose application did not complete.
//
// Why this is a separate record rather than a receipt field. A receipt means completed application, and
// its presence on disk means "lesson applied." The outcome of incomplete application must
// persist WITHOUT becoming application; otherwise evidence of paid-for training would be lost, or
// failed publication would be marked as applied. The attempt outcome therefore lives in its own file, while
// reading the application marker still returns "not found."
//
// What this record does NOT claim, explicitly stated: it does NOT say "there was no effect" or call
// the event a complete rollback. The coordinator sees one refusal envelope from the publication boundary and
// cannot distinguish "unit not registered" from "registered, but owner lessons not committed,"
// so registration and lesson-commit outcomes are recorded as UNKNOWN after that call.
// If publication was never called, those stages are explicitly NOT STARTED.
public sealed record AddressedCorrectionTrainedAttempt(
    string DeliveryKey,
    string RunId,
    string FeedbackId,
    string CorrectedExampleId,
    // The same unchanged-material binding as in the receipt: a repeat uses it to distinguish the same
    // material from a different payload under the existing key.
    string? MaterialBinding,
    // Observed training stage. The outcome record is created only after SUCCESSFUL candidate training.
    string TrainingStage,
    // Observed unit-registration stage: not started, unknown, or reported for another owner.
    string UnitRegistrationStage,
    // Observed stage of committing the owner's lesson set.
    string OwnerLessonsStage,
    // Observed publication outcome: not started, refused, or unknown.
    string PublicationOutcome,
    // Publication-boundary refusal code, if one was reported. Absent when publication returned
    // success for an unrelated owner or was never called: neither is a publication refusal.
    string? PublicationErrorCode)
{
    // True only when this attempt format's binding includes the delivery's input context.
    // An attempt v1 binding describes only the fields it already stored. The flag is not its own
    // file line: the format name is the branch. False does not mean the context was empty, and it
    // does not turn the attempt into an applied receipt.
    public bool MaterialBindingIncludesInputContext { get; init; }
}

// Lookup result for a completed-training outcome record.
//
// A missing record is normal: no incomplete attempt existed under this key.
// It therefore returns success with Found=false, not an error.
public sealed record AddressedCorrectionTrainedAttemptLookup(
    bool Found,
    AddressedCorrectionTrainedAttempt? Attempt);

// Lookup result for a durable application marker.
//
// A missing marker is NOT refusal: it is the normal first application of a lesson. It therefore
// returns success with Found=false, not an error. The receipt is populated if and only
// if Found=true.
public sealed record AddressedCorrectionDeliveryLookup(
    bool Found,
    AddressedCorrectionReceipt? Receipt);

// Training and publication boundary. Project rule 2: external dependencies arrive through interfaces.
//
// This plumbing does not know which native training component sits behind this boundary and cannot train
// by itself. Two separate calls are needed for the word "AFTER": between paid-for training and publication,
// there is a point where publication may not occur, in which case no application marker must exist.
public interface IAddressedCorrectionWriter<TOutput>
{
    // Train the corrected candidate on EXACTLY the unit that answered.
    //
    // The selected unit arrives as an object, not a name: this proves addressed delivery,
    // because the actually invoked member receives the actual owner object, not a record about it.
    //
    // Delivery material arrives here so the original training example comes from the record of
    // a completed delivery, not a writer field: the question belongs to the delivery, not the trainer.
    OperationResult<AddressedCorrectionCandidate<TOutput>> TrainCorrectedOwner(
        ILogicalUnit<string, TOutput> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<TOutput> answeredMaterial,
        string correctedExampleId,
        TOutput correctedAnswer,
        CancellationToken cancellationToken);

    // Publish ONLY the selected owner as a new version and return its identity.
    OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<TOutput> candidate,
        CancellationToken cancellationToken);

    // Release ONLY this writer's own prepared candidate and the one publication lease stored with it.
    //
    // Publication was not started, so this action must not write a manifest, touch the registry, or train.
    // A candidate this writer did not prepare has no lease here: the call succeeds and disposes nothing.
    // The default does that no-op so existing stubs keep compiling. A writer that actually stored the
    // lease must replace this default; otherwise the pending candidate keeps the right.
    OperationResult<bool> ReleaseOwnPreparedCandidate(
        AddressedCorrectionCandidate<TOutput> candidate)
    {
        // This writer did not store a missing candidate, so no publication lease is disposed.
        if (candidate is null)
            return OperationResult<bool>.Ok(false);

        // Stubs and other writers that never stored this candidate leave every foreign lease held.
        return OperationResult<bool>.Ok(false);
    }
}

// Owner directory. Project rule 2: this plumbing obtains the owner through an interface.
public interface IAddressedCorrectionOwnerDirectory<TOutput>
{
    // Return the LIVE identity and executable object of the owner's latest version by its identity.
    OperationResult<ResolvedLogicalUnitRegistryEntry<string, TOutput>> ResolveLatestOwnerById(string unitId);
}

// Adapter from the product unit registry to the owner directory.
//
// The concrete registry is named in exactly one place, here at composition. The plumbing itself stays on
// the interface, so it can be checked against both the product registry and a substitute directory.
public sealed class LogicalUnitRegistryAddressedCorrectionDirectory<TOutput>
    : IAddressedCorrectionOwnerDirectory<TOutput>
{
    // Product unit registry. The same registry is used for reading and publishing the owner.
    private readonly InMemoryLogicalUnitRegistry _registry;

    // The adapter accepts the registry and nothing else: it has no state of its own.
    public LogicalUnitRegistryAddressedCorrectionDirectory(InMemoryLogicalUnitRegistry registry)
    {
        // The registry is required: without it, the directory could not identify any owner.
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    // Owner lookup follows the same product path as normal registry reads: the latest
    // version by registration sequence, without a separate interpretation of "latest."
    public OperationResult<ResolvedLogicalUnitRegistryEntry<string, TOutput>> ResolveLatestOwnerById(string unitId)
        => _registry.ResolveLatestById<string, TOutput>(unitId);
}

// Durable journal of completed addressed deliveries.
//
// Why it is on disk. The fact "this lesson has already been applied" must survive a restart: a marker in
// process memory disappears with the process, and restoring state from disk would allow the same
// lesson to be applied again. The marker is therefore a file.
//
// The journal's main rule: a marker appears ONLY AFTER successful publication. The original
// prototype populated the delivery set at decision time, BEFORE training, so it treated
// the lesson as delivered even on failure. That behavior is deliberately NOT carried over here.
internal static class AddressedCorrectionDeliveryJournal
{
    // Record-format name used by the journal to WRITE an application marker. It is the first file line.
    // The third format's binding includes the delivery's input context. Writing that binding under the
    // second format's name would make a reader treat a known context as unknown.
    internal const string FormatVersion = "knn-addressed-correction-delivery-v3";

    // Second record format. The journal still reads it. Its binding describes only the fields that
    // format stored: question, answers, shown text, and ids. It has no input context. The missing
    // context stays unknown; it is not filled from a later request and it is not an empty context.
    internal const string ContextFreeDeliveryFormatVersion = "knn-addressed-correction-delivery-v2";

    // Name of the FIRST record format. The journal still reads it: application markers already on disk
    // remain valid. They have no material-binding field at all, so
    // the binding read from such a file remains UNKNOWN.
    internal const string LegacyFormatVersion = "knn-addressed-correction-delivery-v1";

    // Completed-training outcome record format name written now. Its binding includes input context.
    // It is distinct from the application marker: the two cannot be confused by their first file line.
    internal const string AttemptFormatVersion = "knn-addressed-correction-delivery-attempt-v2";

    // First attempt format. The journal still reads it. Its binding describes only the fields that
    // format stored and does not name input context. Reading it still means training completed and
    // application was not confirmed; it does not become an applied receipt.
    internal const string ContextFreeAttemptFormatVersion = "knn-addressed-correction-delivery-attempt-v1";

    // Observed "candidate training completed" stage. The outcome record is created only afterward.
    internal const string TrainingCompletedStage = "train-completed";

    // Publication was never called, so neither nested write stage started.
    internal const string UnitRegistrationNotStartedStage = "unit-registration-not-started";
    internal const string OwnerLessonsNotStartedStage = "owner-lessons-not-started";
    internal const string PublicationNotStartedOutcome = "publication-not-started";

    // Observed unit-registration stage: the coordinator cannot see its outcome.
    internal const string UnitRegistrationUnknownStage = "unit-registration-unknown";

    // Observed unit-registration stage: publication returned success but named a DIFFERENT owner.
    internal const string UnitRegistrationReportedAnotherOwnerStage = "unit-registration-reported-another-owner";

    // Observed owner-lesson-set commit stage: the coordinator cannot see its outcome.
    internal const string OwnerLessonsUnknownStage = "owner-lessons-unknown";

    // Observed publication outcome: the publication boundary reported refusal.
    internal const string PublicationRefusedOutcome = "publication-refused";

    // Observed publication outcome: the result is unknown and is not declared successful.
    internal const string PublicationUnknownOutcome = "publication-outcome-unknown";

    // Journal refusal codes. Each names exactly one reason.
    internal const string WriteFailedErrorCode = "ADDRESSED_CORRECTION_JOURNAL_WRITE_FAILED";
    internal const string ReadFailedErrorCode = "ADDRESSED_CORRECTION_JOURNAL_READ_FAILED";
    internal const string MalformedErrorCode = "ADDRESSED_CORRECTION_JOURNAL_MALFORMED";
    internal const string DigestMismatchErrorCode = "ADDRESSED_CORRECTION_JOURNAL_DIGEST_MISMATCH";

    // Absent-value marker in the file: "field absent" never matches "field empty."
    private const string AbsentValueToken = "~absent";

    // Composite delivery key. Fields are encoded UNAMBIGUOUSLY: field length is declared before its bytes.
    //
    // Why not separator-based concatenation. Joining "run|feedback|owner" allows the same
    // separator inside any field to shift field boundaries, making two DIFFERENT deliveries produce one key:
    // the second lesson, not yet applied, would silently count as already applied. No boundary search is needed
    // here: the reader takes exactly the declared number of bytes.
    //
    // SHA-256 (Secure Hash Algorithm 256, a 256-bit hash algorithm) comes from this assembly's sole
    // owner of that rule rather than being computed anew here.
    internal static string ComposeDeliveryKey(
        string runId,
        string feedbackId,
        AddressedCorrectionOwnerIdentity owner)
    {
        // The stream purpose specifically names addressed delivery: the same values in a stream
        // with a different meaning produce a different key.
        var writer = new UnambiguousFieldEncoding.Writer("knn-addressed-correction-delivery-key");
        // The run and user feedback form the first half of the key.
        writer.WriteField(runId)
              .WriteField(feedbackId)
              // The second half is the selected owner identity.
              .WriteField(owner.DomainTag)
              .WriteField(owner.Profile)
              .WriteField(owner.UnitId)
              .WriteField(owner.UnitRole);
        // Version and sequence are deliberately NOT part of the key: a successful delivery itself makes
        // the previous version old, and repeating the same feedback must still be recognized afterward.
        return writer.Digest();
    }

    // ResolvePath names the exact marker file. The key is already hexadecimal, so it is safe
    // as a filename and cannot create a subdirectory.
    internal static string ResolvePath(string journalRoot, string deliveryKey)
        => Path.Combine(journalRoot, $"{deliveryKey}.delivery");

    // ResolveAttemptPath names the exact completed-training outcome file.
    //
    // The filename suffix is DIFFERENT, which is the key point here: the application marker and attempt outcome
    // sit beside each other in one directory, but application-marker reading looks only for its own suffix.
    // Writing an attempt outcome therefore does NOT turn failed publication into an applied lesson.
    internal static string ResolveAttemptPath(string journalRoot, string deliveryKey)
        => Path.Combine(journalRoot, $"{deliveryKey}.attempt");

    // MarkApplied writes an application marker and immediately reads it back.
    //
    // It may be called ONLY after successful publication: this is the meaning of "AFTER."
    internal static OperationResult<string> MarkApplied(
        string journalRoot,
        AddressedCorrectionReceipt receipt)
    {
        // Without a receipt there is nothing to write: this is missing input, not delivery refusal.
        if (receipt is null)
            return OperationResult<string>.Fail(
                "Квитанция адресной доставки обязательна для записи.",
                WriteFailedErrorCode);

        // Compute the path before any write so refusal names the exact file.
        var path = ResolvePath(journalRoot, receipt.DeliveryKey);
        try
        {
            // Create the journal directory on the first write and reuse it afterward.
            Directory.CreateDirectory(journalRoot);
            // Assemble the entire content in memory: no partially written file remains.
            File.WriteAllText(path, Render(receipt), new UTF8Encoding(false));
        }
        catch (Exception exception) when (exception is IOException or
            UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // The refusal reason names the exact path and the filesystem error's own wording.
            return OperationResult<string>.Fail(
                $"Отметку адресной доставки не удалось записать в '{path}': {exception.Message}",
                WriteFailedErrorCode);
        }

        // Read back immediately after writing: what was written must be readable.
        var readBack = TryLoadApplied(journalRoot, receipt.DeliveryKey);
        // Forward readback refusal unchanged, with its code.
        if (!readBack.IsSuccess)
            return readBack.MapError<string>();

        // The written marker must be found; otherwise the write is unproven.
        if (!readBack.Value!.Found)
            return OperationResult<string>.Fail(
                $"Отметка адресной доставки в '{path}' после записи не нашлась. Запись не доказана.",
                WriteFailedErrorCode);

        // The read values must match what was written in EVERY field.
        if (!ReceiptsMatch(receipt, readBack.Value.Receipt!))
            return OperationResult<string>.Fail(
                $"Отметка адресной доставки в '{path}' прочиталась не теми значениями, которые " +
                "записывались. Запись не доказана.",
                WriteFailedErrorCode);

        // Return the saved file's path to the caller as evidence of the write.
        return OperationResult<string>.Ok(path);
    }

    // TryLoadApplied reads the marker back and verifies its field fingerprint.
    //
    // A missing file is normal on first lesson application, so it is success with Found=false.
    internal static OperationResult<AddressedCorrectionDeliveryLookup> TryLoadApplied(
        string journalRoot,
        string deliveryKey)
    {
        // Name the path before reading so any refusal identifies the exact file.
        var path = ResolvePath(journalRoot, deliveryKey);
        string text;
        try
        {
            // No marker: the lesson can still be applied. This is not an error.
            if (!File.Exists(path))
                return OperationResult<AddressedCorrectionDeliveryLookup>.Ok(
                    new AddressedCorrectionDeliveryLookup(false, null));

            // Read the entire file: the marker is small and read in one piece.
            text = File.ReadAllText(path, Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or
            UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // An unreadable marker is refusal: silently treating the lesson as applicable is invalid here.
            return OperationResult<AddressedCorrectionDeliveryLookup>.Fail(
                $"Отметку адресной доставки из '{path}' не удалось прочитать: {exception.Message}",
                ReadFailedErrorCode);
        }

        // Parse lines in write order: the record format specifies that order unambiguously.
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        var cursor = 0;
        try
        {
            // The first line names the record format: another format is not parsed further.
            var format = NextValue(lines, ref cursor, "format");
            // The format written now: its binding includes the delivery's input context.
            var isCurrentFormat = string.Equals(format, FormatVersion, StringComparison.Ordinal);
            // The previous format still has a binding line, but that binding has no input context.
            var isContextFreeFormat = string.Equals(format, ContextFreeDeliveryFormatVersion, StringComparison.Ordinal);
            // The first format is still readable: markers already on disk remain valid.
            var isLegacyFormat = string.Equals(format, LegacyFormatVersion, StringComparison.Ordinal);
            // There is no way to parse any other format: its field order is unknown to this reader.
            if (!isCurrentFormat && !isContextFreeFormat && !isLegacyFormat)
                return OperationResult<AddressedCorrectionDeliveryLookup>.Fail(
                    $"Файл '{path}' записан видом '{format}', а не '{FormatVersion}', не " +
                    $"'{ContextFreeDeliveryFormatVersion}' и не '{LegacyFormatVersion}'.",
                    MalformedErrorCode);

            // Read fields in exactly the order in which Render wrote them.
            var storedKey = NextValue(lines, ref cursor, "deliveryKey") ?? string.Empty;
            var runId = NextValue(lines, ref cursor, "runId") ?? string.Empty;
            var feedbackId = NextValue(lines, ref cursor, "feedbackId") ?? string.Empty;
            var domainTag = NextValue(lines, ref cursor, "domainTag") ?? string.Empty;
            var profile = NextValue(lines, ref cursor, "profile") ?? string.Empty;
            var unitId = NextValue(lines, ref cursor, "unitId") ?? string.Empty;
            var unitRole = NextValue(lines, ref cursor, "unitRole") ?? string.Empty;
            var selectedVersion = NextValue(lines, ref cursor, "selectedVersion") ?? string.Empty;
            var selectedOrder = NextLong(lines, ref cursor, "selectedRegistrationOrder");
            var publishedVersion = NextValue(lines, ref cursor, "publishedVersion") ?? string.Empty;
            var publishedOrder = NextLong(lines, ref cursor, "publishedRegistrationOrder");
            var correctedExampleId = NextValue(lines, ref cursor, "correctedExampleId") ?? string.Empty;
            // Read the material binding for every format that stored the line. The first format has
            // no such field at all, so its contents stay unknown: null here means "unknown," not
            // "the material was empty." A v2 binding is present and still does not name input context.
            var materialBinding = isLegacyFormat
                ? null
                : NextValue(lines, ref cursor, "materialBinding");
            // The final field holds the fingerprint of the fields themselves.
            var storedDigest = NextValue(lines, ref cursor, "fieldsDigest") ?? string.Empty;

            // Assemble the receipt from the read values.
            var restored = new AddressedCorrectionReceipt(
                storedKey,
                runId,
                feedbackId,
                domainTag,
                profile,
                unitId,
                unitRole,
                selectedVersion,
                selectedOrder,
                publishedVersion,
                publishedOrder,
                correctedExampleId,
                materialBinding)
            {
                // Only the format written now included input context in the binding. v1 and v2 did not.
                MaterialBindingIncludesInputContext = isCurrentFormat
            };

            // Recompute the fingerprint from the READ fields and compare it with the stored one. The computation
            // rule follows the record format: the first format's fingerprint covers twelve fields
            // with its own stream purpose and cannot confirm a later format's field set. v2 and v3 share
            // the same receipt fields; the format name, not a second digest, tells whether context is inside
            // the binding.
            var recomputed = isLegacyFormat
                ? ComputeLegacyFieldsDigest(restored)
                : ComputeFieldsDigest(restored);
            if (!string.Equals(recomputed, storedDigest, StringComparison.Ordinal))
                return OperationResult<AddressedCorrectionDeliveryLookup>.Fail(
                    $"Отпечаток полей отметки в '{path}' не совпал: в файле '{storedDigest}', " +
                    $"посчитанный из прочитанных полей '{recomputed}'. Файл изменён или записан " +
                    "не полностью.",
                    DigestMismatchErrorCode);

            // The key inside the file must match the key used to find it; otherwise a marker
            // for another delivery would impersonate this one.
            if (!string.Equals(storedKey, deliveryKey, StringComparison.Ordinal))
                return OperationResult<AddressedCorrectionDeliveryLookup>.Fail(
                    $"Отметка в '{path}' записана ключом '{storedKey}', а искалась по '{deliveryKey}'.",
                    MalformedErrorCode);

            // The marker has been read and verified: the lesson is already applied.
            return OperationResult<AddressedCorrectionDeliveryLookup>.Ok(
                new AddressedCorrectionDeliveryLookup(true, restored));
        }
        catch (FormatException exception)
        {
            // Report an invalid line as a human-readable reason, not an escaping exception.
            return OperationResult<AddressedCorrectionDeliveryLookup>.Fail(
                $"Файл отметки адресной доставки '{path}' разобрать не удалось: {exception.Message}",
                MalformedErrorCode);
        }
    }

    // MarkTrainedAttempt records the outcome of already completed training and immediately reads it back.
    //
    // It may be called ONLY after successful candidate training: before training there is nothing
    // to record, and a "training completed" record would be false. This record is not an application
    // marker and does not count as applying the lesson.
    internal static OperationResult<string> MarkTrainedAttempt(
        string journalRoot,
        AddressedCorrectionTrainedAttempt attempt)
    {
        // Without a record there is nothing to write: this is missing input, not refusal.
        if (attempt is null)
            return OperationResult<string>.Fail(
                "Запись исхода завершённого обучения обязательна.",
                WriteFailedErrorCode);

        // Compute the path before any write so refusal names the exact file.
        var path = ResolveAttemptPath(journalRoot, attempt.DeliveryKey);
        try
        {
            // Create the journal directory on the first write and reuse it afterward.
            Directory.CreateDirectory(journalRoot);
            // Assemble the entire content in memory: no partially written file remains.
            File.WriteAllText(path, RenderAttempt(attempt), new UTF8Encoding(false));
        }
        catch (Exception exception) when (exception is IOException or
            UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // The refusal reason names the exact path and the filesystem error's own wording.
            return OperationResult<string>.Fail(
                $"Исход завершённого обучения не удалось записать в '{path}': {exception.Message}",
                WriteFailedErrorCode);
        }

        // Read back immediately after writing: what was written must be readable.
        var readBack = TryLoadTrainedAttempt(journalRoot, attempt.DeliveryKey);
        // Forward readback refusal unchanged, with its code.
        if (!readBack.IsSuccess)
            return readBack.MapError<string>();

        // The written outcome must be found; otherwise the write is unproven.
        if (!readBack.Value!.Found)
            return OperationResult<string>.Fail(
                $"Исход завершённого обучения в '{path}' после записи не нашёлся. Запись не доказана.",
                WriteFailedErrorCode);

        // The read values must match what was written in EVERY field.
        if (!AttemptsMatch(attempt, readBack.Value.Attempt!))
            return OperationResult<string>.Fail(
                $"Исход завершённого обучения в '{path}' прочитался не теми значениями, которые " +
                "записывались. Запись не доказана.",
                WriteFailedErrorCode);

        // Return the saved file's path to the caller as evidence of the write.
        return OperationResult<string>.Ok(path);
    }

    // TryLoadTrainedAttempt reads the completed-training outcome and verifies its field fingerprint.
    //
    // A missing file is normal: there were no incomplete attempts under this key. It is therefore
    // success with Found=false.
    internal static OperationResult<AddressedCorrectionTrainedAttemptLookup> TryLoadTrainedAttempt(
        string journalRoot,
        string deliveryKey)
    {
        // Name the path before reading so any refusal identifies the exact file.
        var path = ResolveAttemptPath(journalRoot, deliveryKey);
        string text;
        try
        {
            // No record means no incomplete attempts under this key. This is not an error.
            if (!File.Exists(path))
                return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Ok(
                    new AddressedCorrectionTrainedAttemptLookup(false, null));

            // Read the entire file: the record is small and read in one piece.
            text = File.ReadAllText(path, Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or
            UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // An unreadable record is refusal: silently treating training as never having happened is invalid.
            return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Fail(
                $"Исход завершённого обучения из '{path}' не удалось прочитать: {exception.Message}",
                ReadFailedErrorCode);
        }

        // Parse lines in write order: the record format specifies that order unambiguously.
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        var cursor = 0;
        try
        {
            // The first line names the record format: another format is not parsed further.
            var format = NextValue(lines, ref cursor, "format");
            // The format written now includes input context in the binding.
            var isCurrentAttempt = string.Equals(format, AttemptFormatVersion, StringComparison.Ordinal);
            // The previous attempt format has the same lines, but its binding has no input context.
            var isContextFreeAttempt = string.Equals(format, ContextFreeAttemptFormatVersion, StringComparison.Ordinal);
            // Any other format is not an attempt record this reader knows how to branch on.
            if (!isCurrentAttempt && !isContextFreeAttempt)
                return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Fail(
                    $"Файл '{path}' записан видом '{format}', а не '{AttemptFormatVersion}' и не " +
                    $"'{ContextFreeAttemptFormatVersion}'.",
                    MalformedErrorCode);

            // Read fields in exactly the order in which RenderAttempt wrote them.
            var storedKey = NextValue(lines, ref cursor, "deliveryKey") ?? string.Empty;
            var runId = NextValue(lines, ref cursor, "runId") ?? string.Empty;
            var feedbackId = NextValue(lines, ref cursor, "feedbackId") ?? string.Empty;
            var correctedExampleId = NextValue(lines, ref cursor, "correctedExampleId") ?? string.Empty;
            // The material binding may be absent, and it is read precisely as absence.
            var materialBinding = NextValue(lines, ref cursor, "materialBinding");
            var trainingStage = NextValue(lines, ref cursor, "trainingStage") ?? string.Empty;
            var unitRegistrationStage = NextValue(lines, ref cursor, "unitRegistrationStage") ?? string.Empty;
            var ownerLessonsStage = NextValue(lines, ref cursor, "ownerLessonsStage") ?? string.Empty;
            var publicationOutcome = NextValue(lines, ref cursor, "publicationOutcome") ?? string.Empty;
            // The publication refusal code is absent when there was no refusal at all.
            var publicationErrorCode = NextValue(lines, ref cursor, "publicationErrorCode");
            // The final field holds the fingerprint of the fields themselves.
            var storedDigest = NextValue(lines, ref cursor, "fieldsDigest") ?? string.Empty;

            // Assemble the record from the read values.
            var restored = new AddressedCorrectionTrainedAttempt(
                storedKey,
                runId,
                feedbackId,
                correctedExampleId,
                materialBinding,
                trainingStage,
                unitRegistrationStage,
                ownerLessonsStage,
                publicationOutcome,
                publicationErrorCode)
            {
                // Attempt v1 described only its stored fields. That remains "trained, not applied."
                MaterialBindingIncludesInputContext = isCurrentAttempt
            };

            // Recompute the fingerprint from the READ fields and compare it with the stored one.
            var recomputed = ComputeAttemptDigest(restored);
            if (!string.Equals(recomputed, storedDigest, StringComparison.Ordinal))
                return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Fail(
                    $"Отпечаток полей исхода обучения в '{path}' не совпал: в файле " +
                    $"'{storedDigest}', посчитанный из прочитанных полей '{recomputed}'. Файл " +
                    "изменён или записан не полностью.",
                    DigestMismatchErrorCode);

            // The key inside the file must match the key used to find it; otherwise the outcome
            // of another delivery would impersonate this one.
            if (!string.Equals(storedKey, deliveryKey, StringComparison.Ordinal))
                return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Fail(
                    $"Исход обучения в '{path}' записан ключом '{storedKey}', а искался по " +
                    $"'{deliveryKey}'.",
                    MalformedErrorCode);

            // The record has been read and verified: training already occurred under this key.
            return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Ok(
                new AddressedCorrectionTrainedAttemptLookup(true, restored));
        }
        catch (FormatException exception)
        {
            // Report an invalid line as a human-readable reason, not an escaping exception.
            return OperationResult<AddressedCorrectionTrainedAttemptLookup>.Fail(
                $"Файл исхода завершённого обучения '{path}' разобрать не удалось: {exception.Message}",
                MalformedErrorCode);
        }
    }

    // RenderAttempt assembles the outcome file content. Line order is defined here and only here.
    private static string RenderAttempt(AddressedCorrectionTrainedAttempt attempt)
    {
        // File-line accumulator.
        var builder = new StringBuilder();
        // The record format goes on the first line.
        AppendValue(builder, "format", AttemptFormatVersion);
        // Record fields follow in declaration order.
        AppendValue(builder, "deliveryKey", attempt.DeliveryKey);
        AppendValue(builder, "runId", attempt.RunId);
        AppendValue(builder, "feedbackId", attempt.FeedbackId);
        AppendValue(builder, "correctedExampleId", attempt.CorrectedExampleId);
        AppendValue(builder, "materialBinding", attempt.MaterialBinding);
        AppendValue(builder, "trainingStage", attempt.TrainingStage);
        AppendValue(builder, "unitRegistrationStage", attempt.UnitRegistrationStage);
        AppendValue(builder, "ownerLessonsStage", attempt.OwnerLessonsStage);
        AppendValue(builder, "publicationOutcome", attempt.PublicationOutcome);
        AppendValue(builder, "publicationErrorCode", attempt.PublicationErrorCode);
        // The field fingerprint goes on the final line, computed from already known values.
        AppendValue(builder, "fieldsDigest", ComputeAttemptDigest(attempt));
        // Return the complete file content as one string.
        return builder.ToString();
    }

    // ComputeAttemptDigest fingerprints the outcome record's fields under the same encoding rule.
    private static string ComputeAttemptDigest(AddressedCorrectionTrainedAttempt attempt)
    {
        // The stream purpose specifically names the training outcome: the same values in an
        // application-marker stream produce a different fingerprint.
        var writer = new UnambiguousFieldEncoding.Writer("knn-addressed-correction-delivery-attempt");
        // Fields follow record declaration order.
        writer.WriteField(attempt.DeliveryKey)
              .WriteField(attempt.RunId)
              .WriteField(attempt.FeedbackId)
              .WriteField(attempt.CorrectedExampleId)
              .WriteField(attempt.MaterialBinding)
              .WriteField(attempt.TrainingStage)
              .WriteField(attempt.UnitRegistrationStage)
              .WriteField(attempt.OwnerLessonsStage)
              .WriteField(attempt.PublicationOutcome)
              .WriteField(attempt.PublicationErrorCode);
        // Compute the fingerprint once over the entire stream.
        return writer.Digest();
    }

    // AttemptsMatch compares two outcome records across all fields. Written and read values are compared
    // this way, not by fingerprint: the fingerprint is computed from those same fields and alone is a circular
    // argument.
    private static bool AttemptsMatch(
        AddressedCorrectionTrainedAttempt written,
        AddressedCorrectionTrainedAttempt read)
        => string.Equals(written.DeliveryKey, read.DeliveryKey, StringComparison.Ordinal) &&
           string.Equals(written.RunId, read.RunId, StringComparison.Ordinal) &&
           string.Equals(written.FeedbackId, read.FeedbackId, StringComparison.Ordinal) &&
           string.Equals(written.CorrectedExampleId, read.CorrectedExampleId, StringComparison.Ordinal) &&
           string.Equals(written.MaterialBinding, read.MaterialBinding, StringComparison.Ordinal) &&
           string.Equals(written.TrainingStage, read.TrainingStage, StringComparison.Ordinal) &&
           string.Equals(written.UnitRegistrationStage, read.UnitRegistrationStage, StringComparison.Ordinal) &&
           string.Equals(written.OwnerLessonsStage, read.OwnerLessonsStage, StringComparison.Ordinal) &&
           string.Equals(written.PublicationOutcome, read.PublicationOutcome, StringComparison.Ordinal) &&
           string.Equals(written.PublicationErrorCode, read.PublicationErrorCode, StringComparison.Ordinal) &&
           // The context branch is part of the read meaning. A v2 attempt must not read back as v1.
           written.MaterialBindingIncludesInputContext == read.MaterialBindingIncludesInputContext;

    // Render assembles file content. Line order is defined here and only here.
    private static string Render(AddressedCorrectionReceipt receipt)
    {
        // File-line accumulator.
        var builder = new StringBuilder();
        // The record format goes on the first line.
        AppendValue(builder, "format", FormatVersion);
        // Receipt fields follow in declaration order.
        AppendValue(builder, "deliveryKey", receipt.DeliveryKey);
        AppendValue(builder, "runId", receipt.RunId);
        AppendValue(builder, "feedbackId", receipt.FeedbackId);
        AppendValue(builder, "domainTag", receipt.DomainTag);
        AppendValue(builder, "profile", receipt.Profile);
        AppendValue(builder, "unitId", receipt.UnitId);
        AppendValue(builder, "unitRole", receipt.UnitRole);
        AppendValue(builder, "selectedVersion", receipt.SelectedVersion);
        AppendLong(builder, "selectedRegistrationOrder", receipt.SelectedRegistrationOrder);
        AppendValue(builder, "publishedVersion", receipt.PublishedVersion);
        AppendLong(builder, "publishedRegistrationOrder", receipt.PublishedRegistrationOrder);
        AppendValue(builder, "correctedExampleId", receipt.CorrectedExampleId);
        // The unchanged-material binding gets its own line. Its absence is recorded
        // with its own marker and therefore never matches an empty value.
        AppendValue(builder, "materialBinding", receipt.MaterialBinding);
        // The field fingerprint goes on the final line, computed from already known values.
        AppendValue(builder, "fieldsDigest", ComputeFieldsDigest(receipt));
        // Return the complete file content as one string.
        return builder.ToString();
    }

    // ComputeFieldsDigest fingerprints the SECOND record format's fields using the same sole
    // owner of the unambiguous encoding rule: field length before its bytes.
    private static string ComputeFieldsDigest(AddressedCorrectionReceipt receipt)
    {
        // The stream purpose specifically names the second-format delivery marker. It differs from
        // the first format's purpose DELIBERATELY: otherwise a fingerprint computed over twelve fields
        // could confirm a thirteen-field record, allowing a substituted binding to pass verification.
        var writer = new UnambiguousFieldEncoding.Writer("knn-addressed-correction-delivery-receipt-v2");
        // Fields follow receipt declaration order.
        writer.WriteField(receipt.DeliveryKey)
              .WriteField(receipt.RunId)
              .WriteField(receipt.FeedbackId)
              .WriteField(receipt.DomainTag)
              .WriteField(receipt.Profile)
              .WriteField(receipt.UnitId)
              .WriteField(receipt.UnitRole)
              .WriteField(receipt.SelectedVersion)
              // Sequence numbers use their invariant textual form: a count field in the stream
              // stores four bytes, while the registration sequence is longer than four bytes.
              .WriteField(receipt.SelectedRegistrationOrder.ToString(CultureInfo.InvariantCulture))
              .WriteField(receipt.PublishedVersion)
              .WriteField(receipt.PublishedRegistrationOrder.ToString(CultureInfo.InvariantCulture))
              .WriteField(receipt.CorrectedExampleId)
              // The material binding enters the fingerprint last: substituting its value in the file
              // no longer matches the fingerprint.
              .WriteField(receipt.MaterialBinding);
        // Compute the fingerprint once over the entire stream.
        return writer.Digest();
    }

    // ComputeLegacyFieldsDigest fingerprints the FIRST record format's fields.
    //
    // It exists only to read markers already on disk: they had their own computation
    // rule, twelve fields and their own stream purpose. Not one byte of the binding field enters here,
    // because those files did not contain it.
    private static string ComputeLegacyFieldsDigest(AddressedCorrectionReceipt receipt)
    {
        // The stream purpose is unchanged; otherwise already written markers would stop matching.
        var writer = new UnambiguousFieldEncoding.Writer("knn-addressed-correction-delivery-receipt");
        // Twelve fields in the original receipt declaration order.
        writer.WriteField(receipt.DeliveryKey)
              .WriteField(receipt.RunId)
              .WriteField(receipt.FeedbackId)
              .WriteField(receipt.DomainTag)
              .WriteField(receipt.Profile)
              .WriteField(receipt.UnitId)
              .WriteField(receipt.UnitRole)
              .WriteField(receipt.SelectedVersion)
              .WriteField(receipt.SelectedRegistrationOrder.ToString(CultureInfo.InvariantCulture))
              .WriteField(receipt.PublishedVersion)
              .WriteField(receipt.PublishedRegistrationOrder.ToString(CultureInfo.InvariantCulture))
              .WriteField(receipt.CorrectedExampleId);
        // Compute the fingerprint once over the entire stream.
        return writer.Digest();
    }

    // ReceiptsMatch compares two receipts across all fields. Written and read values are compared this
    // way, not by fingerprint: the fingerprint is computed from the same fields and alone is a circular argument.
    private static bool ReceiptsMatch(
        AddressedCorrectionReceipt written,
        AddressedCorrectionReceipt read)
        => string.Equals(written.DeliveryKey, read.DeliveryKey, StringComparison.Ordinal) &&
           string.Equals(written.RunId, read.RunId, StringComparison.Ordinal) &&
           string.Equals(written.FeedbackId, read.FeedbackId, StringComparison.Ordinal) &&
           string.Equals(written.DomainTag, read.DomainTag, StringComparison.Ordinal) &&
           string.Equals(written.Profile, read.Profile, StringComparison.Ordinal) &&
           string.Equals(written.UnitId, read.UnitId, StringComparison.Ordinal) &&
           string.Equals(written.UnitRole, read.UnitRole, StringComparison.Ordinal) &&
           string.Equals(written.SelectedVersion, read.SelectedVersion, StringComparison.Ordinal) &&
           written.SelectedRegistrationOrder == read.SelectedRegistrationOrder &&
           string.Equals(written.PublishedVersion, read.PublishedVersion, StringComparison.Ordinal) &&
           written.PublishedRegistrationOrder == read.PublishedRegistrationOrder &&
           string.Equals(written.CorrectedExampleId, read.CorrectedExampleId, StringComparison.Ordinal) &&
           // The material binding uses the same byte-for-byte comparison. An absent value
           // matches only absence; otherwise a written binding could be read as
           // unknown, causing a missing-binding refusal on a repeat of a fresh record.
           string.Equals(written.MaterialBinding, read.MaterialBinding, StringComparison.Ordinal) &&
           // The context branch is part of the read meaning. A v3 receipt must not read back as v2.
           written.MaterialBindingIncludesInputContext == read.MaterialBindingIncludesInputContext;

    // AppendValue writes one line: "name, tab, encoded value."
    private static void AppendValue(StringBuilder builder, string name, string? value)
        // Encode the value so a newline inside it does not create a new file line.
        => builder.Append(name).Append('\t').Append(Encode(value)).Append('\n');

    // AppendLong writes a long integer in invariant form, independent of the machine's language.
    private static void AppendLong(StringBuilder builder, string name, long value)
        => AppendValue(builder, name, value.ToString(CultureInfo.InvariantCulture));

    // NextValue takes the next line, verifies its name, and returns the decoded value.
    private static string? NextValue(string[] lines, ref int cursor, string expectedName)
    {
        // Running out of lines means an incomplete file.
        if (cursor >= lines.Length)
            throw new FormatException($"поле '{expectedName}' отсутствует: файл кончился");

        // Split the line at exactly the first tab: tabs in the value are already encoded.
        var line = lines[cursor++];
        var separator = line.IndexOf('\t');
        if (separator < 0)
            throw new FormatException($"строка поля '{expectedName}' не содержит разделителя");

        // The field name must match the expected one; otherwise field order is wrong.
        var name = line[..separator];
        if (!string.Equals(name, expectedName, StringComparison.Ordinal))
            throw new FormatException($"ожидалось поле '{expectedName}', прочитано '{name}'");

        // Decode the value using the inverse rule.
        return Decode(line[(separator + 1)..]);
    }

    // NextLong reads a long integer using the same pair of rules.
    private static long NextLong(string[] lines, ref int cursor, string expectedName)
    {
        // Read the value as text and parse it in invariant form.
        var value = NextValue(lines, ref cursor, expectedName);
        if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            throw new FormatException($"поле '{expectedName}' не является целым числом");

        // Return the parsed number to the caller.
        return parsed;
    }

    // Encode encodes the value so neither a newline nor a tab inside it becomes
    // a file-line or field boundary.
    private static string Encode(string? value)
    {
        // An absent value carries its own marker and does not match an empty string.
        if (value is null)
            return AbsentValueToken;

        // Escape the backslash itself first; otherwise it could not be distinguished.
        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal);
    }

    // Decode restores the value using the inverse rule, character by character.
    private static string? Decode(string encoded)
    {
        // Read the absence marker back precisely as an absent value.
        if (string.Equals(encoded, AbsentValueToken, StringComparison.Ordinal))
            return null;

        // Decoded-value accumulator.
        var builder = new StringBuilder(encoded.Length);
        for (var index = 0; index < encoded.Length; index++)
        {
            // Copy an ordinary character unchanged.
            if (encoded[index] != '\\')
            {
                builder.Append(encoded[index]);
                continue;
            }

            // A trailing backslash means an invalid record.
            if (index + 1 >= encoded.Length)
                throw new FormatException("незавершённое экранирование в значении поля");

            // The next character identifies exactly what was encoded.
            index++;
            builder.Append(encoded[index] switch
            {
                '\\' => '\\',
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                _ => throw new FormatException("неизвестное экранирование в значении поля")
            });
        }

        // Return the completed value to the caller.
        return builder.ToString();
    }
}

// Plumbing for addressed delivery of a corrective lesson.
//
// Check order is defined here and only here because order is part of the contract. The two places where
// order matters are explicitly named below: the durable marker is read BEFORE judging a
// stale version and written AFTER successful publication.
public sealed class KnnAddressedCorrectionCoordinator<TOutput>
{
    // Plumbing refusal codes. Each names exactly one reason why a lesson was not delivered.
    public const string RequestRequiredErrorCode = "ADDRESSED_CORRECTION_REQUEST_REQUIRED";
    public const string RunRequiredErrorCode = "ADDRESSED_CORRECTION_RUN_REQUIRED";
    public const string FeedbackRequiredErrorCode = "ADDRESSED_CORRECTION_FEEDBACK_REQUIRED";
    public const string OwnerRequiredErrorCode = "ADDRESSED_CORRECTION_OWNER_REQUIRED";
    public const string MaterialRequiredErrorCode = "ADDRESSED_CORRECTION_MATERIAL_REQUIRED";
    public const string AnsweredMaterialRequiredErrorCode = "ADDRESSED_CORRECTION_ANSWERED_MATERIAL_REQUIRED";
    public const string AnswerFromAnotherRunErrorCode = "ADDRESSED_CORRECTION_ANSWER_FROM_ANOTHER_RUN";
    public const string ForeignResponseEvidenceErrorCode = "ADDRESSED_CORRECTION_FOREIGN_RESPONSE_EVIDENCE";
    public const string UnknownSelectedOwnerErrorCode = "ADDRESSED_CORRECTION_UNKNOWN_SELECTED_OWNER";
    public const string ForeignOwnerDomainErrorCode = "ADDRESSED_CORRECTION_FOREIGN_OWNER_DOMAIN";
    public const string ForeignOwnerProfileErrorCode = "ADDRESSED_CORRECTION_FOREIGN_OWNER_PROFILE";
    public const string ForeignOwnerRoleErrorCode = "ADDRESSED_CORRECTION_FOREIGN_OWNER_ROLE";
    public const string StaleSelectedVersionErrorCode = "ADDRESSED_CORRECTION_STALE_SELECTED_VERSION";
    public const string OwnerMovedBeforePublicationErrorCode = "ADDRESSED_CORRECTION_OWNER_MOVED_BEFORE_PUBLICATION";
    public const string PublishedOtherOwnerErrorCode = "ADDRESSED_CORRECTION_PUBLISHED_OTHER_OWNER";
    public const string CancelledErrorCode = "ADDRESSED_CORRECTION_CANCELLED";
    // DIFFERENT correction material arrived under the existing key: it is new payload, not a repeat.
    public const string ReplayMaterialConflictErrorCode = "ADDRESSED_CORRECTION_REPLAY_MATERIAL_CONFLICT";
    // The earlier record has no material binding: there is no basis to verify an exact repeat.
    public const string ReplayMaterialBindingMissingErrorCode = "ADDRESSED_CORRECTION_REPLAY_MATERIAL_BINDING_MISSING";
    // The saved binding describes only the fields that format stored. Its input context is unknown.
    public const string ReplayMaterialContextUnknownErrorCode = "ADDRESSED_CORRECTION_REPLAY_MATERIAL_CONTEXT_UNKNOWN";
    // This request did not bring the delivery's input context. Unknown is not known-empty.
    public const string AnsweredMaterialContextUnknownErrorCode = "ADDRESSED_CORRECTION_ANSWERED_CONTEXT_UNKNOWN";
    // No canonical content snapshot exists for this answer type: payload equality cannot be proven.
    public const string ReplayMaterialBindingUnsupportedErrorCode = "ADDRESSED_CORRECTION_REPLAY_MATERIAL_BINDING_UNSUPPORTED";
    // Training on this material already completed, but application did not: publication was refused.
    public const string TrainedNotAppliedAfterPublicationFailureErrorCode = "ADDRESSED_CORRECTION_TRAINED_NOT_APPLIED_AFTER_PUBLICATION_FAILURE";
    // Training on this material already completed, but the publication outcome remained unknown.
    public const string TrainedNotAppliedUnknownPublicationErrorCode = "ADDRESSED_CORRECTION_TRAINED_NOT_APPLIED_UNKNOWN_PUBLICATION_STATE";
    // Training completed, but a failed owner recheck prevented publication from starting.
    public const string TrainedNotAppliedPublicationNotStartedErrorCode = "ADDRESSED_CORRECTION_TRAINED_NOT_APPLIED_PUBLICATION_NOT_STARTED";

    // Owner directory: the source of the selected model's LIVE identity for this plumbing.
    private readonly IAddressedCorrectionOwnerDirectory<TOutput> _directory;
    // Training and publication boundary: who actually trains the selected owner.
    private readonly IAddressedCorrectionWriter<TOutput> _writer;
    // Durable application-marker directory. This makes deduplication persistent.
    private readonly string _journalRoot;

    // This plumbing is assembled from two interfaces and one directory: it has no trained state of its
    // own and must not have any.
    public KnnAddressedCorrectionCoordinator(
        IAddressedCorrectionOwnerDirectory<TOutput> directory,
        IAddressedCorrectionWriter<TOutput> writer,
        string journalRoot)
    {
        // The owner directory is required: without it, the addressee's live version cannot be determined.
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        // The training boundary is required: the plumbing itself does not train.
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        // The marker directory is required: without it, deduplication would live in process memory.
        _journalRoot = string.IsNullOrWhiteSpace(journalRoot)
            ? throw new ArgumentException("Каталог журнала адресных доставок обязателен.", nameof(journalRoot))
            : journalRoot;
    }

    // Apply one corrective lesson to the SELECTED owner.
    public async Task<OperationResult<AddressedCorrectionReceipt>> ApplyAsync(
        AddressedCorrection<TOutput> request,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation through the shared envelope before any work.
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<AddressedCorrectionReceipt>.Fail("Отменено.", CancelledErrorCode);

        // Step 0. Request shape. Empty required fields mean missing input, not lesson refusal.
        var shape = ValidateShape(request);
        // Return shape refusal unchanged: neither training nor a marker has occurred.
        if (!shape.IsSuccess)
            return shape.MapError<AddressedCorrectionReceipt>();

        // Read the selected owner identity and actual answer identity once.
        var owner = request.Owner;
        var evidence = request.ResponseEvidence;

        // Step 1. Take the lesson address from the ACTUAL answer, not query text.
        // This feedback cannot correct another run's answer: that answer belongs to a different trace.
        if (!string.Equals(evidence.RunId, request.RunId, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Ответ принадлежит запуску '{evidence.RunId}', а исправление пришло с запуском " +
                $"'{request.RunId}'.",
                AnswerFromAnotherRunErrorCode);

        // The answer identity must name exactly the owner addressed by the lesson: model,
        // domain, version, and registration sequence.
        if (!string.Equals(evidence.AnsweredUnitId, owner.UnitId, StringComparison.Ordinal) ||
            !string.Equals(evidence.AnsweredDomainTag, owner.DomainTag, StringComparison.Ordinal) ||
            !string.Equals(evidence.AnsweredVersion, owner.Version, StringComparison.Ordinal) ||
            evidence.AnsweredRegistrationOrder != owner.RegistrationOrder ||
            // State identity travels with the answer. This plumbing COMPARES it but does not
            // compute it: this does NOT prove byte-for-byte state preservation.
            !string.Equals(evidence.AnsweredStateIdentity, owner.TrainedStateIdentity, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Опознание ответа ('{evidence.AnsweredUnitId}'/'{evidence.AnsweredDomainTag}'/" +
                $"'{evidence.AnsweredVersion}'/{evidence.AnsweredRegistrationOrder}) не совпадает с " +
                $"выбранным владельцем ('{owner.UnitId}'/'{owner.DomainTag}'/'{owner.Version}'/" +
                $"{owner.RegistrationOrder}).",
                ForeignResponseEvidenceErrorCode);

        // Step 2. Read the owner's live identity from the directory by its model identity.
        var resolved = _directory.ResolveLatestOwnerById(owner.UnitId);
        // An unknown owner is refused BEFORE training: both memories remain unchanged.
        if (!resolved.IsSuccess)
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Выбранного владельца '{owner.UnitId}' в справочнике нет: {resolved.ErrorMessage}",
                UnknownSelectedOwnerErrorCode);

        // Take the owner's live descriptor and executable object from ONE directory record.
        var live = resolved.Value!.Descriptor;

        // This feedback does not correct a different domain: domain is part of the binding, not a hint.
        if (!string.Equals(live.DomainTag, owner.DomainTag, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Владелец '{owner.UnitId}' живёт в домене '{live.DomainTag}', а урок адресован " +
                $"домену '{owner.DomainTag}'.",
                ForeignOwnerDomainErrorCode);

        // The ranking-principle catalogue profile must match the owner's domain. This is the same
        // product invariant by which the trained unit rejects a catalogue with a different profile.
        if (!string.Equals(owner.Profile, live.DomainTag, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Профиль '{owner.Profile}' не совпадает с доменом владельца '{live.DomainTag}'.",
                ForeignOwnerProfileErrorCode);

        // The role is the position the owner occupies. A different role means a different addressee.
        if (!string.Equals(live.UnitRole, owner.UnitRole, StringComparison.Ordinal))
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Владелец '{owner.UnitId}' занимает роль '{live.UnitRole}', а урок адресован роли " +
                $"'{owner.UnitRole}'.",
                ForeignOwnerRoleErrorCode);

        // Compute the composite delivery key with unambiguous encoding, not string concatenation.
        var deliveryKey = AddressedCorrectionDeliveryJournal.ComposeDeliveryKey(
            request.RunId,
            request.FeedbackId,
            owner);

        // Compute the binding to this feedback's UNCHANGED material here, once per call.
        //
        // No field of the owner's live version enters the binding, necessarily: a successful
        // lesson itself makes the old version stale, while a valid exact repeat must still work after
        // that change. State identity comes from the saved delivery, not the directory.
        // The delivery's input context enters the same binding. A missing context is not hashed as empty.
        var materialBinding = TryComposeMaterialBinding(request);

        // Step 3. Read the durable application marker HERE, before judging the stale version.
        //
        // Why this order. A successful delivery itself makes the previous version old. If
        // staleness were checked first, repeating the same feedback would receive "version
        // stale" instead of the old receipt, giving the caller, unable to find a receipt, a reason
        // to train again. Therefore recognize an already applied lesson first.
        var applied = AddressedCorrectionDeliveryJournal.TryLoadApplied(_journalRoot, deliveryKey);
        // An unreadable journal is refusal: silently treating the lesson as applicable is invalid.
        if (!applied.IsSuccess)
            return applied.MapError<AddressedCorrectionReceipt>();

        // An application marker already exists under this key.
        if (applied.Value!.Found)
        {
            // Read the earlier receipt once: use it both to compare material and to respond.
            var priorReceipt = applied.Value.Receipt!;
            // Describe the prior application in human-readable terms for any refusal below. These words
            // PRESERVE the fact of application: refusal does not undo the already applied lesson.
            var priorDescription =
                $"прежнее применение сохранено: обращение '{priorReceipt.FeedbackId}' владельца " +
                $"'{priorReceipt.UnitId}' исправило строку урока '{priorReceipt.CorrectedExampleId}' " +
                $"и опубликовало версию '{priorReceipt.PublishedVersion}' (порядок " +
                $"{priorReceipt.PublishedRegistrationOrder})";
            // Verify repeat exactness BEFORE training and BEFORE publication.
            var verified = VerifyReplayMaterial(
                priorReceipt.MaterialBinding,
                priorReceipt.MaterialBindingIncludesInputContext,
                materialBinding,
                priorDescription);
            // Unverifiable exactness and a different payload return their named refusals. The application
            // marker is NOT deleted or extended: disk content remains as it was.
            if (!verified.IsSuccess)
                return verified.MapError<AddressedCorrectionReceipt>();

            // The material is identical: this is an exact repeat. The explicit idempotent outcome is the previous receipt with
            // a "reread from disk" flag, without training or publication.
            return OperationResult<AddressedCorrectionReceipt>.Ok(
                priorReceipt with { ReusedCompletedDelivery = true });
        }

        // Step 3A. Read the outcome of ALREADY COMPLETED training here too, before judging a stale
        // version and before training.
        //
        // Why here. Training has already been paid for, but application did not complete. Without this record,
        // repeating the same material would reach the training boundary again and train twice. This record is not an application
        // marker, so the read above still returned "not found."
        var attempt = AddressedCorrectionDeliveryJournal.TryLoadTrainedAttempt(_journalRoot, deliveryKey);
        // An unreadable outcome record is refusal: silently assuming training never happened is invalid.
        if (!attempt.IsSuccess)
            return attempt.MapError<AddressedCorrectionReceipt>();

        // Training already occurred under this key, but application did not complete.
        if (attempt.Value!.Found)
        {
            // Read the previous outcome record once.
            var priorAttempt = attempt.Value.Attempt!;
            // Describe observed stages in human-readable terms. The event is NOT called a full rollback
            // or an absence of effects: report the stored stages without guessing later effects.
            var stageDescription =
                $"обучение этого материала уже выполнено (этап '{priorAttempt.TrainingStage}'), " +
                $"исход публикации — '{priorAttempt.PublicationOutcome}', регистрация единицы — " +
                $"'{priorAttempt.UnitRegistrationStage}', закрепление уроков владельца — " +
                $"'{priorAttempt.OwnerLessonsStage}'";
            // Verify repeat exactness under the same rule as for the application marker.
            // This record stays "training completed, application not confirmed" even when the old
            // binding cannot prove the new context.
            var verified = VerifyReplayMaterial(
                priorAttempt.MaterialBinding,
                priorAttempt.MaterialBindingIncludesInputContext,
                materialBinding,
                stageDescription);
            // A different payload under the existing key causes a conflict here too: the outcome record does not make
            // unrelated material a repeat.
            if (!verified.IsSuccess)
                return verified.MapError<AddressedCorrectionReceipt>();

            // The material is identical: return the NAMED terminal outcome "training completed,
            // application incomplete." Do not call the training boundary again or mark the lesson
            // as applied.
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Повтор обращения '{request.FeedbackId}' владельца '{owner.UnitId}' не выполняет " +
                $"обучение второй раз: {stageDescription}. Применение урока не подтверждено, " +
                "поэтому ни отметки применения, ни успеха здесь нет; новое обучение допустимо " +
                "только отдельно назначенной попыткой с учтённой дозой." +
                (priorAttempt.PublicationErrorCode is null
                    ? string.Empty
                    : $" Прежний отказ публикации: '{priorAttempt.PublicationErrorCode}'."),
                priorAttempt.PublicationOutcome switch
                {
                    AddressedCorrectionDeliveryJournal.PublicationNotStartedOutcome
                        => TrainedNotAppliedPublicationNotStartedErrorCode,
                    AddressedCorrectionDeliveryJournal.PublicationRefusedOutcome
                        => TrainedNotAppliedAfterPublicationFailureErrorCode,
                    _ => TrainedNotAppliedUnknownPublicationErrorCode
                });
        }

        // The producer did not supply this delivery's input context. Refuse before training.
        // Do not treat that absence as an empty context, and do not borrow a context from the
        // corrected answer, from expected gold, or from an older row with the same question text.
        if (materialBinding.ContextUnknown)
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                "Фактический входной контекст выдачи не передан. Неизвестный контекст не равен явно " +
                "пустому и не берётся из исправленного ответа, ожидаемого эталона или старой строки " +
                "только потому, что текст вопроса совпал. Обучение не выполняется.",
                AnsweredMaterialContextUnknownErrorCode);

        // Step 4. Reject a stale version BEFORE training: the lesson concerned a different state.
        if (!string.Equals(live.Version, owner.Version, StringComparison.Ordinal) ||
            live.RegistrationOrder != owner.RegistrationOrder)
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Выбранная версия владельца '{owner.Version}' (порядок {owner.RegistrationOrder}) " +
                $"уже не живая: в справочнике '{live.Version}' (порядок {live.RegistrationOrder}).",
                StaleSelectedVersionErrorCode);

        // Step 5. Train the corrected candidate. Pass the selected unit as the OBJECT from the same
        // directory record as its descriptor: addressed delivery is proven by the actually
        // invoked member, not field records.
        var candidate = _writer.TrainCorrectedOwner(
            resolved.Value.Unit,
            owner,
            // Pass delivery material unchanged: the original question and previous unit answer
            // come from the completed-delivery record, not the writer's fields.
            request.AnsweredMaterial,
            request.CorrectedExampleId,
            request.CorrectedAnswer,
            cancellationToken);

        // Return training refusal unchanged. NO application marker appears, so
        // the lesson remains applicable: this is the meaning of "AFTER."
        if (!candidate.IsSuccess)
            return candidate.MapError<AddressedCorrectionReceipt>();

        // Step 6. Before publication, read the owner's live identity AGAIN: another writer may have
        // changed it during training.
        var recheck = _directory.ResolveLatestOwnerById(owner.UnitId);
        // A failed recheck stops publication, but cannot erase the completed training.
        if (!recheck.IsSuccess)
        {
            // Publish was never called: none of its nested stages can be claimed as attempted.
            // Both returns leave through this same local exit, so the prepared candidate is released either way.
            try
            {
                // Write the unstarted-publication outcome. A write or read-back failure stays a journal refusal.
                var recordedRecheck = RecordTrainedAttempt(
                    deliveryKey,
                    request,
                    materialBinding.Binding,
                    AddressedCorrectionDeliveryJournal.PublicationNotStartedOutcome,
                    AddressedCorrectionDeliveryJournal.UnitRegistrationNotStartedStage,
                    AddressedCorrectionDeliveryJournal.OwnerLessonsNotStartedStage,
                    publicationErrorCode: null);
                // A persistence failure must remain visible. A failed write does not prove that
                // repeat-training protection was stored, so replay of this material stays unprotected.
                if (!recordedRecheck.IsSuccess)
                    // Keep this journal code and message. Releasing the candidate must not replace them.
                    return recordedRecheck.MapError<AddressedCorrectionReceipt>();

                // The journal write and its read-back both succeeded. Keep the original lookup refusal.
                return OperationResult<AddressedCorrectionReceipt>.Fail(
                    $"Выбранного владельца '{owner.UnitId}' перед публикацией в справочнике нет: " +
                    $"{recheck.ErrorMessage}",
                    OwnerMovedBeforePublicationErrorCode);
            }
            // Release runs when the journal write succeeds and when the write or its read-back fails.
            // The release result is not returned, and a failed write is not a stored attempt.
            finally
            {
                // Drop only this writer's prepared candidate and the one publication lease stored with it.
                _writer.ReleaseOwnPreparedCandidate(candidate.Value!);
            }
        }

        // A moved owner means another publication occurred between training and ours: cancel publication,
        // leave the paid-for candidate with the caller, and prohibit repeated training.
        // No application marker appears; the lesson remains applicable.
        if (!string.Equals(recheck.Value!.Descriptor.Version, owner.Version, StringComparison.Ordinal) ||
            recheck.Value.Descriptor.RegistrationOrder != owner.RegistrationOrder)
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Владельца '{owner.UnitId}' между обучением и публикацией сменил другой писатель: " +
                $"было '{owner.Version}' (порядок {owner.RegistrationOrder}), стало " +
                $"'{recheck.Value.Descriptor.Version}' (порядок " +
                $"{recheck.Value.Descriptor.RegistrationOrder}).",
                OwnerMovedBeforePublicationErrorCode);

        // Step 7. Publish ONLY the selected owner as a new version.
        var published = _writer.PublishCorrectedOwner(candidate.Value!, cancellationToken);
        // Publication refusal: training is already paid for, so its outcome is RECORDED while an application
        // marker still does NOT appear.
        if (!published.IsSuccess)
        {
            // Observed outcome: training completed, publication reported refusal, and unit-registration
            // and owner-lesson-commit outcomes are UNKNOWN to the coordinator. Behind the publication boundary,
            // version registration and lesson-set commit are two steps; if the second fails,
            // the version remains published, so this cannot be called a complete rollback or
            // absence of effects.
            var recordedRefusal = RecordTrainedAttempt(
                deliveryKey,
                request,
                materialBinding.Binding,
                AddressedCorrectionDeliveryJournal.PublicationRefusedOutcome,
                AddressedCorrectionDeliveryJournal.UnitRegistrationUnknownStage,
                AddressedCorrectionDeliveryJournal.OwnerLessonsUnknownStage,
                published.ErrorCode);
            // Do not hide failure to record the outcome: without it, a repeat could reach training again,
            // and the caller must know that this protection is absent on disk.
            if (!recordedRefusal.IsSuccess)
                return recordedRefusal.MapError<AddressedCorrectionReceipt>();

            // Return publication refusal itself unchanged, with its own code.
            return published.MapError<AddressedCorrectionReceipt>();
        }

        // The published owner must be the same owner; otherwise the lesson reached neighboring memory.
        if (!string.Equals(published.Value!.UnitId, owner.UnitId, StringComparison.Ordinal) ||
            !string.Equals(published.Value.DomainTag, owner.DomainTag, StringComparison.Ordinal) ||
            !string.Equals(published.Value.UnitRole, owner.UnitRole, StringComparison.Ordinal))
        {
            // Publication returned SUCCESS here but named another owner: the coordinator does not know what
            // was published or where. Record an unknown outcome, do not declare success,
            // and prohibit repeated training on this material.
            var recordedForeign = RecordTrainedAttempt(
                deliveryKey,
                request,
                materialBinding.Binding,
                AddressedCorrectionDeliveryJournal.PublicationUnknownOutcome,
                AddressedCorrectionDeliveryJournal.UnitRegistrationReportedAnotherOwnerStage,
                AddressedCorrectionDeliveryJournal.OwnerLessonsUnknownStage,
                // There was no publication refusal at all, so this outcome has no refusal code.
                publicationErrorCode: null);
            // Return outcome-recording failure with its own code for the same reason as above.
            if (!recordedForeign.IsSuccess)
                return recordedForeign.MapError<AddressedCorrectionReceipt>();

            // The refusal itself names both owners: the lesson addressee and the reported owner.
            return OperationResult<AddressedCorrectionReceipt>.Fail(
                $"Опубликован владелец '{published.Value.UnitId}'/'{published.Value.DomainTag}'/" +
                $"'{published.Value.UnitRole}', а урок адресован '{owner.UnitId}'/'{owner.DomainTag}'/" +
                $"'{owner.UnitRole}'.",
                PublishedOtherOwnerErrorCode);
        }

        // Assemble the receipt from identities BEFORE and AFTER publication.
        var receipt = new AddressedCorrectionReceipt(
            deliveryKey,
            request.RunId,
            request.FeedbackId,
            owner.DomainTag,
            owner.Profile,
            owner.UnitId,
            owner.UnitRole,
            owner.Version,
            owner.RegistrationOrder,
            published.Value.Version,
            published.Value.RegistrationOrder,
            request.CorrectedExampleId,
            // Put the unchanged-material binding in the receipt: a future repeat uses it
            // to distinguish an exact repeat from a different payload under the same key.
            materialBinding.Binding)
        {
            // This receipt is the format whose binding includes input context.
            MaterialBindingIncludesInputContext = true
        };

        // Step 8. ONLY NOW, after completed publication, write the application marker to disk.
        // A marker before training is precisely the prototype behavior NOT carried over here: it counted
        // a lesson as delivered even when delivery did not occur.
        var marked = AddressedCorrectionDeliveryJournal.MarkApplied(_journalRoot, receipt);
        // Do not hide marker-write failure: publication occurred, and the caller must
        // know that no durable application indicator exists.
        if (!marked.IsSuccess)
            return marked.MapError<AddressedCorrectionReceipt>();

        // Step 9. Delivery completed: return the receipt to the caller; the same receipt is on disk.
        return await Task.FromResult(OperationResult<AddressedCorrectionReceipt>.Ok(receipt));
    }

    // One attempt to bind feedback to its complete unchanged material.
    //
    // Binding is the fingerprint when both answer snapshots and the input context exist.
    // ContextUnknown means the producer did not supply the delivery context. That is not an empty
    // context, and it is not an unsupported answer type. A null Binding with ContextUnknown false
    // means this answer type has no canonical snapshot.
    private readonly record struct ReplayMaterialBinding(string? Binding, bool ContextUnknown);

    // TryComposeMaterialBinding binds feedback to its complete UNCHANGED material.
    //
    // What enters the binding and why. State identity from the saved delivery: the same
    // feedback for one owner could concern different answering states,
    // while version and sequence deliberately do not enter the composite key. Delivery identity, original
    // question, previous unit answer, text shown to the user, and the actual input predicates
    // constitute the material of the completed delivery. Corrected-row identity and corrected answer
    // constitute the correction itself. No field of the owner's live version enters here: a valid exact
    // repeat must still work after a successful lesson makes the previous version old.
    //
    // A known-empty predicate list is a count of zero. A missing list is not hashed at all, so it
    // cannot match that zero. An absent binding with ContextUnknown false means no canonical content
    // snapshot exists for this answer type. It does NOT mean "material is empty."
    private static ReplayMaterialBinding TryComposeMaterialBinding(AddressedCorrection<TOutput> request)
    {
        // The delivery context is required before any fingerprint. Null is unknown, not empty.
        var deliveredContext = request.AnsweredMaterial.InputPredicateIds;
        if (deliveredContext is null)
            return new ReplayMaterialBinding(null, true);

        // Snapshot of the previous unit answer. An absent snapshot stops computation immediately.
        var previousAnswer = TryComposeAnswerSnapshot(request.AnsweredMaterial.UnitAnswer);
        if (previousAnswer is null)
            return new ReplayMaterialBinding(null, false);

        // Snapshot of the user's corrected answer: the second required piece of material.
        var correctedAnswer = TryComposeAnswerSnapshot(request.CorrectedAnswer);
        if (correctedAnswer is null)
            return new ReplayMaterialBinding(null, false);

        // The stream purpose names repeat material that includes input context. The same values
        // without that context, or in a delivery-key stream, produce a different fingerprint.
        var writer = new UnambiguousFieldEncoding.Writer(
            "knn-addressed-correction-replay-material-with-input-context");
        // Fields follow the order declared here, each with its length before its bytes.
        writer.WriteField(request.Owner.TrainedStateIdentity)
              .WriteField(request.AnsweredMaterial.DeliveryId)
              .WriteField(request.AnsweredMaterial.OriginalQuery)
              .WriteField(previousAnswer)
              .WriteField(request.AnsweredMaterial.ShownText)
              .WriteField(request.CorrectedExampleId)
              .WriteField(correctedAnswer);
        // The predicate count makes a known-empty context a real field. Omitting it would look like
        // the older binding, which did not store context at all.
        writer.WriteCount(deliveredContext.Length);
        // Each predicate is its own field, in the delivery's order. A different order is a different context.
        foreach (var predicate in deliveredContext)
            writer.WriteField(predicate);
        // Compute the fingerprint once over the entire stream.
        return new ReplayMaterialBinding(writer.Digest(), false);
    }

    // TryComposeAnswerSnapshot returns a canonical snapshot of one answer's content.
    //
    // The boundary is explicit: such a snapshot exists ONLY for string answers, with comparison
    // over the admitted material's strings. For any other answer type, the canonical snapshot
    // contract belongs to its owner and is absent here; the object's own text representation
    // and reference equality do NOT replace that contract, so no snapshot is invented.
    private static string? TryComposeAnswerSnapshot(TOutput answer)
        => (object?)answer as string;

    // VerifyReplayMaterial compares repeat material with the previous record's material.
    //
    // Check order is part of the contract: first the saved format's context branch, then a missing
    // current context, then "cannot verify this answer type," and only then comparison. An old
    // binding is not recomputed from the new request. Absence does not match absence.
    private static OperationResult<bool> VerifyReplayMaterial(
        string? storedBinding,
        bool storedBindingIncludesInputContext,
        ReplayMaterialBinding currentBinding,
        string priorRecordDescription)
    {
        // v2 delivery and v1 attempt bindings describe only the fields they stored. Their input
        // context is unknown. Do not fill it from this request, do not call the old fingerprint a
        // proof that the new material is the same, and do not train. The prior description keeps
        // "applied" distinct from "training completed, application not confirmed."
        if (!storedBindingIncludesInputContext)
        {
            // v1 has no binding line at all. That remains the missing-binding refusal.
            if (storedBinding is null)
                return OperationResult<bool>.Fail(
                    "Содержание прежнего подтверждения неизвестно: у сохранённой записи нет привязки к " +
                    $"материалу, поэтому точность повтора проверить нечем ({priorRecordDescription}). " +
                    "Достроить привязку из нового запроса и объявить повтор точным нельзя; обучение не " +
                    "выполняется.",
                    ReplayMaterialBindingMissingErrorCode);

            // The binding exists and still does not name input context. Unknown is not empty.
            return OperationResult<bool>.Fail(
                "Входной контекст прежнего подтверждения неизвестен: сохранённая привязка описывает " +
                "только поля, которые в ней уже лежали, и не называет фактический вход выдачи. " +
                "Достроить этот контекст из нового запроса нельзя и считать новый материал тем же " +
                $"нельзя ({priorRecordDescription}). Обучение не выполняется.",
                ReplayMaterialContextUnknownErrorCode);
        }

        // This request itself has no input context. Do not drop the field and compare the rest.
        if (currentBinding.ContextUnknown)
            return OperationResult<bool>.Fail(
                "Фактический входной контекст этого обращения не передан. Неизвестный контекст не равен " +
                "явно пустому и не берётся из исправленного ответа, ожидаемого эталона или старой строки " +
                $"с тем же текстом вопроса ({priorRecordDescription}). Обучение не выполняется.",
                AnsweredMaterialContextUnknownErrorCode);

        // No canonical content snapshot exists for this answer type: payload equality cannot be proven.
        if (currentBinding.Binding is null)
            return OperationResult<bool>.Fail(
                "Для этого вида исправленного ответа канонического снимка содержимого нет, поэтому " +
                $"равенство материала повтора доказать нечем ({priorRecordDescription}). Обучение " +
                "не выполняется.",
                ReplayMaterialBindingUnsupportedErrorCode);

        // Different material under the existing key is a new payload, not a repeat: a named conflict
        // BEFORE training and BEFORE publication. A different input context is different material.
        if (!string.Equals(storedBinding, currentBinding.Binding, StringComparison.Ordinal))
            return OperationResult<bool>.Fail(
                "Под тем же ключом подтверждения пришёл ДРУГОЙ материал исправления: привязка " +
                $"сохранённой записи '{storedBinding}', привязка этого обращения " +
                $"'{currentBinding.Binding}' ({priorRecordDescription}). Это конфликт, а не повтор: " +
                "обучение не выполняется и прежняя запись не меняется.",
                ReplayMaterialConflictErrorCode);

        // The material, including the input context, is identical: the repeat is exact.
        return OperationResult<bool>.Ok(true);
    }

    // RecordTrainedAttempt saves the outcome of already completed training under the same delivery key.
    //
    // What this record is NOT: neither an application marker nor a success indicator. Its sole
    // purpose is to keep a repeat of the same material from reaching the training boundary twice and to return
    // an explicit recorded outcome instead of a guessed conclusion.
    private OperationResult<string> RecordTrainedAttempt(
        string deliveryKey,
        AddressedCorrection<TOutput> request,
        string? materialBinding,
        string publicationOutcome,
        string unitRegistrationStage,
        string ownerLessonsStage,
        string? publicationErrorCode)
        // Assemble the record from the key, feedback identities, material binding, and observed
        // stages. The training stage is always "completed": this path is reached only after successful training.
        => AddressedCorrectionDeliveryJournal.MarkTrainedAttempt(
            _journalRoot,
            new AddressedCorrectionTrainedAttempt(
                deliveryKey,
                request.RunId,
                request.FeedbackId,
                request.CorrectedExampleId,
                materialBinding,
                AddressedCorrectionDeliveryJournal.TrainingCompletedStage,
                unitRegistrationStage,
                // The caller distinguishes an unstarted publication from an opaque publication result.
                ownerLessonsStage,
                publicationOutcome,
                publicationErrorCode)
            {
                // A new attempt binding includes the delivery context. An old attempt file does not.
                MaterialBindingIncludesInputContext = true
            });

    // ValidateShape checks only request shape: a missing required field is missing input, not lesson
    // refusal, and is identified by a separate code.
    private static OperationResult<bool> ValidateShape(AddressedCorrection<TOutput> request)
    {
        // Without the request itself, there is nothing to check.
        if (request is null)
            return OperationResult<bool>.Fail("Запрос адресной доставки обязателен.", RequestRequiredErrorCode);
        // The run identifies the execution trace that produced the answer being corrected.
        if (string.IsNullOrWhiteSpace(request.RunId))
            return OperationResult<bool>.Fail("Опознание запуска обязательно.", RunRequiredErrorCode);
        // User feedback identifies the correction itself and enters the delivery key.
        if (string.IsNullOrWhiteSpace(request.FeedbackId))
            return OperationResult<bool>.Fail("Опознание обращения обязательно.", FeedbackRequiredErrorCode);
        // Without owner identity, the lesson has no addressee.
        if (request.Owner is null)
            return OperationResult<bool>.Fail("Опознание выбранного владельца обязательно.", OwnerRequiredErrorCode);
        // Without actual answer identity, the lesson address would be a guess.
        if (request.ResponseEvidence is null)
            return OperationResult<bool>.Fail("Опознание фактического ответа обязательно.", OwnerRequiredErrorCode);
        // Empty owner-identity fields would make the domain/model/version binding incomplete.
        if (string.IsNullOrWhiteSpace(request.Owner.DomainTag) ||
            string.IsNullOrWhiteSpace(request.Owner.Profile) ||
            string.IsNullOrWhiteSpace(request.Owner.UnitId) ||
            string.IsNullOrWhiteSpace(request.Owner.UnitRole) ||
            string.IsNullOrWhiteSpace(request.Owner.Version) ||
            string.IsNullOrWhiteSpace(request.Owner.TrainedStateIdentity))
            return OperationResult<bool>.Fail(
                "Опознание владельца обязано называть домен, профиль, модель, роль, версию и состояние.",
                OwnerRequiredErrorCode);
        // Without delivery material, the lesson writer would not receive the original training example and
        // would again take the question from its own fields. This is missing input, not lesson refusal.
        if (request.AnsweredMaterial is null)
            return OperationResult<bool>.Fail(
                "Материал состоявшейся выдачи обязателен.",
                AnsweredMaterialRequiredErrorCode);
        // Empty material fields would make the original training example impossible to assemble.
        if (string.IsNullOrWhiteSpace(request.AnsweredMaterial.DeliveryId) ||
            string.IsNullOrWhiteSpace(request.AnsweredMaterial.OriginalQuery) ||
            request.AnsweredMaterial.UnitAnswer is null ||
            string.IsNullOrWhiteSpace(request.AnsweredMaterial.ShownText))
            return OperationResult<bool>.Fail(
                "Материал выдачи обязан называть выдачу, исходный вопрос, сырой ответ единицы и показанный текст.",
                AnsweredMaterialRequiredErrorCode);
        // Without the identity of the lesson row being corrected, it is unknown what is being corrected.
        if (string.IsNullOrWhiteSpace(request.CorrectedExampleId))
            return OperationResult<bool>.Fail(
                "Опознание исправляемой строки урока обязательно.",
                MaterialRequiredErrorCode);
        // An empty corrected answer teaches nothing.
        if (request.CorrectedAnswer is null)
            return OperationResult<bool>.Fail("Исправленный ответ обязателен.", MaterialRequiredErrorCode);

        // The request shape is valid: subsequent checks concern delivery itself.
        return OperationResult<bool>.Ok(true);
    }
}
