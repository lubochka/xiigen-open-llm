// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using TensorCore.Core;
using Tokenizer;

namespace DPO.Models;

/// <summary>
/// Detached, exact assessed pair material. This commitment is descriptive data,
/// not teacher, licence, mutation or publication authority.
/// </summary>
public sealed class DpoExactPairMaterial
{
    public const string LegacyVersion = "legacy-full-sequence-mean-v1";
    public const string Version = "segmented-byte-BPE-v2";
    public const string FramingVersion = "prompt-response-segments-no-separator-v2";
    public const string ObjectiveVersion = "response-sum-softplus-signal-weighted-v3";
    public const string InvalidErrorCode = "DPO_EXACT_MATERIAL_INVALID";
    public const string CapacityErrorCode = "DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly float[] _chosenIds, _rejectedIds;
    private readonly float[] _chosenMask, _rejectedMask;
    private readonly float[] _chosenResponseMask, _rejectedResponseMask;

    private DpoExactPairMaterial(string prompt, string chosen, string rejected,
        DpoTrainerPairAdmission admission, string tokenizerSha256, int tokenizerVocabSize,
        int[] promptIds, int[] chosenResponse, int[] rejectedResponse)
    {
        Prompt = prompt; Chosen = chosen; Rejected = rejected;
        AdmissionFingerprintSha256 = admission.ContentFingerprintSha256;
        TokenizerSha256 = tokenizerSha256; TokenizerVocabSize = tokenizerVocabSize;
        PromptLength = promptIds.Length;
        ChosenLength = checked(PromptLength + chosenResponse.Length);
        RejectedLength = checked(PromptLength + rejectedResponse.Length);
        SequenceLength = Math.Max(ChosenLength, RejectedLength);
        _chosenIds = Tokens(promptIds, chosenResponse, SequenceLength);
        _rejectedIds = Tokens(promptIds, rejectedResponse, SequenceLength);
        _chosenMask = Mask(0, ChosenLength, SequenceLength);
        _rejectedMask = Mask(0, RejectedLength, SequenceLength);
        _chosenResponseMask = Mask(PromptLength, ChosenLength, SequenceLength);
        _rejectedResponseMask = Mask(PromptLength, RejectedLength, SequenceLength);
        DigestSha256 = ComputeDigest();
    }

    public string Prompt { get; }
    public string Chosen { get; }
    public string Rejected { get; }
    public string AdmissionFingerprintSha256 { get; }
    public string TokenizerSha256 { get; }
    public int TokenizerVocabSize { get; }
    public int PromptLength { get; }
    public int ChosenLength { get; }
    public int RejectedLength { get; }
    public int SequenceLength { get; }
    public string DigestSha256 { get; }

    // Only the existing trusted producer can create this carrier. The tokenizer
    // is frozen before encoding; no callback can rewrite its later segments.
    internal static DpoBatch CreateBatch(BpeTokenizer tokenizer, string prompt,
        string chosen, string rejected, DpoTrainerPairAdmission admission)
    {
        // Reject empty or malformed text before spending a tokenizer copy.
        CheckText(prompt); CheckText(chosen); CheckText(rejected);
        // Identical raw sides are not a preference, so no snapshot is taken.
        if (StringComparer.Ordinal.Equals(chosen, rejected)) Invalid();
        // A single direct call still freezes the tokenizer once for this one pair.
        var snapshot = FrozenTokenizerSnapshot.Capture(tokenizer);
        // Encode and store this pair from that one frozen copy.
        return CreateBatchFromSnapshot(snapshot, prompt, chosen, rejected, admission);
    }

    // Several pairs in one preparation share the caller's snapshot reference.
    // The reference is not stored on this type, so the next call starts empty.
    internal static DpoBatch CreateBatch(BpeTokenizer tokenizer, string prompt,
        string chosen, string rejected, DpoTrainerPairAdmission admission,
        ref FrozenTokenizerSnapshot? invocationSnapshot)
    {
        // The same text checks run before capture, so a bad pair still captures nothing.
        CheckText(prompt); CheckText(chosen); CheckText(rejected);
        // Identical raw sides stop here, before Save or Load.
        if (StringComparer.Ordinal.Equals(chosen, rejected)) Invalid();
        // Take the closed copy only when this preparation does not have one yet.
        invocationSnapshot ??= FrozenTokenizerSnapshot.Capture(tokenizer);
        // This pair is encoded with the copy already taken for the preparation.
        return CreateBatchFromSnapshot(invocationSnapshot, prompt, chosen, rejected, admission);
    }

    // Build one exact pair from a tokenizer copy that already exists.
    private static DpoBatch CreateBatchFromSnapshot(FrozenTokenizerSnapshot snapshot,
        string prompt, string chosen, string rejected, DpoTrainerPairAdmission admission)
    {
        // Encode each side on the frozen copy, not on the caller's live tokenizer.
        var promptIds = snapshot.Encode(prompt);
        var chosenIds = snapshot.Encode(chosen);
        var rejectedIds = snapshot.Encode(rejected);
        // Encoded sides that collapsed to the same ids are still rejected.
        if (chosenIds.SequenceEqual(rejectedIds)) Invalid();
        // The exact material keeps the frozen copy's hash and vocabulary size.
        var material = new DpoExactPairMaterial(prompt, chosen, rejected, admission,
            snapshot.StateSha256, snapshot.VocabSize,
            promptIds, chosenIds, rejectedIds);
        // Each pair still owns its own tensors, masks, admission, and digest.
        var batch = new DpoBatch
        {
            ChosenIds = material.Tensor(material._chosenIds),
            RejectedIds = material.Tensor(material._rejectedIds),
            ChosenMask = material.Tensor(material._chosenMask),
            RejectedMask = material.Tensor(material._rejectedMask),
            ChosenResponseMask = material.Tensor(material._chosenResponseMask),
            RejectedResponseMask = material.Tensor(material._rejectedResponseMask),
            Admission = admission, MaterialVersion = Version, ExactMaterial = material
        };
        // The same validation as a direct pair: bounds, masks, and admission binding.
        material.Validate(batch, int.MaxValue, int.MaxValue);
        return batch;
    }

    // A closed tokenizer copy for one preparation. Callers cannot read, train, or save it.
    internal sealed class FrozenTokenizerSnapshot
    {
        // The loaded copy. It stays private so a caller cannot mutate or persist it.
        private readonly BpeTokenizer _frozen;

        // Remember the copy and the hash and vocabulary taken from that copy.
        private FrozenTokenizerSnapshot(BpeTokenizer frozen, string stateSha256, int vocabSize)
        {
            // Keep the loaded tokenizer where only Encode can reach it.
            _frozen = frozen;
            // This is the hash written onto each exact pair from this copy.
            StateSha256 = stateSha256;
            // This is the vocabulary size written onto each exact pair from this copy.
            VocabSize = vocabSize;
        }

        // Hash of the frozen copy, not of a later live tokenizer.
        internal string StateSha256 { get; }

        // Vocabulary size of the frozen copy.
        internal int VocabSize { get; }

        // Save the live tokenizer and load a separate copy. This is the one capture.
        internal static FrozenTokenizerSnapshot Capture(BpeTokenizer tokenizer)
        {
            // The bytes of the live tokenizer at this moment.
            using var state = new MemoryStream();
            // Write the canonical tokenizer bytes into that buffer.
            tokenizer.Save(state);
            // Load reads from the start of those bytes.
            state.Position = 0;
            // The loaded object is independent of later changes to the caller's tokenizer.
            var captured = BpeTokenizer.Load(state);
            // Count this Save plus Load only while a test scope is active.
            DpoTokenizerCaptureCountScope.RecordSuccessfulCapture();
            // Hash and vocabulary come from the loaded copy, then the copy is sealed.
            return new FrozenTokenizerSnapshot(captured, captured.ComputeStateSha256(), captured.VocabSize);
        }

        // Encode one text segment with the frozen copy.
        internal int[] Encode(string segment) => EncodeSegment(_frozen, segment);
    }

    // Counts Save/Load pairs for the current call only. It does not store a tokenizer.
    internal sealed class DpoTokenizerCaptureCountScope : IDisposable
    {
        // The active counter follows the call, not a process-wide cache.
        private static readonly AsyncLocal<DpoTokenizerCaptureCountScope?> Current = new();
        // The counter that was active before this scope, restored on dispose.
        private readonly DpoTokenizerCaptureCountScope? _previous;
        // How many Save/Load pairs this scope has seen.
        private int _captures;

        // Remember the previous counter so dispose puts it back.
        private DpoTokenizerCaptureCountScope(DpoTokenizerCaptureCountScope? previous)
        {
            // Keep the outer scope so a nested count does not erase it.
            _previous = previous;
        }

        // The number of completed Save/Load pairs in this scope.
        internal int Captures => _captures;

        // Start counting for this call and leave any outer count in place.
        internal static DpoTokenizerCaptureCountScope Begin()
        {
            // The new scope points at whatever count was already current.
            var scope = new DpoTokenizerCaptureCountScope(Current.Value);
            // Later captures on this flow add to this scope.
            Current.Value = scope;
            return scope;
        }

        // Add one after a real Save and Load. With no scope, this does nothing.
        internal static void RecordSuccessfulCapture()
        {
            // Read the counter for this call, if a test opened one.
            var scope = Current.Value;
            // Production calls with no scope do not allocate a counter or a cache.
            if (scope is null) return;
            // One completed capture.
            Interlocked.Increment(ref scope._captures);
        }

        // Put the previous counter back so this count cannot leak into the next call.
        public void Dispose()
        {
            // Restore the counter that was current before Begin.
            Current.Value = _previous;
        }
    }

    /// <summary>Capture all mutable tensors before any permission callback.</summary>
    /// <param name="shiftedInput">
    /// FIX-SC. False means the previous contract: the model receives the entire sequence, and
    /// all T tokens must fit in the window. True means the assigned shifted
    /// profile: the model receives the prefix without the last token, so
    /// T−1 tokens must fit in the window, allowing T = C + 1. The default
    /// value leaves the path without a profile byte-for-byte unchanged.
    /// </param>
    internal static DpoBatch CaptureAndValidate(DpoBatch batch, int vocabSize,
        int contextLength, string? expectedTokenizerSha256 = null,
        string? expectedVersion = null, bool shiftedInput = false)
    {
        ArgumentNullException.ThrowIfNull(batch);
        var snapshot = batch with
        {
            ChosenIds = Copy(batch.ChosenIds), RejectedIds = Copy(batch.RejectedIds),
            ChosenMask = Copy(batch.ChosenMask), RejectedMask = Copy(batch.RejectedMask),
            ChosenResponseMask = batch.ChosenResponseMask is null ? null : Copy(batch.ChosenResponseMask),
            RejectedResponseMask = batch.RejectedResponseMask is null ? null : Copy(batch.RejectedResponseMask)
        };
        if (expectedVersion is not null && snapshot.MaterialVersion != expectedVersion) Invalid();
        if (snapshot.MaterialVersion == LegacyVersion)
        {
            if (snapshot.ExactMaterial is not null || snapshot.ChosenResponseMask is not null ||
                snapshot.RejectedResponseMask is not null) Invalid();
            return snapshot;
        }
        if (snapshot.MaterialVersion != Version || snapshot.ExactMaterial is null) Invalid();
        // FIX-SC: the assigned input profile is passed on unchanged: it alone
        // determines how many tokens must fit in the model window.
        snapshot.ExactMaterial!.Validate(snapshot, vocabSize, contextLength, shiftedInput);
        if (expectedTokenizerSha256 is not null &&
            snapshot.ExactMaterial.TokenizerSha256 != expectedTokenizerSha256) Invalid();
        return snapshot;
    }

    private void Validate(DpoBatch batch, int vocabSize, int contextLength, bool shiftedInput = false)
    {
        if (batch.Admission is null || PromptLength < 1 ||
            ChosenLength <= PromptLength || RejectedLength <= PromptLength ||
            batch.Admission.ContentFingerprintSha256 != AdmissionFingerprintSha256) Invalid();
        var recomputedAdmission = DpoTrainerPairCustoms.CreateAdmitted(Prompt, Chosen, Rejected,
            batch.Admission!.ChosenAuthor, batch.Admission.RejectedAuthor, batch.Admission.IssuerName).Admission;
        if (recomputedAdmission.ContentFingerprintSha256 != AdmissionFingerprintSha256 ||
            ComputeDigest() != DigestSha256) Invalid();
        // FIX-SC: how many input tokens the model actually needs to accommodate.
        // Without the shifted profile, this remains the entire sequence length.
        var requiredInputLength = SequenceLength;
        if (shiftedInput)
        {
            // The shifted profile supplies the model with the prefix without the last token, so
            // it needs one fewer position. The T >= 2 check is explicit here:
            // a zero-length prefix has no prediction rows, and such
            // material must not be silently allowed through, even if it has already been rejected above.
            if (SequenceLength < 2) Invalid();
            requiredInputLength = SequenceLength - 1;
        }
        // Targets are not truncated, and input capacity is not replaced by the number of scored
        // tokens: T = C + 1 is accepted, T = C + 2 is rejected with the same rejection code.
        if (requiredInputLength > contextLength)
            throw new DpoMutationAdmissionException("Exact DPO material exceeds model context capacity.", CapacityErrorCode);
        Match(batch.ChosenIds, _chosenIds); Match(batch.RejectedIds, _rejectedIds);
        Match(batch.ChosenMask, _chosenMask); Match(batch.RejectedMask, _rejectedMask);
        Match(batch.ChosenResponseMask, _chosenResponseMask); Match(batch.RejectedResponseMask, _rejectedResponseMask);
        foreach (var ids in new[] { _chosenIds, _rejectedIds })
            foreach (var id in ids)
                if (!float.IsFinite(id) || id < 0 || id >= vocabSize || id >= TokenizerVocabSize ||
                    id != MathF.Truncate(id) || (float)(int)id != id) Invalid();
    }

    private static int[] EncodeSegment(BpeTokenizer tokenizer, string text)
    {
        var ids = tokenizer.Encode(text);
        if (ids.Count == 0 || !StringComparer.Ordinal.Equals(tokenizer.Decode(ids), text)) Invalid();
        foreach (var id in ids)
            if (id < 0 || id >= tokenizer.VocabSize || (int)(float)id != id) Invalid();
        return ids.ToArray();
    }

    private static void CheckText(string text)
    {
        if (string.IsNullOrEmpty(text)) Invalid();
        try
        {
            if (StrictUtf8.GetString(StrictUtf8.GetBytes(text)) != text) Invalid();
        }
        catch (EncoderFallbackException) { Invalid(); }
        catch (DecoderFallbackException) { Invalid(); }
    }

    private Tensor Tensor(float[] data) => new(data.ToArray(), new TensorShape(1, SequenceLength));
    private static Tensor Copy(Tensor tensor)
    {
        if (tensor is null) Invalid();
        return new Tensor(tensor!.Data.ToArray(), new TensorShape(tensor.Shape.Dimensions.ToArray()));
    }
    private void Match(Tensor? actual, float[] expected)
    {
        if (actual is null || actual.Shape.Rank != 2 || actual.Shape.Dimensions[0] != 1 ||
            actual.Shape.Dimensions[1] != SequenceLength || !actual.Data.SequenceEqual(expected)) Invalid();
    }
    private static float[] Tokens(int[] prompt, int[] response, int length)
    {
        var ids = new float[length];
        for (var i = 0; i < prompt.Length; i++) ids[i] = prompt[i];
        for (var i = 0; i < response.Length; i++) ids[prompt.Length + i] = response[i];
        return ids;
    }
    private static float[] Mask(int start, int end, int length)
    {
        var data = new float[length];
        Array.Fill(data, 1f, start, end - start); return data;
    }
    private string ComputeDigest()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, StrictUtf8, leaveOpen: true))
        {
            foreach (var text in new[] { Version, FramingVersion, ObjectiveVersion,
                Prompt, Chosen, Rejected, AdmissionFingerprintSha256, TokenizerSha256 }) writer.Write(text);
            writer.Write(TokenizerVocabSize); writer.Write(PromptLength);
            writer.Write(ChosenLength); writer.Write(RejectedLength); writer.Write(SequenceLength);
            foreach (var data in new[] { _chosenIds, _rejectedIds, _chosenMask, _rejectedMask,
                _chosenResponseMask, _rejectedResponseMask })
            {
                writer.Write(data.Length); foreach (var value in data) writer.Write(value);
            }
        }
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }
    private static void Invalid() => throw new DpoMutationAdmissionException(
        "Exact DPO material, version, tokenizer, tokens or assessed pair binding is invalid.", InvalidErrorCode);
}
