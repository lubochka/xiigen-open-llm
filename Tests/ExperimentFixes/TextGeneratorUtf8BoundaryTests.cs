// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using Inference;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

// What is checked here, in human terms.
//
// What was wrong. The ordinary output of an answer stopped by the NUMBER OF TOKENS: either the token
// of the end mark or reaching the length limit. The vocabulary of this tokenizer is a byte one, one
// token equals one byte, so one Russian letter takes two tokens, and a composite
// character four. The length limit could fall in the middle of a character. Then the bytes were turned into
// a string by one call, and the incomplete character became a replacement character: the answer broke off in the middle
// of a character QUIETLY, without a refusal and without a trace.
//
// The proof of the defect by the code: `09.Inference/TextGenerator.cs`, the stop condition
// `if (nextToken == eosToken || generated.Count == maxNewTokens) break;` counts TOKENS, while
// `01.Tokenizer/BpeTokenizer.cs:249` turns the accumulated bytes into a string whole. That the vocabulary
// is a byte one is visible in the same place: `.ToDictionary(i => i, i => new byte[] { (byte)i })`, 256 single-byte
// entries.
//
// What it became. Only that initial piece of the bytes goes into the text which consists wholly of
// complete characters. An incomplete tail does not get into the text, and its length is named in the
// result record by a separate number, so the shortening is not a quiet one.
//
// What this does NOT cure, stated directly. The boundary holds ONE character of the encoding. A composite sign of
// several characters, that is, a letter with a separate accent mark, a flag of two country indicators,
// a chain with a zero-width joiner, a variation mark, can still be split, because
// each of its characters is legitimate and complete by itself. This is a separate class of cases and separate work:
// rules of splitting into visible signs are needed there and not a check of bytes.
//
// The checks go by the real path of reading an answer: only the source of the ids is substituted, while the parsing
// of the answer and the assembly of the text stay the product ones.
//
// > Note of 24 November 2026 (the executor of the work "the admissible Unicode mode by default").
// > The phrase that stood here before, "there was no run: direct commands for building and running the tests
// > are forbidden by the project's permission policy", became FALSE and so is removed and not left as
// > historical: it asserted about the project what is not there. These three checks are built by a forced
// > rebuild in release mode and run; the numbers, the commands and the sensitivity control lie in
// > the evidence directory `artifacts/fbe/UNICODE-DEFAULT/attempt-0001`.
public sealed class TextGeneratorUtf8BoundaryTests
{
    // A byte vocabulary: 256 single-byte entries, that is, the token id equals the byte number.
    private const int ByteCodecVocabularySize = 256;

    // The Russian letter "Я" (capital "ya") in the UTF-8 encoding is two bytes: 208 and 175.
    private const int CyrillicLeadByte = 208;
    private const int CyrillicContinuationByte = 175;
    private const string CyrillicLetter = "Я";

    // The leading byte of a THREE-BYTE character: 224 is 0xE0, it promises two continuation bytes. It is needed
    // so that the remaining budget rule is checked where one free step is NOT ENOUGH.
    private const int ThreeByteLeadByte = 224;

    // The replacement character is what a torn character turned into in the former behaviour. It is assembled
    // from a number and not written as a letter in the source: a real replacement character inside the code is exactly
    // the sign of a corrupted encoding that the format checks look for, and it must not be kept in the file
    // even inside a comparison string.
    private static readonly string ReplacementCharacter = ((char)0xFFFD).ToString();

    // ── Check 1: the boundary fell inside a character ─────────────────────────────

    [Fact]
    public void WhenTheBudgetCannotFinishAStartedCharacter_TheLeadByteIsNotAdmittedAndTheAnswerStaysWhole()
    {
        // THE FORMER NAME: WhenTheLimitFallsInsideACharacter_TheAnswerIsWholeAndTheTornTailIsNamed.
        // It described a world where the length limit COULD fall inside a character. Now this is impossible by
        // construction, so the name states a new property: when the remaining steps are not enough to
        // complete a started character, the leading byte is not admitted to the choice at all.
        //
        // THE FORCING STANDS IN THE BODY OF THE CHECK AND NOT IN THE TAIL, and it respects the mask and does not bypass it.
        // The sampler takes the leading byte of a THREE-BYTE character whenever it is admitted, and only
        // when it is closed by the mask the legitimate single-byte id zero. The length limit is two tokens:
        // a three-byte character needs two continuation bytes, while the remainder of steps after the first is one.
        // So the remaining budget rule must close the leading byte, and the choice must fall on the
        // single-byte id.
        //
        // WHY THIS ASSERTION IS FALSIFIABLE BY CONSTRUCTION. Without the admission the leading byte stays
        // a finite number, the sampler takes precisely it twice, and the character is torn. So the check
        // passes ONLY if the remaining budget rule really works; with the admission switched
        // off it turns red with its first assertion, and this is measured.
        var tokenizer = ByteCodecVocabulary();
        var receipt = GeneratorPreferring(tokenizer, ThreeByteLeadByte)
            .GenerateDetailed("abc", 2, 0f, 0, 1f, 7, null, CancellationToken.None);

        // DECISIVE: what is chosen is not the most probable leading byte but a legitimate single-byte character, twice.
        Assert.Equal(SingleByteAnswer(2), receipt.Text);
        // The answer is whole: not a single replacement character, with which the parse marks an incomplete character.
        Assert.DoesNotContain(ReplacementCharacter, receipt.Text);
        // The discarded tail is named by a number, and this number is zero: there is nothing to break off.
        Assert.Equal(0, receipt.HeldBackByteCount);
        // The accounting of the output is the former one: the length limit is reached in exactly two tokens.
        Assert.Equal(2, receipt.GeneratedTokenCount);
        // The stop reason is the former one, there is no exception.
        Assert.Equal("LENGTH_LIMIT", receipt.StopReason);
    }

    // ── Check 2: the positive control, the answer wholly within the limits ──────────

    [Fact]
    public void WhenTheAnswerFitsWholeCharacters_NothingChanges()
    {
        // A stream of ids: exactly one whole letter, the length limit is two tokens.
        var receipt = ReadReceipt([CyrillicLeadByte, CyrillicContinuationByte]);

        // The text is the former one, not a single byte is discarded.
        Assert.Equal(CyrillicLetter, receipt.Text);
        Assert.Equal(0, receipt.HeldBackByteCount);
        Assert.Equal(2, receipt.GeneratedTokenCount);
    }

    // ── Check 3: the length limit is less than one character ────────────────────────

    [Fact]
    public void WhenOnlyTheFinalStepIsLeft_ATwoByteLeadLosesToASingleByteCharacterAndNothingIsHeldBack()
    {
        // THE FORMER NAME:
        // WhenTheLimitIsSmallerThanOneCharacter_TheResultIsUnderstandableNotTornAndNotAnException.
        // It described a world where the length limit could turn out less than one character and the answer came
        // empty with one held byte. The new name states a new property: at the last step
        // the leading byte of a two-byte character loses to a single-byte character, and there are no held bytes.
        //
        // THE FORCING IS IN THE BODY, AND IT RESPECTS THE MASK AND DOES NOT BYPASS IT. The sampler takes the leading byte
        // of a TWO-BYTE Russian letter whenever it is admitted, and only when it is closed by the mask
        // the legitimate single-byte id zero. The length limit is one token, so the remainder of steps after
        // the first equals zero, and there will be nowhere to complete the character.
        //
        // WHY THIS ASSERTION IS FALSIFIABLE BY CONSTRUCTION. Without the admission the leading byte stays
        // a finite number, the sampler takes precisely it, the text comes back empty, and the held bytes
        // become one. The check passes only if the remaining budget rule really
        // closes the leading byte at the last step, and this is measured.
        var tokenizer = ByteCodecVocabulary();
        var receipt = GeneratorPreferring(tokenizer, CyrillicLeadByte)
            .GenerateDetailed("abc", 1, 0f, 0, 1f, 7, null, CancellationToken.None);

        // DECISIVE: a legitimate single-byte character is chosen and not the most probable leading byte.
        Assert.Equal(SingleByteAnswer(1), receipt.Text);
        // The answer is clear and not torn: there is no replacement character.
        Assert.DoesNotContain(ReplacementCharacter, receipt.Text);
        // There are no held bytes, and this is stated as a number.
        Assert.Equal(0, receipt.HeldBackByteCount);
        // The stop reason is the former one and clear, there is no exception.
        Assert.Equal("LENGTH_LIMIT", receipt.StopReason);
        Assert.Equal(1, receipt.GeneratedTokenCount);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // ReadReceipt reads an answer by the ordinary product path on a given stream of ids and
    // returns the full result record. The length of the answer equals the length of the stream, the temperature is zero:
    // this is the greedy branch.
    private static TextGenerationReceipt ReadReceipt(int[] stream)
        => GeneratorReadingExactly(ByteCodecVocabulary(), stream)
            .GenerateDetailed("abc", stream.Length, 0f, 0, 1f, 7, null, CancellationToken.None);

    // SingleByteAnswer is the expected text of the given number of single-byte characters with id zero. It is assembled
    // from a number and not written in the source: a zero byte cannot be shown as a letter in the file.
    private static string SingleByteAnswer(int count) => new((char)0, count);

    // GeneratorPreferring is a generator with a test sampler that BEHAVES LIKE THE REAL ONE
    // in one decisive sense: it NEVER chooses a candidate closed by the admission mask. It takes
    // the given id if its number is finite, and otherwise the legitimate single-byte id zero.
    //
    // WHY PRECISELY SO, AND THIS IS NOT A DECORATION BUT TWO MEASURED FAILURES OF OTHER WAYS.
    //
    // The first way, a stream of ids: it bypasses the mask, and the product legitimately answers with a refusal. These
    // two checks must not expect an exception: their names promise a clear answer and not a refusal.
    //
    // The second way, a model prepared by zeroing: it will not do at all. Zeroing the weights extinguishes
    // the hidden state at the normalisation, all the numbers of the model come out as zeros, and id zero wins by
    // the rule of the first match REGARDLESS of the admission. This is measured twice by the
    // sensitivity control: both checks stayed green with the admission switched off. The same technique lies
    // in the check of the output with caching, and it fails for exactly this reason: the winner that it
    // assigned does not win.
    //
    // This sampler respects the mask, so no exception arises, and it is falsifiable BY
    // CONSTRUCTION meanwhile and not by the luck of the initial weights: without the admission the given id is finite and wins,
    // while with the admission it is closed with minus infinity and the choice falls on a legitimate single-byte character.
    private static TextGenerator GeneratorPreferring(BpeTokenizer tokenizer, int preferredIdentifier)
        => new(
            new LlmModel(TinyConfig(tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            // A finite number means "the candidate is admitted"; minus infinity means "closed by the mask".
            (logits, _, _, _, _) => float.IsFinite(logits.Data[preferredIdentifier]) ? preferredIdentifier : 0);

    // ByteCodecVocabulary builds a byte vocabulary without training the merges: the token id equals
    // the byte number, so the stream of ids is directly the bytes of the answer.
    private static BpeTokenizer ByteCodecVocabulary()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abc", ByteCodecVocabularySize);
        return tokenizer;
    }

    // TinyConfig is a tiny model configuration: here it is only a carrier of the shape, because
    // the ids are substituted by the stream and not taken from the model.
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

    // GeneratorReadingExactly is a generator that reads exactly the given stream of ids. Only the
    // source of the number is substituted; the parsing of the answer itself and the assembly of the text stay the product ones.
    private static TextGenerator GeneratorReadingExactly(BpeTokenizer tokenizer, int[] stream)
    {
        var index = 0;
        return new TextGenerator(
            new LlmModel(TinyConfig(tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[Math.Min(index++, stream.Length - 1)]);
    }
}
