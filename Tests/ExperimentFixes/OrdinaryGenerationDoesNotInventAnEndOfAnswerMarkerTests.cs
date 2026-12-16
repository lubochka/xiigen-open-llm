// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of candidate 3 of experiment ninety-nine: the ordinary generation branch no longer
// invents an end-of-answer marker from the last record of the trained vocabulary.
//
// THIS FILE IS PREPARED IN ADVANCE AND DELIBERATELY FAILS ON THE CURRENT CODE. The change
// of the generator itself waits for the file to be released: `09.Inference/TextGenerator.cs` and
// `01.Tokenizer/BpeTokenizer.cs` are part of the manifest of a measuring experiment, and a change
// in the middle of it would deprive the experiment of the proof that its sources did not change.
//
// What is wrong now. The end-of-answer marker is not allocated in the vocabulary but is taken as
// THE LAST RECORD of the trained vocabulary (`BpeTokenizer.EosToken` returns
// the vocabulary size minus one). The ordinary branch of the generator takes the marker precisely
// from there, whereas the detailed one takes the marker given by the caller and checked. So
// when the model outputs the word piece whose number accidentally turned out to be the last,
// the ordinary branch cuts the answer off.
//
// The exact boundary of the harm, measured and named directly, because the executor's first
// estimate was WIDER than the real one. The ordinary overloads return only
// text: the stop reason is computed in them and DISCARDED. So nobody tells
// an ordinary caller "the model has finished": the caller is given a shorter
// string and is not told the reason at all. This is a silent cut-off, not a false
// explanation. A false explanation would be worse, but it is not there on this path: the reason
// "end of answer" is returned only by the detailed overloads, and there the marker
// is given by the caller and checked, that is, the reason is truthful. So the acceptance below
// checks the TEXT of the ordinary branch, not its stop reason.
//
// Which piece becomes the end marker depends on the corpus and changes with each
// retraining, so a check fixed on an old vocabulary will not
// catch this. Experiment ninety-nine found this from a miss of a prediction: it
// predicted twenty refusals out of twenty, got nineteen, and analysed
// the only exception down to the mechanism: the model chose number 335, which
// turned out to be the word piece ` close`, and the ordinary branch left by the end marker.
//
// What it will become after the change (variant C). The ordinary branch stops taking the marker from
// the vocabulary and uses the one given by the caller or none, by the same mechanism
// that the product already uses in the detailed branch. The format of the saved vocabulary
// does not change, not a single one of the 3210 saved artifacts is affected, a service token
// is not needed. The number 3210 is measured by the FORM of an artifact, not by the file name: there are
// 3383 files named `tokenizer.json` in the tree, but 173 of them are a 147-byte field describer
// of a code crawler, not a vocabulary. The executor's former record named
// 3383, and that was an overstatement; the conclusion does not change with the correction, because 3210
// is greater than zero and the price stays a matter for the owner.
//
// Why this is a behavioural acceptance and not a structural one. The source of tokens here
// is substituted: the generator has an internal constructor that accepts a function
// for choosing a token, and the test project sees the internal members of the inference project.
// So the stream of numbers is set exactly, and the distinction is direct: on the current code
// a stream with the marker's number in the middle is cut off and receives the reason "end
// of answer", after the change it reaches the length limit and receives "length limit".
// Both versions compile this file, so the failure is an honest one and not "does not
// build".
//
// The references are taken from existing checks, not invented:
//   - `Tests/TextGeneratorKvCacheIntegrationTests.cs` fixes that for a vocabulary
//     of 256 tokens the end marker equals 255;
//   - `Tests/TokenizerEdgeCaseTests.cs` fixes that the marker lies inside
//     the range of the vocabulary;
//   - `Tests/CodeDocumentationGenerationTests.cs` fixes that the detailed
//     branch without a marker gives "length limit" and exactly four tokens.
//
// What this acceptance does NOT prove. It does not measure how often a cut-off happens in
// a working trained product: experiment ninety-nine proved reachability,
// not frequency, and said directly that the model in its generator arm is not trained and is not
// reproducible between runs. It does not improve the quality of answers and is not
// called that: the price of the change is that answers will become longer, up to the length limit, until
// the caller sets a marker, that is, more processor time.

namespace LlmFromScratch.Tests.ExperimentFixes;

using Inference;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
using TransformerModel.Caching;
using TransformerModel.Config;

public sealed class OrdinaryGenerationDoesNotInventAnEndOfAnswerMarkerTests
{
    // A tiny model configuration: here it is only a carrier of the form, the numbers for
    // choosing a token are supplied by the source below and are not taken from the model.
    private static ModelConfig TinyConfig() => new()
    {
        VocabSize = 256,
        ContextLen = 64,
        HiddenDim = 32,
        NumLayers = 2,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 64
    };

    // A vocabulary without training: 256 single-byte tokens, and the last record is
    // number 255. It is exactly the one that the current code considers the end-of-answer marker, and this
    // is fixed by an existing check of the cache's integrity.
    private static BpeTokenizer UntrainedTokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train("abc", 256);
        return tokenizer;
    }

    [Fact]
    public void VocabularyDeclaresNoEndOfAnswerMarkerAtAll()
    {
        // Variant (D): the vocabulary stops inventing an end marker and says
        // directly that it does not declare one. Formerly 255 would have been returned here,
        // the last record of a vocabulary of 256 tokens, that is, an ordinary byte
        // token; it is exactly this number that the current code took for a service marker.
        // The existing checks that fixed 255 and being inside the range
        // of the vocabulary are brought to the same truth in the same piece.
        var tokenizer = UntrainedTokenizer();
        Assert.Equal(256, tokenizer.VocabSize);
        Assert.Null(tokenizer.EosToken);
    }

    [Fact]
    public void OrdinaryGenerationRunsPastTheVocabularyLastEntryInsteadOfStopping()
    {
        // THE NAMED PROPERTY IS KEPT: the ordinary branch does not invent an end
        // marker and is not cut off on a vocabulary record. THE MECHANICS ARE CHANGED, and below
        // it is said exactly why they could not stay the same.
        //
        // Formerly number 255 came third in the stream, the last record of a vocabulary of
        // 256 tokens, the very one that the former code took for the end marker.
        // Now the admission of a whole character works by default, and byte 255 (0xFF)
        // is not a legitimate byte of the UTF-8 encoding at all, neither the start
        // of a character nor a continuation. So it can no longer be output, and
        // a stream with it does not reach the end. The property is checked with a legitimate
        // stream, while the unreachability of the very last record is asserted
        // separately, below: together this is stronger than the former single assertion.
        //
        // The name of the check is deliberately left as before: "passes by the last
        // record" now holds in a stronger form, "the last record
        // cannot be output at all". Renaming is for the architect to order.
        //
        // The numbers are chosen as single-byte printable characters so that the difference is
        // visible right in the text: for an untrained vocabulary the token number equals
        // the byte number. Instead of 255 there is 90, the letter "Z".
        var stream = new[] { 65, 66, 90, 67, 68 };
        var index = 0;
        var generator = new TextGenerator(
            new LlmModel(TinyConfig()),
            UntrainedTokenizer(),
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[Math.Min(index++, stream.Length - 1)]);

        // The ordinary branch: it returns ONLY text and does not give the stop reason
        // at all. So the difference is looked for in the text.
        var text = generator.Generate(
            "abc", stream.Length, 0f, 0, 1f, 7, CancellationToken.None);

        // The ordinary branch does not take the marker from the vocabulary, reaches the length limit,
        // and "CD" ends up at the end of the answer: there is no false cut-off.
        Assert.EndsWith("CD", text, StringComparison.Ordinal);

        // And the beginning of the answer is the former one: it is the false cut-off that is removed, not the output.
        Assert.StartsWith("AB", text, StringComparison.Ordinal);

        // THE NEW TRUTH ABOUT THE LAST VOCABULARY RECORD ITSELF. The former false
        // end marker, number 255, is now unreachable: the test
        // sampler can return it, but the product will refuse explicitly and with the admission
        // code, without letting an illegitimate byte into the answer. This assertion
        // turns red if the default value is switched back off.
        var lastEntry = UntrainedTokenizer().VocabSize - 1;
        var forcingGenerator = new TextGenerator(
            new LlmModel(TinyConfig()),
            UntrainedTokenizer(),
            layers => new KvCache(layers),
            (_, _, _, _, _) => lastEntry);
        var refusal = Assert.Throws<InvalidOperationException>(
            () => forcingGenerator.Generate("abc", 1, 0f, 0, 1f, 7, CancellationToken.None));
        Assert.Equal("TEXT_GENERATOR_UTF8_ADMISSION_SEQUENCE_INVALID", refusal.Message);
    }

    [Fact]
    public void DetailedGenerationWithADeclaredMarkerStillStopsOnIt()
    {
        // The legitimate case must stay legitimate: when the caller HAS SET
        // a marker and it is checked, stopping on it is the right behaviour, and
        // the change does not touch it. Without this check the change could be taken
        // for "early completion was removed altogether".
        var stream = new[] { 10, 20, 7, 30, 40 };
        var index = 0;
        var tokenizer = UntrainedTokenizer();
        var generator = new TextGenerator(
            new LlmModel(TinyConfig()),
            tokenizer,
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[Math.Min(index++, stream.Length - 1)]);

        var receipt = generator.GenerateDetailed(
            "abc", stream.Length, 0f, 0, 1f, 7, verifiedEosToken: 7, CancellationToken.None);

        // A stop on the third token, and the reason is precisely the end of the answer.
        Assert.Equal(3, receipt.GeneratedTokenCount);
        Assert.Equal("EOS", receipt.StopReason);
    }

    [Fact]
    public void DetailedGenerationWithoutAMarkerRunsToTheLengthLimit()
    {
        // A reference from an existing check of generating documentation: the detailed
        // branch without a set marker NEVER makes an early completion and
        // reaches the length limit. This is exactly the behaviour to which the change
        // brings the ordinary branch, so after the change the two branches converge and
        // do not diverge in different directions.
        //
        // THE NAMED PROPERTY IS KEPT, ONE DIGIT OF THE MECHANICS IS CHANGED: number 255
        // stood third in the stream, while byte 0xFF is not a legitimate byte
        // of the UTF-8 encoding at all, so after the default admission was switched on
        // it cannot be output, and the stream broke off with a refusal. Instead of it
        // a legitimate single-byte number 30 is taken: the property "without a marker it reaches
        // the length limit" is checked in exactly the same way, on five tokens.
        var stream = new[] { 10, 20, 30, 30, 40 };
        var index = 0;
        var generator = new TextGenerator(
            new LlmModel(TinyConfig()),
            UntrainedTokenizer(),
            layers => new KvCache(layers),
            (_, _, _, _, _) => stream[Math.Min(index++, stream.Length - 1)]);

        var receipt = generator.GenerateDetailed(
            "abc", stream.Length, 0f, 0, 1f, 7, verifiedEosToken: null, CancellationToken.None);

        Assert.Equal(stream.Length, receipt.GeneratedTokenCount);
        Assert.Equal("LENGTH_LIMIT", receipt.StopReason);
    }
}
