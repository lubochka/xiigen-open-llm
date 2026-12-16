// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "a contrast verified by a human passes
// the filter of the training history" (the address P65 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 111-post-p55-transfer-plan-2026-11-01.md; the basis is the experiment of the admission by a manual
// passport, the record P6501).
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// Before taking new lessons into the training, the product compares the source string
// of each candidate with all the source strings already learned and throws out
// the ones that are too similar: supposedly they will teach nothing new. The measure of the comparison is the share
// of common words.
//
// WHAT THE ERROR WAS. The decisive line of the mechanism is
// 27.TranslationDomain/TranslationStructuredBatchBuilder.cs:233–234:
// «return !historyFingerprints.Any(history => JaccardTokenSimilarity(...) >=
// maxOverlapThreshold);». The share of common words does not distinguish the meaning. The string
// "Этот важный файл уже НЕ доступен" ("This important file is NO longer available") differs from the learned affirmative
// string by the one word "не" ("not"), but its meaning is the reverse; five words out of six are common, that is,
// the actually measured 0.8333, which is above the threshold 0.70. The splitting into words
// (lines 351–357 of the same file after the change: lower case, only letters and
// digits, splitting at spaces) discards punctuation marks, so the repetition
// "…уже доступен!" ("...already available!") gives 1.0000. The protection equally considered as "almost a duplicate" both
// a correction of the polarity law and a repetition with a punctuation mark: the opposite
// lesson did not get into the training, and the translator kept refusing to translate
// the negative string.
//
// THE FIX. The filter has received a second overload: it accepts the very pairs
// of the training history and a passport of verified contrasts. A candidate that
// the common words rule rejected is admitted only when the passport has
// a record for exactly this candidate, it refers to a lesson really
// present in the history passed, carries a mark of a check by a human, names
// the law "polarity", matches by the content hashes of both pairs, carries a full
// 64-character hexadecimal receipt of the manual check, keeps the same
// direction of translation and has both a source and a translation that really differ
// from the old lesson. The old overload with a list of strings is kept unchanged:
// this is precisely why the former logic is not copied below but is called by the same
// product code.
//
// WHAT THIS CHANGE DOES NOT DO, and this is checked by separate arms: the product does not
// recognise novelty by itself and does not judge the meaning of a translation by one feature:
// the decision is taken by a human, and the code checks only the form of this decision; an exact
// correction of THE SAME source does not pass through this exemption; a duplicate without
// a passport stays rejected; any absent or mismatching field
// of the passport leaves the original decision of the filter in force, without an exemption and without
// an error.
//
// WHAT THIS FILE DOES NOT PROVE: the quality of translation, training on live data,
// time, memory and the reading of a string's meaning by a machine; it also does not replace a run
// of the full test suite of the project.

namespace LlmFromScratch.Tests;

using TranslationDomain;

public sealed class TranslationVerifiedContrastAdmissionLearningTests
{
    // The lesson of the history: it is already learned in both arms of the experiment.
    private const string HistoryId = "P65-t01";
    private const string HistorySource = "Этот важный файл уже доступен";
    private const string HistoryTarget = "This important file is already available";

    // The contrast: it differs by the single word "не" ("not"), the meaning is the reverse.
    private const string ContrastId = "P65-t02";
    private const string ContrastSource = "Этот важный файл уже не доступен";
    private const string ContrastTarget = "This important file is no longer available";

    // The duplicate: the same string as the history plus an exclamation mark; the translation is the
    // same. It has no passport, and it must not pass anywhere.
    private const string DuplicateId = "P65-t03";
    private const string DuplicateSource = "Этот важный файл уже доступен!";
    private const string DuplicateTarget = "This important file is already available";

    // A completely different string: the common words rule lets it through anyway.
    private const string NovelId = "P65-t04";
    private const string NovelSource = "Открой красную папку";
    private const string NovelTarget = "Open the red folder";

    // A receipt of a manual review of the required form: exactly 64 hexadecimal characters.
    private const string ReviewReceipt =
        "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    // ── Arm A: what must be preserved ──────────────────────────────────────

    // The former logic called by the same product code: the old overload with
    // a list of source strings rejects both the contrast and the duplicate.
    [Fact]
    public void ArmA_OldOverloadStillDropsBothTheContrastAndTheDuplicate()
    {
        var candidates = new[] { Contrast(), Duplicate(), Novel() };

        var kept = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            new[] { HistorySource });

        // Only the completely different string remains.
        Assert.Equal(new[] { NovelId }, kept.Select(pair => pair.Id).ToArray());
    }

    // The shares of common words actually measured by the product measure: 0.8333 for the
    // contrast, 1.0000 for the duplicate, both above the threshold 0.70.
    [Fact]
    public void ArmA_MeasuredWordOverlapIsAboveTheThresholdForBothRejectedRows()
    {
        var contrastOverlap = TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            ContrastSource, HistorySource);
        var duplicateOverlap = TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            DuplicateSource, HistorySource);

        Assert.Equal(0.8333, contrastOverlap, precision: 4);
        Assert.Equal(1.0000, duplicateOverlap, precision: 4);
    }

    // The new overload without a passport repeats the former decision one to one:
    // the same records in the same order.
    [Fact]
    public void ArmA_NewOverloadWithoutManifestRepeatsTheOldDecision()
    {
        var candidates = new[] { Contrast(), Duplicate(), Novel() };

        var oldDecision = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            new[] { HistorySource });
        var newDecisionWithoutManifest = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            new[] { History() },
            contrasts: null);
        var newDecisionWithEmptyManifest = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            new[] { History() },
            new Dictionary<string, VerifiedTranslationContrast>());

        Assert.Equal(
            oldDecision.Select(pair => pair.Id).ToArray(),
            newDecisionWithoutManifest.Select(pair => pair.Id).ToArray());
        Assert.Equal(
            oldDecision.Select(pair => pair.Id).ToArray(),
            newDecisionWithEmptyManifest.Select(pair => pair.Id).ToArray());
    }

    // An empty history and an empty list of candidates behave as before.
    [Fact]
    public void ArmA_EmptyHistoryAndEmptyCandidatesBehaveAsBefore()
    {
        var candidates = new[] { Contrast(), Duplicate() };

        // Without a history there is nothing to compare with, so all the candidates pass.
        var withoutHistory = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            Array.Empty<TranslationTrainReadyPair>(),
            BuildValidManifest());

        // An empty list of candidates stays empty.
        var withoutCandidates = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            Array.Empty<TranslationTrainReadyPair>(),
            new[] { History() },
            BuildValidManifest());

        Assert.Equal(new[] { ContrastId, DuplicateId }, withoutHistory.Select(pair => pair.Id).ToArray());
        Assert.Empty(withoutCandidates);
    }

    // ── Arm B: what is fixed ───────────────────────────────────────────────

    // A valid passport admits the contrast and does not touch the duplicate;
    // the order of the candidates is kept.
    [Fact]
    public void ArmB_VerifiedContrastIsAdmittedWhileTheDuplicateStaysRejected()
    {
        var candidates = new[] { Contrast(), Duplicate(), Novel() };

        var kept = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            new[] { History() },
            BuildValidManifest());

        // The contrast is admitted, the duplicate is rejected, the order is the former one.
        Assert.Equal(new[] { ContrastId, NovelId }, kept.Select(pair => pair.Id).ToArray());
    }

    // An admitted lesson really increases the volume of the training: the product batch
    // builder splits a pair into lessons of the units: the text parser, the direction
    // executor and the quality verifier. In the pairs of this set the rejected side
    // is written as one marker "[WRONG: polarity_opposite.]", that is, there is no text
    // of a wrong translation in the pair; such a lesson of the verifier is no longer created,
    // because it would require calling a right translation wrong. Therefore one
    // admitted pair accounts for two unit lessons and not three.
    [Fact]
    public void ArmB_AdmittedContrastDoublesTheTrainedUnitExamples()
    {
        var history = new[] { History() };

        var armA = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "p65-arm-a",
            history,
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        var armB = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "p65-arm-b",
            new[] { History(), Contrast() },
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        // One training pair of the history gives two unit lessons and not three: its rejected
        // side is one marker without the text of a wrong translation, and the contradictory lesson
        // of the verifier is no longer created for it. The lessons of the parser and of the
        // executor remain. The core of this test has not changed: it is still about the admission of its
        // pair and about the addressing of the lesson, that is, whose lesson exactly appeared in arm B.
        Assert.Equal(2, armA.Examples.Count);
        // Arm B trains two pairs, the history and the admitted contrast, and in both of them
        // the rejected side is written as one marker without the text of a wrong translation.
        // Therefore there are four lessons and not six: for neither of the pairs is a lesson
        // of the verifier created any more that would require calling a right translation wrong. The lessons
        // of the parser and of the executor remain. The core of this test has not changed: the admission of its pair and
        // the addressing of the lesson are checked by the assertions below.
        Assert.Equal(4, armB.Examples.Count);

        // Among the lessons of arm B the translation of the negative string has appeared for
        // the executor of the direction Russian->English.
        Assert.Contains(armB.Examples, example =>
            example.UnitId == TranslationUnitIds.ExecutorRuEn &&
            example.ChosenOutputJson.Contains("no longer available", StringComparison.Ordinal));

        // Arm A has no such lesson at all.
        Assert.DoesNotContain(armA.Examples, example =>
            example.ChosenOutputJson.Contains("no longer available", StringComparison.Ordinal));
    }

    // ── Arm C: the sensitivity to the former logic ────────────────────────────

    // The same assertions as in arm B do not hold on the former logic: without
    // a passport the contrast is not among the admitted ones, and the volume of the training stays
    // the former one, only the lessons of the one pair of the history. The former logic here is not a copy but
    // the same product code called in the old way.
    [Fact]
    public void ArmC_WithoutTheManifestTheSameAssertionsFail()
    {
        var candidates = new[] { Contrast(), Duplicate(), Novel() };

        var keptByOldLogic = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates,
            new[] { HistorySource });

        // The assertion of arm B "the contrast is admitted" is false here.
        Assert.DoesNotContain(keptByOldLogic, pair => pair.Id == ContrastId);

        // And the volume of the training stays the former one: only the lessons of the one pair of the history.
        var trainedByOldLogic = new List<TranslationTrainReadyPair> { History() };
        trainedByOldLogic.AddRange(keptByOldLogic.Where(pair => pair.Id != NovelId));
        var armAOnly = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "p65-arm-c",
            trainedByOldLogic,
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        // Two unit lessons and not three: the rejected side of the history pair is one marker
        // without the text of a wrong translation, so the lesson of the verifier that would teach it
        // to reject the pair's own right answer is no longer created. The core of arm C
        // has not changed: without a passport the contrast does not get into the training, and
        // the volume of the training does not grow.
        Assert.Equal(2, armAOnly.Examples.Count);
    }

    // ── Arm D: eight checks of the admission rule without training ─────────────────

    // The five original edges of the experiment: not marked as checked by a human; the law is named
    // by another word; the reference points to a lesson outside the history passed; there is no passport
    // for this candidate at all; the translation matches the old lesson.
    [Fact]
    public void ArmD_FiveOriginalEdgesKeepTheRefusal()
    {
        var contrast = Contrast();
        var history = History();

        // 1. The mark of a check by a human is not set.
        AssertRefused("не отмечено проверкой человеком",
            contrast, history, ValidManifestFor(contrast, history) with { Verified = false });

        // 2. The law is named by a word that is not one of the permitted ones.
        AssertRefused("закон назван другим словом",
            contrast, history, ValidManifestFor(contrast, history) with { ChangedLaw = "unknown" });

        // 3. The reference points to a lesson that is not in the history passed.
        AssertRefused("ссылка вне переданной истории",
            contrast, history, ValidManifestFor(contrast, history) with { ReferenceId = "P65-t99" });

        // 4. The passport is issued for another candidate, that is, there is none for this one.
        AssertRefused("паспорта на этого кандидата нет",
            contrast,
            history,
            ValidManifestFor(contrast, history) with { CandidateId = DuplicateId },
            manifestKey: DuplicateId);

        // 5. The translation matches the old lesson: there is no changed law in the pair.
        var sameTargetCandidate = Pair(ContrastId, ContrastSource, HistoryTarget);
        AssertRefused("перевод совпадает со старым уроком",
            sameTargetCandidate, history, ValidManifestFor(sameTargetCandidate, history));
    }

    // A substitution of the candidate's content: the bytes of the lesson changed after the manual
    // check, so the passport no longer relates to them.
    [Fact]
    public void ArmD_SubstitutedCandidateContentKeepsTheRefusal()
    {
        var verifiedContrast = Contrast();
        var history = History();
        var manifest = ValidManifestFor(verifiedContrast, history);

        // The same identifier but another translation: the content hash is no longer the same.
        var substituted = Pair(ContrastId, ContrastSource, "This important file is available again");

        AssertRefused("подменено содержимое кандидата", substituted, history, manifest);
    }

    // A substitution of the old lesson's content: the passport refers to a rewritten
    // string of the history, which means that the comparison by a human related to another text.
    [Fact]
    public void ArmD_SubstitutedReferenceContentKeepsTheRefusal()
    {
        var contrast = Contrast();
        var originalHistory = History();
        var manifest = ValidManifestFor(contrast, originalHistory);

        // The same identifier of the history but another translation.
        var substitutedHistory = Pair(HistoryId, HistorySource, "This important file is open");

        AssertRefused("подменено содержимое старого урока", contrast, substitutedHistory, manifest);
    }

    // An empty or shortened receipt of the manual check: the provenance of the decision is not
    // recorded, there is no admission.
    [Fact]
    public void ArmD_EmptyOrMalformedReviewReceiptKeepsTheRefusal()
    {
        var contrast = Contrast();
        var history = History();
        var valid = ValidManifestFor(contrast, history);

        AssertRefused("пустой чек проверки", contrast, history, valid with { ReviewReceiptSha256 = string.Empty });
        AssertRefused("укороченный чек проверки", contrast, history, valid with { ReviewReceiptSha256 = ReviewReceipt[..63] });
        AssertRefused("чек не шестнадцатеричный", contrast, history, valid with { ReviewReceiptSha256 = new string('z', 64) });
    }

    // An exact correction of the same source remains the path of another owner: this
    // exemption does not let it through.
    [Fact]
    public void ArmD_SameSourceSentenceIsNotLetThroughAsContrast()
    {
        var history = History();

        // The same source, another translation: the polarity law has not changed here.
        var correction = Pair("P65-t05", HistorySource, "This important file is accessible");

        AssertRefused("тот же источник, только исправленный перевод", correction, history,
            ValidManifestFor(correction, history));
    }

    // Different directions of translation are not comparable, even if everything else matched.
    [Fact]
    public void ArmD_DirectionMismatchKeepsTheRefusal()
    {
        var history = History();
        var otherDirection = Pair(ContrastId, ContrastSource, ContrastTarget, direction: "EN_RU");

        AssertRefused("разные направления перевода", otherDirection, history,
            ValidManifestFor(otherDirection, history));
    }

    // ── Common builders ─────────────────────────────────────────────────────

    // AssertRefused checks that with the given passport the candidate stays
    // rejected: the common words rule still decides, and the exemption is not granted.
    private static void AssertRefused(
        string caseName,
        TranslationTrainReadyPair candidate,
        TranslationTrainReadyPair history,
        VerifiedTranslationContrast manifest,
        string? manifestKey = null)
    {
        var manifestByCandidate = new Dictionary<string, VerifiedTranslationContrast>
        {
            [manifestKey ?? candidate.Id] = manifest
        };

        var kept = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            new[] { candidate },
            new[] { history },
            manifestByCandidate);

        Assert.True(kept.Count == 0, $"случай «{caseName}» должен был остаться отвергнутым");
    }

    // BuildValidManifest assembles a passport for exactly the contrast, as in the experiment:
    // the duplicate has no passport.
    private static Dictionary<string, VerifiedTranslationContrast> BuildValidManifest()
        => new()
        {
            [ContrastId] = ValidManifestFor(Contrast(), History())
        };

    // ValidManifestFor computes both content hashes by the same product helper
    // by which the trusted calling process computes them.
    private static VerifiedTranslationContrast ValidManifestFor(
        TranslationTrainReadyPair candidate,
        TranslationTrainReadyPair reference)
        => new(
            CandidateId: candidate.Id,
            ReferenceId: reference.Id,
            ChangedLaw: VerifiedTranslationContrast.PolarityLaw,
            CandidateContentSha256: VerifiedTranslationContrast.ComputeContentSha256(candidate),
            ReferenceContentSha256: VerifiedTranslationContrast.ComputeContentSha256(reference),
            ReviewReceiptSha256: ReviewReceipt,
            Verified: true);

    private static TranslationTrainReadyPair History()
        => Pair(HistoryId, HistorySource, HistoryTarget);

    private static TranslationTrainReadyPair Contrast()
        => Pair(ContrastId, ContrastSource, ContrastTarget);

    private static TranslationTrainReadyPair Duplicate()
        => Pair(DuplicateId, DuplicateSource, DuplicateTarget);

    private static TranslationTrainReadyPair Novel()
        => Pair(NovelId, NovelSource, NovelTarget);

    // Pair assembles a training pair of the needed form: the direction Russian->English,
    // the topic general, the row is fit for training.
    private static TranslationTrainReadyPair Pair(
        string id,
        string aSide,
        string chosen,
        string direction = "RU_EN")
        => new(
            Id: id,
            Source: "p65-fixture",
            Direction: direction,
            PairFamily: "general",
            Prompt: "Translate:",
            ASide: aSide,
            Chosen: chosen,
            Rejected: "[WRONG: polarity_opposite.]",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);
}
