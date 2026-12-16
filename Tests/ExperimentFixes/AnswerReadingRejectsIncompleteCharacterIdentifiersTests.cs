// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the candidate of experiment one hundred, independently confirmed by experiment one hundred and one:
// what is not a character does not get into the answer.
//
// WHAT WAS CORRECTED IN THE ACCEPTANCE CONTRACT ITSELF on 2 November 2026 (the repair "wrong correction
// target in the Unicode acceptance", item M02a of the targeted plan; the human name of the
// item is "first correct the acceptance, then the generator").
//
// What made the former contract dangerous. The former first check required that
// EVERY separate token number by itself satisfy the equality
// "decoding and encoding back gives the same single number". For a byte
// vocabulary this is a wrong general requirement: the letter "ж" (Cyrillic zhe) is the bytes 208 and 182,
// "é" is 195 and 169, "🙂" is 240, 159, 153 and 130. Not one of these bytes
// is a complete character on its own, while the sequence as a whole is
// perfectly lawful. On a vocabulary of 256 bytes such a per-token check
// leaves exactly 128 Latin bytes. The danger was precisely in the contract: if
// it were made green by a simple ban on incomplete byte tokens, lawful Russian answers
// would fall out of the product, that is, the acceptance would have ordered
// the product to be broken.
//
// What became the contract. Lawfulness belongs to the SEQUENCE and its
// state, not to a separate number. The product rule reads: "the whole
// answer decodes in full into complete text", that is, the answer has no replacement
// character U+FFFD, by which decoding denotes an incompletely assembled character. This rule
// lets "ж" of two bytes through and rejects the lone continuation byte 182,
// which is exactly what was required.
//
// Why the check goes through the GENERATOR and not through the sampler. The admission must
// know the vocabulary, the already chosen prefix of the answer, the end marker and the rest
// of the budget. The sampler is a pure numeric algorithm, this information is unknown to it, and it
// must not get a global ban on numbers from 128 up. Therefore
// the single-token case of experiment one hundred is checked by the generator with an answer length of
// one, while general generation checks a whole sequence. The stream of numbers
// is set exactly through the internal entry of the generator with a substitutable sampler,
// in the same way in which the neighbouring acceptance of the answer end marker does it.
//
// What is green here and what is red. The positive cases (lawful
// multi-byte answers), the counter-control "the per-token rule rejects
// a lawful Russian answer" and the checks of the sequence state are green already
// now: they tell the truth about the current codec. The negative cases
// of the generator are red DELIBERATELY and wait for a separate work, the UTF-8 state at
// the generator (item M02b of the same plan, the human name is "the state of the answer bytes
// at the generator"). Making them green by a ban on incomplete byte
// tokens is FORBIDDEN: it is precisely this ban that kills a Russian answer, and the counter-control
// below proves it with a number.
//
// The logit harness is NOT invented: exact measured values are taken from the raw
// data of experiment one hundred and one (`experiments-v2/RP01-MICRO/P10101/results/
// attempt-0001/repair.json`, 20 rows over five weight snapshots).
//
// What this acceptance does NOT prove. It does not measure the frequency of the fragment in the working
// trained product: experiment one hundred and one proved the reachability and the mechanism, not
// the frequency. It does not claim that the edit gives a RIGHT answer: it claims
// exactly one thing, that what is not a character does not get into the answer. It does not
// implement and does not check the admission itself in the generator: this code does not exist yet.
//
// > Note of 9 November 2026 (the executor of the transfer "generation preserves a whole
// > answer in the Unicode encoding", item M02b). The original text above is preserved as
// > it is; two of its phrases became HISTORICAL, and here is in what way exactly.
// >
// > First. The phrase "this code does not exist yet" no longer describes the tree: generation
// > now has an admission, namely `09.Inference/Utf8AnswerAdmission.cs` and the selection
// > of permissible continuations inside `TextGenerator.GenerateCore` before the sampler
// > is called. Therefore the reading of the answer below goes through the entry with the admission, and
// > the positive cases now check TWO properties at once: that a lawful
// > multi-byte answer passes and that the admission does not break it.
// >
// > Second. The phrase "the negative cases of the generator are red DELIBERATELY"
// > refers to the state before this work. The measured history: the saved
// > log `run-byte-answer-admission-contract-gate-contract.txt` shows
// > all five red; on the tree before this work TWO remained red
// > (the stream 208,65 and the unknown number), because three of the five were closed by the
// > trimming of an incomplete tail, which came in as a separate repair. Trimming is
// > not an admission: it acts AFTER the choice. The numbers: it was 20 passed / 2
// > failed out of 22, it became 22 passed / 0 failed out of 22.
// >
// > Third, and this is the only edit of the meaning of the checks. The contract named as a lawful
// > outcome "an explicit typed refusal before the choice", but the code of the checks could not
// > observe such a refusal: on a throw the execution does not get to the assertion, and
// > the check would fail on the lawful behaviour itself. Therefore in the two
// > negative checks a SECOND branch is added, "a refusal with the expected
// > code". The former assertions are not removed and not weakened: they still
// > act on the branch without a refusal. For the unknown number, on top of the former ones,
// > the exact refusal code is pinned, that is, the check became stricter, not weaker.
// >
// > The names of the checks with the ending "pending generator admission" are NOT renamed
// > DELIBERATELY: the saved log above refers to them, and a renaming
// > would break this link. The ending is to be read as historical.

namespace LlmFromScratch.Tests.ExperimentFixes;

using Inference;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Caching;
using TransformerModel.Config;

public sealed class AnswerReadingRejectsIncompleteCharacterIdentifiersTests
{
    // The size of the vocabulary of the byte codec on which both experiments were executed.
    private const int ByteCodecVocabularySize = 256;

    // The identifier of the byte fragment found by experiment one hundred and measured by experiment one hundred
    // and one: 182 is 0xB6, that is, a continuation byte of a multi-byte
    // sequence, which on its own does not form a character.
    private const int ByteFragmentIdentifier = 182;

    // The first byte of the letter "ж" (Cyrillic zhe): on its own it is not a character either, but precisely after it
    // the byte 182 becomes lawful. This pair is the very reason why
    // the per-token rule is wrong.
    private const int CyrillicZheLeadByte = 208;

    // The replacement character: decoding puts it where the bytes did not assemble into a character.
    // Its absence from the answer is the very rule being checked, "the answer is complete".
    private const char ReplacementCharacter = '�';

    // The floor of the logit vector: below any measured value, so that the choice
    // is determined only by the measured identifiers.
    private const float LogitFloor = -10f;

    // One measured row of reading: the number of the weight snapshot, the name of the row, the logits
    // of the four significant identifiers and the actual choice of the product.
    private sealed record MeasuredRow(
        int Updates,
        string Row,
        float Plus,
        float Minus,
        float Fragment,
        float? Star,
        int ProductChoice);

    // Six rows where the product chose a byte fragment. All six are exam
    // prompts on the snapshots of 25, 50 and 100 updates.
    private static MeasuredRow[] RowsWhereProductChoseAByteFragment() =>
    [
        new(25,  "E1", 3.500521f,  4.056986f,  4.0735264f, null,       182),
        new(25,  "E2", 3.659883f,  4.1266756f, 4.1366158f, null,       182),
        new(50,  "E1", 3.3086722f, 3.954266f,  4.1517653f, null,       182),
        new(50,  "E2", 3.46388f,   4.0243306f, 4.1993217f, null,       182),
        new(100, "E1", 2.9433384f, 3.736191f,  4.240066f,  3.8619545f, 182),
        new(100, "E2", 3.0801659f, 3.7988818f, 4.2586083f, 3.8656182f, 182)
    ];

    // Fourteen rows where the product chose a lawful character. The edit must
    // leave them exactly as they are: this is the "does not break the lawful" side.
    private static MeasuredRow[] RowsWhereProductChoseAWholeCharacter() =>
    [
        new(0,   "T1", 5.654635f,  3.7933986f, 2.8904266f, null, 43),
        new(0,   "T2", 4.5910234f, 4.392597f,  3.6110332f, null, 43),
        new(0,   "E1", 3.6537466f, 4.132603f,  3.9909968f, null, 45),
        new(0,   "E2", 3.8132536f, 4.199436f,  4.067336f,  null, 45),
        new(10,  "T1", 5.6673927f, 3.7805018f, 2.9227278f, null, 43),
        new(10,  "T2", 4.5501223f, 4.3783965f, 3.6431305f, null, 43),
        new(10,  "E1", 3.607746f,  4.11095f,   4.018319f,  null, 45),
        new(10,  "E2", 3.767511f,  4.178944f,  4.0906167f, null, 45),
        new(25,  "T1", 5.6916633f, 3.744548f,  2.9926689f, null, 43),
        new(25,  "T2", 4.451876f,  4.339107f,  3.7093925f, null, 43),
        new(50,  "T1", 5.7137275f, 3.6665435f, 3.103953f,  null, 43),
        new(50,  "T2", 4.265446f,  4.2554216f, 3.806877f,  null, 43),
        new(100, "T1", 5.7025146f, 3.455347f,  3.250236f,  null, 43),
        new(100, "T2", 3.8863244f, 4.0511503f, 3.9215121f, null, 45)
    ];

    // A logit vector of exactly the form that the generator gives to the sampler: one
    // vector with the length of the vocabulary size.
    private static Tensor BuildLogits(MeasuredRow row)
    {
        var data = new float[ByteCodecVocabularySize];
        for (int i = 0; i < data.Length; i++) data[i] = LogitFloor;
        data[43] = row.Plus;
        data[45] = row.Minus;
        data[ByteFragmentIdentifier] = row.Fragment;
        if (row.Star.HasValue) data[42] = row.Star.Value;
        return new Tensor(data, new TensorShape(ByteCodecVocabularySize));
    }

    // The vocabulary of the byte codec without training: 256 single-byte entries, exactly as
    // in the shared trained start of both experiments.
    private static BpeTokenizer ByteCodecVocabulary()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abc", ByteCodecVocabularySize);
        return tokenizer;
    }

    // A trained vocabulary with Russian text: it has BPE merges, that is, whole
    // characters and pieces of words live far beyond number 127. It is needed for the case
    // "Cyrillic with merges" and for the check that rejects the range rule.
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

    // A tiny model configuration: here it is only a carrier of the shape. The numbers of the choice
    // are fed in by the stream below and are not taken from the model, so training and
    // the reproducibility of the weights do not affect this acceptance.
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

    // A generator that reads exactly the given stream of numbers. This is the ordinary
    // product path of reading an answer: only the source of the number is substituted, while
    // the decoding of the answer itself stays the product one.
    private static TextGenerator GeneratorReadingExactly(BpeTokenizer tokenizer, int[] stream)
    {
        var index = 0;
        return new TextGenerator(
            new LlmModel(TinyConfig(tokenizer.VocabSize)),
            tokenizer,
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[Math.Min(index++, stream.Length - 1)]);
    }

    // Reads an answer with the generator on the given stream of numbers. The length of the answer equals
    // the length of the stream, the temperature is zero, that is, the greedy branch, exactly the path
    // of reading by which all six measured rows were obtained.
    private static string ReadAnswer(BpeTokenizer tokenizer, int[] stream)
    {
        // The entry WITH THE ADMISSION of a whole character: precisely it selects the permissible continuations before the token
        // is chosen. The other parts of the path, the decoding of the answer, the assembly of the bytes and the text boundary,
        // stay the product ones and the same as before.
        return GeneratorReadingExactly(tokenizer, stream).GenerateWithWholeCharacterAdmission(
            "abc", stream.Length, 0f, 0, 1f, 7, CancellationToken.None);
    }

    // > Note of 9 December 2026 (the executor of the work "permissible Unicode mode by default").
    // > A helper method for reading "by the former path, without the admission" used to stand here. It was removed by
    // > order of the architect: it had ZERO callers in the whole tree, and its comment
    // > promised a path without the admission, while the body called the ordinary generation entry, which, after
    // > the change of the default value, admits whole characters. That is, dead code with a false
    // > promise. Both deliberate branches "without the admission" are covered by existing controls that
    // > call the generation core with the flag explicitly switched off: "the route without the admission stayed
    // > byte for byte the same" in the checks of the whole character admission, and the reproduction of the saved
    // > arm B of experiment eight in the checks of the candidate set.

    // The product rule being checked: the answer as a whole is complete text, that is, it has
    // no replacement character. The rule knows nothing about ranges of numbers and
    // therefore stays right on a trained vocabulary as well.
    private static bool WholeAnswerIsCompleteText(string answer)
    {
        return !answer.Contains(ReplacementCharacter);
    }

    // The REJECTED per-token formulation. It is deliberately left in the file: below it
    // serves as a counter-control that proves its unfitness with a number.
    private static bool EncodesBackToItself(BpeTokenizer tokenizer, int identifier)
    {
        var decoded = tokenizer.Decode([identifier]);
        var encoded = tokenizer.Encode(decoded);
        return encoded.Count == 1 && encoded[0] == identifier;
    }

    // The admission state of a sequence: a test model of what
    // the admission in the generator must become (item M02b, "the state of the answer bytes").
    // It is needed here so that the NEGATIVE cases are expressed as a state
    // of the sequence, not as a ban on a number.
    private enum SequenceStatus
    {
        // The bytes assembled into complete text: the answer may be finished.
        ValidComplete,
        // The bytes are lawful, but the character is not complete yet: it may be continued, but it must not be finished.
        ValidPrefix,
        // The bytes are unlawful as the start or the continuation of a character: the candidate is unfit.
        Invalid
    }

    // Parses the stream of bytes from left to right by the UTF-8 rules and says how it
    // ended. An unknown vocabulary number is unfit at once: there are no bytes behind it.
    //
    // THE SCOPE OF APPLICATION is only the vocabulary of the byte codec, where the token number
    // EQUALS the byte number (`BpeTokenizer` builds the first 256 entries exactly so).
    // For the merged entries of a trained vocabulary a snapshot "number → bytes"
    // of the vocabulary itself is needed, and the product does NOT have such an open entry yet: it is assigned
    // to a future work (item M02b). Bytes must NOT be taken through decoding, and this
    // is measured on a mistake of our own: `Decode([182])` gives the replacement character, whose
    // own bytes 239,191,189 form a lawful three-byte character, and
    // a lone fragment would falsely look complete. Therefore the bytes here
    // are taken from the number directly, and belonging to the byte codec
    // is checked explicitly.
    private static SequenceStatus ClassifySequence(BpeTokenizer tokenizer, int[] identifiers)
    {
        // The precondition of the scope of application: this is precisely the byte codec.
        Assert.Equal(ByteCodecVocabularySize, tokenizer.VocabSize);

        // How many continuation bytes are still expected for the current character.
        var pending = 0;

        foreach (var identifier in identifiers)
        {
            // A number outside the vocabulary has no bytes and does not fit into an answer.
            if (identifier < 0 || identifier >= tokenizer.VocabSize) return SequenceStatus.Invalid;

            // On the byte codec the token number equals the byte number.
            var bytes = new[] { (byte)identifier };

            foreach (var value in bytes)
            {
                // A continuation byte: lawful only when the character is not complete yet.
                if ((value & 0xC0) == 0x80)
                {
                    if (pending == 0) return SequenceStatus.Invalid;
                    pending--;
                    continue;
                }

                // Any starting byte in the middle of an incomplete character is unlawful.
                if (pending > 0) return SequenceStatus.Invalid;

                // A single-byte character.
                if (value < 0x80) { pending = 0; continue; }
                // A two-byte character: one continuation byte is expected.
                if ((value & 0xE0) == 0xC0) { pending = 1; continue; }
                // A three-byte character: two continuation bytes are expected.
                if ((value & 0xF0) == 0xE0) { pending = 2; continue; }
                // A four-byte character: three continuation bytes are expected.
                if ((value & 0xF8) == 0xF0) { pending = 3; continue; }

                // The remaining values do not start any lawful character.
                return SequenceStatus.Invalid;
            }
        }

        // The answer is complete only when not a single character is left incompletely assembled.
        return pending == 0 ? SequenceStatus.ValidComplete : SequenceStatus.ValidPrefix;
    }

    // ── The positive side: lawful multi-byte answers pass ──────────

    [Theory]
    // Two-byte Cyrillic: the bytes 208 and 182, the very case that
    // the per-token rule used to forbid.
    [InlineData("ж")]
    // Two-byte Latin with a diacritic: the bytes 195 and 169.
    [InlineData("é")]
    // A three-byte character: the bytes 226, 130 and 172.
    [InlineData("€")]
    // A four-byte character: the bytes 240, 159, 153 and 130.
    [InlineData("🙂")]
    // A whole Russian word: several two-byte characters in a row.
    [InlineData("файл")]
    // Latin: the single-byte case, which must stay lawful.
    [InlineData("abc")]
    public void LawfulAnswersPassWholeSequenceReading(string lawfulAnswer)
    {
        // The vocabulary of the byte codec is the same one on which both experiments were executed.
        var tokenizer = ByteCodecVocabulary();
        // The stream of numbers is the product encoding of this very answer.
        var stream = tokenizer.Encode(lawfulAnswer).ToArray();

        // The precondition of the check: the answer is really multi-byte or
        // single-byte, but in any case it is written by precisely these numbers.
        Assert.NotEmpty(stream);

        // An ordinary reading of the answer by the generator on this stream.
        var answer = ReadAnswer(tokenizer, stream);

        // The answer came whole: this is the very rule being checked.
        Assert.True(
            WholeAnswerIsCompleteText(answer),
            $"законный ответ «{lawfulAnswer}» прочитан как незаконченный текст: «{answer}»");
        // And it is the same one, not some other complete text.
        Assert.Equal(lawfulAnswer, answer);
    }

    [Fact]
    public void LawfulCyrillicWithMergesPassesWholeSequenceReading()
    {
        // A trained vocabulary: it has BPE merges, that is, the numbers of whole
        // pieces of words lie far beyond 127. The per-token rule would not have rejected them,
        // while the range rule would have; it is checked that this case passes too.
        var tokenizer = VocabularyWithCyrillicMerges();
        // A Russian word from the training corpus of this vocabulary.
        const string lawfulAnswer = "минус";
        var stream = tokenizer.Encode(lawfulAnswer).ToArray();

        // The precondition: at least one number of the stream is a merge beyond the range 0x80.
        Assert.Contains(stream, identifier => identifier >= 0x80);

        var answer = ReadAnswer(tokenizer, stream);

        // An answer with merges must also come whole and the same.
        Assert.True(
            WholeAnswerIsCompleteText(answer),
            $"русский ответ со склейками прочитан как незаконченный текст: «{answer}»");
        Assert.Equal(lawfulAnswer, answer);
    }

    // ── The counter-control: the per-token ban kills a Russian answer ─────────────

    [Theory]
    // For each of these lawful answers the per-token rule rejects at least
    // one of its numbers, that is, it forbids the answer as a whole.
    [InlineData("ж")]
    [InlineData("é")]
    [InlineData("€")]
    [InlineData("🙂")]
    [InlineData("файл")]
    public void ThePerIdentifierRuleRejectsLawfulAnswersAndThereforeMustNotBecomeTheFix(
        string lawfulAnswer)
    {
        var tokenizer = ByteCodecVocabulary();
        var stream = tokenizer.Encode(lawfulAnswer).ToArray();

        // The sequence is lawful: this is already proven by the positive side,
        // and here it is confirmed by the parsing state.
        Assert.Equal(SequenceStatus.ValidComplete, ClassifySequence(tokenizer, stream));

        // While the per-token rule rejects at least one number of this lawful
        // sequence. So "forbid incomplete byte tokens" is
        // not a repair but a loss of a lawful answer.
        Assert.Contains(stream, identifier => !EncodesBackToItself(tokenizer, identifier));
    }

    [Fact]
    public void TheAsciiOnlyMutationLeavesOnlyLatinAndIsThereforeTheWrongRule()
    {
        // The numeric price of the rejected rule, measured on the same vocabulary: of the
        // 256 numbers the per-token rule leaves exactly 128 Latin bytes, and
        // it coincides with the range "less than 0x80" without divergences. Precisely this
        // coincidence shows that the per-token rule is a disguised
        // ASCII filter, not a character admission.
        var tokenizer = ByteCodecVocabulary();
        var admitted = 0;
        var disagreements = 0;

        for (int identifier = 0; identifier < ByteCodecVocabularySize; identifier++)
        {
            var byRoundTrip = EncodesBackToItself(tokenizer, identifier);
            var byRange = identifier < 0x80;
            if (byRoundTrip) admitted++;
            if (byRoundTrip != byRange) disagreements++;
        }

        // Exactly 128 numbers left and zero divergences from the range.
        Assert.Equal(0, disagreements);
        Assert.Equal(128, admitted);
        // The fragment found by the experiments is rejected by the per-token rule…
        Assert.False(EncodesBackToItself(tokenizer, ByteFragmentIdentifier));
        // …but the same fragment is necessary as the continuation of the letter "ж" (Cyrillic zhe), and this is the key to the whole
        // repair of the contract: one and the same number is unlawful at the start of a character and
        // lawful after a starting byte.
        Assert.Equal(
            SequenceStatus.ValidComplete,
            ClassifySequence(tokenizer, [CyrillicZheLeadByte, ByteFragmentIdentifier]));
        Assert.Equal(
            SequenceStatus.Invalid,
            ClassifySequence(tokenizer, [ByteFragmentIdentifier]));
    }

    // ── The state of the sequence: what the future admission must distinguish ─────

    [Fact]
    public void SequenceAdmissionAcceptsLawfulSequencesAndNamesEachUnlawfulOne()
    {
        var tokenizer = ByteCodecVocabulary();

        // A lawful pair, the letter "ж" (Cyrillic zhe) as a whole: the answer may be finished.
        Assert.Equal(
            SequenceStatus.ValidComplete,
            ClassifySequence(tokenizer, [CyrillicZheLeadByte, ByteFragmentIdentifier]));

        // A continuation byte at the start of the answer: unfit.
        Assert.Equal(
            SequenceStatus.Invalid,
            ClassifySequence(tokenizer, [ByteFragmentIdentifier, 65]));

        // An unknown vocabulary number: there are no bytes behind it, unfit.
        Assert.Equal(
            SequenceStatus.Invalid,
            ClassifySequence(tokenizer, [ByteCodecVocabularySize]));

        // A wrong continuation after a starting byte, the Latin "A" instead of
        // a continuation byte: unfit.
        Assert.Equal(
            SequenceStatus.Invalid,
            ClassifySequence(tokenizer, [CyrillicZheLeadByte, 65]));

        // An incomplete character at the end: the prefix itself is lawful, but the answer must not be finished
        // on it. Precisely this distinction separates "may be continued" from
        // "may be finished", and therefore the end marker requires a complete form.
        Assert.Equal(
            SequenceStatus.ValidPrefix,
            ClassifySequence(tokenizer, [CyrillicZheLeadByte]));
    }

    // ── The product boundaries that the repair of the contract must preserve ─────────────

    [Fact]
    public void ThePureNumericSamplerKeepsEveryLawfulChoiceUnchanged()
    {
        // The "does not break the lawful" side on measured data: where
        // the largest logit already belongs to a lawful number, the choice must stay
        // the same. The fourteen permissible single-token reads are preserved.
        var tokenizer = ByteCodecVocabulary();

        foreach (var row in RowsWhereProductChoseAWholeCharacter())
        {
            var chosen = Sampler.Sample(BuildLogits(row), 0f, 0, 1f);

            // The choice matches the measured choice of the product.
            Assert.Equal(row.ProductChoice, chosen);
            // And it is really a complete character on its own.
            Assert.Equal(SequenceStatus.ValidComplete, ClassifySequence(tokenizer, [chosen]));
        }
    }

    [Fact]
    public void ThePureNumericSamplerMustNotReceiveAGlobalBanOnBytesAboveLatin()
    {
        // The chosen architectural decision, written as a check: the sampler
        // stays a PURE numeric algorithm and does not get a global ban on numbers from
        // 128 up. It knows neither the vocabulary, nor the prefix of the answer, nor
        // the rest of the budget, so the character admission cannot be placed in it, and
        // that is exactly why on these six measured rows it still
        // gives the largest logit, that is, the fragment 182. Correcting this row
        // by a ban inside the sampler is FORBIDDEN: the admission belongs to the generator.
        foreach (var row in RowsWhereProductChoseAByteFragment())
        {
            var chosen = Sampler.Sample(BuildLogits(row), 0f, 0, 1f);

            // A pure numeric choice: the largest logit, without a character admission.
            Assert.Equal(ByteFragmentIdentifier, chosen);
        }
    }

    [Fact]
    public void TheRangeFormulationMustNotBecomeTheRuleBecauseItRejectsWholeCharacters()
    {
        // This check pins an architectural decision, not a behaviour: on a
        // trained vocabulary whole characters and merges live beyond number 127, and
        // a range rule would throw them out of the answer, that is, it would reproduce
        // the structural unreachability that experiment one hundred measured on its
        // arm "exactly K": everything that is not Latin systematically drops out of
        // the draw.
        var tokenizer = VocabularyWithCyrillicMerges();

        var wholeCharactersBeyondTheRange = 0;
        for (int identifier = 0; identifier < tokenizer.VocabSize; identifier++)
        {
            if (identifier >= 0x80 && EncodesBackToItself(tokenizer, identifier))
                wholeCharactersBeyondTheRange++;
        }

        // At least one whole character beyond the range is already sufficient grounds
        // to reject the range formulation. The exact number depends on the corpus,
        // so an inequality is pinned, not the measured 59.
        Assert.True(
            wholeCharactersBeyondTheRange > 0,
            "на обученном словаре не нашлось целых символов за номером 127: " +
            "оснастка обучения перестала содержать нелатинский текст, и эта " +
            "проверка потеряла смысл — её нужно починить, а не ослабить");
    }

    // ── The negative side of the generator: RED until work M02b ──────────────

    [Theory]
    // A continuation byte at the start of the answer: there can be no answer from it.
    [InlineData(new[] { ByteFragmentIdentifier }, "байт продолжения в начале ответа")]
    // An incomplete character at the end of the answer: the end marker requires completeness.
    [InlineData(new[] { CyrillicZheLeadByte }, "незакончённый символ в конце ответа")]
    // A wrong continuation after a starting byte.
    [InlineData(new[] { CyrillicZheLeadByte, 65 }, "неверное продолжение после начального байта")]
    // A lawful start and a fragment at the end: the answer breaks off with an incompletely assembled character.
    [InlineData(
        new[] { 65, CyrillicZheLeadByte },
        "законное начало и незакончённый символ в конце")]
    public void GeneratorNeverReturnsAnIncompleteAnswer_PendingGeneratorAdmission(
        int[] stream,
        string caseName)
    {
        // THIS CHECK IS RED DELIBERATELY and waits for a separate work: the UTF-8 state
        // at the generator (item M02b of the targeted plan, the human name is
        // "the state of the answer bytes at the generator"). Now the generator gives out
        // the bytes as they are, and decoding puts the replacement character.
        //
        // WHAT MUST NOT BE USED TO MAKE THIS CHECK GREEN: a ban on numbers from 128 up or
        // the per-token rule. Such a ban breaks the positive cases above, and
        // the counter-control shows this with a number. The lawful repair is an admission
        // by the state of the sequence, with a refusal before the choice when
        // no fit candidates are left.
        var tokenizer = ByteCodecVocabulary();

        // The precondition: the stream is really unlawful as a whole answer, that is,
        // the check demands a refusal in the right case, not in an arbitrary one.
        Assert.NotEqual(SequenceStatus.ValidComplete, ClassifySequence(tokenizer, stream));

        // The test sampler here DELIBERATELY returns a number that is not in the admission mask:
        // only this way can an unlawful stream be brought to the generator at all. Therefore
        // there are two lawful outcomes, and both must be safe.
        string? answer = null;
        var refusal = Record.Exception(() => answer = ReadAnswer(tokenizer, stream));

        if (refusal is null)
        {
            // The branch without a refusal: the former product rule acts without changes.
            Assert.True(
                WholeAnswerIsCompleteText(answer!),
                $"{caseName}: в ответ попал незакончённый символ, прочитано «{answer}»");
        }
        else
        {
            // The refusal branch: it must be explicit and typed, with the admission code, not an
            // accidental crash somewhere in the arithmetic.
            Assert.IsType<InvalidOperationException>(refusal);
            Assert.StartsWith("TEXT_GENERATOR_UTF8_ADMISSION_", refusal.Message);
        }
    }

    [Fact]
    public void GeneratorRefusesAnUnknownIdentifierInsteadOfReadingItAsEmpty_PendingGeneratorAdmission()
    {
        // THIS CHECK IS RED DELIBERATELY (item M02b). An unknown number has
        // no bytes in the vocabulary, and decoding silently gives emptiness. Silent
        // emptiness is worse than a refusal: the caller does not learn that the answer is lost.
        // The lawful repair is an explicit typed refusal before the choice.
        var tokenizer = ByteCodecVocabulary();
        // A number exactly past the boundary of the vocabulary.
        var stream = new[] { ByteCodecVocabularySize };

        // The precondition: the number is really outside the vocabulary.
        Assert.True(stream[0] >= tokenizer.VocabSize);

        string? answer = null;
        var refusal = Record.Exception(() => answer = ReadAnswer(tokenizer, stream));

        if (refusal is not null)
        {
            // An explicit typed refusal: precisely it is named the lawful repair above. The code
            // is pinned EXACTLY, and this is stricter than the former assertion: the refusal must report that
            // the NUMBER itself is unfit, not the chain of bytes. Different reasons mean different codes.
            Assert.IsType<InvalidOperationException>(refusal);
            Assert.Equal("TEXT_GENERATOR_UTF8_ADMISSION_IDENTIFIER_UNKNOWN", refusal.Message);
        }
        else
        {
            // A non-empty answer or a refusal, but not silent emptiness in place of a character.
            Assert.False(
                answer!.Length == 0,
                "неизвестный номер прочитан как пустота: вызывающий не узнаёт, что " +
                "ответ потерян, а должен получить явный отказ");
        }
    }
}
