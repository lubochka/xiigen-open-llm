// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// WHOLE-CHARACTER ADMISSION BEFORE TOKEN SELECTION.
//
// What this file solves, in plain language. The model emits an answer one token
// ID at a time. The vocabulary here is byte-based, so one ID often equals one byte,
// while a Russian letter takes two bytes, a currency sign three, and a compound sign
// four. It is therefore possible to select an ID that STARTS a character and
// stop there: the answer is cut off inside the character. The previous fix trimmed that
// tail AFTER generation — the answer became shorter, but the choice had already been made.
// This does something different: invalid continuations are removed BEFORE selection,
// so nothing needs to be cut off.
//
// What this is NOT is stated explicitly. It is NOT a Latin-only filter or a ban on
// bytes from 128 onward. Such a ban would destroy Russian answers: byte 182 is invalid at the start
// of a character and perfectly valid immediately after byte 208 — together they form the letter
// "ж" (Cyrillic zhe). Decisions here therefore depend on byte-sequence STATE,
// not on an ID or an ID range.
//
// Abbreviations on first use. UTF-8 (Unicode Transformation Format,
// 8-bit — encodes Unicode characters as variable-length byte sequences). BPE
// (Byte Pair Encoding — a vocabulary that merges frequently occurring byte pairs
// into a single ID, so one ID can contain many bytes).
// SHA-256 (Secure Hash Algorithm 256-bit — a 256-bit content fingerprint;
// here it identifies the vocabulary).
//
// About the return type. This file's assembly has NO operation-result envelope
// (`OperationResult<T>`): the 09.Inference project file references only
// 00.TensorCore, 01.Tokenizer, and 03.TransformerModel, and none of them
// declares it. Introducing a fourteenth envelope declaration or a new assembly
// reference is a separate architectural decision, not part of this fix. Therefore,
// this file follows its owning file's convention: status is returned
// as an enum, and an impossible state is reported by throwing with a descriptive code,
// exactly as `TextGenerator` already does. This is stated here rather than hidden.

using Tokenizer;

namespace Inference;

// Outcome of appending a candidate's bytes to the current answer state.
internal enum Utf8CandidateStatus
{
    // The bytes form a valid sequence, with no incomplete character remaining: the answer may
    // END on this candidate.
    ValidComplete,

    // The bytes are valid, but the last character is incomplete: continuation is allowed,
    // termination is not.
    ValidPrefix,

    // The bytes are valid neither as a new character nor as a continuation of the current one:
    // the candidate is entirely inadmissible.
    Invalid
}

// Immutable snapshot of "token ID → its bytes" for ONE accepted vocabulary.
//
// Why a snapshot instead of querying the vocabulary at every step? Admission examines
// every candidate at every step, traversing the entire vocabulary repeatedly.
// The snapshot is taken once per generation; afterward, each step uses existing
// byte arrays, with no new string assembly and no calls to the
// random-number generator.
//
// Why obtain bytes through byte assembly, NOT string decoding? This was measured from
// another implementation's mistake and recorded in the acceptance contract: decoding an isolated byte 182 produces
// a replacement character whose own bytes 239, 191, 189 form a valid
// three-byte character, making the fragment falsely appear complete. Byte assembly
// returns vocabulary contents directly, without conversion to a string, so no falsely
// valid appearance arises.
internal sealed class Utf8TokenByteSnapshot
{
    // Bytes for each ID: the array index is the token ID.
    private readonly byte[][] _bytesByIdentifier;

    private Utf8TokenByteSnapshot(byte[][] bytesByIdentifier, string tokenizerStateSha256,
        long retainedByteCount)
    {
        // The snapshot takes ownership of the completed byte table, which is not changed afterward.
        _bytesByIdentifier = bytesByIdentifier;
        // Vocabulary identity: shows that the snapshot belongs to this exact vocabulary.
        TokenizerStateSha256 = tokenizerStateSha256;
        // How many vocabulary bytes the snapshot retains in memory — the snapshot's cost.
        RetainedByteCount = retainedByteCount;
    }

    // SHA-256 vocabulary-state fingerprint: an identity, not trainable state.
    internal string TokenizerStateSha256 { get; }

    // Total bytes retained by the snapshot: its memory cost.
    internal long RetainedByteCount { get; }

    // Upper bound of valid IDs: valid IDs range from zero up to this number.
    internal int VocabularySize => _bytesByIdentifier.Length;

    // How many IDs snapshot construction traversed — construction cost in vocabulary queries.
    internal int ScannedIdentifierCount => _bytesByIdentifier.Length;

    // TryGetBytes answers two DIFFERENT questions separately, which is central to admission.
    //
    // First question: is the ID known at all? Returns false exactly when the ID
    // is OUTSIDE the known-ID range. This is a separate flag, not a deduction from byte
    // count, and that is DELIBERATE: byte assembly SILENTLY returns zero bytes for an unknown
    // ID, so judging by byte count would make it look like it "adds nothing,"
    // and therefore appear safe. This is precisely the trap that would make a naive implementation wrong.
    //
    // Second question: what are the ID's bytes? Zero bytes for a KNOWN ID remains a valid
    // answer: such an ID adds nothing to the answer and therefore cannot split a character.
    // This is needed for the caller-supplied end-of-answer marker, which must remain
    // admissible wherever it is valid.
    internal bool TryGetBytes(int identifier, out byte[] bytes)
    {
        // ID outside the known-ID range: it has no bytes, and rejection is based on the
        // range, not on byte count.
        if (identifier < 0 || identifier >= _bytesByIdentifier.Length)
        {
            // An empty array is returned only to avoid leaving the variable unassigned;
            // the returned false value determines the decision.
            bytes = [];
            return false;
        }

        // The ID is known: return its bytes as retained by the snapshot.
        bytes = _bytesByIdentifier[identifier];
        return true;
    }

    // Create builds the snapshot in one vocabulary traversal.
    //
    // The applicability boundary is explicit. The known-ID range is taken as "zero
    // to vocabulary size" because the strict saved-vocabulary reader requires
    // CONTIGUOUS IDs. A vocabulary with gaps in that range would need
    // a separate public "does this ID exist?" entry point on the vocabulary side, requiring a change
    // in project 01.Tokenizer; that is not done here. The consequence of a gap is stated honestly: an ID
    // in the gap would yield zero bytes and be admitted as "adding nothing," consuming
    // a step but unable to split a character.
    internal static Utf8TokenByteSnapshot Create(BpeTokenizer tokenizer, CancellationToken cancellationToken)
    {
        // The vocabulary is required: without it, admission knows no ID's bytes.
        ArgumentNullException.ThrowIfNull(tokenizer);

        // Vocabulary size defines the valid-ID range.
        var vocabularySize = tokenizer.VocabSize;
        // An empty vocabulary would mean there are no valid candidates at all: a configuration error.
        if (vocabularySize <= 0)
            throw new InvalidOperationException("TEXT_GENERATOR_UTF8_ADMISSION_VOCABULARY_EMPTY");

        // Vocabulary identity is captured ONCE, before traversal, so the snapshot knows its owner.
        var tokenizerStateSha256 = tokenizer.ComputeStateSha256();

        // Byte table indexed by ID: the array position equals the token ID.
        var bytesByIdentifier = new byte[vocabularySize][];
        // Total retained-byte count — the snapshot's actual memory cost.
        long retainedByteCount = 0;
        // One list for the entire traversal: it is reused, avoiding a list allocation per ID.
        var singleIdentifier = new List<int> { 0 };

        for (int identifier = 0; identifier < vocabularySize; identifier++)
        {
            // A long traversal of a large vocabulary must honor cancellation, like the rest of the generator.
            cancellationToken.ThrowIfCancellationRequested();
            // The requested ID is placed in the reused list.
            singleIdentifier[0] = identifier;
            // Bytes for one ID. Byte assembly only concatenates ID bytes in order,
            // so the bytes of one ID here EQUAL those the same ID contributes
            // inside a longer sequence. It always returns a fresh array, so
            // the snapshot does not reference the vocabulary's internal arrays.
            var bytes = tokenizer.DecodeToBytes(singleIdentifier);
            // Store the bytes under their ID.
            bytesByIdentifier[identifier] = bytes;
            // Snapshot cost is accumulated from actual work, not assumed.
            retainedByteCount += bytes.Length;
        }

        // The completed snapshot is immutable: from now on it only answers queries.
        return new Utf8TokenByteSnapshot(bytesByIdentifier, tokenizerStateSha256, retainedByteCount);
    }
}

// ANSWER byte state: how many bytes of the current character are still expected and which
// values are valid next.
//
// Why keep answer state separate from the prompt? Validity is evaluated over ANSWER bytes:
// the prompt has its own parsing path and ID validation, while the answer starts with clean
// state. Otherwise, an incomplete prompt suffix would silently allow the answer to start with a
// continuation byte.
internal sealed class Utf8AnswerByteState
{
    // How many continuation bytes the current character still needs. Zero means the answer is complete.
    private int _pendingContinuationBytes;
    // Lower bound of the next valid continuation-byte value.
    private byte _nextContinuationLowerBound = 0x80;
    // Upper bound of the next valid continuation-byte value.
    private byte _nextContinuationUpperBound = 0xBF;

    // Whether the answer is complete right now: a complete answer may be terminated.
    internal bool AnswerIsComplete => _pendingContinuationBytes == 0;

    // How many bytes of the current character are still expected — for a readable state report.
    internal int PendingContinuationBytes => _pendingContinuationBytes;

    // Classify reports the outcome of appending ALL candidate bytes without
    // changing state itself: the decision precedes selection, and state may change only
    // after a choice has actually been made.
    internal Utf8CandidateStatus Classify(byte[] candidateBytes)
        => Classify(candidateBytes, out _);

    // The same check, additionally returning HOW MANY character bytes would remain
    // incomplete. This count determines whether the remaining answer steps suffice to
    // finish the character: an incomplete prefix is admissible only while completion of
    // the answer remains possible.
    internal Utf8CandidateStatus Classify(byte[] candidateBytes, out int pendingAfterCandidate)
    {
        // A missing byte array is a caller error, not a property of the data.
        ArgumentNullException.ThrowIfNull(candidateBytes);

        // Parsing uses COPIES of the fields, leaving actual answer state unchanged.
        var pending = _pendingContinuationBytes;
        var lowerBound = _nextContinuationLowerBound;
        var upperBound = _nextContinuationUpperBound;

        foreach (var value in candidateBytes)
        {
            // One byte advances parsing; false means the sequence is invalid from this point.
            if (!Advance(ref pending, ref lowerBound, ref upperBound, value))
            {
                // For an invalid sequence, the remaining count is undefined: rejection itself decides the outcome.
                pendingAfterCandidate = 0;
                return Utf8CandidateStatus.Invalid;
            }
        }

        // How many character bytes would remain incomplete after this candidate.
        pendingAfterCandidate = pending;

        // No incomplete character remains — the answer may end; otherwise, this is
        // a valid but still incomplete continuation.
        return pending == 0 ? Utf8CandidateStatus.ValidComplete : Utf8CandidateStatus.ValidPrefix;
    }

    // Append adds candidate bytes to answer state. It is called only after
    // Classify has accepted the candidate, so an invalid byte here is a call-order error.
    internal void Append(byte[] candidateBytes)
    {
        // A missing byte array is a caller error.
        ArgumentNullException.ThrowIfNull(candidateBytes);

        foreach (var value in candidateBytes)
        {
            // The same parsing, now operating on the actual state fields.
            if (!Advance(ref _pendingContinuationBytes, ref _nextContinuationLowerBound,
                    ref _nextContinuationUpperBound, value))
                throw new InvalidOperationException("TEXT_GENERATOR_UTF8_ADMISSION_STATE_DESYNCHRONISED");
        }
    }

    // Advance parses ONE UTF-8 byte and reports whether it is valid here.
    //
    // How UTF-8 is read, in plain language. A character's first byte gives the total byte
    // count: high bit zero — one byte; bits 110 — two; bits 1110 — three; bits 11110 —
    // four. The remaining bytes start with bits 10 and have no independent meaning.
    //
    // Why retain bounds for the next byte instead of using a general "0x80 to
    // 0xBF" rule? That general rule would allow encodings that do not exist in UTF-8:
    // overlong encodings of a character, the surrogate range, and characters beyond
    // the Unicode upper limit. Such sequences superficially look valid but are not valid
    // text and must not be admitted. Thus, for leading bytes 0xE0, 0xED,
    // 0xF0, and 0xF4, the next-byte bounds are narrowed, while leading bytes 0xC0, 0xC1, and 0xF5
    // onward are rejected entirely.
    private static bool Advance(ref int pending, ref byte lowerBound, ref byte upperBound, byte value)
    {
        // The current character is incomplete: ONLY a continuation byte within the required bounds is valid now.
        if (pending > 0)
        {
            // A value outside the bounds means invalid encoding, not a different character.
            if (value < lowerBound || value > upperBound) return false;
            // One expected byte has arrived.
            pending--;
            // Narrowed bounds apply only to the first continuation byte; later bytes use ordinary bounds.
            lowerBound = 0x80;
            upperBound = 0xBF;
            return true;
        }

        // Single-byte character: high bit zero, no continuation needed.
        if (value <= 0x7F) return true;

        // A continuation byte where the character is already complete: it cannot start a character.
        if (value <= 0xBF) return false;

        // Leading bytes 0xC0 and 0xC1 start only overlong encodings of a character, which do not occur
        // in valid text.
        if (value <= 0xC1) return false;

        // Two-byte character: one ordinary continuation byte is expected.
        if (value <= 0xDF) { pending = 1; lowerBound = 0x80; upperBound = 0xBF; return true; }

        // Three-byte character, leading byte 0xE0: the first continuation byte has a narrowed lower bound;
        // otherwise, the encoding would be overlong for its character.
        if (value == 0xE0) { pending = 2; lowerBound = 0xA0; upperBound = 0xBF; return true; }

        // Three-byte character, leading bytes 0xE1 to 0xEC: ordinary continuation bounds.
        if (value <= 0xEC) { pending = 2; lowerBound = 0x80; upperBound = 0xBF; return true; }

        // Three-byte character, leading byte 0xED: the first continuation byte has a narrowed upper bound,
        // excluding the surrogate range, which does not exist in UTF-8, from the answer.
        if (value == 0xED) { pending = 2; lowerBound = 0x80; upperBound = 0x9F; return true; }

        // Three-byte character, leading bytes 0xEE and 0xEF: ordinary continuation bounds.
        if (value <= 0xEF) { pending = 2; lowerBound = 0x80; upperBound = 0xBF; return true; }

        // Four-byte character, leading byte 0xF0: the first continuation byte has a narrowed lower bound.
        if (value == 0xF0) { pending = 3; lowerBound = 0x90; upperBound = 0xBF; return true; }

        // Four-byte character, leading bytes 0xF1 to 0xF3: ordinary continuation bounds.
        if (value <= 0xF3) { pending = 3; lowerBound = 0x80; upperBound = 0xBF; return true; }

        // Four-byte character, leading byte 0xF4: the first continuation byte has a narrowed upper bound
        // to stay within the Unicode upper limit.
        if (value == 0xF4) { pending = 3; lowerBound = 0x80; upperBound = 0x8F; return true; }

        // Leading bytes 0xF5 and above do not start any existing character.
        return false;
    }
}

// Admission cost measured from actual work. These are diagnostics: they make no decisions and affect no
// selection, but quantify resource use instead of saying "seems inexpensive."
internal sealed class Utf8AdmissionCost
{
    // How many times the vocabulary snapshot was built in one generation. Must be exactly one.
    internal int SnapshotBuilds { get; set; }
    // How many IDs snapshot construction traversed.
    internal int SnapshotIdentifiersScanned { get; set; }
    // How many vocabulary bytes the snapshot retained.
    internal long SnapshotRetainedBytes { get; set; }
    // How many generation steps built an admitted-candidate mask.
    internal int MaskBuilds { get; set; }
    // Total candidates examined across all steps: the main multiplier of resource use.
    internal long CandidateClassifications { get; set; }
    // How many candidates were excluded across all steps.
    internal long MaskedCandidateTotal { get; set; }
    // How many steps passed the ORIGINAL vector to the sampler because the mask excluded nothing.
    internal int StepsWithNothingExcluded { get; set; }
    // How many times the sampler was called: once per step, as before.
    internal int SamplerInvocations { get; set; }
    // Minimum admitted-candidate count across all steps: evidence of termination,
    // because zero admitted candidates would cause rejection rather than an infinite loop.
    internal int MinimumAdmittedCandidates { get; set; } = int.MaxValue;
}
