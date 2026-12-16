// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace DPO.Models;

// The author kind for each side is stored as a type so bridges do not pass
// free text into the trainer or replace a legally significant source with a synonym.
public enum DpoPairSideAuthorKind
{
    // The user wrote this side; this is a separate legitimate source from a model.
    User = 1,

    // A local model is distinguished from an external paid model because its output can
    // be used under different admission rules without the licensing risk of a paid API.
    LocalModel = 2,

    // An open teacher denotes a source permitted as a training signal.
    OpenTeacher = 3,

    // A deterministic generator records a programmatically created side of a pair,
    // where reproducibility matters more than the identity of a human author.
    DeterministicGenerator = 4,

    // A paid external model has a separate value: the trainer boundary
    // rejects it on either side of a pair before weights change.
    PaidExternalModel = 5
}

// Pair admission is immutable after issuance: the fingerprint, authors, and issuer must
// remain the same descriptor that arrived with the specific pair.
public sealed record DpoTrainerPairAdmission
{
    // The trainer boundary needs this code for a stable rejection if a batch arrives
    // through the legacy path without an admission descriptor.
    public const string MissingErrorCode = "DPO_PAIR_ADMISSION_MISSING";

    // The trainer boundary needs this code for stable rejection of a paid-model side;
    // the check examines both sides, not just chosen.
    public const string PaidExternalModelSideErrorCode =
        "DPO_PAIR_ADMISSION_PAID_MODEL_SIDE";

    private const string FingerprintDomainSeparator =
        "DPO_TRAINER_PAIR_ADMISSION_CONTENT_SHA256_V1";

    internal DpoTrainerPairAdmission(
        DpoPairSideAuthorKind chosenAuthor,
        DpoPairSideAuthorKind rejectedAuthor,
        string question,
        string chosen,
        string rejected,
        string issuerName)
    {
        // The internal friend-access path must fail just as strictly as
        // the public admission boundary: a numeric cast must not create a new author kind.
        EnsureKnownAuthor(chosenAuthor, nameof(chosenAuthor));
        EnsureKnownAuthor(rejectedAuthor, nameof(rejectedAuthor));

        // The constructor needs the texts themselves to compute the fingerprint; a friend
        // assembly cannot bypass hashing by passing a ready-made string without the pair.
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(chosen);
        ArgumentNullException.ThrowIfNull(rejected);

        // Issuer is stored as part of provenance; an empty name would make the descriptor
        // unsuitable for auditing, even if the call did not come through the factory.
        ArgumentNullException.ThrowIfNull(issuerName);
        if (string.IsNullOrWhiteSpace(issuerName))
        {
            throw new ArgumentException(
                "DPO pair admission issuer name is required.",
                nameof(issuerName));
        }

        ChosenAuthor = chosenAuthor;
        RejectedAuthor = rejectedAuthor;
        HasPaidExternalModelSide = ContainsPaidExternalModelSide(
            chosenAuthor,
            rejectedAuthor);
        ContentFingerprintSha256 = ComputeContentFingerprintSha256(
            question,
            chosen,
            rejected);
        IssuerName = issuerName;
    }

    // The author of the preferred side is needed separately from the pair because
    // DpoPair itself stores only three strings and does not know the sides' provenance.
    public DpoPairSideAuthorKind ChosenAuthor { get; }

    // The author of the rejected side is stored separately: the paid-model restriction must
    // eventually examine both sides, not just chosen.
    public DpoPairSideAuthorKind RejectedAuthor { get; }

    // The constructor derives the flag from the two authors; calling code cannot pass
    // a separate bool and accidentally make the descriptor inconsistent.
    public bool HasPaidExternalModelSide { get; }

    // The fingerprint binds admission to the exact UTF-8 bytes of Prompt/Chosen/Rejected
    // without trimming, normalization, or ambiguous string concatenation.
    public string ContentFingerprintSha256 { get; }

    // Issuer answers "who issued admission" but does not claim that the trainer
    // is already required to accept the pair for training.
    public string IssuerName { get; }

    private static void EnsureKnownAuthor(
        DpoPairSideAuthorKind author,
        string parameterName)
    {
        if (!Enum.IsDefined(typeof(DpoPairSideAuthorKind), author))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                author,
                "Unknown DPO pair side author kind.");
        }
    }

    private static bool ContainsPaidExternalModelSide(
        DpoPairSideAuthorKind chosenAuthor,
        DpoPairSideAuthorKind rejectedAuthor)
        => chosenAuthor is DpoPairSideAuthorKind.PaidExternalModel ||
           rejectedAuthor is DpoPairSideAuthorKind.PaidExternalModel;

    private static string ComputeContentFingerprintSha256(
        string question,
        string chosen,
        string rejected)
    {
        using var stream = new MemoryStream();
        var domainBytes = Encoding.ASCII.GetBytes(FingerprintDomainSeparator);

        // The schema version is written into the hash stream itself: a future fingerprint format will not
        // collide byte-for-byte with the old one for the same three texts.
        WriteLittleEndianInt32(stream, domainBytes.Length);
        stream.Write(domainBytes);

        // Each field receives a name and length before its value so swapping
        // roles or concatenating "ab"+"c" versus "a"+"bc" changes the fingerprint.
        WriteFramedUtf8Field(stream, "prompt", question);
        WriteFramedUtf8Field(stream, "chosen", chosen);
        WriteFramedUtf8Field(stream, "rejected", rejected);

        return Convert
            .ToHexString(SHA256.HashData(stream.ToArray()))
            .ToLowerInvariant();
    }

    private static void WriteFramedUtf8Field(
        Stream stream,
        string fieldName,
        string value)
    {
        var fieldNameBytes = Encoding.UTF8.GetBytes(fieldName);
        var valueBytes = Encoding.UTF8.GetBytes(value);

        // The field name is framed too, so a future format does not depend on
        // an implicit agreement about byte positions in the stream.
        WriteLittleEndianInt32(stream, fieldNameBytes.Length);
        stream.Write(fieldNameBytes);

        // The length is in UTF-8 bytes, not .NET characters: this makes the fingerprint
        // identical across platforms and sensitive to raw content.
        WriteLittleEndianInt64(stream, valueBytes.LongLength);
        stream.Write(valueBytes);
    }

    private static void WriteLittleEndianInt32(Stream stream, int value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, value);
        stream.Write(buffer);
    }

    private static void WriteLittleEndianInt64(Stream stream, long value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(buffer, value);
        stream.Write(buffer);
    }
}

// AdmittedDpoPair carries the minimal three-string pair with its descriptor:
// the consumer receives both parts in one type and does not lose their association across bridges.
public sealed record AdmittedDpoPair
{
    internal AdmittedDpoPair(
        DpoPair pair,
        DpoTrainerPairAdmission admission)
    {
        // The pair is required: admission without the source strings cannot be inspected
        // visually or safely converted into the old DpoBatch.
        ArgumentNullException.ThrowIfNull(pair);

        // Admission is required: this type means an already-issued permit, not
        // a nullable container for the old three-field path.
        ArgumentNullException.ThrowIfNull(admission);

        Pair = pair;
        Admission = admission;
    }

    // The original Prompt/Chosen/Rejected remain in DpoPair without changing their byte-level meaning;
    // this preserves compatibility with the existing minimal contract.
    public DpoPair Pair { get; }

    // The descriptor carries side authorship, the fingerprint, and issuer alongside the pair.
    public DpoTrainerPairAdmission Admission { get; }
}

// The admission boundary lives in the DPO assembly so upper layers can issue admission without
// a circular reference to the richer ContinuousLearning pair.
public static class DpoTrainerPairCustoms
{
    public static AdmittedDpoPair CreateAdmitted(
        string question,
        string chosen,
        string rejected,
        DpoPairSideAuthorKind chosenAuthor,
        DpoPairSideAuthorKind rejectedAuthor,
        string issuerName)
    {
        var admission = new DpoTrainerPairAdmission(
            chosenAuthor,
            rejectedAuthor,
            question,
            chosen,
            rejected,
            issuerName);

        var pair = new DpoPair
        {
            Prompt = question,
            Chosen = chosen,
            Rejected = rejected
        };

        return new AdmittedDpoPair(pair, admission);
    }
}
