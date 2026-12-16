// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Saving the trained candidate that lost.
//
// WHAT THIS REPAIRS, IN THE CODE.
// Purpose: plan one hundred thirty-nine, section R117-03; audit one hundred thirty-eight,
// finding F01 (loss of already paid-for trained work when two writers conflict).
//
// The defect. In TranslationMachine.cs the publication refusal on a base mismatch said
// literally "the trained candidate has been saved" (line 147), while the neighbouring comment
// on lines 375-377 honestly admitted the opposite: "the trained candidate stays in the private
// copy and simply goes out of scope". The private copy of the trained state
// (stagedRuntime, lines 281-294) was passed only into the conditional publication on lines
// 363-373 and on a refusal disappeared together with the call frame. The refusal on lines 378-380
// returned the code "the state version has changed" without a locator, a descriptor or a path,
// so the caller could neither read the candidate nor verify the promise. Paid-for
// training was lost while the message called it saved.
//
// WHY THE ORDINARY SAVE PATH IS UNUSABLE HERE. The ordinary SaveCheckpointAsync calls
// ExportCheckpoint, and that one reads the CURRENT published version. After losing
// a compare-and-swap the current version is the WINNER, so the ordinary path would write
// the winner under the candidate's name — a lie about the data. So the candidate record is built
// from its own version holder and its own private runtime copy.
//
// WHAT IS DONE HERE.
// First: the candidate record contains the ACTUAL state — the assembled checkpoint,
// not an expected journal of lessons.
// Second: "saved" is said only after the write is confirmed. Confirmation means
// re-reading the written bytes from disk and cross-checking their digest, not a successful return
// of the write call.
// Third: on a storage error a separate named failure is returned,
// CANDIDATE_PERSISTENCE_FAILED, and the word "saved" is not uttered in that case.
// Fourth: the locator of the record is verifiable — it is a path that outlives the process, not
// a local variable.
// Fifth: the digest of the written bytes confirms the saved bytes, while the state identity
// compares the canonical content of the state WITHOUT the export time, so a new export
// time does not create a false divergence when a restored state is cross-checked.
// Sixth: re-reading the record starts no training: there is not a single call here to
// trainers, to the model or to the network.

namespace TranslationDomain;

using System.Security.Cryptography; // The digest of the written bytes for confirming the write.
using System.Text;                  // UTF-8 encoding without changing the bytes of the text.
using System.Text.Json;             // The single rule for writing state into text.
using AgentInfrastructure;          // The operation-result envelope of this assembly.

/// <summary>
/// The cost already paid by the candidate that lost. It is needed so the record shows what
/// exactly would be lost if it were silently discarded.
/// </summary>
public sealed record TranslationLostCandidateCost(
    int RowsTrained,   // How many training rows the candidate already applied to its own copy.
    long CpuMs,        // Processor time already spent on those rows.
    long ElapsedMs,    // Elapsed time of the candidate's work.
    long PeakRamMb);   // The largest memory occupied during the candidate's work.

/// <summary>
/// The record of the candidate that lost: what its base is, who won, what exactly it learned and
/// why publication was refused. It carries the actual state, not a journal of lessons.
/// </summary>
public sealed record TranslationLostCandidateArtifact(
    int SchemaVersion,                                     // The format version of the record itself.
    string MachineId,                                      // The identity of the machine that owns the candidate.
    string DomainTag,                                      // The subject domain of the machine.
    // A LONG integer type: the number comes from the publication counter, which is declared long.
    // An ordinary integer would not compile here, and a cast would silently truncate the number
    // past the ordinary integer limit — and two different bases would get one number. For files
    // already written this is safe: a number in text is written and read as an ordinary number,
    // and earlier small values parse into a long without loss.
    long BaseStateVersionNumber,
    string BaseSemanticVersion,                            // The semantic version number of the same base.
    // The number of the version that won the compare-and-swap, OR an empty value when
    // there was no winner at all.
    //
    // What was wrong. This field used to be filled with the number of the current published version on
    // every refusal path. On the CANCELLATION path there is no competitor, the base itself stays current,
    // and the record read as if the base had "beaten" the candidate. This is a lie about what happened.
    //
    // What it is now. An empty value says directly: there was no winner, publication did not
    // happen because of cancellation and did not lose to someone else's work. A reader of the
    // record tells two completely different events apart without guessing.
    // A LONG integer type that may be empty — for the same reason as the base.
    long? WinningStateVersionNumber,
    string CandidateBatchId,                               // The identity of the candidate's training batch.
    string CandidateSemanticVersion,                       // The semantic version number of the candidate itself.
    string CandidateStateIdentity,                         // The candidate's state identity without the export time.
    TranslationMachineCheckpoint CandidateCheckpoint,       // The ACTUAL state of the candidate in full.
    IReadOnlyList<string> LineageExampleIdentities,         // Provenance: the identities of the candidate's training rows.
    TranslationLostCandidateCost Cost,                      // The cost the candidate has already paid.
    string RefusalErrorCode,                                // The publication refusal code.
    string RefusalReason,                                   // The human reason for the publication refusal.
    DateTimeOffset BuiltAtUtc);                             // The time the record was built.

/// <summary>
/// A verifiable locator of the saved candidate record. It is returned only after
/// a confirmed write, so its presence is itself the proof that the record is saved.
/// </summary>
public sealed record TranslationLostCandidateArtifactRef(
    string Locator,                   // The path to the record: unlike a variable, it outlives the process.
    string WrittenBytesHash,          // The digest of the bytes actually written and re-read.
    string CandidateStateIdentity,    // The candidate's state identity without the export time.
    long BaseStateVersionNumber,      // The candidate's base; a long integer, like the publication counter itself.
    long? WinningStateVersionNumber); // The winning version, or an empty value when there was no winner.

/// <summary>
/// The store of candidates that lost. A separate contract is needed so the machine knows nothing
/// about the file system and so a storage failure can be checked without a real disk.
/// </summary>
public interface ITranslationLostCandidateStore
{
    /// <summary>
    /// Saves the candidate record and returns a verifiable locator. Success is returned
    /// ONLY after the write has been confirmed by re-reading.
    /// </summary>
    OperationResult<TranslationLostCandidateArtifactRef> Save(TranslationLostCandidateArtifact artifact);
}

/// <summary>
/// The single rule for writing state into text and onto disk. One place is responsible both for
/// the conversion into text and for the atomic replacement of the file, so the rule has no weak
/// twin in another method.
/// </summary>
public static class TranslationAtomicJsonWriter
{
    /// <summary>Converts any state record into text by one shared rule.</summary>
    public static string Serialize(object payload)
        => JsonSerializer.Serialize(payload, TranslationCheckpointJsonOptions.Standard); // One rule for every record.

    /// <summary>
    /// The state identity of a checkpoint WITHOUT the export time: a cross-check of a
    /// restored state must not fail because of a new wall clock.
    /// </summary>
    public static string CanonicalStateIdentity(TranslationMachineCheckpoint checkpoint)
    {
        var withoutExportTime = checkpoint with { ExportedAtUtc = DateTimeOffset.UnixEpoch }; // The export time is zeroed.
        return HashOfText(Serialize(withoutExportTime));                                      // The digest of the canonical content.
    }

    // Utf8BytesOf — the ONLY definition of the record bytes for this type.
    //
    // What exactly was broken. The digest was computed from `Encoding.UTF8.GetBytes(text)`, that
    // is WITHOUT the byte-order mark, while the write went through `File.WriteAllText` with the
    // same `Encoding.UTF8`, which DOES emit that mark at the start of the file. So the bytes
    // re-read from disk always differed from the computed ones by exactly the first three bytes,
    // the write confirmation could NEVER match, and a truthful "saved" was never returned.
    //
    // Why it is like this. The encoding is declared explicitly and without the mark: one and the same byte array
    // goes into the digest, into the write and into the comparison after the re-read. Text readers do not suffer:
    // they stripped the mark themselves anyway, and parsing JSON with a leading mark is impossible at all.
    private static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>The record bytes: one definition for the digest, the write and the re-read.</summary>
    public static byte[] Utf8BytesOf(string? text)
        => Utf8WithoutByteOrderMark.GetBytes(text ?? string.Empty); // Empty text yields an empty array.

    /// <summary>The digest of the text: hexadecimal notation without separators.</summary>
    public static string HashOfText(string text)
    {
        var bytes = Utf8BytesOf(text);                             // The same bytes that will land on disk.
        return Convert.ToHexString(SHA256.HashData(bytes));        // The hexadecimal notation of the digest.
    }

    /// <summary>The digest of bytes already read from disk: confirmation of exactly what was written.</summary>
    public static string HashOfBytes(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes ?? Array.Empty<byte>())); // Empty bytes do not break the digest.

    /// <summary>
    /// An atomic write of text at a path: first into a temporary file, then a move
    /// by a single operation, so no partially written file remains even on an interruption.
    /// </summary>
    public static OperationResult<string> WriteAtomically(string? path, string? json)
    {
        if (string.IsNullOrWhiteSpace(path))
            return OperationResult<string>.Fail("Путь записи обязателен.", "WRITE_PATH_REQUIRED"); // Without a path there is nowhere to write.

        try
        {
            var directory = Path.GetDirectoryName(path!);                    // The write directory.
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory!);                       // A missing directory is created.

            var temporaryPath = path! + ".tmp";                              // The temporary name before the atomic replacement.
            // EXACTLY the bytes the digest is computed from are written: without a byte-order mark,
            // so what is re-read from disk matches what was computed instead of differing by three bytes.
            File.WriteAllBytes(temporaryPath, Utf8BytesOf(json));            // The write into the temporary file.
            File.Move(temporaryPath, path!, overwrite: true);                // The atomic replacement of the target file.

            return OperationResult<string>.Ok(Path.GetFullPath(path!));      // The full path as a verifiable locator.
        }
        catch (Exception error)
        {
            return OperationResult<string>.Fail(error.Message, "WRITE_FAILED"); // A storage error is named, not hidden.
        }
    }

    /// <summary>
    /// The same atomic write for callers that work with awaiting. The temporary file naming
    /// rule and the order of operations here are exactly the same.
    /// </summary>
    public static async Task<OperationResult<string>> WriteAtomicallyAsync(
        string? path,
        string? json,
        CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested)
            return OperationResult<string>.Fail("Запись отменена.", "CANCELLED"); // Cancellation is named separately.

        if (string.IsNullOrWhiteSpace(path))
            return OperationResult<string>.Fail("Путь записи обязателен.", "WRITE_PATH_REQUIRED"); // Without a path there is nowhere to write.

        try
        {
            var directory = Path.GetDirectoryName(path!);                     // The write directory.
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory!);                        // A missing directory is created.

            var temporaryPath = path! + ".tmp";                               // The temporary name before the atomic replacement.
            // The second writer must write the same bytes as the first: otherwise the write
            // confirmation would depend on which of the two paths put the file on disk.
            await File.WriteAllBytesAsync(temporaryPath, Utf8BytesOf(json), ct); // The write into the temporary file.
            File.Move(temporaryPath, path!, overwrite: true);                 // The atomic replacement of the target file.

            return OperationResult<string>.Ok(Path.GetFullPath(path!));       // The full path as a verifiable locator.
        }
        catch (Exception error)
        {
            return OperationResult<string>.Fail(error.Message, "WRITE_FAILED"); // A storage error is named, not hidden.
        }
    }
}

/// <summary>
/// A file-based store of candidates that lost. The file name is derived from the state identity,
/// so one and the same candidate does not multiply into copies under different names.
/// </summary>
public sealed class TranslationFileLostCandidateStore : ITranslationLostCandidateStore
{
    /// <summary>The directory where the records of candidates that lost live.</summary>
    private readonly string _directory;

    /// <summary>The directory is set from outside: the machine itself knows nothing about the file system.</summary>
    public TranslationFileLostCandidateStore(string directory)
        => _directory = directory ?? string.Empty; // An empty directory leads to a named failure, not to an exception.

    /// <summary>
    /// Writes the candidate record and CONFIRMS it: the file is re-read from disk and the digest
    /// of the re-read bytes is cross-checked against the digest of the written text. Only after
    /// that is the locator returned, that is, only then is the word "saved" truthful.
    /// </summary>
    public OperationResult<TranslationLostCandidateArtifactRef> Save(TranslationLostCandidateArtifact artifact)
    {
        if (artifact is null)
            return OperationResult<TranslationLostCandidateArtifactRef>.Fail(
                "Запись кандидата обязательна.", "CANDIDATE_ARTIFACT_REQUIRED"); // There is nothing to save.

        if (string.IsNullOrWhiteSpace(_directory))
            return OperationResult<TranslationLostCandidateArtifactRef>.Fail(
                "Каталог записей проигравших кандидатов не назначен.", "CANDIDATE_STORE_DIRECTORY_REQUIRED"); // No path has been assigned.

        var json = TranslationAtomicJsonWriter.Serialize(artifact);          // The text of the record by one shared rule.
        var expectedHash = TranslationAtomicJsonWriter.HashOfText(json);     // The digest of what we are about to write.

        // The file name is derived from the state identity: one and the same work means one file.
        var shortIdentity = artifact.CandidateStateIdentity.Length >= 16
            ? artifact.CandidateStateIdentity.Substring(0, 16)
            : artifact.CandidateStateIdentity;                               // The short part of the identity for the name.
        var path = Path.Combine(_directory, "lost-candidate-" + shortIdentity + ".json"); // The full name of the record.

        var written = TranslationAtomicJsonWriter.WriteAtomically(path, json); // The atomic write onto disk.
        if (!written.IsSuccess)
            return OperationResult<TranslationLostCandidateArtifactRef>.Fail(
                "Запись проигравшего кандидата не сохранена: " + written.ErrorMessage,
                TranslationMachine.CandidatePersistenceFailedErrorCode);      // A storage failure is named with its own code.

        byte[] readBack;                                                      // The bytes actually lying on disk.
        try
        {
            readBack = File.ReadAllBytes(written.Value!);                      // Re-reading the written file.
        }
        catch (Exception error)
        {
            return OperationResult<TranslationLostCandidateArtifactRef>.Fail(
                "Запись проигравшего кандидата не перечитывается: " + error.Message,
                TranslationMachine.CandidatePersistenceFailedErrorCode);       // An unconfirmed write does not count as saved.
        }

        var actualHash = TranslationAtomicJsonWriter.HashOfBytes(readBack);    // The digest of the re-read bytes.
        if (!string.Equals(actualHash, expectedHash, StringComparison.Ordinal))
            return OperationResult<TranslationLostCandidateArtifactRef>.Fail(
                "Перечитанные байты записи кандидата не совпали с записанными.",
                TranslationMachine.CandidatePersistenceFailedErrorCode);       // A byte divergence is a failure, not a success.

        return OperationResult<TranslationLostCandidateArtifactRef>.Ok(
            new TranslationLostCandidateArtifactRef(
                written.Value!,                        // A verifiable locator: a path that outlives the process.
                actualHash,                            // The digest of the confirmed bytes.
                artifact.CandidateStateIdentity,       // The state identity without the export time.
                artifact.BaseStateVersionNumber,       // The candidate's base.
                artifact.WinningStateVersionNumber));  // The winning version at the moment of the refusal.
    }
}
