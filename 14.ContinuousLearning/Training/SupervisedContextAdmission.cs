// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using AgentInfrastructure;

/// <summary>
/// One already encoded supervised row. Admission reads its source identity and
/// its token count. It does not change the text, the tokens, or the weights.
/// </summary>
public sealed class SupervisedEncodedRow
{
    // Keeps the identity and the tokens exactly as the caller encoded them.
    public SupervisedEncodedRow(string? sourceId, IReadOnlyList<int>? tokenIds)
    {
        // The source identity stays as supplied, including when it is missing.
        SourceId = sourceId;
        // The token list stays as supplied. Its count is the encoded length.
        TokenIds = tokenIds;
    }

    // Source identity of this encoded row. Admission does not rewrite it.
    public string? SourceId { get; }

    // Tokens already encoded for this row. Admission does not copy or edit them.
    public IReadOnlyList<int>? TokenIds { get; }
}

/// <summary>
/// The admission record for one source index: identity, encoded length,
/// status, and reason. The token list is the same list the caller supplied.
/// </summary>
public sealed class SupervisedContextRowDecision
{
    // Builds one record for a row that has already passed identity checks.
    public SupervisedContextRowDecision(
        int sourceIndex,
        string sourceId,
        int encodedLength,
        string status,
        string reason,
        IReadOnlyList<int> tokenIds)
    {
        // The position of this row in the caller's list.
        SourceIndex = sourceIndex;
        // The caller's source identity, unchanged.
        SourceId = sourceId;
        // The number of already encoded tokens.
        EncodedLength = encodedLength;
        // Admitted or Deferred. The row is not deleted in either case.
        Status = status;
        // Why this row was admitted or deferred.
        Reason = reason;
        // The original token list, not a rewritten copy.
        TokenIds = tokenIds;
    }

    // Index of this row in the immutable source list.
    public int SourceIndex { get; }

    // Source identity kept from the encoded row.
    public string SourceId { get; }

    // Encoded token count kept from the encoded row.
    public int EncodedLength { get; }

    // Admitted when the length fits, otherwise Deferred.
    public string Status { get; }

    // Plain reason for the status above.
    public string Reason { get; }

    // Original encoded tokens, in their original order.
    public IReadOnlyList<int> TokenIds { get; }
}

/// <summary>
/// Admitted rows in source order and deferred rows in source order.
/// Neither list is a rewrite of the caller's list.
/// </summary>
public sealed class SupervisedContextAdmissionResult
{
    // Stores the two ordered partitions produced by one admission pass.
    public SupervisedContextAdmissionResult(
        IReadOnlyList<SupervisedContextRowDecision> admitted,
        IReadOnlyList<SupervisedContextRowDecision> deferred)
    {
        // Rows whose encoded length fits the selected model.
        Admitted = admitted;
        // Rows kept aside because they are shorter than 2 or longer than the window.
        Deferred = deferred;
    }

    // Fitting rows, in the same relative order as the source list.
    public IReadOnlyList<SupervisedContextRowDecision> Admitted { get; }

    // Deferred rows, in the same relative order as the source list.
    public IReadOnlyList<SupervisedContextRowDecision> Deferred { get; }
}

/// <summary>
/// Splits one immutable list of already encoded rows by the selected model's
/// context length. A short or long row is deferred. A duplicate source identity
/// refuses the whole list.
/// </summary>
public static class SupervisedContextAdmission
{
    // A next-token step needs at least two encoded tokens.
    public const int MinimumEncodedLength = 2;

    // Status of a row whose length fits 2 through context length + 1.
    public const string AdmittedStatus = "Admitted";

    // Status of a row that stays in the receipt but is not trained.
    public const string DeferredStatus = "Deferred";

    // Reason stored on every admitted row.
    public const string FitsReason =
        "Encoded length is inside 2 through context length + 1.";

    // Reason stored when the encoded row is shorter than two tokens.
    public const string ShorterThanTwoReason =
        "Encoded length is shorter than 2 tokens.";

    // Reason stored when the encoded row is longer than the selected window.
    public const string LongerThanContextReason =
        "Encoded length is longer than context length + 1.";

    // Refusal when the caller did not supply a list.
    public const string RowsRequiredCode =
        "SUPERVISED_CONTEXT_ADMISSION_ROWS_REQUIRED";

    // Refusal when the selected model context cannot host a legal row.
    public const string ContextLengthInvalidCode =
        "SUPERVISED_CONTEXT_LENGTH_INVALID";

    // Refusal when a row has no source identity or no token list.
    public const string EncodedRowInvalidCode =
        "SUPERVISED_ENCODED_ROW_INVALID";

    // Refusal of the whole list when the same source identity appears twice.
    public const string DuplicateSourceIdCode =
        "TRAINING_SOURCE_ID_DUPLICATE";

    // Partitions the list. The caller's list, texts, tokens, and weights stay as they were.
    public static OperationResult<SupervisedContextAdmissionResult> Partition(
        IReadOnlyList<SupervisedEncodedRow>? encodedRows,
        int contextLength)
    {
        // A missing list is a refusal, not an empty admission.
        if (encodedRows is null)
        {
            return OperationResult<SupervisedContextAdmissionResult>.Fail(
                "Supervised context admission requires the encoded rows.",
                RowsRequiredCode);
        }

        // The selected context must be able to hold a two-token row, and adding one must fit in an int.
        if (contextLength < 1 || contextLength == int.MaxValue)
        {
            return OperationResult<SupervisedContextAdmissionResult>.Fail(
                "Supervised context admission requires the selected model's context length.",
                ContextLengthInvalidCode);
        }

        // The longest legal encoded row is the selected context length plus one target position.
        var maximumEncodedLength = contextLength + 1;
        // Source identities already seen. A second copy refuses the whole list.
        var seenSourceIds = new HashSet<string>(StringComparer.Ordinal);
        // Fitting rows, appended only in source order.
        var admitted = new List<SupervisedContextRowDecision>();
        // Short and long rows, appended only in source order.
        var deferred = new List<SupervisedContextRowDecision>();
        // Walk the source indexes from first to last. Nothing is sorted or removed from the caller.
        for (var sourceIndex = 0; sourceIndex < encodedRows.Count; sourceIndex++)
        {
            // The row at this source index.
            var row = encodedRows[sourceIndex];
            // A hole in the list is a bad request, not a row to skip.
            if (row is null)
            {
                return OperationResult<SupervisedContextAdmissionResult>.Fail(
                    "Supervised context admission received an empty row.",
                    EncodedRowInvalidCode);
            }

            // Identity as supplied at this index.
            var sourceId = row.SourceId;
            // Tokens as supplied at this index.
            var tokenIds = row.TokenIds;
            // A blank identity or a missing token list cannot be deferred under another name.
            if (string.IsNullOrWhiteSpace(sourceId) || tokenIds is null)
            {
                return OperationResult<SupervisedContextAdmissionResult>.Fail(
                    "Supervised context admission requires a source identity and encoded tokens.",
                    EncodedRowInvalidCode);
            }

            // The second time this identity appears, the whole list is refused.
            if (!seenSourceIds.Add(sourceId))
            {
                return OperationResult<SupervisedContextAdmissionResult>.Fail(
                    "Duplicate SourceId refuses the whole encoded list.",
                    DuplicateSourceIdCode);
            }

            // The encoded length is the token count. The tokens themselves stay untouched.
            var encodedLength = tokenIds.Count;
            // Shorter than two tokens: keep the row in the deferred partition.
            if (encodedLength < MinimumEncodedLength)
            {
                deferred.Add(new SupervisedContextRowDecision(
                    sourceIndex,
                    sourceId,
                    encodedLength,
                    DeferredStatus,
                    ShorterThanTwoReason,
                    tokenIds));
            }
            // Longer than the selected context plus one: keep the row in the deferred partition.
            else if (encodedLength > maximumEncodedLength)
            {
                deferred.Add(new SupervisedContextRowDecision(
                    sourceIndex,
                    sourceId,
                    encodedLength,
                    DeferredStatus,
                    LongerThanContextReason,
                    tokenIds));
            }
            // The length fits. Keep the row in the admitted partition.
            else
            {
                admitted.Add(new SupervisedContextRowDecision(
                    sourceIndex,
                    sourceId,
                    encodedLength,
                    AdmittedStatus,
                    FitsReason,
                    tokenIds));
            }
        }

        // Both partitions keep source order. The caller's list was not rewritten.
        return OperationResult<SupervisedContextAdmissionResult>.Ok(
            new SupervisedContextAdmissionResult(
                admitted.ToArray(),
                deferred.ToArray()));
    }
}

/// <summary>
/// Separate supervised fine-tuning (SFT) entry. It admits encoded rows before
/// any train handoff. An all-deferred list is refused and train is not called.
/// </summary>
public static class SupervisedContextSftEntry
{
    // Named refusal when every row was deferred, so there is nothing to train.
    public const string DeferredOnlyCode = "DEFERRED_ONLY";

    // Calls admission first. A partial list is handed once to the train path.
    // This method does not walk the rows through a multi-row training campaign.
    public static OperationResult<SupervisedContextSftEntryResult> Enter(
        IReadOnlyList<SupervisedEncodedRow>? encodedRows,
        int contextLength,
        SupervisedAdmittedRowTrain? train)
    {
        // Admission sees the encoded list and the selected context before any train call.
        var admission = SupervisedContextAdmission.Partition(encodedRows, contextLength);
        // A duplicate identity or a bad request stops here, and train is not called.
        if (!admission.IsSuccess)
        {
            return admission.MapError<SupervisedContextSftEntryResult>();
        }

        // A successful admission still has to expose a partition.
        if (admission.Value is null)
        {
            return OperationResult<SupervisedContextSftEntryResult>.Fail(
                "Supervised context admission returned no partition.",
                SupervisedContextAdmission.EncodedRowInvalidCode);
        }

        // Fitting rows, already in source order.
        var admitted = admission.Value.Admitted;
        // Deferred rows, already in source order.
        var deferred = admission.Value.Deferred;
        // Every row was deferred. Refuse before the train path.
        if (admitted.Count == 0)
        {
            return OperationResult<SupervisedContextSftEntryResult>.Fail(
                "Every encoded row is deferred. Supervised training is not called.",
                DeferredOnlyCode);
        }

        // One handoff of the ordered admitted rows. There is no per-row training loop here.
        var trainCallCount = 0;
        // The caller supplies the existing trainer path. This entry only exposes the admitted rows to it.
        if (train is not null)
        {
            train(admitted);
            // The handoff is one call for the whole admitted list, not one update per source row.
            trainCallCount = 1;
        }

        // The result shows the same ordered partitions and how many times train was called.
        return OperationResult<SupervisedContextSftEntryResult>.Ok(
            new SupervisedContextSftEntryResult(
                admitted,
                deferred,
                trainCallCount));
    }
}

/// <summary>
/// Receives the ordered admitted rows from the SFT entry. The entry calls it
/// once for a partial list and does not call it when every row is deferred.
/// </summary>
public delegate void SupervisedAdmittedRowTrain(
    IReadOnlyList<SupervisedContextRowDecision> admittedRows);

/// <summary>
/// The ordered rows exposed to the trainer path, plus how many times that
/// path was called. This slice does not carry a training campaign of its own.
/// </summary>
public sealed class SupervisedContextSftEntryResult
{
    // Stores the exposed partitions and the number of train handoffs.
    public SupervisedContextSftEntryResult(
        IReadOnlyList<SupervisedContextRowDecision> admitted,
        IReadOnlyList<SupervisedContextRowDecision> deferred,
        int trainCallCount)
    {
        // Admitted rows in source order, ready for the existing trainer path.
        Admitted = admitted;
        // Deferred rows in source order. They were not deleted.
        Deferred = deferred;
        // Zero when train was not supplied. One after the single handoff.
        TrainCallCount = trainCallCount;
    }

    // Ordered admitted rows exposed to the trainer path.
    public IReadOnlyList<SupervisedContextRowDecision> Admitted { get; }

    // Ordered deferred rows kept out of the train handoff.
    public IReadOnlyList<SupervisedContextRowDecision> Deferred { get; }

    // How many times this entry called the train handoff.
    public int TrainCallCount { get; }
}
