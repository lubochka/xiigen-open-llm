// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the transfer of the candidate of experiment ninety-eight: the training of the vocabulary of word
// pieces reports whether the requested size was reached.
//
// What was wrong. The training loop exited for two different reasons, on
// reaching the requested size and on exhausting the adjacent pairs, and from outside
// both looked the same: the method returned `void`. A caller that computed
// the size of the embedding matrix from the requested 2048 got 336 and learned of
// this only if it guessed by itself to read the actual vocabulary size.
// Experiment ninety-eight measured this directly: the requests 629 and 2048 on a corpus of 21
// distinct pieces gave byte for byte one and the same state.
//
// Why this is not theoretical harm. Two live callers work around the silent
// unreachability in OPPOSITE ways, and the knowledge lives in comments, not
// in the contract: the capability trainer mixes 512 synthetic words
// into the corpus so that the request is guaranteed to be reached
// (`18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs`, line 4074,
// next to the setting where the vocabulary size is given by the literal 512), while the tool
// of the student controls deliberately does NOT mix them in and accepts the shortfall
// (`tools/Rp01StudentControls/Program.cs`, line 89, where this is said directly in
// a comment). The loader of the base model does notice the divergence, but already after
// it has built the model and saved the checkpoint, and it blames the artifact, not
// the corpus (`tools/ContinuousLearningBaseBootstrap/Program.cs`, lines 1099 and
// 1157).
//
// Why the acceptance is behavioural and not structural. The distinction is available directly from
// the behaviour: train on a small corpus with a large request, and the outcome will say that
// the request is not reached and why. On the former code such an outcome did not exist
// at all, so the assertions below do not merely fail on it, they cannot even be expressed.
// The separate contract assertion below runs on the former code too, and there
// it fails: it reads the declared return type.
//
// What this acceptance does NOT prove. It does not change and does not check the quality
// of training: the learned vocabulary must stay THE SAME, and this is checked
// separately: the existing checks pin the state fingerprints taken from the
// tokenizer before the former transfer, and they must keep matching.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using Tokenizer;

public sealed class BpeTrainingReportsWhetherRequestedVocabSizeWasReachedTests
{
    // A corpus on which the request IS REACHED. It is taken verbatim from the existing
    // check `BpeNoMatchCopyTests`, where the state fingerprints taken from the tokenizer
    // BEFORE the former transfer are pinned to it. Therefore it serves
    // here as a reference with an answer known in advance in two senses at once: both for
    // the reachability of the request and for the learned state staying unchanged byte for byte.
    private const string ReachableCorpus =
        "the quick brown fox jumps over the lazy dog the quick brown fox " +
        "a tokenizer learns merges from repeated pieces of ordinary text " +
        "the tokenizer learns the pieces the tokenizer repeats the pieces";

    // The historical fingerprints of the same corpus: the size, the number of tokens and the fingerprint
    // of the state. This is a record of the past, not an output of the current code.
    private static readonly (int Vocab, string StateSha256)[] ReachableReference =
    [
        (260, "a5e6c4f48f0b4f6b2dec33d2b07af4d574a96010f5aef3ff8dbd31a28bd53cd2"),
        (288, "41448a7971f75b41df5e3e79b03d70864bb53a125f45116f520bf11e7b28601b"),
        (320, "3278531fbd374e077f8c84aa4ee006d9dbf6303f7b79e2a79490d76302479296"),
    ];

    // A corpus on which the request is NOT reached: every piece is distinct, and the pairs
    // run out before the requested size. It is taken verbatim from the existing
    // check `BpeWeightedChunkTests`, where the reached size 286 is pinned
    // directly with the explanation "training stops earlier when there is nothing
    // more to merge". That is, the answer on this corpus is known in advance and is not
    // derived from the current code.
    private const string UnreachableCorpus =
        "alpha beta gamma delta epsilon zeta eta theta";

    private const int UnreachableRequest = 300;
    private const int UnreachableAchieved = 286;

    [Fact]
    public void UnreachableRequestIsReportedWithItsReasonAndShortfall()
    {
        var tokenizer = new BpeTokenizer();

        // The outcome of training now exists. On the former code the method returned
        // `void`, so this line did not compile there at all.
        var outcome = tokenizer.Train(UnreachableCorpus, UnreachableRequest);

        // The request is not reached, and this is said directly, not derived by the caller.
        Assert.False(outcome.RequestedVocabSizeReached);
        Assert.Equal(
            BpeTrainingExitReason.AdjacentPairsExhausted,
            outcome.ExitReason);

        // The numbers match the answer pinned in advance: 300 requested,
        // 286 obtained, a shortfall of 14.
        Assert.Equal(UnreachableRequest, outcome.RequestedVocabSize);
        Assert.Equal(UnreachableAchieved, outcome.AchievedVocabSize);
        Assert.Equal(UnreachableRequest - UnreachableAchieved, outcome.VocabSizeShortfall);

        // The outcome does not diverge from the vocabulary itself: the reached size is the same
        // size that the vocabulary reports about itself, not a separately computed
        // number that could diverge.
        Assert.Equal(tokenizer.VocabSize, outcome.AchievedVocabSize);

        // And it agrees with the number of learned merges: 256 single-byte tokens
        // plus one token for each merge.
        Assert.Equal(256 + outcome.LearnedMergeCount, outcome.AchievedVocabSize);
    }

    [Theory]
    [InlineData(260)]
    [InlineData(288)]
    [InlineData(320)]
    public void ReachedRequestIsReportedAsReachedWithoutShortfall(int vocabSize)
    {
        var tokenizer = new BpeTokenizer();
        var outcome = tokenizer.Train(ReachableCorpus, vocabSize);

        // The lawful case: the request is reached, the exit reason is precisely reaching
        // the size, there is no shortfall.
        Assert.True(outcome.RequestedVocabSizeReached);
        Assert.Equal(
            BpeTrainingExitReason.RequestedSizeReached,
            outcome.ExitReason);
        Assert.Equal(vocabSize, outcome.RequestedVocabSize);
        Assert.Equal(vocabSize, outcome.AchievedVocabSize);
        Assert.Equal(0, outcome.VocabSizeShortfall);
        Assert.Equal(tokenizer.VocabSize, outcome.AchievedVocabSize);
    }

    [Fact]
    public void LegitimateTrainingLearnsExactlyTheSameVocabularyAsBefore()
    {
        // This is the main protection of the transfer: the outcome may be reported only if the
        // learned vocabulary itself did not change by a single byte. The fingerprints below were taken from
        // the tokenizer BEFORE the former transfer and are pinned by an existing
        // check; if adding the outcome had shifted even one merge or their
        // order, they would not have matched.
        foreach (var (vocab, stateSha256) in ReachableReference)
        {
            var tokenizer = new BpeTokenizer();
            var outcome = tokenizer.Train(ReachableCorpus, vocab);

            Assert.Equal(vocab, tokenizer.VocabSize);
            Assert.Equal(stateSha256, tokenizer.ComputeStateSha256());

            // And the outcome describes precisely this state, not its own idea of it.
            Assert.Equal(vocab, outcome.AchievedVocabSize);
            Assert.True(outcome.RequestedVocabSizeReached);
        }
    }

    [Fact]
    public void UnreachableTrainingAlsoLearnsExactlyTheSameVocabularyAsBefore()
    {
        // The unreachable case must also stay as before: training on the same
        // corpus twice gives byte for byte one state, and the reached size
        // equals the number pinned in advance.
        var first = new BpeTokenizer();
        var firstOutcome = first.Train(UnreachableCorpus, UnreachableRequest);
        var second = new BpeTokenizer();
        var secondOutcome = second.Train(UnreachableCorpus, UnreachableRequest);

        Assert.Equal(UnreachableAchieved, first.VocabSize);
        Assert.Equal(first.ComputeStateSha256(), second.ComputeStateSha256());
        Assert.Equal(firstOutcome, secondOutcome);

        // The text on which the vocabulary was trained is still restored exactly.
        Assert.Equal(
            UnreachableCorpus,
            first.Decode(first.Encode(UnreachableCorpus)));
    }

    [Fact]
    public void RequestedSizeBelowTheByteFloorIsStillRejectedAsBefore()
    {
        // The argument check is DELIBERATELY left as an exception: a size below 256
        // is a programmer's error, not a property of the data, and replacing it with a refusal would be
        // a separate factor. This check pins that the transfer did not
        // touch it.
        var tokenizer = new BpeTokenizer();
        Assert.Throws<ArgumentOutOfRangeException>(
            () => tokenizer.Train(ReachableCorpus, 255));
    }

    [Fact]
    public void TrainingNoLongerEndsSilently()
    {
        // A contract assertion that runs on the FORMER code too, and there
        // it fails, because the method declared a `void` return. The other
        // assertions of this file would not compile on the former code at all,
        // so precisely this one serves as the distinguishing one that can be run on both
        // versions.
        var train = typeof(BpeTokenizer).GetMethod(
            nameof(BpeTokenizer.Train),
            BindingFlags.Public | BindingFlags.Instance,
            [typeof(string), typeof(int)]);
        Assert.NotNull(train);
        Assert.NotEqual(typeof(void), train!.ReturnType);
        Assert.Equal(typeof(BpeTrainingOutcome), train.ReturnType);
    }

    [Fact]
    public void ExitReasonCoversBothWaysTheLoopCanEndAndNothingElse()
    {
        // There are exactly two exit reasons, and both are reachable on the references above. If
        // a third one appears, this check will fail loudly and not accept it silently.
        var reasons = Enum.GetValues<BpeTrainingExitReason>();
        Assert.Equal(2, reasons.Length);
        Assert.Contains(BpeTrainingExitReason.RequestedSizeReached, reasons);
        Assert.Contains(BpeTrainingExitReason.AdjacentPairsExhausted, reasons);

        // And both are really observed, not only declared.
        var reached = new BpeTokenizer().Train(ReachableCorpus, 260);
        var exhausted = new BpeTokenizer().Train(UnreachableCorpus, UnreachableRequest);
        Assert.Equal(BpeTrainingExitReason.RequestedSizeReached, reached.ExitReason);
        Assert.Equal(BpeTrainingExitReason.AdjacentPairsExhausted, exhausted.ExitReason);
    }
}
