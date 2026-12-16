// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;

// A deterministic lineage guard for capability training material.
//
// What it does, in plain language. Takes the ACTUAL rows prepared for training and a
// frozen trusted source. Recomputes each actual row's fingerprint from its
// own bytes, finds the source row by that fingerprint, takes its family and role, and
// only then counts forbidden overlaps between training and evaluation/exam material.
//
// Two defects of the experiment checker that are NOT repeated here.
//
// First. The experiment checker matched the record's PRESENTED fingerprint fields
// (`MaterialLedgerVerifier.cs`, lines 61 and 64) without ever recomputing them from the
// content itself. This is equivalent to trusting an input feature instead of deriving it from data,
// which project rules explicitly forbid. A consistently forged receipt would have passed as
// honest, as would modified text with an old fingerprint. Here the fingerprint is ALWAYS computed from
// actual bytes, and the presented value is compared with the computed one; a mismatch means refusal.
//
// Second. The experiment checker mapped normalized text to a dataset row using
// `GroupBy(...).First()` (lines 37 and 42): when two families shared a normalized fingerprint, the first
// silently won. Here, such ambiguity is a named refusal, not a silent selection.
//
// What this guard does NOT do. It does not train, query trained memory, create a model,
// split datasets, or infer semantic families from text: the family comes from the frozen
// source. It does not prove independence AFTER text is converted into numbers for the model:
// source-disjoint does not mean disjoint after encoding, and the receipt honestly marks this
// field as "not measured".
public static class CapabilityMaterialLineageGuard
{
    // Refusal codes. Each names exactly one cause so callers can distinguish them by code.
    public const string MaterialRequiredErrorCode = "CAPABILITY_MATERIAL_REQUIRED";
    public const string SourceRowsRequiredErrorCode = "CAPABILITY_MATERIAL_SOURCE_ROWS_REQUIRED";
    public const string ActualRowsRequiredErrorCode = "CAPABILITY_MATERIAL_ACTUAL_ROWS_REQUIRED";
    public const string PresentedDigestMismatchErrorCode = "CAPABILITY_MATERIAL_PRESENTED_DIGEST_MISMATCH";
    public const string AmbiguousContentLineageErrorCode = "CAPABILITY_MATERIAL_AMBIGUOUS_CONTENT_LINEAGE";
    public const string ContentNotInSourceErrorCode = "CAPABILITY_MATERIAL_CONTENT_NOT_IN_SOURCE";
    public const string LineageContradictsContentErrorCode = "CAPABILITY_MATERIAL_LINEAGE_CONTRADICTS_CONTENT";
    public const string DuplicateSourceRowErrorCode = "CAPABILITY_MATERIAL_DUPLICATE_SOURCE_ROW";
    public const string ForbiddenContentOverlapErrorCode = "CAPABILITY_MATERIAL_FORBIDDEN_CONTENT_OVERLAP";
    public const string ForbiddenFamilyOverlapErrorCode = "CAPABILITY_MATERIAL_FORBIDDEN_FAMILY_OVERLAP";
    // Nothing to train on: no actually consumed material was supplied.
    public const string ConsumedMaterialRequiredErrorCode = "CAPABILITY_MATERIAL_CONSUMED_REQUIRED";
    // Content from a held-out row of the frozen source was found in what is trained.
    public const string ConsumedHeldOutContentErrorCode = "CAPABILITY_MATERIAL_CONSUMED_HELD_OUT_CONTENT";
    // Not all permitted training reached the trainer: some admitted training rows were lost.
    public const string ConsumedTrainIncompleteErrorCode = "CAPABILITY_MATERIAL_CONSUMED_TRAIN_INCOMPLETE";
    // The carrier content changed after admission: it must not be read further.
    public const string ConsumedMaterialChangedErrorCode = "CAPABILITY_MATERIAL_CONSUMED_CHANGED_AFTER_ADMISSION";

    // ValidateBeforeLearning checks the actual material BEFORE any training and returns an
    // admission receipt. Refusal is an ordinary operation result with a human-readable reason and code;
    // this validation throws no exceptions.
    public static OperationResult<CapabilityMaterialAdmissionReceipt> ValidateBeforeLearning(
        CapabilityEvaluationMaterial material,
        IReadOnlyList<CapabilityActualMaterialRow> actualOwnedRows)
    {
        // Without a trusted contract, there is nothing to check: this is missing input, not rejected material.
        if (material is null)
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                "Доверенный договор оценки материала обязателен для проверки происхождения.",
                MaterialRequiredErrorCode);

        // An empty frozen source supplies no families, so there is nothing to check against.
        if (material.SourceRows is null || material.SourceRows.Count == 0)
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                "Замороженный источник оценки не содержит ни одной строки.",
                SourceRowsRequiredErrorCode);

        // Actual rows are mandatory: a receipt without its underlying rows is not accepted.
        if (actualOwnedRows is null || actualOwnedRows.Count == 0)
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                "Фактические строки материала обязательны: расписку без них принять нельзя.",
                ActualRowsRequiredErrorCode);

        // Source row names must be unique; otherwise the same reference points to two places.
        var duplicateSourceRow = material.SourceRows
            .GroupBy(row => row.SourceRowId, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicateSourceRow is not null)
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                $"Строка источника '{duplicateSourceRow.Key}' описана {duplicateSourceRow.Count()} раза: " +
                "ссылка на неё была бы неоднозначной.",
                DuplicateSourceRowErrorCode);

        // An index from the RECOMPUTED fingerprint of exact source bytes to source rows. The value is
        // a list, not one row: multiple rows with one fingerprint cannot silently win.
        var sourceByExactDigest = GroupSourceRowsBy(material.SourceRows, row => ComputeSha256(row.Content));

        // The same index for normalized text, only when normalization is selected at all.
        var sourceByNormalizedDigest = material.NormalizationPolicy ==
                CapabilityMaterialNormalizationPolicy.ExactBytesOnly
            ? new Dictionary<string, List<CapabilitySourceRow>>(StringComparer.Ordinal)
            : GroupSourceRowsBy(
                material.SourceRows,
                row => ComputeSha256(Normalize(row.Content, material.NormalizationPolicy)));

        // Collect rows permitted for training and fingerprints by role here.
        var trainFamilies = new SortedSet<string>(StringComparer.Ordinal);
        var heldOutFamilies = new SortedSet<string>(StringComparer.Ordinal);
        var trainExactDigests = new HashSet<string>(StringComparer.Ordinal);
        var heldOutExactDigests = new HashSet<string>(StringComparer.Ordinal);
        var trainNormalizedDigests = new HashSet<string>(StringComparer.Ordinal);
        var heldOutNormalizedDigests = new HashSet<string>(StringComparer.Ordinal);
        var trainRowCount = 0;
        var devRowCount = 0;
        var testRowCount = 0;

        // Check each actual row separately using its own bytes.
        foreach (var actual in actualOwnedRows)
        {
            // RECOMPUTE the exact-byte fingerprint from the actual row text.
            var recomputedExact = ComputeSha256(actual.Content);
            // Also compute the normalized-text fingerprint from that same actual text.
            var recomputedNormalized = ComputeSha256(Normalize(actual.Content, material.NormalizationPolicy));

            // The presented exact-byte fingerprint must match the computed one. This avoids
            // the first defect: a declaration cannot be trusted instead of recomputation.
            if (!DigestMatches(actual.PresentedContentSha256, recomputedExact))
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Строка '{actual.ExampleId}': предъявленный отпечаток содержания " +
                    $"'{Describe(actual.PresentedContentSha256)}' не совпал с посчитанным из фактического " +
                    $"текста '{recomputedExact}'. Материал отвергнут до обучения.",
                    PresentedDigestMismatchErrorCode);

            // The same requirement applies to the normalized-text fingerprint when normalization is selected.
            if (material.NormalizationPolicy != CapabilityMaterialNormalizationPolicy.ExactBytesOnly &&
                !DigestMatches(actual.PresentedNormalizedSha256, recomputedNormalized))
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Строка '{actual.ExampleId}': предъявленный отпечаток приведённого текста " +
                    $"'{Describe(actual.PresentedNormalizedSha256)}' не совпал с посчитанным " +
                    $"'{recomputedNormalized}'. Материал отвергнут до обучения.",
                    PresentedDigestMismatchErrorCode);

            // Find the source row using the RECOMPUTED exact-byte fingerprint.
            var resolved = ResolveSingleSourceRow(sourceByExactDigest, recomputedExact);
            // Exact-byte ambiguity is a named refusal, not selection of the first row.
            if (resolved.Ambiguous)
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Строка '{actual.ExampleId}': одному и тому же содержанию соответствует несколько " +
                    $"семей источника [{string.Join(", ", resolved.Families)}]. Однозначного происхождения " +
                    "нет, молчаливый выбор первой семьи запрещён.",
                    AmbiguousContentLineageErrorCode);

            // If exact bytes yield no match, try normalized text under the same rule.
            if (resolved.Row is null && sourceByNormalizedDigest.Count > 0)
            {
                var byNormalized = ResolveSingleSourceRow(sourceByNormalizedDigest, recomputedNormalized);
                // The same ambiguity, the same named refusal.
                if (byNormalized.Ambiguous)
                    return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                        $"Строка '{actual.ExampleId}': приведённому тексту соответствует несколько семей " +
                        $"источника [{string.Join(", ", byNormalized.Families)}]. Однозначного происхождения " +
                        "нет, молчаливый выбор первой семьи запрещён.",
                        AmbiguousContentLineageErrorCode);

                // Otherwise take the row found through normalized text: renaming and punctuation
                // changes do not create a new family.
                resolved = byNormalized;
            }

            // Content absent from the frozen source cannot be accepted.
            if (resolved.Row is null)
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Строка '{actual.ExampleId}': её содержание отсутствует в замороженном источнике " +
                    $"оценки '{material.ProfileId}'. Материал отвергнут до обучения.",
                    ContentNotInSourceErrorCode);

            // Compare the claimed source-row link with the rows found by content.
            //
            // What was wrong. Reconciliation required a match with the FIRST row in the list for
            // this fingerprint. The same content can legitimately appear twice in the source:
            // this is exactly what a forbidden overlap looks like when an exam row
            // also appears as a training row. The second actual row could then never confirm
            // its own claim: it received the first row in the list, and the material
            // was rejected early for contradictory lineage. The content-overlap check
            // that should have triggered never reached its own refusal.
            //
            // What changed. A claim is accepted if the named row is AMONG the rows for this
            // fingerprint. They share one family, otherwise ambiguity would already have caused refusal above; their roles
            // may differ, and that difference in roles produces the forbidden overlap.
            var claimedRow = resolved.Rows.FirstOrDefault(row =>
                string.Equals(row.SourceRowId, actual.ClaimedSourceRowId, StringComparison.Ordinal));
            if (claimedRow is null)
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Строка '{actual.ExampleId}': заявлена связь со строкой источника " +
                    $"'{Describe(actual.ClaimedSourceRowId)}', но по содержанию это строка " +
                    $"'{resolved.Row.SourceRowId}' семьи '{resolved.Row.SourceFamilyId}'. " +
                    "Переименование семьи происхождения не меняет.",
                    LineageContradictsContentErrorCode);

            // Take the role from the source, not the actual row's claim; otherwise the role could
            // be redeclared to pass an exam row into training disguised as a training row.
            var role = claimedRow.Role;

            // Distribute fingerprints and families across the two sides of the boundary: training and held-out.
            if (role == CapabilityMaterialRole.Train)
            {
                trainRowCount++;
                trainFamilies.Add(claimedRow.SourceFamilyId);
                trainExactDigests.Add(recomputedExact);
                trainNormalizedDigests.Add(recomputedNormalized);
            }
            else
            {
                // Count intermediate evaluation and exam separately, but both are held out.
                if (role == CapabilityMaterialRole.Dev) devRowCount++; else testRowCount++;
                heldOutFamilies.Add(claimedRow.SourceFamilyId);
                heldOutExactDigests.Add(recomputedExact);
                heldOutNormalizedDigests.Add(recomputedNormalized);
            }
        }

        // Forbidden exact-byte overlap between training and held-out material.
        var sharedExact = trainExactDigests.Intersect(heldOutExactDigests, StringComparer.Ordinal).ToArray();
        if (sharedExact.Length > 0 &&
            (material.IntersectionPolicy.ForbidTrainTestContentOverlap ||
             material.IntersectionPolicy.ForbidTrainDevContentOverlap))
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                $"Обучение и отложенный материал содержат {sharedExact.Length} совпадающих по точным " +
                "байтам строк. Политика оценки это запрещает, материал отвергнут до обучения.",
                ForbiddenContentOverlapErrorCode);

        // The same for normalized text, only when the policy requires that comparison.
        if (material.IntersectionPolicy.CompareByNormalizedContent &&
            material.NormalizationPolicy != CapabilityMaterialNormalizationPolicy.ExactBytesOnly)
        {
            var sharedNormalized = trainNormalizedDigests
                .Intersect(heldOutNormalizedDigests, StringComparer.Ordinal)
                .ToArray();
            // An exam row under a new name, lowercased and without a comma, is still the same
            // row. The independent-evaluation policy forbids this.
            if (sharedNormalized.Length > 0)
                return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                    $"Обучение и отложенный материал содержат {sharedNormalized.Length} строк, совпадающих " +
                    "после приведения текста. Это тот же материал под другим именем, материал отвергнут " +
                    "до обучения.",
                    ForbiddenContentOverlapErrorCode);
        }

        // Forbidden FAMILY overlap: different rows, same provenance.
        var sharedFamilies = trainFamilies.Intersect(heldOutFamilies, StringComparer.Ordinal).ToArray();
        if (sharedFamilies.Length > 0 &&
            (material.IntersectionPolicy.ForbidTrainTestFamilyOverlap ||
             material.IntersectionPolicy.ForbidTrainDevFamilyOverlap))
            return OperationResult<CapabilityMaterialAdmissionReceipt>.Fail(
                $"Семьи [{string.Join(", ", sharedFamilies)}] присутствуют и в обучении, и в отложенном " +
                "материале. Независимая оценка на таком разбиении невозможна, материал отвергнут до " +
                "обучения.",
                ForbiddenFamilyOverlapErrorCode);

        // Material admitted. The receipt contains only RECOMPUTED values and the rules applied.
        return OperationResult<CapabilityMaterialAdmissionReceipt>.Ok(
            new CapabilityMaterialAdmissionReceipt(
                material.ProfileId,
                CapabilityEvaluationMaterial.SchemaVersion,
                actualOwnedRows.Count,
                trainRowCount,
                devRowCount,
                testRowCount,
                trainFamilies.ToArray(),
                heldOutFamilies.ToArray(),
                material.NormalizationPolicy,
                material.IntersectionPolicy,
                // Collisions after converting text into model numbers were not measured here.
                CapabilityMaterialAdmissionReceipt.NotMeasured,
                // This validation sees only the preparer's rows. It does not know how many pairs the trainer
                // will receive, so there is no binding and the count is zero.
                ConsumedPreferenceRowCount: 0,
                // There is no consumed-material fingerprint here: absent binding, not empty text.
                ConsumedMaterialSha256: null,
                // The receipt states this explicitly so it does not appear stronger than it is.
                CapabilityMaterialAdmissionReceipt.ConsumedMaterialNotBound));
    }

    // SelectTrainingRows returns only actual rows whose role according to the SOURCE is
    // training. Correct held-out answers remain with the evaluator and do not enter training.
    public static OperationResult<IReadOnlyList<CapabilityActualMaterialRow>> SelectTrainingRows(
        CapabilityEvaluationMaterial material,
        IReadOnlyList<CapabilityActualMaterialRow> actualOwnedRows)
    {
        // Lineage validation is mandatory before selection: nothing may be selected from unvalidated material.
        var admission = ValidateBeforeLearning(material, actualOwnedRows);
        // Propagate validation failure unchanged to the caller, including its code and reason.
        if (!admission.IsSuccess)
            return admission.MapError<IReadOnlyList<CapabilityActualMaterialRow>>();

        // Take the role from the source row found by name: do not trust the actual row's claim
        // about its own role.
        var roleBySourceRowId = material.SourceRows.ToDictionary(
            row => row.SourceRowId, row => row.Role, StringComparer.Ordinal);

        // Retain only training rows, in their original submission order.
        var trainingRows = actualOwnedRows
            .Where(actual =>
                roleBySourceRowId.TryGetValue(actual.ClaimedSourceRowId ?? string.Empty, out var role) &&
                role == CapabilityMaterialRole.Train)
            .ToArray();

        // Return the selected rows as an ordinary operation result.
        return OperationResult<IReadOnlyList<CapabilityActualMaterialRow>>.Ok(trainingRows);
    }

    // ResolvedSourceRow is the source-row lookup outcome: one found, multiple families found,
    // or nothing found.
    private readonly record struct ResolvedSourceRow(
        CapabilitySourceRow? Row,
        bool Ambiguous,
        IReadOnlyList<string> Families,
        // Rows: ALL source rows with this fingerprint. There is more than one when the same
        // content legitimately occurs multiple times in the source: this is exactly what
        // forbidden training/held-out overlap looks like. They share one family, otherwise
        // the outcome would be marked ambiguous; roles may differ.
        IReadOnlyList<CapabilitySourceRow> Rows);

    // ResolveSingleSourceRow finds exactly one source row by fingerprint. If rows from DIFFERENT
    // families share a fingerprint, the outcome is marked ambiguous: this is where the experiment
    // checker took the first record and lost the distinction.
    private static ResolvedSourceRow ResolveSingleSourceRow(
        Dictionary<string, List<CapabilitySourceRow>> index,
        string digest)
    {
        // The fingerprint is absent from the index: nothing found, not ambiguity.
        if (!index.TryGetValue(digest, out var rows) || rows.Count == 0)
            return new ResolvedSourceRow(null, false, [], []);

        // Different families under one fingerprint are precisely ambiguous lineage.
        var families = rows
            .Select(row => row.SourceFamilyId)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(family => family, StringComparer.Ordinal)
            .ToArray();
        // More than one family means refusal; one family yields all rows found for this fingerprint.
        return families.Length > 1
            ? new ResolvedSourceRow(null, true, families, [])
            : new ResolvedSourceRow(rows[0], false, families, [.. rows]);
    }

    // GroupSourceRowsBy builds an index from a fingerprint to a LIST of source rows. A list, not one
    // row, makes it possible to distinguish unambiguous from ambiguous lineage.
    private static Dictionary<string, List<CapabilitySourceRow>> GroupSourceRowsBy(
        IReadOnlyList<CapabilitySourceRow> sourceRows,
        Func<CapabilitySourceRow, string> digestOf)
    {
        // The index compares fingerprints by the exact bytes of their hexadecimal representation.
        var index = new Dictionary<string, List<CapabilitySourceRow>>(StringComparer.Ordinal);
        // Each source row enters the list for its fingerprint.
        foreach (var row in sourceRows)
        {
            // Compute the fingerprint using the supplied method: exact bytes or normalized text.
            var digest = digestOf(row);
            // Create a list for this fingerprint on its first occurrence.
            if (!index.TryGetValue(digest, out var bucket))
            {
                bucket = [];
                index[digest] = bucket;
            }

            // Add the row to the list instead of replacing the previous row.
            bucket.Add(row);
        }

        // Return the completed index to the caller.
        return index;
    }

    // ComputeSha256 fingerprints the exact UTF-8 bytes of the text.
    private static string ComputeSha256(string value)
        // Empty text also has a fingerprint: there is no special case here.
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty)))
            .ToLowerInvariant();

    // Normalize normalizes text under the SELECTED policy. The contract states the normalization boundary:
    // lowercasing and punctuation removal normalize a short English test corpus;
    // they do not prove semantic equivalence of code, queries, or translations.
    private static string Normalize(string value, CapabilityMaterialNormalizationPolicy policy)
    {
        // Without normalization, compare the text as is.
        if (policy == CapabilityMaterialNormalizationPolicy.ExactBytesOnly)
            return value ?? string.Empty;

        // The selected normalization: lowercase, remove punctuation, collapse spaces.
        var builder = new StringBuilder((value ?? string.Empty).Length);
        // Examine every character separately so the entire rule is visible.
        foreach (var character in value ?? string.Empty)
        {
            // Punctuation and symbols do not enter the normalized text.
            if (char.IsPunctuation(character) || char.IsSymbol(character))
                continue;

            // Any whitespace character becomes one ordinary space.
            builder.Append(char.IsWhiteSpace(character) ? ' ' : char.ToLowerInvariant(character));
        }

        // Collapse repeated spaces and trim the ends: part of the same normalization.
        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // DigestMatches compares the presented fingerprint with the computed one. Hexadecimal
    // representation is compared case-insensitively because its letter case carries no meaning.
    private static bool DigestMatches(string? presented, string recomputed)
        // An empty fingerprint claim is not a match: it is absent evidence.
        => !string.IsNullOrWhiteSpace(presented) &&
           string.Equals(presented.Trim(), recomputed, StringComparison.OrdinalIgnoreCase);

    // Describe makes an empty value visible in the human-readable refusal reason.
    private static string Describe(string? value)
        // Describe an empty field in words rather than showing a blank.
        => string.IsNullOrWhiteSpace(value) ? "не заявлено" : value;

    // AdmittedTrainingMaterial is the ONLY material carrier accepted by training entrypoints.
    //
    // Why it is needed, in plain language. The lineage validation above examines the evaluation
    // preparer's rows. Training consumes its own batches. Until these are bound together, one
    // copy can be checked while another is trained on, leaving validation a formality: nothing
    // would prevent content substitution between validation and training.
    //
    // Why remove the ability instead of checking afterward. The constructor is private, there is one factory,
    // and it decides ITSELF to ask the preparer. The assembly therefore has no way to construct this carrier
    // without validation, and training entrypoints accept material in no other form: they simply have
    // no argument for it. This is the same approach as withholding corpus text from verbal evaluation.
    public sealed class AdmittedTrainingMaterial
    {
        // A note for the previously permitted path: no evaluation material, no independent evaluation
        // issued, training continues as before. This is NOT a silent "passed".
        public const string NoLineageEvaluationNote = "NOT_EVALUATED_NO_LINEAGE";

        // A note for when lineage was checked AND consumed material was bound to checked material.
        public const string AdmittedWithLineageNote = "ADMITTED_WITH_LINEAGE";

        // Preference pairs are stored in a private field: only a copy is exposed, so the batch
        // cannot be reordered or substituted after admission.
        private readonly LogicalDpoPreferenceExample[] _preferences;

        // The ordered nearest-neighbor corpus uses the same private storage. The corpus entered
        // the carrier so the retrieval trainer reads EXACTLY the admitted rows: previously it
        // assembled its own corpus from inputs that admission never saw.
        private readonly GeneratedCapabilityKnnExample[] _retrievalCorpus;

        // The identity fingerprint of everything the carrier owns: shared text, prompt, both sides and
        // the TRAINING VECTOR of each pair, plus the ordered corpus. Checked on every retrieval.
        private readonly string _consumedIdentitySha256;

        private AdmittedTrainingMaterial(
            CapabilityMaterialAdmissionReceipt? receipt,
            string evaluationNote,
            LogicalDpoPreferenceExample[] preferences,
            string combinedTrainingText,
            GeneratedCapabilityKnnExample[] retrievalCorpus,
            string consumedIdentitySha256)
        {
            // The admission receipt is either present or honestly absent: null means the old path without evaluation.
            Receipt = receipt;
            // The independence-evaluation note is always stated explicitly, in both cases.
            EvaluationNote = evaluationNote;
            // Retain the pair batch as an owned copy of the caller's batch.
            _preferences = preferences;
            // The shared training text is an ordinary string, inherently immutable.
            CombinedTrainingText = combinedTrainingText;
            // Retain an owned copy of the retrieval corpus for the same reason as for pairs.
            _retrievalCorpus = retrievalCorpus;
            // Store the identity fingerprint once, at admission; only read it thereafter.
            _consumedIdentitySha256 = consumedIdentitySha256;
        }

        // The material admission receipt, or its absence on the previously permitted path.
        public CapabilityMaterialAdmissionReceipt? Receipt { get; }

        // What is stated about independence evaluation of this training, in words.
        public string EvaluationNote { get; }

        // The shared training text admitted to training.
        //
        // THE BOUNDARY OF THIS PROPERTY, stated explicitly. This is a diagnostic read without an identity
        // check. The string cannot be substituted by the nature of its type: strings are immutable,
        // so a separate check here would prove nothing. Product training still
        // reads the text through the checked read below: the same retrieval then detects both vector
        // and corpus corruption, even when text is requested first.
        public string CombinedTrainingText { get; }

        // The number of preference pairs carried here. Needed for human-readable diagnostics.
        public int PreferenceRowCount => _preferences.Length;

        // The number of ordered retrieval-corpus rows carried here.
        public int RetrievalCorpusRowCount => _retrievalCorpus.Length;

        // ReadPreferencesForLearner supplies a pair batch for one optimizer run and, BEFORE returning it,
        // checks the identity of what it owns against the fingerprint stored at admission.
        //
        // What was wrong before this change. Retrieval was a simple array copy, with the explanation
        // "the pairs themselves are records; their values do not change". This is true for text but not the TRAINING
        // VECTOR: the record stores the vector as an ordinary mutable array, and copying the record array
        // returned the same vector object. A caller retaining a pair could change
        // a vector value AFTER admission, and training would receive different numbers. The consumed-material
        // fingerprint missed this because it covered only text.
        //
        // What changed. The carrier owns its own vector copy, returns another copy, and
        // the identity fingerprint covers it too. Substitution after admission is therefore either impossible or
        // reported as a refusal before training takes the material.
        public OperationResult<LogicalDpoPreferenceExample[]> ReadPreferencesForLearner()
        {
            // Identity first: content changed after admission must not be read.
            var identity = VerifyConsumedIdentityUnchanged();
            // Propagate identity failure unchanged to the caller, including code and reason.
            if (!identity.IsSuccess)
                return identity.MapError<LogicalDpoPreferenceExample[]>();

            // Return a fresh array with a fresh training-vector copy for every pair.
            return OperationResult<LogicalDpoPreferenceExample[]>.Ok(
                [.. _preferences.Select(CopyWithOwnedVector)]);
        }

        // ReadCombinedTrainingTextForLearner supplies shared training text through the same checked retrieval:
        // vector or corpus corruption is detected here too, at the earliest material consumer.
        public OperationResult<string> ReadCombinedTrainingTextForLearner()
        {
            // The same identity check as for the pair batch: one rule for all consumers.
            var identity = VerifyConsumedIdentityUnchanged();
            // Propagate identity failure unchanged.
            if (!identity.IsSuccess)
                return identity.MapError<string>();

            // The string is immutable, so return it as is: there is no reason to copy it.
            return OperationResult<string>.Ok(CombinedTrainingText);
        }

        // ReadRetrievalCorpusForLearner supplies the ORDERED nearest-neighbor corpus, exactly the one
        // that passed admission. Row order matters, so return that order, not a set.
        public OperationResult<IReadOnlyList<GeneratedCapabilityKnnExample>> ReadRetrievalCorpusForLearner()
        {
            // The same identity check before returning material.
            var identity = VerifyConsumedIdentityUnchanged();
            // Propagate identity failure unchanged.
            if (!identity.IsSuccess)
                return identity.MapError<IReadOnlyList<GeneratedCapabilityKnnExample>>();

            // Corpus rows are immutable by their type's construction, and their collections are already read-only;
            // return a fresh array so the recipient cannot change the carrier's order.
            return OperationResult<IReadOnlyList<GeneratedCapabilityKnnExample>>.Ok(
                [.. _retrievalCorpus]);
        }

        // VerifyConsumedIdentityUnchanged recomputes the identity fingerprint from what the carrier owns
        // NOW and compares it with the fingerprint stored at admission.
        private OperationResult<bool> VerifyConsumedIdentityUnchanged()
        {
            // Recompute the fingerprint using the same unambiguous rule as at admission.
            var recomputed = ComputeConsumedIdentityDigest(
                _preferences,
                CombinedTrainingText,
                _retrievalCorpus);
            // A mismatch means the carrier content changed after admission.
            if (!string.Equals(recomputed, _consumedIdentitySha256, StringComparison.Ordinal))
                return OperationResult<bool>.Fail(
                    $"Содержание допущенного материала изменилось после допуска: отпечаток " +
                    $"тождества при допуске был '{_consumedIdentitySha256}', сейчас " +
                    $"'{recomputed}'. Обучение по изменённому материалу запрещено.",
                    ConsumedMaterialChangedErrorCode);

            // Identity preserved: the material may be supplied to training.
            return OperationResult<bool>.Ok(true);
        }

        // CopyWithOwnedVector returns the same pair with an OWNED copy of the training vector.
        private static LogicalDpoPreferenceExample CopyWithOwnedVector(
            LogicalDpoPreferenceExample preference)
            // An absent vector stays absent: this differs from an empty vector.
            => preference with
            {
                TeachingVector = preference.TeachingVector is null
                    ? null
                    : [.. preference.TeachingVector]
            };

        // Admit is the sole entrypoint. It asks the preparer, checks lineage,
        // and binds checked material to actual consumption itself. The caller does not choose a mode:
        // the decision "is evaluation material available?" is made here, not externally.
        public static OperationResult<AdmittedTrainingMaterial> Admit(
            ICapabilityEvaluationMaterialProvider? provider,
            string runId,
            string domainTag,
            IReadOnlyList<LogicalDpoPreferenceExample> preferences,
            string combinedTrainingText,
            // retrievalCorpusExamples: ordered rows of the future nearest-neighbor corpus.
            // The argument is last and optional, so existing callers work unchanged;
            // product training always supplies it, and the retrieval corpus is then read from the carrier.
            IReadOnlyList<GeneratedCapabilityKnnExample>? retrievalCorpusExamples = null)
        {
            // An empty pair batch is not unevaluated material; it is no material at all.
            if (preferences is null || preferences.Count == 0)
                return OperationResult<AdmittedTrainingMaterial>.Fail(
                    "Фактически потребляемые обучением пары предпочтений обязательны: обучать нечем.",
                    ConsumedMaterialRequiredErrorCode);

            // Empty shared training text likewise means no consumed material.
            if (string.IsNullOrWhiteSpace(combinedTrainingText))
                return OperationResult<AdmittedTrainingMaterial>.Fail(
                    "Фактически потребляемый обучением общий текст обязателен: обучать нечем.",
                    ConsumedMaterialRequiredErrorCode);

            // Make an owned batch copy IMMEDIATELY, before any validation: exactly that copy is then checked
            // and trained on, not a reference to the caller's batch that the caller could still change.
            // Also copy every pair's training vector: it is stored as a mutable array in the record, and
            // copying only the record array would leave the caller able to change numbers after
            // admission.
            var ownedPreferences = preferences.Select(CopyWithOwnedVector).ToArray();

            // Take an owned copy of the retrieval-corpus rows. This type's rows are immutable by
            // construction, but the copy also protects ORDER, which matters for the corpus.
            var ownedCorpus = (retrievalCorpusExamples ?? [])
                .Select(example => example.Snapshot())
                .ToArray();

            // Compute the identity fingerprint once here; it then serves as the comparison reference whenever
            // material is supplied to training.
            var identityDigest = ComputeConsumedIdentityDigest(
                ownedPreferences,
                combinedTrainingText,
                ownedCorpus);

            // No preparer: the entire previously permitted path, with an honest note.
            if (provider is null)
                return OperationResult<AdmittedTrainingMaterial>.Ok(new AdmittedTrainingMaterial(
                    receipt: null,
                    NoLineageEvaluationNote,
                    ownedPreferences,
                    combinedTrainingText,
                    ownedCorpus,
                    identityDigest));

            // The preparer responds with its ordinary operation result.
            var submission = provider.TryProvide(runId, domainTag);
            // Propagate its failure unchanged: the reason and code belong to it.
            if (!submission.IsSuccess)
                return submission.MapError<AdmittedTrainingMaterial>();

            // A preparer exists but has no material for this run: again, the previous path.
            if (submission.Value is null)
                return OperationResult<AdmittedTrainingMaterial>.Ok(new AdmittedTrainingMaterial(
                    receipt: null,
                    NoLineageEvaluationNote,
                    ownedPreferences,
                    combinedTrainingText,
                    ownedCorpus,
                    identityDigest));

            // Material exists: recheck its actual rows using their own bytes.
            var material = submission.Value.Material;
            var admission = ValidateBeforeLearning(material, submission.Value.ActualOwnedRows);
            // Lineage failure stops training right here, before any permission to change anything.
            if (!admission.IsSuccess)
                return admission.MapError<AdmittedTrainingMaterial>();

            // Bind checked material to what is actually consumed. The negative half:
            // held-out row content must not appear in what is trained.
            var binding = RefuseHeldOutContentInConsumedMaterial(
                material,
                ownedPreferences,
                combinedTrainingText,
                ownedCorpus);
            // Detected held-out content leakage is a named refusal before training.
            if (!binding.IsSuccess)
                return binding.MapError<AdmittedTrainingMaterial>();

            // The positive half of the same binding: ALL permitted training must reach
            // the trainer, not just part of it.
            var completeness = RequireEveryAdmittedTrainRowInConsumedMaterial(
                material,
                submission.Value.ActualOwnedRows,
                ownedPreferences,
                combinedTrainingText,
                ownedCorpus);
            // A lost training row is a named refusal before training.
            if (!completeness.IsSuccess)
                return completeness.MapError<AdmittedTrainingMaterial>();

            // Extend the receipt with what was ACTUALLY bound: pair count, consumed-byte
            // fingerprint, identity fingerprint, corpus size, and binding name.
            var boundReceipt = admission.Value! with
            {
                ConsumedPreferenceRowCount = ownedPreferences.Length,
                ConsumedMaterialSha256 = ComputeConsumedDigest(ownedPreferences, combinedTrainingText),
                ConsumedMaterialBinding =
                    CapabilityMaterialAdmissionReceipt.ConsumedTrainCompleteAndHeldOutAbsent,
                ConsumedIdentitySha256 = identityDigest,
                ConsumedRetrievalCorpusRowCount = ownedCorpus.Length
            };

            // The carrier is assembled: training receives exactly this carrier from here on.
            return OperationResult<AdmittedTrainingMaterial>.Ok(new AdmittedTrainingMaterial(
                boundReceipt,
                AdmittedWithLineageNote,
                ownedPreferences,
                combinedTrainingText,
                ownedCorpus,
                identityDigest));
        }

        // RequireEveryAdmittedTrainRowInConsumedMaterial requires the content of EVERY
        // admitted training row to actually appear in what is trained.
        //
        // Why this is needed separately from the negative check. The negative check proves
        // that training contains no held-out material. It says nothing about loss: the preparer
        // could honestly present six permitted training rows while only three reach the trainer. Training
        // then uses different, poorer material than what was admitted and named in the
        // receipt, and the receipt begins describing training other than what actually occurred.
        //
        // Why the role comes from the SOURCE rather than the actual row's claim. For the same reason
        // as in lineage validation itself: otherwise the preparer could redeclare the lost row's
        // role and thereby exempt it from this requirement.
        private static OperationResult<bool> RequireEveryAdmittedTrainRowInConsumedMaterial(
            CapabilityEvaluationMaterial material,
            IReadOnlyList<CapabilityActualMaterialRow> actualOwnedRows,
            LogicalDpoPreferenceExample[] preferences,
            string combinedTrainingText,
            GeneratedCapabilityKnnExample[] retrievalCorpus)
        {
            // Take each source row's role by its name: do not trust the actual row's claim.
            var roleBySourceRowId = material.SourceRows.ToDictionary(
                row => row.SourceRowId, row => row.Role, StringComparer.Ordinal);

            // Collect everything trained into one list of named pieces, the same list used by the
            // negative check, so "present" and "absent" are computed consistently.
            var consumed = CollectConsumedPieces(preferences, combinedTrainingText, retrievalCorpus);

            foreach (var actual in actualOwnedRows)
            {
                // A non-training row must not and need not be required to appear in training.
                if (!roleBySourceRowId.TryGetValue(actual.ClaimedSourceRowId ?? string.Empty, out var role) ||
                    role != CapabilityMaterialRole.Train)
                    continue;

                // Empty content neither proves nor disproves presence: an empty string occurs
                // in any text, so such a check would always succeed vacuously.
                if (string.IsNullOrWhiteSpace(actual.Content))
                    continue;

                // Search the pieces for the training-row content by exact bytes.
                if (consumed.Any(piece => piece.Text.Contains(actual.Content, StringComparison.Ordinal)))
                    continue;

                // The training row was admitted but did not reach the trainer: this is the loss.
                return OperationResult<bool>.Fail(
                    $"Допущенная учебная строка '{actual.ExampleId}' (строка источника " +
                    $"'{actual.ClaimedSourceRowId}') в том, что обучают, отсутствует. Обучение " +
                    "получило бы не весь разрешённый материал, поэтому материал отвергнут до " +
                    "обучения.",
                    ConsumedTrainIncompleteErrorCode);
            }

            // All admitted training rows reached the trainer.
            return OperationResult<bool>.Ok(true);
        }

        // CollectConsumedPieces collects EVERYTHING trained as human-named pieces: shared
        // training text, each pair's prompt and both sides, and each ordered retrieval-corpus row's
        // training text and answer. One owner of this list serves both halves of the binding.
        private static List<(string Where, string Text)> CollectConsumedPieces(
            LogicalDpoPreferenceExample[] preferences,
            string combinedTrainingText,
            GeneratedCapabilityKnnExample[] retrievalCorpus)
        {
            // Shared training text is the first piece: it goes into assembling the training stack.
            var consumed = new List<(string Where, string Text)>
            {
                ("общий учебный текст", combinedTrainingText)
            };
            for (var index = 0; index < preferences.Length; index++)
            {
                // Number pairs starting at one, as a person reads them.
                var pair = preferences[index];
                consumed.Add(($"вопрос пары {index + 1}", pair.Prompt ?? string.Empty));
                consumed.Add(($"правильный ответ пары {index + 1}", pair.Chosen ?? string.Empty));
                consumed.Add(($"неправильный ответ пары {index + 1}", pair.Rejected ?? string.Empty));
            }

            for (var index = 0; index < retrievalCorpus.Length; index++)
            {
                // The retrieval corpus is also actually consumed material: the trainable unit answers from it,
                // so an exam row in it is just as much a leak.
                var example = retrievalCorpus[index];
                consumed.Add(($"учебный текст строки {index + 1} корпуса поиска", example.TrainingText ?? string.Empty));
                consumed.Add(($"ответ строки {index + 1} корпуса поиска", example.OutputText ?? string.Empty));
            }

            // Return the completed piece list to the caller.
            return consumed;
        }

        // RefuseHeldOutContentInConsumedMaterial searches for held-out row content in what is
        // trained.
        //
        // Why search needles come from the FROZEN source rather than rows presented by the
        // preparer. The frozen source is the authority on what is held out. If held-out needles
        // came from the presented list, the preparer could simply omit
        // an exam row and thereby allow it to leak into training.
        private static OperationResult<bool> RefuseHeldOutContentInConsumedMaterial(
            CapabilityEvaluationMaterial material,
            LogicalDpoPreferenceExample[] preferences,
            string combinedTrainingText,
            GeneratedCapabilityKnnExample[] retrievalCorpus)
        {
            // The material policy decides whether to also compare normalized text.
            var compareNormalized = material.IntersectionPolicy.CompareByNormalizedContent &&
                material.NormalizationPolicy != CapabilityMaterialNormalizationPolicy.ExactBytesOnly;

            // What is trained: shared training text, both sides of every pair together with its prompt, and
            // ordered retrieval-corpus rows. Each piece has a human-readable name so a
            // refusal states WHERE the leak was found.
            var consumed = CollectConsumedPieces(preferences, combinedTrainingText, retrievalCorpus);

            // Compute normalized pieces once for the entire search, not for each needle.
            // Declare the list separately, not as a conditional expression: the element type is
            // explicit, and the empty case does not depend on inferring a common branch type.
            var normalizedConsumed = new List<(string Where, string Text)>();
            if (compareNormalized)
            {
                foreach (var piece in consumed)
                {
                    // Normalize each piece by the same rule used for the needles below.
                    normalizedConsumed.Add((piece.Where, Normalize(piece.Text, material.NormalizationPolicy)));
                }
            }

            foreach (var sourceRow in material.SourceRows)
            {
                // Source training rows are not leakage: they are supposed to be in training.
                if (sourceRow.Role == CapabilityMaterialRole.Train)
                    continue;

                // An empty needle matches any text, so searching for it proves nothing:
                // this is a material defect, not a leak, and it would be wrong to prohibit training for it.
                if (string.IsNullOrWhiteSpace(sourceRow.Content))
                    continue;

                foreach (var piece in consumed)
                {
                    // Exact held-out row bytes inside what is trained are a leak.
                    if (piece.Text.Contains(sourceRow.Content, StringComparison.Ordinal))
                        return OperationResult<bool>.Fail(
                            $"В том, что обучают, найдено содержание отложенной строки " +
                            $"'{sourceRow.SourceRowId}' семьи '{sourceRow.SourceFamilyId}' " +
                            $"(место: {piece.Where}, совпадение по точным байтам). " +
                            "Материал отвергнут до обучения.",
                            ConsumedHeldOutContentErrorCode);
                }

                // The same needle in normalized text, only if the policy requires that comparison.
                if (!compareNormalized)
                    continue;

                // Normalize the needle by the same rule as the pieces; otherwise comparison would be unequal.
                var normalizedNeedle = Normalize(sourceRow.Content, material.NormalizationPolicy);
                // Normalization may consume the entire needle; searching with an empty needle is forbidden for the same reason.
                if (string.IsNullOrWhiteSpace(normalizedNeedle))
                    continue;

                foreach (var piece in normalizedConsumed)
                {
                    // A lowercased exam row without a comma is still the same row.
                    if (piece.Text.Contains(normalizedNeedle, StringComparison.Ordinal))
                        return OperationResult<bool>.Fail(
                            $"В том, что обучают, найдено содержание отложенной строки " +
                            $"'{sourceRow.SourceRowId}' семьи '{sourceRow.SourceFamilyId}' " +
                            $"(место: {piece.Where}, совпадение после приведения текста). " +
                            "Материал отвергнут до обучения.",
                            ConsumedHeldOutContentErrorCode);
                }
            }

            // No held-out content was found in what is trained.
            return OperationResult<bool>.Ok(true);
        }

        // ComputeConsumedDigest fingerprints the bytes ACTUALLY consumed by training, so afterward
        // it is possible to see that exactly the admitted material was trained on.
        //
        // What was wrong. Material was joined into one text using newlines, and
        // the separator was NOT escaped. A newline inside a prompt or preferred
        // side is ordinary content, not forgery, so two DIFFERENT pair batches yielded
        // the same text and fingerprint: a multiline prompt became two fields, and
        // the following field boundaries shifted. Meanwhile, an absent value became
        // an empty string, so "side absent" and "side empty" also became the same
        // material. A fingerprint that cannot distinguish different material ceases to be
        // evidence: it cannot establish that exactly the admitted material was trained on.
        //
        // What changed. Fields use a shared unambiguous encoding rule: each field's length is declared before
        // its bytes, an absent value has its own marker, and the pair count enters the stream. The rule
        // is shared by this guard and the verbal statistics of the trained corpus.
        //
        // The boundary of this fingerprint, stated explicitly. It is TEXT-ONLY: it includes shared training
        // text, each pair's prompt, and both sides. It excludes the training vector, row provenance,
        // and other fields affecting the weight updater, so it is not the complete
        // identity of ALL training inputs and must not be presented as such. The receipt field's
        // name is intentionally unchanged: it is a published member of the receipt contract,
        // and renaming it would break readers; the boundary is stated here and in the reference documentation.
        private static string ComputeConsumedDigest(
            LogicalDpoPreferenceExample[] preferences,
            string combinedTrainingText)
        {
            // The fingerprint stream: write the encoding-rule version and stream purpose immediately.
            var writer = new UnambiguousFieldEncoding.Writer("capability-consumed-training-text");
            // Shared training text is the first field, as in training itself.
            writer.WriteField(combinedTrainingText);
            // The pair count enters the stream: a two-pair batch cannot yield a one-pair batch's stream.
            writer.WriteCount(preferences.Length);
            foreach (var pair in preferences)
            {
                // Write the prompt and both pair sides as separate fields with declared lengths;
                // an absent side has its own marker and does not collapse into an empty one.
                writer.WriteField(pair.Prompt)    // The pair prompt.
                      .WriteField(pair.Chosen)    // The preferred side.
                      .WriteField(pair.Rejected); // The rejected side.
            }

            // Compute the fingerprint once over the entire accumulated stream.
            return writer.Digest();
        }

        // ComputeConsumedIdentityDigest fingerprints the IDENTITY of everything the carrier owns.
        //
        // How it differs from the text fingerprint above and why it is separate. The text
        // fingerprint is a published receipt member, and its bytes intentionally remain unchanged:
        // readers use it to compare the material named by the receipt. But it covers
        // only text, while training consumes two additional things text does not describe: each pair's training
        // VECTOR and the ordered retrieval CORPUS. While the fingerprint excluded them,
        // a vector value changed after admission was invisible to the receipt, and the corpus
        // was entirely absent from it. Identity therefore has its own fingerprint covering all three parts.
        //
        // The encoding rule is the same and has the same sole owner: field length before
        // field bytes, a separate missing-value marker, and record count in the stream itself.
        // The stream purpose has its own name, so identity and text fingerprints
        // differ even for the same material.
        private static string ComputeConsumedIdentityDigest(
            LogicalDpoPreferenceExample[] preferences,
            string combinedTrainingText,
            GeneratedCapabilityKnnExample[] retrievalCorpus)
        {
            // The identity stream is identified by its purpose.
            var writer = new UnambiguousFieldEncoding.Writer("capability-consumed-training-identity-v1");
            // Shared training text is the first field, as in training itself.
            writer.WriteField(combinedTrainingText);
            // The pair count enters the stream: a two-pair batch cannot yield a one-pair batch's stream.
            writer.WriteCount(preferences.Length);
            foreach (var pair in preferences)
            {
                // Write the pair's text fields separately, each with its declared length.
                writer.WriteField(pair.Prompt)     // The pair prompt.
                      .WriteField(pair.Chosen)     // The preferred side.
                      .WriteField(pair.Rejected);  // The rejected side.
                // An absent vector carries an absence marker and does not collapse into an empty vector.
                if (pair.TeachingVector is null)
                {
                    writer.WriteField(null);
                    continue;
                }

                // The vector length precedes its numbers in the stream: short and long vectors are distinguishable.
                writer.WriteCount(pair.TeachingVector.Length);
                foreach (var value in pair.TeachingVector)
                {
                    // Write every number using its EXACT bits: rounding it to text
                    // would turn two different numbers into one field and restore the same ambiguity.
                    writer.WriteCount(BitConverter.SingleToInt32Bits(value));
                }
            }

            // The corpus row count enters the stream: losing a row changes the fingerprint.
            writer.WriteCount(retrievalCorpus.Length);
            foreach (var example in retrievalCorpus)
            {
                // The row name, its training text, and its answer are three separate fields.
                writer.WriteField(example.ExampleId)
                      .WriteField(example.TrainingText)
                      .WriteField(example.OutputText);
                // Query features: both their count and order matter, so include both.
                writer.WriteCount(example.PredicateIds.Count);
                foreach (var predicateId in example.PredicateIds)
                    writer.WriteField(predicateId);
                // Domain tags follow the same rule, also with their count and in order.
                writer.WriteCount(example.DomainTags.Count);
                foreach (var domainTag in example.DomainTags)
                    writer.WriteField(domainTag);
            }

            // Compute the fingerprint once over the entire accumulated stream.
            return writer.Digest();
        }
    }
}
