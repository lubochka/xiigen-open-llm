// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using AgentInfrastructure;

// TranslationVerifiedRuleTags normalises the grammar annotation that a verified training row
// carries for one pair, and refuses an annotation that cannot state one real grammar fact.
//
// Why this type exists. The annotation of the CORRECT side of a lesson used to be read from the
// "how it is wrong" side of the same pair. For a pair about tense that is the opposite of the
// truth: a sentence in the past tense was saved with the present-tense mark and a sentence in the
// present tense with the past-tense mark, so the stored lesson stated the opposite of what the
// correct answer actually is. The verified annotation now arrives beside the identifier and the
// validation fields of the row. It is never derived from the learner's answer and never from the
// rejected variant.
//
// What this type does not do. It does not read the meaning of a sentence, does not guess a tense
// the verified row did not state, does not translate, and does not teach the general parser any
// new tense rule. For text that was never trained the old parser imprecision stays visible.
public static class TranslationVerifiedRuleTags
{
    // The one accepted spelling of the past-tense fact, the form the rest of the code reads.
    private const string TensePastBody = "TENSE=PAST";

    // The one accepted spelling of the present-tense fact.
    private const string TensePresentBody = "TENSE=PRESENT";

    // The name of the tense family, used to recognise an entry that states a tense at all.
    private const string TenseFamily = "TENSE";

    // The past-tense value without the family name. It is needed separately because raw-parse
    // tags write the tense the same way: "RU:TENSE:PAST".
    private const string TensePastValue = "PAST";

    // The present-tense value in the same form.
    private const string TensePresentValue = "PRESENT";

    // The three separators a hand-written verified row may use between family name and value.
    private static readonly char[] FamilySeparators = ['_', ':', '='];

    // Canonicalize turns the verified tags of one pair into the canonical tag bodies that the
    // batch builder appends to the signature of the correct lesson.
    //
    // The rule in plain words: every entry is trimmed; an entry that is empty after trimming is a
    // refusal; an entry that states the tense family must state exactly PAST or PRESENT and is
    // rewritten to the one accepted spelling; any other tense value is a refusal; stating both
    // PAST and PRESENT for the same pair is a refusal; an entry of another family passes through
    // unchanged for the character normalisation the builder already owns; repeated identical
    // bodies collapse to one; the order of first appearance is kept.
    //
    // An absent or empty list is an allowed, honest state: the row carries no verified annotation
    // and its lesson then receives no rule tag at all. Absence is never a permission to read the
    // rejected side again.
    public static OperationResult<IReadOnlyList<string>> Canonicalize(IReadOnlyList<string>? verifiedRuleTags)
    {
        // A row without the field and a row with an empty list both mean "no verified annotation".
        if (verifiedRuleTags is null || verifiedRuleTags.Count == 0)
            return OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>());

        // Accepted bodies in the order they first appear, so the stored tag order is predictable.
        var bodies = new List<string>(verifiedRuleTags.Count);

        // The same bodies as a set, used both to drop repetitions and to detect a tense conflict.
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // Walk every entry separately, so a refusal can name the exact entry that caused it.
        foreach (var entry in verifiedRuleTags)
        {
            // Remove the surrounding spaces a hand-written manifest may carry.
            var trimmed = (entry ?? string.Empty).Trim();

            // An entry that carries no text at all cannot state a verified fact.
            if (trimmed.Length == 0)
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "A verified rule tag is empty.",
                    "VERIFIED_RULE_TAG_EMPTY");

            // Decide whether this entry states a tense, and which accepted tense it means.
            var tenseBody = TryCanonicalizeTense(trimmed, out var statesTense);

            // A tense entry whose value this code cannot read is refused rather than guessed.
            if (statesTense && tenseBody is null)
                return OperationResult<IReadOnlyList<string>>.Fail(
                    $"Verified rule tag '{trimmed}' states an unsupported tense value.",
                    "VERIFIED_RULE_TAG_UNSUPPORTED_TENSE");

            // A tense entry becomes its one accepted spelling; another family keeps its own text.
            var body = tenseBody ?? trimmed;

            // The same fact written twice teaches nothing twice, so keep only its first copy.
            if (seen.Add(body))
                bodies.Add(body);
        }

        // One pair cannot be in the past tense and in the present tense at the same time.
        if (seen.Contains(TensePastBody) && seen.Contains(TensePresentBody))
            return OperationResult<IReadOnlyList<string>>.Fail(
                "A verified rule annotation states both the past and the present tense.",
                "VERIFIED_RULE_TAG_TENSE_CONFLICT");

        // Hand back the accepted bodies; the builder owns the character normalisation after this.
        return OperationResult<IReadOnlyList<string>>.Ok(bodies);
    }

    // ReconcileTrainedTags builds the trained rule-tag set with which a late parse correction
    // IS STORED AND READ.
    //
    // What was wrong. A late correction changed the record's sentence sample and signature, but
    // left the tags from the previous, mistaken form. That is, the corrected answer carried the tags
    // of its own past: a present-tense sentence had past tense on it, while next to it in the full
    // key stood the verified present. The key contradicted itself, and lookup addresses were then built
    // from those tags and the state snapshot was written from them.
    //
    // What this helper does. It takes the raw-parse tags and the verified tense of the trained
    // row and returns ONE consistent set: the tense becomes the verified one, and the tags that
    // make sense only in the past tense — the gender of the past-form verb and the agreement of
    // the subject with it — are removed under any other tense, because otherwise they
    // would contradict the record's own tense. The order of first appearance is preserved.
    //
    // What it does NOT do. It does not read the meaning of the sentence, does not correct the raw
    // parser's base guess about parts of speech and tense (that is separate work), and does not invent a
    // language-family tag where the raw parse said nothing about tense at all: for such a record the
    // verified tense stays only as a separate verified tag of the full key.
    public static OperationResult<IReadOnlyList<string>> ReconcileTrainedTags(
        IReadOnlyList<string>? rawRuleTags,
        IReadOnlyList<string>? canonicalVerifiedBodies)
    {
        // Raw-parse tags are checked by the same yardstick as verified ones: an empty entry
        // cannot be part of a consistent set.
        var raw = ValidateTrainedAnnotation(rawRuleTags);
        if (!raw.IsSuccess)
            return raw;

        // Which tense the verified side named. If it named none, there is nothing to reconcile.
        var verifiedTense = TenseValueOf(canonicalVerifiedBodies);
        if (verifiedTense is null)
            return OperationResult<IReadOnlyList<string>>.Ok(raw.Value!);

        // The past tense is the only one under which past-form tags are meaningful.
        var keepsPastDependentTags = string.Equals(verifiedTense, TensePastValue, StringComparison.Ordinal);

        // The consistent set in order of first appearance.
        var reconciled = new List<string>(raw.Value!.Count);

        // The same set as a hash set, so that one and the same fact is not included twice.
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var tag in raw.Value!)
        {
            // A tense tag receives the verified value and stays in its place.
            if (TryReadTenseFamilyHead(tag, out var head))
            {
                var corrected = $"{head}:{TenseFamily}:{verifiedTense}";
                if (seen.Add(corrected))
                    reconciled.Add(corrected);
                continue;
            }

            // A tag that is meaningful only in the past tense is not kept under another
            // tense: it would describe a form of the record that no longer exists.
            if (!keepsPastDependentTags && DependsOnPastTense(tag))
                continue;

            // All other raw-parse tags are carried over unchanged.
            if (seen.Add(tag))
                reconciled.Add(tag);
        }

        // The set is returned ready: it is exactly what goes into the lesson, the keys and the state snapshot.
        return OperationResult<IReadOnlyList<string>>.Ok(reconciled);
    }

    // ValidateTrainedAnnotation checks the shape of a trained rule-tag set BEFORE it reaches
    // the trained state or is restored from a snapshot, and returns a defensive copy of it.
    //
    // The point of the check: the set must name at least non-empty facts and cannot assert both
    // the past and the present tense of one record. An empty set is a valid honest state.
    public static OperationResult<IReadOnlyList<string>> ValidateTrainedAnnotation(
        IReadOnlyList<string>? ruleTags)
    {
        // A missing set is an empty set, not a refusal: the record simply has no tags.
        if (ruleTags is null || ruleTags.Count == 0)
            return OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>());

        // The copy is made immediately: no reference to someone else's mutable collection is handed outside.
        var copied = new List<string>(ruleTags.Count);

        // The hash set is also needed to find a tense contradiction.
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var tag in ruleTags)
        {
            // An empty tag names no fact at all.
            if (string.IsNullOrWhiteSpace(tag))
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "A trained rule annotation contains an empty tag.",
                    "TRAINED_RULE_TAG_EMPTY");

            // A repeat of the same fact adds nothing and is not included in the set.
            if (seen.Add(tag))
                copied.Add(tag);
        }

        // Two different tenses on one record are exactly the mixture this transfer repairs.
        var tenseValues = copied
            .Where(tag => TryReadTenseFamilyHead(tag, out _))
            .Select(tag => tag[(tag.LastIndexOf(':') + 1)..])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (tenseValues.Length > 1)
            return OperationResult<IReadOnlyList<string>>.Fail(
                $"A trained rule annotation states {tenseValues.Length} different tenses at once: " +
                $"{string.Join(", ", tenseValues)}.",
                "TRAINED_RULE_TAG_TENSE_CONFLICT");

        // The shape of the set is accepted; its copy is returned.
        return OperationResult<IReadOnlyList<string>>.Ok(copied);
    }

    // TenseValueOf answers which tense the canonical bodies of the verified annotation named:
    // "PAST", "PRESENT" or nothing. A contradiction is already impossible here: it is rejected by
    // Canonicalize before the bodies are handed out.
    private static string? TenseValueOf(IReadOnlyList<string>? canonicalVerifiedBodies)
    {
        // There is no annotation — so it names no tense.
        if (canonicalVerifiedBodies is null)
            return null;

        // The comparison uses the one accepted spelling of each of the two tenses.
        foreach (var body in canonicalVerifiedBodies)
        {
            if (string.Equals(body, TensePastBody, StringComparison.Ordinal))
                return TensePastValue;
            if (string.Equals(body, TensePresentBody, StringComparison.Ordinal))
                return TensePresentValue;
        }

        // No body says anything about tense.
        return null;
    }

    // TryReadTenseFamilyHead answers whether ONE raw-parse tag names a tense, and if it does,
    // returns its head up to the tense family (for "RU:TENSE:PAST" that is "RU").
    //
    // The head is returned instead of writing "RU" in by itself: the tag's language is set by the parse,
    // and it must not be invented on its behalf.
    private static bool TryReadTenseFamilyHead(string tag, out string head)
    {
        // There is no empty head: a tag without a head does not count as a tense.
        head = string.Empty;

        // The tense family stands as a separate segment between the head and the value.
        var marker = $":{TenseFamily}:";
        var at = tag.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (at <= 0)
            return false;

        // There must be no further segments after the tense value: otherwise this is a different tag.
        if (tag.IndexOf(':', at + marker.Length) >= 0)
            return false;

        // The tense value must be non-empty.
        if (at + marker.Length >= tag.Length)
            return false;

        // The tag's head is returned to the caller so that it can rebuild the tag with the required tense.
        head = tag[..at];
        return true;
    }

    // DependsOnPastTense answers whether a tag is meaningful ONLY in the past tense.
    //
    // There are two such families: the gender of the past-form verb and the agreement of the subject
    // with the past form. Both tags describe precisely the past form of the verb, so under another
    // verified tense they would contradict the record's own tense.
    private static bool DependsOnPastTense(string tag)
        // The comparison ignores case: the spelling of tags is set by the parse, not by this helper.
        => tag.Contains("VERB_GENDER", StringComparison.OrdinalIgnoreCase) ||
           tag.Contains($"_{TensePastValue}_", StringComparison.OrdinalIgnoreCase);

    // TryCanonicalizeTense answers two questions about one trimmed entry: does it state the tense
    // family at all, and if it does, which of the two accepted tense bodies it means.
    // It returns null both for an entry of another family (statesTense false) and for a tense
    // entry whose value is not PAST or PRESENT (statesTense true), so the caller can tell a
    // harmless other-family entry apart from a tense entry that must be refused.
    private static string? TryCanonicalizeTense(string trimmed, out bool statesTense)
    {
        // Compare without case, because a verified row may be written in either case.
        var upper = trimmed.ToUpperInvariant();

        // An entry states the tense family only when it begins with that family name.
        if (!upper.StartsWith(TenseFamily, StringComparison.Ordinal))
        {
            statesTense = false;
            return null;
        }

        // The bare family name states a tense without saying which one: that is a tense entry
        // with an unreadable value, not an entry of some other family.
        if (upper.Length == TenseFamily.Length)
        {
            statesTense = true;
            return null;
        }

        // A longer entry belongs to another family unless a separator follows the family name,
        // so a word such as TENSED is not mistaken for a statement about tense.
        if (Array.IndexOf(FamilySeparators, upper[TenseFamily.Length]) < 0)
        {
            statesTense = false;
            return null;
        }

        // From here the entry really is a statement about tense, right or wrong.
        statesTense = true;

        // Read the value that follows the separator.
        var value = upper[(TenseFamily.Length + 1)..];

        // Only the two tense values this family accepts become a canonical body.
        return value switch
        {
            "PAST" => TensePastBody,
            "PRESENT" => TensePresentBody,
            _ => null
        };
    }
}
