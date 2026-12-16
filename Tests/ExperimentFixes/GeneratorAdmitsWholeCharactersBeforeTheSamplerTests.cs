// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// ACCEPTANCE OF THE TRANSFER "generation preserves a whole answer in Unicode encoding"
// (item M02b of the addressed plan; the human name is "the state of the answer bytes in the
// generator").
//
// What is checked, in human terms. The model outputs an answer one token id at a time,
// while one Russian letter takes two bytes, a currency sign three, a composite character
// four. Formerly it was possible to choose an id that STARTS a character and stop
// there: the answer broke off in the middle of a character, and trimming the tail after the fact
// simply threw the fragment away. Now unfit continuations are removed BEFORE the choice,
// so there is nothing to break off.
//
// Four requirements of the assignment, with one decisive check for each:
//   1. the admission is applied BEFORE the sampler, not after it;
//   2. the end-of-answer token stays allowed exactly where it is legitimate;
//   3. at the last step a token that requires a continuation must not be chosen;
//   4. the rule works by the ACTUAL bytes of the encoding, not by the Latin
//      range: a filter by the Latin range is directly forbidden.
//
// Four behaviour checks: ordinary generation; unknown ids; finiteness;
// cost.
//
// Why the comparisons are EXACT. All the numbers below are counts of candidates, of walks
// over the vocabulary and of sampler calls, that is, integers that either match
// or do not. There is no comparison tolerance anywhere here, and so there is no question whether
// the value to be distinguished is larger than the tolerance.
//
// Abbreviations at first use. UTF-8 (Unicode Transformation Format,
// 8-bit: writing Unicode characters as a chain of bytes of variable length). BPE (Byte
// Pair Encoding: a vocabulary that merges frequent byte pairs into one id).

namespace LlmFromScratch.Tests.ExperimentFixes;

using Inference;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Caching;
using TransformerModel.Config;

public sealed class GeneratorAdmitsWholeCharactersBeforeTheSamplerTests
{
    // The size of the byte codec vocabulary: the token id equals the byte number.
    private const int ByteCodecVocabularySize = 256;

    // The leading byte of the letter "ж": by itself it is not a character, it requires one continuation.
    private const int CyrillicZheLeadByte = 208;
    // The continuation byte of the letter "ж": illegitimate at the start of an answer, legitimate after 208.
    private const int CyrillicZheContinuationByte = 182;
    // The Latin "A": a finished single-byte character.
    private const int LatinCapitalA = 65;

    // How many ids of the byte vocabulary are admissible with a WHOLE state of the answer, when
    // no fewer than THREE steps remain in reserve. The composition is computed by the UTF-8 rules, not fitted:
    // 128 single-byte characters (from 0x00 to 0x7F), 30 leading bytes of two-byte characters
    // (from 0xC2 to 0xDF), 16 leading bytes of three-byte ones (from 0xE0 to 0xEF) and 5 leading
    // bytes of four-byte ones (from 0xF0 to 0xF4). In total 179.
    private const int AdmittedOnCompleteStateWithWholeBudget = 179;

    // The same WHOLE state, but EXACTLY ONE step remains in reserve: there is no longer time to complete
    // the starts of three- and four-byte characters, so 128 single-byte ones and
    // 30 starts of two-byte ones remain. In total 158. The difference 179 − 158 = 21 is the price of the
    // remaining budget rule: 16 three-byte starts plus 5 four-byte ones.
    private const int AdmittedOnCompleteStateWithOneStepLeft = 158;

    // How many of these 179 lie BEYOND the Latin range: 30 + 16 + 5. This number is what proves
    // that the rule is not a filter by the Latin range.
    private const int AdmittedBeyondLatinOnCompleteState = 51;

    // How many ids are admissible with an INCOMPLETE character: exactly the continuation bytes,
    // from 0x80 to 0xBF, that is, 64 ids, and all of them are beyond the Latin range.
    private const int AdmittedOnPendingState = 64;

    // ── Harness ──────────────────────────────────────────────────────────────

    // A byte vocabulary without merges: 256 single-byte entries.
    private static BpeTokenizer ByteCodecVocabulary()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abc", ByteCodecVocabularySize);
        return tokenizer;
    }

    // A trained vocabulary with Russian text: it has BPE merges, that is, whole characters and
    // pieces of words live far beyond id 127.
    private static BpeTokenizer VocabularyWithCyrillicMerges()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(
            "плюс минус плюс минус знак разности результата плюс минус " +
            "sign of difference result plus minus plus minus " +
            "плюс минус плюс минус знак знак знак разность разность",
            400);
        return tokenizer;
    }

    // A tiny model configuration: here it is only a carrier of the shape of the logit vector.
    private static ModelConfig TinyConfig(int vocabSize) => new()
    {
        VocabSize = vocabSize,
        ContextLen = 128,
        HiddenDim = 32,
        NumLayers = 2,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 64
    };

    // A generator that reads exactly the given stream of ids and REMEMBERS the logit vector
    // received by the sampler at each step. The remembered vector is the proof that
    // the admission is applied BEFORE the sampler: the closed candidates are visible already at the sampler's input.
    private static TextGenerator GeneratorCapturingSamplerInput(
        BpeTokenizer tokenizer, int[] stream, List<float[]> capturedLogits,
        // The MODEL's vocabulary size is set separately: it can be larger than the tokenizer's vocabulary,
        // and then ids with no bytes behind them get among the candidates.
        int? modelVocabularySize = null)
    {
        var index = 0;
        return new TextGenerator(
            new LlmModel(TinyConfig(modelVocabularySize ?? tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            (logits, _, _, _, _) =>
            {
                // A copy of the sampler's input: later its numbers are compared with the expectation.
                capturedLogits.Add((float[])logits.Data.Clone());
                // The stream of ids is set by the test, not by the model.
                return stream[Math.Min(index++, stream.Length - 1)];
            });
    }

    // A generator with the product's REAL numeric sampler: it respects closed candidates,
    // because a closed candidate receives minus infinity.
    private static TextGenerator GeneratorWithProductSampler(BpeTokenizer tokenizer, ModelConfig config)
        => new(new LlmModel(config), tokenizer);

    // How many numbers of the vector are NOT closed, that is, how many candidates passed the admission.
    private static int AdmittedCount(float[] logits)
        => logits.Count(float.IsFinite);

    // How many admitted candidates lie beyond the Latin range.
    private static int AdmittedBeyondLatin(float[] logits)
        => Enumerable.Range(0, logits.Length).Count(id => id >= 0x80 && float.IsFinite(logits[id]));

    // How many admitted candidates lie INSIDE the Latin range.
    private static int AdmittedInsideLatin(float[] logits)
        => Enumerable.Range(0, logits.Length).Count(id => id < 0x80 && float.IsFinite(logits[id]));

    // ── Requirement 1: the admission is applied BEFORE the sampler ─────────────

    [Fact]
    public void Requirement1_TheAdmissionReachesTheSamplerInputItself()
    {
        // The stream is the legitimate letter "ж": the leading byte, then its continuation.
        var tokenizer = ByteCodecVocabulary();
        var captured = new List<float[]>();

        var answer = GeneratorCapturingSamplerInput(
            tokenizer, [CyrillicZheLeadByte, CyrillicZheContinuationByte], captured)
            .GenerateWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7, CancellationToken.None);

        // The sampler is called once per step: the admission did not add a single extra call.
        Assert.Equal(2, captured.Count);

        // DECISIVE. At the FIRST step the continuation byte 182 is already closed at the sampler's input: so
        // the selection happened BEFORE the choice, not after it. If the admission stood after the sampler or did not
        // stand at all, there would be an ordinary measured number here.
        Assert.False(float.IsFinite(captured[0][CyrillicZheContinuationByte]));
        // And the leading byte 208 is open at the first step: it legitimately starts a character.
        Assert.True(float.IsFinite(captured[0][CyrillicZheLeadByte]));

        // DECISIVE AND AGAINST A FILTER BY THE LATIN RANGE. At the SECOND step the very same id 182 is now
        // OPEN, because now it completes the letter "ж". One and the same id is closed at
        // the start of a character and open after the leading byte: no filter by an id range
        // can behave this way.
        Assert.True(float.IsFinite(captured[1][CyrillicZheContinuationByte]));

        // And the answer came whole and exactly the right one.
        Assert.Equal("ж", answer);
    }

    // ── Requirement 2: the rule of the end-of-answer token ─────────────────────

    [Fact]
    public void Requirement2_TheCallerEndMarkerIsClosedOnlyWhenItWouldLeaveTheAnswerUnfinished()
    {
        // The end-of-answer token is taken from the CALLER: the vocabulary itself has none at all. So
        // the rule is checked on the passed value, not on a property of the vocabulary.
        Assert.Null(ByteCodecVocabulary().EosToken);

        // The two runs differ in EXACTLY one thing: whether an end-of-answer token is passed. The stream, the length,
        // the temperature and the seed are the same, so the difference in the sampler's input is explained
        // only by the end token rule.
        var withoutMarker = new List<float[]>();
        GeneratorCapturingSamplerInput(ByteCodecVocabulary(), [LatinCapitalA, LatinCapitalA], withoutMarker)
            .GenerateDetailedWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7, null, CancellationToken.None);

        var withMarker = new List<float[]>();
        GeneratorCapturingSamplerInput(ByteCodecVocabulary(), [LatinCapitalA, LatinCapitalA], withMarker)
            .GenerateDetailedWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7,
                CyrillicZheLeadByte, CancellationToken.None);

        // Without an end token the leading byte 208 is OPEN at the first step: it is a legitimate continuation,
        // the character can still be completed at the next step.
        Assert.True(float.IsFinite(withoutMarker[0][CyrillicZheLeadByte]));

        // DECISIVE. The same id 208, declared the end-of-answer token, is CLOSED at the same first step:
        // the output stops right after the end token, so an incomplete character is not admissible
        // at it.
        Assert.False(float.IsFinite(withMarker[0][CyrillicZheLeadByte]));

        // And the reverse side of the same rule: the end token does NOT become inadmissible simply
        // because it is the end token. A legitimate single-byte end token is open and works.
        var lawfulMarker = new List<float[]>();
        var receipt = GeneratorCapturingSamplerInput(
            ByteCodecVocabulary(), [LatinCapitalA, LatinCapitalA], lawfulMarker)
            .GenerateDetailedWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7,
                LatinCapitalA, CancellationToken.None);

        // The end token is open at the sampler's input…
        Assert.True(float.IsFinite(lawfulMarker[0][LatinCapitalA]));
        // …it is chosen, and the output stopped precisely on it, not on the length limit.
        Assert.Equal("EOS", receipt.StopReason);
        // The answer is complete and exactly one token long: the second step did not take place.
        Assert.Equal("A", receipt.Text);
        Assert.Equal(1, receipt.GeneratedTokenCount);
        // Not a single discarded byte: the boundary fell between characters.
        Assert.Equal(0, receipt.HeldBackByteCount);
    }

    // ── Requirement 3: the rule of the last step ───────────────────────────────

    [Fact]
    public void Requirement3_OnTheLastStepACharacterStartThatNeedsContinuationIsClosed()
    {
        var tokenizer = ByteCodecVocabulary();
        var captured = new List<float[]>();

        // The answer length is two tokens: the first step is not the last, the second is the last.
        var answer = GeneratorCapturingSamplerInput(
            tokenizer, [LatinCapitalA, LatinCapitalA], captured)
            .GenerateWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7, CancellationToken.None);

        // At a step that is NOT the last the leading byte 208 is open: it can still be completed.
        Assert.True(float.IsFinite(captured[0][CyrillicZheLeadByte]));

        // DECISIVE. At the LAST step the same leading byte is CLOSED: there would be nothing
        // left to continue it with, and the answer would break off in the middle of a character.
        Assert.False(float.IsFinite(captured[1][CyrillicZheLeadByte]));
        // But a finished single-byte character is open at the last step.
        Assert.True(float.IsFinite(captured[1][LatinCapitalA]));

        // At the last step with a whole state exactly the finished single-byte characters are admitted.
        Assert.Equal(128, AdmittedCount(captured[1]));

        // The answer is whole.
        Assert.Equal("AA", answer);
    }

    // ── Requirement 4: the rule goes by the bytes of the encoding, not by the Latin range ──

    [Fact]
    public void Requirement4_TheRuleIsNotALatinRangeFilterAndIsSometimesItsExactOpposite()
    {
        var tokenizer = ByteCodecVocabulary();

        // The stream of the composite "smile" character: four bytes, so at the first step there are three whole
        // steps in reserve, and the starts of characters of all lengths can still be completed.
        var wholeBudget = new List<float[]>();
        var smileAnswer = GeneratorCapturingSamplerInput(
            tokenizer, [0xF0, 0x9F, 0x99, 0x82], wholeBudget)
            .GenerateWithWholeCharacterAdmission("abc", 4, 0f, 0, 1f, 7, CancellationToken.None);

        // A legitimate four-byte character passed as a whole: the admission did not break it.
        Assert.Equal("🙂", smileAnswer);

        // The first step, a whole state, the budget is enough: 179 candidates are admitted, while a filter by
        // the Latin range would have admitted 128. The numbers are different, so these are different rules.
        Assert.Equal(AdmittedOnCompleteStateWithWholeBudget, AdmittedCount(wholeBudget[0]));
        Assert.NotEqual(128, AdmittedCount(wholeBudget[0]));
        // 51 of them lie BEYOND the Latin range: a filter by the Latin range would not have admitted a single one.
        Assert.Equal(AdmittedBeyondLatinOnCompleteState, AdmittedBeyondLatin(wholeBudget[0]));

        // The stream "ж": two bytes, so the second step finds the character INCOMPLETE.
        var captured = new List<float[]>();
        GeneratorCapturingSamplerInput(
            tokenizer, [CyrillicZheLeadByte, CyrillicZheContinuationByte], captured)
            .GenerateDetailedWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7, null,
                CancellationToken.None);

        // DECISIVE. The second step, the character is incomplete: EXACTLY the continuation bytes are admitted, 64
        // ids, and ALL of them are beyond the Latin range, while inside the Latin range NOT A SINGLE one is admitted.
        // This is the direct opposite of a filter by the Latin range, not a softening of it.
        Assert.Equal(AdmittedOnPendingState, AdmittedCount(captured[1]));
        Assert.Equal(AdmittedOnPendingState, AdmittedBeyondLatin(captured[1]));
        Assert.Equal(0, AdmittedInsideLatin(captured[1]));

        // And on a trained vocabulary with merges a legitimate Russian answer passes as a whole: a filter
        // by the Latin range would have thrown out its merges, which lie beyond id 127.
        var merged = VocabularyWithCyrillicMerges();
        var mergedStream = merged.Encode("минус").ToArray();
        Assert.Contains(mergedStream, identifier => identifier >= 0x80);

        var mergedCaptured = new List<float[]>();
        var mergedAnswer = GeneratorCapturingSamplerInput(merged, mergedStream, mergedCaptured)
            .GenerateWithWholeCharacterAdmission("плюс", mergedStream.Length, 0f, 0, 1f, 7,
                CancellationToken.None);

        // The answer with merges came the same and whole.
        Assert.Equal("минус", mergedAnswer);
        // And at the last step there are ids beyond the Latin range among the admitted ones: these are whole
        // characters and merges, which the rule by bytes admits and a range rule would have rejected.
        Assert.True(AdmittedBeyondLatin(mergedCaptured[^1]) > 0,
            "на обученном словаре на последнем шаге не допущено ни одного номера за 127: " +
            "правило выродилось в диапазонное, и это тот самый запрещённый фильтр");
    }

    // ── Behaviour 1: ordinary generation is not broken ─────────────────────────

    [Fact]
    public void Behaviour1_OrdinaryGenerationWithTheProductSamplerStaysLawfulAndUnchanged()
    {
        // The product's real numeric sampler, the greedy branch, the same seed: what is compared is
        // the path WITHOUT the admission and the path WITH it on one and the same model and one vocabulary.
        var tokenizer = ByteCodecVocabulary();
        var config = TinyConfig(tokenizer.VocabSize);
        var model = new LlmModel(config);

        var withoutAdmission = new TextGenerator(model, tokenizer)
            .GenerateDetailed("abc", 6, 0f, 0, 1f, 11, null, CancellationToken.None);
        var withAdmission = new TextGenerator(model, tokenizer)
            .GenerateDetailedWithWholeCharacterAdmission("abc", 6, 0f, 0, 1f, 11, null,
                CancellationToken.None);

        // The number of tokens output is the same: the admission neither shortens nor lengthens the output.
        Assert.Equal(withoutAdmission.GeneratedTokenCount, withAdmission.GeneratedTokenCount);
        // The stop reason is the same.
        Assert.Equal(withoutAdmission.StopReason, withAdmission.StopReason);
        // With the admission not a single byte is discarded: the answer is complete already at the exit of the loop, and
        // the tail does not have to be trimmed. This is the meaning of the transfer: there is nothing to break off.
        Assert.Equal(0, withAdmission.HeldBackByteCount);
        // And the answer has no replacement character, with which the parse marks an incomplete character.
        Assert.DoesNotContain(((char)0xFFFD).ToString(), withAdmission.Text);
    }

    // ── Behaviour 2: unknown ids ───────────────────────────────────────────────

    [Fact]
    public void Behaviour2_AnUnknownIdentifierIsClosedByRangeAndRefusedByItsOwnCode()
    {
        // The vocabulary knows ids from 0 to 255; the model declares one id more, so
        // id 256 gets among the candidates, but there are no bytes behind it.
        var tokenizer = ByteCodecVocabulary();
        var captured = new List<float[]>();
        // The test sampler deliberately returns an id that the vocabulary does not know.
        var generator = GeneratorCapturingSamplerInput(
            tokenizer, [ByteCodecVocabularySize], captured, modelVocabularySize: ByteCodecVocabularySize + 1);

        // The refusal must be explicit and typed, with a code precisely about the ID.
        var refusal = Assert.Throws<InvalidOperationException>(() =>
            generator.GenerateWithWholeCharacterAdmission("abc", 1, 0f, 0, 1f, 7,
                CancellationToken.None));
        Assert.Equal("TEXT_GENERATOR_UTF8_ADMISSION_IDENTIFIER_UNKNOWN", refusal.Message);

        // DECISIVE AGAINST A SUBSTITUTION OF THE CRITERION. The unknown id is closed already in the mask, that is, by
        // the criterion of the range of known ids. If the criterion were replaced with a byte count,
        // the unknown id would give zero bytes, would look like "adds nothing" and would be
        // OPEN: it is precisely this assertion that would fail.
        Assert.False(float.IsFinite(captured[0][ByteCodecVocabularySize]));
        // And the known ids are open at the same step, that is, it is precisely the unknown one that is closed.
        Assert.True(float.IsFinite(captured[0][LatinCapitalA]));
    }

    // ── Behaviour 3: finiteness ────────────────────────────────────────────────

    [Fact]
    public void Behaviour3_TheAdmissionAlwaysLeavesACandidateSoTheLoopCannotHang()
    {
        var tokenizer = ByteCodecVocabulary();
        var cost = new Utf8AdmissionCost();

        // A long answer by the real sampler: each step builds the mask anew.
        var receipt = GeneratorWithProductSampler(tokenizer, TinyConfig(tokenizer.VocabSize))
            .GenerateDetailedWithWholeCharacterAdmission("abc", 12, 0f, 0, 1f, 5, null,
                CancellationToken.None, cost);

        // The output reached the length limit: the loop ended and did not hang.
        Assert.Equal(12, receipt.GeneratedTokenCount);
        Assert.Equal("LENGTH_LIMIT", receipt.StopReason);

        // DECISIVE. At EACH step at least one admissible candidate remained. Zero admitted
        // would mean an explicit refusal before the draw, not an infinite loop; here it is also visible
        // that there was no need to refuse.
        Assert.True(cost.MinimumAdmittedCandidates >= 1,
            $"на каком-то шаге допустимых кандидатов не осталось: {cost.MinimumAdmittedCandidates}");
        // Exactly as many masks are built as there are steps.
        Assert.Equal(12, cost.MaskBuilds);

        // And the structural ground of finiteness, named as a number: with an incomplete character
        // EXACTLY 64 continuation bytes are admissible. They are in the vocabulary whenever it has
        // at least one leading byte of a multi-byte character, so the state "there are no candidates"
        // is unreachable on a byte vocabulary.
        var pending = new List<float[]>();
        GeneratorCapturingSamplerInput(tokenizer,
            [CyrillicZheLeadByte, CyrillicZheContinuationByte], pending)
            .GenerateDetailedWithWholeCharacterAdmission("abc", 2, 0f, 0, 1f, 7, null,
                CancellationToken.None);
        Assert.Equal(AdmittedOnPendingState, AdmittedCount(pending[1]));
    }

    // ── Behaviour 4: cost ──────────────────────────────────────────────────────

    [Fact]
    public void Behaviour4_TheAdmissionCostIsOneVocabularySweepPlusOnePassPerStep()
    {
        var tokenizer = ByteCodecVocabulary();
        var cost = new Utf8AdmissionCost();

        // The legitimate stream "ж": exactly two steps.
        GeneratorCapturingSamplerInputWithCost(tokenizer,
            [CyrillicZheLeadByte, CyrillicZheContinuationByte], cost);

        // The vocabulary snapshot is built ONCE for the whole generation, not at each step. This is the main
        // property of the cost: otherwise the walk over the vocabulary would repeat as many times as there are tokens output.
        Assert.Equal(1, cost.SnapshotBuilds);
        // Exactly as many ids are walked as there are in the vocabulary.
        Assert.Equal(ByteCodecVocabularySize, cost.SnapshotIdentifiersScanned);
        // Exactly one byte per id is held: a byte vocabulary.
        Assert.Equal(ByteCodecVocabularySize, cost.SnapshotRetainedBytes);

        // One mask per step is built, and exactly the vocabulary is queried per step.
        Assert.Equal(2, cost.MaskBuilds);
        Assert.Equal(2L * ByteCodecVocabularySize, cost.CandidateClassifications);

        // Closed over both steps: at the first 256 − 158 = 98 (one step in reserve, so the starts of
        // three- and four-byte characters are closed too), at the second 256 − 64 = 192. In total 290.
        Assert.Equal(
            (ByteCodecVocabularySize - AdmittedOnCompleteStateWithOneStepLeft) +
            (ByteCodecVocabularySize - AdmittedOnPendingState),
            cost.MaskedCandidateTotal);

        // DECISIVE ABOUT THE EXPENSE OF RANDOMNESS. The sampler is called exactly once per step, as many times
        // as without the admission. The random branch of the sampler takes exactly one draw per call,
        // so an equal number of calls means an equal number of draws: the walk over the vocabulary
        // spends no randomness.
        Assert.Equal(cost.MaskBuilds, cost.SamplerInvocations);
    }

    // The harness for the cost check: the same capture of the sampler's input, but with a count of the cost.
    private static void GeneratorCapturingSamplerInputWithCost(
        BpeTokenizer tokenizer, int[] stream, Utf8AdmissionCost cost)
    {
        var index = 0;
        var generator = new TextGenerator(
            new LlmModel(TinyConfig(tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[Math.Min(index++, stream.Length - 1)]);
        generator.GenerateDetailedWithWholeCharacterAdmission("abc", stream.Length, 0f, 0, 1f, 7,
            null, CancellationToken.None, cost);
    }

    // ── The path WITHOUT the admission stayed byte for byte the former one ─────

    [Fact]
    public void TheRouteWithoutTheAdmissionStaysByteIdentical()
    {
        // The numbers below are the fixed FORMER behaviour, measured on the tree before the transfer:
        // the stream "leading byte, continuation, again a leading byte" with a length limit of three gives
        // a finished letter, one discarded byte and three tokens output.
        //
        // WHAT CHANGED IN THE WAY OF CALLING, AND WHY THE EXPECTATIONS STAYED THE SAME. The admission of a whole
        // character became the DEFAULT behaviour, so the ordinary detailed entry no longer gives this
        // route. The route without the admission is called EXPLICITLY, with the flag switched off at the generation core,
        // and that is exactly why the name of the check is true again: the bit-for-bit match really
        // is checked, not declared. Not a single expected number is changed.
        //
        // THIS SAME CHECK KEEPS THE SOFT PATH ALIVE. The number of discarded bytes here is GREATER THAN ZERO,
        // the stop reason is the length limit, there is no exception. This is the only place where such a path
        // is reachable: on the default path the admission does not let a tail appear at all, so without this
        // explicit call the soft degradation would have stayed unproven code.
        var tokenizer = ByteCodecVocabulary();
        var index = 0;
        var generator = new TextGenerator(
            new LlmModel(TinyConfig(tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            (_, _, _, _, _) => new[] { CyrillicZheLeadByte, CyrillicZheContinuationByte, CyrillicZheLeadByte }
                [Math.Min(index++, 2)]);

        // The generation core is called directly with the admission EXPLICITLY switched off: this is the historical
        // route. The other parameters repeat the detailed entry one to one.
        var receipt = generator.GenerateCore(
            "abc", 3, 0f, 0, 1f, 7, CancellationToken.None,
            detailed: true, verifiedEosToken: null, firstDecision: null,
            wholeCharacterAdmission: false);

        // The text is one finished letter.
        Assert.Equal("ж", receipt.Text);
        // One byte is discarded as an unfinished tail, and this is stated as a number, not lost silently.
        Assert.Equal(1, receipt.HeldBackByteCount);
        // There are three tokens output: the accounting of the output is the former one.
        Assert.Equal(3, receipt.GeneratedTokenCount);
        // The stop reason is the former one, and there is no exception on this route.
        Assert.Equal("LENGTH_LIMIT", receipt.StopReason);
    }

    // ── The entry that observes the first decision admits by default too ───────

    [Fact]
    public void TheFirstDecisionObservationEntryPointAdmitsWholeCharactersByDefaultToo()
    {
        // WHAT IS PROVEN HERE, AND WHY THIS IS NOT FITTING THE EXPECTATION TO THE CODE.
        //
        // The product code ASSERTS exactly the following about this entry
        // (`09.Inference/TextGenerator.cs`, lines 186-187): the admission uses the same forward
        // pass and the same sampler, so the observation entry receives the ordinary receipt without
        // changes, this is no longer a mode that is switched on, and it needs no flag of its own. Not a single
        // check held this assertion: the neighbouring checks fix the default
        // value on the ordinary and on the detailed entries, while the entry that observes the first decision
        // stayed uncovered. A comment that promises the unproven is forbidden in this folder,
        // so the check transfers the already proven rule to the uncovered entry.
        //
        // THE EXPECTATION IS DERIVED NOT FROM THE CURRENT BEHAVIOUR BUT FROM TWO INDEPENDENT SOURCES: from
        // the standing requirement of the project "a whole readable output in the UTF-8 encoding without corruption
        // of characters" and from the assertion of the product itself given above. So this is not
        // fitting: if the product gave a fragment of a character at this entry, it is the product that would
        // be red, while the expectation would stay the same.
        //
        // WHY THE ASSERTION IS FALSIFIABLE BY CONSTRUCTION AND NOT BY THE LUCK OF THE INITIAL WEIGHTS.
        // The sampler takes the leading byte of the TWO-BYTE letter "ж" when it is admitted, and a legitimate
        // single-byte character when the mask has closed it with minus infinity. The length limit is one
        // token, so the remainder of steps after the first equals zero and there will be nowhere to complete the letter.
        // With the admission switched off the leading byte stays a finite number, the sampler takes precisely
        // it, the text comes back EMPTY, one byte is held as an unfinished tail, and
        // the check turns red with its first assertion. This is measured, not declared.
        var tokenizer = ByteCodecVocabulary();
        var observed = GeneratorPreferringTheLeadByteWhileItIsAdmitted(tokenizer)
            .GenerateWithFirstDecision("abc", 1, 0f, 0, 1f, 7, null, CancellationToken.None);

        // DECISIVE: the answer is a legitimate single-byte character, not a fragment of a two-byte letter.
        // The expectation is expressed through the product's vocabulary parse, not by a constant string in the source.
        Assert.Equal(tokenizer.Decode([LatinCapitalA]), observed.Receipt.Text);
        // The answer has no replacement character, with which the parse marks an incomplete character.
        Assert.DoesNotContain(((char)0xFFFD).ToString(), observed.Receipt.Text);
        // Not a single discarded byte: there is nothing to break off, because no fragment was chosen.
        Assert.Equal(0, observed.Receipt.HeldBackByteCount);
        // Exactly one token is output, the stop is by the length limit, there is no exception on this path.
        Assert.Equal(1, observed.Receipt.GeneratedTokenCount);
        Assert.Equal("LENGTH_LIMIT", observed.Receipt.StopReason);

        // THE SECOND PART OF THE PRODUCT'S ASSERTION, "the same forward pass": there is one prefill and no
        // continuations, that is, the admission did not add a single access to the model.
        Assert.Equal(1, observed.PrefillForwardCalls);
        Assert.Equal(0, observed.DecodeForwardCalls);

        // THE THIRD PART, "the ordinary receipt without changes": what is put into the observation is the ORIGINAL
        // measured numbers before masking, so the leading byte closed by the mask kept a finite
        // number, while the admitted choice is recorded as the winner. The masked numbers are not
        // substituted for the measured distribution.
        Assert.True(float.IsFinite(observed.Decision.Logits[CyrillicZheLeadByte]),
            "в наблюдение попало замаскированное число вместо измеренного");
        Assert.Equal(LatinCapitalA, observed.Decision.SelectedTokenId);
    }

    // The harness of the new check: a sampler that RESPECTS the admission mask and does not bypass it. It takes
    // the leading byte of the two-byte letter while its number is finite, and a legitimate single-byte character
    // when the mask has closed the leading byte. The stream of ids will not do here: it bypasses the mask, and
    // the product legitimately answers with a refusal, while this check promises a clear answer, not a refusal.
    private static TextGenerator GeneratorPreferringTheLeadByteWhileItIsAdmitted(BpeTokenizer tokenizer)
        => new(
            new LlmModel(TinyConfig(tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            // A finite number means "the candidate is admitted"; minus infinity means "closed by the mask".
            (logits, _, _, _, _) => float.IsFinite(logits.Data[CyrillicZheLeadByte])
                ? CyrillicZheLeadByte
                : LatinCapitalA);
}
