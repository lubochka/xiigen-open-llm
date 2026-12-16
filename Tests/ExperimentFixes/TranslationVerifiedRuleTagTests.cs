// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using AgentInfrastructure;
using TranslationDomain;

// What is checked here, in human terms.
//
// What was wrong. The rule tag with which the RIGHT lesson of a pair is saved was collected from
// the "how it is wrong" side of the same pair (the address `27.TranslationDomain/TranslationStructuredBatchBuilder.cs:98`,
// the line `signature = AppendRuleTags(signature, BuildRuleTags(pair.Rejected));`). For a pair about tense
// this is exactly the opposite of the truth: a sentence in the past tense was saved with the tag
// of the present tense, and a sentence in the present tense with the tag of the past one. The right tags were
// zero out of two.
//
// What it became. The tag is taken only from the verified training side (the new field of the pair
// `verified_rule_tags`). The absence of the field is an honest absence of a verified tag and not a permission
// to read the rejected variant again. A contradictory, empty or unknown tense tag
// rejects the whole batch before even one lesson is recorded.
//
// What this does NOT improve. The answer to the user does not change: on the trained rows the exact
// translation memory answers first, and the text of the translation there is right both before and after the change. The raw
// parser's own guess is not fixed either: it still adds `RU:TENSE:PAST` to every verb
// (the address `27.TranslationDomain/TranslationSemanticTokenizer.cs:169`), that is, for a sentence in
// the present tense it reports the past one. Reconciling the verified tag with this guess is other
// work, assigned separately.
//
// The sensitivity to a mutation. Each test below with a positive assertion about `RULE:TENSE=…`
// fails on the old code: the old source gave `RULE:TENSE_PRESENT` where the truth is the past
// tense, and `RULE:TENSE_PAST` where the truth is the present one.
public sealed class TranslationVerifiedRuleTagTests
{
    // Row t1 of plan 105, the address P52, section 4.3: the source is in the past tense, while the rejected
    // variant deliberately claims the present tense.
    private static TranslationTrainReadyPair PastRow(
        IReadOnlyList<string>? verifiedRuleTags = null,
        string? rejected = null)
    {
        return new TranslationTrainReadyPair(
            Id: "P52-TAGS-t1",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: "Он проверил файл",
            Chosen: "He checked the file",
            Rejected: rejected ?? "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: verifiedRuleTags ?? new[] { "TENSE_PAST" });
    }

    // Row t2 of the same section: the source is in the present tense, the rejected variant claims
    // the past one.
    private static TranslationTrainReadyPair PresentRow()
    {
        return new TranslationTrainReadyPair(
            Id: "P52-TAGS-t2",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: "Он проверяет файл",
            Chosen: "He checks the file",
            Rejected: "He checked the file [WRONG: tense] [RULE: TENSE_PAST]",
            ValidationOutcome: "train_ready",
            ValidationErrors: [],
            VerifiedRuleTags: ["TENSE_PRESENT"]);
    }

    private static TranslationLearningBatch BuildBatch(params TranslationTrainReadyPair[] pairs)
    {
        return TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "P52-TAGS-main-v1",
            pairs,
            signatureMode: TranslationSignatureMode.Structural);
    }

    [Fact]
    public void VerifiedPastTag_IsStoredWithTheLesson_NotThePresentTagOfTheRejectedVariant()
    {
        var batch = BuildBatch(PastRow());

        Assert.All(batch.Examples, example =>
        {
            Assert.Contains("RULE:TENSE=PAST", example.SemanticSignature);
            Assert.DoesNotContain("RULE:TENSE=PRESENT", example.SemanticSignature);
            Assert.DoesNotContain("RULE:TENSE_PRESENT", example.SemanticSignature);
        });
    }

    [Fact]
    public void VerifiedPresentTag_IsStoredWithTheLesson_NotThePastTagOfTheRejectedVariant()
    {
        var batch = BuildBatch(PresentRow());

        Assert.All(batch.Examples, example =>
        {
            Assert.Contains("RULE:TENSE=PRESENT", example.SemanticSignature);
            Assert.DoesNotContain("RULE:TENSE=PAST", example.SemanticSignature);
            Assert.DoesNotContain("RULE:TENSE_PAST", example.SemanticSignature);
        });
    }

    [Fact]
    public void BothRows_TogetherCarryTheirOwnVerifiedTense()
    {
        var batch = BuildBatch(PastRow(), PresentRow());

        var pastLesson = batch.Examples.First(example => example.ExampleId.StartsWith("P52-TAGS-t1", StringComparison.Ordinal));
        var presentLesson = batch.Examples.First(example => example.ExampleId.StartsWith("P52-TAGS-t2", StringComparison.Ordinal));

        Assert.Contains("RULE:TENSE=PAST", pastLesson.SemanticSignature);
        Assert.Contains("RULE:TENSE=PRESENT", presentLesson.SemanticSignature);
    }

    [Fact]
    public void MissingVerifiedAnnotation_LeavesTheLessonWithoutAnyRuleMark()
    {
        // The field is absent, while the rejected side still carries `[RULE: TENSE_PRESENT]`.
        // The lesson must stay without a rule tag at all: the absence of a verified tag does not
        // bring back the right to read the rejected variant.
        var pair = new TranslationTrainReadyPair(
            Id: "P52-TAGS-no-verified-field",
            Source: "simulation",
            Direction: "RU_EN",
            PairFamily: "tense",
            Prompt: "Переведи",
            ASide: "Он проверил файл",
            Chosen: "He checked the file",
            Rejected: "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);

        var batch = BuildBatch(pair);

        Assert.All(batch.Examples, example =>
            Assert.DoesNotContain("RULE:", example.SemanticSignature));
    }

    [Fact]
    public void ChangedRejectedSide_DoesNotChangeTheVerifiedAnnotation()
    {
        var plain = BuildBatch(PastRow());
        var changed = BuildBatch(PastRow(
            rejected: "He will check the file [WRONG: tense] [RULE: TENSE_PRESENT] [RULE: CASE=DATIVE]"));

        var plainSignature = plain.Examples
            .Single(example => example.UnitId == TranslationUnitIds.SemanticTokenizer)
            .SemanticSignature;
        var changedSignature = changed.Examples
            .Single(example => example.UnitId == TranslationUnitIds.SemanticTokenizer)
            .SemanticSignature;

        Assert.Equal(plainSignature, changedSignature);
        Assert.Contains("RULE:TENSE=PAST", changedSignature);
        Assert.DoesNotContain("RULE:CASE=DATIVE", changedSignature);
    }

    [Fact]
    public void BothTensesAtOnce_AreRefusedBeforeTheBatchIsBuilt()
    {
        var refusal = TranslationVerifiedRuleTags.Canonicalize(["TENSE_PAST", "TENSE_PRESENT"]);

        Assert.False(refusal.IsSuccess);
        Assert.Equal("VERIFIED_RULE_TAG_TENSE_CONFLICT", refusal.ErrorCode);
        Assert.Throws<InvalidOperationException>(() =>
            BuildBatch(PastRow(verifiedRuleTags: ["TENSE_PAST", "TENSE_PRESENT"])));
    }

    [Fact]
    public void EmptyVerifiedTag_IsRefusedBeforeTheBatchIsBuilt()
    {
        var refusal = TranslationVerifiedRuleTags.Canonicalize(["   "]);

        Assert.False(refusal.IsSuccess);
        Assert.Equal("VERIFIED_RULE_TAG_EMPTY", refusal.ErrorCode);
        Assert.Throws<InvalidOperationException>(() =>
            BuildBatch(PastRow(verifiedRuleTags: [""])));
    }

    [Fact]
    public void UnsupportedTenseValue_IsRefusedBeforeTheBatchIsBuilt()
    {
        var refusal = TranslationVerifiedRuleTags.Canonicalize(["TENSE_FUTURE"]);

        Assert.False(refusal.IsSuccess);
        Assert.Equal("VERIFIED_RULE_TAG_UNSUPPORTED_TENSE", refusal.ErrorCode);
        Assert.Throws<InvalidOperationException>(() =>
            BuildBatch(PastRow(verifiedRuleTags: ["TENSE_FUTURE"])));
    }

    [Fact]
    public void BareFamilyName_IsRefusedAsATenseWithoutAValue()
    {
        var refusal = TranslationVerifiedRuleTags.Canonicalize(["TENSE"]);

        Assert.False(refusal.IsSuccess);
        Assert.Equal("VERIFIED_RULE_TAG_UNSUPPORTED_TENSE", refusal.ErrorCode);
    }

    [Fact]
    public void ThreeSpellingsOfThePastTense_CollapseToOneMark()
    {
        var accepted = TranslationVerifiedRuleTags.Canonicalize(["TENSE_PAST", "TENSE:PAST", "TENSE=PAST"]);

        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
        Assert.Equal(new[] { "TENSE=PAST" }, accepted.Value!);

        var batch = BuildBatch(PastRow(verifiedRuleTags: ["TENSE_PAST", "TENSE:PAST", "TENSE=PAST"]));
        var signature = batch.Examples
            .Single(example => example.UnitId == TranslationUnitIds.SemanticTokenizer)
            .SemanticSignature;
        var occurrences = signature.Split("RULE:TENSE=PAST").Length - 1;

        Assert.Equal(1, occurrences);
    }

    [Fact]
    public void VerifiedMarkOfAnotherFamily_KeepsTheExistingNormalization()
    {
        var accepted = TranslationVerifiedRuleTags.Canonicalize(["CASE=DATIVE", "TENSE_PAST"]);

        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
        Assert.Equal(new[] { "CASE=DATIVE", "TENSE=PAST" }, accepted.Value!);

        var batch = BuildBatch(PastRow(verifiedRuleTags: ["CASE=DATIVE", "TENSE_PAST"]));
        var signature = batch.Examples
            .Single(example => example.UnitId == TranslationUnitIds.SemanticTokenizer)
            .SemanticSignature;

        Assert.Contains("RULE:CASE=DATIVE", signature);
        Assert.Contains("RULE:TENSE=PAST", signature);
    }

    [Fact]
    public void AWordThatOnlyStartsWithTheFamilyName_IsNotReadAsATenseStatement()
    {
        var accepted = TranslationVerifiedRuleTags.Canonicalize(["TENSED=X"]);

        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
        Assert.Equal(new[] { "TENSED=X" }, accepted.Value!);
    }

    [Fact]
    public void AbsentAnnotation_IsAnAllowedEmptyResult_NotARefusal()
    {
        var absent = TranslationVerifiedRuleTags.Canonicalize(null);
        var empty = TranslationVerifiedRuleTags.Canonicalize([]);

        Assert.True(absent.IsSuccess, absent.ErrorMessage);
        Assert.Empty(absent.Value!);
        Assert.True(empty.IsSuccess, empty.ErrorMessage);
        Assert.Empty(empty.Value!);
    }

    [Fact]
    public void TrainedUnit_ReturnsTheVerifiedAnnotation_ForTheExactTrainingText()
    {
        // A lesson built by the batch builder is fed to the same trained parser
        // unit that the product machine uses, and is then read back. This is precisely
        // the proof that the right tag is kept in the trained state.
        var batch = BuildBatch(PastRow(), PresentRow());
        var unit = new SemanticTokenizerUnit();
        foreach (var example in batch.Examples.Where(example => example.UnitId == TranslationUnitIds.SemanticTokenizer))
            unit.TrainOnExample(example);

        var past = unit.Tokenize("Он проверил файл", "ru");
        var present = unit.Tokenize("Он проверяет файл", "ru");

        Assert.Contains("RULE:TENSE=PAST", past.Signature);
        Assert.DoesNotContain("RULE:TENSE=PRESENT", past.Signature);
        Assert.Contains("RULE:TENSE=PRESENT", present.Signature);
        Assert.DoesNotContain("RULE:TENSE=PAST", present.Signature);
    }

    [Fact]
    public void RawParserTenseGuess_StaysUnrepairedByThisTransfer()
    {
        // An honest boundary: the raw parser's own guess is not fixed. For a sentence in
        // the present tense it still reports the past one. This test must not be removed,
        // so that the report does not look wider than the work done.
        var tokenizer = new TranslationSemanticTokenizer();

        var present = tokenizer.Tokenize("Он проверяет файл", "ru");

        Assert.Contains("RU:TENSE:PAST", present.RuleTags);
        Assert.DoesNotContain("RU:TENSE:PRESENT", present.RuleTags);
    }
}
