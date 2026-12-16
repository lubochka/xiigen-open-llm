// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the transfer "the search visit and the count of calls" (the assignments M05a and M05b
// of section 7 of the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// codex-127-postmerge-addressed-repair-plan-2026-11-02.md, lines 128 and 134).
//
// WHAT IS CHECKED HERE, IN HUMAN TERMS.
// The translator answers not in one way but by a cascade: first it looks at the exact memory, then
// at assembling by phrases, then by words, then it looks for a similar learned example (a "neighbour"), and only
// after that does it assemble the answer with the dictionary. It was necessary to know whether a request reached
// the neighbour search and what this search saw.
//
// WHAT THE ERROR WAS. The neighbour search reported nothing about its work: only
// "yes/no" and the ready answer went outside. Therefore "the search was not reached" and "there was a search, but not one
// neighbour was suitable" looked the same from the outside. The experiment's host began to GUESS the search visit from
// the name of the branch that finally assembled the answer. The guess is wrong exactly in the case that
// matters most: there was a search, it chose nobody, the dictionary assembled the answer, and by the name of the branch
// it comes out that "there was no search".
//
// THE FIX. The receipt about the work of the search is produced by the executor itself, at the place of the work. The flag
// of the attempt is NOT binary: there are three states: unknown, no, yes. The third state is needed because
// it was precisely the binary form that allowed "unknown" to be silently turned into "no".
//
// THE SECOND PART: THE COUNT OF CALLS. The expense on the word similarity measure was counted by an expected number that
// the consumer added in advance, so a repeated physical call of the same pair did not get into the
// account. Now all the real calls go through a single counting wrapper that belongs to the
// host, and a repeated call of the same pair increases the number of calls without increasing
// the number of distinct pairs.
//
// THE THIRD PART: A STABLE LESSON NUMBER. The field of the receipt that the card calls the identity
// of the chosen lesson was formerly NOT fully closed: there was no lesson identity in the nearest-neighbour memory
// at all, so what got into the receipt was the address of the record derived from its own source text.
// Two different lessons with the same source gave one and the same address and were indistinguishable. Now
// a lesson puts its own number, taken from the training example itself, into the memory; the memory keeps it,
// the snapshot saves it, and the receipt gives it out as a separate field together with a three-valued kind of identity:
// unknown, only the address of the record, the real number of the lesson.
//
// WHAT THESE TESTS DO NOT PROVE.
//   - The historical numbers of the experiment (12 admissions and the score 39) are not measured anew here.
//   - The test benches of the experiments were not changed, so switching a bench over to this producer
//     of events and to the counting wrapper stays NOT proven.
//   - The address of the chosen record still remains the address of a RECORD and does not prove the uniqueness of a lesson:
//     two different lessons with the same source text give one and the same address.
//     Formerly this was a limitation of the whole receipt; now it is a limitation of exactly one of its fields,
//     and the distinguishability of the lessons is proven by the separate field of the real lesson number.
//   - The quality of translation, training and its measurement are not checked here at all: the lesson number is
//     a schema of the saved state and an identity of a record and not a trainable quantity.

namespace LlmFromScratch.Tests;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;
// The sink of the run log: the actual values are printed into it BEFORE the assertions, so that on
// a failure not only the expectation is visible but also what the test really saw.
using Xunit.Abstractions;

public sealed class TranslationSearchVisitAndCallCountLearningTests
{
    // _runLog is the run log of this test. It only prints and does not affect a single value.
    private readonly ITestOutputHelper _runLog;

    // The constructor receives the run log from the test runner itself; the former tests of this file
    // do not use the log and have stayed unchanged.
    public TranslationSearchVisitAndCallCountLearningTests(ITestOutputHelper runLog) => _runLog = runLog;

    // The request text of five words; it also serves as the source of the lesson in the example with the exact memory.
    private const string QuerySource = "alpha beta gamma delta epsilon";

    // The working key of the request: the very address under which the memory records lie in the search examples.
    private static readonly string QueryFullKey = TranslationSemanticKey.Canonicalize("SVO|UNKNOWN");

    // The source of the near record: it shares enough words with the request to pass the threshold 0.60.
    private const string NearSource = "alpha beta gamma delta";

    // The source of the far record: there are too few common words, the source similarity threshold rejects it.
    private const string DistantSource = "alpha beta omega";

    // The translation of the near record: it is precisely what a legitimately chosen neighbour must return.
    private const string NearTarget = "близкий выученный ответ";

    // The translation of the far record: it must not get into the answer in any example.
    private const string DistantTarget = "далёкий выученный ответ";

    // The settings of parsing a lesson: the single converter of enumerations, as in the product.
    private static readonly JsonSerializerOptions LessonJsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Example 1 from the card: an early exact answer, there was no search ───────────────────────────

    [Fact]
    public void EarlyExactAnswerReportsSearchWasNotAttemptedWithUnmeasuredCounts()
    {
        // The unit learns one lesson: the same source text and the same topic as the request has.
        var store = new TranslationKnnStore();
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);
        TrainExactLesson(executor, QuerySource, "general", "выученный точный ответ");

        // The request goes through the ordinary entry of the executor.
        var answer = executor.Execute(QueryWithoutKnownConcepts(), "general");

        // The answer was really given by the exact memory branch, that is, the cascade did not reach the search.
        Assert.Equal("executor-en_ru-exact-source", answer.AdapterId);

        // The receipt is attached to the answer.
        var receipt = Assert.IsType<TranslationNeighbourSearchReceipt>(answer.SearchReceipt);

        // There was no search attempt, and this is said directly.
        Assert.Equal(TranslationNeighbourSearchAttempt.NOT_ATTEMPTED, receipt.SearchAttempted);

        // The numbers are NOT measured, and this is empty and not zero: the search was not launched and there was nothing to count.
        Assert.Null(receipt.CandidateCount);
        Assert.Null(receipt.EligibleCount);

        // No neighbour was chosen, so there is no address of a chosen record.
        Assert.Null(receipt.SelectedRecordAddress);

        // The final source of the answer is named.
        Assert.Equal("executor-en_ru-exact-source", receipt.FinalSource);

        // The reason is named: the early exact path answered. A guess from the name of the branch cannot
        // give such a reason, because the name of the branch contains no information about the search.
        Assert.Equal(
            TranslationNeighbourSearchReceipt.AbstentionEarlyExactAnswer,
            receipt.AbstentionReason);
    }

    // ── Example 2 from the card: the search is reached, there are zero admissible neighbours ──────────────────────

    [Fact]
    public void ReachedSearchWithZeroEligibleNeighboursReportsAttemptedAndMeasuredZero()
    {
        // The memory has a single far record under the working key of the request.
        var store = new TranslationKnnStore();
        store.AddPair(QueryFullKey, DistantSource, DistantTarget);
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);

        // A request without known semantic concepts goes into the ordinary branch of the direction, where
        // the source similarity threshold equals 0.60 and rejects the far record.
        var answer = executor.Execute(QueryWithoutKnownConcepts(), "general");

        // The far translation did not get into the answer: the dictionary assembled the answer.
        Assert.NotEqual(DistantTarget, answer.Text);
        Assert.Equal("executor-en_ru-fallback", answer.AdapterId);

        var receipt = Assert.IsType<TranslationNeighbourSearchReceipt>(answer.SearchReceipt);

        // THE MAIN ASSERTION OF THIS FILE. The final source of the answer is the dictionary fallback, and
        // yet there WAS a search attempt. A guess from the final name of the branch is bound to lie here.
        Assert.Equal(TranslationNeighbourSearchAttempt.ATTEMPTED, receipt.SearchAttempted);

        // The zero here is measured and not "unknown": the search took place and returned an empty list.
        Assert.Equal(0, receipt.CandidateCount);
        Assert.Equal(0, receipt.EligibleCount);

        // Nobody is chosen.
        Assert.Null(receipt.SelectedRecordAddress);

        // The final source is the dictionary fallback, and it is recorded as it is.
        Assert.Equal("executor-en_ru-fallback", receipt.FinalSource);

        // The reason for abstaining: there was a search, no suitable neighbours were found.
        Assert.Equal(
            TranslationNeighbourSearchReceipt.AbstentionNoEligibleNeighbour,
            receipt.AbstentionReason);
    }

    // ── Example 3 from the card: a legitimate neighbour is chosen ─────────────────────────────────────────

    [Fact]
    public void SelectedLawfulNeighbourReportsAttemptedPositiveCountsAndTheChosenRecordAddress()
    {
        // The memory has five far records and one near one; the near one lies last.
        var store = new TranslationKnnStore();
        for (var i = 1; i <= 5; i++)
            store.AddPair(QueryFullKey, $"alpha beta distant{i}", $"{DistantTarget} {i}");
        store.AddPair(QueryFullKey, NearSource, NearTarget);
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);

        // The same request as in example 2.
        var answer = executor.Execute(QueryWithoutKnownConcepts(), "general");

        // The answer was given by the neighbour search, and it is precisely the near record.
        Assert.Equal(NearTarget, answer.Text);
        Assert.Equal("executor-en_ru-ordinary-source-knn", answer.AdapterId);

        var receipt = Assert.IsType<TranslationNeighbourSearchReceipt>(answer.SearchReceipt);

        // There was an attempt.
        Assert.Equal(TranslationNeighbourSearchAttempt.ATTEMPTED, receipt.SearchAttempted);

        // There were candidates and there were admitted ones: the card requires "more than zero".
        Assert.NotNull(receipt.CandidateCount);
        Assert.True(receipt.CandidateCount > 0, $"кандидатов ожидалось больше нуля, получено {receipt.CandidateCount}");
        Assert.NotNull(receipt.EligibleCount);
        Assert.True(receipt.EligibleCount > 0, $"допустимых ожидалось больше нуля, получено {receipt.EligibleCount}");

        // The address of the chosen record is derived from the source of PRECISELY the near record.
        Assert.Equal(ExecutorUnit.NormalizeMapKey(NearSource), receipt.SelectedRecordAddress);

        // And this is not the address of the far record: the receipt distinguishes which record was chosen.
        Assert.NotEqual(ExecutorUnit.NormalizeMapKey(DistantSource), receipt.SelectedRecordAddress);

        // The final source is the neighbour search.
        Assert.Equal("executor-en_ru-ordinary-source-knn", receipt.FinalSource);

        // There was no abstaining, so there is no reason.
        Assert.Null(receipt.AbstentionReason);
    }

    // ── The card's control: "unknown" does not turn into "no" ─────────────────────────────

    [Fact]
    public void UnknownSearchAttemptIsItsOwnStateAndNeverReadsAsNotAttempted()
    {
        // The default value of the flag is "unknown". This is precisely the protection of the invariant:
        // an unfilled flag must read as "unknown" and not as "there was no search".
        Assert.Equal(TranslationNeighbourSearchAttempt.UNKNOWN, default(TranslationNeighbourSearchAttempt));

        // "Unknown" and "no" are different states, and one is not equal to the other.
        Assert.NotEqual(
            TranslationNeighbourSearchAttempt.NOT_ATTEMPTED,
            TranslationNeighbourSearchAttempt.UNKNOWN);

        // A receipt with an unknown flag is not obliged to say "no" in any of its fields:
        // with an unknown flag the numbers are empty and not zero.
        var unknownReceipt = new TranslationNeighbourSearchReceipt(
            default, null, null, null, null, null);
        Assert.Equal(TranslationNeighbourSearchAttempt.UNKNOWN, unknownReceipt.SearchAttempted);
        Assert.NotEqual(TranslationNeighbourSearchAttempt.NOT_ATTEMPTED, unknownReceipt.SearchAttempted);
        Assert.Null(unknownReceipt.CandidateCount);
        Assert.NotEqual(0, unknownReceipt.CandidateCount);

        // An answer to which nobody attached a receipt has no receipt. The absence
        // of a receipt is "unknown", and it must not be turned into "there was no search".
        var answerWithoutReceipt = new TranslationCandidate("любой текст", 0.5, "executor-en_ru-fallback");
        Assert.Null(answerWithoutReceipt.SearchReceipt);
    }

    // ── The control of card M05b: one extra physical call raises the counter by 1 ─────────

    [Fact]
    public void OneExtraPhysicalCallRaisesTheLedgerByOneAndLeavesDistinctPairsUnchanged()
    {
        var ledger = new TranslationSimilarityCallLedger();

        // The first physical call of the pair: one call, one distinct pair.
        TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta gamma", "alpha beta delta", TranslationSimilarityCallCategory.GRID, ledger);
        Assert.Equal(1, ledger.TotalCalls);
        Assert.Equal(1, ledger.DistinctPairCount);
        Assert.Equal(1, CountOf(ledger, TranslationSimilarityCallCategory.GRID));

        // THE SAME physical call of the same pair once more: this is precisely the card's control.
        TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta gamma", "alpha beta delta", TranslationSimilarityCallCategory.GRID, ledger);

        // The ledger has grown by exactly one call.
        Assert.Equal(2, ledger.TotalCalls);
        Assert.Equal(2, CountOf(ledger, TranslationSimilarityCallCategory.GRID));

        // And the number of distinct pairs has stayed the same: a repetition does not create a new pair.
        Assert.Equal(1, ledger.DistinctPairCount);

        // The order of the sides of a pair does not create a second "new" pair: the similarity measure is symmetric.
        TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta delta", "alpha beta gamma", TranslationSimilarityCallCategory.GRID, ledger);
        Assert.Equal(3, ledger.TotalCalls);
        Assert.Equal(1, ledger.DistinctPairCount);

        // The categories are separated: a call of another purpose does not get into the grid counter.
        TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta gamma", "alpha beta delta", TranslationSimilarityCallCategory.ORACLE, ledger);
        Assert.Equal(1, CountOf(ledger, TranslationSimilarityCallCategory.ORACLE));
        Assert.Equal(3, CountOf(ledger, TranslationSimilarityCallCategory.GRID));
        Assert.Equal(4, ledger.TotalCalls);

        // A REAL PRODUCT CONSUMER. The setup is chosen so that the expected number and
        // the real number of calls DIVERGE. The history is three records. There are two candidates: one
        // is completely new, the other repeats the FIRST record of the history.
        //
        // The new candidate is not similar to any record, so the admission loop examines the whole
        // history: three comparisons. The repeating candidate matches the very first record, and the loop
        // exits early: one comparison. The real expense is four physical calls.
        //
        // A consumer that adds the expected number in advance would give here two candidates times three
        // records, that is, six. It is precisely on this divergence that the control rests: if both
        // candidates examined the history whole, the expected product would match the real
        // number and the adding in advance would stay unnoticed.
        var productLedger = new TranslationSimilarityCallLedger();
        var admitted = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            [
                BuildPair("novel-1", "совершенно иные слова запроса"),
                BuildPair("repeat-1", "первая запись истории")
            ],
            ["первая запись истории", "вторая запись истории", "третья запись истории"],
            0.70,
            productLedger);

        // Only the new candidate is admitted; the repeating one is rejected by the near-duplicate rule.
        Assert.Equal("novel-1", Assert.Single(admitted).Id);

        // Exactly four admission comparisons really took place: 3 + 1 and not 2 × 3.
        Assert.Equal(4, productLedger.TotalCalls);
        Assert.Equal(4, CountOf(productLedger, TranslationSimilarityCallCategory.ADMISSION));
        Assert.Equal(4, productLedger.DistinctPairCount);
    }

    // ── The control: the reader of the ledger tells an unfamiliar category from a zero count ────────

    [Fact]
    public void LedgerReaderRefusesAnUnnamedCategoryInsteadOfAnsweringZero()
    {
        var ledger = new TranslationSimilarityCallLedger();

        // One real call of a named category, so that the ledger is not empty.
        TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta", "alpha gamma", TranslationSimilarityCallCategory.ADMISSION, ledger);

        // An enumeration value in this language is cast from any number, so nothing prevents
        // a reader from asking about a category that does not exist.
        var unnamedHigh = ledger.CallsFor((TranslationSimilarityCallCategory)999);

        // The answer must be a REFUSAL and not a confident zero: zero here is taken by the meaning
        // "there were no calls in this named category".
        Assert.False(unnamedHigh.IsSuccess);
        Assert.Equal(TranslationSimilarityCallLedger.UnknownCategoryErrorCode, unnamedHigh.ErrorCode);

        // The same rule for any other unnamed value, including a negative one.
        var unnamedNegative = ledger.CallsFor((TranslationSimilarityCallCategory)(-1));
        Assert.False(unnamedNegative.IsSuccess);
        Assert.Equal(TranslationSimilarityCallLedger.UnknownCategoryErrorCode, unnamedNegative.ErrorCode);

        // The real call of the named category is still read successfully: the refusal relates
        // only to the unfamiliar category and does not spoil the measurement.
        var named = ledger.CallsFor(TranslationSimilarityCallCategory.ADMISSION);
        Assert.True(named.IsSuccess);
        Assert.Equal(1, named.Value);
    }

    [Fact]
    public void LedgerReaderStillAnswersHonestZeroForANamedCategoryWithoutCalls()
    {
        var ledger = new TranslationSimilarityCallLedger();

        // One call is made in the admission category, while we ask about the edge category.
        TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta", "alpha gamma", TranslationSimilarityCallCategory.ADMISSION, ledger);

        // A named category without calls answers with SUCCESS and zero: this is a measured zero,
        // and it does not become a refusal.
        var edge = ledger.CallsFor(TranslationSimilarityCallCategory.EDGE);
        Assert.True(edge.IsSuccess);
        Assert.Equal(0, edge.Value);

        // The same for the other named categories in which there were no calls.
        foreach (var category in new[]
                 {
                     TranslationSimilarityCallCategory.GRID,
                     TranslationSimilarityCallCategory.ORACLE
                 })
        {
            var read = ledger.CallsFor(category);
            Assert.True(read.IsSuccess);
            Assert.Equal(0, read.Value);
        }

        // And on a completely empty ledger all four named categories give an honest zero.
        var emptyLedger = new TranslationSimilarityCallLedger();
        Assert.Equal(0, emptyLedger.TotalCalls);
        foreach (var category in Enum.GetValues<TranslationSimilarityCallCategory>())
        {
            var read = emptyLedger.CallsFor(category);
            Assert.True(read.IsSuccess);
            Assert.Equal(0, read.Value);
        }
    }

    // ── The control: the wrapper only counts and does not change a single value ─────────────────────

    [Fact]
    public void CountingWrapperChangesNoComputedValueWithOrWithoutTheLedger()
    {
        // One and the same pair of strings gives one and the same number with the ledger and without it.
        var withoutLedger = TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta gamma", "alpha beta delta");
        var withLedger = TranslationStructuredBatchBuilder.ComputeTokenOverlap(
            "alpha beta gamma",
            "alpha beta delta",
            TranslationSimilarityCallCategory.EDGE,
            new TranslationSimilarityCallLedger());
        Assert.Equal(withoutLedger, withLedger);

        // The product selection gives the same composition and the same order with the ledger and without it.
        TranslationTrainReadyPair[] candidates =
        [
            BuildPair("keep-1", "совершенно иные слова запроса"),
            BuildPair("drop-1", "первая запись истории"),
            BuildPair("keep-2", "ещё одни посторонние слова")
        ];
        string[] history = ["первая запись истории", "вторая запись истории"];

        var plain = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates, history, 0.70);
        var counted = TranslationStructuredBatchBuilder.FilterByTrainingHistoryUniqueness(
            candidates, history, 0.70, new TranslationSimilarityCallLedger());

        Assert.Equal(plain.Count, counted.Count);
        for (var i = 0; i < plain.Count; i++)
            Assert.Equal(plain[i].Id, counted[i].Id);

        // The candidate similar to the history is rejected in both runs: the rule has not changed.
        Assert.DoesNotContain(plain, pair => pair.Id == "drop-1");
        Assert.DoesNotContain(counted, pair => pair.Id == "drop-1");
    }

    // ── A stable lesson number: creation, storage, the receipt; the former memory, honestly ───────
    //
    // TWO THINGS ARE PROVEN, and they are inseparable, because both relate to one and the same field
    // of the receipt, the identity of the chosen lesson:
    //   1) two lessons with the SAME source text but different numbers are distinguishable both in the memory
    //      and in the receipt of the choice, while the address of the record is one and the same for them, that is, it is precisely
    //      the number that distinguishes them and not the address;
    //   2) a formerly saved snapshot WITHOUT an identity is read as before: the number comes out
    //      absent, the kind of identity honestly says "only the address of the record", and this is not a refusal.
    //
    // WHAT MAKES THIS TEST TURN RED. If passing the lesson number is removed at the place where a lesson is recorded, the contract
    // will stay the same, but two lessons with the same source will again become indistinguishable: the number
    // will come out empty, and the kind of identity will be "only the address of the record". Part 1 fails at the very first
    // check of the number of the chosen lesson.
    [Fact]
    public void StableLessonIdentityPassesCreationStorageAndReceiptWhileLegacyMemoryStaysHonest()
    {
        // All the expectations are written out here by hand, next to the source. Not one of them is obtained
        // by a call of the mechanism under check.
        const string firstLessonId = "lesson-alpha";
        const string secondLessonId = "lesson-beta";
        const string firstTarget = "ответ первого урока";
        const string secondTarget = "ответ второго урока";
        // Both lessons teach ONE AND THE SAME source text: this is the whole point of the test.
        const string sharedLessonSource = NearSource;
        // The address of the record that the product normalizer gives to this source: the text is already in lower
        // case and without punctuation, so the address matches the text itself. The value is written out
        // as a literal and not obtained by a call of the normalizer.
        const string sharedRecordAddress = "alpha beta gamma delta";
        // The former form of a snapshot record: zero means "there is no lesson identity in it".
        const int legacyEntryVersion = 0;
        // The new form of a snapshot record: one means "the record carries its own lesson number".
        const int entryVersionWithLessonIdentity = 1;

        // ── Part 1a: the lesson "alpha" is presented first ────────────────────────────────────────
        var (firstStore, firstExecutor) = TrainTwoLessonsSharingOneSource(
            sharedLessonSource,
            (firstLessonId, firstTarget),
            (secondLessonId, secondTarget));

        var firstAnswer = firstExecutor.Execute(QueryWithoutKnownConcepts(), "general");
        var firstReceipt = Assert.IsType<TranslationNeighbourSearchReceipt>(firstAnswer.SearchReceipt);

        // The actual values are printed BEFORE the assertions.
        _runLog.WriteLine(
            $"порядок «альфа, бета»: источник ответа={firstAnswer.AdapterId}; текст={firstAnswer.Text}; " +
            $"адрес записи={firstReceipt.SelectedRecordAddress}; номер урока={firstReceipt.SelectedLessonId ?? "пусто"}; " +
            $"род опознания={firstReceipt.SelectedLessonIdentity}; кандидатов={firstReceipt.CandidateCount}; " +
            $"допущенных={firstReceipt.EligibleCount}");

        // The answer was given precisely by the neighbour search and not by the early exact path and not by the dictionary.
        Assert.Equal("executor-en_ru-ordinary-source-knn", firstAnswer.AdapterId);
        Assert.Equal(firstTarget, firstAnswer.Text);
        Assert.Equal(TranslationNeighbourSearchAttempt.ATTEMPTED, firstReceipt.SearchAttempted);

        // THE MAIN ASSERTION. The receipt holds the REAL number of the chosen lesson, and the kind of identity
        // calls it a lesson number and not the address of a record.
        Assert.Equal(firstLessonId, firstReceipt.SelectedLessonId);
        Assert.Equal(TranslationSelectedLessonIdentityKind.LESSON_ID, firstReceipt.SelectedLessonIdentity);
        // And this is the number of precisely the chosen lesson and not of the second one: the numbers DISTINGUISH the lessons.
        Assert.NotEqual(secondLessonId, firstReceipt.SelectedLessonId);

        // The address of the record still remains the former address and does not prove the uniqueness of the lesson.
        Assert.Equal(sharedRecordAddress, firstReceipt.SelectedRecordAddress);

        // Both lessons lie in one cell and really came into the search together.
        Assert.NotNull(firstReceipt.CandidateCount);
        Assert.True(
            firstReceipt.CandidateCount >= 2,
            $"ожидалось не меньше двух кандидатов одного адреса, получено {firstReceipt.CandidateCount}");

        // ── Part 1b: the same source, the reverse order of presentation ────────────────────────
        var (_, reversedExecutor) = TrainTwoLessonsSharingOneSource(
            sharedLessonSource,
            (secondLessonId, secondTarget),
            (firstLessonId, firstTarget));

        var reversedAnswer = reversedExecutor.Execute(QueryWithoutKnownConcepts(), "general");
        var reversedReceipt = Assert.IsType<TranslationNeighbourSearchReceipt>(reversedAnswer.SearchReceipt);

        _runLog.WriteLine(
            $"порядок «бета, альфа»: текст={reversedAnswer.Text}; адрес записи={reversedReceipt.SelectedRecordAddress}; " +
            $"номер урока={reversedReceipt.SelectedLessonId ?? "пусто"}; род опознания={reversedReceipt.SelectedLessonIdentity}");

        // THIS IS WHY THE ADDRESS WAS NOT FIT: the address of the record is ONE AND THE SAME in both runs...
        Assert.Equal(sharedRecordAddress, reversedReceipt.SelectedRecordAddress);
        Assert.Equal(firstReceipt.SelectedRecordAddress, reversedReceipt.SelectedRecordAddress);
        // ...while the lesson number is DIFFERENT, and it is precisely what shows which lesson answered.
        Assert.Equal(secondLessonId, reversedReceipt.SelectedLessonId);
        Assert.NotEqual(firstReceipt.SelectedLessonId, reversedReceipt.SelectedLessonId);
        Assert.Equal(TranslationSelectedLessonIdentityKind.LESSON_ID, reversedReceipt.SelectedLessonIdentity);

        // ── Part 1c: STORAGE. The lesson number survives saving and loading ────────────────
        var savedState = firstStore.ExportCheckpoint();
        var savedRows = savedState.Entries
            .Where(entry => entry.Source == sharedLessonSource)
            .ToList();

        _runLog.WriteLine(
            "сохранённые записи этого источника: " + string.Join("; ", savedRows.Select(entry =>
                $"[адрес={entry.Signature}; номер={entry.LessonId ?? "пусто"}; форма={entry.EntryVersion}]")));

        // Each saved record of this source carries the number of its own lesson and the new form of a record.
        Assert.NotEmpty(savedRows);
        Assert.All(savedRows, entry => Assert.Equal(entryVersionWithLessonIdentity, entry.EntryVersion));
        Assert.Contains(savedRows, entry => entry.LessonId == firstLessonId);
        Assert.Contains(savedRows, entry => entry.LessonId == secondLessonId);

        // A fresh memory restored from this snapshot gives the same lesson number into the receipt.
        var reloadedStore = new TranslationKnnStore();
        reloadedStore.ImportCheckpoint(savedState);
        var reloadedExecutor = new ExecutorUnit(TranslationDirection.EN_RU, reloadedStore);
        var reloadedAnswer = reloadedExecutor.Execute(QueryWithoutKnownConcepts(), "general");
        var reloadedReceipt = Assert.IsType<TranslationNeighbourSearchReceipt>(reloadedAnswer.SearchReceipt);

        _runLog.WriteLine(
            $"после сохранения и загрузки: текст={reloadedAnswer.Text}; " +
            $"номер урока={reloadedReceipt.SelectedLessonId ?? "пусто"}; род опознания={reloadedReceipt.SelectedLessonIdentity}");

        Assert.Equal(firstLessonId, reloadedReceipt.SelectedLessonId);
        Assert.Equal(TranslationSelectedLessonIdentityKind.LESSON_ID, reloadedReceipt.SelectedLessonIdentity);

        // ── Part 2: a FORMER saved memory without an identity ──────────────────────────────
        // The record is assembled exactly the way the former writers assembled it: the signature, the source and the target,
        // three positional arguments. It has no identity field at all.
        var legacyStore = new TranslationKnnStore();
        legacyStore.ImportCheckpoint(new TranslationKnnStoreCheckpoint(
            [new TranslationKnnStoreEntryCheckpoint(QueryFullKey, sharedLessonSource, NearTarget)]));
        var legacyExecutor = new ExecutorUnit(TranslationDirection.EN_RU, legacyStore);

        var legacyAnswer = legacyExecutor.Execute(QueryWithoutKnownConcepts(), "general");
        var legacyReceipt = Assert.IsType<TranslationNeighbourSearchReceipt>(legacyAnswer.SearchReceipt);
        var legacyExport = legacyStore.ExportCheckpoint();
        var legacyRow = Assert.Single(legacyExport.Entries);

        _runLog.WriteLine(
            $"прежняя память: источник ответа={legacyAnswer.AdapterId}; текст={legacyAnswer.Text}; " +
            $"адрес записи={legacyReceipt.SelectedRecordAddress}; номер урока={legacyReceipt.SelectedLessonId ?? "пусто"}; " +
            $"род опознания={legacyReceipt.SelectedLessonIdentity}; форма сохранённой записи={legacyRow.EntryVersion}; " +
            $"номер в сохранённой записи={legacyRow.LessonId ?? "пусто"}");

        // The former memory is read AS BEFORE: a neighbour is found, the search gave the answer, this is NOT a refusal.
        Assert.Equal("executor-en_ru-ordinary-source-knn", legacyAnswer.AdapterId);
        Assert.Equal(NearTarget, legacyAnswer.Text);
        Assert.Equal(TranslationNeighbourSearchAttempt.ATTEMPTED, legacyReceipt.SearchAttempted);

        // Such a record has no lesson number, and it does not become an invented one.
        Assert.Null(legacyReceipt.SelectedLessonId);
        // The kind of identity says this DIRECTLY: only the address of the record is available, two
        // lessons with the same source cannot be told apart by it. The unknown did not turn into a definite answer.
        Assert.Equal(
            TranslationSelectedLessonIdentityKind.RECORD_ADDRESS_ONLY,
            legacyReceipt.SelectedLessonIdentity);
        // And this is not "unknown": the executor reported what exactly it has at its disposal.
        Assert.NotEqual(TranslationSelectedLessonIdentityKind.UNKNOWN, legacyReceipt.SelectedLessonIdentity);
        // The address of the record is still in place and is still useful to a human.
        Assert.Equal(sharedRecordAddress, legacyReceipt.SelectedRecordAddress);

        // A record of the former form that is saved back stays in the former form: neither a number nor the new
        // form of a record is added to it.
        Assert.Null(legacyRow.LessonId);
        Assert.Equal(legacyEntryVersion, legacyRow.EntryVersion);
    }

    // ── How the examples are built ────────────────────────────────────────────────────────────────

    // TrainTwoLessonsSharingOneSource teaches one unit two lessons with ONE AND THE SAME source
    // text and different numbers, in a given order of presentation. The lessons are submitted through the ordinary
    // training entry of the unit and not by substituting a ready state.
    private static (TranslationKnnStore Store, ExecutorUnit Executor) TrainTwoLessonsSharingOneSource(
        string sharedSource,
        (string LessonId, string Target) firstLesson,
        (string LessonId, string Target) secondLesson)
    {
        var store = new TranslationKnnStore();
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);
        TrainLessonWithIdentity(executor, firstLesson.LessonId, sharedSource, firstLesson.Target);
        TrainLessonWithIdentity(executor, secondLesson.LessonId, sharedSource, secondLesson.Target);
        return (store, executor);
    }

    // TrainLessonWithIdentity submits one lesson with a NAMED training row number. The lesson carries no word
    // mappings and no phrase mappings: otherwise the answer would be assembled by the dictionary before the neighbour search.
    private static void TrainLessonWithIdentity(
        ExecutorUnit executor, string exampleId, string sourceText, string chosenText)
        => executor.TrainOnExample(new TranslationLearningExample(
            ExampleId: exampleId,
            UnitId: "executor-en_ru",
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(sourceText, "en", "general"), LessonJsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(chosenText, 0.90, null), LessonJsonOptions),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("wrong answer", 0.31, null), LessonJsonOptions),
            RejectedType: "wrong_answer",
            SemanticSignature: "SVO|UNKNOWN",
            SourceId: "fix-127-stable-lesson-id",
            HeldOut: false));

    // CountOf reads the counter of a NAMED category and requires success: the reader of the ledger returns
    // an operation result envelope, because an unnamed category must receive a refusal
    // and not a zero. For a named category a refusal would be a defect, so it is not silent here.
    private static int CountOf(
        TranslationSimilarityCallLedger ledger, TranslationSimilarityCallCategory category)
    {
        // Reading the envelope: success is mandatory for any named category.
        var read = ledger.CallsFor(category);
        Assert.True(read.IsSuccess, "названная категория обязана читаться успешно; код отказа: " + read.ErrorCode);
        return read.Value;
    }

    // TrainExactLesson teaches the unit one lesson by its own training method, so that the exact
    // memory branch answers the same way as in the product and not from a substituted state.
    private static void TrainExactLesson(
        ExecutorUnit executor, string sourceText, string topicDomain, string chosenText)
    {
        // The parsing settings have the same composition as those with which the product itself reads a lesson: a single
        // converter of enumerations. The product's own holder is private inside the unit,
        // so the same set stands here as in the other tests of this project.
        var options = LessonJsonOptions;

        // The lesson is submitted through the ordinary training entry of the unit.
        executor.TrainOnExample(new TranslationLearningExample(
            ExampleId: "m05a-exact-lesson",
            UnitId: "executor-en_ru",
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(sourceText, "en", topicDomain), options),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(chosenText, 0.93, null), options),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("wrong answer", 0.31, null), options),
            RejectedType: "wrong_answer",
            SemanticSignature: "SVO|UNKNOWN",
            SourceId: "m05a-search-visit-proof",
            HeldOut: false));
    }

    // BuildPair assembles one training pair with the needed source side; the other fields do not
    // take part in the near-duplicate rule and are filled in purely for the completeness of the record.
    private static TranslationTrainReadyPair BuildPair(string id, string aSide)
        => new(
            Id: id,
            Source: "m05b-call-count-proof",
            Direction: "en_ru",
            PairFamily: "general",
            Prompt: aSide,
            ASide: aSide,
            Chosen: "правильный ответ",
            Rejected: "неправильный ответ",
            ValidationOutcome: "PASS",
            ValidationErrors: null,
            VerifiedRuleTags: null);

    // QueryWithoutKnownConcepts builds a request whose parse has NO known semantic
    // concepts: such a request goes into the ordinary branch of the direction with the source similarity threshold.
    private static SemanticTokenSequence QueryWithoutKnownConcepts()
    {
        // The words of the request are taken from its text, so that the address of the exact memory matches the lesson.
        var words = QuerySource.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        // Each word is a noun without a known semantic concept.
        var tokens = words
            .Select(word => new SemanticToken(
                Word: word,
                Lemma: word,
                Pos: TranslationPos.NOUN,
                Role: "DIRECT_OBJ",
                Concept: SemanticConcept.UNKNOWN))
            .ToArray();

        // The addresses of the parse are the same as those the memory uses in the search examples.
        return new SemanticTokenSequence(
            Pattern: SentencePattern.SVO,
            Tokens: tokens,
            PosBigrams: [],
            Signature: "SVO|UNKNOWN",
            PrefixSignature: "SVO|PREFIX-NOT-STORED",
            StructureSignature: "SVO|STRUCTURE-NOT-STORED",
            RuleTags: []);
    }
}
