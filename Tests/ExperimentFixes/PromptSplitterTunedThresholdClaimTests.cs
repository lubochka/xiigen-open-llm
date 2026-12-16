// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using ExperimentV2Result = ExperimentsV2.ExperimentV2Result;

// Removing the false claim of a tuned threshold in the request splitting experiment
// (the class ExperimentsV2.E21PromptSplitter, experiment twenty-one, "request splitter").
//
// What was wrong, in human terms. The experiment reported a number as a "tuned threshold"
// and printed it into the note about the result. There was no tuning. A private search went through
// the values from 0.20 to 0.90, but the value being tried was not part of the score with which
// it was compared: the score at each step came out one and the same, so the winner was
// always the very first candidate, and the search returned 0.20 with any data.
// The default value 0.40 written in the code was unreachable.
//
// And even a right number would have had nowhere to go. The enhanced arm of the experiment calls
// the product request decomposer from project twenty-nine, and it accepts
// only the request itself: it has neither a threshold, nor a setting, nor a constructor with a number.
// This is checked here separately, so that the removal of the search rests on a fact of the code
// and not on the executor's memory.
//
// What is checked now. The experiment no longer gives out any number as a tuned
// threshold: the scaling signal field equals zero, the caption says directly that
// there is no measurement, and the word "threshold" occurs neither in the caption nor in the note.
//
// Sensitivity to breakage. The very same check is applied to the restored
// old form of the result: if it does not fail on it, then the sensitivity check
// itself fails. A green check that would pass on the old code too is
// impossible here.
//
// The dose of this check: zero training, zero forward and backward passes of the model,
// zero optimizer updates, zero disk accesses and exactly one run of the experiment.
public sealed class PromptSplitterTunedThresholdClaimTests
{
    // The words with which the former caption claimed a tuning. Not one of them may
    // remain in what the experiment publishes about itself.
    private static readonly string[] TuningClaimWords = ["threshold", "порог", "tuned", "подобран"];

    // The main regression of the defect: the result of the experiment has no number passed off as a tuned threshold.
    [Fact]
    public void Result_PublishesNoNumberAsATunedThreshold()
    {
        // One run of the experiment at the first tier: exactly as much as the check needs.
        var run = new ExperimentsV2.E21PromptSplitter().Run(tier: 1);

        // The experiment must do its work: without a result there is nothing to check.
        Assert.True(run.IsSuccess, run.ErrorMessage);
        Assert.NotNull(run.Value);

        // The same analysis that is applied below to the old form of the result.
        AssertNoTuningClaim(run.Value!);
    }

    // An honest replacement: the field is not simply zeroed, it is captioned as "there is no measurement".
    // A silent zero without a caption would be read as a measured quantity.
    [Fact]
    public void Result_SaysPlainlyThatNoScalingSignalWasMeasured()
    {
        var run = new ExperimentsV2.E21PromptSplitter().Run(tier: 1);
        Assert.True(run.IsSuccess, run.ErrorMessage);

        // The caption is non-empty: an empty string does not explain the zero field to the reader.
        Assert.False(string.IsNullOrWhiteSpace(run.Value!.ScalingSignalNote));
        // And it says directly that there is no signal, and does not call zero a measured value.
        Assert.Contains("no scaling signal", run.Value!.ScalingSignalNote, StringComparison.OrdinalIgnoreCase);
    }

    // The sensitivity check. The old form of the result is restored verbatim: that very
    // number 0.20 in the signal field, that very caption about a tuned threshold and that very
    // note with "threshold=". The analysis must fail on it. If it passes,
    // then the analysis catches nothing, and it is this check that fails.
    [Fact]
    public void SameCheck_FailsOnTheRestoredBrokenResultShape()
    {
        var brokenShape = BuildPreFixResultShape();

        // The analysis must reject the old form of the result.
        var failure = Record.Exception(() => AssertNoTuningClaim(brokenShape));

        Assert.NotNull(failure); // Silence here would mean that the check is blind.
        Assert.IsAssignableFrom<Xunit.Sdk.XunitException>(failure);
    }

    // Why the removed search was not a measurement: the value it tried was not part
    // of the score. A local copy of the old logic confirms this on data and not in words:
    // with any set of rows it returns the first candidate, 0.20.
    [Theory]
    [InlineData(0)]   // An empty set: the score is always zero.
    [InlineData(7)]   // All the rows are "guessed": the score is always the maximum.
    [InlineData(13)]  // Not one is guessed: the score is always zero.
    public void RemovedSearch_ReturnedItsFirstCandidateForAnyData(int rowCount)
    {
        // The old search verbatim: trying values from 0.20 to 0.90 in steps of 0.05, while the score does not
        // depend on the value tried; this is exactly what the defect was.
        static double RemovedTuneThreshold(int constantScoreRows)
        {
            double best = 0.4; int bestScore = -1;
            for (double t = 0.20; t <= 0.90; t += 0.05)
            {
                int score = constantScoreRows; // The score is the same at each step: t is not part of it.
                if (score > bestScore) { bestScore = score; best = t; }
            }
            return best;
        }

        // What is returned is always the first candidate tried, regardless of the data.
        Assert.Equal(0.20, RemovedTuneThreshold(rowCount), precision: 10);
        // And never the default value 0.40 written in the code.
        Assert.NotEqual(0.40, RemovedTuneThreshold(rowCount), precision: 10);
    }

    // A refutation checked by code and not by memory: there is physically no place to pass
    // a threshold to the product decomposer. If it ever gets a setting with such
    // a name, this check will fail and force a reconsideration of the removal of the search.
    [Fact]
    public void ProductionDecomposer_ExposesNoThresholdToTune()
    {
        var decomposer = typeof(SemanticCompiler29.Decomposer);

        // Not one public constructor accepts a threshold or a setting with a number.
        foreach (var constructor in decomposer.GetConstructors())
            AssertNoThresholdParameter(constructor.GetParameters(), $"конструктор {decomposer.Name}");

        // Not one public method of the decomposer itself accepts a threshold.
        foreach (var method in decomposer.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            AssertNoThresholdParameter(method.GetParameters(), $"метод {method.Name}");

        // And it has no public property with a threshold where the number could be put.
        var thresholdProperty = decomposer
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => p.Name.Contains("threshold", StringComparison.OrdinalIgnoreCase));
        Assert.Null(thresholdProperty);
    }

    // ── The common analysis, the same for the present and for the old form of the result ──────

    // Rejects any result of the experiment that passes off a number as a tuned threshold.
    private static void AssertNoTuningClaim(ExperimentV2Result result)
    {
        // The scaling signal field is exactly a neutral zero and not a leftover of the tuning.
        Assert.Equal(0.0, result.ScalingSignal);

        // The caption of the signal claims neither a threshold nor a tuning.
        foreach (var word in TuningClaimWords)
            Assert.DoesNotContain(word, result.ScalingSignalNote, StringComparison.OrdinalIgnoreCase);

        // The note about the result does not print a threshold in any language either.
        foreach (var word in TuningClaimWords)
            Assert.DoesNotContain(word, result.Notes, StringComparison.OrdinalIgnoreCase);
    }

    // Checks one list of parameters for the absence of a threshold or a numeric setting.
    private static void AssertNoThresholdParameter(ParameterInfo[] parameters, string owner)
    {
        var threshold = parameters.FirstOrDefault(p =>
            p.Name is not null && p.Name.Contains("threshold", StringComparison.OrdinalIgnoreCase));
        Assert.True(threshold is null, $"{owner} неожиданно принимает порог: {threshold?.Name}");
    }

    // A verbatim restoration of what the experiment published before the change: the number 0.20 from
    // the broken search, the caption about a tuned threshold and the note with "threshold=".
    // It is used only by the sensitivity check and is nowhere executed as an experiment.
    private static ExperimentV2Result BuildPreFixResultShape() => new()
    {
        ExperimentId      = "E21-PROMPT-SPLITTER",
        Tier              = 1,
        BaselinePrimary   = 0.5,
        EnhancedPrimary   = 0.75,
        PrimaryMetricName = "boundary_accuracy",
        LowerIsBetter     = false,
        ScalingSignal     = 0.20,
        ScalingSignalNote = "tuned_threshold (stable threshold → better generalisation)",
        Notes             = "examples=110, val=22, threshold=0.20, baseAcc=50.0%, enhAcc=75.0%"
    };
}
