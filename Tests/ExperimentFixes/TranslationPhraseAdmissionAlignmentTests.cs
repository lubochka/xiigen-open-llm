// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// WHAT IS CHECKED HERE, IN HUMAN TERMS
//
// The translator assembles an answer from learned phrases in two steps. First the planner
// chooses how to split the sentence into learned phrases. Then the calling code
// applies the admission rule to the chosen split and can reject it.
//
// The admission rule lets an answer through in two cases: no less than 85 percent
// of the source words are covered, OR the answer is assembled from no fewer than two phrases and no less than
// 50 percent is covered. The planner, however, looked for something else: more covered words and, with an equal
// coverage, FEWER separate phrases. The latter is directly opposite to the second case
// of the admission: the search reduced the number of phrases, whereas the admission needs there to be two.
//
// Hence the defect: there is an input on which a usable answer exists, but another one is
// presented, and nobody receives an answer. Two such inputs are checked below.
//
// The first input, eight words "close user session window panel list item now" and three
// learned phrases. The long phrase alone covers six words out of eight: this is 75
// percent, not enough for 85, while the second case cannot be used because there is
// one phrase. The split of two phrases covers four words out of eight, this is exactly 50
// percent, and it passes. The former search presented the long phrase, and there was
// no answer.
//
// The second input, six words "close user session window panel list". The long phrase and
// the pair of short ones cover the same, four words out of six. The rule "fewer phrases
// is better" chose the one long phrase: 66.7 percent does not reach 85, there is one phrase,
// a refusal. The pair of short ones with the same coverage passes by the second case.
//
// WHAT IS REQUIRED NOW: the chosen split is the best among THOSE that pass
// the current admission rule; if there is no admissible split, the planner honestly
// reports the absence of a plan, and the product goes to its former fallback path.
// The threshold of 85 percent and the condition of two phrases with 50 percent do not change and are not
// copied into a second file: their only owner is the trained translation units,
// which pass the admission rule to the planner as a predicate.
//
// WHAT THESE CHECKS DO NOT PROVE: that the largest admissible coverage means
// an understanding of the role of each word; the quality of translation on live data; time and memory.
// The expectations are recorded before the run in
// artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/pre-registered-expectations.md.

namespace LlmFromScratch.Tests;

using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using LlmFromScratch.Tests.ExperimentFixes;
using TranslationDomain;

// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any training lesson, and releases it ONCE after
// the last test of the class.
public sealed class TranslationPhraseAdmissionAlignmentTests
    : IClassFixture<TranslationPhraseAdmissionAlignmentTests.AttemptScopeFixture>
{
    // ── The first input: a wider coverage displaced the admissible split of two phrases ─────

    // Eight words of the source: exactly the limit of the planner's permitted area.
    private const string WideSource = "close user session window panel list item now";

    // A learned phrase at positions 1-2.
    private const string WideShortOneKey = "close user";
    private const string WideShortOneTarget = "закрой пользователя";

    // A learned phrase at positions 5-6.
    private const string WideShortTwoKey = "panel list";
    private const string WideShortTwoTarget = "список панели";

    // A learned phrase at positions 2-7: it covers more, but it is alone and so inadmissible.
    private const string WideLongKey = "user session window panel list item";
    private const string WideLongTarget = "окно сеанса пользователя со списком панели";

    // The gold answer of the input: the two short phrases in the order of their positions.
    private const string WideExpected = "закрой пользователя список панели";

    // ── The second input: the tie rule preferred an inadmissible variant ──────────

    // Six words of the source.
    private const string TieSource = "close user session window panel list";

    // A learned phrase at positions 1-2.
    private const string TieShortOneKey = "close user";
    private const string TieShortOneTarget = "закрой пользователя";

    // A learned phrase at positions 3-4.
    private const string TieShortTwoKey = "session window";
    private const string TieShortTwoTarget = "окно сеанса";

    // A learned phrase at positions 2-5: it covers as much as the two short ones together.
    private const string TieLongKey = "user session window panel";
    private const string TieLongTarget = "панель окна сеанса пользователя";

    // The gold answer of the input: the two short phrases in the order of their positions.
    private const string TieExpected = "закрой пользователя окно сеанса";

    // The identifier of the source of the lessons of this check.
    private const string SourceId = "a07-phrase-admission-alignment-v1";

    [Fact]
    public async Task ProductPath_WiderCoverageWouldBeRefused_StillAnswersWithTheAdmissiblePlan()
    {
        // The translation machine learns the three phrases of the first input in one batch.
        var machine = new TranslationMachine();
        // The training must pass, otherwise there is no learned memory and nothing to check.
        var train = await machine.TrainStructuredBatchAsync(BuildBatch(
            "a07-wide-coverage-batch",
            (WideShortOneKey, WideShortOneTarget),
            (WideShortTwoKey, WideShortTwoTarget),
            (WideLongKey, WideLongTarget)));
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // The exam row is read through the whole product path.
        var actual = await TranslateEnRuAsync(machine, WideSource);

        // The answer came from the admissible split of two phrases and was not lost on a refusal.
        Assert.Equal(WideExpected, actual);
        // The agreed fallback here would mean that the usable split was never presented.
        Assert.DoesNotContain("[EN_RU:BOOTSTRAP]", actual);
    }

    [Fact]
    public async Task ProductPath_EqualCoverageTie_AnswersWithTheAdmissibleTwoPhrasePlan()
    {
        // The translation machine learns the three phrases of the second input in one batch.
        var machine = new TranslationMachine();
        // The training must pass, otherwise there is no learned memory.
        var train = await machine.TrainStructuredBatchAsync(BuildBatch(
            "a07-equal-coverage-batch",
            (TieShortOneKey, TieShortOneTarget),
            (TieShortTwoKey, TieShortTwoTarget),
            (TieLongKey, TieLongTarget)));
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // The exam row is read through the whole product path.
        var actual = await TranslateEnRuAsync(machine, TieSource);

        // With an equal coverage the split that the admission rule lets through is chosen.
        Assert.Equal(TieExpected, actual);
        // And this is not the agreed fallback.
        Assert.DoesNotContain("[EN_RU:BOOTSTRAP]", actual);
    }

    // ── The level of the algorithm: the same dispute without training and without the product path ────

    [Fact]
    public void Planner_WiderCoverageIsNotAdmissible_ChoosesTheAdmissibleTwoPhrasePlan()
    {
        // The first input at the level of the algorithm: eight words and three learned phrases.
        var tokens = WideTokens();

        // A choice with the admission rule as a constraint.
        var plan = TranslationPhraseCompositionPlanner.PlanAdmissible(
            tokens, WideEdges(), candidate => IsAdmissibleLikeTheOwner(candidate, tokens.Length));

        // The split of two short phrases is chosen: four covered words out of eight.
        Assert.Equal(4, plan.CoveredSourceTokens);
        Assert.Equal(2, plan.PhraseSpanCount);
        Assert.Equal(new[] { WideShortOneKey, WideShortTwoKey }, plan.ChosenSourceKeys);
        Assert.Equal(new[] { WideShortOneTarget, WideShortTwoTarget }, plan.Parts);
        // And the chosen split really passes that very admission rule.
        Assert.True(IsAdmissibleLikeTheOwner(plan, tokens.Length));
    }

    [Fact]
    public void Planner_EqualCoverageTie_ChoosesTheAdmissibleTwoPhrasePlan()
    {
        // The second input at the level of the algorithm: six words and three learned phrases.
        var tokens = TieTokens();

        // The same choice with the same admission rule.
        var plan = TranslationPhraseCompositionPlanner.PlanAdmissible(
            tokens, TieEdges(), candidate => IsAdmissibleLikeTheOwner(candidate, tokens.Length));

        // With an equal coverage the split that the admission lets through is chosen.
        Assert.Equal(4, plan.CoveredSourceTokens);
        Assert.Equal(2, plan.PhraseSpanCount);
        Assert.Equal(new[] { TieShortOneKey, TieShortTwoKey }, plan.ChosenSourceKeys);
        Assert.Equal(new[] { TieShortOneTarget, TieShortTwoTarget }, plan.Parts);
        // A check of the same rule on the chosen split.
        Assert.True(IsAdmissibleLikeTheOwner(plan, tokens.Length));
    }

    [Fact]
    public void Planner_SingleAnswerSearch_StillHandsOverTheRefusedPlan()
    {
        // This check fixes the defect itself and not the repair: the former search for one answer
        // still presents a split that the admission rule rejects. This way it is visible
        // that the divergence is real and that the new choice corrects precisely it and not something
        // else. The former method was deliberately not changed: it is responsible for the previously accepted
        // answers of TWENTY phrase coverage checks; the number was compared on 12.11.2026 by a direct count
        // over the file `TranslationPhraseCoverageLearningTests.cs`. Formerly "fourteen" stood
        // here: that was right until three checks of restoring the state and three
        // checks of the memory expense were added to that file.
        var wideTokens = WideTokens();
        // The former search on the first input.
        var widePlan = TranslationPhraseCompositionPlanner.Plan(wideTokens, WideEdges());
        // It takes the long phrase: six covered words, one phrase.
        Assert.Equal(6, widePlan.CoveredSourceTokens);
        Assert.Equal(1, widePlan.PhraseSpanCount);
        // And the admission rule rejects this split: 0.75 is less than 0.85 with one phrase.
        Assert.False(IsAdmissibleLikeTheOwner(widePlan, wideTokens.Length));

        var tieTokens = TieTokens();
        // The former search on the second input.
        var tiePlan = TranslationPhraseCompositionPlanner.Plan(tieTokens, TieEdges());
        // The tie rule preferred the one long phrase.
        Assert.Equal(4, tiePlan.CoveredSourceTokens);
        Assert.Equal(1, tiePlan.PhraseSpanCount);
        // And it is rejected too: 0.667 is less than 0.85 with one phrase.
        Assert.False(IsAdmissibleLikeTheOwner(tiePlan, tieTokens.Length));
    }

    [Fact]
    public void Planner_NoAdmissiblePlanExists_HonestlyReportsNoPlan()
    {
        // The eight-word edge of the accepted phrase coverage transfer: the largest coverage by two
        // phrases equals three words out of eight, that is, 0.375, less than half. There is no admissible
        // split here at all, and this refusal is RIGHT. The repair must preserve it:
        // the threshold is not lowered, and the honest "there is no plan" leads the product to its former fallback.
        string[] tokens = ["close", "user", "session", "now", "please", "again", "today", "safely"];
        // The same three lessons as in the accepted transfer.
        TranslationPhraseEdge[] edges =
        [
            new("close user", ["close", "user"], "закрой пользователя"),
            new("user session", ["user", "session"], "сеанс пользователя"),
            new("close", ["close"], "закрой")
        ];

        // A choice with the admission rule.
        var plan = TranslationPhraseCompositionPlanner.PlanAdmissible(
            tokens, edges, candidate => IsAdmissibleLikeTheOwner(candidate, tokens.Length));

        // There is no plan: neither a coverage, nor phrases, nor parts of an answer.
        Assert.Equal(0, plan.CoveredSourceTokens);
        Assert.Equal(0, plan.PhraseSpanCount);
        Assert.Empty(plan.Parts);
        Assert.Empty(plan.ChosenSourceKeys);
        // An empty answer itself does not pass the admission rule, so the product will not give it out.
        Assert.False(IsAdmissibleLikeTheOwner(plan, tokens.Length));
    }

    [Fact]
    public void Planner_AdmitEverything_GivesTheSameAnswerAsTheSingleAnswerSearch()
    {
        // When the admission rule rejects nothing, the new choice must match the former one
        // to the last key: this is the proof that the repair narrowed the choice by the admission
        // rule and did not change the order of preference itself.
        string[][] inputs =
        [
            WideTokens(),
            TieTokens(),
            ["close", "user", "session"],
            ["close", "user", "session", "now", "please", "again", "today", "safely"],
            ["a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"]
        ];
        // Three sets of learned memory: two counterexamples, the lessons of the transfer and a dense memory.
        TranslationPhraseEdge[][] memories = [WideEdges(), TieEdges(), LessonEdges(), DenseEdges()];

        foreach (var tokens in inputs)
            foreach (var memory in memories)
            {
                // The former search for one answer.
                var single = TranslationPhraseCompositionPlanner.Plan(tokens, memory);
                // The new search with the rule "everything is admissible".
                var admitAll = TranslationPhraseCompositionPlanner.PlanAdmissible(tokens, memory, _ => true);

                // The coverage, the number of phrases, the keys and the parts match fully.
                Assert.Equal(single.CoveredSourceTokens, admitAll.CoveredSourceTokens);
                Assert.Equal(single.PhraseSpanCount, admitAll.PhraseSpanCount);
                Assert.Equal(single.ChosenSourceKeys, admitAll.ChosenSourceKeys);
                Assert.Equal(single.Parts, admitAll.Parts);
            }
    }

    [Fact]
    public void Planner_TwoSelectionRules_CarryTwoDistinctIdentities()
    {
        // The identifier of the choice rule is needed so that the reader of a receipt can say
        // which rule gave the record. Before this repair there was one value for both paths, and the records
        // of two DIFFERENT semantics were indistinguishable: the former one, "the best by coverage, with a tie
        // fewer phrases", and the new one, "the best among the admissible". Now each path has its own value.
        Assert.Equal("phrase-coverage-canonical-v1", TranslationPhraseCompositionPlanner.AlgorithmIdentity);
        Assert.Equal("phrase-coverage-admissible-v2", TranslationPhraseCompositionPlanner.AdmissibleAlgorithmIdentity);
        // The two values must differ, otherwise the separation of the semantics exists only in words.
        Assert.NotEqual(
            TranslationPhraseCompositionPlanner.AlgorithmIdentity,
            TranslationPhraseCompositionPlanner.AdmissibleAlgorithmIdentity);
        // The former value is preserved deliberately: the checks and the receipts that already carry it describe
        // precisely the former search for one answer, and a renaming would silently relabel them.
        Assert.Equal(8, TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens);
    }

    // ── Guarding the memory expense of the NEW path with real numbers ──────────────────
    //
    // WHY THERE ARE ABSOLUTE LIMITS HERE AND NOT ONLY RELATIVE ONES. The absolute budgets
    // of the accepted phrase coverage transfer, 18 496 bytes for six readings and 9 312 bytes for
    // a dense reading, measure the FORMER choice method, because their checks call
    // precisely it. After the product is wired to the new method the former one will stop being
    // the product path, and those two numbers will stop guarding the product. A guard that
    // has stopped guarding is a separate class of defect, so the new path has its own
    // absolute number, taken from itself.
    //
    // HOW THE MARGIN IS DERIVED. The observed numbers were obtained with zero spread over seven
    // repetitions, that is, the measurement is deterministic, and the margin is needed not for noise but for
    // a legitimate small drift: a change of the runtime version, a change of the inner size
    // of a list, an addition of a field to the plan record. The margin is taken equal to the owner's level
    // of materiality, five percent, and rounded up to a hundred bytes. This means: a growth of
    // more than about five percent turns red, while a growth within five percent passes
    // green. The band is exactly at the owner's boundary of materiality, neither narrower nor wider.
    //
    // WHAT THESE LIMITS DO NOT PROVE. They measure the arms of the planner and not a whole
    // product reading, and they say nothing about time. The numbers are taken on this machine for
    // the target platform net9.0; in another runtime environment the observed value can
    // legitimately differ, and then the limit is reassigned from a new observation and not
    // raised for the sake of a green answer.

    // A dense reading of the area: eight words, fourteen learned phrases. 13 552 bytes were
    // observed with zero spread over seven repetitions (the run of 11.11.2026); the limit is
    // the observed value plus five percent rounded up to a hundred, that is, plus 5.5 %.
    private const long AdmissibleSearchBudgetBytesDenseReading = 14_300;

    // The panel of the accepted transfer: its six readings, its three learned phrases. 9 864 bytes
    // were observed with zero spread over seven repetitions (the same run); the limit is plus
    // five percent rounded up to a hundred, that is, plus 5.4 %.
    private const long AdmissibleSearchBudgetBytesAcceptedPanel = 10_400;

    // The second, crude line: a safety device against a collapse. The new choice holds up to nine rows
    // instead of one with eight words, so a twentyfold expense is knowingly more than
    // the legitimate one and catches only a catastrophe, for example a return to storing all the ready
    // variants. It is left next to the absolute limit deliberately: the absolute number
    // is bound to the environment, while the relative one survives a change of it.
    private const int AdmissibleSearchCatastropheFuseTimes = 20;

    [Fact]
    public void Planner_AdmissibleSearch_AllocationStaysBoundedOnTheDensestAdmittedCase()
    {
        string[] tokens = ["a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"];
        // The densest memory inside the area: fourteen learned phrases for eight words.
        var memory = DenseEdges();
        // An admission rule of the same form as the owner's.
        var admission = (TranslationPhrasePlan candidate) => IsAdmissibleLikeTheOwner(candidate, tokens.Length);

        // The warm-up: the first cost of compilation is not part of the measurement of either arm.
        AllocationSink = TranslationPhraseCompositionPlanner.Plan(tokens, memory).CoveredSourceTokens;
        AllocationSink = TranslationPhraseCompositionPlanner.PlanAdmissible(tokens, memory, admission).CoveredSourceTokens;

        // Seven alternating repetitions, so that the median is one observed value.
        const int repeats = 7;
        var singleBytes = new long[repeats];
        var admissibleBytes = new long[repeats];
        for (var repeat = 0; repeat < repeats; repeat++)
        {
            // The arm of the former search.
            singleBytes[repeat] = MeasureThreadAllocatedBytes(() =>
                TranslationPhraseCompositionPlanner.Plan(tokens, memory).CoveredSourceTokens);
            // The arm of the new choice with the admission rule.
            admissibleBytes[repeat] = MeasureThreadAllocatedBytes(() =>
                TranslationPhraseCompositionPlanner.PlanAdmissible(tokens, memory, admission).CoveredSourceTokens);
        }

        // The medians of both arms.
        var singleMedian = Median(singleBytes);
        var admissibleMedian = Median(admissibleBytes);

        // The meter is live: both arms allocate something, otherwise the reading means nothing.
        Assert.True(singleMedian > 0, "прежний поиск выделил 0 байт — измеритель не живой");
        Assert.True(admissibleMedian > 0, "новый выбор выделил 0 байт — измеритель не живой");
        // The first line is the absolute limit of the NEW path, taken from itself: the observed value
        // plus the owner's level of materiality of five percent.
        Assert.True(admissibleMedian < AdmissibleSearchBudgetBytesDenseReading,
            $"новый выбор выделил {admissibleMedian} байт на плотное чтение, а это не ниже предела {AdmissibleSearchBudgetBytesDenseReading} (наблюдённое 13 552 плюс пять процентов)");
        // The second, crude line is the safety device against a collapse relative to the former search.
        Assert.True(admissibleMedian < singleMedian * AdmissibleSearchCatastropheFuseTimes,
            $"новый выбор выделил {admissibleMedian} байт против {singleMedian} у прежнего поиска, это не ниже {AdmissibleSearchCatastropheFuseTimes}-кратного предохранителя");

        // The evidence: the absolute numbers per repetition, the medians and the ratio.
        WriteReceipt("allocation-admissible-search-versus-single-answer-dense.json", new
        {
            // The identifiers of the choice rules of both arms: without them the records of two different semantics
            // are indistinguishable, and the reader of a receipt cannot say which rule gave it.
            AdmissibleArmAlgorithmIdentity = TranslationPhraseCompositionPlanner.AdmissibleAlgorithmIdentity,
            SingleAnswerArmAlgorithmIdentity = TranslationPhraseCompositionPlanner.AlgorithmIdentity,
            Compared = "TranslationPhraseCompositionPlanner.PlanAdmissible with the owner-shaped admission predicate versus TranslationPhraseCompositionPlanner.Plan, same eight-word reading, same fourteen learned phrases (DenseEdges)",
            FirstGuard = $"absolute budget for the NEW path: {AdmissibleSearchBudgetBytesDenseReading} bytes = observed 13 552 plus the owner's five-percent materiality, rounded up to the next hundred (+5.5 percent); growth beyond roughly five percent turns this red",
            SecondGuard = $"catastrophe fuse: below {AdmissibleSearchCatastropheFuseTimes} times the previous search on the same input; it survives a change of runtime, which an absolute number does not",
            SingleAnswerBytesPerRepeat = singleBytes,
            AdmissibleBytesPerRepeat = admissibleBytes,
            SingleAnswerMedianBytes = singleMedian,
            AdmissibleMedianBytes = admissibleMedian,
            TimesOfSingleAnswer = singleMedian == 0 ? double.NaN : Math.Round(admissibleMedian / (double)singleMedian, 3),
            WhyTheOldBudgetsNoLongerGuard = "the accepted transfer's absolute budgets (18 496 bytes for six readings, 9 312 for the dense reading) are asserted against TranslationPhraseCompositionPlanner.Plan, which stops being the product path once the product is wired to PlanAdmissible; they then guard a method the product no longer calls and must be reassigned by the owner of that transfer",
            Boundary = "planner arms only, not the whole product reading path; no timing measured; numbers observed on this machine for target net9.0"
        });
    }

    [Fact]
    public void Planner_AdmissibleSearch_AllocationOnTheAcceptedSixReadingPanel_IsRecorded()
    {
        // WHY THIS MEASUREMENT IS SEPARATE FROM THE DENSE INPUT. The owner of the accepted phrase
        // coverage transfer compares the expense over the SIX readings of its panel and by the share of a whole
        // product reading. The dense input of fourteen learned phrases is an upper estimate
        // of the growth and not the quantity with which the owner compares its threshold. What is taken here is
        // exactly those six readings and exactly those three learned phrases, so the number is comparable with
        // the accepted reading of the former search. The assertion stays a safety device against
        // a catastrophe; the decision on the admission by expense is made by the owner.
        string[][] readings =
        [
            ["close", "user", "session"],
            ["close", "user"],
            ["user", "session"],
            ["close"],
            ["close", "user", "session", "now", "please", "again", "today", "safely"],
            ["close", "user", "session", "now", "please", "again", "today", "safely", "tomorrow"]
        ];
        // The three lessons of the accepted transfer: the same learned memory as in its readings.
        var memory = LessonEdges();

        // The warm-up of both arms: the first cost of compilation is not part of the measurement.
        AllocationSink = RunSingleAnswerArm(readings, memory);
        AllocationSink = RunAdmissibleArm(readings, memory);

        // Seven alternating repetitions, the median is one observed value.
        const int repeats = 7;
        var singleBytes = new long[repeats];
        var admissibleBytes = new long[repeats];
        for (var repeat = 0; repeat < repeats; repeat++)
        {
            // The arm of the former search for one answer on all six readings.
            singleBytes[repeat] = MeasureThreadAllocatedBytes(() => RunSingleAnswerArm(readings, memory));
            // The arm of the new choice with the admission rule on the same six readings.
            admissibleBytes[repeat] = MeasureThreadAllocatedBytes(() => RunAdmissibleArm(readings, memory));
        }

        // The medians of both arms.
        var singleMedian = Median(singleBytes);
        var admissibleMedian = Median(admissibleBytes);

        // The meter is live in both arms.
        Assert.True(singleMedian > 0, "прежний поиск выделил 0 байт — измеритель не живой");
        Assert.True(admissibleMedian > 0, "новый выбор выделил 0 байт — измеритель не живой");
        // The first line is the absolute limit of the new path on THIS panel: precisely the quantity
        // by which the owner of the transfer compares its threshold.
        Assert.True(admissibleMedian < AdmissibleSearchBudgetBytesAcceptedPanel,
            $"новый выбор выделил {admissibleMedian} байт на панели переноса, а это не ниже предела {AdmissibleSearchBudgetBytesAcceptedPanel} (наблюдённое 9 864 плюс пять процентов)");
        // The second, crude line is the same safety device against a collapse.
        Assert.True(admissibleMedian < singleMedian * AdmissibleSearchCatastropheFuseTimes,
            $"новый выбор выделил {admissibleMedian} байт против {singleMedian} у прежнего поиска, это не ниже {AdmissibleSearchCatastropheFuseTimes}-кратного предохранителя");

        // The evidence: numbers comparable with the owner's accepted reading over six readings.
        WriteReceipt("allocation-admissible-search-accepted-six-reading-panel.json", new
        {
            // The same two identifiers: the product path carries the new value, the former search its own.
            AdmissibleArmAlgorithmIdentity = TranslationPhraseCompositionPlanner.AdmissibleAlgorithmIdentity,
            SingleAnswerArmAlgorithmIdentity = TranslationPhraseCompositionPlanner.AlgorithmIdentity,
            Compared = "PlanAdmissible with the owner-shaped predicate versus Plan, on the accepted transfer's own six readings and its own three learned phrases",
            WhyThisPanel = "the owner's accepted allocation verdict is stated per six readings and as a share of the whole product reading; the dense fourteen-phrase input is an upper bound, not that quantity",
            FirstGuard = $"absolute budget for the NEW path on this panel: {AdmissibleSearchBudgetBytesAcceptedPanel} bytes = observed 9 864 plus the owner's five-percent materiality, rounded up to the next hundred (+5.4 percent)",
            SecondGuard = $"catastrophe fuse: below {AdmissibleSearchCatastropheFuseTimes} times the previous search on the same readings",
            SingleAnswerBytesPerRepeat = singleBytes,
            AdmissibleBytesPerRepeat = admissibleBytes,
            SingleAnswerMedianBytes = singleMedian,
            AdmissibleMedianBytes = admissibleMedian,
            TimesOfSingleAnswer = singleMedian == 0 ? double.NaN : Math.Round(admissibleMedian / (double)singleMedian, 3),
            OwnerPublishedNumbersForContext = "accepted transfer published 9 248 bytes for the installed planner on six readings and 239 488 bytes for the whole product reading of six rows, planner share about 3.3 percent declared as a LOWER bound",
            WhyTheOldBudgetsNoLongerGuard = "the accepted transfer's 18 496-byte six-reading budget is asserted against Plan; once the product calls PlanAdmissible instead, that budget guards a method the product no longer uses, and the owner of that transfer must reassign it",
            Boundary = "this test measures the planner arms only; it does not re-measure the whole product reading path and does not pronounce the owner's five-percent verdict"
        });
    }

    // ── auxiliary: the admission rule and the inputs of the algorithm level ──────────────

    // IsAdmissibleLikeTheOwner is exactly the admission rule that the owner applies
    // (the method of composing from phrase maps in the trained translation units): a coverage of no less than
    // 85 percent OR no fewer than two phrases with a coverage of no less than 50 percent, and neither
    // empty phrases nor an empty answer. Inside the planner's area the words have no accepted
    // single-word translations, so the covered words and the words covered by phrases are one and
    // the same number; this is said in the product itself next to the call of the planner.
    //
    // The numbers live here in the CHECK and not in a second owner of the product: the product passes
    // its rule to the planner as a predicate, and the only owner of the threshold stays
    // where it was.
    private static bool IsAdmissibleLikeTheOwner(TranslationPhrasePlan plan, int sourceTokenCount)
    {
        // An answer without phrases or without parts is unfit by either admission path.
        if (plan.PhraseSpanCount == 0 || plan.Parts.Count == 0)
            return false;

        // The share of the covered words of the source.
        var coverage = plan.CoveredSourceTokens / (double)sourceTokenCount;
        // The second admission path: two or more phrases with a coverage of no less than a half.
        var repeatedPhraseCoverage = plan.PhraseSpanCount >= 2 && coverage >= 0.50;
        // It is fit if it passed either of the two paths.
        return repeatedPhraseCoverage || coverage >= 0.85;
    }

    // WideTokens are the normalized words of the first input.
    private static string[] WideTokens()
        => ["close", "user", "session", "window", "panel", "list", "item", "now"];

    // WideEdges are the three learned phrases of the first input in the form of the planner's input.
    private static TranslationPhraseEdge[] WideEdges()
        =>
        [
            new(WideShortOneKey, ["close", "user"], WideShortOneTarget),
            new(WideShortTwoKey, ["panel", "list"], WideShortTwoTarget),
            new(WideLongKey, ["user", "session", "window", "panel", "list", "item"], WideLongTarget)
        ];

    // TieTokens are the normalized words of the second input.
    private static string[] TieTokens()
        => ["close", "user", "session", "window", "panel", "list"];

    // TieEdges are the three learned phrases of the second input.
    private static TranslationPhraseEdge[] TieEdges()
        =>
        [
            new(TieShortOneKey, ["close", "user"], TieShortOneTarget),
            new(TieShortTwoKey, ["session", "window"], TieShortTwoTarget),
            new(TieLongKey, ["user", "session", "window", "panel"], TieLongTarget)
        ];

    // LessonEdges are the three lessons of the accepted phrase coverage transfer.
    private static TranslationPhraseEdge[] LessonEdges()
        =>
        [
            new("close user", ["close", "user"], "закрой пользователя"),
            new("user session", ["user", "session"], "сеанс пользователя"),
            new("close", ["close"], "закрой")
        ];

    // DenseEdges is the dense memory of the accepted transfer: two long phrases, four paired ones and
    // eight single ones for one and the same eight words of the source.
    private static TranslationPhraseEdge[] DenseEdges()
        =>
        [
            new("a1 a2 a3 a4", ["a1", "a2", "a3", "a4"], "T1234"),
            new("a5 a6 a7 a8", ["a5", "a6", "a7", "a8"], "T5678"),
            new("a1 a2", ["a1", "a2"], "T12"),
            new("a3 a4", ["a3", "a4"], "T34"),
            new("a5 a6", ["a5", "a6"], "T56"),
            new("a7 a8", ["a7", "a8"], "T78"),
            new("a1", ["a1"], "T1"),
            new("a2", ["a2"], "T2"),
            new("a3", ["a3"], "T3"),
            new("a4", ["a4"], "T4"),
            new("a5", ["a5"], "T5"),
            new("a6", ["a6"], "T6"),
            new("a7", ["a7"], "T7"),
            new("a8", ["a8"], "T8")
        ];

    // ── auxiliary: measuring the memory expense ──────────────────────────────

    // A sink for an arm's returned value: so that the work of the arm cannot be considered dead.
    private static volatile int AllocationSink;

    // RunSingleAnswerArm runs the arm of the former search for one answer over a set of readings and
    // returns a checksum, so that the work of the arm cannot be considered dead.
    private static int RunSingleAnswerArm(string[][] readings, TranslationPhraseEdge[] memory)
    {
        // The checksum is made up of the coverages and the number of the answer's parts.
        var checksum = 0;
        foreach (var tokens in readings)
        {
            // One reading of the arm.
            var plan = TranslationPhraseCompositionPlanner.Plan(tokens, memory);
            checksum += plan.CoveredSourceTokens * 31 + plan.Parts.Count;
        }

        return checksum;
    }

    // RunAdmissibleArm runs the arm of the new choice with the admission rule over the same set
    // of readings: the rule is built for each reading, because it depends on the length of the reading,
    // exactly as the product will do it after the wiring.
    private static int RunAdmissibleArm(string[][] readings, TranslationPhraseEdge[] memory)
    {
        // The same checksum for the same set of readings.
        var checksum = 0;
        foreach (var tokens in readings)
        {
            // One reading of the arm together with building the admission rule for its length.
            var plan = TranslationPhraseCompositionPlanner.PlanAdmissible(
                tokens, memory, candidate => IsAdmissibleLikeTheOwner(candidate, tokens.Length));
            checksum += plan.CoveredSourceTokens * 31 + plan.Parts.Count;
        }

        return checksum;
    }

    // MeasureThreadAllocatedBytes measures the bytes allocated by the CURRENT thread inside
    // an action. The action is synchronous and does not change the thread, otherwise the reading cannot be attributed to it.
    private static long MeasureThreadAllocatedBytes(Func<int> action)
    {
        // The initial reading of the thread counter; the delegate is created by the calling code before this line.
        var start = GC.GetAllocatedBytesForCurrentThread();
        // The measured action itself.
        AllocationSink = action();
        // The difference of the readings is the bytes of the action.
        return GC.GetAllocatedBytesForCurrentThread() - start;
    }

    // Median returns the median: for an odd number of values, the middle one in order.
    private static long Median(long[] values)
    {
        // The values are sorted in ascending order.
        var sorted = values.OrderBy(value => value).ToArray();
        // The middle of the sorted row.
        return sorted[sorted.Length / 2];
    }

    // ── auxiliary: evidence ─────────────────────────────────────────────────

    // The evidence sink of this attempt: the directory of the work order
    // artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001, the subdirectory receipts.
    //
    // Why a lazy field is replaced with a class fixture. The lazy field gave birth to the sink on the FIRST write
    // of evidence, that is, already after the training lessons of this test. The class fixture is created before
    // the test constructor, so the claim of the address became the first action of the attempt, and the completion of the attempt
    // is set exactly once.

    /// <summary>The root of the working copy for the attempt of this test; its absence is a real refusal.</summary>
    private static string ReceiptRepositoryRoot()
        // The absence of the root means that there is nowhere to write the evidence, and this is stated directly.
        => RepositoryRootOrNull()
            ?? throw new InvalidOperationException("корень хранилища не найден подъёмом от " + AppContext.BaseDirectory);

    /// <summary>The assigned evidence directory of this work order: the address is not changed by this repair.</summary>
    private static string ReceiptDeclaredDirectory()
        // The same address that the lazy field had: artifacts/fbe/AUDIT-A07-PHRASE-ADMISSION/attempt-0001/receipts.
        => Path.Combine(
            ReceiptRepositoryRoot(), "artifacts", "fbe", "AUDIT-A07-PHRASE-ADMISSION", "attempt-0001", "receipts");

    /// <summary>The claimed attempt of this test: the harness creates it before the first test.</summary>
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt, puts it into the class field and creates the write directory.</summary>
        public AttemptScopeFixture()
            : base(
                ReceiptRepositoryRoot(),
                ReceiptDeclaredDirectory(),
                nameof(TranslationPhraseAdmissionAlignmentTests))
        {
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            AttemptScope = this;

            // The write directory is created at once, as the former lazy field did it.
            Evidence.EnsureWriteRootDirectory();
        }
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of the claimed attempt of this class.</summary>
    private static ExperimentFixes.ExperimentEvidenceSink ReceiptSink =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(TranslationPhraseAdmissionAlignmentTests) + " не была создана.")).Evidence;

    // RepositoryRootOrNull climbs from the build directory to the directory with the product and the evidence.
    private static string? RepositoryRootOrNull()
    {
        // The start is the directory from which the test assembly is loaded.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            // The root is identified by two directories at once: the translation product and the evidence directory.
            if (Directory.Exists(Path.Combine(directory.FullName, "27.TranslationDomain")) &&
                Directory.Exists(Path.Combine(directory.FullName, "artifacts")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }

    // Writing the evidence: readable JSON with Cyrillic as it is, the line break is only "\n".
    private static readonly JsonSerializerOptions ReceiptJsonOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // WriteReceipt writes one piece of evidence into the sink of this attempt.
    private static void WriteReceipt(string fileName, object payload)
    {
        // The evidence is serialized whole before the write.
        var json = JsonSerializer.Serialize(payload, ReceiptJsonOptions);
        // A safeguard against a carriage return inside a string value.
        var normalized = json.Replace("\r\n", "\n");
        // The sink writes the bytes as they are: UTF-8 without a byte order mark.
        ReceiptSink.WriteTextExactly(fileName, normalized + "\n");
    }

    // ── auxiliary ────────────────────────────────────────────────────────

    // BuildBatch assembles a batch from the named phrases: each lesson has exactly one
    // phrase mapping and not a single single-word one, so the permitted area
    // of the planner is fulfilled.
    private static TranslationLearningBatch BuildBatch(
        string batchId,
        params (string Source, string Target)[] lessons)
        => new(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: lessons
                .Select((lesson, index) => BuildPhraseLesson(
                    $"{batchId}-{index + 1:00}", lesson.Source, lesson.Target))
                .ToList(),
            SourceIds: [SourceId]);

    // BuildPhraseLesson builds one lesson with the real signature of the product
    // parser, so that the address of the lesson matches the address of the reading.
    private static TranslationLearningExample BuildPhraseLesson(string id, string source, string target)
    {
        // The signature is computed by the same parser that the product uses on a reading.
        var signature = new TranslationSemanticTokenizer().Tokenize(source, "en").Signature;
        // The accepted answer of the lesson: one translation and exactly one phrase mapping.
        var chosen = new ExecutorOutput(
            target, 0.95, [], [new ExecutorPhraseMapping(source, target)]);
        // The rejected answer of the lesson is needed by the paired preference record.
        var rejected = JsonSerializer.Serialize(
            new ExecutorOutput("wrong target-script output", 0.31, null), JsonOptions);

        return new TranslationLearningExample(
            ExampleId: id,
            UnitId: TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(source, "en", "general"), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, JsonOptions),
            RejectedOutputJson: rejected.TrimEnd('}')
                + ",\"wrong\":\"[WRONG: phrase_admission_misaligned - admissible plan was not offered.]\"}",
            RejectedType: "phrase_admission_misaligned",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // TranslateEnRuAsync runs a row through the product path as a whole.
    private static async Task<string> TranslateEnRuAsync(TranslationMachine machine, string prompt)
    {
        // The product's orchestrator is the same entry point that the accepted checks use.
        var orchestratorResult = await machine.GetOrchestratorAsync();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);

        // One request of the direction English→Russian in the area "general".
        var result = await orchestratorResult.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"a07-phrase-admission-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: prompt,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!.FinalHumanResult;
    }

    // The settings of parsing the training records: the same single converter of enumerations.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
