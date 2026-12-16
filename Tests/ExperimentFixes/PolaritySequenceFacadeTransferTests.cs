// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using SemanticCompiler;
using SemanticCompiler.Prediction;
using Xunit.Abstractions;

// What is checked here, in human terms.
//
// This is the REMAINDER of the transfer of the record "Negation survives first-level compression" (the unified transfer
// registry, docs/plans/replanning-possible-diffs/fixes-based-on-experiments/01-registry.md,
// section "115. Negation survives first-level compression"). The first part of the transfer,
// the immutability of the set of negation words, is already published and is checked by a separate file about
// the stop-word exceptions; it is not repeated here.
//
// WHAT WAS WRONG. A training entry that preserves the negations "not" and "no" already existed,
// but the compiler had no trained responder that reads these words: the lesson of the experiment did not reach
// the public entry. There was nothing to check the transfer with, and a direct call of the internal count model in
// a test does not confirm the transfer; this is exactly what is recorded as the condition for finishing the work.
//
// WHAT IT BECAME. The compiler has one named owner of polarity sequences (the shared
// vocabulary, the legitimate within-file transitions and the trained direct count memory of pairs of adjacent words),
// and the facade has two new public methods: a training one and a reading one. All the checks below go only
// through these two public methods.
//
// WHY A DIRECT COUNT MODEL. On this set the general predictor would choose a single-word memory:
// there are 11 word identifiers and 10 distinct adjacent pairs, the average is (11 − 1) / 10 = 1 with a common threshold
// of three. The threshold is not lowered and the file set is not enlarged: this is a direct prohibition of the assignment.
//
// THE ACCEPTANCE CLARIFICATION OF 17 NOVEMBER: IT IS THE EMITTED WORD THAT IS CHECKED. In the original experiment "groundedness"
// meant only the presence of at least one transition of the cue and not the admissibility of the actually
// emitted word. So for each reading the following are checked SEPARATELY: the emitted word, the expected
// within-file transition (the stream truth), the match with the stream truth, the literal match with
// the card's reference and the groundedness. A single "grounded = yes" does not close the transfer.
//
// A KNOWN DEFECT OF THE REFERENCE IS PRESERVED. The card's literal reference for the cue "no" is "item", while
// the rule of cutting off endings gives "items" on the word "Items". This is a historical defect of the reference: it
// is not fitted to the product and is not rewritten. So on the three assigned readings the stream
// truth is expected to be 3 out of 3, and the literal match 2 out of 3.
//
// THE RUNS. The logs and the result files of the ACTUAL ANSWER CONTRACT, that is, of the cases that begin
// with "TheAnswerProjection", lie in the evidence directory artifacts/fbe/FIX-115-ACTUAL-ANSWER/attempt-0001:
// a green run of the class, three in-bounds deliberate corruptions with a byte-for-byte restore (choosing the expected word alphabetically;
// "learned" standing on the presence of any transition of the cue; removing the rule of the service boundary), a repeat of the first
// corruption after the table was split into named cases, a corruption of the two tightenings of the selection and of
// the predicate of the presence of transitions, and the final green runs. The register of the corruptions with hashes is in
// mutation-ledger.md of the same directory.
//
// _The former wording, preserved:_ "THE RUNS. The logs and the result files of this piece lie in
// the evidence directory artifacts/polarity-sequence-facade/attempt-0001: a green run of the class, two in-bounds
// corruptions with a restore (the common pass replaced by a pass over each file; a normalisation that removes
// 'not' and 'no' brought back into the query path) and the visibility of the cases by names." It describes the evidence of the FIRST
// part of the transfer, the public entry of the facade and one training pass, and does not relate to the cases of the
// actual answer contract.
public sealed class PolaritySequenceFacadeTransferTests
{
    // The output of the run: the five fields of each reading get into the results file of the run, so
    // the table of readings is evidence of the run itself and not rewritten by hand.
    private readonly ITestOutputHelper _output;

    public PolaritySequenceFacadeTransferTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // ── The four published files of the set ─────────────────────────────────────
    //
    // These are exactly the four sources that are assigned by the passport of experiment one hundred twenty and
    // published in its program (experiments-v2/RP01-MICRO/P12001/Program.cs, lines 52–58).
    // The set is not enlarged: four files, as recorded in the assignment.

    /// <summary>File one: the method name differs from the neighbouring one exactly by the negation "Not".</summary>
    private const string PublishedFileOne = "class A{void IsNotEmpty(){}}";

    /// <summary>File two: the second negation, "No", in the method name.</summary>
    private const string PublishedFileTwo = "class B{void HasNoItems(){}}";

    /// <summary>File three: a positive control without a negation.</summary>
    private const string PublishedFileThree = "class C{void SaveFile(){}}";

    /// <summary>File four: a second positive control without a negation.</summary>
    private const string PublishedFileFour = "class D{void LoadFile(){}}";

    /// <summary>All four files in the assigned order are the material of one training pass.</summary>
    private static IReadOnlyList<string> PublishedFourFiles =>
        [PublishedFileOne, PublishedFileTwo, PublishedFileThree, PublishedFileFour];

    /// <summary>
    /// Train the owner of polarity sequences exactly once through the public entry
    /// of the facade and return the facade together with the receipt of the training pass.
    /// </summary>
    private static (SemanticCompilerFacade Facade, PolaritySequenceTrainingReport Report)
        TrainedFacade()
    {
        var facade = new SemanticCompilerFacade();
        var trained = facade.TrainPolaritySequences(PublishedFourFiles);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        return (facade, trained.Value!);
    }

    // ── Case 1: the three assigned readings through the public entry ──────────────────

    /// <summary>
    /// The three assigned readings, not→empty, no→items, save→file, are performed through the public
    /// method of the facade, and for each of them are recorded separately the emitted word, the stream truth, the match with
    /// the stream truth, the literal match with the card's reference and the groundedness.
    /// </summary>
    [Fact]
    public void TheThreeAssignedReadings_GoThroughThePublicFacade_AndRecordTheAnswerApartFromTheSupport()
    {
        var (facade, report) = TrainedFacade();

        // The receipt of the training pass repeats the saved state of the former arm of the experiment
        // (results/attempt-0001/state/arm-B.counts.json) number for number: a vocabulary of eight words together
        // with the service boundary, eleven identifiers, ten counter updates, ten
        // distinct pairs and four legitimate within-file transitions.
        Assert.Equal(1, report.TrainingPassCount);
        Assert.Equal(4, report.FileCount);
        Assert.Equal(4, report.WordBearingFileCount);
        Assert.Equal(8, report.VocabularySize);
        Assert.Equal(11, report.TrainingSequenceLength);
        Assert.Equal(10, report.CountUpdates);
        Assert.Equal(10, report.UniqueBigramCount);
        Assert.Equal(4, report.LawfulFileLocalTransitionCount);

        // The three assigned readings: the cue, the card's literal reference and the expected word of the stream.
        var readings = new[]
        {
            (Prefix: "not",  LiteralGold: "empty", StreamTruth: "empty", LiteralMatches: true),
            (Prefix: "no",   LiteralGold: "item",  StreamTruth: "items", LiteralMatches: false),
            (Prefix: "save", LiteralGold: "file",  StreamTruth: "file",  LiteralMatches: true),
        };

        // The counters for the comparison with the historical numbers of the former arm.
        var streamTruthHits = 0;
        var literalHits = 0;

        foreach (var reading in readings)
        {
            // The reading goes ONLY through the public entry of the facade.
            var answered = facade.PredictPolarityContinuation(reading.Prefix);
            Assert.True(answered.IsSuccess, answered.ErrorMessage);
            var answer = answered.Value!;

            // Field one: the emitted word.
            Assert.Equal(reading.StreamTruth, answer.RawModelAnswer);

            // Field two: the expected within-file transition, that is, the stream truth.
            Assert.Equal(reading.StreamTruth, answer.ExpectedFileLocalContinuation);

            // Field three: the match of the emitted word with the stream truth.
            Assert.True(answer.MatchesExpectedFileLocalContinuation);

            // Field four: the literal match with the card's reference. For the cue "no"
            // a MISmatch is expected: the reference "item" against the actual "items".
            var literalMatch = string.Equals(
                answer.RawModelAnswer, reading.LiteralGold, StringComparison.Ordinal);
            Assert.Equal(reading.LiteralMatches, literalMatch);

            // Field five: the groundedness, that is, whether the ACTUAL pair "cue → emitted
            // word" is supported by a legitimate within-file transition. The former definition, "did the cue have
            // at least one observed transition", is revoked by the actual answer contract of
            // 17 November: the presence of other transitions of the cue does not support this answer.
            Assert.True(answer.IsLearnedAnswer);
            Assert.Equal(PolaritySequenceOwner.LearnedAnswerKind, answer.AnswerKind);

            // The service file boundary cannot be an answer in any of the three readings.
            Assert.False(answer.RawAnswerIsFileBoundaryMarker);

            // The five fields go into the output of the run: this is evidence of the run itself.
            _output.WriteLine(
                $"чтение «{reading.Prefix}»: выдано «{answer.RawModelAnswer}»; " +
                $"истина потока «{answer.ExpectedFileLocalContinuation}»; " +
                $"совпало с потоком {(answer.MatchesExpectedFileLocalContinuation ? "да" : "нет")}; " +
                $"буквально с эталоном «{reading.LiteralGold}» {(literalMatch ? "да" : "нет")}; " +
                $"обоснован {(answer.IsLearnedAnswer ? "да" : "нет")}");

            if (answer.MatchesExpectedFileLocalContinuation) streamTruthHits++;
            if (literalMatch) literalHits++;
        }

        // The outcome of the three readings: the stream truth 3 out of 3, the literal match 2 out of 3. The historical numbers
        // of the former arm on four readings are 4 out of 4 and 3 out of 4; the only literal
        // divergence is one and the same there and here: the reference defect "item" against "items".
        Assert.Equal(3, streamTruthHits);
        Assert.Equal(2, literalHits);
        _output.WriteLine(
            $"итог трёх назначенных чтений: истина потока {streamTruthHits} из 3, " +
            $"буквальный эталон {literalHits} из 3; " +
            "исторические числа прежнего плеча 4 из 4 и 3 из 4 на четырёх чтениях не переписаны");
    }

    // ── Case 2: an unknown word is an explicit refusal ──────────────────────────────

    /// <summary>
    /// The word is not in the vocabulary of the trained owner: the reader must refuse for a named reason and
    /// not emit a word with a zero counter.
    /// </summary>
    [Fact]
    public void AWordOutsideTheVocabulary_IsAnExplicitRefusal_NotAnAnswer()
    {
        var (facade, _) = TrainedFacade();

        // "database" is a real word that the query preparation does not discard, but it is not in the vocabulary
        // of the four published files.
        var answered = facade.PredictPolarityContinuation("database");

        // The refusal is explicit and with the exact code: there must be no substitution of an answer here.
        Assert.False(answered.IsSuccess);
        Assert.Equal(PolaritySequenceOwner.UnknownWordErrorCode, answered.ErrorCode);
        Assert.Null(answered.Value);
    }

    // ── Case 3: the memory is not trained, an explicit refusal ─────────────────────────────

    /// <summary>
    /// Before the training call the reader must refuse and not answer: a cold facade does not
    /// invent an answer.
    /// </summary>
    [Fact]
    public void BeforeAnyTrainingCall_TheReaderRefuses_InsteadOfAnswering()
    {
        var facade = new SemanticCompilerFacade();

        // The same public entry, but there has been no training yet.
        var answered = facade.PredictPolarityContinuation("not");

        // A refusal due to the untrained memory, with the exact code.
        Assert.False(answered.IsSuccess);
        Assert.Equal(PolaritySequenceOwner.NotTrainedErrorCode, answered.ErrorCode);
        Assert.Null(answered.Value);
    }

    // ── Case 4: a word without transitions is a default substitution ───────────────

    /// <summary>
    /// The word has an identifier in the vocabulary but not a single observed within-file transition.
    /// Such an answer must be NAMED a default substitution and must not count as learned.
    /// </summary>
    [Fact]
    public void AWordWithoutObservedTransitions_IsNamedADefaultSubstitution_NotALearnedAnswer()
    {
        var (facade, _) = TrainedFacade();

        // "empty" is the last word of the first file, so there is nothing after it inside the file.
        var answered = facade.PredictPolarityContinuation("empty");

        // This is not a refusal: an answer is returned, but it is called by its own name.
        Assert.True(answered.IsSuccess, answered.ErrorMessage);
        var answer = answered.Value!;

        // Such an answer does not count as grounded, and the kind of the answer is named directly.
        Assert.False(answer.IsLearnedAnswer);
        Assert.Equal(PolaritySequenceOwner.DefaultSubstitutionKind, answer.AnswerKind);

        // The cue has no stream truth at all, so there is nothing to match with.
        Assert.Equal(string.Empty, answer.ExpectedFileLocalContinuation);
        Assert.False(answer.MatchesExpectedFileLocalContinuation);

        // The human-readable explanation calls this a substitution and not an answer.
        Assert.Contains("подстановка по умолчанию", answer.Human, StringComparison.Ordinal);
    }

    // ── Case 5: a transition across the file boundary does not count as a learned lesson ───

    /// <summary>
    /// The service boundary between files does not turn into a useful cross-file lesson: there are exactly
    /// four legitimate transitions, one inside each file, and the last word of a file does not
    /// learn the first word of the next one.
    /// </summary>
    [Fact]
    public void TheServiceFileBoundary_DoesNotBecomeACrossFileLesson()
    {
        var (facade, report) = TrainedFacade();

        // There are four legitimate transitions. If there were no boundary, three cross-file transitions
        // "empty → no", "items → save" and "file → load" would be added to them.
        Assert.Equal(4, report.LawfulFileLocalTransitionCount);

        // The last word of the first file did not learn the first word of the second file.
        var afterEmpty = facade.PredictPolarityContinuation("empty");
        Assert.True(afterEmpty.IsSuccess, afterEmpty.ErrorMessage);
        Assert.NotEqual("no", afterEmpty.Value!.RawModelAnswer);
        Assert.False(afterEmpty.Value!.IsLearnedAnswer);

        // Instead of a cross-file word the count memory emits the service boundary, and this is visible in a separate
        // field: such a thing does not count as an answer.
        Assert.True(afterEmpty.Value!.RawAnswerIsFileBoundaryMarker);

        // The same at the junction of the second and third files: "items" did not learn "save".
        var afterItems = facade.PredictPolarityContinuation("items");
        Assert.True(afterItems.IsSuccess, afterItems.ErrorMessage);
        Assert.NotEqual("save", afterItems.Value!.RawModelAnswer);
        Assert.False(afterItems.Value!.IsLearnedAnswer);
    }

    // ── Case 6: the query preparation does not remove a negation ─────────────────────

    /// <summary>
    /// The reading path prepares the word by the same rule as the training, but the negation words
    /// are preserved in it. An ordinary stop word is still discarded: there are exactly
    /// two exceptions, and nothing else of the common set is touched.
    /// </summary>
    [Fact]
    public void TheQueryPath_KeepsNegation_ButStillDropsOrdinaryStopwords()
    {
        var (facade, _) = TrainedFacade();

        // Both negation words reach the memory and give a learned answer.
        foreach (var (negation, expected) in new[] { ("not", "empty"), ("no", "items") })
        {
            var answered = facade.PredictPolarityContinuation(negation);
            Assert.True(answered.IsSuccess, answered.ErrorMessage);
            Assert.True(answered.Value!.IsLearnedAnswer);
            Assert.Equal(expected, answered.Value!.RawModelAnswer);
        }

        // The letter case of the cue does not affect this: the training words arrive in lower case, and the query
        // is brought to the same form.
        var upperCase = facade.PredictPolarityContinuation("NOT");
        Assert.True(upperCase.IsSuccess, upperCase.ErrorMessage);
        Assert.Equal("not", upperCase.Value!.NormalizedPreviousWord);
        Assert.Equal("empty", upperCase.Value!.RawModelAnswer);

        // The query preparation discards an ordinary stop word, as in the training, and reports
        // this with a separate refusal code, not with the code of an unknown word.
        var ordinaryStopword = facade.PredictPolarityContinuation("the");
        Assert.False(ordinaryStopword.IsSuccess);
        Assert.Equal(PolaritySequenceOwner.QueryWordDroppedErrorCode, ordinaryStopword.ErrorCode);
    }

    // ── The actual answer contract: two tables of the pure projection ───────────────
    //
    // WHAT IS CHECKED HERE, IN HUMAN TERMS. Above, the whole path is checked: training, preparation,
    // memory, answer. Below, exactly the RULES of forming the answer are checked, and only they. So
    // both tables feed READY states to the pure construction of the answer: a ready vocabulary, ready
    // frequencies of legitimate within-file transitions and a ready word emitted by the memory. The model is not
    // called here even once: zero trainings, zero predictions, zero evaluations. This is the sufficient
    // acceptance of the remainder named by the project owner on 17 November.
    //
    // WHY THE RULES MUST BE CHECKED SEPARATELY. The two former defects were not in the memory but precisely in
    // the forming of the result. The first: the single expected word was chosen alphabetically, although
    // the trained memory chooses by frequency, so a legitimate most frequent answer received "did not match".
    // The second: "learned" stood on "the cue has at least one transition", and on this same flag
    // were built the kind of the answer and the explanation about the specific emitted word, while the flag of the service
    // boundary took no part in the classification at all, so the service boundary received the label
    // "learned". On the full path both defects are invisible: each of the three assigned cues has
    // exactly one transition inside a file, and there the choice by frequency coincides with the alphabetical choice.

    /// <summary>The shared vocabulary of the accepted state: the identifiers in the order of the first appearance of a word
    /// in the training concatenation, exactly as the product encoder assigns them.</summary>
    private static Dictionary<string, int> AcceptedVocabulary => new(StringComparer.Ordinal)
    {
        ["not"] = 0,                                     // The first word of the first file.
        ["empty"] = 1,                                   // The second word of the first file.
        [PolaritySequenceOwner.FileBoundaryWord] = 2,    // The service boundary between files.
        ["no"] = 3,                                      // The first word of the second file.
        ["items"] = 4,                                   // The second word of the second file.
        ["save"] = 5,                                    // The first word of the third file.
        ["file"] = 6,                                    // The second word of the third file.
        ["load"] = 7,                                    // The first word of the fourth file.
    };

    /// <summary>The four legitimate within-file transitions of the accepted state, one inside
    /// each of the four published files.</summary>
    private static Dictionary<(string Previous, string Next), int> AcceptedFileLocalCounts => new()
    {
        [("not", "empty")] = 1,                          // File one: the negation reached the word.
        [("no", "items")] = 1,                           // File two: the second negation.
        [("save", "file")] = 1,                          // File three: the positive control.
        [("load", "file")] = 1,                          // File four: the second control.
    };

    /// <summary>A ready state with SEVERAL continuations of one cue. It is on such a
    /// state that both defects are visible; the identifiers are picked so that breaking a tie by the
    /// smaller identifier differs from the alphabetical choice.</summary>
    private static Dictionary<string, int> MultiContinuationVocabulary => new(StringComparer.Ordinal)
    {
        ["save"] = 0,                                    // A cue with two continuations of different frequency.
        ["zoo"] = 1,                                     // The more frequent continuation, but the last one in the alphabet.
        ["apple"] = 2,                                   // The less frequent continuation, but the first one in the alphabet.
        ["hold"] = 3,                                    // A cue with two continuations of EQUAL frequency.
        ["zebra"] = 4,                                   // The smaller identifier on a tie, the last one in the alphabet.
        ["alpha"] = 5,                                   // The larger identifier on a tie, the first one in the alphabet.
        ["load"] = 6,                                    // A vocabulary word to which there is no transition from "save" at all.
    };

    /// <summary>The frequencies of the same state: for "save" the frequencies differ, for "hold" they are equal.</summary>
    private static Dictionary<(string Previous, string Next), int> MultiContinuationCounts => new()
    {
        [("save", "zoo")] = 2,                           // The most frequent legitimate transition of the cue "save".
        [("save", "apple")] = 1,                         // A legitimate but less frequent transition of the same cue.
        [("hold", "zebra")] = 2,                         // An equal frequency, the smaller vocabulary identifier.
        [("hold", "alpha")] = 2,                         // An equal frequency, the larger vocabulary identifier.
    };

    // ── Table 1: the expected word by frequency, and the support by the actual pair ──
    //
    // WHY THE TABLE IS SPLIT INTO THREE NAMES. At first all the rows went as one case, and under the corruption
    // "choosing the expected word alphabetically" the check ended at the very first failed assertion:
    // the main case of the contract turned red, while the row of equal frequencies and the row "support is a separate
    // property" received no verdict of their own at all. The rule of breaking a tie by the smaller
    // vocabulary identifier is a named requirement of the project owner, so it must have
    // ITS OWN red verdict and not stay green behind someone else's back. The expectations and the values
    // did not change in a single row during the split: the assertions are moved into the common method below,
    // so all three cases check exactly the same fields by exactly the same comparisons.

    /// <summary>
    /// One row of the pure projection table: one call on a ready state and six separate
    /// assertions. A common method, so that splitting the table into named cases changes not a single
    /// expectation and not a single comparison.
    /// </summary>
    private void AssertOneProjectionRow(
        string name,                                                        // The human-readable name of the row for the output of the run.
        IReadOnlyDictionary<string, int> vocabulary,                        // The ready vocabulary of the state.
        IReadOnlyDictionary<(string Previous, string Next), int> counts,    // The ready within-file frequencies.
        string query,                                                       // The cue word of this row.
        string raw,                                                         // The word that the memory "emitted".
        string expected,                                                    // Which expected word must come out.
        bool supported,                                                     // Whether the actual pair must be supported.
        bool matches)                                                       // Whether the emitted word must match the expected one.
    {
        // One call of the pure projection on a ready state.
        var answer = PolaritySequenceOwner.BuildContinuationAnswer(
            query, query, raw, vocabulary, counts);

        // The raw answer of the memory is passed on as it is: there is no substitution by the expected word.
        Assert.Equal(raw, answer.RawModelAnswer);

        // The single expected word is chosen by frequency, a tie by the identifier.
        Assert.Equal(expected, answer.ExpectedFileLocalContinuation);

        // The match compares the emitted word precisely with this frequency-based expected word.
        Assert.Equal(matches, answer.MatchesExpectedFileLocalContinuation);

        // The support of the actual pair is its own separate field, not derived from the match.
        Assert.Equal(supported, answer.IsLearnedAnswer);

        // The kind of the answer follows the support of the actual pair.
        Assert.Equal(
            supported
                ? PolaritySequenceOwner.LearnedAnswerKind
                : PolaritySequenceOwner.DefaultSubstitutionKind,
            answer.AnswerKind);

        // There is no service boundary in any row of this table.
        Assert.False(answer.RawAnswerIsFileBoundaryMarker);

        // The row of the table goes into the output of the run: this is evidence of the run itself.
        _output.WriteLine(
            $"{name}: выдано «{answer.RawModelAnswer}»; " +
            $"ожидаемое по частоте «{answer.ExpectedFileLocalContinuation}»; " +
            $"совпало {(answer.MatchesExpectedFileLocalContinuation ? "да" : "нет")}; " +
            $"поддержана фактическая пара {(answer.IsLearnedAnswer ? "да" : "нет")}");
    }

    /// <summary>
    /// The main case of the contract: the single expected word is chosen by the highest
    /// within-file frequency. The three former fixed results enter here AS DATA:
    /// the model is not called for them.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_PicksTheMostFrequentFileLocalContinuationAsTheExpectedWord()
    {
        // The three former fixed results, as data of the accepted state.
        AssertOneProjectionRow(
            "закреплённое чтение not→empty",
            AcceptedVocabulary, AcceptedFileLocalCounts,
            query: "not", raw: "empty", expected: "empty", supported: true, matches: true);
        AssertOneProjectionRow(
            "закреплённое чтение no→items",
            AcceptedVocabulary, AcceptedFileLocalCounts,
            query: "no", raw: "items", expected: "items", supported: true, matches: true);
        AssertOneProjectionRow(
            "закреплённое чтение save→file",
            AcceptedVocabulary, AcceptedFileLocalCounts,
            query: "save", raw: "file", expected: "file", supported: true, matches: true);

        // The main case of the contract: the more frequent continuation is a legitimate answer, and it is this one that
        // must become the expected word. An alphabetical choice would give "apple" here and would declare
        // the legitimate answer "zoo" mismatched.
        AssertOneProjectionRow(
            "частотное ожидаемое: save→zoo при zoo:2 и apple:1",
            MultiContinuationVocabulary, MultiContinuationCounts,
            query: "save", raw: "zoo", expected: "zoo", supported: true, matches: true);
    }

    /// <summary>
    /// The second half of the same rule under its own name: with EQUAL frequencies the smaller
    /// vocabulary identifier decides and not the alphabet. By the alphabet "alpha" would win here.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_BreaksAFrequencyTieByTheSmallerVocabularyIdentifier()
    {
        // The frequencies of "zebra" and "alpha" are equal, the identifier of "zebra" is smaller, in the alphabet it is last.
        AssertOneProjectionRow(
            "равенство частот: hold→zebra при zebra:2 и alpha:2",
            MultiContinuationVocabulary, MultiContinuationCounts,
            query: "hold", raw: "zebra", expected: "zebra", supported: true, matches: true);
    }

    /// <summary>
    /// The support of the actual pair is a SEPARATE property under its own name: a legitimate but not the most
    /// frequent answer is supported, and at the same time it does not match the single expected word.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_KeepsActualPairSupportApartFromMatchingTheExpectedWord()
    {
        // "apple" is a legitimate transition of the cue "save", but the most frequent one leads to "zoo".
        AssertOneProjectionRow(
            "поддержка отдельно от совпадения: save→apple законен, но не самый частый",
            MultiContinuationVocabulary, MultiContinuationCounts,
            query: "save", raw: "apple", expected: "zoo", supported: true, matches: false);
    }

    /// <summary>
    /// A MANDATORY OBSERVATION OF THE CONTRACT under its own name: the branch of an unsupported answer does not lie. Before the
    /// change it was reached only with a real absence of transitions, so the former text
    /// about "there is not a single transition" was true. After the change it is reachable here too: the cue
    /// "save" has two transitions, while the emitted word "load" is not supported and is not the boundary.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_DoesNotClaimAbsentTransitionsWhenTheAnswerIsMerelyUnsupported()
    {
        // A ready state: the cue has two live transitions, the emitted word is not listed among them.
        var unsupportedWithTransitionsPresent = PolaritySequenceOwner.BuildContinuationAnswer(
            "save", "save", "load", MultiContinuationVocabulary, MultiContinuationCounts);

        // This is neither a refusal nor the boundary: an ordinary vocabulary word without an observed pair.
        Assert.False(unsupportedWithTransitionsPresent.RawAnswerIsFileBoundaryMarker);

        // The actual pair is not supported, so this does not count as a learned answer.
        Assert.False(unsupportedWithTransitionsPresent.IsLearnedAnswer);
        Assert.Equal(
            PolaritySequenceOwner.DefaultSubstitutionKind,
            unsupportedWithTransitionsPresent.AnswerKind);

        // The cue has an expected word, and there is no match with it.
        Assert.Equal("zoo", unsupportedWithTransitionsPresent.ExpectedFileLocalContinuation);
        Assert.False(unsupportedWithTransitionsPresent.MatchesExpectedFileLocalContinuation);

        // The explanation names the REAL reason, the unsupported pair.
        Assert.Contains(
            "пара «save → load» внутри файла не наблюдалась",
            unsupportedWithTransitionsPresent.Human,
            StringComparison.Ordinal);

        // And it says directly that the cue has transitions.
        Assert.Contains("переходы есть", unsupportedWithTransitionsPresent.Human, StringComparison.Ordinal);

        // The main assertion of the contract: the explanation does NOT claim an absence of transitions.
        Assert.DoesNotContain("ни одного", unsupportedWithTransitionsPresent.Human, StringComparison.Ordinal);

        _output.WriteLine(
            "неподдержанный ответ при наличии переходов: " +
            unsupportedWithTransitionsPresent.Human);
    }

    // ── The acceptance of the repair: two tightenings of the selection of transitions ─────────────────────
    //
    // An independent check found two asymmetric conditions: the expected word was selected WITHOUT
    // the requirement of a positive counter, whereas the support required it; and the presence of transitions
    // of the cue was derived from the expected word being non-empty instead of an honest predicate. From the product
    // neither the one nor the other is reachable: the product preparation creates neither zero records nor
    // empty words. But the pure projection is now called separately, and a future caller may
    // feed both the one and the other; this is what the rules protect from. Both cases below work on ready
    // states: zero trainings, zero predictions, zero evaluations.

    /// <summary>
    /// A transition record with a ZERO counter is not a transition: it must not be called the most frequent one,
    /// and the emitted word must not "match" an unobserved expected word.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_DoesNotNameANeverObservedTransitionAsTheMostFrequent()
    {
        // The ready state of this case: the cue "save" does have a RECORD of a transition to "ghost", but
        // the counter is zero: such a transition was not observed inside a file even once.
        var vocabulary = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["save"] = 0,                       // The cue.
            ["ghost"] = 1,                      // A continuation that was not observed even once.
        };
        var counts = new Dictionary<(string Previous, string Next), int>
        {
            [("save", "ghost")] = 0,            // There is a record, there are zero observations.
        };

        // The same unobserved pair is fed as the emitted word: it is here that formerly
        // "matched but not learned" could come out.
        var answer = PolaritySequenceOwner.BuildContinuationAnswer(
            "save", "save", "ghost", vocabulary, counts);

        // An unobserved transition does not become the expected word: there is no expected word here.
        Assert.Equal(string.Empty, answer.ExpectedFileLocalContinuation);

        // So there can be no match either: there is nothing to compare with.
        Assert.False(answer.MatchesExpectedFileLocalContinuation);

        // The unobserved pair has no support, so this does not count as a learned answer.
        Assert.False(answer.IsLearnedAnswer);
        Assert.Equal(PolaritySequenceOwner.DefaultSubstitutionKind, answer.AnswerKind);

        // And the explanation does not call a transition that was not observed the most frequent one.
        Assert.DoesNotContain("самый частый ведёт в", answer.Human, StringComparison.Ordinal);

        _output.WriteLine($"запись с нулевым счётчиком: {answer.Human}");
    }

    /// <summary>
    /// An observed continuation may itself be an empty string. There IS a transition in that case, and the explanation
    /// has no right to claim that no transitions of the cue were observed.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_DoesNotClaimAbsentTransitionsWhenAnObservedNextWordIsEmpty()
    {
        // A ready state: the continuation of the cue "save" is an empty word, observed twice.
        var vocabulary = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["save"] = 0,                       // The cue.
            [""] = 1,                           // The observed continuation is an empty word.
            ["load"] = 2,                       // A vocabulary word; there is no transition from "save" to it.
        };
        var counts = new Dictionary<(string Previous, string Next), int>
        {
            [("save", "")] = 2,                 // There is a transition, and it was observed twice.
        };

        // The emitted word is an ordinary vocabulary word without an observed pair, and this is not the boundary.
        var answer = PolaritySequenceOwner.BuildContinuationAnswer(
            "save", "save", "load", vocabulary, counts);

        // The cue has a transition, so the explanation must say this directly.
        Assert.Contains("переходы есть", answer.Human, StringComparison.Ordinal);

        // And it must not claim an absence of transitions: deriving it from the expected word being non-empty lies here.
        Assert.DoesNotContain("ни одного", answer.Human, StringComparison.Ordinal);

        // The observed continuation itself is an empty string, and this is visible in the field of the expected word.
        Assert.Equal(string.Empty, answer.ExpectedFileLocalContinuation);

        // The actual pair is not supported, there is no service boundary here.
        Assert.False(answer.IsLearnedAnswer);
        Assert.False(answer.RawAnswerIsFileBoundaryMarker);

        _output.WriteLine($"пустое наблюдённое продолжение: {answer.Human}");
    }

    // ── Table 2: the service boundary is a separate reason and not a learned answer ──

    /// <summary>
    /// The same pure projection on a ready state where the memory emitted the service file boundary while the cue
    /// has a live legitimate transition. The boundary must be unsupported and named as a SEPARATE
    /// reason, and not passed off as a learned answer and not explained by a false absence of transitions.
    /// </summary>
    [Fact]
    public void TheAnswerProjection_NeverCallsTheServiceFileBoundaryALearnedAnswer()
    {
        // A ready state: the cue "not" has a legitimate transition to "empty", while the emitted word
        // turned out to be the service file boundary. It is in this very case that the former rule gave
        // the boundary the label "learned". The model is not called here.
        var answer = PolaritySequenceOwner.BuildContinuationAnswer(
            "not", "not", PolaritySequenceOwner.FileBoundaryWord,
            AcceptedVocabulary, AcceptedFileLocalCounts);

        // The service boundary is visible by a separate flag, as before.
        Assert.True(answer.RawAnswerIsFileBoundaryMarker);

        // But it NEVER counts as a learned answer now.
        Assert.False(answer.IsLearnedAnswer);
        Assert.Equal(PolaritySequenceOwner.DefaultSubstitutionKind, answer.AnswerKind);

        // The raw answer of the memory is not substituted by the expected word.
        Assert.Equal(PolaritySequenceOwner.FileBoundaryWord, answer.RawModelAnswer);

        // The legitimate transition of the cue is preserved as the expected word, and there is no match.
        Assert.Equal("empty", answer.ExpectedFileLocalContinuation);
        Assert.False(answer.MatchesExpectedFileLocalContinuation);

        // The explanation names precisely the boundary as the reason: this is the separate reason.
        Assert.Contains("служебную границу файлов", answer.Human, StringComparison.Ordinal);

        // And it does not lie about an absence of transitions for a cue that has a transition.
        Assert.DoesNotContain("ни одного", answer.Human, StringComparison.Ordinal);

        _output.WriteLine($"служебная граница при живом переходе подсказки: {answer.Human}");
    }
}
