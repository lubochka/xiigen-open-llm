// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

using System.Security.Cryptography;
using System.Text;

// A trusted stream of predicates of ONE file of one project.
//
// Why it is needed. Before this repair a pair of training predicates was a nameless pair of numbers:
// one could not say by it from which file and from which place it was taken. Therefore
// a match of the number of pairs and a match of the values looked like a proof of the same
// material, although the material could be another one, from another file or even from another project.
// The key of the stream (the project and the file), the actual token identifiers and the recomputed fingerprint
// make the provenance checkable and not merely declared.
public sealed record E43TrustedStream(
    string ProjectId,              // The project to which the file belongs.
    string FilePath,               // The path of the file inside this project.
    IReadOnlyList<int> TokenIds,   // The actual predicate identifiers in the order of reading the file.
    string ContentHash);           // The fingerprint recomputed from the key and the identifiers themselves.

// A pair of training predicates in which BOTH ends are bound to one stream, position and value.
//
// The position is the place of the pair's FIRST end in the stream. The second end must stand at the next
// position of the same stream: this is precisely what "next is really the next one" means.
public sealed record E43TrustedPair(
    string ProjectId,   // The project of the stream from which the pair was taken.
    string FilePath,    // The file of the stream from which the pair was taken.
    int Position,       // The position of the pair's first end in the stream.
    int Current,        // The value of the first end.
    int Next);          // The value of the second end.

// The provenance of the pair's ends: the assembly of trusted streams, the slicing of pairs inside a stream and the check
// of a pair against the streams.
//
// What was wrong. The former slicing put the predicates of ALL files into one list and
// then took neighbouring elements (`35.ExperimentsV2/Experiments/E43ReplayBuffer.cs`, the former
// lines 78-87). At each file boundary this gave a seam pair: the last predicate of one file
// became "previous" for the first predicate of the next file. There is no such pair in the material
// at all: the concatenation invented it. The pair had neither a project, nor a file, nor a position,
// so there was nothing by which to tell a legitimate pair from a seam or from a pair of another project.
//
// What it became. A stream is declared together with its key and fingerprint; pairs are sliced ONLY
// inside one stream, so seams do not arise by construction; each pair carries the key,
// the position and both values, and the check of a pair compares all this with the actual stream. All the refusals are
// named results and not exceptions.
//
// The fingerprint rule here is the same as that of the only owner of field encoding in the capability
// training project (`18.CapabilityTraining/UnambiguousFieldEncoding.cs`): the length of a field
// is declared before its bytes, a counted value has its own tag. This is a SECOND implementation of the same
// rule, and I name the reason directly: the owner is declared internal in another assembly, and this assembly of experiments
// has no reference to it. The agreement of the two implementations is pinned by a test that
// computes one and the same input both ways and requires the fingerprints to be equal.
public static class E43PairProvenance
{
    // The version of the stream encoding rule. It is a part of the fingerprint itself.
    public const string StreamEncodingVersion = "length-prefixed-utf8-be32-sha256-v1";

    // The purpose of the stream: it tells a provenance fingerprint from any other fingerprint.
    public const string StreamDigestPurpose = "e43-trusted-predicate-stream";

    // The smallest permissible length of a fingerprint in characters. A SHA-256 fingerprint in hexadecimal
    // notation takes exactly 64 characters; anything shorter is a fragment that must not be trusted.
    public const int FullHashLength = 64;

    // Two streams named one and the same key of a project and a file.
    public const string DuplicateStreamKeyCode = "E43_DUPLICATE_STREAM_KEY";

    // The fingerprint of the stream is not a lowercase hexadecimal notation.
    public const string MalformedHashCode = "E43_MALFORMED_STREAM_HASH";

    // The fingerprint of the stream is shorter than the full length: a fragment must not be compared.
    public const string ShortHashCode = "E43_SHORT_STREAM_HASH";

    // The declared fingerprint did not match the one recomputed from the identifiers themselves.
    public const string HashMismatchCode = "E43_STREAM_HASH_MISMATCH";

    // The key of the stream is empty: without a project and a file the provenance is not named.
    public const string EmptyStreamKeyCode = "E43_EMPTY_STREAM_KEY";

    // The pair refers to a project and a file that are not among the trusted streams.
    public const string UnknownStreamCode = "E43_UNKNOWN_STREAM";

    // The position of the pair goes beyond the stream or its second end is not the next element.
    public const string WrongPositionCode = "E43_WRONG_POSITION";

    // The value of the pair's end did not match the value of the stream at this position.
    public const string ValueMismatchCode = "E43_VALUE_MISMATCH";

    // ComputeStreamHash computes the fingerprint of a stream from its key and the actual identifiers.
    public static string ComputeStreamHash(
        string projectId,
        string filePath,
        IReadOnlyList<int> tokenIds)
    {
        var bytes = new List<byte>();                  // The accumulator of the fingerprint stream's bytes.
        AppendField(bytes, StreamEncodingVersion);     // The version of the encoding rule is the first field.
        AppendField(bytes, StreamDigestPurpose);       // The purpose of the stream is the second field.
        AppendField(bytes, projectId);                 // The project of the stream.
        AppendField(bytes, filePath);                  // The file of the stream.
        AppendCount(bytes, tokenIds?.Count ?? 0);      // The number of identifiers is declared before the identifiers themselves.
        foreach (var token in tokenIds ?? [])
            AppendCount(bytes, token);                 // Each identifier is a counted value of its own.

        // The fingerprint is computed once over the whole accumulated stream.
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray())).ToLowerInvariant();
    }

    // BuildStream assembles a trusted stream and computes its fingerprint itself.
    public static OperationResult<E43TrustedStream> BuildStream(
        string projectId,
        string filePath,
        IReadOnlyList<int> tokenIds)
    {
        if (string.IsNullOrWhiteSpace(projectId) || string.IsNullOrWhiteSpace(filePath))
            // Without a project and a file there is nothing to name the provenance with.
            return OperationResult<E43TrustedStream>.Fail(
                "Поток обязан назвать проект и файл: без ключа происхождение не проверяется.",
                EmptyStreamKeyCode);

        var tokens = (tokenIds ?? []).ToList();        // A copy of its own of the stream's identifiers.
        var hash = ComputeStreamHash(projectId, filePath, tokens); // The fingerprint from the material itself.
        return OperationResult<E43TrustedStream>.Ok(
            new E43TrustedStream(projectId, filePath, tokens, hash));
    }

    // RequireTrustedStreams checks the set of streams BEFORE the training: the keys are distinct, the fingerprints are
    // full, hexadecimal and match those recomputed from the identifiers themselves.
    public static OperationResult<IReadOnlyList<E43TrustedStream>> RequireTrustedStreams(
        IReadOnlyList<E43TrustedStream> streams)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal); // The stream keys already met.
        foreach (var stream in streams ?? [])
        {
            if (stream is null ||
                string.IsNullOrWhiteSpace(stream.ProjectId) ||
                string.IsNullOrWhiteSpace(stream.FilePath))
                // A stream without a key is rejected before any comparisons.
                return OperationResult<IReadOnlyList<E43TrustedStream>>.Fail(
                    "Поток обязан назвать проект и файл.", EmptyStreamKeyCode);

            var key = StreamKey(stream.ProjectId, stream.FilePath); // The key of a project and a file.
            if (!seen.Add(key))
                // One key for two streams makes the provenance ambiguous.
                return OperationResult<IReadOnlyList<E43TrustedStream>>.Fail(
                    "Два потока назвали один ключ проекта и файла: " + key,
                    DuplicateStreamKeyCode);

            var declared = stream.ContentHash ?? string.Empty; // The declared fingerprint of the stream.
            if (declared.Length < FullHashLength)
                // A fragment of a fingerprint must not be compared: a match of the beginning proves nothing.
                return OperationResult<IReadOnlyList<E43TrustedStream>>.Fail(
                    "Отпечаток потока короче полной длины: " + declared.Length + " из " + FullHashLength,
                    ShortHashCode);

            if (!IsLowerHex(declared))
                // A fingerprint of a wrong form is a corrupted input and not another content.
                return OperationResult<IReadOnlyList<E43TrustedStream>>.Fail(
                    "Отпечаток потока не является шестнадцатеричной записью нижнего регистра.",
                    MalformedHashCode);

            var recomputed = ComputeStreamHash(stream.ProjectId, stream.FilePath, stream.TokenIds);
            if (!string.Equals(declared, recomputed, StringComparison.Ordinal))
                // The declared fingerprint is not enough: the recomputed one is the judge.
                return OperationResult<IReadOnlyList<E43TrustedStream>>.Fail(
                    "Объявленный отпечаток потока не совпал с пересчитанным из его опознаний.",
                    HashMismatchCode);
        }

        // All the streams named distinct keys and confirmed the fingerprints with their material.
        return OperationResult<IReadOnlyList<E43TrustedStream>>.Ok((streams ?? []).ToList());
    }

    // ExtractPairsWithinStreams slices pairs ONLY inside one stream.
    //
    // A seam at a file boundary does not arise here by construction: the slicing never takes neighbouring
    // elements from different streams, because the streams are not concatenated into one list.
    public static OperationResult<IReadOnlyList<E43TrustedPair>> ExtractPairsWithinStreams(
        IReadOnlyList<E43TrustedStream> streams)
    {
        var trusted = RequireTrustedStreams(streams); // The provenance is checked before the slicing.
        if (!trusted.IsSuccess)
            return OperationResult<IReadOnlyList<E43TrustedPair>>.Fail(
                trusted.ErrorMessage, trusted.ErrorCode);

        var pairs = new List<E43TrustedPair>();       // The ready pairs with a provenance.
        foreach (var stream in trusted.Value!)
        {
            // Inside a stream a pair is taken at each position that has a next element.
            for (var position = 0; position + 1 < stream.TokenIds.Count; position++)
            {
                pairs.Add(new E43TrustedPair(
                    stream.ProjectId,                 // The project of the stream.
                    stream.FilePath,                  // The file of the stream.
                    position,                         // The position of the first end.
                    stream.TokenIds[position],        // The value of the first end.
                    stream.TokenIds[position + 1]));  // The value of the second end: the next element.
            }
        }

        // The pairs are assembled by streams, and not one of them crosses a file boundary.
        return OperationResult<IReadOnlyList<E43TrustedPair>>.Ok(pairs);
    }

    // RequirePairBelongsToStream checks ONE pair against the trusted streams: is it the right project and
    // file, is it the right position, are these the right values and is the second end really the next element.
    public static OperationResult<E43TrustedPair> RequirePairBelongsToStream(
        IReadOnlyList<E43TrustedStream> streams,
        E43TrustedPair pair)
    {
        if (pair is null)
            // An empty pair is checked as a refusal and not as an exception.
            return OperationResult<E43TrustedPair>.Fail("Пара обязательна.", EmptyStreamKeyCode);

        var stream = (streams ?? []).FirstOrDefault(candidate =>
            candidate is not null &&
            string.Equals(candidate.ProjectId, pair.ProjectId, StringComparison.Ordinal) &&
            string.Equals(candidate.FilePath, pair.FilePath, StringComparison.Ordinal));

        if (stream is null)
            // An unknown project or file: the provenance is not confirmed by anything.
            return OperationResult<E43TrustedPair>.Fail(
                "Пара ссылается на неизвестный поток: " + StreamKey(pair.ProjectId, pair.FilePath),
                UnknownStreamCode);

        if (pair.Position < 0 || pair.Position + 1 >= stream.TokenIds.Count)
            // A position outside the stream: it cannot have a next element.
            return OperationResult<E43TrustedPair>.Fail(
                "Позиция пары вне потока: " + pair.Position + " при длине " + stream.TokenIds.Count,
                WrongPositionCode);

        if (stream.TokenIds[pair.Position] != pair.Current)
            // The value of the first end is not the one that stands in the stream at this position.
            return OperationResult<E43TrustedPair>.Fail(
                "Значение первого конца не совпало со значением потока на этой позиции.",
                ValueMismatchCode);

        if (stream.TokenIds[pair.Position + 1] != pair.Next)
            // The second end is not the next element of the same stream.
            return OperationResult<E43TrustedPair>.Fail(
                "Второй конец пары не является следующим элементом того же потока.",
                WrongPositionCode);

        // Both ends are bound to one stream, position and value.
        return OperationResult<E43TrustedPair>.Ok(pair);
    }

    // StreamKey assembles a readable key of a stream for refusal messages.
    private static string StreamKey(string? projectId, string? filePath)
        => (projectId ?? string.Empty) + " :: " + (filePath ?? string.Empty);

    // IsLowerHex checks the form of a fingerprint: only digits and the lowercase letters a-f.
    private static bool IsLowerHex(string value)
        => value.All(symbol => (symbol >= '0' && symbol <= '9') || (symbol >= 'a' && symbol <= 'f'));

    // AppendField writes one field: a presence tag, the length in bytes and the bytes themselves.
    private static void AppendField(List<byte> bytes, string? value)
    {
        if (value is null)
        {
            bytes.Add(0x00); // An absent value carries only its tag.
            return;          // It has no length and no bytes.
        }

        var utf8 = Encoding.UTF8.GetBytes(value); // The bytes of the value.
        bytes.Add(0x01);                          // The tag of a present value.
        AppendBigEndian(bytes, utf8.Length);      // The length in bytes before the bytes themselves.
        bytes.AddRange(utf8);                     // The bytes of the value themselves.
    }

    // AppendCount writes one counted value: a number tag and four bytes of the value.
    private static void AppendCount(List<byte> bytes, int value)
    {
        bytes.Add(0x02);                 // The integer tag.
        AppendBigEndian(bytes, value);   // Four bytes from the most significant to the least significant.
    }

    // AppendBigEndian writes an integer as four bytes from the most significant to the least significant.
    private static void AppendBigEndian(List<byte> bytes, int value)
    {
        bytes.Add((byte)((value >> 24) & 0xFF)); // The most significant byte.
        bytes.Add((byte)((value >> 16) & 0xFF)); // The second byte.
        bytes.Add((byte)((value >> 8) & 0xFF));  // The third byte.
        bytes.Add((byte)(value & 0xFF));         // The least significant byte.
    }
}
