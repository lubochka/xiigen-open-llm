// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The common builder of the acceptance receipt of experiment P11.1.
//
// Why it is needed. The former accepter assembled the verdict from a part of the guards: the panel
// of the finite difference and the immutability of the answers of arm A were computed and printed but did not
// affect the outcome. Therefore a failure of the "head-on" control could stay inside the receipt,
// and the common outcome still said "the hypothesis is confirmed". This file makes the set
// of the obligatory controls explicit and binds the common outcome to it.
//
// What it does NOT do: it does not train, does not call the model and does not invent new
// numbers. It receives facts already observed and lays them out into separate
// claims. The calls of the model in it are zero.
//
// The same file is compiled into the project of checks, so a check calls
// the working builder and not its own copy of the rule.

namespace P1101Experiment;

/// <summary>One answer of the panel: what was asked, what is considered right and what was received.</summary>
internal sealed record P1101PanelAnswer
{
    /// <summary>The name of a row of the panel: T1, T2, E1 or E2.</summary>
    public required string RowId { get; init; }

    /// <summary>The kind of a row: a training one with retention or an examination one.</summary>
    public required string Kind { get; init; }

    /// <summary>The right character by the independent reference.</summary>
    public required string Gold { get; init; }

    /// <summary>The character that the model really gave.</summary>
    public required string Produced { get; init; }
}

/// <summary>The observations of one arm: the answers before and after, the work of the optimizer, the shift of the table.</summary>
internal sealed record P1101ArmObservation
{
    /// <summary>The name of the arm: A or B.</summary>
    public required string Arm { get; init; }

    /// <summary>The answers of the panel before training.</summary>
    public required IReadOnlyList<P1101PanelAnswer> Before { get; init; }

    /// <summary>The answers of the panel after training.</summary>
    public required IReadOnlyList<P1101PanelAnswer> After { get; init; }

    /// <summary>How many times the optimizer was called: this is not the same as the number of acting changes.</summary>
    public required int OptimizerCalls { get; init; }

    /// <summary>How many lessons really moved the embedding table.</summary>
    public required int EffectiveUpdates { get; init; }

    /// <summary>How many numbers of the table changed during the whole training of the arm.</summary>
    public required int ChangedCoordinates { get; init; }

    /// <summary>Whether the frozen base of this arm stayed untouched.</summary>
    public required bool FrozenBaseIntact { get; init; }
}

/// <summary>The observed expenses of the run over all phases, including the control ones.</summary>
internal sealed record P1101BudgetObservation
{
    /// <summary>The training forward passes of the model.</summary>
    public required int TrainForwards { get; init; }

    /// <summary>The training backward passes of the model.</summary>
    public required int TrainBackwards { get; init; }

    /// <summary>The one-token generations of an answer.</summary>
    public required int Generations { get; init; }

    /// <summary>The evaluating forward passes of the panel.</summary>
    public required int ScoringForwards { get; init; }

    /// <summary>The forward passes of the model inside the controls.</summary>
    public required int ControlModelForwards { get; init; }

    /// <summary>The backward passes of the model inside the controls.</summary>
    public required int ControlModelBackwards { get; init; }

    /// <summary>The forward passes of the embedding layer alone inside the controls.</summary>
    public required int ControlLayerForwards { get; init; }

    /// <summary>The backward passes of the embedding layer alone inside the controls.</summary>
    public required int ControlLayerBackwards { get; init; }

    /// <summary>Whether the run fitted into the time limit.</summary>
    public required bool DeadlineHeld { get; init; }
}

/// <summary>The expected full expenses: how many calls the passport considers an exhaustive run.</summary>
internal sealed record P1101BudgetExpectation
{
    /// <summary>All forward passes of the model: the training, the panel and the control ones together.</summary>
    public required int TotalModelForwards { get; init; }

    /// <summary>All backward passes of the model: the training and the control ones together.</summary>
    public required int TotalModelBackwards { get; init; }

    /// <summary>All forward passes of the embedding layer alone.</summary>
    public required int TotalLayerForwards { get; init; }

    /// <summary>All backward passes of the embedding layer alone.</summary>
    public required int TotalLayerBackwards { get; init; }
}

/// <summary>The observations of the independent controls that do not belong to one arm.</summary>
internal sealed record P1101ControlObservation
{
    /// <summary>Whether the independent oracle of the addition over the rows of the table agreed.</summary>
    public required bool ScatterOracleAgrees { get; init; }

    /// <summary>Whether the rows of the tokens that were not in the inputs stayed exactly zero.</summary>
    public required bool AbsentRowsExactlyZero { get; init; }

    /// <summary>How many rows of the table received more than one contribution.</summary>
    public required int RepeatedIdRows { get; init; }

    /// <summary>How many coordinates agreed in the control by a finite difference.</summary>
    public required int FiniteDifferenceAgreed { get; init; }

    /// <summary>How many coordinates the control by a finite difference checked in total.</summary>
    public required int FiniteDifferenceTotal { get; init; }

    /// <summary>Whether the changed rows of arm B stayed inside the rows reachable by the lessons.</summary>
    public required bool ArmBChangedRowsConfined { get; init; }

    /// <summary>Whether the reference model stayed untouched.</summary>
    public required bool ReferenceIntact { get; init; }

    /// <summary>Whether the panels of both arms before training matched character for character.</summary>
    public required bool BeforePanelsAgreeAcrossArms { get; init; }
}

/// <summary>The full set of the observations of one run from which the receipt is built.</summary>
internal sealed record P1101DiagnosticObservation
{
    /// <summary>The identifier of the experiment.</summary>
    public required string ExperimentId { get; init; }

    /// <summary>The execution of the run: COMPLETED or PARTIAL.</summary>
    public required string ExecutionStatus { get; init; }

    /// <summary>Arm A: the assigned ablation of which exactly a zero change is expected.</summary>
    public required P1101ArmObservation ArmA { get; init; }

    /// <summary>Arm B: the present product backward pass.</summary>
    public required P1101ArmObservation ArmB { get; init; }

    /// <summary>The independent controls of the run.</summary>
    public required P1101ControlObservation Controls { get; init; }

    /// <summary>The observed expenses of all phases.</summary>
    public required P1101BudgetObservation Budget { get; init; }

    /// <summary>The expected full expenses by the passport.</summary>
    public required P1101BudgetExpectation ExpectedBudget { get; init; }
}

/// <summary>One obligatory control of the acceptance: the name, the verdict and the observed value.</summary>
internal sealed record P1101MandatoryControl(string Id, bool Passed, string Observed);

/// <summary>The transition of one row of the panel: what it was, what it became and how it is called in human terms.</summary>
internal sealed record P1101RowTransition(
    string Arm, string RowId, string Kind, string Gold, string Before, string After, string Transition);

/// <summary>The outcomes of one arm: how many right answers and what the training qualification is.</summary>
internal sealed record P1101ArmVerdict(
    string Arm, int CorrectBefore, int CorrectAfter, int OptimizerCalls, int EffectiveUpdates,
    int ChangedCoordinates, bool ObservedAnswerTransition, string LearningQualification);

/// <summary>The laid out expenses of the run: the main part, the control part and their sum.</summary>
internal sealed record P1101BudgetBreakdown(
    int MainModelForwards, int ControlModelForwards, int TotalModelForwards,
    int MainModelBackwards, int ControlModelBackwards, int TotalModelBackwards,
    int LayerForwards, int LayerBackwards, bool MatchesExpectation, bool DeadlineHeld);

/// <summary>The acceptance receipt of the experiment: separate claims instead of one merged verdict.</summary>
internal sealed record P1101TerminalReceipt
{
    /// <summary>The identifier of the experiment.</summary>
    public required string ExperimentId { get; init; }

    /// <summary>The execution of the run.</summary>
    public required string ExecutionStatus { get; init; }

    /// <summary>The full run is executed without a truncation.</summary>
    public required bool ExecutionComplete { get; init; }

    /// <summary>All obligatory controls and their verdicts separately.</summary>
    public required IReadOnlyList<P1101MandatoryControl> MandatoryControls { get; init; }

    /// <summary>The names of the obligatory controls that did not pass.</summary>
    public required IReadOnlyList<string> FailedMandatoryControls { get; init; }

    /// <summary>Whether ALL obligatory controls are accepted: one failure lowers this field.</summary>
    public required bool AllMandatoryControlsAccepted { get; init; }

    /// <summary>The local conclusion of the oracle of the addition: it can stay right with a failure of another control.</summary>
    public required bool LocalScatterFindingHolds { get; init; }

    /// <summary>The transitions of all rows of the panel over every arm.</summary>
    public required IReadOnlyList<P1101RowTransition> RowTransitions { get; init; }

    /// <summary>The outcomes of arm A.</summary>
    public required P1101ArmVerdict ArmA { get; init; }

    /// <summary>The outcomes of arm B.</summary>
    public required P1101ArmVerdict ArmB { get; init; }

    /// <summary>How many rows an answerer that always answers with the character "+" would guess.</summary>
    public required int ConstantPlusBaselineCorrect { get; init; }

    /// <summary>How many rows the panel has in total.</summary>
    public required int PanelRows { get; init; }

    /// <summary>Whether the better arm exceeded the constant baseline "always +".</summary>
    public required bool BeatsConstantPlusBaseline { get; init; }

    /// <summary>The laid out expenses of the run together with the control phases.</summary>
    public required P1101BudgetBreakdown Budget { get; init; }

    /// <summary>The outcome of the hypothesis: it is confirmed only with all obligatory controls accepted.</summary>
    public required string HypothesisStatus { get; init; }

    /// <summary>The admission of a transfer: a separate claim that does not follow from a confirmed hypothesis.</summary>
    public required string TransferAdmission { get; init; }
}

/// <summary>The builder of the acceptance receipt: it lays the observations out into separate claims.</summary>
internal static class P1101DiagnosticReceipt
{
    /// <summary>The kind of a row to which a lesson is assigned directly.</summary>
    internal const string LessonKind = "обучение и удержание";

    /// <summary>The row is assembled from facts already observed; the builder does not invent new numbers.</summary>
    internal static P1101TerminalReceipt Build(P1101DiagnosticObservation observation)
    {
        var armA = observation.ArmA; // The arm of the assigned ablation.
        var armB = observation.ArmB; // The arm of the present product backward pass.
        RequirePanel(armA); // The panel of arm A must be comparable before and after.
        RequirePanel(armB); // The panel of arm B must be comparable before and after.

        var transitions = Transitions(armA).Concat(Transitions(armB)).ToArray(); // The transitions of all rows of both arms.
        var verdictA = Verdict(armA); // The outcome of arm A by the observed answers.
        var verdictB = Verdict(armB); // The outcome of arm B by the observed answers.
        var panelRows = armB.After.Count; // How many rows are in the panel.
        var constantPlus = armB.After.Count(row => row.Gold == "+"); // So many a constant answerer "+" would guess.
        var bestCorrect = Math.Max(verdictA.CorrectAfter, verdictB.CorrectAfter); // The best result of the two arms.

        var budget = Breakdown(observation.Budget, observation.ExpectedBudget); // The expenses of all phases, including the control ones.
        var executionComplete = string.Equals(observation.ExecutionStatus, "COMPLETED", StringComparison.Ordinal);

        var finiteDifferencePassed = observation.Controls.FiniteDifferenceTotal > 0
            && observation.Controls.FiniteDifferenceAgreed == observation.Controls.FiniteDifferenceTotal; // All coordinates must agree.
        var scatterPassed = observation.Controls.ScatterOracleAgrees
            && observation.Controls.AbsentRowsExactlyZero
            && observation.Controls.RepeatedIdRows > 0; // The oracle of the addition: it agreed, the zeros are in place, there were repetitions.
        var armAReadoutPassed = armA.ChangedCoordinates == 0 && !verdictA.ObservedAnswerTransition; // A zero shift does not change the answers.
        var intactPassed = observation.Controls.ReferenceIntact && armA.FrozenBaseIntact && armB.FrozenBaseIntact; // The reference and the base are intact.
        var beforePanelPassed = observation.Controls.BeforePanelsAgreeAcrossArms
            && armA.Before.Count == panelRows && armB.Before.Count == panelRows; // The common panel before training is usable.
        var learningTransitionPassed = armB.EffectiveUpdates > 0 && verdictB.ObservedAnswerTransition; // The training transition was really observed.
        var budgetPassed = budget.MatchesExpectation && budget.DeadlineHeld; // The completeness of the budget together with the control phases.

        var controls = new List<P1101MandatoryControl>
        {
            new("scatter_oracle", scatterPassed,
                $"agrees={observation.Controls.ScatterOracleAgrees}; absent_rows_zero={observation.Controls.AbsentRowsExactlyZero}; repeated_rows={observation.Controls.RepeatedIdRows}"),
            new("finite_difference_panel", finiteDifferencePassed,
                $"{observation.Controls.FiniteDifferenceAgreed}/{observation.Controls.FiniteDifferenceTotal}"),
            new("arm_a_readout_unchanged", armAReadoutPassed,
                $"changed_coordinates={armA.ChangedCoordinates}; answer_transition={verdictA.ObservedAnswerTransition}"),
            new("frozen_and_reference_intact", intactPassed,
                $"reference={observation.Controls.ReferenceIntact}; frozen_a={armA.FrozenBaseIntact}; frozen_b={armB.FrozenBaseIntact}"),
            new("before_panel_suitable", beforePanelPassed,
                $"arms_agree={observation.Controls.BeforePanelsAgreeAcrossArms}; rows_a={armA.Before.Count}; rows_b={armB.Before.Count}"),
            new("actual_learning_transition", learningTransitionPassed,
                $"effective_updates_b={armB.EffectiveUpdates}; answer_transition_b={verdictB.ObservedAnswerTransition}"),
            new("budget_completeness", budgetPassed,
                $"model_forwards={budget.TotalModelForwards}; model_backwards={budget.TotalModelBackwards}; layer_forwards={budget.LayerForwards}; layer_backwards={budget.LayerBackwards}; deadline={budget.DeadlineHeld}")
        }; // The seven obligatory controls named by the passport of the repair.

        var failed = controls.Where(control => !control.Passed).Select(control => control.Id).ToArray(); // The names of the failures.
        var allAccepted = failed.Length == 0 && executionComplete; // A truncated execution lowers the common outcome too.
        var armBRowsConfined = observation.Controls.ArmBChangedRowsConfined; // A separate observation that does not replace the others.

        return new P1101TerminalReceipt
        {
            ExperimentId = observation.ExperimentId, // Whose run this is.
            ExecutionStatus = observation.ExecutionStatus, // How the run was executed.
            ExecutionComplete = executionComplete, // Whether it was executed as a whole.
            MandatoryControls = controls, // All obligatory controls separately.
            FailedMandatoryControls = failed, // Which ones exactly did not pass.
            AllMandatoryControlsAccepted = allAccepted, // The common outcome of the acceptance.
            LocalScatterFindingHolds = scatterPassed && armBRowsConfined, // The local conclusion lives separately from the common outcome.
            RowTransitions = transitions, // The transitions of all rows of the panel.
            ArmA = verdictA, // The outcome of arm A.
            ArmB = verdictB, // The outcome of arm B.
            ConstantPlusBaselineCorrect = constantPlus, // The limit of a trivial constant answer.
            PanelRows = panelRows, // The size of the panel.
            BeatsConstantPlusBaseline = bestCorrect > constantPlus, // Whether this limit was surpassed.
            Budget = budget, // The expenses of all phases.
            HypothesisStatus = allAccepted ? "SUPPORTED_FOR_NAMED_METRIC" : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            TransferAdmission = Admission(allAccepted, bestCorrect, constantPlus) // The admission of a transfer is counted separately.
        };
    }

    /// <summary>The panel before and after must describe the same rows, otherwise the transitions are meaningless.</summary>
    private static void RequirePanel(P1101ArmObservation arm)
    {
        if (arm.Before.Count == 0 || arm.After.Count == 0)
            throw new InvalidOperationException("P1101_RECEIPT_EMPTY_PANEL:" + arm.Arm); // An empty panel is not an acceptance.
        if (arm.Before.Select(row => row.RowId).Distinct(StringComparer.Ordinal).Count() != arm.Before.Count)
            throw new InvalidOperationException("P1101_RECEIPT_DUPLICATE_ROW:" + arm.Arm); // A repetition of the name of a row before training.
        if (arm.After.Select(row => row.RowId).Distinct(StringComparer.Ordinal).Count() != arm.After.Count)
            throw new InvalidOperationException("P1101_RECEIPT_DUPLICATE_ROW:" + arm.Arm); // A repetition of the name of a row after training.
        var earlier = arm.Before.ToDictionary(row => row.RowId, StringComparer.Ordinal); // The rows before training by name.
        if (!earlier.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(arm.After.Select(row => row.RowId)))
            throw new InvalidOperationException("P1101_RECEIPT_ROW_SET_DIFFERS:" + arm.Arm); // The composition of the rows diverged.
        foreach (var row in arm.After) // The kind and the reference of a row cannot change.
        {
            if (!string.Equals(earlier[row.RowId].Kind, row.Kind, StringComparison.Ordinal))
                throw new InvalidOperationException("P1101_RECEIPT_KIND_DIFFERS:" + arm.Arm + ":" + row.RowId);
            if (!string.Equals(earlier[row.RowId].Gold, row.Gold, StringComparison.Ordinal))
                throw new InvalidOperationException("P1101_RECEIPT_GOLD_DIFFERS:" + arm.Arm + ":" + row.RowId);
        }
    }

    /// <summary>The transition of every row: retained, corrected, spoiled or not learned.</summary>
    private static IEnumerable<P1101RowTransition> Transitions(P1101ArmObservation arm)
    {
        var earlier = arm.Before.ToDictionary(row => row.RowId, StringComparer.Ordinal); // The answers before training by the name of the row.
        foreach (var row in arm.After) // The order of the output repeats the order of the panel after training.
        {
            var before = earlier[row.RowId]; // The same row before training.
            var wasCorrect = string.Equals(before.Produced, row.Gold, StringComparison.Ordinal); // Whether it was right.
            var isCorrect = string.Equals(row.Produced, row.Gold, StringComparison.Ordinal); // Whether it became right.
            var name = (wasCorrect, isCorrect) switch
            {
                (true, true) => "удержано", // A right answer is kept.
                (false, true) => "исправлено", // A wrong answer became right.
                (true, false) => "испорчено", // A right answer became wrong: this is a valid measured loss.
                (false, false) => "не выучено" // A wrong answer stayed wrong.
            };
            yield return new P1101RowTransition(arm.Arm, row.RowId, row.Kind, row.Gold, before.Produced, row.Produced, name);
        }
    }

    /// <summary>The outcome of an arm: the qualification is determined by the observed answers and not by a shift of the weights alone.</summary>
    private static P1101ArmVerdict Verdict(P1101ArmObservation arm)
    {
        var earlier = arm.Before.ToDictionary(row => row.RowId, StringComparer.Ordinal); // The answers before training by name.
        var correctBefore = arm.Before.Count(row => string.Equals(row.Produced, row.Gold, StringComparison.Ordinal));
        var correctAfter = arm.After.Count(row => string.Equals(row.Produced, row.Gold, StringComparison.Ordinal));
        var moved = arm.After.Any(row => !string.Equals(earlier[row.RowId].Produced, row.Produced, StringComparison.Ordinal));
        var qualification = arm.EffectiveUpdates == 0
            ? "INVALID_NO_EFFECTIVE_UPDATE" // A zero number of acting changes is never training.
            : !arm.FrozenBaseIntact
                ? "INVALID_FROZEN_BASE_TOUCHED" // The training touched foreign weights: the comparison is invalid.
                : moved
                    ? "VALID_FOR_NAMED_UNIT" // The lesson reached the assigned recipient and changed the observed answers.
                    : "VALID_WEIGHTS_MOVED_NO_OBSERVED_ANSWER_TRANSITION"; // The weights shifted, the answers did not.
        return new P1101ArmVerdict(arm.Arm, correctBefore, correctAfter, arm.OptimizerCalls, arm.EffectiveUpdates,
            arm.ChangedCoordinates, moved, qualification);
    }

    /// <summary>The expenses of the run: the main part and the control part are added into a common total.</summary>
    private static P1101BudgetBreakdown Breakdown(P1101BudgetObservation observed, P1101BudgetExpectation expected)
    {
        var mainForwards = observed.TrainForwards + observed.ScoringForwards + observed.Generations; // The training and both panels.
        var totalForwards = mainForwards + observed.ControlModelForwards; // Together with the control phases.
        var mainBackwards = observed.TrainBackwards; // The backward passes of the training.
        var totalBackwards = mainBackwards + observed.ControlModelBackwards; // Together with the control backward pass.
        var matches = totalForwards == expected.TotalModelForwards
            && totalBackwards == expected.TotalModelBackwards
            && observed.ControlLayerForwards == expected.TotalLayerForwards
            && observed.ControlLayerBackwards == expected.TotalLayerBackwards; // The completeness is counted over all phases at once.
        return new P1101BudgetBreakdown(mainForwards, observed.ControlModelForwards, totalForwards,
            mainBackwards, observed.ControlModelBackwards, totalBackwards,
            observed.ControlLayerForwards, observed.ControlLayerBackwards, matches, observed.DeadlineHeld);
    }

    /// <summary>The admission of a transfer: a confirmed hypothesis by itself does not permit a transfer.</summary>
    private static string Admission(bool allAccepted, int bestCorrect, int constantPlus)
    {
        if (!allAccepted) return "NOT_ADMITTED_CONTROLS_FAILED"; // A failure of an obligatory control closes the admission.
        return bestCorrect > constantPlus
            ? "CANDIDATE_FOR_NAMED_PROFILE_ONLY" // The answers surpassed the trivial limit: a candidate of a narrow profile.
            : "NOT_ADMITTED_AT_OR_BELOW_CONSTANT_PLUS_BASELINE"; // The result is explained by the constant answer "+".
    }
}
