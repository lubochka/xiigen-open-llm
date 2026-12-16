// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using Tokenizer;

namespace LlmFromScratch.Tests.ExperimentFixes;

// FIX-BR transfer, plan 40-bpe-realized-merge-objective.md, work row Q39.
//
// What is checked. Vocabulary training repeatedly picks the most useful adjacent
// pair of units and merges it. On the training text assigned by the card there is a
// pair that occurs MORE often but yields FEWER merges, so the two possible meanings
// of "useful" pick different winners and the choice is visible:
//
//   training text, five lines joined by one line feed: "///////", "x=>x", "y=>y",
//   "z=>z", "w=>w" — 27 bytes, vocabulary target 257, so exactly one merge is learned.
//
//   The pre-tokenizer splits it into these distinct fragments, each carrying how many
//   times it occurred: "///////" once, one line feed four times, "x"/"y"/"z"/"w"
//   twice each, and "=>" four times.
//
//   Counted as occurrences: the slash pair holds six adjacent positions inside the
//   run of seven slashes, while the "=>" pair holds one position in a fragment that
//   occurred four times, so six beats four and the slash pair wins.
//
//   Counted as merges that will actually happen: the run of seven slashes admits
//   only floor(7 / 2) = 3 non-overlapping replacements, while "=>" is a pair of two
//   different units and so admits all four, so four beats three and "=>" wins.
//
// These expectations are written out from that definition by hand, not read off the
// current implementation. The number of merges is proved by the length of the encoded
// training text: one merge pass shortens it by exactly as many units as it replaces,
// so 27 units become 27 - 3 = 24 under the occurrence objective and 27 - 4 = 23 under
// the realized objective.
//
// The historical cost recorded for this work row on other profiles is a fact already
// accepted by the project owner on 22 November 2026, not a gate, and is deliberately
// not re-measured here.
public sealed class BpeRealizedMergeLearningTests
{
    // The training text assigned by the card, §4: five lines joined by ONE line feed.
    // A C# "\n" escape is a single line feed regardless of how this file is stored,
    // which is why the card forbids the platform newline here.
    private const string TrainingText = "///////\nx=>x\ny=>y\nz=>z\nw=>w";

    // One merge beyond the 256 single-byte units, so exactly one choice is observable.
    private const int VocabTarget = 257;

    // The first learned unit always receives this identifier.
    private const int FirstLearnedTokenId = 256;

    // The identity values pinned by the card, §4. They come from the original
    // experiment, so they are an expectation this implementation has to meet, not a
    // number read off it: the corpus hash proves the training text used here is the
    // assigned one byte for byte, and each dictionary hash proves the lesson learned
    // under that objective is byte for byte the dictionary the experiment recorded.
    private const string AssignedCorpusSha256 =
        "b07ec7b8dbd7f319c2997554312f70853ba0cd10264dd3e329b33424284d684c";
    private const string DictionaryAfterOccurrenceObjectiveSha256 =
        "040851bc349e2c6cdb8e4e1089f989009d81901eed51aec867a0671f9e15a272";
    private const string DictionaryAfterRealizedObjectiveSha256 =
        "d93e193d77ec6e6f55e1086a998e8bd30b723f645e759a805c1310d683902db2";

    // The exact bytes of the training text, hashed the way the card hashes them.
    private static string TrainingTextSha256()
        => Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(
                    new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
                        .GetBytes(TrainingText)))
            .ToLowerInvariant();

    [Fact]
    public void DefaultTrainingStillPicksThePairWithTheMostOccurrences()
    {
        // The ordinary two-argument call every existing caller of vocabulary training
        // makes. It must keep learning exactly the dictionary it learned before.
        var tokenizer = new BpeTokenizer();

        // The training text is the one the card assigns, 27 bytes, proved by its hash.
        Assert.Equal(27, System.Text.Encoding.UTF8.GetByteCount(TrainingText));
        Assert.Equal(AssignedCorpusSha256, TrainingTextSha256());

        // Before the lesson the text is 27 raw byte units: nothing is merged yet.
        Assert.Equal(27, new BpeTokenizer().Encode(TrainingText).Count);

        var outcome = tokenizer.Train(TrainingText, VocabTarget);

        // One merge was learned and the requested size was reached.
        Assert.Equal(257, outcome.AchievedVocabSize);
        Assert.Equal(1, outcome.LearnedMergeCount);
        Assert.True(outcome.RequestedVocabSizeReached);
        Assert.Equal(257, tokenizer.VocabSize);

        // The winner is the pair of two slashes: the pair with six occurrences.
        Assert.Equal("//", tokenizer.Decode([FirstLearnedTokenId]));

        // It performs only three replacements, so the text loses three units: 27 - 3.
        Assert.Equal(24, tokenizer.Encode(TrainingText).Count);

        // The learned dictionary is byte for byte the one the experiment recorded for
        // this objective, which is what keeps every existing caller unchanged.
        Assert.Equal(
            DictionaryAfterOccurrenceObjectiveSha256,
            tokenizer.ComputeStateSha256());

        // The text still comes back exactly, as it did before this work row.
        Assert.Equal(TrainingText, tokenizer.Decode(tokenizer.Encode(TrainingText)));
    }

    [Fact]
    public void RealizedObjectivePicksThePairWithTheMostActualMerges()
    {
        // The same ordinary caller, now naming the realized-replacement objective.
        var tokenizer = new BpeTokenizer();

        // The same 27 raw byte units before the lesson, so both arms start equal.
        Assert.Equal(27, new BpeTokenizer().Encode(TrainingText).Count);

        var outcome = tokenizer.Train(
            TrainingText,
            VocabTarget,
            BpePairCountObjective.RealizedReplacements);

        // One merge was learned and the requested size was reached, as in the default.
        Assert.Equal(257, outcome.AchievedVocabSize);
        Assert.Equal(1, outcome.LearnedMergeCount);
        Assert.True(outcome.RequestedVocabSizeReached);
        Assert.Equal(257, tokenizer.VocabSize);

        // The winner is "=>", the pair with FOUR actual merges, and explicitly NOT the
        // pair of two slashes, which has six occurrences but only three actual merges.
        Assert.Equal("=>", tokenizer.Decode([FirstLearnedTokenId]));
        Assert.NotEqual("//", tokenizer.Decode([FirstLearnedTokenId]));

        // Four replacements really happened: the text loses four units, 27 - 4, one
        // more than the pair that merely occurred more often would have removed.
        Assert.Equal(23, tokenizer.Encode(TrainingText).Count);

        // And the dictionary learned here is byte for byte the one the experiment
        // recorded under this objective, and is NOT the one the default learns.
        Assert.Equal(
            DictionaryAfterRealizedObjectiveSha256,
            tokenizer.ComputeStateSha256());
        Assert.NotEqual(
            DictionaryAfterOccurrenceObjectiveSha256,
            tokenizer.ComputeStateSha256());

        // The text still comes back exactly: this work row changes what is learned,
        // not how units are applied or read back.
        Assert.Equal(TrainingText, tokenizer.Decode(tokenizer.Encode(TrainingText)));
    }

    [Fact]
    public void UnknownObjectiveIsRefusedBeforeTheLearnedDictionaryIsTouched()
    {
        // A tokenizer that already holds a learned dictionary.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(
            TrainingText,
            VocabTarget,
            BpePairCountObjective.RealizedReplacements);
        var learnedStateSha256 = tokenizer.ComputeStateSha256();

        // A value outside the two declared objectives is a programmer error.
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(
            () => tokenizer.Train(TrainingText, VocabTarget, (BpePairCountObjective)99));

        // The refusal names the objective argument, not some unrelated parameter.
        Assert.Equal("objective", refusal.ParamName);

        // The refusal happened BEFORE the vocabulary and merge table were reset: the
        // already learned dictionary is still there, byte for byte.
        Assert.Equal(learnedStateSha256, tokenizer.ComputeStateSha256());
        Assert.Equal(257, tokenizer.VocabSize);
        Assert.Equal("=>", tokenizer.Decode([FirstLearnedTokenId]));
    }

    // The boundary cases assigned by the card, §5: an even run, an odd run, a run
    // broken by other units inside one fragment, runs split across fragments, a pair
    // of two different units, a tie, and a pair of two units that were themselves
    // learned. Each expected winner is written out in the card from the definition of
    // the objective; here it is read back through the ordinary reader, because the
    // bytes of the first learned unit name the pair it was made of.
    //
    // Why these cases matter beyond the main check. They are what makes the run
    // counter observable: the counter must start over for every fragment and must be
    // broken by any pair of two different units, otherwise a later run inherits the
    // wrong parity and its replacements are miscounted or lost entirely.
    [Theory]
    // A run of four: two replacements, against a two-unit run occurring three times,
    // which is three replacements, so the pair of "b" wins.
    [InlineData("even-run", "aaaa\nbb\nbb\nbb", 257, "bb")]
    // A run of five still admits only two replacements, so the pair of "b" wins again.
    [InlineData("odd-run", "aaaaa\nbb\nbb\nbb", 257, "bb")]
    // Three separate two-unit runs inside one fragment: three replacements, which
    // beats the pair "bc" occurring twice.
    [InlineData("reset-within-chunk", "bc\nbc\naaXaaYaa", 257, "aa")]
    // The same three replacements, now spread over a fragment that occurred thrice.
    [InlineData("reset-between-chunks", "bc\nbc\naa\naa\naa", 257, "aa")]
    // Two different units never overlap, so both of its occurrences are replacements.
    [InlineData("distinct-pair", "abab", 257, "ab")]
    // Equal usefulness: the pair that appeared first in the text must win.
    [InlineData("first-tie", "ab\ncd", 257, "ab")]
    public void RealizedObjectiveCountsEachRunByItsReplacements(
        string caseName,
        string corpus,
        int vocabTarget,
        string expectedFirstLearnedUnit)
    {
        // The ordinary caller again, with the realized-replacement objective named.
        var tokenizer = new BpeTokenizer();

        var outcome = tokenizer.Train(
            corpus,
            vocabTarget,
            BpePairCountObjective.RealizedReplacements);

        // The case name is the first piece of data of each row, so the test runner
        // prints it in the name of a red case and says which boundary broke.
        Assert.False(string.IsNullOrEmpty(caseName));
        Assert.Equal(vocabTarget, outcome.AchievedVocabSize);
        Assert.Equal(
            expectedFirstLearnedUnit,
            tokenizer.Decode([FirstLearnedTokenId]));

        // Reading the text back is unaffected by which pair was chosen.
        Assert.Equal(corpus, tokenizer.Decode(tokenizer.Encode(corpus)));
    }

    [Fact]
    public void RealizedObjectiveAlsoCountsReplacementsOfUnitsItLearnedItself()
    {
        // The last boundary case of the card, §5: two lessons on one run of eight.
        // The first lesson merges the pair of "a" four times, leaving a run of four
        // learned units; the second must then count TWO replacements of the pair made
        // of that learned unit, not three overlapping occurrences.
        var tokenizer = new BpeTokenizer();

        var outcome = tokenizer.Train(
            "aaaaaaaa",
            258,
            BpePairCountObjective.RealizedReplacements);

        // Two merges were learned, so both lessons happened.
        Assert.Equal(258, outcome.AchievedVocabSize);
        Assert.Equal(2, outcome.LearnedMergeCount);

        // The first learned unit is the pair of two "a", the second is the pair of two
        // of those, that is four "a".
        Assert.Equal("aa", tokenizer.Decode([FirstLearnedTokenId]));
        Assert.Equal("aaaa", tokenizer.Decode([FirstLearnedTokenId + 1]));

        // Eight units became two: the card states this exact encoding.
        Assert.Equal(
            new List<int> { FirstLearnedTokenId + 1, FirstLearnedTokenId + 1 },
            tokenizer.Encode("aaaaaaaa"));
        Assert.Equal("aaaaaaaa", tokenizer.Decode(tokenizer.Encode("aaaaaaaa")));
    }
}
