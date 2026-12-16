// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;

/// <summary>
/// One admitted preference pair together with its ID from the durable
/// transaction. The ID is needed because the pair itself (DPO: Direct Preference
/// Optimization, direct comparison of preferences) does not store its own ID, while
/// the provenance of the corrected lesson must name the exact pair that
/// authorized the correction.
/// </summary>
internal sealed record DpoSupervisedCorrectionCandidatePair(
    string PairId,
    DpoPair Pair);

/// <summary>
/// One replacement record: the lesson position, its previous source, the
/// resulting source, the pair that supplied the correction, and the fingerprints of both
/// answer texts. Both source identities are retained, so the record shows
/// both what was taught previously and what replaced it.
/// </summary>
internal sealed record DpoSupervisedCorrectionBinding(
    int ExampleOrdinal,
    string OriginalSourceId,
    string CorrectedSourceId,
    string TransactionPairId,
    string PairBatchSha256,
    string OriginalResponseSha256,
    string CorrectedResponseSha256);

/// <summary>
/// An immutable projection of the training batch: the training rows after replacement,
/// the batch fingerprint before replacement, ordered replacement records, and source
/// lineage that includes both original and derived identities.
/// </summary>
internal sealed record ProjectedSupervisedBatch(
    IReadOnlyList<TrainingExample> Examples,
    string OriginalBatchSha256,
    IReadOnlyList<DpoSupervisedCorrectionBinding> Corrections,
    TrainingSourceManifest TrainingSources);

/// <summary>
/// In a supervised training batch (SFT: supervised
/// fine-tuning on prepared "prompt -> response" pairs), replaces exactly the answer
/// that an admitted preference pair identified as rejected with the chosen
/// text from that same pair.
///
/// Why the product needs this. The training order is: first, one direct preference
/// comparison step moves the model away from the rejected text; then supervised
/// lessons reinforce the correct answers. If the answer in that same lesson batch
/// still contains the exact rejected text, the final step
/// teaches the model that text and cancels the correction just obtained. Experiments
/// measured this: the number of correct tokens decreased, and the preference sign
/// flipped to negative.
///
/// What this is NOT. This is not a trainable selector or semantic search for
/// similar texts: comparison is strictly literal and byte-for-byte, without trimming
/// whitespace, case folding, or syntax parsing. This is a targeted
/// repair of the lesson source within the existing training path, so
/// it is not declared a new architecture layer. Pair admission is
/// still decided by the existing admission authority: until the pair is admitted,
/// the lesson cannot be replaced.
/// </summary>
internal static class DpoSupervisedCorrectionProjection
{
    /// <summary>The replacement rule version name used to label provenance.</summary>
    internal const string Version = "dpo-sft-correction-v1";

    /// <summary>
    /// Whether this build can restore a candidate whose corrected batch
    /// carries the named replacement-contract version. Knowledge of which versions
    /// exist remains here with the parsing owner: the store
    /// asks this owner instead of duplicating the version name.
    /// </summary>
    internal static bool IsRestorableVersion(string? version)
        // There is currently one replacement contract, so exactly its version is restorable.
        // Any other name denotes a record produced by a different build: its meaning
        // is unknown here and must not be invented.
        => StringComparer.Ordinal.Equals(version, Version);

    /// <summary>The fingerprint version name for the batch of pairs that supplied corrections.</summary>
    internal const string PairBatchDigestVersion =
        "xiigen.dpo-supervised-correction-pair-batch.v1";

    /// <summary>
    /// Refusal when two or more pairs correct the same stale lesson.
    /// Selection "by time" or "by the order of an arbitrary collection" is forbidden because
    /// it would silently select a different correct answer.
    /// </summary>
    internal const string AmbiguousErrorCode =
        "DPO_SUPERVISED_CORRECTION_AMBIGUOUS";

    /// <summary>
    /// Refusal when an admitted pair lacks a nonempty transaction ID:
    /// without it, the corrected lesson's provenance cannot be identified.
    /// </summary>
    internal const string PairIdentityRequiredErrorCode =
        "DPO_SUPERVISED_CORRECTION_PAIR_IDENTITY_REQUIRED";

    /// <summary>
    /// Refusal for an invocation error: the projection was called without training rows or
    /// admitted pairs. This is not a training case but an incorrectly assembled call.
    /// </summary>
    internal const string InvalidRequestErrorCode =
        "DPO_SUPERVISED_CORRECTION_REQUEST_INVALID";

    /// <summary>
    /// A quick answer to "is there anything to correct at all?" This ensures that
    /// an ordinary batch with no collision performs no
    /// extra transaction reads or fingerprint computations:
    /// its behavior remains identical down to the byte.
    /// </summary>
    internal static bool HasCorrectionCandidate(
        string domain,
        IReadOnlyList<TrainingExample>? examples,
        IReadOnlyList<DpoPair>? admittedPairs)
    {
        // Without training rows or admitted pairs, there is nothing to correct.
        if (examples is null || admittedPairs is null)
            return false;
        // Check each training row in order.
        foreach (var example in examples)
        {
            // A null batch row is not a candidate; normal validation will reject it.
            if (example is null)
                continue;
            // One pair whose rejected text exactly equals the answer is sufficient.
            foreach (var pair in admittedPairs)
            {
                // The pair must be corrective and belong to this domain.
                if (IsCorrectingPair(pair, domain)
                    && MatchesStaleLesson(example, pair, domain))
                {
                    // One candidate found is enough to trigger the full analysis.
                    return true;
                }
            }
        }

        // No training row repeats the rejected text.
        return false;
    }

    /// <summary>
    /// Builds the projection: for each training row in its original order, finds exactly
    /// one admitted pair whose rejected text exactly equals the lesson answer,
    /// and replaces only the answer and derived source identity. The prompt, domain,
    /// weight, capture time, position, and lesson count are preserved.
    /// </summary>
    internal static OperationResult<ProjectedSupervisedBatch> Project(
        string domain,
        IReadOnlyList<TrainingExample>? examples,
        IReadOnlyList<DpoSupervisedCorrectionCandidatePair>? admittedPairs,
        string originalBatchSha256)
    {
        // The domain name must be nonempty: it is used to compare the pair and lesson.
        if (string.IsNullOrWhiteSpace(domain))
            return InvalidRequest();
        // Without training rows, the projection is meaningless.
        if (examples is null || examples.Count == 0)
            return InvalidRequest();
        // Without admitted pairs, there is nothing to use for correction.
        if (admittedPairs is null || admittedPairs.Count == 0)
            return InvalidRequest();
        // The caller must already have computed the original batch fingerprint.
        if (string.IsNullOrWhiteSpace(originalBatchSha256))
            return InvalidRequest();
        // Every admitted pair must have a nonempty transaction ID.
        foreach (var candidate in admittedPairs)
        {
            // A null pair reference or empty ID causes refusal before any replacement.
            if (candidate is null
                || candidate.Pair is null
                || string.IsNullOrWhiteSpace(candidate.PairId))
            {
                return OperationResult<ProjectedSupervisedBatch>.Fail(
                    "Каждая допущенная пара предпочтений обязана иметь непустой номер из долговечной транзакции.",
                    PairIdentityRequiredErrorCode);
            }
        }

        // Uniqueness of the original source identities is checked by the standard
        // provenance builder: its refusals and their codes remain unchanged.
        var originalManifest = TrainingSourceProvenance.BuildManifest(
            examples.Select(static example => example?.SourceId));
        if (!originalManifest.IsSuccess || originalManifest.Value is null)
            return originalManifest.MapError<ProjectedSupervisedBatch>();

        // The pair-batch fingerprint is included in the provenance of every replacement.
        var pairBatchSha256 = ComputeAdmittedPairBatchSha256(admittedPairs);
        // The new lesson list is built as a copy: the original batch is unchanged.
        var projectedExamples = new List<TrainingExample>(examples.Count);
        // Replacement records are collected in ascending lesson-position order.
        var corrections = new List<DpoSupervisedCorrectionBinding>();
        // Derived source identities are collected separately for lineage.
        var correctedSourceIds = new List<string>();
        // Process by position because the position is part of the replacement record.
        for (var ordinal = 0; ordinal < examples.Count; ordinal++)
        {
            // The current training row in its original order.
            var example = examples[ordinal];
            // A null batch row passes through unchanged.
            if (example is null)
            {
                // Rejecting it is the responsibility of normal request validation, not the projection.
                projectedExamples.Add(example!);
                continue;
            }

            // Collect all matching pairs: multiple matches mean refusal, not selection.
            DpoSupervisedCorrectionCandidatePair? selected = null;
            // The matching-pair counter determines whether the match is unambiguous.
            var matchCount = 0;
            // Iterate over all admitted pairs for this domain.
            foreach (var candidate in admittedPairs)
            {
                // The pair must be corrective and match the lesson exactly.
                if (!IsCorrectingPair(candidate.Pair, domain)
                    || !MatchesStaleLesson(example, candidate.Pair, domain))
                {
                    // No match: move to the next pair.
                    continue;
                }

                // A match was found: count and remember it.
                matchCount++;
                // The first match becomes the tentative correction.
                selected ??= candidate;
            }

            // Two or more matching pairs cause explicit refusal before any model mutation.
            if (matchCount > 1)
            {
                return OperationResult<ProjectedSupervisedBatch>.Fail(
                    "Устаревший учебный ответ исправляют несколько допущенных пар предпочтений; выбор одной из них не разрешён.",
                    AmbiguousErrorCode);
            }

            // No match: pass the lesson through unchanged.
            if (selected is null)
            {
                // The same lesson object: neither answer nor source is touched.
                projectedExamples.Add(example);
                continue;
            }

            // The derived source identity is created by the standard builder:
            // provenance names the rule version, original source, pair ID,
            // and pair-batch fingerprint; the content is the exact UTF-8 bytes
            // of the chosen answer.
            var correctedSourceId = TrainingSourceProvenance.CreateSourceId(
                string.Concat(
                    Version,
                    ":",
                    example.SourceId,
                    ":",
                    selected.PairId,
                    ":",
                    pairBatchSha256),
                selected.Pair.Chosen);
            // Reconstruct the lesson with one changed answer and a new source.
            projectedExamples.Add(new TrainingExample(
                example.Prompt,
                selected.Pair.Chosen,
                example.Domain,
                example.Weight,
                example.CapturedAt,
                correctedSourceId));
            // The replacement record retains both source identities and both fingerprints.
            corrections.Add(new DpoSupervisedCorrectionBinding(
                ordinal,
                example.SourceId!,
                correctedSourceId,
                selected.PairId,
                pairBatchSha256,
                Sha256Utf8(example.Response),
                Sha256Utf8(selected.Pair.Chosen)));
            // The derived identity will enter the source lineage.
            correctedSourceIds.Add(correctedSourceId);
        }

        // Without replacements, the validated original identity set remains the lineage.
        var trainingSources = originalManifest.Value;
        if (corrections.Count > 0)
        {
            // Validate derived identities separately using the same builder.
            var correctedManifest = TrainingSourceProvenance.BuildManifest(
                correctedSourceIds);
            if (!correctedManifest.IsSuccess || correctedManifest.Value is null)
                return correctedManifest.MapError<ProjectedSupervisedBatch>();
            // Combine the already validated original and derived identities:
            // this is lineage, not new training rows.
            var lineage = TrainingSourceProvenance.Combine(
                originalManifest.Value,
                correctedManifest.Value);
            if (!lineage.IsSuccess || lineage.Value is null)
                return lineage.MapError<ProjectedSupervisedBatch>();
            // The lineage becomes the provenance of this training pass.
            trainingSources = lineage.Value;
        }

        // The result is immutable: expose the lists as read-only.
        return OperationResult<ProjectedSupervisedBatch>.Ok(
            new ProjectedSupervisedBatch(
                Array.AsReadOnly(projectedExamples.ToArray()),
                originalBatchSha256,
                Array.AsReadOnly(corrections.ToArray()),
                trainingSources));
    }

    /// <summary>
    /// The fingerprint of the admitted pair batch that authorized correction. It includes
    /// the version name, pair count, and each pair's ID, prompt,
    /// chosen text, rejected text, and domain, in original order.
    /// </summary>
    internal static string ComputeAdmittedPairBatchSha256(
        IReadOnlyList<DpoSupervisedCorrectionCandidatePair> admittedPairs)
    {
        // Compute the fingerprint incrementally: do not copy the entire batch into memory again.
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // The version name separates this fingerprint from any other field set.
        AppendText(hash, PairBatchDigestVersion);
        // The pair count distinguishes a short batch from the beginning of a longer one.
        AppendInt32(hash, admittedPairs.Count);
        foreach (var candidate in admittedPairs)
        {
            // The transaction pair ID binds the correction to its record.
            AppendText(hash, candidate.PairId);
            // The pair prompt.
            AppendText(hash, candidate.Pair.Prompt);
            // The chosen text: this becomes the lesson's new answer.
            AppendText(hash, candidate.Pair.Chosen);
            // The rejected text: this is what the correction removes from training.
            AppendText(hash, candidate.Pair.Rejected);
            // The pair domain.
            AppendText(hash, candidate.Pair.Domain);
        }

        // Convert the fingerprint to lowercase hexadecimal characters.
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    // A corrective pair is a non-null admitted pair from this domain whose
    // chosen text is nonempty and differs literally from the rejected text. A pair whose
    // two sides match corrects nothing and does not become a candidate.
    private static bool IsCorrectingPair(DpoPair pair, string domain)
        => pair is not null
           && StringComparer.Ordinal.Equals(pair.Domain, domain)
           && !string.IsNullOrEmpty(pair.Chosen)
           && !string.IsNullOrEmpty(pair.Rejected)
           && !StringComparer.Ordinal.Equals(pair.Chosen, pair.Rejected);

    // A lesson is stale when it belongs to the same domain, its prompt exactly
    // equals the pair prompt, and its answer exactly equals the rejected text.
    // Comparison is byte-for-byte only: no trimming, case folding, or similarity.
    private static bool MatchesStaleLesson(
        TrainingExample example,
        DpoPair pair,
        string domain)
        => StringComparer.Ordinal.Equals(example.Domain, domain)
           && StringComparer.Ordinal.Equals(example.Prompt, pair.Prompt)
           && StringComparer.Ordinal.Equals(example.Response, pair.Rejected);

    // Refusal for an incorrectly assembled projection call.
    private static OperationResult<ProjectedSupervisedBatch> InvalidRequest()
        => OperationResult<ProjectedSupervisedBatch>.Fail(
            "Для проекции исправления нужны домен, непустой учебный набор, непустой набор допущенных пар и отпечаток исходного набора.",
            InvalidRequestErrorCode);

    // The fingerprint of one text string encoded in UTF-8.
    private static string Sha256Utf8(string? value)
        => Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty)))
            .ToLowerInvariant();

    // Append the string length and bytes to the fingerprint so that two adjacent
    // strings cannot collapse into the same value.
    private static void AppendText(IncrementalHash hash, string? value)
    {
        // Mark a missing string with a distinct length of minus one.
        if (value is null)
        {
            // No bytes follow: absence differs from an empty string.
            AppendInt32(hash, -1);
            return;
        }

        // The string bytes in UTF-8.
        var bytes = Encoding.UTF8.GetBytes(value);
        // First the length, then the bytes themselves.
        AppendInt32(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    // Append an integer to the fingerprint in little-endian byte order.
    private static void AppendInt32(IncrementalHash hash, int value)
    {
        // Place the integer's four bytes on the stack without allocating memory.
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }
}
