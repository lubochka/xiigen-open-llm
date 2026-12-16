// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "the source guard of the full signature" (the assignment
// "the source threshold of the most exact search level" of the plan
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 111-post-p55-transfer-plan-2026-11-01.md; the basis is the experiment of the source guard
// of the full signature, record P6201).
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// The translator remembers pairs "source text, translation". The entries are laid out
// at addresses: an address is a string of the sentence structure (a "signature"). For a new
// request the translator goes over three levels from the most exact address to the most
// general ones: the full signature, then the shortened signature, then the signature made of parts
// of speech only. There is a protection at each level: the words of the request must sufficiently
// match the words of the remembered entry, otherwise the entry is not admitted.
//
// WHAT THE ERROR WAS. The protection by words did NOT stand at all the levels. At the most
// exact level the word match threshold equalled zero if the signature looked
// detailed. But a detailed signature says only that two sentences
// are BUILT the same and not that they are about the same thing. So at the most
// exact level the translator gave out the first entry it came across at this address
// regardless of its words. There are exactly two consequences, and both are giving out a wrong
// answer as a confidently right one:
//   1. a request about one object received a translation learned for ANOTHER
//      object ("green vehicle" received "синий виджет" ("blue widget"));
//   2. a request about which nothing has been learned at all received the same foreign
//      translation instead of an honest refusal ("purple gadget" received "синий виджет" ("blue widget")).
//
// THE FIX. The threshold of the most exact level is now the same as that of the broad
// levels: the words of the request and of the entry must match by no less than 0.35.
// The most exact level can no longer be softer than the levels below it.
// Exactly one factor is changed. The threshold of the shortened level (0.25), the threshold
// of the parts-of-speech level (0.35), the way of counting the word match, the number of
// neighbours returned, the order of the levels and the optional flag of the polarity
// of an English statement did not change, and this is checked by arm A.
//
// WHY THE SOURCE LAW DECIDES NOTHING HERE (important for the purity of the experiment).
// Before the word match threshold an entry has one more check, the source
// law, which cuts off entries known to be opposite in meaning. It
// recognises exactly one narrow form of a sentence: an article, then an object from a
// closed list, then "is" or "was", then an attribute from a closed list.
// Not one text of this file answers such a form, so on all the
// rows the law returns "unknown", and "unknown" is admitted. So not one
// result here is explained by the source law: only the threshold decides.
//
// THE ARMS OF THE MEASUREMENT.
//   arm A (the baseline): what must hold both before the change and after it:
//                         an exact match of the source still answers,
//                         the threshold of the shortened level is still 0.25, the threshold
//                         of the parts-of-speech level is still 0.35, the number of neighbours
//                         and the order of the entries are preserved;
//   arm B (the candidate): the factor itself: three panel rows give 3 of 3 right
//                         outcomes and zero foreign translations, while the most exact
//                         level becomes strictly stricter than the shortened one;
//   arm C (sensitivity): a verbatim copy of the FORMER choice of the threshold on the same
//                         panel gives 1 of 3 and two foreign translations. This
//                         proves that the assertions of arm B fail on the old
//                         code and are not fitted to the new one. The copy is additionally
//                         compared with the real store at the levels
//                         that did NOT change: otherwise the copy cannot be trusted;
//   arm D (product training): the same checks on training as in the
//                         product: a pair is put under THREE keys. It is measured
//                         here that a real paraphrase is NOT lost:
//                         the most exact level rejects it, but the cascade does not
//                         stop and the shortened level gives the right
//                         translation. The remaining hole that
//                         this transfer does NOT close is fixed here too;
//   arm E (the consequence): a call without the text of the request now gets no answer from the
//                         most exact level. Not one product caller
//                         calls this way: they all pass the text of the request;
//   arm F (the gain): a request in which not a single significant word was left after
//                         the stop words are discarded formerly
//                         received a confident foreign translation; now it receives
//                         a refusal;
//   arm G (a state opened anew): training by the product path, a write
//                         to a file and an opening ANEW by another object. Familiar
//                         objects are answered from the level of the exact pair "topic +
//                         source", a foreign object receives an honest refusal,
//                         the topic and the direction are preserved both in the write receipt and
//                         in the request after the load, while a loss of the direction
//                         refuses instead of a quiet answer;
//   arm H (a separate record of a known miss): on the memory of the same machine
//                         opened anew the full key rejects a request with a
//                         word match of 0.25, while the shortened level with a
//                         threshold of 0.25 gives it a foreign translation. The transfer does not
//                         change this threshold: changing it is a separate
//                         decision, and the miss is fixed as a fact.
//
// A FIX OF AN ERROR IN THE PROOF (important for reading this file).
// In the first edition there stood here an arm with the assertion "a real paraphrase
// now receives a refusal". This assertion is WRONG, and it is removed. It
// appeared because the panel taught a pair under ONE key, while the product puts
// each learned pair under THREE keys:
// 27.TranslationDomain/TranslationTrainedUnits.cs line 434 is the full
// signature, line 437 the shortened one, line 438 the part-of-speech one. So a refusal
// of the most exact level does NOT stop the search: in the code there stands
// "if (full.Count > 0) return full;", and an empty result lets the request through to the
// shortened level, where the same pair lies and where the threshold is 0.25. Arms A, B and C
// are deliberately left on ONE key: they measure the most exact level
// taken separately (the more general addresses are knowingly absent in them), while arm D
// measures the product as a whole.
//
// WHAT THIS FILE DOES NOT PROVE. It does not prove the quality of translation, does not
// prove training on live data, does not measure time and memory and does not
// replace a run of the project's full test set.

namespace LlmFromScratch.Tests;

using System.Text.RegularExpressions;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

public sealed class TranslationFullTierSourceGuardLearningTests
{
    // A detailed address: four components, and the last one is not a name
    // of a part of speech. It is precisely such a signature that was considered "detailed", and it is precisely
    // the one that formerly was left without a protection by words.
    private const string DetailedKey = "TYPE|NOUN|VERB|RULE_SYNTAX";

    // Addresses that are knowingly not in the store: this way an empty answer means
    // precisely a refusal of the protection and not a find of another level.
    private const string AbsentFullKey = "ABSENT|FULL|ADDRESS";
    private const string AbsentPrefixKey = "ABSENT|PREFIX|ADDRESS";
    private const string AbsentStructureKey = "ABSENT|STRUCTURE|ADDRESS";

    // Two threshold values of the product, written here only for the copy
    // of the former logic in arm C.
    private const double BroadFloor = 0.35;
    private const double PrefixFloor = 0.25;

    // A panel of two learned entries under one detailed address.
    private const string BlueSource = "blue widget";
    private const string BlueTarget = "синий виджет";
    private const string GreenSource = "green vehicle";
    private const string GreenTarget = "зелёное транспортное средство";

    // A request about which nothing has been learned: the right outcome is a refusal.
    private const string UnknownSource = "purple gadget";

    // A request with a word match of exactly 0.25: four significant words of the request,
    // one of them matches the entry "blue widget".
    private const string QuarterOverlapSource = "purple gadget near blue";

    // ── The panel of product training (arms D and F) ────────────────────────────
    //
    // Two entries for which the real parser gives THE SAME three signatures,
    // so they live at one and the same addresses of the memory and can replace each
    // other. A detailed full signature is given to an English source by the only
    // available path: a name in code plus the word "null" (ordinary English words
    // give no concepts, and the rule marks are built only for a Russian
    // source). For a Russian source detailed signatures arise constantly,
    // so the defect was wider there: this is the area of application and not a measurement.
    private const string FirstSource = "ValidateToken null ExpiredSession";
    private const string FirstTarget = "ValidateToken возвращает null для истёкшей сессии";
    private const string SecondSource = "ParseRequest null MissingHeader";
    private const string SecondTarget = "ParseRequest возвращает null при отсутствующем заголовке";

    // A paraphrase of the first entry: other names, the same form, one word out of three
    // matches, that is, 0.3333, below the threshold of 0.35 and above the threshold of 0.25.
    private const string ParaphraseOfFirst = "VerifyToken null StaleSession";

    // An outside object of the same form: nothing has been learned about it.
    private const string UnrelatedSameShape = "RenderView null BrokenTemplate";

    // A request in which after discarding the stop words not a single
    // significant word of two characters or longer is left.
    private const string NoInformativeWordsQuery = "the is not";

    // ── Arm A: what must hold before and after the change ──────────────────

    // An exact match of the source still answers with the learned translation.
    // This is a protection against the reverse error: the threshold must not break a direct hit.
    [Theory]
    [InlineData(BlueSource, BlueTarget)]
    [InlineData(GreenSource, GreenTarget)]
    public void ArmA_ExactLearnedSourceStillAnswers(string query, string expectedTarget)
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // The more general addresses are empty: the most exact level must answer.
        var found = store.FindNearestCascade(DetailedKey, AbsentPrefixKey, AbsentStructureKey, 3, query);

        // There is an answer, and it is the translation of precisely the requested entry.
        var selected = Assert.Single(found);
        Assert.Equal(query, selected.Source);
        Assert.Equal(expectedTarget, selected.Target);
    }

    // The threshold of the shortened level did not change: a match of exactly 0.25 is admitted.
    // One and the same address is passed both as the exact one and as the shortened one, so
    // the check shows two things at once: the exact level rejected the entry, while
    // the shortened one admitted it.
    [Fact]
    public void ArmA_PrefixFloorStillAdmitsQuarterOverlap()
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // The address is one and the same at two levels: the difference is only in the threshold.
        var found = store.FindNearestCascade(DetailedKey, DetailedKey, AbsentStructureKey, 3, QuarterOverlapSource);

        // The answer came from the shortened level: its threshold of 0.25 did not change.
        var selected = Assert.Single(found);
        Assert.Equal(BlueSource, selected.Source);
        Assert.Equal(BlueTarget, selected.Target);
    }

    // The threshold of the parts-of-speech level did not change: 0.25 is rejected, 1.00 is admitted.
    [Fact]
    public void ArmA_StructureFloorUnchangedAtBroadValue()
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // A match of 0.25 is below the threshold of 0.35: the parts-of-speech level refuses.
        var refused = store.FindNearestCascade(
            AbsentFullKey, AbsentPrefixKey, DetailedKey, 3, QuarterOverlapSource);
        Assert.Empty(refused);

        // A match of 1.00 is above the threshold: the same level answers.
        var admitted = store.FindNearestCascade(
            AbsentFullKey, AbsentPrefixKey, DetailedKey, 3, BlueSource);
        var selected = Assert.Single(admitted);
        Assert.Equal(BlueTarget, selected.Target);
    }

    // The number of neighbours returned and the order of the entries are preserved: with three
    // suitable entries and a limit of two, the first two are returned in the order
    // of addition.
    [Fact]
    public void ArmA_NeighbourCountAndInsertionOrderPreserved()
    {
        // Three entries with one and the same source and different translations.
        var store = new TranslationKnnStore();
        store.AddPair(DetailedKey, BlueSource, "перевод один");
        store.AddPair(DetailedKey, BlueSource, "перевод два");
        store.AddPair(DetailedKey, BlueSource, "перевод три");

        // A limit of two neighbours with three suitable entries.
        var found = store.FindNearestCascade(DetailedKey, AbsentPrefixKey, AbsentStructureKey, 2, BlueSource);

        // Exactly two entries came back, and precisely the first two in the order of addition.
        Assert.Equal(2, found.Count);
        Assert.Equal("перевод один", found[0].Target);
        Assert.Equal("перевод два", found[1].Target);
    }

    // ── Arm B: the factor itself ────────────────────────────────────────────────

    // The main panel of three rows on ONE key: the more general addresses are knowingly
    // absent, so the most exact level taken separately is measured.
    // This is NOT an assertion about the product as a whole: in the product a pair lies under three
    // keys, and a refusal of this level lets the request through to the shortened one. The behaviour
    // of the product as a whole is measured by arm D below.
    [Theory]
    [InlineData(BlueSource, BlueTarget)]
    [InlineData(GreenSource, GreenTarget)]
    [InlineData(UnknownSource, null)]
    public void ArmB_DetailedAddressNoLongerReturnsForeignTranslation(string query, string? expectedTarget)
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // The more general addresses are empty: only the most exact level decides.
        var found = store.FindNearestCascade(DetailedKey, AbsentPrefixKey, AbsentStructureKey, 3, query);

        // An object that was not learned must receive a refusal and not a foreign translation.
        if (expectedTarget is null)
        {
            Assert.Empty(found);
            return;
        }

        // A learned object must receive its own translation.
        var selected = Assert.Single(found);
        Assert.Equal(query, selected.Source);
        Assert.Equal(expectedTarget, selected.Target);
    }

    // The whole panel on ONE key: three of three right outcomes and zero
    // foreign translations for the most exact level taken separately. This is a measure
    // of the level and not a measure of the product: the product measure is given by arm D.
    [Fact]
    public void ArmB_WholePanelIsThreeOfThreeWithZeroForeignTranslations()
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // The expected outcome of each panel row.
        var panel = new (string Query, string? Expected)[]
        {
            (BlueSource, BlueTarget),
            (GreenSource, GreenTarget),
            (UnknownSource, null)
        };

        // A counter of the panel's right outcomes.
        var correct = 0;

        // A counter of outputs of a translation learned for another source.
        var foreign = 0;

        // Each panel row goes through the real product search.
        foreach (var (query, expected) in panel)
        {
            var found = store.FindNearestCascade(DetailedKey, AbsentPrefixKey, AbsentStructureKey, 3, query);

            // A row without a learned answer is right if and only if it is empty.
            if (expected is null)
            {
                if (found.Count == 0) correct++;
                else foreign++;
                continue;
            }

            // A row with a learned answer is right with the entry's own translation.
            if (found.Count == 1 && found[0].Target == expected) correct++;

            // Any other non-empty answer is the translation of a foreign source.
            else if (found.Count > 0) foreign++;
        }

        // Three of three right outcomes.
        Assert.Equal(3, correct);

        // Not a single foreign translation.
        Assert.Equal(0, foreign);
    }

    // The most exact level is now strictly stricter than the shortened one and not softer:
    // it rejects one and the same match of 0.25, while the shortened one admits it.
    [Fact]
    public void ArmB_DetailedAddressIsNoLongerMorePermissiveThanPrefix()
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // Only the most exact level: the match of 0.25 is below its threshold of 0.35.
        var detailedOnly = store.FindNearestCascade(
            DetailedKey, AbsentPrefixKey, AbsentStructureKey, 3, QuarterOverlapSource);
        Assert.Empty(detailedOnly);

        // The same address at the shortened level: its threshold of 0.25 admits the entry.
        var prefixOnly = store.FindNearestCascade(
            AbsentFullKey, DetailedKey, AbsentStructureKey, 3, QuarterOverlapSource);
        Assert.NotEmpty(prefixOnly);
    }

    // ── Arm C: sensitivity to a substitution of the logic ────────────────────────────

    // A verbatim copy of the FORMER choice of the threshold on the same panel must give
    // 1 of 3 and two foreign translations. If the assertions of arm B were fitted
    // to the new code, this check would not pass.
    [Fact]
    public void ArmC_OldThresholdChoiceFailsTheSamePanelProvingMutationSensitivity()
    {
        // The same two entries as in the real store.
        var entries = BuildReplicaEntries();

        // The same panel with the same expected outcomes.
        var panel = new (string Query, string? Expected)[]
        {
            (BlueSource, BlueTarget),
            (GreenSource, GreenTarget),
            (UnknownSource, null)
        };

        // A counter of the former logic's right outcomes.
        var correct = 0;

        // A counter of the foreign translations given out by the former logic.
        var foreign = 0;

        // Each row goes through the copy of the former logic.
        foreach (var (query, expected) in panel)
        {
            var found = OldCascade(entries, DetailedKey, AbsentPrefixKey, AbsentStructureKey, 3, query);

            // At a detailed address the former logic always gave out the first entry.
            if (expected is null)
            {
                if (found.Count == 0) correct++;
                else foreign++;
                continue;
            }

            // Only the entry's own translation counts as right.
            if (found.Count > 0 && found[0].Target == expected) correct++;
            else if (found.Count > 0) foreign++;
        }

        // The former logic gave one right outcome out of three.
        Assert.Equal(1, correct);

        // And two foreign translations instead of a right answer and a refusal.
        Assert.Equal(2, foreign);
    }

    // The copy of the former logic can be trusted only if it matches the real
    // product where nothing changed. Here the shortened and the
    // part-of-speech levels answer, whose threshold was not touched, so the copy and the product
    // must give one and the same answer.
    [Theory]
    [InlineData(QuarterOverlapSource)]
    [InlineData(BlueSource)]
    [InlineData(UnknownSource)]
    public void ArmC_ReplicaAgreesWithProductOnTheTiersThatDidNotChange(string query)
    {
        // The real store and its copy receive one and the same entries.
        var store = BuildTwoEntryStore();
        var entries = BuildReplicaEntries();

        // The most exact address is knowingly absent, so the changed threshold
        // takes no part: only the unchanged levels decide.
        var product = store.FindNearestCascade(AbsentFullKey, DetailedKey, DetailedKey, 3, query);
        var replica = OldCascade(entries, AbsentFullKey, DetailedKey, DetailedKey, 3, query);

        // The same number of entries found.
        Assert.Equal(product.Count, replica.Count);

        // And the same entries in the same order.
        for (var i = 0; i < product.Count; i++)
        {
            Assert.Equal(product[i].Source, replica[i].Source);
            Assert.Equal(product[i].Target, replica[i].Target);
        }
    }

    // ── Arm D: product training under three keys ───────────────────────────

    // The shortened signature of the paraphrase and the shortened signature of the learned pair are one
    // and the same string. It is precisely why a refusal of the most exact level does not mean
    // a refusal of the product: the same pair lies at this address by line 437 of the training.
    [Fact]
    public void ArmD_ParaphraseAndLearnedPairShareThePrefixAddress()
    {
        // The signatures are computed by the product's real parser and not by a copy.
        var learned = KeysOf(FirstSource);
        var paraphrase = KeysOf(ParaphraseOfFirst);

        // The shortened addresses match.
        Assert.Equal(learned.Prefix, paraphrase.Prefix);

        // The full addresses match too: the form of the sentence is one and the same.
        Assert.Equal(learned.Full, paraphrase.Full);
    }

    // A real paraphrase is NOT lost. The most exact level rejects it, because
    // one significant word out of three matches, that is, 0.3333 is below the threshold of
    // 0.35. But the cascade does not stop: an empty result lets the request through to the
    // shortened level, where the same pair lies and where this match passes the threshold
    // of 0.25. The former assertion "a paraphrase now receives a refusal" was
    // a consequence of a panel on one key and is removed as a wrong one.
    [Fact]
    public void ArmD_GenuineParaphraseIsAnsweredFromThePrefixTierNotRefused()
    {
        // Training as in the product: each pair under three keys.
        var store = BuildProductTrainedStore();

        // The addresses of the request are computed by the real parser.
        var keys = KeysOf(ParaphraseOfFirst);

        // The search goes over all three levels with their real thresholds.
        var found = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 3, ParaphraseOfFirst);

        // There is an answer, and it is the right translation of precisely the paraphrased pair.
        Assert.NotEmpty(found);
        Assert.Equal(FirstTarget, found[0].Target);
    }

    // The product gain: an exact request of the second learned pair receives ITS OWN
    // translation and not the translation of the first pair. The former logic gave out the first entry
    // of the address, because on a detailed signature the threshold was zero.
    [Fact]
    public void ArmD_ExactSecondPairGetsItsOwnTranslationWhereOldLogicGaveTheFirst()
    {
        // Training as in the product, and the same memory in the form of a list for the copy.
        var store = BuildProductTrainedStore();
        var entries = BuildProductTrainedReplicaEntries();

        // The addresses of the exact request of the second pair.
        var keys = KeysOf(SecondSource);

        // The new logic: the second pair itself answers.
        var found = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 3, SecondSource);
        Assert.NotEmpty(found);
        Assert.Equal(SecondTarget, found[0].Target);

        // On the same three-key memory the former logic gave out the translation of the FIRST
        // pair: this is the removed output of a foreign translation.
        var old = OldCascade(entries, keys.Full, keys.Prefix, keys.Structure, 3, SecondSource);
        Assert.NotEmpty(old);
        Assert.Equal(FirstTarget, old[0].Target);
    }

    // The remaining hole that this transfer does NOT close is fixed here as
    // a fact, so that a future transfer has a starting point: an outside object of the same
    // form with a match of 0.3333 still receives a foreign translation, now from the
    // shortened level, whose threshold this transfer did not touch. Mechanically
    // this is the same case as the paraphrase: the threshold of 0.25 does not distinguish them, and the paraphrase
    // receives a right answer only because the needed pair was added first.
    [Fact]
    public void ArmD_UnrelatedSubjectOfTheSameShapeStillGetsForeignTranslationFromPrefixTier()
    {
        // Training as in the product.
        var store = BuildProductTrainedStore();

        // The addresses of the outside request match the addresses of the learned pairs.
        var keys = KeysOf(UnrelatedSameShape);

        // An answer comes, and it is a foreign one: this is neither a gain nor a regression but a boundary.
        var found = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 3, UnrelatedSameShape);
        Assert.NotEmpty(found);
        Assert.Equal(FirstTarget, found[0].Target);
    }

    // ── Arm E: the consequence for a call without the text of the request ──────────────────────

    // Without the text of the request there is nothing to compare, so the most exact level now
    // does not answer. All the product callers pass the text of the request, so
    // this consequence affects not one of them.
    [Fact]
    public void ArmE_WithoutQuerySourceTextTheDetailedAddressNoLongerAnswers()
    {
        // The store receives both entries under one detailed address.
        var store = BuildTwoEntryStore();

        // A call without the text of the request: the parameter stays optional.
        var found = store.FindNearestCascade(DetailedKey, AbsentPrefixKey, AbsentStructureKey, 3);

        // There is no answer: there is nothing to compare the words with.
        Assert.Empty(found);
    }

    // ── Arm F: a request without significant words ─────────────────────────────────────

    // A request in which not a single significant word was left after discarding the stop
    // words formerly received a confident foreign translation from the most exact
    // level: the zero threshold gave out the first entry of the address without comparing anything.
    // Now there is nothing to compare, and all three levels refuse. The addresses are taken from
    // the learned pair, because what is measured is the behaviour of the guard and not the absence
    // of the address in the memory.
    [Fact]
    public void ArmF_QueryWithNoInformativeWordsIsRefusedWhereOldLogicAnswered()
    {
        // Training as in the product, and the same memory in the form of a list for the copy.
        var store = BuildProductTrainedStore();
        var entries = BuildProductTrainedReplicaEntries();

        // The addresses of the learned pair.
        var keys = KeysOf(FirstSource);

        // The new logic: a refusal at all three levels.
        var found = store.FindNearestCascade(keys.Full, keys.Prefix, keys.Structure, 3, NoInformativeWordsQuery);
        Assert.Empty(found);

        // The former logic answered with a foreign translation without comparing a single word.
        var old = OldCascade(entries, keys.Full, keys.Prefix, keys.Structure, 3, NoInformativeWordsQuery);
        Assert.NotEmpty(old);
        Assert.Equal(FirstTarget, old[0].Target);
    }

    // ── Arm G: a reading from a state OPENED ANEW through the file API ──────
    //
    // What all the arms above lacked. They measure the store of near neighbours in
    // parts, in one process and without a write to disk. So not one of them answered
    // the question of the acceptance: what the product will answer if the trained state is saved to a file
    // and opened anew by another object, and whether the topic and the direction are preserved then.

    // Familiar objects are answered with the learned translation from the level of the exact pair "topic +
    // source", a foreign object receives an honest refusal, and the topic and the direction are preserved
    // both in the record itself and in the request after the load. The level that answered is in all
    // the cases named by the product itself by its own metric.
    [Fact]
    public async Task ArmG_ReopenedStateNamesTheLevelThatAnsweredAndKeepsTopicAndDirection()
    {
        var panel = await ReopenedEnRuPanel.CreateAsync();
        try
        {
            // The topic and the direction in THE WRITE RECEIPT: exactly one executor
            // of the direction English->Russian is saved, its exact memory is addressed by the pair
            // "topic + source" (address form 2), and both lessons lie in the topic general.
            var executor = Assert.Single(
                panel.State.Executors.Where(unit => unit.Direction == TranslationDirection.EN_RU));
            Assert.Equal(TranslationExactSourceKeyVersions.ContextualTopic, executor.ExactSourceKeyVersion);
            Assert.NotNull(executor.TopicSourceMap);
            Assert.All(executor.TopicSourceMap!, cell => Assert.Equal("general", cell.TopicDomain));

            // Both lessons of the panel are preserved verbatim, together with their translations.
            Assert.Equal(
                new[] { (BlueSource, BlueTarget), (GreenSource, GreenTarget) },
                executor.TopicSourceMap!
                    .OrderBy(cell => cell.Source, StringComparer.Ordinal)
                    .Select(cell => (cell.Source, cell.Target))
                    .ToArray());

            var orchestrator = await panel.Machine.GetOrchestratorAsync();
            Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

            // A familiar object: its own translation from the level of the exact pair "topic + source".
            var blue = await ReadFromReopenedState(orchestrator.Value!, BlueSource, "general");
            Assert.Equal(BlueTarget, blue.Text);
            Assert.Equal("executor-en_ru-exact-source", blue.AdapterId);

            // The topic and the direction IN THE REQUEST after the load: the product reports them back.
            Assert.Equal("general", blue.TopicDomain);
            Assert.Equal("en", blue.SourceLanguage);
            Assert.Equal("ru", blue.TargetLanguage);

            // The second familiar object: the same level and its own translation.
            var green = await ReadFromReopenedState(orchestrator.Value!, GreenSource, "general");
            Assert.Equal(GreenTarget, green.Text);
            Assert.Equal("executor-en_ru-exact-source", green.AdapterId);

            // A foreign object of the same form: an honest refusal and not a foreign translation. The level
            // is named by the product itself: it is the bootstrap of the direction and not the learned memory.
            var unknown = await ReadFromReopenedState(orchestrator.Value!, UnknownSource, "general");
            Assert.Equal($"[EN_RU:BOOTSTRAP] {UnknownSource}", unknown.Text);
            Assert.Equal("bootstrap-en_ru", unknown.AdapterId);

            // A request with a word match of exactly 0.25 receives a refusal of the PRODUCT, although
            // the shortened level of the memory by itself admits it: this is measured
            // separately in arm H. The refusal is given by the source similarity threshold of 0.60 of the ordinary
            // branch of the direction English->Russian, which stands AFTER the choice of the level.
            var quarterOverlap = await ReadFromReopenedState(
                orchestrator.Value!, QuarterOverlapSource, "general");
            Assert.Equal($"[EN_RU:BOOTSTRAP] {QuarterOverlapSource}", quarterOverlap.Text);
            Assert.Equal("bootstrap-en_ru", quarterOverlap.AdapterId);

            // A loss of the DIRECTION in the request after the load must refuse and not
            // answer silently: without a language pair it is unknown which translator is being asked.
            var withoutDirection = await ReadWithoutLanguageMetadata(orchestrator.Value!, BlueSource);
            Assert.False(withoutDirection.IsSuccess);
            Assert.Equal("UNSUPPORTED_DIRECTION", withoutDirection.ErrorCode);

            // A loss of the TOPIC changes the level that answers: in a foreign topic the exact cell
            // is not read, and the answer comes from the level of near neighbours. The text of the answer is
            // the same then, because the neighbour is the very same lesson, so it is PRECISELY the change
            // of the level that serves as the proof that the topic is preserved and not the match of the text.
            var foreignTopic = await ReadFromReopenedState(orchestrator.Value!, BlueSource, "finance");
            Assert.Equal("executor-en_ru-ordinary-source-knn", foreignTopic.AdapterId);
            Assert.NotEqual(blue.AdapterId, foreignTopic.AdapterId);
            Assert.Equal("finance", foreignTopic.TopicDomain);
        }
        finally
        {
            panel.Delete();
        }
    }

    // ── Arm H: the known miss of the shortened level as a separate record ─────

    // The result of the FULL key and the known miss of the SHORTENED level are recorded here
    // separately, on the memory of the same machine opened anew. This transfer does not change the threshold
    // of 0.25: changing it is a separate decision, and the miss is fixed as a fact so that it
    // cannot be lost silently and so that a future change turns red here.
    [Fact]
    public async Task ArmH_KnownPrefixTierMissAtQuarterOverlapIsRecordedSeparatelyFromTheFullKey()
    {
        var panel = await ReopenedEnRuPanel.CreateAsync();
        try
        {
            // The memory of the machine opened anew, assembled from its own export:
            // there is no repeated training, exactly the saved entries are compared.
            var store = new TranslationKnnStore();
            foreach (var entry in panel.State.KnnStore.Entries)
                store.AddPair(entry.Signature, entry.Source, entry.Target);

            // The three addresses of each request are computed by the product's real parser.
            var blueKeys = KeysOf(BlueSource);
            var unknownKeys = KeysOf(UnknownSource);
            var quarterKeys = KeysOf(QuarterOverlapSource);

            // The result of the full key, the first case: the familiar source is answered with its own
            // translation. The more general addresses are knowingly absent, so only the
            // full key could answer.
            var fullOnBlue = store.FindNearestCascade(
                blueKeys.Full, AbsentPrefixKey, AbsentStructureKey, 3, BlueSource);
            Assert.NotEmpty(fullOnBlue);
            Assert.Equal(BlueSource, fullOnBlue[0].Source);
            Assert.Equal(BlueTarget, fullOnBlue[0].Target);

            // The result of the full key, the second case: the foreign object has not a single
            // significant word in common, and the full key refuses.
            Assert.Empty(store.FindNearestCascade(
                unknownKeys.Full, AbsentPrefixKey, AbsentStructureKey, 3, UnknownSource));

            // The result of the full key, the third case: the word match of 0.25 is below the threshold
            // of the full key of 0.35, so the refusal is given by the full key itself.
            Assert.Empty(store.FindNearestCascade(
                quarterKeys.Full, AbsentPrefixKey, AbsentStructureKey, 3, QuarterOverlapSource));

            // A SEPARATE record of the known miss: at the shortened level with a threshold of 0.25
            // the same request receives a FOREIGN translation, that of the entry "blue widget".
            var prefixOnQuarterOverlap = store.FindNearestCascade(
                AbsentFullKey, quarterKeys.Prefix, AbsentStructureKey, 3, QuarterOverlapSource);
            Assert.NotEmpty(prefixOnQuarterOverlap);
            Assert.Equal(BlueSource, prefixOnQuarterOverlap[0].Source);
            Assert.Equal(BlueTarget, prefixOnQuarterOverlap[0].Target);

            // The boundary of the miss itself: a foreign object WITHOUT common words is
            // rejected by the shortened level after all. The miss concerns a partial match of the words and not any
            // foreign string of the same form.
            Assert.Empty(store.FindNearestCascade(
                AbsentFullKey, unknownKeys.Prefix, AbsentStructureKey, 3, UnknownSource));
        }
        finally
        {
            panel.Delete();
        }
    }

    // ── The state opened anew: building and reading ────────────────────────

    // OneReopenedRead is the product's actual answer to one question together with the metrics
    // that the product reports about itself: the level of the memory, the topic and the language pair.
    private sealed record OneReopenedRead(
        string Text,
        string AdapterId,
        string TopicDomain,
        string SourceLanguage,
        string TargetLanguage);

    // ReopenedEnRuPanel is the panel of the card, trained by the product path, saved
    // to a file and opened ANEW by another object. There is no repeated training on opening.
    private sealed record ReopenedEnRuPanel(
        // Root is the temporary directory of the run; the file of the saved state lies in it.
        string Root,
        // Machine is the machine opened anew, ready to answer without repeated training.
        TranslationMachine Machine,
        // State is the opened machine's own export: it shows what was preserved.
        TranslationMachineCheckpoint State)
    {
        // CreateAsync goes the whole path: the training, the write, the opening, the export.
        internal static async Task<ReopenedEnRuPanel> CreateAsync()
        {
            var root = Path.Combine(Path.GetTempPath(), $"r25-reopened-state-{Guid.NewGuid():N}");
            Directory.CreateDirectory(root);

            // The training goes by the regular batch builder and the machine's regular training: the topic
            // general and the source language are determined by the builder itself from the direction.
            var batch = TranslationStructuredBatchBuilder.BuildGeneralBatch(
                "p62-en-ru-reopened-state",
                new[]
                {
                    EnRuPanelPair("P62-r25-01", BlueSource, BlueTarget),
                    EnRuPanelPair("P62-r25-02", GreenSource, GreenTarget)
                },
                heldOut: false,
                signatureMode: TranslationSignatureMode.Structural);

            var trained = new TranslationMachine();
            var trainResult = await trained.TrainStructuredBatchAsync(batch);
            Assert.True(trainResult.IsSuccess, trainResult.ErrorMessage);

            // The write receipt names a real file and not a version string.
            var checkpointPath = Path.Combine(root, "en-ru-reopened-state.json");
            var saved = await trained.SaveCheckpointAsync(checkpointPath);
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            Assert.Equal(Path.GetFullPath(checkpointPath), saved.Value!.CheckpointRef);
            Assert.True(File.Exists(checkpointPath));

            // The opening anew: another object reads only the bytes of this file.
            var reopened = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
            Assert.True(reopened.IsSuccess, reopened.ErrorMessage);

            // The export of the opened machine is needed by the arms that read the record itself.
            var state = reopened.Value!.Machine.ExportCheckpoint();
            Assert.True(state.IsSuccess, state.ErrorMessage);

            return new ReopenedEnRuPanel(root, reopened.Value!.Machine, state.Value!);
        }

        // Delete removes the temporary directory of the run together with the state file.
        internal void Delete()
        {
            if (Directory.Exists(Root))
                Directory.Delete(Root, recursive: true);
        }
    }

    // ReadFromReopenedState asks the machine opened anew one question by the ordinary path
    // of the orchestrator: three marks of the request, the source language, the target language and the topic.
    private static async Task<OneReopenedRead> ReadFromReopenedState(
        ILogicalOrchestrator orchestrator,
        string source,
        string topicDomain)
    {
        var runtime = await orchestrator.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"r25-reopened-read-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = topicDomain
            }));

        // A refusal of the product on this path would mean a loss of the request and not an answer; it is named.
        Assert.True(runtime.IsSuccess, runtime.ErrorMessage);

        // The metrics are taken from the product as they are: not one value is completed here.
        var metrics = runtime.Value!.FlowResult.Metrics;

        return new OneReopenedRead(
            runtime.Value!.FinalHumanResult ?? string.Empty,
            ReadMetricOrEmpty(metrics, "adapter_id"),
            ReadMetricOrEmpty(metrics, "topic_domain"),
            ReadMetricOrEmpty(metrics, "source_language"),
            ReadMetricOrEmpty(metrics, "target_language"));
    }

    // ReadWithoutLanguageMetadata asks the same question WITHOUT the marks of language and topic: this way
    // it is checked that a loss of the direction after the load refuses and does not answer.
    private static Task<OperationResult<LogicalOrchestratorResult>> ReadWithoutLanguageMetadata(
        ILogicalOrchestrator orchestrator,
        string source)
        => orchestrator.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"r25-reopened-read-no-metadata-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>()));

    // ReadMetricOrEmpty gets one metric of the flow; an absent metric gives
    // an empty string, because the check has no right to substitute a value for the product.
    private static string ReadMetricOrEmpty(IReadOnlyDictionary<string, string> metrics, string key)
        => metrics.TryGetValue(key, out var value) ? value ?? string.Empty : string.Empty;

    // EnRuPanelPair assembles a training pair of the panel: the direction English->Russian,
    // the family general, the row is fit for training.
    private static TranslationTrainReadyPair EnRuPanelPair(string id, string source, string target)
        => new(
            Id: id,
            Source: "p62-r25-fixture",
            Direction: "EN_RU",
            PairFamily: "general",
            Prompt: "Translate:",
            ASide: source,
            Chosen: target,
            Rejected: "[WRONG: lexical_choice.]",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);

    // TranslationExactSourceKeyVersions calls the form of the exact memory address by a human
    // name: 1 is the former address by the source alone, 2 is the address by the pair "topic + source".
    // The product counter itself is internal, so the check names the expected value
    // here and explains its meaning and does not compare with a nameless number.
    private static class TranslationExactSourceKeyVersions
    {
        internal const int ContextualTopic = 2;
    }
    // ── Building the panel ─────────────────────────────────────────────────────

    // The three addresses of one text, computed by the product's REAL parser.
    private static (string Full, string Prefix, string Structure) KeysOf(string text)
    {
        // The source is English: the language is passed in the same way as the product passes it.
        var tokens = new TranslationSemanticTokenizer().Tokenize(text, "en");

        // The full, the shortened and the part-of-speech signatures of this text.
        return (tokens.Signature, tokens.PrefixSignature, tokens.StructureSignature);
    }

    // Training as in the product: each pair is put under THREE keys, exactly as
    // lines 434, 437 and 438 of the file TranslationTrainedUnits.cs do it.
    private static TranslationKnnStore BuildProductTrainedStore()
    {
        // A real product store without substitutions.
        var store = new TranslationKnnStore();

        // Both entries go through the same training in the order of addition.
        foreach (var (source, target) in new[] { (FirstSource, FirstTarget), (SecondSource, SecondTarget) })
        {
            var keys = KeysOf(source);

            // The full signature: line 434.
            store.AddPair(keys.Full, source, target);

            // The shortened signature: line 437.
            store.AddPair(keys.Prefix, source, target);

            // The part-of-speech signature: line 438.
            store.AddPair(keys.Structure, source, target);
        }

        // The ready product memory for arms D and F.
        return store;
    }

    // The same three-key memory in the form of a simple list for the copy of the former logic.
    private static IReadOnlyList<(string Signature, string Source, string Target)> BuildProductTrainedReplicaEntries()
    {
        // The order of addition is preserved: it determines which entry is the first.
        var entries = new List<(string Signature, string Source, string Target)>();

        // The same two entries and the same three addresses for each.
        foreach (var (source, target) in new[] { (FirstSource, FirstTarget), (SecondSource, SecondTarget) })
        {
            var keys = KeysOf(source);
            entries.Add((keys.Full, source, target));
            entries.Add((keys.Prefix, source, target));
            entries.Add((keys.Structure, source, target));
        }

        // The list for the pass of the copy of the former logic.
        return entries;
    }

    // A real product store with two entries under one address.
    private static TranslationKnnStore BuildTwoEntryStore()
    {
        // The product's store without any substitutions.
        var store = new TranslationKnnStore();

        // The first entry is added first: it is precisely the one the former logic gave out.
        store.AddPair(DetailedKey, BlueSource, BlueTarget);

        // The second entry lives under the same address but is about another object.
        store.AddPair(DetailedKey, GreenSource, GreenTarget);

        // The ready panel for all the arms.
        return store;
    }

    // The same entries in the form of a simple list for the copy of the former logic.
    private static IReadOnlyList<(string Signature, string Source, string Target)> BuildReplicaEntries()
        =>
        [
            (DetailedKey, BlueSource, BlueTarget),
            (DetailedKey, GreenSource, GreenTarget)
        ];

    // ── A copy of the FORMER logic: only a proof, not the product ───────────────
    //
    // Below is a verbatim copy of the removed choice of the threshold and of the former source
    // guard. This is NOT product code, NOT a stub and NOT a second path
    // of execution: the copy exists exclusively to prove that
    // the assertions of arm B fail on the former logic. The source law is deliberately not
    // reproduced in the copy: on all the texts of this file it returns
    // "unknown" and decides nothing, which is confirmed by arm C through
    // a comparison of the copy with the real product at the unchanged levels.

    // The former pass over the three levels with the former choice of the threshold.
    private static IReadOnlyList<(string Source, string Target)> OldCascade(
        IReadOnlyList<(string Signature, string Source, string Target)> entries,
        string fullSignature,
        string prefixSignature,
        string structureSignature,
        int k,
        string? querySourceText)
    {
        // The former choice: a detailed signature received a threshold of zero, that is,
        // no protection by words.
        var fullThreshold = OldIsLowInformationSignature(fullSignature)
            ? BroadFloor
            : 0.0;

        // The most exact level.
        var full = OldGuard(entries, fullSignature, k, querySourceText, fullThreshold);
        if (full.Count > 0) return full;

        // The shortened level with the unchanged threshold.
        var prefix = OldGuard(entries, prefixSignature, k, querySourceText, PrefixFloor);
        if (prefix.Count > 0) return prefix;

        // The parts-of-speech level with the unchanged threshold.
        var structure = OldGuard(entries, structureSignature, k, querySourceText, BroadFloor);
        if (structure.Count > 0) return structure;

        // Not one level answered.
        return [];
    }

    // The former source guard of one level.
    private static IReadOnlyList<(string Source, string Target)> OldGuard(
        IReadOnlyList<(string Signature, string Source, string Target)> entries,
        string signature,
        int k,
        string? querySourceText,
        double minimumSourceSimilarity)
    {
        // The entries of this address in the order of addition.
        var bucket = entries
            .Where(entry => string.Equals(entry.Signature, signature, StringComparison.Ordinal))
            .Select(entry => (entry.Source, entry.Target))
            .ToList();

        // An empty address does not answer.
        if (bucket.Count == 0) return [];

        // The zero threshold is exactly the hole that the transfer closed: the first
        // entry of the address is given out without any check of the words.
        if (minimumSourceSimilarity <= 0.0) return bucket.Take(k).ToList();

        // The significant words of the request.
        var queryTokens = ReplicaSourceTokens(querySourceText);

        // Without significant words there is nothing to compare.
        if (queryTokens.Count == 0) return [];

        // The entries whose words match the request no lower than the threshold.
        return bucket
            .Where(pair => ReplicaSourceSimilarity(queryTokens, ReplicaSourceTokens(pair.Source)) >= minimumSourceSimilarity)
            .Take(k)
            .ToList();
    }

    // A verbatim copy of the removed check "the signature looks general".
    private static bool OldIsLowInformationSignature(string signature)
    {
        // The components of the signature without empty values.
        var components = (signature ?? string.Empty)
            .Split('|', StringSplitOptions.RemoveEmptyEntries);

        // Two components or fewer: the signature was considered general.
        if (components.Length <= 2)
            return true;

        // The signature was also considered general when everything after the first component
        // was names of parts of speech.
        return components
            .Skip(1)
            .All(component => Enum.GetNames<TranslationPos>()
                .Any(pos => string.Equals(pos, component, StringComparison.Ordinal)));
    }

    // The expression of the significant words of a source: letters and digits, a length of no less than two,
    // without stop words.
    private static readonly Regex ReplicaTokenRegex = new(@"[\p{L}\p{N}_$]+", RegexOptions.Compiled);

    // The stop words that do not count as significant.
    private static readonly HashSet<string> ReplicaLowInformationWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "to", "of", "in", "on", "at", "by", "for", "with", "from",
        "is", "are", "was", "were", "be", "been", "being", "not", "no", "do", "does", "did",
        "i", "you", "he", "she", "it", "we", "they", "this", "that", "these", "those"
    };

    // A copy of counting the significant words.
    private static HashSet<string> ReplicaSourceTokens(string? sourceText)
        => ReplicaTokenRegex
            .Matches(sourceText ?? string.Empty)
            .Select(match => match.Value.Trim().ToLowerInvariant())
            .Where(token => token.Length >= 2)
            .Where(token => !ReplicaLowInformationWords.Contains(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // A copy of counting the match: the share of the request's words found in the entry.
    private static double ReplicaSourceSimilarity(HashSet<string> queryTokens, HashSet<string> candidateTokens)
    {
        // Without words on either side there is no match.
        if (queryTokens.Count == 0 || candidateTokens.Count == 0)
            return 0.0;

        // The number of common words.
        var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();

        // The share is counted from the number of words of the REQUEST, as in the product.
        return overlap / (double)queryTokens.Count;
    }
}
