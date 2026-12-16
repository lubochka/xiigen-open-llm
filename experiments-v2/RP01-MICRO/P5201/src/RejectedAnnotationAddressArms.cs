// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The second attempt of the fifty-second experiment, the subcase "a rule note from the rejected
// side against an independently confirmed note of the right side", the check profile
// Russian→English.
//
// Why a second attempt. The first attempt closed with the nonzero exit code nine, with
// the verdict "there is no contrast in the answers, the address diverges" and with two recorded
// problems: the address of the training cell to which the rule note is appended is not read
// by an ordinary request, and the check of sensitivity did not lower the reading of the arm
// because the answers stayed the same four of four. This attempt measures exactly
// what the first left unmeasured: whether the choice of the source of the note reaches the address
// of the lesson and whether it reaches further, the answer of the ordinary consumer.
//
// What is copied here and what is taken real. Exactly one builder is copied, which is no
// longer in the product: obtaining the rule note from the text of the rejected side. The former
// product path read it exactly there, and for a pair about tense this is the opposite
// of the truth. Everything else, the parsing of the text, the assembly of the keys, the construction of the lessons, the training and
// the reading, is called from the real product code: the constructor of training batches
// 27.TranslationDomain/TranslationStructuredBatchBuilder.cs and the trained units
// 27.TranslationDomain/TranslationTrainedUnits.cs. The product code is not changed by this
// experiment by a single byte.
//
// Why the only factor stays the only one. Both arms call one and the same
// product constructor of batches with one and the same pairs. Exactly one
// field of the input pair differs, the source of the verified rule note. The material of the right and
// of the rejected side, the order of the rows, the topic, the direction and the prompt are the same.
namespace P5201RejectedAnnotationAddress;

// The exact values of the result of the product assembly come in the envelope of exactly that assembly
// in which the contracts of the translation area are declared: the project has thirteen different
// declarations of this envelope, and they are not interchangeable.
using AgentInfrastructure;

// The contracts of the pair, the batch and the trained units of the translation area are taken real.
using TranslationDomain;

// The parsing of the text of the rejected side is done by the same means of regular expressions
// by which the former product builder parsed it.
using System.Text.RegularExpressions;

// RuleTagSource names where the arm takes the rule note for a lesson from.
public enum RuleTagSource
{
    // The arm "before the correction": the note is obtained from the text of the rejected side of the pair.
    RejectedSideBeforeFix,

    // The arm "after the correction": the note is taken from an independently confirmed
    // annotation of the right side, as the present product path does it.
    VerifiedSideAfterFix
}

// TenseReading names which tense the set of notes of one record named.
public enum TenseReading
{
    // The set did not name a tense at all.
    Absent,

    // The set named the past tense.
    Past,

    // The set named the present tense.
    Present,

    // The set named two tenses at once: such a record does not describe one answer.
    Conflicting
}

// RejectedAnnotationAddressArms assembles the two arms of the experiment and reads the tense from the set of notes.
public static class RejectedAnnotationAddressArms
{
    // The former product builder obtained the rule note from the text of the rejected side
    // by this form of the record: an opening bracket, the word RULE, a colon, the body of the note.
    private static readonly Regex RejectedRuleAnnotation =
        new(@"\[RULE:\s*(?<body>[^\]]+)\]", RegexOptions.Compiled);

    // HarvestRejectedRuleTags is a verbatim copy of the builder removed from the product: it
    // obtains the bodies of the rule notes from the text of the rejected side of the pair.
    public static OperationResult<IReadOnlyList<string>> HarvestRejectedRuleTags(string? rejectedText)
    {
        // An empty text of the rejected side contains no notes, and this is an honest absence
        // and not an error: the former builder in this case simply added nothing.
        if (string.IsNullOrWhiteSpace(rejectedText))
            return OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>());

        // The bodies of the notes are gathered in the order of the first appearance so that the address of a lesson depends
        // on the text predictably and not on the order of traversing the set.
        var bodies = new List<string>();

        // The same bodies as a set so that one and the same fact does not get into the set twice.
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // Every match is considered separately so that an empty body can be named.
        foreach (Match match in RejectedRuleAnnotation.Matches(rejectedText))
        {
            // Extra spaces at the edges of the body of a note do not belong to the meaning.
            var body = match.Groups["body"].Value.Trim();

            // A note without a body names no fact: such a record must not be accepted.
            if (string.IsNullOrWhiteSpace(body))
                return OperationResult<IReadOnlyList<string>>.Fail(
                    "В тексте отвергнутой стороны найдена пометка правила с пустым телом.",
                    "EMPTY_REJECTED_RULE_BODY");

            // A repetition of the same body does not extend the set.
            if (seen.Add(body))
                bodies.Add(body);
        }

        // The set is given ready: exactly it is substituted into the field of the verified note of the pair.
        return OperationResult<IReadOnlyList<string>>.Ok(bodies);
    }

    // BuildArm assembles the training batch of one arm by the real product constructor.
    public static OperationResult<TranslationLearningBatch> BuildArm(
        string batchId,
        IReadOnlyList<TranslationTrainReadyPair> pairs,
        RuleTagSource source)
    {
        // A batch without a name is not addressable, and the product constructor will refuse for this same reason.
        if (string.IsNullOrWhiteSpace(batchId))
            return OperationResult<TranslationLearningBatch>.Fail(
                "Имя учебной партии обязательно.", "BATCH_ID_REQUIRED");

        // An arm without pairs has nothing to measure with.
        if (pairs is null || pairs.Count == 0)
            return OperationResult<TranslationLearningBatch>.Fail(
                "Плечу нужна хотя бы одна учебная пара.", "PAIRS_REQUIRED");

        // The pairs of this arm: exactly one field is replaced in them, the source of the rule note.
        var armPairs = new List<TranslationTrainReadyPair>(pairs.Count);

        // Every pair is rewritten separately so that a refusal can name the concrete row.
        foreach (var pair in pairs)
        {
            // The notes of the arm "before the correction" are obtained from the rejected side of the same pair.
            if (source == RuleTagSource.RejectedSideBeforeFix)
            {
                // The copy of the removed builder returns the bodies of the notes or names its refusal.
                var harvested = HarvestRejectedRuleTags(pair.Rejected);

                // A refusal of the builder stops the assembly of the arm right here, before any lesson.
                if (!harvested.IsSuccess)
                    return OperationResult<TranslationLearningBatch>.Fail(
                        $"Пара '{pair.Id}': {harvested.ErrorMessage}", harvested.ErrorCode);

                // The field of the verified note receives the body obtained from the rejected side:
                // this is the former defect, reproduced without an edit of the product.
                armPairs.Add(pair with { VerifiedRuleTags = harvested.Value! });

                // This pair is ready; the other fields are not touched.
                continue;
            }

            // The arm "after the correction" leaves the pair as it is: its field of the verified
            // note already carries the independently confirmed annotation of the right side.
            armPairs.Add(pair);
        }

        // The batch is assembled by the real product constructor. It canonizes
        // the note itself, reconciles it with the parse and appends it to the key of the lesson; the experiment has no copy
        // of these steps.
        try
        {
            // The mode of the signature is structural: the number of the pair does not get into the key, as in the card.
            var batch = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
                batchId,
                armPairs,
                heldOut: false,
                signatureMode: TranslationSignatureMode.Structural);

            // The ready batch is given to the calling arm.
            return OperationResult<TranslationLearningBatch>.Ok(batch);
        }
        catch (InvalidOperationException failure)
        {
            // The product constructor refuses by an exception. The refusal is kept with its own
            // text: it is itself an observation of the experiment and not a reason to replace the data.
            return OperationResult<TranslationLearningBatch>.Fail(
                failure.Message, "PRODUCT_BUILDER_REFUSED");
        }
    }

    // ReadTense names the tense that the set of training notes of one record named.
    public static OperationResult<TenseReading> ReadTense(IReadOnlyList<string>? ruleTags)
    {
        // An absent or an empty set names no tense, and this is an admissible state.
        if (ruleTags is null || ruleTags.Count == 0)
            return OperationResult<TenseReading>.Ok(TenseReading.Absent);

        // The mark that the set named the past tense by at least one note.
        var past = false;

        // The mark that the set named the present tense by at least one note.
        var present = false;

        // Every note is considered separately: the tense can stand in any of them.
        foreach (var tag in ruleTags)
        {
            // An empty note names no fact and does not affect the reading of the tense.
            if (string.IsNullOrWhiteSpace(tag))
                continue;

            // The comparison goes in upper case: the notes in the keys are recorded exactly so.
            var upper = tag.ToUpperInvariant();

            // A note about tense is recognized by the name of the family; further on its value matters.
            if (!upper.Contains("TENSE", StringComparison.Ordinal))
                continue;

            // The value of the past tense is recorded by the word PAST with any separator.
            if (upper.Contains("PAST", StringComparison.Ordinal))
                past = true;

            // The value of the present tense is recorded by the word PRESENT.
            if (upper.Contains("PRESENT", StringComparison.Ordinal))
                present = true;
        }

        // A set that named two tenses at once describes not one answer but a mixture.
        if (past && present)
            return OperationResult<TenseReading>.Ok(TenseReading.Conflicting);

        // The past tense is named and only it.
        if (past)
            return OperationResult<TenseReading>.Ok(TenseReading.Past);

        // The present tense is named and only it.
        if (present)
            return OperationResult<TenseReading>.Ok(TenseReading.Present);

        // The family of tense occurred in the set, but there is no known value.
        return OperationResult<TenseReading>.Ok(TenseReading.Absent);
    }
}
