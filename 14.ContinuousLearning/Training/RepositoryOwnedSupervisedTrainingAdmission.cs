// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;

/// <summary>
/// The mode of continuing supervised-only training. A new epoch starts the
/// sequence of lessons from a compatible parent, a continuation takes the already
/// published state. The mode enters the identity of the continuation, so it is
/// named here and is not derived from the data.
/// </summary>
public enum RepositoryOwnedSupervisedContinuationMode
{
    /// <summary>A new epoch of supervised lessons from a compatible parent.</summary>
    NewSftEpoch = 0,

    /// <summary>A continuation of an already published sequence of lessons.</summary>
    ResumeSft = 1,
}

/// <summary>
/// One row of the permission of the settings owner: the fixed number of the lesson, its
/// source and the hash of the content. The permission lists the rows in the training
/// order, and that order is a part of the permission, not a hint.
/// </summary>
public sealed class RepositoryOwnedSupervisedGrantRow
{
    // The permission stores the values exactly as the settings owner wrote them.
    public RepositoryOwnedSupervisedGrantRow(
        string? rowId,
        string? sourceId,
        string? contentSha256)
    {
        // The fixed number of the lesson in the immutable sequence.
        RowId = rowId;
        // The canonical source of this lesson: the provenance plus the content.
        SourceId = sourceId;
        // The hash of the fields of the lesson itself; the immutability of the text is checked by it.
        ContentSha256 = contentSha256;
    }

    /// <summary>The fixed number of the lesson in the training order of the permission.</summary>
    public string? RowId { get; }

    /// <summary>The canonical source of the lesson, permitted by the settings owner.</summary>
    public string? SourceId { get; }

    /// <summary>The hash of the fields of the permitted lesson.</summary>
    public string? ContentSha256 { get; }
}

/// <summary>
/// The permission of the settings owner for supervised-only training. It binds
/// the kind of work, the continuation mode, the domain, the framing of the material, the window of the selected model,
/// the expected cursor, the limit of lessons per call, the identity of the parent and of the vocabulary,
/// the hash of the sealed set and the immutable sequence of rows.
/// The provenance of the material by itself does not grant such a permission.
/// </summary>
public sealed class RepositoryOwnedSupervisedTrainingGrant
{
    // The permission is immutable: all the fields are set once when the setting is read.
    public RepositoryOwnedSupervisedTrainingGrant(
        string? operationKind,
        RepositoryOwnedSupervisedContinuationMode continuationMode,
        string? domain,
        SupervisedTargetMode targetMode,
        int contextLength,
        int expectedCursor,
        int maximumLessonsPerCall,
        string? parentManifestSha256,
        string? parentWeightsSha256,
        string? tokenizerSha256,
        string? sealedDatasetManifestSha256,
        IReadOnlyList<RepositoryOwnedSupervisedGrantRow>? allowedRows)
    {
        // The kind of work: the admission recognizes only exclusively supervised training.
        OperationKind = operationKind;
        // The continuation mode: a new epoch or a continuation of the former one.
        ContinuationMode = continuationMode;
        // The domain for which the permission is granted.
        Domain = domain;
        // The framing of the material: over all the shifted targets or over the answer only.
        TargetMode = targetMode;
        // The window of the selected model: the allowed length of a lesson is counted by it.
        ContextLength = contextLength;
        // The expected cursor: from which row of the sealed set this call goes.
        ExpectedCursor = expectedCursor;
        // The limit of lessons per call: for a single-lesson profile it equals one.
        MaximumLessonsPerCall = maximumLessonsPerCall;
        // The hash of the manifest of the parent to which the permission is bound.
        ParentManifestSha256 = parentManifestSha256;
        // The hash of the weights of the parent to which the permission is bound.
        ParentWeightsSha256 = parentWeightsSha256;
        // The hash of the vocabulary of the parent: the split by length is counted by that same vocabulary.
        TokenizerSha256 = tokenizerSha256;
        // The hash of the sealed lesson set as a whole.
        SealedDatasetManifestSha256 = sealedDatasetManifestSha256;
        // The immutable sequence of permitted rows in the training order.
        AllowedRows = allowedRows;
    }

    /// <summary>The kind of work; only supervised training is allowed.</summary>
    public string? OperationKind { get; }

    /// <summary>The mode of continuing supervised training.</summary>
    public RepositoryOwnedSupervisedContinuationMode ContinuationMode { get; }

    /// <summary>The domain for which the permission is granted.</summary>
    public string? Domain { get; }

    /// <summary>The framing of the training row.</summary>
    public SupervisedTargetMode TargetMode { get; }

    /// <summary>The window of the selected model.</summary>
    public int ContextLength { get; }

    /// <summary>The expected cursor of the sealed set.</summary>
    public int ExpectedCursor { get; }

    /// <summary>The limit of lessons per one call of the admission.</summary>
    public int MaximumLessonsPerCall { get; }

    /// <summary>The hash of the manifest of the parent.</summary>
    public string? ParentManifestSha256 { get; }

    /// <summary>The hash of the weights of the parent.</summary>
    public string? ParentWeightsSha256 { get; }

    /// <summary>The hash of the vocabulary of the parent.</summary>
    public string? TokenizerSha256 { get; }

    /// <summary>The hash of the sealed lesson set.</summary>
    public string? SealedDatasetManifestSha256 { get; }

    /// <summary>The permitted rows in the immutable training order.</summary>
    public IReadOnlyList<RepositoryOwnedSupervisedGrantRow>? AllowedRows { get; }
}

/// <summary>
/// One presented row of a lesson: its fixed number and the lesson itself in the
/// form in which the product stores it. The admission neither changes nor sorts the text.
/// </summary>
public sealed class RepositoryOwnedSupervisedLessonRow
{
    // The presented row stores the number and the lesson without changes.
    public RepositoryOwnedSupervisedLessonRow(
        string? rowId,
        TrainingExample? lesson)
    {
        // The fixed number of the lesson, by which it is looked up in the permission.
        RowId = rowId;
        // The lesson itself: the prompt, the answer, the domain, the weight, the capture time and the source.
        Lesson = lesson;
    }

    /// <summary>The fixed number of the presented lesson.</summary>
    public string? RowId { get; }

    /// <summary>The presented lesson, as the product stores it.</summary>
    public TrainingExample? Lesson { get; }
}

/// <summary>
/// An admitted lesson: its number, the lesson itself, its place in the presented list, its length
/// in the tokens of the selected vocabulary and the tokens themselves. The tokens are that same list which
/// the vocabulary of the parent returned, and not a reassembled copy.
/// </summary>
public sealed class RepositoryOwnedSupervisedAdmittedLesson
{
    // An admitted lesson is assembled from the decision about the length and from the lesson itself.
    public RepositoryOwnedSupervisedAdmittedLesson(
        string rowId,
        TrainingExample lesson,
        string contentSha256,
        int sourceIndex,
        int encodedLength,
        IReadOnlyList<int> tokenIds)
    {
        // The fixed number of the lesson.
        RowId = rowId;
        // The lesson itself without changes.
        Lesson = lesson;
        // The hash of the fields of the lesson, which matched the permission.
        ContentSha256 = contentSha256;
        // The place of the lesson in the presented list.
        SourceIndex = sourceIndex;
        // The length of the lesson in the tokens of the vocabulary of the parent.
        EncodedLength = encodedLength;
        // The tokens of the lesson, as the vocabulary of the parent returned them.
        TokenIds = tokenIds;
    }

    /// <summary>The fixed number of the admitted lesson.</summary>
    public string RowId { get; }

    /// <summary>The admitted lesson without changes.</summary>
    public TrainingExample Lesson { get; }

    /// <summary>The hash of the fields of the admitted lesson.</summary>
    public string ContentSha256 { get; }

    /// <summary>The place of the lesson in the presented list.</summary>
    public int SourceIndex { get; }

    /// <summary>The length of the lesson in the tokens of the vocabulary of the parent.</summary>
    public int EncodedLength { get; }

    /// <summary>The tokens of the admitted lesson in the original order.</summary>
    public IReadOnlyList<int> TokenIds { get; }
}

/// <summary>
/// A deferred lesson: it stays in the plan and in the accounting, but it does not get into
/// the executable set and is not recorded as trained.
/// </summary>
public sealed class RepositoryOwnedSupervisedDeferredLesson
{
    // A deferred lesson stores the reason for the deferral together with its address.
    public RepositoryOwnedSupervisedDeferredLesson(
        string rowId,
        string sourceId,
        int sourceIndex,
        int encodedLength,
        string reason)
    {
        // The fixed number of the deferred lesson.
        RowId = rowId;
        // The source of the deferred lesson; its provenance is already verified.
        SourceId = sourceId;
        // The place of the lesson in the presented list.
        SourceIndex = sourceIndex;
        // The length of the lesson in the tokens of the vocabulary of the parent.
        EncodedLength = encodedLength;
        // The reason for the deferral in human words.
        Reason = reason;
    }

    /// <summary>The fixed number of the deferred lesson.</summary>
    public string RowId { get; }

    /// <summary>The source of the deferred lesson.</summary>
    public string SourceId { get; }

    /// <summary>The place of the lesson in the presented list.</summary>
    public int SourceIndex { get; }

    /// <summary>The length of the lesson in the tokens of the vocabulary of the parent.</summary>
    public int EncodedLength { get; }

    /// <summary>The reason for the deferral.</summary>
    public string Reason { get; }
}

/// <summary>
/// The plan of the admission: the permission to train exactly the admitted subset,
/// bound to all the presented rows, to the identity of the parent and of the
/// vocabulary, to the window of the model and to the framing of the material. Presented, admitted and deferred are
/// three separate numbers, and not one of them is the number of performed
/// training updates: the updates are counted by the trainer, not by the admission.
/// </summary>
public sealed class RepositoryOwnedSupervisedAdmissionPlan
{
    // The plan is assembled once, after all the checks have passed.
    public RepositoryOwnedSupervisedAdmissionPlan(
        RepositoryOwnedSupervisedContinuationMode continuationMode,
        string domain,
        SupervisedTargetMode targetMode,
        int contextLength,
        int cursor,
        string parentManifestSha256,
        string parentWeightsSha256,
        string tokenizerSha256,
        string sealedDatasetManifestSha256,
        IReadOnlyList<string> presentedRowIds,
        TrainingSourceManifest presentedSourceManifest,
        TrainingSourceManifest sealedSourceManifest,
        IReadOnlyList<RepositoryOwnedSupervisedAdmittedLesson> admittedLessons,
        IReadOnlyList<RepositoryOwnedSupervisedDeferredLesson> deferredLessons,
        TrainingSourceManifest admittedSourceManifest,
        string admittedBatchSha256)
    {
        // The continuation mode for which this plan is granted.
        ContinuationMode = continuationMode;
        // The domain of the plan.
        Domain = domain;
        // The framing of the material that entered the identity of the continuation.
        TargetMode = targetMode;
        // The window of the selected model, by which the allowed length was counted.
        ContextLength = contextLength;
        // The cursor of the sealed set from which this call went.
        Cursor = cursor;
        // The hash of the manifest of the parent to which the plan is bound.
        ParentManifestSha256 = parentManifestSha256;
        // The hash of the weights of the parent to which the plan is bound.
        ParentWeightsSha256 = parentWeightsSha256;
        // The hash of the vocabulary by which the length of the lessons was counted.
        TokenizerSha256 = tokenizerSha256;
        // The hash of the sealed set as a whole.
        SealedDatasetManifestSha256 = sealedDatasetManifestSha256;
        // The numbers of all the presented rows, including the deferred ones.
        PresentedRowIds = presentedRowIds;
        // The provenance of the whole presented list, verified before the split.
        PresentedSourceManifest = presentedSourceManifest;
        // The provenance of the sealed set together with the presented list.
        SealedSourceManifest = sealedSourceManifest;
        // The admitted lessons in the original order.
        AdmittedLessons = admittedLessons;
        // The deferred lessons in the original order.
        DeferredLessons = deferredLessons;
        // The provenance of the admitted subset only: this is the executable set.
        AdmittedSourceManifest = admittedSourceManifest;
        // The hash of the executable set: only the admitted lessons and their framing.
        AdmittedBatchSha256 = admittedBatchSha256;
    }

    /// <summary>The continuation mode for which the plan is granted.</summary>
    public RepositoryOwnedSupervisedContinuationMode ContinuationMode { get; }

    /// <summary>The domain of the plan.</summary>
    public string Domain { get; }

    /// <summary>The framing of the training row.</summary>
    public SupervisedTargetMode TargetMode { get; }

    /// <summary>The window of the selected model.</summary>
    public int ContextLength { get; }

    /// <summary>The cursor of the sealed set on this call.</summary>
    public int Cursor { get; }

    /// <summary>The hash of the manifest of the parent.</summary>
    public string ParentManifestSha256 { get; }

    /// <summary>The hash of the weights of the parent.</summary>
    public string ParentWeightsSha256 { get; }

    /// <summary>The hash of the vocabulary of the parent.</summary>
    public string TokenizerSha256 { get; }

    /// <summary>The hash of the sealed set.</summary>
    public string SealedDatasetManifestSha256 { get; }

    /// <summary>The numbers of all the presented rows in the original order.</summary>
    public IReadOnlyList<string> PresentedRowIds { get; }

    /// <summary>The provenance of the whole presented list.</summary>
    public TrainingSourceManifest PresentedSourceManifest { get; }

    /// <summary>The provenance of the sealed set together with the presented one.</summary>
    public TrainingSourceManifest SealedSourceManifest { get; }

    /// <summary>The admitted lessons in the original order.</summary>
    public IReadOnlyList<RepositoryOwnedSupervisedAdmittedLesson> AdmittedLessons { get; }

    /// <summary>The deferred lessons in the original order.</summary>
    public IReadOnlyList<RepositoryOwnedSupervisedDeferredLesson> DeferredLessons { get; }

    /// <summary>The provenance of the admitted subset only.</summary>
    public TrainingSourceManifest AdmittedSourceManifest { get; }

    /// <summary>The hash of the executable set made of the admitted lessons.</summary>
    public string AdmittedBatchSha256 { get; }

    /// <summary>How many rows were presented, including the deferred ones.</summary>
    public int PresentedCount => PresentedRowIds.Count;

    /// <summary>How many rows are admitted to training.</summary>
    public int AdmittedCount => AdmittedLessons.Count;

    /// <summary>How many rows are deferred and will not be trained.</summary>
    public int DeferredCount => DeferredLessons.Count;

    /// <summary>
    /// How many training updates the admission itself performed. Always zero: the admission
    /// only grants a permission, while the completed updates are counted by the trainer.
    /// This is a field separate from the presented, admitted and deferred rows.
    /// </summary>
    public int PerformedSupervisedUpdateCount => 0;
}

/// <summary>
/// The encoder of a lesson by the vocabulary of the captured parent. The product caller
/// passes in here exactly that vocabulary whose hash is named in the permission, that is,
/// the encoding of the lesson and the check of its length go by one and the same vocabulary.
/// </summary>
public delegate IReadOnlyList<int>? RepositoryOwnedSupervisedLessonEncoder(
    string prompt,
    string response);

/// <summary>Validated admission evidence, including a lawful all-deferred result; it grants no training permission.</summary>
public sealed record RepositoryOwnedSupervisedAdmissionReport(
    IReadOnlyList<string> PresentedRowIds, // All validated rows in presentation order.
    IReadOnlyList<string> AdmittedRowIds, // Only fitting rows in their original order.
    IReadOnlyList<RepositoryOwnedSupervisedDeferredLesson> DeferredLessons, // Deferred identities and length reasons survive refusal.
    TrainingSourceManifest PresentedSourceManifest, // Provenance covers the entire input before partitioning.
    string ParentManifestSha256, // The captured parent whose vocabulary was used.
    string ParentWeightsSha256, // The exact parent weights remain bound to this decision.
    string TokenizerSha256, // The captured vocabulary identity.
    string SealedDatasetManifestSha256, // The immutable original dataset identity.
    int ContextLength, // The server-owned model window.
    SupervisedTargetMode TargetMode, // The admitted objective remains explicit.
    int Cursor, // Admission does not advance the learning cursor.
    string? AdmittedBatchSha256) // No executable batch exists when every row is deferred.
{
    public int PresentedCount => PresentedRowIds.Count; // Presentation is not an update count.
    public int AdmittedCount => AdmittedRowIds.Count; // Permission is not completed training.
    public int DeferredCount => DeferredLessons.Count; // Deferred rows remain visible.
}

/// <summary>
/// The own typed admission of supervised-only training. It binds the
/// permission of the settings owner with the immutable rows of the lessons and
/// their sources, reuses the snapshot and the checks of the training rows of the
/// trainer, and also <see cref="TrainingSourceProvenance.BuildManifest"/> and
/// <see cref="TrainingSourceProvenance.Combine"/>. The provenance of the material by
/// itself does not grant a permission: without the permission of the settings owner for
/// this row the admission rejects before the training session is created.
/// </summary>
/// <remarks>
/// The order is deliberate and is taken from the cards: first the request and the
/// provenance of the WHOLE presented list are verified, including the future deferred
/// rows, then on that same captured parent and vocabulary the already
/// existing partitioning by the length of the window is applied
/// <see cref="SupervisedContextAdmission.Partition"/>, and only after that
/// is a permission for the admitted subset granted. The check cannot be bypassed
/// by deleting a bad row. A lesson that is too short, an unfit source,
/// a domain that does not match, an invalid weight and a parent that does not match remain
/// request errors, and not a reason to hide a row among the deferred ones. This slice creates
/// neither a server entry point, nor a coordinator, nor a manifest of a set, nor
/// a new transaction method, nor a store, nor a publication of a checkpoint.
/// </remarks>
public static class RepositoryOwnedSupervisedTrainingAdmission
{
    /// <summary>The only recognized kind of work of this admission.</summary>
    public const string SupervisedOnlyOperationKind = "SupervisedOnly";

    /// <summary>There is no permission of the settings owner for exactly this material.</summary>
    public const string AdmissionRequiredCode = "SFT_SOURCE_ADMISSION_REQUIRED";

    /// <summary>The list of lessons is not presented.</summary>
    public const string LessonsRequiredCode = "SFT_ADMISSION_LESSONS_REQUIRED";

    /// <summary>The encoder of the captured vocabulary was not passed.</summary>
    public const string EncoderRequiredCode = "SFT_ADMISSION_ENCODER_REQUIRED";

    /// <summary>The fields of the presented lesson do not pass the check of the training row.</summary>
    public const string LessonInvalidCode = "SFT_ADMISSION_LESSON_INVALID";

    /// <summary>More lessons are presented than are permitted per one call.</summary>
    public const string LessonLimitExceededCode = "SFT_ADMISSION_LESSON_LIMIT_EXCEEDED";

    /// <summary>The order of the presented rows did not match the permission.</summary>
    public const string RowOrderMismatchCode = "SFT_ADMISSION_ROW_ORDER_MISMATCH";

    /// <summary>The content of the lesson did not match the hash in the permission.</summary>
    public const string ContentMismatchCode = "SFT_ADMISSION_CONTENT_MISMATCH";

    /// <summary>The lesson is shorter than two tokens: this is a request error, not a deferral.</summary>
    public const string LessonTooShortCode = "SFT_ADMISSION_LESSON_TOO_SHORT";

    /// <summary>The vocabulary of the captured parent did not return the tokens of the lesson.</summary>
    public const string EncodedRowMissingCode = "SFT_ADMISSION_ENCODED_ROW_MISSING";

    /// <summary>The hash of the executable set cannot be built.</summary>
    public const string BatchInvalidCode = "SFT_ADMISSION_BATCH_INVALID";

    /// <summary>There are no admitted rows: the training does not start.</summary>
    public const string DeferredOnlyCode = SupervisedContextSftEntry.DeferredOnlyCode;

    /// <summary>
    /// A separate version name of the hash of the executable set of this path. The name
    /// is deliberately its own: the hash of the lesson set of a preference transaction is not
    /// renamed and keeps its value.
    /// </summary>
    public const string BatchVersionName = "xiigen.supervised-only-example-batch.v1";

    /// <summary>
    /// The version name of the framing over the answer only. The framing over all the shifted targets
    /// adds nothing to the hash, so it stays the value by
    /// default and does not change the hash of the former sets of this path.
    /// </summary>
    public const string ResponseTargetsObjectiveName =
        "xiigen.supervised-only-example-batch.objective.response-targets.v1";

    /// <summary>The version name of the hash of one training row.</summary>
    public const string LessonContentVersionName = "xiigen.supervised-only-lesson-row.v1";

    // The upper limit on the number of rows: the same as that of the snapshot of the training set of the trainer.
    private const int MaximumLessonRowCount = 100_000;

    // The upper limit on the text in the hash: the same as that of the hash of the set of the trainer.
    private const long MaximumLessonUtf8Bytes = 64L * 1024L * 1024L;

    /// <summary>
    /// Computes the hash of the fields of one training row. The settings owner
    /// fixes the content of the permitted lesson by this hash, while the admission
    /// checks the presented lesson against it.
    /// </summary>
    public static OperationResult<string> ComputeLessonContentSha256(
        TrainingExample? lesson)
    {
        // Without a lesson there is nothing to compute a hash from.
        if (lesson is null)
        {
            return OperationResult<string>.Fail(
                "Отпечаток учебной строки требует самой учебной строки.",
                LessonInvalidCode);
        }

        try
        {
            // The hash is computed in parts, as with the hash of the set of the trainer.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            // The text counter bounds the size of the input by those same bytes.
            long utf8Bytes = 0;
            // The version name separates the hash of a row from the hash of a set.
            if (!AppendBoundedString(hash, LessonContentVersionName, ref utf8Bytes)
                // The prompt of the lesson enters the hash as a whole.
                || !AppendBoundedString(hash, lesson.Prompt, ref utf8Bytes)
                // The answer of the lesson enters the hash as a whole.
                || !AppendBoundedString(hash, lesson.Response, ref utf8Bytes)
                // The domain of the lesson enters the hash: it is a part of the identity of the row.
                || !AppendBoundedString(hash, lesson.Domain, ref utf8Bytes)
                // The source of the lesson enters the hash: it binds the row to the provenance.
                || !AppendBoundedString(hash, lesson.SourceId, ref utf8Bytes))
            {
                return OperationResult<string>.Fail(
                    "Учебная строка выходит за предел текста отпечатка.",
                    LessonInvalidCode);
            }

            // The weight enters by exact bits: rounding would change the identity of the row.
            AppendInt64(hash, BitConverter.DoubleToInt64Bits(lesson.Weight));
            // The capture time enters as ticks.
            AppendInt64(hash, lesson.CapturedAt.Ticks);
            // The offset of the capture time enters as a separate number.
            AppendInt64(hash, lesson.CapturedAt.Offset.Ticks);
            // The ready hash is returned as lowercase hexadecimal digits.
            return OperationResult<string>.Ok(
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of computing the hash is a request rejection, and not an exception thrown outwards.
            return OperationResult<string>.Fail(
                "Отпечаток учебной строки не может быть посчитан.",
                LessonInvalidCode);
        }
    }

    /// <summary>
    /// Grants the permission to train only the admitted subset of lessons.
    /// The permission of the settings owner is mandatory; the provenance of the material by
    /// itself does not replace it.
    /// </summary>
    public static OperationResult<RepositoryOwnedSupervisedAdmissionPlan> Admit(
        RepositoryOwnedSupervisedTrainingGrant? grant,
        IReadOnlyList<RepositoryOwnedSupervisedLessonRow>? lessonRows,
        RepositoryOwnedSupervisedLessonEncoder? encoder)
        => Admit(grant, lessonRows, encoder, out _); // Existing callers retain their strict success/refusal contract.

    /// <summary>Preserves the validated partition even when no executable plan can be granted.</summary>
    public static OperationResult<RepositoryOwnedSupervisedAdmissionPlan> Admit(
        RepositoryOwnedSupervisedTrainingGrant? grant,
        IReadOnlyList<RepositoryOwnedSupervisedLessonRow>? lessonRows,
        RepositoryOwnedSupervisedLessonEncoder? encoder,
        out RepositoryOwnedSupervisedAdmissionReport? report)
    {
        report = null; // Invalid material never receives a validated admission report.
        // Without the permission of the settings owner the admission is not granted at all.
        if (grant is null)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Обучение только с учителем требует разрешения владельца настройки.",
                AdmissionRequiredCode);
        }

        // The permission is verified as a whole before the material is read.
        var grantValidation = ValidateGrant(grant);
        if (grantValidation is not null)
            return grantValidation;

        // Without a list of lessons there is nothing to train, and this is a request error.
        if (lessonRows is null || lessonRows.Count == 0)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Обучение только с учителем требует предъявленных учебных строк.",
                LessonsRequiredCode);
        }

        // Without the vocabulary of the captured parent there is nothing to count the length of a lesson with.
        if (encoder is null)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разбиение по длине требует словаря захваченного родителя.",
                EncoderRequiredCode);
        }

        // More lessons than are permitted per call is a rejection, and not a partial acceptance.
        if (lessonRows.Count > grant.MaximumLessonsPerCall)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Предъявлено больше учебных строк, чем разрешено на один вызов.",
                LessonLimitExceededCode);
        }

        // The permitted rows are already verified, so they are read without repeated checks.
        var allowedRows = grant.AllowedRows!;
        // The window of the permission must fit the whole presented list from the cursor.
        if (grant.ExpectedCursor > allowedRows.Count - lessonRows.Count)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки не покрывает предъявленные строки от ожидаемого курсора.",
                AdmissionRequiredCode);
        }

        // The snapshot of the presented lessons: from here on we work only with our own copy.
        var snapshot = new RepositoryOwnedSupervisedLessonRow[lessonRows.Count];
        // The numbers of the presented rows in the original order, including the future deferred ones.
        var presentedRowIds = new string[lessonRows.Count];
        // The sources of the presented rows in the original order, for the check of the provenance.
        var presentedSourceIds = new string[lessonRows.Count];
        // The hashes of the presented rows: they either match the permission or reject.
        var presentedContentHashes = new string[lessonRows.Count];
        // The presented list is read strictly in order, from the first row to the last.
        for (var index = 0; index < lessonRows.Count; index++)
        {
            // The row at this place of the presented list.
            var row = lessonRows[index];
            // A gap in the list is a request error, and not a row to be skipped.
            if (row is null || row.Lesson is null || string.IsNullOrWhiteSpace(row.RowId))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Предъявленная учебная строка требует номера и самого урока.",
                    LessonInvalidCode);
            }

            // The lesson of this row itself.
            var lesson = row.Lesson;
            // The check of the fields of the training row repeats the rules of the trainer: an empty
            // prompt or answer, a foreign domain and an invalid weight are a request error.
            if (string.IsNullOrWhiteSpace(lesson.Prompt)
                || string.IsNullOrWhiteSpace(lesson.Response)
                || !StringComparer.Ordinal.Equals(lesson.Domain, grant.Domain)
                || !double.IsFinite(lesson.Weight)
                || lesson.Weight <= 0d
                || lesson.Weight > float.MaxValue)
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Предъявленная учебная строка не проходит проверку учебной строки.",
                    LessonInvalidCode);
            }

            // An unfit source remains a request error: it must not be deferred.
            if (!TrainingSourceProvenance.IsCanonicalSourceId(lesson.SourceId))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Предъявленная учебная строка требует канонического источника.",
                    LessonInvalidCode);
            }

            // The hash of the presented lesson is computed over its very own fields.
            var contentSha256 = ComputeLessonContentSha256(lesson);
            if (!contentSha256.IsSuccess || contentSha256.Value is null)
            {
                return contentSha256
                    .MapError<RepositoryOwnedSupervisedAdmissionPlan>();
            }

            // The row of the permission standing at this same place from the expected cursor.
            var allowed = allowedRows[grant.ExpectedCursor + index];
            // The number of the row must coincide: the training order is a part of the permission.
            if (!StringComparer.Ordinal.Equals(allowed.RowId, row.RowId))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Порядок предъявленных строк не совпадает с разрешением владельца настройки.",
                    RowOrderMismatchCode);
            }

            // The source of the row must be exactly the permitted source.
            if (!StringComparer.Ordinal.Equals(allowed.SourceId, lesson.SourceId))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Источник предъявленной строки не разрешён владельцем настройки.",
                    AdmissionRequiredCode);
            }

            // The content of the row must coincide with the fixed hash.
            if (!StringComparer.Ordinal.Equals(
                    allowed.ContentSha256,
                    contentSha256.Value))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Содержимое предъявленной строки не совпадает с разрешением владельца настройки.",
                    ContentMismatchCode);
            }

            // The row is accepted into the snapshot in its original place.
            snapshot[index] = row;
            // The number of the row is remembered to bind the plan to all the original rows.
            presentedRowIds[index] = row.RowId;
            // The source of the row is remembered for the check of the provenance of the whole list.
            presentedSourceIds[index] = lesson.SourceId!;
            // The hash of the row is remembered so as not to compute it a second time.
            presentedContentHashes[index] = contentSha256.Value;
        }

        // The provenance is verified over the WHOLE presented list, including those
        // rows that will later be deferred: the check cannot be bypassed by deleting a bad
        // row.
        var presentedManifest = TrainingSourceProvenance.BuildManifest(
            presentedSourceIds);
        if (!presentedManifest.IsSuccess || presentedManifest.Value is null)
        {
            return presentedManifest
                .MapError<RepositoryOwnedSupervisedAdmissionPlan>();
        }

        // The provenance of the sealed set is built over the permitted sources.
        var sealedManifest = TrainingSourceProvenance.BuildManifest(
            allowedRows.Select(static allowed => allowed.SourceId));
        if (!sealedManifest.IsSuccess || sealedManifest.Value is null)
        {
            return sealedManifest
                .MapError<RepositoryOwnedSupervisedAdmissionPlan>();
        }

        // The combination binds the presented list with the sealed set and
        // verifies both provenance descriptions anew.
        var combinedManifest = TrainingSourceProvenance.Combine(
            sealedManifest.Value,
            presentedManifest.Value);
        if (!combinedManifest.IsSuccess || combinedManifest.Value is null)
        {
            return combinedManifest
                .MapError<RepositoryOwnedSupervisedAdmissionPlan>();
        }

        // The lessons are encoded by the vocabulary of the captured parent — by that same one whose hash
        // is named in the permission, and by that same one whose window sets the allowed length.
        var encodedRows = new SupervisedEncodedRow[snapshot.Length];
        // Every lesson is encoded exactly once, in its original order.
        for (var index = 0; index < snapshot.Length; index++)
        {
            // The lesson of this row of the snapshot.
            var lesson = snapshot[index].Lesson!;
            // The tokens of the lesson by the vocabulary of the captured parent.
            var tokenIds = encoder(lesson.Prompt, lesson.Response);
            // A silent absence of tokens is a request error, and not a zero length.
            if (tokenIds is null)
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Словарь захваченного родителя не вернул токены учебной строки.",
                    EncodedRowMissingCode);
            }

            // The encoded row is given to the partitioning together with its own source.
            encodedRows[index] = new SupervisedEncodedRow(
                presentedSourceIds[index],
                tokenIds);
        }

        // The partitioning by length is an already existing unit of the admission; it is not
        // rewritten here and counts the length by the window of the permission.
        var partition = SupervisedContextAdmission.Partition(
            encodedRows,
            grant.ContextLength);
        if (!partition.IsSuccess || partition.Value is null)
            return partition.MapError<RepositoryOwnedSupervisedAdmissionPlan>();

        // The deferred rows are gathered in their original order.
        var deferredLessons = new List<RepositoryOwnedSupervisedDeferredLesson>();
        // Every decision about a deferral is checked by its own reason.
        foreach (var decision in partition.Value.Deferred)
        {
            // A lesson that is too short remains a request error: it must not be hidden
            // among the deferred ones under the name of length.
            if (StringComparer.Ordinal.Equals(
                    decision.Reason,
                    SupervisedContextAdmission.ShorterThanTwoReason))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Учебная строка короче двух токенов: это ошибка запроса, а не отложение.",
                    LessonTooShortCode);
            }

            // A lesson that is too long is lawfully deferred and stays in the accounting.
            deferredLessons.Add(new RepositoryOwnedSupervisedDeferredLesson(
                presentedRowIds[decision.SourceIndex],
                decision.SourceId,
                decision.SourceIndex,
                decision.EncodedLength,
                decision.Reason));
        }

        // There are no admitted rows — the training does not start and a new adapter is not created.
        if (partition.Value.Admitted.Count == 0)
        {
            report = CreateReport(null); // Preserve the actual partition without creating an executable plan.
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Все предъявленные учебные строки отложены. Обучение не вызывается.",
                DeferredOnlyCode);
        }

        // The admitted lessons are gathered in their original order.
        var admittedLessons = new RepositoryOwnedSupervisedAdmittedLesson[
            partition.Value.Admitted.Count];
        // The sources of the admitted rows only: this is exactly the executable set.
        var admittedSourceIds = new string[partition.Value.Admitted.Count];
        // The admitted decisions are read in order and bound to their own lessons.
        for (var index = 0; index < partition.Value.Admitted.Count; index++)
        {
            // The decision about the admission of this row.
            var decision = partition.Value.Admitted[index];
            // An admitted lesson stores its number, the lesson, the hash, the place and the tokens.
            admittedLessons[index] = new RepositoryOwnedSupervisedAdmittedLesson(
                presentedRowIds[decision.SourceIndex],
                snapshot[decision.SourceIndex].Lesson!,
                presentedContentHashes[decision.SourceIndex],
                decision.SourceIndex,
                decision.EncodedLength,
                decision.TokenIds);
            // The source of the admitted row enters the description of the executable set.
            admittedSourceIds[index] = decision.SourceId;
        }

        // The provenance of the executable set is built over the admitted rows only:
        // the deferred sources are not recorded as trained.
        var admittedManifest = TrainingSourceProvenance.BuildManifest(
            admittedSourceIds);
        if (!admittedManifest.IsSuccess || admittedManifest.Value is null)
        {
            return admittedManifest
                .MapError<RepositoryOwnedSupervisedAdmissionPlan>();
        }

        // The hash of the executable set is computed over the admitted lessons and the framing of the material.
        var admittedBatchSha256 = ComputeAdmittedBatchSha256(
            admittedLessons,
            grant.TargetMode);
        if (!admittedBatchSha256.IsSuccess || admittedBatchSha256.Value is null)
        {
            return admittedBatchSha256
                .MapError<RepositoryOwnedSupervisedAdmissionPlan>();
        }

        report = CreateReport(admittedBatchSha256.Value); // The report and executable plan share one admission pass.

        // The plan binds the permission, everything presented, the identity of the parent and of the
        // vocabulary, the window, the framing and the cursor with the admitted subset.
        return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Ok(
            new RepositoryOwnedSupervisedAdmissionPlan(
                grant.ContinuationMode,
                grant.Domain!,
                grant.TargetMode,
                grant.ContextLength,
                grant.ExpectedCursor,
                grant.ParentManifestSha256!,
                grant.ParentWeightsSha256!,
                grant.TokenizerSha256!,
                grant.SealedDatasetManifestSha256!,
                Array.AsReadOnly(presentedRowIds),
                presentedManifest.Value,
                combinedManifest.Value,
                Array.AsReadOnly(admittedLessons),
                deferredLessons.ToArray(),
                admittedManifest.Value,
                admittedBatchSha256.Value));

        // Reporting projects validated evidence only; it never encodes, filters or trains a second time.
        RepositoryOwnedSupervisedAdmissionReport CreateReport(string? batchSha256)
            => new(Array.AsReadOnly(presentedRowIds),
                Array.AsReadOnly(partition.Value.Admitted.Select(row => presentedRowIds[row.SourceIndex]).ToArray()),
                Array.AsReadOnly(deferredLessons.ToArray()), presentedManifest.Value,
                grant.ParentManifestSha256!, grant.ParentWeightsSha256!, grant.TokenizerSha256!,
                grant.SealedDatasetManifestSha256!, grant.ContextLength, grant.TargetMode, grant.ExpectedCursor,
                batchSha256); // Empty admission deliberately has no invented executable digest.
    }

    // Verifies the permission of the settings owner itself before the material is read.
    private static OperationResult<RepositoryOwnedSupervisedAdmissionPlan>?
        ValidateGrant(RepositoryOwnedSupervisedTrainingGrant grant)
    {
        // Only exclusively supervised training is recognized: neither a lease of a preference
        // transaction nor a permission of the first update fits in here.
        if (!StringComparer.Ordinal.Equals(
                grant.OperationKind,
                SupervisedOnlyOperationKind))
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Допуск обучения с учителем признаёт только собственный вид работы.",
                AdmissionRequiredCode);
        }

        // An unknown continuation mode does not silently take the value by default.
        if (grant.ContinuationMode
            is not RepositoryOwnedSupervisedContinuationMode.NewSftEpoch
            and not RepositoryOwnedSupervisedContinuationMode.ResumeSft)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Режим продолжения обучения с учителем не распознан.",
                AdmissionRequiredCode);
        }

        // An unknown framing of the material also does not silently take the value by default.
        if (grant.TargetMode
            is not SupervisedTargetMode.AllTargets
            and not SupervisedTargetMode.ResponseTargets)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Рамка подачи учебной строки не распознана.",
                AdmissionRequiredCode);
        }

        // The domain is mandatory: without it the row cannot be checked against the permission.
        if (string.IsNullOrWhiteSpace(grant.Domain))
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки требует предмета.",
                AdmissionRequiredCode);
        }

        // The window of the model must fit a lawful row, and the addition of one must
        // not go beyond the limit of an integer.
        if (grant.ContextLength < 1 || grant.ContextLength == int.MaxValue)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки требует окна выбранной модели.",
                AdmissionRequiredCode);
        }

        // A negative cursor points to not a single row of the set.
        if (grant.ExpectedCursor < 0)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки требует неотрицательного курсора.",
                AdmissionRequiredCode);
        }

        // The limit of lessons per call: a single-lesson profile puts one, a separate
        // bounded profile puts its own number, but zero permits nothing.
        if (grant.MaximumLessonsPerCall < 1
            || grant.MaximumLessonsPerCall > MaximumLessonRowCount)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки требует предела уроков на один вызов.",
                AdmissionRequiredCode);
        }

        // The identity of the parent and of the vocabulary is mandatory: the plan is bound exactly to them.
        if (!TrainingSourceProvenance.IsCanonicalSha256(grant.ParentManifestSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(grant.ParentWeightsSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(grant.TokenizerSha256)
            || !TrainingSourceProvenance.IsCanonicalSha256(
                grant.SealedDatasetManifestSha256))
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки требует опознания родителя, словаря и набора.",
                AdmissionRequiredCode);
        }

        // Without the listed rows the permission covers not a single lesson.
        if (grant.AllowedRows is null
            || grant.AllowedRows.Count == 0
            || grant.AllowedRows.Count > MaximumLessonRowCount)
        {
            return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                "Разрешение владельца настройки требует перечисленных учебных строк.",
                AdmissionRequiredCode);
        }

        // The numbers of the permitted rows are unique: a repeated number would make the order ambiguous.
        var seenRowIds = new HashSet<string>(StringComparer.Ordinal);
        // The permitted rows are verified in order, as the owner wrote them.
        foreach (var allowed in grant.AllowedRows)
        {
            // A gap, an empty number, an unfit source or an unfit
            // hash make the permission incomplete.
            if (allowed is null
                || string.IsNullOrWhiteSpace(allowed.RowId)
                || !TrainingSourceProvenance.IsCanonicalSourceId(allowed.SourceId)
                || !TrainingSourceProvenance.IsCanonicalSha256(allowed.ContentSha256)
                || !seenRowIds.Add(allowed.RowId))
            {
                return OperationResult<RepositoryOwnedSupervisedAdmissionPlan>.Fail(
                    "Разрешённая учебная строка требует уникального номера, канонического источника и отпечатка.",
                    AdmissionRequiredCode);
            }
        }

        // The permission passed the check: there is no rejection.
        return null;
    }

    // Computes the hash of the executable set: only the admitted lessons and the framing of the material.
    private static OperationResult<string> ComputeAdmittedBatchSha256(
        IReadOnlyList<RepositoryOwnedSupervisedAdmittedLesson> admittedLessons,
        SupervisedTargetMode targetMode)
        => ComputeAdmittedBatchSha256(admittedLessons.Select(row =>
            (row.RowId, row.ContentSha256, row.SourceIndex, row.EncodedLength)).ToArray(), targetMode);

    internal static OperationResult<string> ComputeAdmittedBatchSha256(
        IReadOnlyList<(string RowId, string ContentSha256, int SourceIndex, int EncodedLength)> admittedLessons,
        SupervisedTargetMode targetMode)
    {
        // An empty or oversized set does not get a hash.
        if (admittedLessons.Count is <= 0 or > MaximumLessonRowCount)
        {
            return OperationResult<string>.Fail(
                "Исполняемый набор учебных строк выходит за предел отпечатка.",
                BatchInvalidCode);
        }

        try
        {
            // The hash is computed in parts, as with the hash of the set of the trainer.
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            // The text counter bounds the size of the input by those same bytes.
            long utf8Bytes = 0;
            // The number of rows tells a short set apart from the beginning of a long one.
            AppendInt32(hash, admittedLessons.Count);
            // The version name separates this set from the set of a preference transaction.
            if (!AppendBoundedString(hash, BatchVersionName, ref utf8Bytes))
            {
                return OperationResult<string>.Fail(
                    "Исполняемый набор учебных строк выходит за предел текста отпечатка.",
                    BatchInvalidCode);
            }

            // The framing of the material stands next to the version name: it is a part of that same identity.
            if (!AppendTargetMode(hash, targetMode, ref utf8Bytes))
            {
                return OperationResult<string>.Fail(
                    "Рамка подачи учебной строки не входит в отпечаток исполняемого набора.",
                    BatchInvalidCode);
            }

            // The admitted rows enter the hash in their original order.
            foreach (var admitted in admittedLessons)
            {
                // The number of the row and its content hash identify the row in the set.
                if (!AppendBoundedString(hash, admitted.RowId, ref utf8Bytes)
                    || !AppendBoundedString(hash, admitted.ContentSha256, ref utf8Bytes))
                {
                    return OperationResult<string>.Fail(
                        "Исполняемый набор учебных строк выходит за предел текста отпечатка.",
                        BatchInvalidCode);
                }

                // The place of the row in the presented list enters the hash: it
                // shows which subset exactly was admitted.
                AppendInt32(hash, admitted.SourceIndex);
                // The length of the row in tokens enters the hash together with the window of the model.
                AppendInt32(hash, admitted.EncodedLength);
            }

            // The ready hash is returned as lowercase hexadecimal digits.
            return OperationResult<string>.Ok(
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
        }
        catch (Exception exception)
            when (SnapshotExceptionGraphClassifier.IsNonFatal(exception))
        {
            // A non-fatal failure of computing the hash is a request rejection, and not an exception thrown outwards.
            return OperationResult<string>.Fail(
                "Отпечаток исполняемого набора учебных строк не может быть посчитан.",
                BatchInvalidCode);
        }
    }

    // Adds the framing of the material into the hash of the set.
    private static bool AppendTargetMode(
        IncrementalHash hash,
        SupervisedTargetMode targetMode,
        ref long aggregateUtf8Bytes)
        => targetMode switch
        {
            // The framing over all the shifted targets adds nothing and stays the default.
            SupervisedTargetMode.AllTargets => true,
            // The framing over the answer only adds its own version name.
            SupervisedTargetMode.ResponseTargets => AppendBoundedString(
                hash,
                ResponseTargetsObjectiveName,
                ref aggregateUtf8Bytes),
            // An unrecognized framing does not silently take the identity of the default.
            _ => false,
        };

    // Adds a row into the hash with the length in front and a common limit on the text.
    private static bool AppendBoundedString(
        IncrementalHash hash,
        string? value,
        ref long aggregateUtf8Bytes)
    {
        // An absent row differs from an empty one by a negative length.
        if (value is null)
        {
            AppendInt32(hash, -1);
            return true;
        }

        // The length of the row in bytes is needed both for the limit and for the hash.
        var length = Encoding.UTF8.GetByteCount(value);
        // Going beyond the common limit on the text is a rejection, and not a truncation.
        if (length > MaximumLessonUtf8Bytes - aggregateUtf8Bytes)
            return false;
        // The common text counter is increased by the length of this row.
        aggregateUtf8Bytes += length;
        // The bytes of the row are counted once and go into the hash after their own length.
        var bytes = Encoding.UTF8.GetBytes(value);
        AppendInt32(hash, bytes.Length);
        hash.AppendData(bytes);
        return true;
    }

    // Adds an integer into the hash with the least significant byte first.
    private static void AppendInt32(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    // Adds a long integer into the hash with the least significant byte first.
    private static void AppendInt64(IncrementalHash hash, long value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }
}
