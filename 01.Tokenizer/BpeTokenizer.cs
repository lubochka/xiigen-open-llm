// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Globalization;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("LlmFromScratch.Tests")]

namespace Tokenizer;

// FIX-VOCAB-REACH-01: the reason vocabulary training ended.
// Previously, training ended silently in both cases, and callers could not
// distinguish them unless they thought to read the actual vocabulary size.
public enum BpeTrainingExitReason
{
    // The requested vocabulary size was reached: the loop stopped on its count condition.
    RequestedSizeReached = 0,

    // Adjacent pairs are exhausted: each training-text chunk is compressed into one token,
    // nothing remains to merge, and the requested size cannot be reached on this corpus.
    // This is NOT a data error: a small corpus is valid, and training on it is correct.
    AdjacentPairsExhausted = 1
}

// FIX-BR transfer, plan 40-bpe-realized-merge-objective.md, from BR01.
//
// Which quantity vocabulary training treats as a pair's usefulness. The two
// values are different questions, and until now only the first one could be
// asked.
public enum BpePairCountObjective
{
    // How many adjacent positions hold the pair. Occurrences of a pair of two
    // identical units overlap: three identical units in a row hold the pair
    // twice, yet one pass can replace only one of them. This is the historical
    // default and stays the default: every existing caller keeps it.
    OverlappingFrequency = 0,

    // How many replacements one merge pass will actually perform, that is how
    // many non-overlapping occurrences there are. For a run of L identical
    // units that is floor(L / 2), not L - 1.
    RealizedReplacements = 1
}

// FIX-VOCAB-REACH-01: the outcome of one subword vocabulary training run.
//
// Why this is needed. Vocabulary capacity is limited by the training text, not by
// the request: its ceiling is 256 plus the difference between the byte count in distinct
// chunks and the number of chunks themselves. Experiment 98 measured this directly —
// requests for 629 and 2048 on a corpus of 21 distinct chunks (158 bytes) produced
// byte-for-byte identical state: 336 tokens, 80 merges. A caller that
// sized the embedding matrix for the requested 2048 received 336 and
// learned this only if it thought to read the actual size.
//
// Why return the outcome instead of storing it as a property? A loaded vocabulary
// would have no truthful value for that property: it was trained elsewhere and
// possibly with a different request. The returned outcome exists exactly where
// the question has an answer and adds no fields to the instance, so
// the saved vocabulary artifact does not change by a single byte.
public sealed record BpeTrainingOutcome(
    // The size requested by the caller.
    int RequestedVocabSize,
    // The size actually achieved. It is smaller when the request is unreachable.
    int AchievedVocabSize,
    // The number of merges learned beyond the 256 single-byte tokens.
    int LearnedMergeCount,
    // The reason the training loop exited.
    BpeTrainingExitReason ExitReason)
{
    // Whether the requested size was reached. This flag is derived from the exit reason,
    // not stored separately, so two fields cannot diverge.
    public bool RequestedVocabSizeReached =>
        ExitReason == BpeTrainingExitReason.RequestedSizeReached;

    // How far the result falls short of the request. Zero when the request is reached.
    public int VocabSizeShortfall =>
        Math.Max(0, RequestedVocabSize - AchievedVocabSize);
}

/// <summary>
/// Byte-Pair Encoding tokeniser.
/// Train: reads raw text, iteratively merges the most frequent adjacent byte-pair
/// until the vocabulary reaches the target size.
/// Encode/Decode: apply learned merges to map text ↔ integer tokens.
/// </summary>
public class BpeTokenizer
{
    private Dictionary<int, byte[]> _vocab = [];
    private Dictionary<(int, int), int> _merges = [];

    // This is deliberately far below the former 512 MiB ModelServer admission
    // ceiling.  A JSON BPE vocabulary used by this implementation (including
    // Qwen-style byte tokens plus merges) is normally measured in MiB, not
    // hundreds of MiB.  The contract bounds the JSON DOM itself at 64 MiB,
    // a single token at 1 MiB encoded / 768 KiB decoded, and all token bytes
    // retained by the loaded vocabulary at 48 MiB.
    public const long MaximumCanonicalArtifactBytes = 64L * 1024 * 1024;
    public const int MaximumCanonicalEncodedTokenCharacters = 1024 * 1024;
    public const int MaximumCanonicalDecodedTokenBytes = 768 * 1024;
    public const long MaximumCanonicalDecodedVocabularyBytes = 48L * 1024 * 1024;

    public int VocabSize => _vocab.Count;
    // FIX-EOS-MARKER-01: the subword vocabulary does NOT declare an end-of-answer
    // marker, and now states that explicitly instead of inventing one.
    //
    // Previously, this returned the vocabulary size minus one, that is, the last
    // entry in the trained vocabulary, with the explanation "the last vocabulary token
    // is considered the end of the answer." The last entry is an ordinary word fragment: on
    // the measured corpus it was ` close`, with ID 335. A consumer that
    // treated this number as a special marker cut off the answer at an ordinary word,
    // and the fragment used as the marker changed with every retraining.
    //
    // Why return absence instead of allocating a special token? For the
    // marker to be real, the vocabulary artifact must say WHICH ID
    // is special. The saved-state format does not allow this: the strict
    // reader accepts exactly two top-level properties and rejects any
    // unknown property, the format has no version marker, and IDs must be
    // contiguous. Declaring the marker explicitly would mean three properties
    // instead of two, breaking compatibility with 3210 saved vocabularies. This
    // count was measured by artifact STRUCTURE, not filename: the tree has 3383 files named
    // `tokenizer.json`, but 173 of them are not vocabularies at all; they are
    // 147-byte field descriptors for the code walker. The executor's previous record
    // said 3383, which was an overcount. Breakdown of the cost: of the 3210 vocabularies, 3201
    // are in frozen experiment hosts, 8 under `.kiro`, and exactly one in
    // `config`. Accepting this cost is a project-owner decision, not an executor decision,
    // and it has been presented separately.
    //
    // A special token with the next contiguous ID would not break the format, but
    // the artifact would still not say which ID is special — today's
    // ambiguity would be moved rather than removed. Until the owner's
    // decision, the only honest answer is that no marker exists.
    //
    // This is not part of the saved state: only the merge table
    // and vocabulary are serialized, so none of the 3210 artifacts is affected
    // by this change.
    public int? EosToken => null;

    // ── Training ──────────────────────────────────────────────────────────────

    // FIX-VOCAB-REACH-01: training reports its outcome instead of ending silently.
    // The return value may be discarded, so no existing
    // caller breaks; but the answer to "was the request reached?" is now
    // at the call site, without relying on someone thinking to read the vocabulary size.
    // The argument check below INTENTIONALLY remains an exception: it is a programmer
    // error, not a property of the data, and changing it is a separate factor.
    //
    // FIX-BR: that argument check, and the whole training body, now live in the
    // three-argument overload this method forwards to; nothing about them changed.
    public BpeTrainingOutcome Train(string text, int vocabSize)
        // FIX-BR: the historical two-argument entry point is kept with exactly this
        // signature and asks for exactly the historical objective, so a caller that
        // does not name an objective learns the same dictionary it learned before.
        => Train(text, vocabSize, BpePairCountObjective.OverlappingFrequency);

    // FIX-BR transfer, plan 40-bpe-realized-merge-objective.md, from BR01.
    //
    // Why a second entry point exists. Vocabulary training repeatedly picks the
    // most useful adjacent pair and merges it. Usefulness used to mean the number
    // of occurrences, but occurrences of a pair of two identical units overlap: a
    // run of seven identical units holds the pair six times, while one merge pass
    // can replace only three of them. So the pair with the most occurrences is not
    // necessarily the pair that yields the most merges, and the training objective
    // could not say which of the two it meant.
    //
    // Why a separate overload rather than an optional third parameter. An optional
    // parameter would change the identity of the existing two-argument method, which
    // reflection-based callers resolve by exact signature. Both methods therefore
    // exist side by side, and the objective is named by the caller at the call site:
    // it is never inferred from the text, the domain, the current pair counts or any
    // request metadata.
    //
    // What this does NOT change: the objective is not part of the saved tokenizer —
    // ordered merges plus the vocabulary are enough to encode and decode, so the
    // canonical state format, its limits and every already saved artifact stay
    // exactly as they are, nothing is migrated and nothing is retrained. A later
    // two-argument call again asks for the historical objective.
    public BpeTrainingOutcome Train(
        string text,
        int vocabSize,
        BpePairCountObjective objective)
    {
        if (vocabSize < 256)
            throw new ArgumentOutOfRangeException(nameof(vocabSize), "Must be ≥ 256");

        // FIX-BR: an objective outside the two declared values is rejected here,
        // BEFORE the vocabulary and merge table are reset below, so a rejected call
        // leaves an already learned dictionary untouched instead of wiping it first
        // and only then refusing. This stays an exception for the same reason the
        // size check above does: it is a programmer error, not a property of the data.
        if (objective is not (BpePairCountObjective.OverlappingFrequency
                or BpePairCountObjective.RealizedReplacements))
        {
            throw new ArgumentOutOfRangeException(
                nameof(objective),
                objective,
                "Unknown subword pair-count objective.");
        }

        // Initialise vocab with all 256 single bytes (tokens 0–255)
        _vocab = Enumerable.Range(0, 256)
            .ToDictionary(i => i, i => new byte[] { (byte)i });
        _merges = [];

        // FIX-BW transfer, plan 31-bpe-weighted-chunks.md, from BW01.
        //
        // Ordinary text repeats the same word over and over. Each repetition
        // used to be carried as its own list and merged on its own, round after
        // round, although every copy of a word goes through exactly the same
        // merges and contributes exactly the same pairs. One representative per
        // distinct chunk is kept instead, carrying how many times it occurred.
        //
        // The learned vocabulary is unchanged: a pair's count is the same sum
        // as before, now reached by adding the weight once instead of adding
        // one many times, and representatives are held in order of first
        // occurrence so ties between equally frequent pairs resolve as before.
        // A repeated identical chunk could never introduce a pair that its
        // first occurrence had not already introduced.
        var chunks = WeightedChunks(text);

        int nextToken = 256;
        // FIX-VOCAB-REACH-01: loop exit reason. The default is reaching
        // the requested size, because that is the condition on which the loop
        // normally ends; pair exhaustion is set below on
        // the very branch that previously exited silently.
        var exitReason = BpeTrainingExitReason.RequestedSizeReached;
        while (_vocab.Count < vocabSize)
        {
            // FIX-BR: the objective chosen by this call decides which quantity the
            // pair counts hold; everything downstream of the count is unchanged.
            var pairCounts = CountPairs(chunks, objective);
            if (pairCounts.Count == 0)
            {
                // Nothing remains to merge: each chunk is compressed into a single token.
                // The requested size is unreachable on this corpus, and this is
                // reported to the caller instead of exiting silently. Training behavior
                // does not change by a single step: the vocabulary and merge table
                // are exactly the same as before.
                exitReason = BpeTrainingExitReason.AdjacentPairsExhausted;
                break;
            }

            var best = pairCounts.MaxBy(kv => kv.Value).Key;
            _merges[best] = nextToken;
            _vocab[nextToken] = [.. _vocab[best.Item1], .. _vocab[best.Item2]];
            MergeAll(chunks, best, nextToken);
            nextToken++;
        }

        // The outcome is assembled from actual state, not expectations: vocabulary
        // size and merge count are read from the tables themselves.
        return new BpeTrainingOutcome(
            RequestedVocabSize: vocabSize,
            AchievedVocabSize: _vocab.Count,
            LearnedMergeCount: _merges.Count,
            ExitReason: exitReason);
    }

    // One representative per distinct source string, in order of first
    // occurrence. Nothing is normalised, lower-cased or sorted: only strings
    // that are identical byte for byte share a representative.
    private sealed class WeightedChunk
    {
        internal WeightedChunk(List<int> tokenIds, int firstOccurrenceOrdinal)
        {
            TokenIds = tokenIds;
            Multiplicity = 1;
            FirstOccurrenceOrdinal = firstOccurrenceOrdinal;
        }

        internal List<int> TokenIds { get; set; }

        internal int Multiplicity { get; set; }

        internal int FirstOccurrenceOrdinal { get; }
    }

    private static List<WeightedChunk> WeightedChunks(string text)
    {
        var byText = new Dictionary<string, WeightedChunk>(StringComparer.Ordinal);
        var representatives = new List<WeightedChunk>();
        foreach (var word in RegexSplitter.Split(text))
        {
            if (byText.TryGetValue(word, out var existing))
            {
                existing.Multiplicity++;
                continue;
            }

            var created = new WeightedChunk(
                Encoding.UTF8.GetBytes(word).Select(b => (int)b).ToList(),
                representatives.Count);
            byText[word] = created;
            representatives.Add(created);
        }

        return representatives;
    }

    // ── Encoding ──────────────────────────────────────────────────────────────

    public List<int> Encode(string text)
    {
        var result = new List<int>();
        foreach (var chunk in RegexSplitter.Split(text))
        {
            var ids = Encoding.UTF8.GetBytes(chunk).Select(b => (int)b).ToList();
            ids = ApplyMerges(ids);
            result.AddRange(ids);
        }
        return result;
    }

    // ── Decoding ──────────────────────────────────────────────────────────────

    public string Decode(List<int> tokens)
        // The text is a string from the same bytes: there is no separate assembly path, so
        // the bytes seen by the caller and the bytes from which the text is produced are identical.
        => Encoding.UTF8.GetString(DecodeToBytes(tokens));

    // DecodeToBytes returns the answer bytes BEFORE conversion to a string.
    //
    // Why this is needed. This tokenizer's vocabulary is byte-based: one token is one byte. Thus one
    // Russian letter takes two tokens, and a compound character takes four. If answer generation
    // stops at the token limit, the final character may be split, and converting
    // those bytes to a string produces a replacement character for the incomplete one — silently, without failure.
    // The owner of answer state, namely the generator, must decide where the answer ends; to do so,
    // it needs the bytes, not an already damaged string.
    //
    // About the return type. This project has no operation-result envelope: neighboring public methods
    // also return plain values, and adding a core dependency for a single
    // method is separate work, not part of this fix. The return type is therefore deliberately
    // the same as its neighbors, and that choice is stated here rather than hidden.
    public byte[] DecodeToBytes(List<int> tokens)
        // An unknown token ID yields zero bytes — the previous assembly behavior is preserved exactly.
        => tokens.SelectMany(t =>
            _vocab.TryGetValue(t, out var b) ? b : Array.Empty<byte>()).ToArray();

    // ── Persistence ───────────────────────────────────────────────────────────

    public void Save(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None);
        Save(stream);
        stream.Flush(flushToDisk: true);
    }

    // Writes the same canonical bytes as Save(path) to a caller-owned stream.
    // The stream is truncated, positioned at byte 0 before writing, left open,
    // and left positioned at the exact end of the canonical artifact.
    public void Save(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanWrite || !stream.CanSeek)
            throw new ArgumentException("Tokenizer stream must be writable and seekable.", nameof(stream));

        var payload = Encoding.UTF8.GetBytes(SerializeCanonicalState());
        stream.Position = 0;
        stream.SetLength(0);
        stream.Write(payload);
        stream.Flush();
    }

    // Hash the complete canonical tokenizer state used by Save.
    public string ComputeStateSha256()
        => Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(SerializeCanonicalState())))
            .ToLowerInvariant();

    // Hash the exact durable tokenizer artifact bytes.
    public static string ComputeArtifactSha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ComputeArtifactSha256(stream);
    }

    // Hash the complete tokenizer artifact from the caller-owned stream without
    // closing it or changing the caller's current position.
    public static string ComputeArtifactSha256(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanSeek)
            throw new ArgumentException("Tokenizer stream must be readable and seekable.", nameof(stream));

        var originalPosition = stream.Position;
        try
        {
            stream.Position = 0;
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }

    public static BpeTokenizer Load(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Load(stream);
    }

    // Load from the caller-owned readable, seekable stream without closing it.
    public static BpeTokenizer Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanSeek)
            throw new ArgumentException("Tokenizer stream must be readable and seekable.", nameof(stream));

        var model = JsonSerializer.Deserialize<SavedModel>(stream)
            ?? throw new InvalidOperationException("Failed to deserialize tokenizer");
        if (stream.Position != stream.Length)
            throw new InvalidOperationException("Tokenizer file contains trailing data.");

        var t = new BpeTokenizer
        {
            _vocab = model.Vocab.ToDictionary(
                kv => kv.Key,
                kv => Convert.FromBase64String(kv.Value)),
            _merges = model.Merges.ToDictionary(
                m => (m.A, m.B),
                m => m.Result)
        };
        return t;
    }

    /// <summary>
    /// Parses the durable BPE format with the invariants that make its merge
    /// order meaningful.  This is intentionally stricter than <see cref="Load(Stream)"/>:
    /// ModelServer uses it at an untrusted startup boundary, before it may
    /// report its retained artifacts as ready.
    /// </summary>
    public static BpeTokenizer ValidateAndLoadCanonicalArtifact(
        Stream stream,
        int maximumVocabularySize,
        CancellationToken cancellationToken = default)
        => ValidateAndLoadCanonicalArtifact(
            stream,
            maximumVocabularySize,
            CanonicalTokenizerArtifactLimits.Production,
            cancellationToken);

    /// <summary>
    /// Internal budget overload used to prove that each pre-allocation guard is
    /// enforced by the parser itself.  Production callers always use the fixed
    /// canonical contract above; callers cannot relax it at the host boundary.
    /// </summary>
    internal static BpeTokenizer ValidateAndLoadCanonicalArtifact(
        Stream stream,
        int maximumVocabularySize,
        CanonicalTokenizerArtifactLimits limits,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead || !stream.CanSeek)
            throw new ArgumentException("Tokenizer stream must be readable and seekable.", nameof(stream));
        if (maximumVocabularySize < 256)
            throw new ArgumentOutOfRangeException(nameof(maximumVocabularySize));
        limits.Validate();

        cancellationToken.ThrowIfCancellationRequested();
        if (stream.Length <= 0 || stream.Length > limits.MaximumArtifactBytes)
            throw new InvalidDataException("Tokenizer artifact exceeds the canonical byte budget.");
        stream.Position = 0;
        using var cancellationAwareStream = new CancellationAwareReadStream(
            stream,
            cancellationToken);
        using var document = JsonDocument.Parse(cancellationAwareStream, new JsonDocumentOptions
        {
            AllowTrailingCommas = false,
            CommentHandling = JsonCommentHandling.Disallow,
            MaxDepth = 128,
        });
        cancellationToken.ThrowIfCancellationRequested();

        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Tokenizer root must be an object.");

        JsonElement vocabElement = default;
        JsonElement mergesElement = default;
        var topLevelNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!topLevelNames.Add(property.Name))
                throw new InvalidDataException("Tokenizer contains a duplicate top-level property.");
            switch (property.Name)
            {
                case "Vocab":
                    vocabElement = property.Value;
                    break;
                case "Merges":
                    mergesElement = property.Value;
                    break;
                default:
                    throw new InvalidDataException("Tokenizer contains an unknown top-level property.");
            }
        }

        if (topLevelNames.Count != 2
            || vocabElement.ValueKind != JsonValueKind.Object
            || mergesElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Tokenizer must contain canonical Vocab and Merges values.");
        }

        var vocab = new Dictionary<int, byte[]>();
        var decodedVocabularyBytes = 0L;
        foreach (var property in vocabElement.EnumerateObject())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!int.TryParse(
                    property.Name,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var tokenId)
                || tokenId < 0
                || !StringComparer.Ordinal.Equals(
                    property.Name,
                    tokenId.ToString(CultureInfo.InvariantCulture))
                || property.Value.ValueKind != JsonValueKind.String
                || vocab.ContainsKey(tokenId)
                || vocab.Count >= maximumVocabularySize)
            {
                throw new InvalidDataException("Tokenizer vocabulary entry is malformed.");
            }

            var encodedToken = property.Value.GetString();
            var decodedTokenBytes = GetCanonicalBase64DecodedLength(encodedToken, limits);
            decodedVocabularyBytes = AddDecodedVocabularyBytes(
                decodedVocabularyBytes,
                decodedTokenBytes,
                limits.MaximumDecodedVocabularyBytes);
            if (!vocab.TryAdd(
                    tokenId,
                    DecodeCanonicalBase64(encodedToken, decodedTokenBytes)))
            {
                throw new InvalidDataException("Tokenizer vocabulary entry is malformed.");
            }
        }

        if (vocab.Count < 256)
            throw new InvalidDataException("Tokenizer vocabulary must contain all base byte tokens.");
        for (var tokenId = 0; tokenId < vocab.Count; tokenId++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!vocab.TryGetValue(tokenId, out var tokenBytes) || tokenBytes.Length == 0)
                throw new InvalidDataException("Tokenizer vocabulary IDs must be contiguous and non-empty.");
            if (tokenId < 256 && (tokenBytes.Length != 1 || tokenBytes[0] != (byte)tokenId))
                throw new InvalidDataException("Tokenizer base byte vocabulary is not canonical.");
        }

        var merges = new Dictionary<(int, int), int>();
        var mergeIndex = 0;
        foreach (var mergeElement in mergesElement.EnumerateArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (a, b, result) = ReadCanonicalMerge(mergeElement);
            if (result != 256 + mergeIndex
                || a < 0
                || b < 0
                || a >= result
                || b >= result
                || !vocab.TryGetValue(a, out var aBytes)
                || !vocab.TryGetValue(b, out var bBytes)
                || !vocab.TryGetValue(result, out var resultBytes)
                || !ConcatenatesTo(aBytes, bBytes, resultBytes)
                || !merges.TryAdd((a, b), result))
            {
                throw new InvalidDataException("Tokenizer merge table is not a canonical BPE history.");
            }
            mergeIndex++;
        }

        if (mergeIndex != vocab.Count - 256)
            throw new InvalidDataException("Tokenizer merge count does not match its vocabulary.");

        return new BpeTokenizer
        {
            _vocab = vocab,
            _merges = merges,
        };
    }

    private static int GetCanonicalBase64DecodedLength(
        string? encoded,
        CanonicalTokenizerArtifactLimits limits)
    {
        if (string.IsNullOrEmpty(encoded))
            throw new InvalidDataException("Tokenizer vocabulary value is empty.");
        if (encoded.Length > limits.MaximumEncodedTokenCharacters
            || encoded.Length % 4 != 0)
        {
            throw new InvalidDataException("Tokenizer vocabulary value exceeds the canonical token byte budget.");
        }

        var padding = encoded[^1] == '='
            ? encoded[^2] == '=' ? 2 : 1
            : 0;
        var decodedLength = checked((encoded.Length / 4) * 3 - padding);
        if (decodedLength <= 0 || decodedLength > limits.MaximumDecodedTokenBytes)
        {
            throw new InvalidDataException("Tokenizer vocabulary value exceeds the canonical token byte budget.");
        }
        return decodedLength;
    }

    private static long AddDecodedVocabularyBytes(
        long currentBytes,
        int nextTokenBytes,
        long maximumBytes)
    {
        try
        {
            var total = checked(currentBytes + nextTokenBytes);
            if (total > maximumBytes)
                throw new InvalidDataException("Tokenizer vocabulary exceeds the canonical decoded byte budget.");
            return total;
        }
        catch (OverflowException exception)
        {
            throw new InvalidDataException(
                "Tokenizer vocabulary exceeds the canonical decoded byte budget.",
                exception);
        }
    }

    private static byte[] DecodeCanonicalBase64(string? encoded, int expectedLength)
    {
        try
        {
            var bytes = Convert.FromBase64String(encoded!);
            if (bytes.Length != expectedLength
                || !StringComparer.Ordinal.Equals(Convert.ToBase64String(bytes), encoded))
                throw new InvalidDataException("Tokenizer vocabulary value is not canonical base64.");
            return bytes;
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException("Tokenizer vocabulary value is invalid base64.", exception);
        }
    }

    private static (int A, int B, int Result) ReadCanonicalMerge(JsonElement mergeElement)
    {
        if (mergeElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Tokenizer merge entry must be an object.");

        var names = new HashSet<string>(StringComparer.Ordinal);
        int? a = null;
        int? b = null;
        int? result = null;
        foreach (var property in mergeElement.EnumerateObject())
        {
            if (!names.Add(property.Name)
                || property.Value.ValueKind != JsonValueKind.Number
                || !property.Value.TryGetInt32(out var value))
            {
                throw new InvalidDataException("Tokenizer merge entry is malformed.");
            }

            switch (property.Name)
            {
                case "A": a = value; break;
                case "B": b = value; break;
                case "Result": result = value; break;
                default: throw new InvalidDataException("Tokenizer merge entry contains an unknown property.");
            }
        }

        if (names.Count != 3 || a is null || b is null || result is null)
            throw new InvalidDataException("Tokenizer merge entry is incomplete.");
        return (a.Value, b.Value, result.Value);
    }

    private static bool ConcatenatesTo(byte[] first, byte[] second, byte[] result)
    {
        if (result.Length != checked(first.Length + second.Length))
            return false;
        return result.AsSpan(0, first.Length).SequenceEqual(first)
            && result.AsSpan(first.Length).SequenceEqual(second);
    }

    /// <summary>
    /// JsonDocument has no cancellation-token overload. Wrapping its bounded
    /// source keeps cancellation observable between parser reads without taking
    /// ownership of the caller's retained stream.
    /// </summary>
    private sealed class CancellationAwareReadStream : Stream
    {
        private readonly Stream _inner;
        private readonly CancellationToken _cancellationToken;

        internal CancellationAwareReadStream(Stream inner, CancellationToken cancellationToken)
        {
            _inner = inner;
            _cancellationToken = cancellationToken;
        }

        public override bool CanRead => _inner.CanRead;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => _inner.Length;
        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        public override void Flush() => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            return _inner.Read(buffer, offset, count);
        }

        public override int Read(Span<byte> buffer)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            return _inner.Read(buffer);
        }

        public override int ReadByte()
        {
            _cancellationToken.ThrowIfCancellationRequested();
            return _inner.ReadByte();
        }

        public override long Seek(long offset, SeekOrigin origin)
            => _inner.Seek(offset, origin);

        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count)
            => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            // The caller owns the retained stream and closes it separately.
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private string SerializeCanonicalState()
    {
        var model = new SavedModel
        {
            Merges = _merges
                .Select(kv => new MergeEntry
                {
                    A = kv.Key.Item1,
                    B = kv.Key.Item2,
                    Result = kv.Value
                })
                .OrderBy(entry => entry.Result)
                .ThenBy(entry => entry.A)
                .ThenBy(entry => entry.B)
                .ToList(),
            Vocab = _vocab
                .OrderBy(kv => kv.Key)
                .ToDictionary(kv => kv.Key, kv => Convert.ToBase64String(kv.Value))
        };
        return JsonSerializer.Serialize(model);
    }

    // FIX-BW: every adjacent position of a representative is still visited,
    // overlapping pairs included under the historical objective; the
    // representative's weight is added instead of one, which is the same total the
    // repeated chunks used to produce.
    //
    // FIX-BR: which quantity is accumulated is now named by the caller of Train.
    //
    // Under RealizedReplacements a pair of two DIFFERENT units is counted exactly as
    // before: two adjacent occurrences of such a pair cannot overlap, because the
    // shared middle unit would have to equal both sides, so its occurrence count
    // already equals its replacement count.
    //
    // Only a pair of two IDENTICAL units differs. Inside one continuous run of L
    // identical units the old count is L-1 edges, while a left-to-right merge pass
    // replaces floor(L / 2) of them: it consumes two units per replacement and then
    // moves past both. Counting the odd-numbered edges of the run yields exactly
    // floor(L / 2) — edge 1 is a replacement, edge 2 is the one it swallowed, and so
    // on. The run counter therefore starts at zero for each representative and is
    // reset by any edge whose two units differ, so two runs separated by other units
    // never share a parity.
    //
    // The first edge of any run is always odd and therefore always counted, so each
    // pair still enters the dictionary at exactly the same position as before. That
    // matters because the winner is picked by MaxBy, which keeps the first of equal
    // maxima: ties still resolve to the pair that appeared first in the training
    // text, in representative order and then left to right.
    private static Dictionary<(int, int), int> CountPairs(
        List<WeightedChunk> chunks,
        BpePairCountObjective objective)
    {
        var counts = new Dictionary<(int, int), int>();
        foreach (var chunk in chunks)
        {
            var ids = chunk.TokenIds;
            // FIX-BR: how many edges of the current run of identical units have been
            // seen. It belongs to this representative alone and starts over here.
            var selfEdges = 0;
            for (int i = 0; i < ids.Count - 1; i++)
            {
                var pair = (ids[i], ids[i + 1]);
                // FIX-BR: a pair of two identical units advances the run counter; any
                // other pair ends the run, so the next run starts from zero again.
                if (ids[i] == ids[i + 1])
                {
                    selfEdges++;
                    // FIX-BR: under the realized objective an even edge of the run is
                    // the one already swallowed by the previous replacement, so it is
                    // skipped. Under the historical objective nothing is skipped.
                    if (objective == BpePairCountObjective.RealizedReplacements
                        && selfEdges % 2 == 0)
                        continue;
                }
                else
                {
                    selfEdges = 0;
                }

                counts[pair] = counts.GetValueOrDefault(pair) + chunk.Multiplicity;
            }
        }
        return counts;
    }

    // FIX-BW: the unchanged merge runs once per representative instead of once
    // per repetition. Weight and order are kept; representatives are never
    // re-joined by their merged contents.
    private static void MergeAll(List<WeightedChunk> chunks, (int, int) pair, int newToken)
    {
        foreach (var chunk in chunks)
            chunk.TokenIds = MergeChunk(chunk.TokenIds, pair, newToken);
    }

    // FIX-BPE transfer, plan 12-bpe-no-match-copy.md, from BPE-NO-MATCH-COPY-01.
    //
    // While the vocabulary is being learned, the pair chosen for this round
    // occurs in only a small share of the chunks. Every chunk was nevertheless
    // given a fresh list and copied through it element by element, including
    // the great majority where nothing was merged at all.
    //
    // Ownership boundary, stated because it is the one thing this changes for
    // callers: when the pair does not occur, the SAME list is returned, not a
    // copy. A caller must therefore treat the result as read-only, or take
    // ownership of a list it built itself. Both current callers do: training
    // reassigns the chunk list each round and only counts pairs afterwards,
    // and encoding reassigns and only reads the result.
    private static List<int> MergeChunk(List<int> ids, (int, int) pair, int newToken)
    {
        // Find the first place the pair occurs. Until one is found nothing has
        // to be built, and in most chunks none ever is.
        int first = -1;
        for (int scan = 0; scan < ids.Count - 1; scan++)
        {
            if (ids[scan] == pair.Item1 && ids[scan + 1] == pair.Item2)
            {
                first = scan;
                break;
            }
        }

        if (first < 0)
            return ids;

        var output = new List<int>(ids.Count);
        int i = 0;
        while (i < ids.Count)
        {
            if (i < ids.Count - 1 && ids[i] == pair.Item1 && ids[i + 1] == pair.Item2)
            {
                output.Add(newToken);
                i += 2;
            }
            else
            {
                output.Add(ids[i]);
                i++;
            }
        }
        return output;
    }

    private List<int> ApplyMerges(List<int> ids)
    {
        // Apply merges in the order they were learned (insertion order of _merges)
        foreach (var (pair, token) in _merges)
            ids = MergeChunk(ids, pair, token);
        return ids;
    }

    // ── Serialisation helpers ─────────────────────────────────────────────────

    private class SavedModel
    {
        public List<MergeEntry> Merges { get; set; } = [];
        public Dictionary<int, string> Vocab { get; set; } = [];
    }

    private class MergeEntry
    {
        public int A { get; set; }
        public int B { get; set; }
        public int Result { get; set; }
    }
}

/// <summary>
/// Fixed parser allocation contract.  The internal form lets tests exercise
/// the exact pre-allocation guards with tiny inputs while production always
/// uses <see cref="Production"/>.
/// </summary>
internal readonly record struct CanonicalTokenizerArtifactLimits(
    long MaximumArtifactBytes,
    int MaximumEncodedTokenCharacters,
    int MaximumDecodedTokenBytes,
    long MaximumDecodedVocabularyBytes)
{
    internal static CanonicalTokenizerArtifactLimits Production { get; } = new(
        BpeTokenizer.MaximumCanonicalArtifactBytes,
        BpeTokenizer.MaximumCanonicalEncodedTokenCharacters,
        BpeTokenizer.MaximumCanonicalDecodedTokenBytes,
        BpeTokenizer.MaximumCanonicalDecodedVocabularyBytes);

    internal void Validate()
    {
        if (MaximumArtifactBytes <= 0
            || MaximumEncodedTokenCharacters <= 0
            || MaximumDecodedTokenBytes <= 0
            || MaximumDecodedVocabularyBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumArtifactBytes));
        }

        var encodedUpperBound = checked((MaximumEncodedTokenCharacters / 4) * 3);
        if (MaximumDecodedTokenBytes > encodedUpperBound
            || MaximumDecodedVocabularyBytes < MaximumDecodedTokenBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumDecodedTokenBytes));
        }
    }
}
