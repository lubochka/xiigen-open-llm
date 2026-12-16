// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Checks of the acceptance receipt of experiment P11-PRIMARY-01, sub-case P11.1.
//
// The defect being closed: the former acceptor assembled the verdict from a part of the guards.
// The panel of the finite difference control and the unchanged answers of arm A were computed and
// printed but were not part of the result. So a failure of the brute-force control could stay
// inside the receipt, while the overall result still said "the hypothesis is confirmed".
//
// The numbers of the base case are taken from the already saved attempt
// experiments-v2/RP01-MICRO/P1101/results/attempt-0001 (status.json, arms.json,
// metrics.json). There is not a single access to a model and not a single weight update
// here. The checks call the CURRENT builder, which is compiled both into
// the experiment's host and here.

namespace LlmFromScratch.Tests;

using P1101Experiment;

public sealed class P1101DiagnosticReceiptTests
{
    /// <summary>The kind of a training row of the panel to which the lesson is assigned directly.</summary>
    private const string LessonKind = "обучение и удержание";

    /// <summary>The kind of an exam row of the panel.</summary>
    private const string ExamKind = "экзамен";

    /// <summary>
    /// The base case: the saved run passes all seven mandatory controls,
    /// but the transfer admission is not issued, because 2 of 4 answers are explained
    /// by a constant responder with the "plus" character.
    /// </summary>
    [Fact]
    public void SavedRunPassesEveryMandatoryControlYetStaysAtTheConstantPlusBaseline()
    {
        var receipt = P1101DiagnosticReceipt.Build(SavedRun()); // The current builder on the saved numbers.

        Assert.Equal(7, receipt.MandatoryControls.Count); // The seven mandatory controls named by the repair.
        Assert.Empty(receipt.FailedMandatoryControls); // Not a single one failed on the saved run.
        Assert.True(receipt.AllMandatoryControlsAccepted); // The overall acceptance result is accepted.
        Assert.Equal("SUPPORTED_FOR_NAMED_METRIC", receipt.HypothesisStatus); // The hypothesis is confirmed for the named metric.
        Assert.Equal(2, receipt.ConstantPlusBaselineCorrect); // A constant "plus" answer would guess two rows out of four.
        Assert.Equal(4, receipt.PanelRows); // The panel has four rows.
        Assert.Equal(2, receipt.ArmB.CorrectAfter); // Arm B gave two right rows too.
        Assert.False(receipt.BeatsConstantPlusBaseline); // The trivial limit is not exceeded.
        Assert.Equal("NOT_ADMITTED_AT_OR_BELOW_CONSTANT_PLUS_BASELINE", receipt.TransferAdmission); // The transfer is not admitted.
    }

    /// <summary>
    /// The row transitions are derived separately: held, not learned, fixed and
    /// broken. A broken row is a valid measured loss, not the absence of a check.
    /// </summary>
    [Fact]
    public void RowTransitionsSeparateHeldNotLearnedFixedAndBrokenForTheProductArm()
    {
        var receipt = P1101DiagnosticReceipt.Build(SavedRun()); // The receipt of the saved run.
        var armB = receipt.RowTransitions.Where(row => row.Arm == "B")
            .ToDictionary(row => row.RowId, row => row.Transition, StringComparer.Ordinal); // The transitions of arm B.

        Assert.Equal("удержано", armB["T1"]); // The right answer of a training row is kept.
        Assert.Equal("не выучено", armB["T2"]); // The second training row stayed wrong as it was.
        Assert.Equal("исправлено", armB["E1"]); // The exam row became right.
        Assert.Equal("испорчено", armB["E2"]); // The second exam row became wrong.
        Assert.All(receipt.RowTransitions.Where(row => row.Arm == "A"),
            row => Assert.True(row.Transition is "удержано" or "не выучено")); // Arm A did not change the answers.
    }

    /// <summary>
    /// The main check of the repair: a failure of one coordinate of the brute-force control lowers
    /// the overall acceptance result, although the local conclusion of the addition oracle stays right.
    /// The former acceptor did not do this and declared the hypothesis confirmed.
    /// </summary>
    [Fact]
    public void OneFailedFiniteDifferenceCoordinateStopsAcceptanceWhileTheScatterFindingHolds()
    {
        var observation = SavedRun(); // The original saved numbers.
        var broken = observation with
        {
            Controls = observation.Controls with { FiniteDifferenceAgreed = 8 } // There were nine, eight agreed.
        };

        var receipt = P1101DiagnosticReceipt.Build(broken); // The same current builder.

        Assert.False(receipt.AllMandatoryControlsAccepted); // The acceptance is lowered by a single failure.
        Assert.Contains("finite_difference_panel", receipt.FailedMandatoryControls); // It is precisely this control that is named.
        Assert.Equal("NOT_SUPPORTED_IN_VALID_COMPARISON", receipt.HypothesisStatus); // The hypothesis is no longer confirmed.
        Assert.Equal("NOT_ADMITTED_CONTROLS_FAILED", receipt.TransferAdmission); // The transfer admission is closed.
        Assert.True(receipt.LocalScatterFindingHolds); // The local conclusion of the oracle stays right meanwhile.
        Assert.Equal("8/9", receipt.MandatoryControls.Single(x => x.Id == "finite_difference_panel").Observed);
    }

    /// <summary>
    /// A violated panel of arm A: the table did not change by a single number, but the answer
    /// of a row became different. Such an observation must lower the acceptance.
    /// </summary>
    [Fact]
    public void ChangedArmAAnswerAtZeroTableShiftFailsTheReadoutControl()
    {
        var observation = SavedRun(); // The original saved numbers.
        var after = observation.ArmA.After.ToArray(); // A copy of arm A's answers after training.
        after[0] = after[0] with { Produced = "-" }; // The answer of the first row is substituted with a zero shift of the table.
        var broken = observation with { ArmA = observation.ArmA with { After = after } };

        var receipt = P1101DiagnosticReceipt.Build(broken); // The same current builder.

        Assert.False(receipt.AllMandatoryControlsAccepted); // The acceptance is lowered.
        Assert.Contains("arm_a_readout_unchanged", receipt.FailedMandatoryControls); // The control of arm A's answers is named.
        Assert.Equal("NOT_SUPPORTED_IN_VALID_COMPARISON", receipt.HypothesisStatus); // The hypothesis is not confirmed.
    }

    /// <summary>
    /// A shift of the weights without an observable change of the answers is not considered a training transition:
    /// the qualification names this directly, and the mandatory transition control does not pass.
    /// </summary>
    [Fact]
    public void MovedWeightsWithoutAnyAnswerChangeDoNotQualifyAsAnObservedLearningTransition()
    {
        var observation = SavedRun(); // The original saved numbers.
        var frozenAnswers = observation.ArmB.Before.ToArray(); // The answers before training.
        var broken = observation with
        {
            ArmB = observation.ArmB with { After = frozenAnswers } // After training the answers are the very same.
        };

        var receipt = P1101DiagnosticReceipt.Build(broken); // The same current builder.

        Assert.Equal(1088, receipt.ArmB.ChangedCoordinates); // The weights meanwhile moved by 1088 numbers.
        Assert.False(receipt.ArmB.ObservedAnswerTransition); // There is no observable change of the answers.
        Assert.Equal("VALID_WEIGHTS_MOVED_NO_OBSERVED_ANSWER_TRANSITION", receipt.ArmB.LearningQualification);
        Assert.Contains("actual_learning_transition", receipt.FailedMandatoryControls); // The transition control did not pass.
        Assert.False(receipt.AllMandatoryControlsAccepted); // The acceptance is lowered.
    }

    /// <summary>
    /// One extra control forward pass of the model breaks the completeness of the budget: the control
    /// phases are part of the overall count and do not stand next to it.
    /// </summary>
    [Fact]
    public void OneExtraControlForwardBreaksBudgetCompletenessBecauseControlPhasesAreCounted()
    {
        var observation = SavedRun(); // The original saved numbers.
        var broken = observation with
        {
            Budget = observation.Budget with { ControlModelForwards = observation.Budget.ControlModelForwards + 1 }
        };

        var receipt = P1101DiagnosticReceipt.Build(broken); // The same current builder.

        Assert.Equal(60, receipt.Budget.TotalModelForwards); // It was 59, it became 60.
        Assert.False(receipt.Budget.MatchesExpectation); // The full budget no longer matches.
        Assert.Contains("budget_completeness", receipt.FailedMandatoryControls); // The budget completeness control is named.
        Assert.False(receipt.AllMandatoryControlsAccepted); // The acceptance is lowered.
    }

    /// <summary>
    /// A truncated execution is not closed by right answers: the acceptance is lowered
    /// even when all seven controls passed separately.
    /// </summary>
    [Fact]
    public void PartialExecutionIsNotRescuedByCorrectAnswers()
    {
        var observation = SavedRun(); // The original saved numbers.
        var allCorrect = observation.ArmB.After.Select(row => row with { Produced = row.Gold }).ToArray(); // All the answers are right.
        var broken = observation with
        {
            ExecutionStatus = "PARTIAL", // The run is not performed in full.
            ArmB = observation.ArmB with { After = allCorrect }
        };

        var receipt = P1101DiagnosticReceipt.Build(broken); // The same current builder.

        Assert.Equal(4, receipt.ArmB.CorrectAfter); // The answers meanwhile are all right.
        Assert.True(receipt.BeatsConstantPlusBaseline); // And the trivial limit is exceeded.
        Assert.False(receipt.ExecutionComplete); // But the execution is not complete.
        Assert.False(receipt.AllMandatoryControlsAccepted); // So the acceptance is lowered.
        Assert.Equal("NOT_ADMITTED_CONTROLS_FAILED", receipt.TransferAdmission); // And the transfer admission is closed.
    }

    /// <summary>
    /// A loss of a skill from one right answer to zero is a valid measured regression:
    /// the qualification stays valid and does not turn into "there was no training".
    /// </summary>
    [Fact]
    public void LosingTheOnlyCorrectAnswerStaysAValidMeasuredRegression()
    {
        var observation = SavedRun(); // The original saved numbers.
        var before = new[]
        {
            Row("T1", LessonKind, "+", "+"), // Before training only this row is right.
            Row("T2", LessonKind, "-", "+"), // The other three rows are wrong.
            Row("E1", ExamKind, "+", "-"),
            Row("E2", ExamKind, "-", "+")
        };
        var after = new[]
        {
            Row("T1", LessonKind, "+", "-"), // After training there are no right answers left.
            Row("T2", LessonKind, "-", "+"),
            Row("E1", ExamKind, "+", "-"),
            Row("E2", ExamKind, "-", "+")
        };
        var regression = observation with
        {
            ArmA = observation.ArmA with { Before = before, After = before }, // Both halves of the panel match before training.
            ArmB = observation.ArmB with { Before = before, After = after }
        };

        var receipt = P1101DiagnosticReceipt.Build(regression); // The same current builder.

        Assert.Equal(1, receipt.ArmB.CorrectBefore); // There was one right answer.
        Assert.Equal(0, receipt.ArmB.CorrectAfter); // There are now zero right answers.
        Assert.Equal("VALID_FOR_NAMED_UNIT", receipt.ArmB.LearningQualification); // This is a valid measured regression.
        Assert.Equal("испорчено", receipt.RowTransitions.Single(row => row.Arm == "B" && row.RowId == "T1").Transition);
        Assert.True(receipt.AllMandatoryControlsAccepted); // The controls passed: a loss of a skill does not lower them.
        Assert.False(receipt.BeatsConstantPlusBaseline); // But the trivial limit is not exceeded.
    }

    /// <summary>
    /// A zero number of effective changes is not called training with any
    /// number of optimizer calls.
    /// </summary>
    [Fact]
    public void FourOptimizerCallsWithoutAnyEffectiveChangeAreNotCalledLearning()
    {
        var receipt = P1101DiagnosticReceipt.Build(SavedRun()); // The receipt of the saved run.

        Assert.Equal(4, receipt.ArmA.OptimizerCalls); // Arm A's optimizer is called four times.
        Assert.Equal(0, receipt.ArmA.EffectiveUpdates); // There are zero effective changes meanwhile.
        Assert.Equal("INVALID_NO_EFFECTIVE_UPDATE", receipt.ArmA.LearningQualification); // This is not called training.
        Assert.Equal(4, receipt.ArmB.OptimizerCalls); // Arm B has the same number of calls.
        Assert.Equal(4, receipt.ArmB.EffectiveUpdates); // And four effective changes.
        Assert.Equal("VALID_FOR_NAMED_UNIT", receipt.ArmB.LearningQualification); // Here the lesson reached the recipient.
    }

    /// <summary>The expenses are divided into the main and the control part and are added into the overall total.</summary>
    [Fact]
    public void BudgetBreakdownSplitsMainAndControlPhasesAndSumsThem()
    {
        var receipt = P1101DiagnosticReceipt.Build(SavedRun()); // The receipt of the saved run.

        Assert.Equal(40, receipt.Budget.MainModelForwards); // Forty main forward passes of the model.
        Assert.Equal(19, receipt.Budget.ControlModelForwards); // Nineteen control ones.
        Assert.Equal(59, receipt.Budget.TotalModelForwards); // Fifty-nine together.
        Assert.Equal(9, receipt.Budget.TotalModelBackwards); // Nine backward passes of the model.
        Assert.Equal(3, receipt.Budget.LayerForwards); // Three forward passes of the embedding layer alone.
        Assert.Equal(1, receipt.Budget.LayerBackwards); // One backward pass of the embedding layer alone.
        Assert.True(receipt.Budget.MatchesExpectation); // The full budget matched the expectation.
    }

    /// <summary>A diverged composition of panel rows is a refusal of the builder, not a quiet acceptance.</summary>
    [Fact]
    public void LostPanelRowIdAtEqualCountIsRefusedByTheBuilder()
    {
        var observation = SavedRun(); // The original saved numbers.
        var after = observation.ArmB.After.ToArray(); // A copy of the answers after training.
        after[1] = after[1] with { RowId = "НЕОЖИДАННАЯ-СТРОКА" }; // The name of a row is substituted with the same number of rows.
        var broken = observation with { ArmB = observation.ArmB with { After = after } };

        var error = Assert.Throws<InvalidOperationException>(() => P1101DiagnosticReceipt.Build(broken));
        Assert.StartsWith("P1101_RECEIPT_ROW_SET_DIFFERS", error.Message, StringComparison.Ordinal);
    }

    /// <summary>One panel row in a form the receipt builder understands.</summary>
    private static P1101PanelAnswer Row(string id, string kind, string gold, string produced)
        => new() { RowId = id, Kind = kind, Gold = gold, Produced = produced };

    /// <summary>
    /// The observations of the saved attempt attempt-0001. Each number is named with its
    /// source; there are no invented values here.
    /// </summary>
    private static P1101DiagnosticObservation SavedRun()
    {
        var sharedBefore = new[]
        {
            Row("T1", LessonKind, "+", "+"), // metrics.json panel.before: right.
            Row("T2", LessonKind, "-", "+"), // metrics.json panel.before: wrong.
            Row("E1", ExamKind, "+", "-"), // metrics.json panel.before: wrong.
            Row("E2", ExamKind, "-", "-") // metrics.json panel.before: right.
        }; // The panels of both arms before training matched character for character.
        return new P1101DiagnosticObservation
        {
            ExperimentId = "P11-PRIMARY-01", // status.json: experiment.
            ExecutionStatus = "COMPLETED", // status.json: execution_status.
            ArmA = new P1101ArmObservation
            {
                Arm = "A", // The assigned ablation.
                Before = sharedBefore, // The same panel before training.
                After = sharedBefore, // metrics.json panel.after for "A:после" ("A:after"): the answers did not change.
                OptimizerCalls = 4, // arms.json steps: four lessons of arm A.
                EffectiveUpdates = 0, // arms.json steps: not a single one changed the table.
                ChangedCoordinates = 0, // status.json evidence: arm_a_changed_coordinates.
                FrozenBaseIntact = true // arms.json guards: frozen_base_intact.
            },
            ArmB = new P1101ArmObservation
            {
                Arm = "B", // The current product backward pass.
                Before = sharedBefore, // The same panel before training.
                After =
                [
                    Row("T1", LessonKind, "+", "+"), // metrics.json panel.after: held.
                    Row("T2", LessonKind, "-", "+"), // metrics.json panel.after: not learned.
                    Row("E1", ExamKind, "+", "+"), // metrics.json panel.after: fixed.
                    Row("E2", ExamKind, "-", "+") // metrics.json panel.after: broken.
                ],
                OptimizerCalls = 4, // arms.json steps: four lessons of arm B.
                EffectiveUpdates = 4, // arms.json steps: all four changed the table.
                ChangedCoordinates = 1088, // status.json evidence: arm_b_changed_coordinates.
                FrozenBaseIntact = true // arms.json guards: frozen_base_intact.
            },
            Controls = new P1101ControlObservation
            {
                ScatterOracleAgrees = true, // arms.json oracle.result.Agrees.
                AbsentRowsExactlyZero = true, // arms.json oracle.result.AbsentRowsAreExactlyZero.
                RepeatedIdRows = 2, // arms.json oracle.result.RepeatedIdRows.
                FiniteDifferenceAgreed = 9, // arms.json guards.finite_difference_agreed.
                FiniteDifferenceTotal = 9, // arms.json guards.finite_difference_total.
                ArmBChangedRowsConfined = true, // arms.json guards.arm_b_changed_rows_confined_to_reachable.
                ReferenceIntact = true, // arms.json guards.reference_intact.
                BeforePanelsAgreeAcrossArms = true // metrics.json panel.before: both halves matched.
            },
            Budget = new P1101BudgetObservation
            {
                TrainForwards = 8, // status.json counters.train_forwards.
                TrainBackwards = 8, // status.json counters.train_backwards.
                Generations = 16, // status.json counters.generations.
                ScoringForwards = 16, // status.json counters.scoring_forwards.
                ControlModelForwards = 19, // status.json counters.control_model_forwards.
                ControlModelBackwards = 1, // status.json counters.control_model_backwards.
                ControlLayerForwards = 3, // status.json counters.control_layer_forwards.
                ControlLayerBackwards = 1, // status.json counters.control_layer_backwards.
                DeadlineHeld = true // arms.json guards.deadline_held.
            },
            ExpectedBudget = new P1101BudgetExpectation
            {
                TotalModelForwards = 59, // Analysis 87: forty main ones plus nineteen control ones.
                TotalModelBackwards = 9, // Analysis 87: eight training ones plus one control one.
                TotalLayerForwards = 3, // Analysis 87: the forward passes of the embedding layer alone.
                TotalLayerBackwards = 1 // Analysis 87: the backward pass of the embedding layer alone.
            }
        };
    }
}
