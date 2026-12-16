// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using Experiments;
using Xunit.Abstractions;

namespace LlmFromScratch.Tests.ExperimentFixes;

// The wiring of the corrected reader in the real consumer
// (the work item "a hierarchical lesson contains the right last target",
// fix code FIX-HCL, card 53-hierarchical-local-history.md).
//
// Why this check exists. Next to it there is already a check of the reader itself on
// the historical panel of the experiment (seven orchestration events, one hundred and fifty-two
// training tokens, sixteen exam queries). But a check of
// a helper does not prove that it is called by the code that really computes
// the quality of the experiment. This check calls precisely the real consumer,
// the public method `E05HierarchicalPrediction.Run`, and asserts only what
// can be derived by hand from the meaning of the contract.
//
// Where in the source the wiring being checked passes:
//   34.Experiments/Experiments/E05HierarchicalPrediction.cs:101
//       the training of the hierarchy is passed to the single named seam
//       `E05LocalHierarchy.Fit`;
//   34.Experiments/Experiments/E05HierarchicalPrediction.cs:105-113
//       `E05HierarchyReader` is created, `Reset`, `Observe` of the current
//       token and `PredictNext` are called, and the reader's global answer is compared with
//       the real next event. There is no other reader in `Run`.
//
// The honest limit of this check, named directly. The assertions below do NOT distinguish
// the corrected address from the former one. The reason is not laziness but the product itself:
// the composition of the clusters inside `Run` is built by `MachineLearning.KMeansAlgorithm`
// (the call on line 84 of the same file), and its initial centres are chosen
// by a random generator with seed 42 (14.MachineLearning/Algorithms/KMeans.cs,
// lines 22-37). So for an arbitrary input the division into clusters cannot be
// derived by hand: it can only be repeated by simulating the product itself, while
// an expected value taken from the product is not proof.
// The only inputs whose division can be derived by hand are degenerate: if
// all the tokens have the same feature vector, all get into one cluster, and
// then the predicted cluster matches the source one, and the last observed
// event of the target is the current token itself, that is, the corrected and the former
// address match by construction and cannot be distinguished in principle.
// So a distinguishing input through `Run` with an expectation derived by hand is not
// invented here. The sensitivity of the wiring is proved by observation: below,
// the output of the check includes the actual number of right answers
// of the hierarchical leg, and this number is compared between a run with the fix and
// a run with the fix temporarily removed (the logs in
// artifacts/fbe/FIX-HCL/attempt-0001).
public sealed class HierarchicalLocalHistoryRunWiringTests
{
    // Where to print the observed numbers so that they get into the results file of the run.
    private readonly ITestOutputHelper _output;

    // xUnit itself passes the output sink for this check method here.
    public HierarchicalLocalHistoryRunWiringTests(ITestOutputHelper output) => _output = output;

    // The input length: five cycles of one hundred different events.
    private const int TokenCount = 500;

    // The number of different events in a cycle; it is also the number of unique training tokens.
    private const int CycleLength = 100;

    // The training share in `Run` equals 0.8, so training gets the first 400 tokens.
    private const int ExpectedTrainCount = 400;

    // The validation part is the other 100 tokens, so there are 99 pairs to predict.
    private const int ExpectedValidationPairs = 99;

    // The vocabulary size in `Run` is computed as the largest training token plus one.
    private const int ExpectedVocabSize = 100;

    // The number of clusters in `Run`: no fewer than five, no more than fifty, otherwise
    // the number of unique tokens divided by five, that is, one hundred divided by five.
    private const int ExpectedClusterCount = 20;

    [Fact]
    public void RealRunConsumer_ReachesFixedReaderSeam_AndCountsOverEveryValidationPair()
    {
        // ── Step 1. An input that satisfies the consumer's own guards ─────────

        // A pure cycle of events: each event has exactly one observed
        // successor, so the counting transition model is trained unambiguously.
        var tokens = new List<int>(TokenCount);
        // The token at position i equals i modulo the cycle length.
        for (var index = 0; index < TokenCount; index++)
            tokens.Add(index % CycleLength);

        // The consumer's guard requires no fewer than ten tokens; we have five hundred.
        Assert.True(tokens.Count >= 10);
        // The second guard requires no fewer than fifty unique training tokens;
        // the first four hundred tokens have exactly one hundred of them, and this is counted by hand.
        Assert.Equal(ExpectedVocabSize, tokens.Take(ExpectedTrainCount).Distinct().Count());

        // ── Step 2. Calling the real consumer ─────────────────────────────────

        // This is the very public method that computes the quality of experiment E05.
        var runResult = new E05HierarchicalPrediction().Run(tokens);
        // A refusal here would mean that the wiring does not reach the seam at all.
        Assert.True(runResult.IsSuccess, runResult.ErrorMessage);
        // The value of the result is needed further on to examine both legs of the experiment.
        var experiment = runResult.Value!;

        // ── Step 3. Expectations derived by hand from the meaning of the contract ──

        // The experiment must name itself by its own name.
        Assert.Equal("E05", experiment.ExperimentId);

        // The consumer's note is derived by hand: twenty clusters, a vocabulary
        // size of one hundred, one hundred unique training tokens. This proves that
        // the seam received exactly the inputs on which it must work.
        Assert.Equal(
            $"K={ExpectedClusterCount}, vocabSize={ExpectedVocabSize}, seenTokens={ExpectedVocabSize}",
            experiment.Notes);

        // Both legs of the experiment must report the length of the original set without distortion.
        Assert.Equal(TokenCount, experiment.Baseline.DatasetTokenCount);
        Assert.Equal(TokenCount, experiment.Enhanced.DatasetTokenCount);

        // The flat counting model on a pure cycle must be exact: each
        // row of its table has exactly one non-zero column, the real
        // successor, so all ninety-nine validation pairs are guessed.
        // The one here is written by hand from this reasoning, not taken from the code.
        Assert.Equal(1.0, experiment.Baseline.AccuracyFraction);

        // The share of the hierarchical leg must be the share of a whole number of right
        // answers out of ninety-nine validation pairs: by the contract the reader
        // gives exactly one prediction for each pair. A non-integer product
        // would mean another denominator, that is, another reading loop.
        var enhancedCorrectExact = experiment.Enhanced.AccuracyFraction * ExpectedValidationPairs;
        // Rounding to the nearest whole number gives exactly the number of right answers.
        var enhancedCorrect = (int)Math.Round(enhancedCorrectExact);
        // A deviation from a whole number is allowed only within the division error.
        Assert.True(
            Math.Abs(enhancedCorrectExact - enhancedCorrect) < 1e-9,
            $"Доля иерархической ноги {experiment.Enhanced.AccuracyFraction} не является долей целого числа правильных ответов из {ExpectedValidationPairs}.");
        // The number of right answers cannot be negative or greater than the number of pairs.
        Assert.InRange(enhancedCorrect, 0, ExpectedValidationPairs);

        // ── Step 4. An observation for comparing runs, not an assertion ───────

        // These lines are printed into the results file of the run. A run with the address
        // fix temporarily removed gives another number here, and it is exactly this
        // comparison that proves that the real consumer reads the trained
        // table by the corrected address. The number itself is not an expectation.
        _output.WriteLine($"FIX-HCL-RUN-WIRING enhanced_correct={enhancedCorrect} of {ExpectedValidationPairs}");
        _output.WriteLine($"FIX-HCL-RUN-WIRING enhanced_accuracy={experiment.Enhanced.AccuracyFraction:R}");
        _output.WriteLine($"FIX-HCL-RUN-WIRING baseline_accuracy={experiment.Baseline.AccuracyFraction:R}");
        _output.WriteLine($"FIX-HCL-RUN-WIRING notes={experiment.Notes}");
    }
}
