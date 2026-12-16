// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using Tokenizer;

/// <summary>
/// The sole owner of the supervised training sequence format
/// (SFT: supervised fine-tuning on prepared "prompt -> response" pairs).
/// Previously, the prompt and response were joined with a newline inside the trainer, while
/// the saved-state answer reader used direct preference comparison
/// material (DPO: Direct Preference Optimization) without a separator. As a result,
/// at the first response position, the model predicted the missing
/// separator, and the measuring instrument declared a correctly learned answer incorrect. Now
/// the training writer, answer reader, and stop diagnostics all take the format
/// from here, so they no longer have separate separator definitions that can diverge.
/// </summary>
internal static class SupervisedTextSequence
{
    /// <summary>The format version name used to label reads and measuring instruments.</summary>
    internal const string ProfileVersion = "sft-joint-lf-v1";

    /// <summary>The prompt-response separator: one newline (LF).</summary>
    internal const string Separator = "\n";

    /// <summary>
    /// Diagnostic refusal when the tokenizer merged a token across the prompt-response
    /// boundary. This refuses only answer reading and permission to stop; ordinary
    /// training on this row remains permitted.
    /// </summary>
    internal const string BoundaryUnresolvedErrorCode = "response_boundary_unresolved";

    /// <summary>Refusal when prompt or response text is missing from the input.</summary>
    internal const string InvalidTextErrorCode = "SUPERVISED_SEQUENCE_TEXT_INVALID";

    // Compose one training row exactly as it was trained: prompt, one
    // newline, response. A separate method prevents any consumer
    // from reimplementing this composition from memory.
    internal static string ComposeJointText(string prompt, string response)
        => string.Concat(prompt, Separator, response);

    /// <summary>
    /// Encodes the training string with one tokenizer call, exactly as the trainer
    /// did before the format was extracted. Returns a plain token list
    /// without a result wrapper: this is the training hot path, so THIS METHOD
    /// does not encode the string a second time, compute metrics, or hash state;
    /// length checks and rejections remain with the calling trainer.
    /// </summary>
    /// <remarks>
    /// The explicit response-only loss mode needs this qualification so the promise
    /// above is not read too broadly: "one encoding" refers to this
    /// method, not the entire lesson. In default mode, each lesson uses
    /// exactly one encoding and no fingerprints. In the explicit mode, the training
    /// loop calls the response-boundary resolver after this call,
    /// <see cref="ResolveResponseSpan"/>, which encodes the string twice more
    /// (the prompt with its separator and the full string) and always computes a
    /// sequence fingerprint that the mask builder does not need. Each lesson therefore uses three
    /// encodings and one unused fingerprint. This is a named remaining issue, not
    /// permission to redesign this format owner's contract: reuse of the
    /// owner was an architectural decision, and eliminating the extra work is
    /// a separate task that would change this owner's contract.
    /// </remarks>
    internal static IReadOnlyList<int> EncodeJointLf(
        BpeTokenizer tokenizer,
        string prompt,
        string response)
    {
        // A null tokenizer reference is an invocation error, not a training case.
        ArgumentNullException.ThrowIfNull(tokenizer);
        // One and only one encoding call per training row.
        return tokenizer.Encode(ComposeJointText(prompt, response));
    }

    /// <summary>
    /// Finds the response boundary in the same training sequence and supplies
    /// material for saved-state answer reading: shifted inputs and
    /// targets as constructed by the native trainer, and the indices of the response targets.
    /// Stop diagnostics use the same material, so training and
    /// reading count the answer at the same positions.
    /// </summary>
    internal static OperationResult<SupervisedResponseSpan> ResolveResponseSpan(
        BpeTokenizer tokenizer,
        string prompt,
        string response)
    {
        // A null tokenizer reference is an invocation error, not a training case.
        ArgumentNullException.ThrowIfNull(tokenizer);
        // Without prompt or response text, there is no response boundary.
        if (string.IsNullOrEmpty(prompt) || string.IsNullOrEmpty(response))
        {
            return OperationResult<SupervisedResponseSpan>.Fail(
                "Для разбора границы ответа нужны непустой запрос и непустой ответ.",
                InvalidTextErrorCode);
        }

        // Prompt tokens together with the separator: their length defines the boundary.
        var promptWithSeparator = tokenizer.Encode(
            string.Concat(prompt, Separator));
        // The full training sequence is the same one passed to training.
        var fullSequence = EncodeJointLf(tokenizer, prompt, response);
        var promptLength = promptWithSeparator.Count;
        var fullLength = fullSequence.Count;

        // The boundary is confirmed only when the prompt tokens with the
        // separator remain the exact prefix of the full sequence and
        // at least one response token follows. Otherwise the tokenizer merged a token
        // across the boundary, and answer reading refuses to identify positions.
        if (promptLength <= 0
            || fullLength <= promptLength
            || !StartsWithSameTokens(fullSequence, promptWithSeparator))
        {
            return OperationResult<SupervisedResponseSpan>.Fail(
                "Знаки запроса с разделителем не являются началом учебной последовательности, поэтому ответные позиции назвать нельзя.",
                BoundaryUnresolvedErrorCode);
        }

        // The one-token shift is the same as in the native trainer: input at index
        // i predicts the token at index i + 1.
        var shiftedLength = fullLength - 1;
        var shiftedInputs = new int[shiftedLength];
        var shiftedTargets = new int[shiftedLength];
        for (var index = 0; index < shiftedLength; index++)
        {
            // The input at this position is a training-sequence token.
            shiftedInputs[index] = fullSequence[index];
            // The target at this position is the next token in the same row.
            shiftedTargets[index] = fullSequence[index + 1];
        }

        // Response targets are those after the separator. In the
        // shifted targets, their indices run from promptLength - 1 through shiftedLength - 1;
        // a condition of "index at least promptLength" would again lose the first
        // response token, which is precisely why this correction is needed.
        var responseTargetIndices = new int[fullLength - promptLength];
        for (var offset = 0; offset < responseTargetIndices.Length; offset++)
        {
            // The first response target is exactly at index promptLength - 1.
            responseTargetIndices[offset] = promptLength - 1 + offset;
        }

        // Reports need the sequence fingerprint to prove that two
        // checks read the same tokens. In default training mode, it is
        // indeed not computed during training. But in the explicit
        // response-only loss mode, the training loop calls this resolver for every
        // lesson, and the fingerprint is always computed even though the mask
        // builder never reads it. This is known extra work on the training path,
        // recorded as a remaining issue; removing it would change this format
        // owner's contract, which the current mode transfer does not do.
        var digest = ComputeSequenceDigest(ProfileVersion, fullSequence, promptLength);
        return OperationResult<SupervisedResponseSpan>.Ok(
            new SupervisedResponseSpan(
                ProfileVersion,
                fullSequence,
                promptLength,
                Array.AsReadOnly(shiftedInputs),
                Array.AsReadOnly(shiftedTargets),
                Array.AsReadOnly(responseTargetIndices),
                digest));
    }

    // Exact prefix check: compare the tokens themselves, not just their count.
    private static bool StartsWithSameTokens(
        IReadOnlyList<int> fullSequence,
        IReadOnlyList<int> prefix)
    {
        // The prefix length cannot exceed the full sequence length.
        if (prefix.Count > fullSequence.Count)
            return false;
        for (var index = 0; index < prefix.Count; index++)
        {
            // Any token mismatch means the boundary is unconfirmed.
            if (fullSequence[index] != prefix[index])
                return false;
        }

        return true;
    }

    /// <summary>
    /// The sequence fingerprint: format name, boundary length, and all tokens
    /// in the row. One fingerprint owner ensures that a diagnostic control
    /// without the separator computes it the same way, so the format mismatch
    /// is visible in the fingerprint itself.
    /// </summary>
    internal static string ComputeSequenceDigest(
        string profileVersion,
        IReadOnlyList<int> fullSequence,
        int promptLength)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> number = stackalloc byte[sizeof(int)];
        // The format name is included in the fingerprint: a different format gives a different fingerprint.
        hash.AppendData(Encoding.UTF8.GetBytes(profileVersion));
        // The response boundary is included in the fingerprint as a separate number.
        BinaryPrimitives.WriteInt32LittleEndian(number, promptLength);
        hash.AppendData(number);
        // The row length distinguishes a short row from its prefix in a longer row.
        BinaryPrimitives.WriteInt32LittleEndian(number, fullSequence.Count);
        hash.AppendData(number);
        foreach (var tokenId in fullSequence)
        {
            // Every training-row token enters the fingerprint in order.
            BinaryPrimitives.WriteInt32LittleEndian(number, tokenId);
            hash.AppendData(number);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
}

/// <summary>
/// The parsed training sequence: the tokens, response boundary,
/// native trainer's shifted inputs and targets, response-target indices, and fingerprint.
/// This is a data description, not a trainable selector or stop policy.
/// </summary>
internal sealed record SupervisedResponseSpan(
    string ProfileVersion,
    IReadOnlyList<int> FullSequenceIds,
    int PromptWithSeparatorTokenCount,
    IReadOnlyList<int> ShiftedInputIds,
    IReadOnlyList<int> ShiftedTargetIds,
    IReadOnlyList<int> ResponseTargetIndices,
    string SequenceDigestSha256)
{
    /// <summary>The number of response tokens checked: the reading denominator.</summary>
    internal int ResponseTargetCount => ResponseTargetIndices.Count;
}
