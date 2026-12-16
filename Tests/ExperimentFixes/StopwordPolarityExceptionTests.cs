// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using SemanticCompiler;

// What is checked here, in human terms.
//
// This is the transfer of the fix of experiment one hundred and twenty in the form of exceptions as an argument (the record
// "Negation survives first-level compression" in the unified transfer registry,
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md).
//
// What was wrong. The words "not" and "no" stand in the shared stop-word set, so the first-level
// splitting removes them. After that a trainable unit that learns by the words of a name
// physically cannot tell "IsNotEmpty" from "IsEmpty": one and the same words are left in its
// input. This is a logical error of recognition, measured by an experiment: the preservation of negations is 0 out of 2
// without the change and 2 out of 2 with the change.
//
// Why it was not possible simply to take the two words out of the set. That change is measured too, and it is expensive:
// the perplexity of the product scorer 3.8458932055013695 → 4.779225984271398, that is, worse by
// 24.27 percent, and the vocabulary of the arm 6 → 8 words. By the owner's rule a worsening of more than five
// percent forbids the transfer, and processor time has nothing to do with it here.
//
// What it became. The shared stop-word set is NOT touched by a single word. An optional
// last argument "exception words" with the value "empty" is added, so by default the behaviour
// is byte for byte the former one. Only the training entry sensitive to polarity passes the exceptions;
// the normalizer, the family collector and the compression path do not pass the argument and stay the former ones:
// this is precisely why the measured 24.27 percent does not arise here.
//
// What was added on 17 November: THE OWNERSHIP OF THE SET. The set of negations was published as "read
// only" merely by the type of the reference, while inside there was an ordinary mutable set. An outside caller could
// cast the value back to the mutable kind, remove "not", and the training entry would read an already
// corrupted set: the protection of negations would disappear for the whole process without an error and without a trace.
// Now the set is frozen: it has no mutable kind at all. This is a statically established
// boundary of public code and not a measured worsening of training; nobody measured a worsening here,
// and nobody claims one. Cases 6 and 7 below check this in two different ways, by the behaviour (an attempt
// at corruption changes nothing) and by the construction (a mutable kind does not exist).
//
// The first case below is the proof of ZERO COST BY CONSTRUCTION: with an empty list of exceptions
// the output matches the output of the former splitting word for word.
//
// The former rule is reproduced by a function OF THE INPUT, and the dependence on the input is shown by a second
// input. There was no run: direct commands for building and running the tests are forbidden by the permission policy
// of this environment, I did not launch them and do not call them green.
//
// Note of 17 November (executor of the piece about the ownership of the set): in THAT piece there really was no
// run, the phrase above relates to it. In this piece the runs were performed: a red one before the repair,
// a green one after, a sensitivity check by an in-bounds corruption and a run of the whole class; the logs and
// the results files lie in the evidence directory "ownership of the set of negations"
// (artifacts/polarity-keep-words-ownership/attempt-0001).
public sealed class StopwordPolarityExceptionTests
{
    /// <summary>A source with two names that differ exactly by a negation.</summary>
    private const string PolaritySource = """
        public static class Guards
        {
            public static bool IsNotEmpty(string value) => value.Length > 0;
            public static bool IsEmpty(string value) => value.Length == 0;
        }
        """;

    /// <summary>A source with ordinary stop words and without negations.</summary>
    private const string OrdinaryStopwordSource = """
        public static class Registry
        {
            public static string GetTheItemFromCache(string key) => key;
        }
        """;

    // ── The former rule, reproduced to prove the red state ──────────────────────

    /// <summary>
    /// The FORMER rule: any word from the shared set counted as a stop word, without exceptions for
    /// the caller. A real function of the input: the answer is computed from the submitted word.
    /// It is reproduced here only for comparison.
    /// </summary>
    private static bool PriorIsStopwordWithoutExceptions(string word)
        => SemanticTokenizerPipeline.IsStopword(word); // Formerly there was no argument of exceptions at all.

    // ── Case 1: zero cost by construction ───────────────────────────────────

    [Fact]
    public void WithoutExceptions_TheOutputIsWordForWordTheSameAsBefore()
    {
        // The splitting without the argument and the splitting with an EMPTY list of exceptions must give one result:
        // this is precisely what "the shared set is not touched, nothing changed by default" means.
        var withoutArgument = SemanticTokenizerPipeline.Level1Tokens(PolaritySource);
        var withEmptyExceptions = SemanticTokenizerPipeline.Level1Tokens(
            PolaritySource, new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        Assert.Equal(withoutArgument, withEmptyExceptions);

        // The same on the second level: the argument passes straight through and changes nothing by default.
        Assert.Equal(
            SemanticTokenizerPipeline.Level2Tokens(PolaritySource),
            SemanticTokenizerPipeline.Level2Tokens(
                PolaritySource, new HashSet<string>(StringComparer.OrdinalIgnoreCase)));

        // And on an ordinary source with stop words without negations it is also word for word.
        Assert.Equal(
            SemanticTokenizerPipeline.Level1Tokens(OrdinaryStopwordSource),
            SemanticTokenizerPipeline.Level1Tokens(
                OrdinaryStopwordSource, new HashSet<string>(StringComparer.OrdinalIgnoreCase)));
    }

    // ── Case 2: the training path preserves the negation ─────────────────────────────

    [Fact]
    public void ThePolaritySensitiveTrainingPath_KeepsNegation_WhileThePriorRuleDroppedIt()
    {
        // The former rule answers WRONGLY on the same input for the training meaning: both words of
        // negation count as stop words and are removed, so "IsNotEmpty" and "IsEmpty" give
        // one and the same words in the input of the training.
        Assert.True(PriorIsStopwordWithoutExceptions("not"));
        Assert.True(PriorIsStopwordWithoutExceptions("no"));
        // The dependence of the former rule on the input: on a content word its answer is different.
        Assert.False(PriorIsStopwordWithoutExceptions("empty"));

        // The current training entry preserves the negation.
        var trainingTokens = AstTokenizer.TokenizeForPolaritySensitiveTraining(PolaritySource);
        Assert.Contains("not", trainingTokens, StringComparer.OrdinalIgnoreCase);

        // While the former entry of the first-level splitting still removes it: the paths are different, and this
        // is the main property of this form of the transfer.
        var compressionTokens = AstTokenizer.TokenizeNormalized(PolaritySource);
        Assert.DoesNotContain("not", compressionTokens, StringComparer.OrdinalIgnoreCase);
    }

    // ── Case 3: the compression path and the normalizer have not changed ─────────────────────

    [Fact]
    public void TheCompressionPathAndNormalizer_StillRemoveNegation_AndKeepTheirOwnOutput()
    {
        // The compression path: the words of negation are removed, as before.
        var level1 = AstTokenizer.TokenizeNormalized(PolaritySource);
        Assert.DoesNotContain("not", level1, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("no", level1, StringComparer.OrdinalIgnoreCase);

        // The normalizer calls the common check without the argument, so for it a negation is a stop word.
        Assert.True(SemanticTokenizerPipeline.IsStopword("not"));
        Assert.True(SemanticTokenizerPipeline.IsStopword("no"));

        // The other stop words behave as before on BOTH paths: exactly two words are named as
        // exceptions, and nothing more of the set is touched.
        foreach (var ordinary in new[] { "the", "is", "and", "from", "with" })
        {
            Assert.True(SemanticTokenizerPipeline.IsStopword(ordinary));
            Assert.True(SemanticTokenizerPipeline.IsStopword(ordinary, SemanticTokenizerPipeline.PolarityKeepWords));
        }

        // And on an ordinary source the training entry gives the same as the former one: there are no negations there, so
        // there must be no divergence either.
        Assert.Equal(
            AstTokenizer.TokenizeNormalized(OrdinaryStopwordSource),
            AstTokenizer.TokenizeForPolaritySensitiveTraining(OrdinaryStopwordSource));
    }

    // ── Case 4: the set of exceptions is named by exactly two words ──────────────────

    [Fact]
    public void ThePolarityKeepSet_IsExactlyTheTwoNegationWords()
    {
        // The polarity set is named explicitly and does not grow silently: exactly two words.
        Assert.Equal(2, SemanticTokenizerPipeline.PolarityKeepWords.Count);
        Assert.Contains("not", SemanticTokenizerPipeline.PolarityKeepWords);
        Assert.Contains("no", SemanticTokenizerPipeline.PolarityKeepWords);

        // A word outside the set does not become an exception even when the set is passed.
        Assert.True(SemanticTokenizerPipeline.IsStopword("the", SemanticTokenizerPipeline.PolarityKeepWords));

        // While a word from the set stops being a stop word, but only for the one who passed the set.
        Assert.False(SemanticTokenizerPipeline.IsStopword("not", SemanticTokenizerPipeline.PolarityKeepWords));
    }

    // ── Case 5: an empty source behaves as before ───────────────────────

    [Fact]
    public void EmptySource_GivesAnEmptyResultOnBothPaths()
    {
        // An edge case: an empty source gives an empty set on both paths, as the former entries did too.
        Assert.Empty(AstTokenizer.TokenizeForPolaritySensitiveTraining("   "));
        Assert.Empty(AstTokenizer.TokenizeNormalized("   "));
    }

    // ── Case 6: the set of negations cannot be corrupted from outside ─────────────────────

    /// <summary>
    /// Tries to remove a word of negation through the mutable kind of the set.
    ///
    /// An empty reference means that the set has no mutable kind at all. A refusal of the set itself
    /// comes as the exception "this is not supported". Neither the one nor the other is a defect:
    /// the defect is a SUCCESSFUL removal, and it is seen by the assertion of the calling case and not by this
    /// helper.
    /// </summary>
    private static void TryRemoveNegationThroughMutableView(ICollection<string>? mutableView)
    {
        if (mutableView is null) return; // There is no mutable kind: the set is protected by construction.
        try
        {
            mutableView.Remove("not"); // It is either rejected by the set or really corrupts the set.
        }
        catch (NotSupportedException)
        {
            // The expected refusal of an immutable set: this is precisely the behaviour we want.
        }
    }

    /// <summary>
    /// The ownership of the set by behaviour: after an attempt from outside to cast the set to the mutable kind and
    /// to remove a word of negation the set stays the former one, and the training path still preserves
    /// the negation.
    /// </summary>
    [Fact]
    public void ThePolarityKeepSet_SurvivesAnOutsideMutationAttempt_AndStillKeepsNegation()
    {
        // We take exactly what outside code sees: the published field.
        var published = SemanticTokenizerPipeline.PolarityKeepWords;

        // The three kinds of a mutable reference by which outside code could remove the protection of negations at once
        // for the whole process: an ordinary mutable set, the set contract and the collection contract.
        TryRemoveNegationThroughMutableView(published as HashSet<string>);
        TryRemoveNegationThroughMutableView(published as ISet<string>);
        TryRemoveNegationThroughMutableView(published as ICollection<string>);

        // The set must stay the former one: exactly two words of negation in place.
        Assert.Equal(2, published.Count);
        Assert.True(published.Contains("not"), "слово «not» должно остаться в наборе");
        Assert.True(published.Contains("no"), "слово «no» должно остаться в наборе");

        // The same on the field read anew: the corruption would be visible to the whole process and not only to
        // this variable.
        Assert.Equal(2, SemanticTokenizerPipeline.PolarityKeepWords.Count);

        // The main consequence for the product: after the attempt at corruption the training path still tells
        // "IsNotEmpty" from "IsEmpty", because the negation stayed in the input of the training.
        var trainingTokens = AstTokenizer.TokenizeForPolaritySensitiveTraining(PolaritySource);
        Assert.Contains("not", trainingTokens, StringComparer.OrdinalIgnoreCase);
    }

    // ── Case 7: there is no mutable kind at all, while the outer contract is the former one ────────

    /// <summary>
    /// The ownership of the set by construction: there is no mutable set at all beneath the publication, while
    /// the declared public type of the field and the case-insensitive comparison have not changed.
    /// </summary>
    [Fact]
    public void ThePolarityKeepSet_HasNoMutableView_AndKeepsItsPublicTypeAndCaseRule()
    {
        var published = SemanticTokenizerPipeline.PolarityKeepWords;

        // The construction and not only the type of the reference: there is no ordinary mutable set beneath the publication,
        // so casting it to one is impossible, and there is nothing to remove.
        Assert.Null(published as HashSet<string>);

        // The outer contract has not changed: the declared type of the field stayed the former one, so all
        // the current callers compile as before.
        var field = typeof(SemanticTokenizerPipeline).GetField(
            nameof(SemanticTokenizerPipeline.PolarityKeepWords));
        Assert.NotNull(field);
        Assert.Equal(typeof(IReadOnlySet<string>), field!.FieldType);

        // The case-insensitive comparison is preserved: otherwise the negation in "IsNOTEmpty" would stop
        // getting into the exceptions, and the protection would silently disappear on some of the names.
        Assert.True(published.Contains("NOT"), "сравнение должно быть без учёта регистра");
        Assert.True(published.Contains("No"), "сравнение должно быть без учёта регистра");
        Assert.False(SemanticTokenizerPipeline.IsStopword("NOT", published));
    }
}
