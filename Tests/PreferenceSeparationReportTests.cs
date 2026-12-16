// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Tests of separating three different quantities that were formerly called by the one word
// "accuracy" in the reports of the experiment.
//
// All the numbers are taken from the already saved reading of experiment P02-PRIMARY-01: not a single
// call to the model, not a single update of the weights. The tests call the active
// builder of the report, which is compiled both into the host of the experiment and here; the test has
// no copy of the formula of its own.

namespace LlmFromScratch.Tests;

using System.Text.Json;
using P0201Experiment;

public sealed class PreferenceSeparationReportTests
{
    /// <summary>The rejected sides of the two training pairs of the experiment, as the experiment itself sets them.</summary>
    private static readonly Dictionary<string, string> RejectedSideByRowId =
        new(StringComparer.Ordinal) { ["T1"] = "-", ["T2"] = "+" };

    /// <summary>
    /// A negative control from the assignment: in the second training pair after arm A
    /// the policy still puts the wrong character above the right one, while relative to the reference
    /// it has moved in the needed direction anyway. The three quantities must diverge.
    /// </summary>
    [Fact]
    public void SecondTrainingPairAfterFirstArmSeparatesImprovementPreferenceAndCorrectAnswer()
    {
        var recorded = LoadRecordedArm("arm_a");

        var separation = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            RejectedSideByRowId,
            recorded.StepRewardMargins);

        var secondPair = separation.Rows.Single(row => row.RowId == "T2");

        // The recorded difference chosen - rejected of the second pair after arm A.
        Assert.Equal(-0.1827326d, secondPair.PolicyLogProbabilityDifference, 7);
        // Relative to the reference the shift is positive: the first quantity is true.
        Assert.True(secondPair.PanelPairReferenceRelativeImprovement);
        // The policy itself prefers the wrong character: the second quantity is false.
        Assert.False(secondPair.PolicyPreferenceWin);
        // The generated answer is wrong: the third quantity is false.
        Assert.False(secondPair.GeneratedAnswerCorrect);
        // A direct check against the former substitution of notions: these two flags are not equal.
        Assert.NotEqual(secondPair.PanelPairReferenceRelativeImprovement, secondPair.PolicyPreferenceWin);
        // And the correctness of the answer does not repeat the improvement relative to the reference either.
        Assert.NotEqual(secondPair.PanelPairReferenceRelativeImprovement, secondPair.GeneratedAnswerCorrect);
        // The answer field carries the generated string as it is; that it is not derived from
        // the log probabilities is proven by a separate divergence test below.
        Assert.Equal("+", secondPair.ProducedAnswer);
        Assert.Equal("-", secondPair.GoldAnswer);
    }

    /// <summary>A positive pair has its own difference of the sides greater than zero.</summary>
    [Fact]
    public void FirstTrainingPairAfterFirstArmKeepsItsOwnPositiveSideDifference()
    {
        var recorded = LoadRecordedArm("arm_a");

        var separation = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            RejectedSideByRowId,
            recorded.StepRewardMargins);

        var firstPair = separation.Rows.Single(row => row.RowId == "T1");

        // The recorded difference chosen - rejected of the first pair after arm A.
        Assert.Equal(1.8790083d, firstPair.PolicyLogProbabilityDifference, 6);
        // Here all three flags match by sign, and this does not make them one quantity.
        Assert.True(firstPair.PanelPairReferenceRelativeImprovement);
        Assert.True(firstPair.PolicyPreferenceWin);
        Assert.True(firstPair.GeneratedAnswerCorrect);
    }

    /// <summary>
    /// A protection of the third quantity, the correctness of the answer, from being substituted by the second one,
    /// the choice of the side of the pair. On the recorded rows of the experiment these two flags match
    /// in all sixteen observations (two arms × four rows of the panel × before and after),
    /// so an implementation that instead of comparing the string given out with the right one computed
    /// the sign of the difference of the sides would pass all the other tests unnoticed. Here the panel
    /// is built by hand precisely so that the flags diverge, and in BOTH directions:
    /// one row is answered right with the side lost, the other is answered wrong with
    /// the side won. Both cases stand in one test, because they catch one and the same
    /// single substitution from two sides and work on one and the same built panel.
    /// These observations are computed by the active builder: the test has no copy of the formula of its own,
    /// there are no calls to the model and no updates of the weights.
    /// </summary>
    [Fact]
    public void CorrectAnswerAndPreferenceWinDivergeInBothDirectionsOnConstructedRows()
    {
        // The capture of the reference: both rows are needed only as the base of comparison for the first quantity.
        var reference = new[]
        {
            new PanelObservation { RowId = "D1", Gold = "+", Produced = "+", TrainingRow = true, LogProbabilityOfPlus = -2.0d, LogProbabilityOfMinus = -0.4d }, // In the reference the right character is even further below the wrong one.
            new PanelObservation { RowId = "D2", Gold = "-", Produced = "-", TrainingRow = true, LogProbabilityOfPlus = -0.5d, LogProbabilityOfMinus = -0.9d } // In the reference the right character is also below the wrong one.
        };
        // The capture of the policy: it is precisely here that the flags are purposely pulled apart in different directions.
        var policy = new[]
        {
            new PanelObservation { RowId = "D1", Gold = "+", Produced = "+", TrainingRow = true, LogProbabilityOfPlus = -1.2d, LogProbabilityOfMinus = -0.4d }, // The answer is right, but the side is lost.
            new PanelObservation { RowId = "D2", Gold = "-", Produced = "+", TrainingRow = true, LogProbabilityOfPlus = -1.1d, LogProbabilityOfMinus = -0.3d } // The answer is wrong, but the side is won.
        };
        // The rejected sides of both built pairs are declared explicitly.
        var rejectedSide = new Dictionary<string, string>(StringComparer.Ordinal) { ["D1"] = "-", ["D2"] = "+" };

        // The built panel has no receipts of the trainer's steps: the test concerns the per-row flags.
        var separation = PreferenceSeparationReport.Build(reference, policy, rejectedSide, Array.Empty<double>());

        var correctButLosingSide = separation.Rows.Single(row => row.RowId == "D1");
        // The difference of the right and the wrong side is negative: the policy did not choose the right side.
        Assert.Equal(-0.8d, correctButLosingSide.PolicyLogProbabilityDifference, 10);
        Assert.False(correctButLosingSide.PolicyPreferenceWin);
        // But the string given out matched the right one, and the correctness of the answer is read precisely from it.
        Assert.True(correctButLosingSide.GeneratedAnswerCorrect);
        // A direct oracle of the substitution: on this row the two flags must be different.
        Assert.NotEqual(correctButLosingSide.GeneratedAnswerCorrect, correctButLosingSide.PolicyPreferenceWin);

        var wrongAnswerButWinningSide = separation.Rows.Single(row => row.RowId == "D2");
        // The mirror case: the right side is above the wrong one, while the character given out is still wrong.
        Assert.Equal(0.8d, wrongAnswerButWinningSide.PolicyLogProbabilityDifference, 10);
        Assert.True(wrongAnswerButWinningSide.PolicyPreferenceWin);
        Assert.False(wrongAnswerButWinningSide.GeneratedAnswerCorrect);
        // The same oracle from the other side: the substitution breaks with the reverse divergence too.
        Assert.NotEqual(wrongAnswerButWinningSide.GeneratedAnswerCorrect, wrongAnswerButWinningSide.PolicyPreferenceWin);

        // The count of right answers rests on the strings given out and not on the signs of the differences:
        // D1 is answered right, while the policy chose the right side on D2. The lists of rows
        // of these two quantities do not just differ in numbers: they do not overlap at all.
        Assert.Equal(new[] { "D1" }, separation.GeneratedAnswerCorrectness.AllRows.CorrectRowIds);
        Assert.Equal(new[] { "D2" }, separation.GeneratedAnswerCorrectness.AllRows.IncorrectRowIds);
        Assert.Equal(new[] { "D2" }, separation.Rows.Where(row => row.PolicyPreferenceWin).Select(row => row.RowId).ToArray());
    }

    /// <summary>
    /// The main test of the substitution: on one and the same recorded rows the three quantities
    /// give three different numbers. Any implementation that computes them by one formula
    /// must fail this test.
    /// </summary>
    [Fact]
    public void ThreeQuantitiesOfTheSameArmProduceThreeDifferentNumbers()
    {
        var recorded = LoadRecordedArm("arm_a");

        var separation = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            RejectedSideByRowId,
            recorded.StepRewardMargins);

        // The share of the STEPS of the arm with a positive mean weighted margin: three steps out of four.
        Assert.Equal(0.75d, separation.StepPositiveMeanRewardMarginRate.Value!.Value, 10);
        Assert.Equal(3, separation.StepPositiveMeanRewardMarginRate.Numerator);
        Assert.Equal(4, separation.StepPositiveMeanRewardMarginRate.Denominator);

        // The neighbouring panel quantity under its own name: both training pairs of the panel improved.
        Assert.Equal(1.0d, separation.PanelPairReferenceRelativeImprovementRate.Value!.Value, 10);
        Assert.Equal(2, separation.PanelPairReferenceRelativeImprovementRate.Numerator);
        Assert.Equal(2, separation.PanelPairReferenceRelativeImprovementRate.Denominator);

        // The share of choosing the right side of a pair: only one pair out of two.
        Assert.Equal(0.5d, separation.PolicyPreferenceWinRate.Value!.Value, 10);
        Assert.Equal(1, separation.PolicyPreferenceWinRate.Numerator);
        Assert.Equal(2, separation.PolicyPreferenceWinRate.Denominator);

        // The actual right answers: two rows of the panel out of four, with the list of rows.
        Assert.Equal(2, separation.GeneratedAnswerCorrectness.AllRows.Correct);
        Assert.Equal(4, separation.GeneratedAnswerCorrectness.AllRows.Total);
        Assert.Equal(new[] { "T1", "E2" }, separation.GeneratedAnswerCorrectness.AllRows.CorrectRowIds);
        Assert.Equal(new[] { "T2", "E1" }, separation.GeneratedAnswerCorrectness.AllRows.IncorrectRowIds);
        Assert.Equal(1, separation.GeneratedAnswerCorrectness.TrainingRows.Correct);
        Assert.Equal(2, separation.GeneratedAnswerCorrectness.TrainingRows.Total);
        Assert.Equal(1, separation.GeneratedAnswerCorrectness.ExamRows.Correct);
        Assert.Equal(2, separation.GeneratedAnswerCorrectness.ExamRows.Total);

        // The quantities of one arm differ: the share of steps with a positive mean
        // margin is 0.750, the share of pairs of the final panel 1.000, the choice of the right side
        // 0.500, the actual right answers 2 out of 4. One name for two different numbers is not permissible.
        Assert.NotEqual(
            separation.StepPositiveMeanRewardMarginRate.Value!.Value,
            separation.PanelPairReferenceRelativeImprovementRate.Value!.Value);
        Assert.NotEqual(
            separation.PanelPairReferenceRelativeImprovementRate.Value!.Value,
            separation.PolicyPreferenceWinRate.Value!.Value);
    }

    /// <summary>
    /// The share of improvement relative to the reference, 0.75, is accompanied by zero new right
    /// answers: the number of right rows before and after arm A is the same. It is precisely this pair
    /// of numbers that was the deception of the former report.
    /// </summary>
    [Fact]
    public void ImprovementRateOfThreeQuartersComesWithNoNewCorrectAnswer()
    {
        var recorded = LoadRecordedArm("arm_a");

        // Separating the state of the reference against itself gives the count of right answers "before".
        var before = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Reference,
            RejectedSideByRowId,
            recorded.StepRewardMargins);
        // Separating the state of the policy against the reference gives the count of right answers "after".
        var after = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            RejectedSideByRowId,
            recorded.StepRewardMargins);

        // The share of steps with a positive mean weighted margin equals 0.750.
        Assert.Equal(0.75d, after.StepPositiveMeanRewardMarginRate.Value!.Value, 10);
        Assert.Equal(2, before.GeneratedAnswerCorrectness.AllRows.Correct);
        Assert.Equal(2, after.GeneratedAnswerCorrectness.AllRows.Correct);
        // A comparison of the reference with itself does not give a single improvement relative to the reference.
        Assert.Equal(0.0d, before.PanelPairReferenceRelativeImprovementRate.Value!.Value, 10);
        // The correctness of the answer is the same in both captures and is not equal to zero.
        Assert.Equal(
            before.GeneratedAnswerCorrectness.AllRows.CorrectRowIds,
            after.GeneratedAnswerCorrectness.AllRows.CorrectRowIds);
    }

    /// <summary>In the second arm the picture is the same: there is an improvement against the reference, the right side is not chosen everywhere.</summary>
    [Fact]
    public void SecondArmShowsTheSameSeparationOnItsOwnRecordedNumbers()
    {
        var recorded = LoadRecordedArm("arm_b");

        var separation = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            RejectedSideByRowId,
            recorded.StepRewardMargins);

        // The share of steps: in arm B all four steps gave a positive mean reward margin.
        Assert.Equal(1.0d, separation.StepPositiveMeanRewardMarginRate.Value!.Value, 10);
        // The neighbouring panel quantity: both training pairs improved relative to the reference.
        Assert.Equal(1.0d, separation.PanelPairReferenceRelativeImprovementRate.Value!.Value, 10);
        // But the policy chooses the right side only in one pair out of two.
        Assert.Equal(0.5d, separation.PolicyPreferenceWinRate.Value!.Value, 10);
        // And the number of right answers of the panel has stayed the same as in arm A.
        Assert.Equal(2, separation.GeneratedAnswerCorrectness.AllRows.Correct);
        Assert.Equal(-0.1560287d, separation.Rows.Single(row => row.RowId == "T2").PolicyLogProbabilityDifference, 6);
    }

    /// <summary>
    /// The machine report must carry each quantity under its own unambiguous
    /// name and with a full passport: the unit of observation, the numerator, the denominator, the weights,
    /// the aggregator, the phase and the sources. The share of STEPS with a positive mean weighted
    /// margin stands under the name step_positive_mean_reward_margin_rate; the mean of the shares
    /// of PAIRS over the receipts of the steps stands separately; the former ambiguous name under which
    /// both these quantities were published earlier is removed from the schema of the report.
    /// </summary>
    [Fact]
    public void SerializedReportCarriesEachQuantityUnderItsOwnNameWithFullMeaning()
    {
        var recorded = LoadRecordedArm("arm_a");

        var separation = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            RejectedSideByRowId,
            recorded.StepRewardMargins,
            recorded.StepPairImprovementRates);

        var json = JsonSerializer.Serialize(separation, new JsonSerializerOptions { WriteIndented = true });
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // The share of the STEPS of the arm with a positive mean weighted margin: three steps out of four.
        Assert.Equal(0.75d, root.GetProperty("step_positive_mean_reward_margin_rate").GetProperty("value").GetDouble(), 10);
        // The mean of the shares of PAIRS over the four receipts of arm A (0; 1; 1; 1) stands as a separate quantity.
        var meanOfRates = root.GetProperty("mean_of_step_pair_improvement_rates");
        Assert.True(meanOfRates.GetProperty("value_known").GetBoolean());
        Assert.Equal(0.75d, meanOfRates.GetProperty("value").GetDouble(), 10);
        Assert.Equal(4, meanOfRates.GetProperty("step_receipt_count").GetInt32());
        // The neighbouring panel quantity stands under a separate name and carries its own different number (1.000).
        Assert.Equal(1.0d, root.GetProperty("panel_pair_reference_relative_improvement_rate").GetProperty("value").GetDouble(), 10);
        Assert.Equal(0.5d, root.GetProperty("policy_preference_win_rate").GetProperty("value").GetDouble(), 10);
        Assert.Equal(2, root.GetProperty("generated_answer_correctness").GetProperty("all_rows").GetProperty("correct").GetInt32());
        // The ambiguous name under which two different quantities were published at once
        // is removed from the schema of the report; the former name of the neighbouring panel quantity too.
        Assert.False(root.TryGetProperty("reference_relative_improvement_rate", out _));
        Assert.False(root.TryGetProperty("step_reference_relative_improvement_rate", out _));

        // Each quantity carries a full passport of its meaning, and the shares also carry a numerator and a denominator.
        foreach (var rateName in new[] { "step_positive_mean_reward_margin_rate", "panel_pair_reference_relative_improvement_rate", "policy_preference_win_rate" })
        {
            var rate = root.GetProperty(rateName);
            Assert.True(rate.TryGetProperty("numerator", out _));
            Assert.True(rate.TryGetProperty("denominator", out _));
            AssertMeaningIsComplete(rate.GetProperty("meaning"));
            Assert.Contains("не доля правильных ответов", rate.GetProperty("meaning").GetProperty("not_the_same_as").GetString());
        }
        AssertMeaningIsComplete(meanOfRates.GetProperty("meaning"));
        AssertMeaningIsComplete(root.GetProperty("generated_answer_correctness").GetProperty("meaning"));

        // The units of observation of the neighbouring quantities are named directly and differ.
        Assert.StartsWith("шаг обучения предпочтению", root.GetProperty("step_positive_mean_reward_margin_rate").GetProperty("meaning").GetProperty("observation_unit").GetString());
        Assert.StartsWith("учебная пара конечной панели", root.GetProperty("panel_pair_reference_relative_improvement_rate").GetProperty("meaning").GetProperty("observation_unit").GetString());

        // The name "Accuracy" is not used in the separated block at all.
        Assert.DoesNotContain("Accuracy", json, StringComparison.Ordinal);
        // The reward margin is directly marked as neither a norm nor the strength of a gradient.
        Assert.Contains("не норма и не сила градиента", root.GetProperty("reward_margin_note").GetString());
        // The different denominators of the neighbouring quantities are named directly in the report itself.
        Assert.Contains("РАЗНЫЕ знаменатели", root.GetProperty("different_denominators_note").GetString());
        // The negative control is visible in the machine report itself too.
        var secondPair = root.GetProperty("rows").EnumerateArray().Single(row => row.GetProperty("row_id").GetString() == "T2");
        Assert.True(secondPair.GetProperty("panel_pair_reference_relative_improvement").GetBoolean());
        Assert.False(secondPair.GetProperty("policy_preference_win").GetBoolean());
        Assert.False(secondPair.GetProperty("generated_answer_correct").GetBoolean());
    }

    /// <summary>
    /// A negative control against mixing the aggregations. Inside ONE step the signs
    /// of the margins are different: the pairs [+1, −3]. With equal weights the share of PAIRS of this step equals 0.5,
    /// while the mean weighted margin equals −1, so the step does NOT count and the share of STEPS
    /// equals zero. With the original weights [0, 1] the zero weight is first raised to 0.01 and
    /// only then normalised, so the share of pairs equals 0.01/1.01 and not 0.5.
    /// The existing comparison of three steps out of four against two pairs out of four does not catch this
    /// substitution: there the signs inside each step are uniform and the numbers match.
    /// </summary>
    [Fact]
    public void StepWithOppositeSignMarginsSeparatesPairShareFromStepShare()
    {
        // Equal weights: the share of pairs is 0.5, the mean weighted margin is −1, the step is not counted.
        var equalWeights = PreferenceSeparationReport.DescribeStepAggregation(
            new[] { 1.0d, -3.0d },
            new[] { 1.0d, 1.0d });
        Assert.Equal(new[] { 0.5d, 0.5d }, equalWeights.FlooredNormalisedWeights);
        Assert.Equal(0.5d, equalWeights.StepPairImprovementRate, 10);
        Assert.Equal(-1.0d, equalWeights.StepMeanWeightedRewardMargin, 10);
        Assert.False(equalWeights.StepCountsAsPositive);
        // Two quantities of ONE step diverged: the share of pairs 0.5 against the step flag "zero".
        Assert.NotEqual(
            equalWeights.StepPairImprovementRate,
            equalWeights.StepCountsAsPositive ? 1.0d : 0.0d);

        // The original weights [0, 1]: the lower cut-off 0.01 does not let the zero pair disappear.
        var zeroWeightPair = PreferenceSeparationReport.DescribeStepAggregation(
            new[] { 1.0d, -3.0d },
            new[] { 0.0d, 1.0d });
        Assert.Equal(0.01d / 1.01d, zeroWeightPair.StepPairImprovementRate, 12);
        Assert.NotEqual(0.5d, zeroWeightPair.StepPairImprovementRate, 3);
        Assert.Equal(-2.99d / 1.01d, zeroWeightPair.StepMeanWeightedRewardMargin, 12);
        Assert.False(zeroWeightPair.StepCountsAsPositive);

        // The same step taken through the active builder of the report: the share of STEPS equals
        // zero, while the mean of the shares of PAIRS equals 0.5. An implementation that computes them by one formula
        // must fail precisely this test.
        var separation = PreferenceSeparationReport.Build(
            MixedSignReference,
            MixedSignPolicy,
            MixedSignRejectedSide,
            new[] { equalWeights.StepMeanWeightedRewardMargin },
            new[] { equalWeights.StepPairImprovementRate });

        Assert.Equal(0.0d, separation.StepPositiveMeanRewardMarginRate.Value!.Value, 10);
        Assert.Equal(0, separation.StepPositiveMeanRewardMarginRate.Numerator);
        Assert.Equal(1, separation.StepPositiveMeanRewardMarginRate.Denominator);
        Assert.True(separation.MeanOfStepPairImprovementRates.ValueKnown);
        Assert.Equal(0.5d, separation.MeanOfStepPairImprovementRates.Value!.Value, 10);
        Assert.NotEqual(
            separation.StepPositiveMeanRewardMarginRate.Value!.Value,
            separation.MeanOfStepPairImprovementRates.Value!.Value);

        // And with the original weights [0, 1] the same two quantities are different again.
        var flooredSeparation = PreferenceSeparationReport.Build(
            MixedSignReference,
            MixedSignPolicy,
            MixedSignRejectedSide,
            new[] { zeroWeightPair.StepMeanWeightedRewardMargin },
            new[] { zeroWeightPair.StepPairImprovementRate });
        Assert.Equal(0.0d, flooredSeparation.StepPositiveMeanRewardMarginRate.Value!.Value, 10);
        Assert.Equal(0.01d / 1.01d, flooredSeparation.MeanOfStepPairImprovementRates.Value!.Value, 12);
    }

    /// <summary>
    /// A test of the record of definitions that the experiment's host really assembles. The former
    /// test concerned only the internal builder, so it did not catch a wrong string
    /// of the external writer. What is checked here is the common method that the experiment's
    /// host calls in its block of definitions, and, separately, that it does call it.
    /// </summary>
    [Fact]
    public void MetricDefinitionsWrittenByTheExperimentHostDescribeEachQuantityHonestly()
    {
        var definitions = PreferenceSeparationReport.BuildMetricDefinitions();
        var json = JsonSerializer.Serialize(definitions, new JsonSerializerOptions { WriteIndented = true });
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // The main untruth corrected: the field of ONE receipt is described as the share of PAIRS
        // of this step and not as a share of steps.
        var receiptField = root.GetProperty("accuracy_field_in_step_metrics");
        Assert.StartsWith("пара обучения предпочтению", receiptField.GetProperty("observation_unit").GetString());
        Assert.Contains("доля ПАР одного шага", receiptField.GetProperty("definition").GetString());
        Assert.Contains("НЕ доля шагов", receiptField.GetProperty("not_the_same_as").GetString());
        Assert.Contains("0,01", receiptField.GetProperty("weights").GetString());
        // The former wording "stores the share of steps" must not occur anywhere in the record.
        Assert.DoesNotContain("хранит долю шагов", json, StringComparison.Ordinal);

        // The share of STEPS stands under its own unambiguous name, the mean of the shares under its own.
        var stepRate = root.GetProperty("step_positive_mean_reward_margin_rate");
        Assert.StartsWith("шаг обучения предпочтению", stepRate.GetProperty("observation_unit").GetString());
        Assert.Contains("сколько шагов", stepRate.GetProperty("numerator").GetString());
        var meanOfRates = root.GetProperty("mean_of_step_pair_improvement_rates");
        Assert.Contains("сумма дробей", meanOfRates.GetProperty("numerator").GetString());
        Assert.Contains("восстанавливать", meanOfRates.GetProperty("not_the_same_as").GetString());
        // The ambiguous name under which two quantities were published at once is not here.
        Assert.False(root.TryGetProperty("reference_relative_improvement_rate", out _));

        // Each of the six quantities carries a full passport of seven mandatory fields.
        foreach (var quantityName in new[]
                 {
                     "accuracy_field_in_step_metrics",
                     "step_positive_mean_reward_margin_rate",
                     "mean_of_step_pair_improvement_rates",
                     "panel_pair_reference_relative_improvement_rate",
                     "policy_preference_win_rate",
                     "generated_answer_correctness"
                 })
            AssertMeaningIsComplete(root.GetProperty(quantityName));

        // The different denominators, the counterexample worked through and the boundary of the new name are written directly.
        Assert.Contains("РАЗНЫЕ знаменатели", root.GetProperty("different_denominators_warning").GetString());
        Assert.Contains("[+1, −3]", root.GetProperty("worked_counterexample").GetString());
        Assert.Contains("0,01/1,01", root.GetProperty("worked_counterexample").GetString());
        Assert.Contains("не переименовываются", root.GetProperty("name_proposal_boundary").GetString());
        Assert.Contains("не менялась", root.GetProperty("signature_change_is_not_learning").GetString());

        // The experiment's host must write precisely this record and not its own set of strings:
        // otherwise the test would again stop seeing the external writer.
        var hostSource = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(), "experiments-v2", "RP01-MICRO", "P0201", "Program.cs"));
        Assert.Contains("metric_definitions = PreferenceSeparationReport.BuildMetricDefinitions()", hostSource, StringComparison.Ordinal);
        Assert.DoesNotContain("accuracy_field_in_step_metrics = \"", hostSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The unmeasured time of ordinary lessons is recorded as an empty value with a reason and
    /// not as zero: zero would be a claim of instantaneous training. The source of the experiment's
    /// host is checked, because it is the host itself that fills in this field.
    /// </summary>
    [Fact]
    public void UnmeasuredSupervisedTrainingTimeIsWrittenAsUnknownNotZero()
    {
        var hostSource = File.ReadAllText(Path.Combine(
            FindRepositoryRoot(), "experiments-v2", "RP01-MICRO", "P0201", "Program.cs"));

        // The field permits the absence of a value and carries a human-readable reason next to it.
        Assert.Contains("double? SftWallMs, string? SftWallMsUnknownReason", hostSource, StringComparison.Ordinal);
        Assert.Contains("wall_ms_arm_b_sft_unknown_reason = armB.SftWallMsUnknownReason", hostSource, StringComparison.Ordinal);
        Assert.Contains("wall_ms_arm_b_sft_measured = armB.SftWallMs is not null", hostSource, StringComparison.Ordinal);
        // The former substitution of zero for an unmeasured time has disappeared.
        Assert.DoesNotContain("watch.Elapsed.TotalMilliseconds, 0d", hostSource, StringComparison.Ordinal);
    }

    /// <summary>The passport of a quantity must carry all seven mandatory fields filled in.</summary>
    private static void AssertMeaningIsComplete(JsonElement meaning)
    {
        foreach (var field in new[] { "observation_unit", "numerator", "denominator", "weights", "aggregator", "phase", "definition", "not_the_same_as" })
            Assert.False(string.IsNullOrWhiteSpace(meaning.GetProperty(field).GetString()), "пустое поле паспорта величины: " + field);

        // The sources are listed as a list and must not be empty.
        Assert.NotEmpty(meaning.GetProperty("sources").EnumerateArray().ToArray());
    }

    /// <summary>The capture of the reference for a step with different signs of the margins: both rows are needed only as a base.</summary>
    private static readonly PanelObservation[] MixedSignReference =
    {
        new() { RowId = "M1", Gold = "+", Produced = "+", TrainingRow = true, LogProbabilityOfPlus = -0.9d, LogProbabilityOfMinus = -0.5d },
        new() { RowId = "M2", Gold = "-", Produced = "-", TrainingRow = true, LogProbabilityOfPlus = -0.5d, LogProbabilityOfMinus = -0.9d }
    };

    /// <summary>The capture of the policy for the same step: the panel here is needed only for the per-row flags.</summary>
    private static readonly PanelObservation[] MixedSignPolicy =
    {
        new() { RowId = "M1", Gold = "+", Produced = "+", TrainingRow = true, LogProbabilityOfPlus = -0.4d, LogProbabilityOfMinus = -0.6d },
        new() { RowId = "M2", Gold = "-", Produced = "+", TrainingRow = true, LogProbabilityOfPlus = -0.4d, LogProbabilityOfMinus = -1.2d }
    };

    /// <summary>The rejected sides of both built pairs are declared explicitly.</summary>
    private static readonly Dictionary<string, string> MixedSignRejectedSide =
        new(StringComparer.Ordinal) { ["M1"] = "-", ["M2"] = "+" };

    /// <summary>An empty denominator leaves the share unknown and does not substitute zero.</summary>
    [Fact]
    public void EmptyDenominatorLeavesTheRateUnknownInsteadOfZero()
    {
        var recorded = LoadRecordedArm("arm_a");

        // Not a single declared pair: there is nothing from which to compute both relative shares.
        var separation = PreferenceSeparationReport.Build(
            recorded.Reference,
            recorded.Policy,
            new Dictionary<string, string>(StringComparer.Ordinal),
            Array.Empty<double>());

        Assert.Null(separation.PanelPairReferenceRelativeImprovementRate.Value);
        Assert.Null(separation.PolicyPreferenceWinRate.Value);
        Assert.Null(separation.StepPositiveMeanRewardMarginRate.Value);
        Assert.Equal(0, separation.PolicyPreferenceWinRate.Denominator);
        // The mean of the receipts' shares stays UNKNOWN and is neither zero nor restored
        // from the mean margin: without the shares of pairs passed there is nothing from which to compute it.
        Assert.False(separation.MeanOfStepPairImprovementRates.ValueKnown);
        Assert.Null(separation.MeanOfStepPairImprovementRates.Value);
        Assert.Equal(0, separation.MeanOfStepPairImprovementRates.StepReceiptCount);
        Assert.Contains("неизвестно", separation.MeanOfStepPairImprovementRates.UnknownReason);
        // The actual right answers are always measurable and stay the former ones.
        Assert.Equal(2, separation.GeneratedAnswerCorrectness.AllRows.Correct);
    }

    /// <summary>A zero base does not turn into a percentage of improvement.</summary>
    [Fact]
    public void ZeroBaselineRefusesAPercentAndKeepsTheAbsoluteDifference()
    {
        // The first reward margin of arm A equals zero by the construction of the experiment.
        var reading = PreferenceSeparationReport.DescribeRelativeGain(0d, 0.0027732193d, "первый запас вознаграждения плеча");

        Assert.False(reading.RelativeGainDefined);
        Assert.Null(reading.RelativeGainPercent);
        Assert.Equal(0.0027732193d, reading.AbsoluteDifference, 10);
        Assert.Contains("база равна нулю", reading.Reason);
    }

    /// <summary>A change of the sign of the indicator is not converted into a percentage of improvement either.</summary>
    [Fact]
    public void SignChangeRefusesAPercentOfImprovement()
    {
        var reading = PreferenceSeparationReport.DescribeRelativeGain(-0.0005d, 0.0005d, "знаковый показатель");

        Assert.False(reading.RelativeGainDefined);
        Assert.Null(reading.RelativeGainPercent);
        Assert.Equal(0.001d, reading.AbsoluteDifference, 10);
        Assert.Contains("знак показателя меняется", reading.Reason);
    }

    /// <summary>
    /// The small local effect of the observed section of the preference training is kept:
    /// the gain over the three observed intervals is greater in arm B by about 1.504%.
    /// </summary>
    [Fact]
    public void SmallLocalGainOfTheObservedPreferenceSegmentIsKept()
    {
        var firstArm = LoadRecordedArm("arm_a").StepRewardMargins;
        var secondArm = LoadRecordedArm("arm_b").StepRewardMargins;

        var firstArmGain = firstArm[^1] - firstArm[0];
        var secondArmGain = secondArm[^1] - secondArm[0];
        var reading = PreferenceSeparationReport.DescribeRelativeGain(
            firstArmGain,
            secondArmGain,
            "прирост запаса вознаграждения за наблюдаемые интервалы обучения предпочтению");

        Assert.Equal(0.0012550415d, firstArmGain, 10);
        Assert.Equal(0.0012739184d, secondArmGain, 10);
        Assert.True(reading.RelativeGainDefined);
        Assert.Equal(1.504d, reading.RelativeGainPercent!.Value, 2);
    }

    /// <summary>
    /// The trainer's receipt stays byte for byte the former one, while the explicit name of the same quantity
    /// is available to the consumers in the code. This way the compatibility of the already recorded readings is not
    /// broken, and the reader of the report stops taking one quantity for another.
    /// </summary>
    [Fact]
    public void TrainerReceiptKeepsItsHistoricalBytesAndGainsAnExplicitlyNamedOutput()
    {
        const string recordedReceipt =
            "{\"Step\":7,\"Loss\":0.25,\"ChosenReward\":0.5,\"RejectedReward\":-0.5,\"RewardMargin\":1,\"Accuracy\":1}";
        var metrics = JsonSerializer.Deserialize<DPO.Models.DpoMetrics>(recordedReceipt)!;

        // A recorded receipt is read and written back with the same bytes.
        Assert.Equal(recordedReceipt, JsonSerializer.Serialize(metrics));
        // The explicit name gives the very same number: this is a renaming of the label and not a new measurement.
        Assert.Equal(metrics.Accuracy, metrics.ReferenceRelativeImprovementRate);
        // The receipt itself has no new field, so the former readings stay compatible.
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(metrics));
        Assert.True(document.RootElement.TryGetProperty("Accuracy", out _));
        Assert.False(document.RootElement.TryGetProperty("ReferenceRelativeImprovementRate", out _));
    }

    /// <summary>The recorded observations of one arm of the saved reading of the experiment.</summary>
    private sealed record RecordedArm(
        PanelObservation[] Reference,
        PanelObservation[] Policy,
        double[] StepRewardMargins,
        double[] StepPairImprovementRates);

    /// <summary>
    /// It reads the already saved reading of the experiment. This is a reading of a completed training
    /// experiment: there is not a single call to the model and not a single update of the weights here.
    /// </summary>
    private static RecordedArm LoadRecordedArm(string armName)
    {
        var metricsPath = Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "P0201", "results", "attempt-0001", "metrics.json");
        Assert.True(File.Exists(metricsPath), "сохранённое показание опыта не найдено: " + metricsPath);

        using var document = JsonDocument.Parse(File.ReadAllBytes(metricsPath));
        var root = document.RootElement;

        // The flag of a training row is taken from the description of the panel in the same reading.
        var trainingRowById = root.GetProperty("panel").GetProperty("rows").EnumerateArray()
            .ToDictionary(
                row => row.GetProperty("Id").GetString()!,
                row => row.GetProperty("retention_row").GetBoolean(),
                StringComparer.Ordinal);

        var arm = root.GetProperty(armName);
        var rows = arm.GetProperty("rows").EnumerateArray().ToArray();

        // The capture of the reference is the state of the saved start recorded as "before".
        var reference = rows.Select(row => new PanelObservation
        {
            RowId = row.GetProperty("Id").GetString()!,
            Gold = row.GetProperty("gold").GetString()!,
            Produced = row.GetProperty("produced_before").GetString()!,
            TrainingRow = trainingRowById[row.GetProperty("Id").GetString()!],
            LogProbabilityOfPlus = row.GetProperty("log_p_plus_before").GetDouble(),
            LogProbabilityOfMinus = row.GetProperty("log_p_minus_before").GetDouble()
        }).ToArray();

        // The capture of the policy is the state of the same arm at the end of the training.
        var policy = rows.Select(row => new PanelObservation
        {
            RowId = row.GetProperty("Id").GetString()!,
            Gold = row.GetProperty("gold").GetString()!,
            Produced = row.GetProperty("produced_after").GetString()!,
            TrainingRow = trainingRowById[row.GetProperty("Id").GetString()!],
            LogProbabilityOfPlus = row.GetProperty("log_p_plus_after").GetDouble(),
            LogProbabilityOfMinus = row.GetProperty("log_p_minus_after").GetDouble()
        }).ToArray();

        // The mean weighted reward margins of all the steps are taken from the same saved receipts.
        var margins = arm.GetProperty("dpo_step_metrics").EnumerateArray()
            .Select(step => step.GetProperty("RewardMargin").GetDouble())
            .ToArray();

        // The shares of PAIRS of each step lie in the historical field of the same receipt: the unit
        // of observation of this number is a pair of the step and not a step of the arm.
        var pairImprovementRates = arm.GetProperty("dpo_step_metrics").EnumerateArray()
            .Select(step => step.GetProperty("Accuracy").GetDouble())
            .ToArray();

        return new RecordedArm(reference, policy, margins, pairImprovementRates);
    }

    /// <summary>The root of the repository is found by the solution file upwards from the build directory.</summary>
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Корень хранилища не найден.");
    }
}
