// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "a filter of target admissibility between the search levels"
// (address P64 of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 111-post-p55-transfer-plan-2026-11-01.md; the basis is the experiment of the filter
// of target admissibility, record P6401).
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// The translator remembers pairs "source text, translation" and lays them out at
// addresses of the sentence structure. For a request it goes over three levels from the most
// exact address to the most general ones and gives the candidates found to the executor.
// The executor then discards the unusable ones: an empty target, a target in a foreign language
// (for the direction English->Russian the target must be in Russian) and a target with
// an insufficient source similarity.
//
// WHAT THE ERROR WAS. The decisive line of the mechanism is
// 27.TranslationDomain/TranslationTrainedUnits.cs:376 "return false;". It
// fired when the executor had discarded ALL the candidates of the level that
// answered. While the cascade had already returned at the first non-empty level
// (27.TranslationDomain/TranslationUnitContracts.cs:279), so the lower levels
// were not asked at all. The training meanwhile writes each pair under THREE addresses
// (lines 434, 437, 438), so the right translation often lay one level below and
// stayed unreachable. The translator answered "nothing has been learned" about a text
// whose translation it had learned.
//
// THE FIX. The search received an optional last parameter, a usability
// check of one candidate. Each level is filtered AFTER its own
// ordering and limit on the number of neighbours, and a level left empty after
// the filter LETS the request THROUGH to the next level instead of ending the search.
// Passing "nothing" preserves the former behaviour for all the other
// consumers of the memory; it is precisely this property that is used below as the proof
// of sensitivity: the former logic does not have to be reproduced by a copy, it
// is called by the same product code without passing a check.
//
// WHAT THIS CHANGE DOES NOT DO, and this is checked by a separate arm:
// the filter stands AFTER the limit on the number of neighbours, so it does not rescue a sixth usable entry
// standing behind five unusable ones at one address. The candidates are not
// reordered and are not admitted a second time.
//
// THE AREA OF APPLICATION. The defect requires an address under which ONLY
// unusable targets lie. This arises when the semantic signature declared by the lesson
// (line 434) diverges from the signature that the parser computes from the same
// source: then the right translation is found only at a lower level. If
// the signatures match, the right translation lies at the same level and the former logic already
// found it. So the status of the transfer by the plan is a repair at the level of a component,
// without a promise of a new ability of the ordinary path.
//
// WHAT THIS FILE DOES NOT PROVE: the quality of translation, training on live data,
// time and memory; it also does not replace a run of the project's full test set.

namespace LlmFromScratch.Tests;

using TranslationDomain;

public sealed class TranslationCascadeTargetAdmissionLearningTests
{
    // A source for which the parser gives DIFFERENT full and shortened addresses:
    // a detailed signature is given to the English source by a name in code together with the word
    // "null". It is precisely the divergence of the addresses that creates the examination by levels.
    private const string Source = "ValidateToken null ExpiredSession";

    // Unusable targets: the first one is not translated at all, the second one is in English.
    private const string UntranslatedTarget = "ValidateToken null ExpiredSession";
    private const string EnglishTarget = "inspect the expired session";

    // A usable target: in Russian, without Latin letters, not a copy of the source.
    private const string RussianTarget = "проверь истёкшую сессию";

    // An ordinary source of the positive control and its learned translation.
    private const string PlainSource = "open file";
    private const string PlainTarget = "открой файл";

    // The usability check of a target for the direction English->Russian in exactly the
    // form in which the executor passes it after the change: the target is non-empty and
    // usable for the direction. Here it is expressed through the same observable
    // sign, the presence of Cyrillic and the absence of Latin letters.
    private static bool IsUsableRussianTarget(string _source, string target)
        => !string.IsNullOrWhiteSpace(target)
           && target.Any(ch => ch is >= 'Ѐ' and <= 'ӿ')
           && !target.Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    // ── Arm A: what must be preserved ──────────────────────────────────────

    // Not passing a check preserves the former behaviour: the most exact address
    // answers with its unusable targets, and the search ends on it. This
    // is the former logic, called by the same product code.
    [Fact]
    public void ArmA_WithoutPredicateTheDetailedAddressStillAnswersWithUnusableTargets()
    {
        // A memory where the right translation lies only at the shortened address.
        var store = BuildSplitAddressStore(out var keys);

        // A call without the new check: this is exactly how all the other consumers call.
        var found = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 5, Source);

        // An answer came, and it has only unusable targets.
        Assert.NotEmpty(found);
        Assert.All(found, pair => Assert.False(IsUsableRussianTarget(Source, pair.Target)));
        Assert.DoesNotContain(found, pair => pair.Target == RussianTarget);
    }

    // A check that admits everything changes nothing: so the filter itself
    // moves neither the order, nor the number of neighbours, nor the thresholds of the levels.
    [Fact]
    public void ArmA_PredicateThatAcceptsEverythingChangesNothing()
    {
        // One and the same memory for two calls.
        var store = BuildSplitAddressStore(out var keys);

        // Without a check and with a check that admits everything.
        var withoutPredicate = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 5, Source);
        var withAcceptAll = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source, candidatePredicate: (_, _) => true);

        // Both the number of entries and the entries themselves match, in the same order.
        Assert.Equal(withoutPredicate.Count, withAcceptAll.Count);
        for (var i = 0; i < withoutPredicate.Count; i++)
        {
            Assert.Equal(withoutPredicate[i].Source, withAcceptAll[i].Source);
            Assert.Equal(withoutPredicate[i].Target, withAcceptAll[i].Target);
        }
    }

    // The positive control of the product path: a learned usable pair
    // still answers through the executor's real entry.
    [Fact]
    public void ArmA_PositiveControlThroughExecutorStillAnswers()
    {
        // A memory with one ordinary learned pair under all three addresses.
        var store = new TranslationKnnStore();
        var tokenizer = new TranslationSemanticTokenizer();
        var plain = tokenizer.Tokenize(PlainSource, "en");
        store.AddPair(plain.Signature, PlainSource, PlainTarget);
        store.AddPair(plain.PrefixSignature, PlainSource, PlainTarget);
        store.AddPair(plain.StructureSignature, PlainSource, PlainTarget);

        // The real executor of the direction English->Russian.
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);

        // The request matches the learned source.
        var candidate = executor.Execute(tokenizer.Tokenize(PlainSource, "en"), "general");

        // The answer is the learned translation, and it came by the path of a memory search.
        Assert.Equal(PlainTarget, candidate.Text);
        Assert.Contains("knn", candidate.AdapterId, StringComparison.Ordinal);
    }

    // ── Arm B: the factor itself ────────────────────────────────────────────────

    // A level left empty after the filter lets the request through to the next level,
    // and the right translation comes from there.
    [Fact]
    public void ArmB_EmptiedDetailedAddressFallsThroughToThePrefixAddress()
    {
        // A memory where the right translation lies only at the shortened address.
        var store = BuildSplitAddressStore(out var keys);

        // The same call but with a usability check of the target.
        var found = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source, candidatePredicate: IsUsableRussianTarget);

        // Exactly the usable entry from the lower level came back.
        var selected = Assert.Single(found);
        Assert.Equal(RussianTarget, selected.Target);
    }

    // The worst edge: both upper addresses are unusable, the third level answers.
    [Fact]
    public void ArmB_WhenTwoAddressesAreUnusableTheStructureAddressAnswers()
    {
        // A memory where the usable entry lies at the part-of-speech address.
        var store = BuildWorstEdgeStore(out var keys);

        // A search with a usability check must reach the third level.
        var found = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source, candidatePredicate: IsUsableRussianTarget);

        // The usable entry is found.
        var selected = Assert.Single(found);
        Assert.Equal(RussianTarget, selected.Target);

        // Without the check the same call answers with the unusable targets of the upper level.
        var withoutPredicate = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 5, Source);
        Assert.NotEmpty(withoutPredicate);
        Assert.All(withoutPredicate, pair => Assert.False(IsUsableRussianTarget(Source, pair.Target)));
    }

    // An honest refusal is preserved: if there are no usable targets at any address,
    // the search returns an empty answer and not a foreign translation.
    [Fact]
    public void ArmB_AllAddressesUnusableStillRefuses()
    {
        // A memory where all three addresses contain only unusable targets.
        var store = new TranslationKnnStore();
        var keys = KeysOf(Source);
        foreach (var address in new[] { keys.Full, keys.Prefix, keys.Structure })
        {
            store.AddPair(address, Source, UntranslatedTarget);
            store.AddPair(address, Source, EnglishTarget);
        }

        // A search with a usability check.
        var found = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source, candidatePredicate: IsUsableRussianTarget);

        // A refusal: not a single entry.
        Assert.Empty(found);
    }

    // The product path as a whole: through the executor's real entry the problem
    // row now receives the learned Russian translation.
    [Fact]
    public void ArmB_ProblemRowThroughExecutorNowReturnsTheLearnedRussianTranslation()
    {
        // A memory where the right translation lies only at the shortened address.
        var store = BuildSplitAddressStore(out _);

        // The real executor of the direction English->Russian.
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);

        // The request is the very source whose translation is learned.
        var candidate = executor.Execute(new TranslationSemanticTokenizer().Tokenize(Source, "en"), "general");

        // What came is the learned Russian translation and neither a refusal nor a foreign language.
        Assert.Equal(RussianTarget, candidate.Text);
        Assert.Contains("knn", candidate.AdapterId, StringComparison.Ordinal);
    }

    // ── Arm C: sensitivity to a substitution of the logic ────────────────────────────

    // The same assertions of arm B on the same memory fail if the check is not
    // passed: this is the former logic, called by the product code. A copy of the
    // former implementation is not needed here.
    [Fact]
    public void ArmC_SameAssertionsFailWithoutThePredicateProvingMutationSensitivity()
    {
        // The same memory as in arm B.
        var store = BuildSplitAddressStore(out var keys);

        // The former behaviour: the check is not passed.
        var previous = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 5, Source);

        // The right translation is not in the answer: the assertion of arm B fails on it.
        Assert.NotEmpty(previous);
        Assert.DoesNotContain(previous, pair => pair.Target == RussianTarget);

        // While with the check it is there. One and the same call, one and the same memory.
        var repaired = store.FindNearestCascade(
            keys.Full, keys.Prefix, keys.Structure, 5, Source, candidatePredicate: IsUsableRussianTarget);
        Assert.Contains(repaired, pair => pair.Target == RussianTarget);
    }

    // ── Arm D: the boundary of the first transfer, closed by the assigned remainder ──────
    //
    // A HISTORICAL RECORD (the first transfer, preserved as a boundary that has been passed).
    // The first transfer deliberately put the usability filter AFTER the limit
    // on the number of neighbours and honestly fixed two consequences of this order: "a sixth
    // usable entry behind five unusable ones is not rescued" and "the filter never
    // raises a candidate to the place of the first one". Both consequences were real and
    // were named directly and not hidden.
    //
    // THE CURRENT CONTRACT. The assigned remainder moved the full admission BEFORE the limit
    // on the number of neighbours and BEFORE the decision to stop at a level. So the expectations of the two
    // checks below are turned over: now the first k are taken already from the usable
    // entries. This is a change of the CONTRACT by the assigned remainder and not a fitting
    // of the expectation to a defect of the product: the former result was precisely the defect, and
    // its former wording is preserved in the paragraph above.

    // A sixth usable entry standing behind five unusable ones at one address
    // is now reachable: the usability is asked about before the limit on the number of neighbours.
    [Fact]
    public void ArmD_SixthUsableEntryBehindFiveUnusableOnesIsNowReached()
    {
        // One address: five unusable targets, then a usable one.
        var store = new TranslationKnnStore();
        var keys = KeysOf(Source);
        for (var i = 1; i <= 5; i++)
            store.AddPair(keys.Full, Source, $"unusable target {i}");
        store.AddPair(keys.Full, Source, RussianTarget);

        // The more general addresses are empty: the detailed address itself answers or nobody does.
        var found = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 5, Source,
            candidatePredicate: IsUsableRussianTarget);

        // An answer came, and it is precisely the usable sixth entry.
        Assert.Equal(RussianTarget, Assert.Single(found).Target);
    }

    // The admission stands BEFORE the limit on the number of neighbours: with a limit of one neighbour
    // the only place goes to the usable entry and not to the first one in order.
    [Fact]
    public void ArmD_AdmissionRunsBeforeTheNeighbourCapSoOneSlotGoesToTheUsablePair()
    {
        // One address: first an unusable target, then a usable one.
        var store = new TranslationKnnStore();
        var keys = KeysOf(Source);
        store.AddPair(keys.Full, Source, EnglishTarget);
        store.AddPair(keys.Full, Source, RussianTarget);

        // The limit of one neighbour is applied already to the usable entries.
        var found = store.FindNearestCascade(
            keys.Full, "ABSENT|PREFIX", "ABSENT|STRUCTURE", 1, Source,
            candidatePredicate: IsUsableRussianTarget);

        // The place is taken by the usable candidate: the order of the check is fixed.
        Assert.Equal(RussianTarget, Assert.Single(found).Target);
    }

    // ── Building the memory ─────────────────────────────────────────────────────

    // The three addresses of one text, computed by the product's real parser.
    private static (string Full, string Prefix, string Structure) KeysOf(string text)
    {
        // The source is English, as the product passes it.
        var tokens = new TranslationSemanticTokenizer().Tokenize(text, "en");

        // The full, the shortened and the part-of-speech addresses.
        return (tokens.Signature, tokens.PrefixSignature, tokens.StructureSignature);
    }

    // A memory that repeats the problem row of the experiment: only unusable targets
    // lie at the full address, while the right translation of the same source lies at the shortened one.
    // This happens when the semantic signature declared by the lesson diverges from
    // the parser's signature of the same source.
    private static TranslationKnnStore BuildSplitAddressStore(
        out (string Full, string Prefix, string Structure) keys)
    {
        // The addresses are computed by the real parser.
        keys = KeysOf(Source);

        // The full and the shortened addresses must differ, otherwise there will be no examination by
        // levels and the check will lose its meaning.
        Assert.NotEqual(keys.Full, keys.Prefix);

        // A real product store.
        var store = new TranslationKnnStore();

        // The full address: only unusable targets, in the order of addition.
        store.AddPair(keys.Full, Source, UntranslatedTarget);
        store.AddPair(keys.Full, Source, EnglishTarget);

        // The shortened address: the right translation of the same source.
        store.AddPair(keys.Prefix, Source, RussianTarget);

        // The ready memory of the problem row.
        return store;
    }

    // The memory of the worst edge: unusable targets at the full and the shortened addresses,
    // the right translation only at the part-of-speech one.
    private static TranslationKnnStore BuildWorstEdgeStore(
        out (string Full, string Prefix, string Structure) keys)
    {
        // The addresses are computed by the real parser.
        keys = KeysOf(Source);

        // All three addresses must differ for this arm.
        Assert.NotEqual(keys.Full, keys.Prefix);
        Assert.NotEqual(keys.Prefix, keys.Structure);

        // A real product store.
        var store = new TranslationKnnStore();

        // The two upper addresses are unusable.
        store.AddPair(keys.Full, Source, UntranslatedTarget);
        store.AddPair(keys.Prefix, Source, EnglishTarget);

        // The usable entry lies at the third level.
        store.AddPair(keys.Structure, Source, RussianTarget);

        // The ready memory of the worst edge.
        return store;
    }
}
