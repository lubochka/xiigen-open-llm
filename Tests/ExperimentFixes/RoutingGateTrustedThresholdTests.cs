// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using ProjectWikiDomain;

// What is checked here, in human terms.
//
// This is the queue row about the ordinary routing path, the trusted threshold and both load roads.
//
// What was wrong, by the code. First: the held-out evaluation gate compared three observations with
// thresholds that CAME TOGETHER WITH THE SNAPSHOT, while the trusted thresholds of the file, 0.95, 1.0 and 0.85, took
// no part in the comparison at all. A snapshot with its own zero thresholds opened the route with any
// observations. Second: the finiteness of the numbers was not checked at the gate, so plus infinity
// was "greater than any threshold" and passed the gate. Third: the checkpoint road copied
// the saved gate whole, resetting only the flag of claimed semantic quality, and did
// this BEFORE any check, while the readers below look precisely at the passed flag: by it
// the references to the checkpoint and to the passport are signed as verified by evaluation, and the export
// accuracy is given out. That is, the saved flag was an authority.
//
// What was already closed before this change, and I do not rewrite this. The transfer record road already
// had its own provenance validator: an unmeasured accuracy, a non-positive accuracy, references from an
// unverified basis and the absence of an evaluation identity were rejected before too. What was open there was
// the order of changing the state and the value of the threshold: any positive accuracy was declared
// a passed threshold.
//
// What it became. The decision is made by the check itself: the observations must be measured numbers,
// the saved thresholds must match the policy in force, the comparison goes with the trusted
// thresholds, and the saved passed flag can only FORBID. Both load roads
// check the gate evidence by one validator and BEFORE the live state is changed.
//
// The check goes by the ordinary path: through the ordinary routing unit with an input snapshot and through
// the ordinary members of the plan machine. The neighbouring finiteness check from another publication does not
// close this item: it has its own input and its own proof.
//
// On the red run on the former logic. Red in substance: a snapshot with its own zero thresholds and
// a snapshot with an infinite accuracy, both of which formerly opened the route; a checkpoint with a claimed
// passed status and an accuracy of one tenth, which formerly became the live state; a transfer
// record with an accuracy of one tenth, which formerly gave a PASSED threshold. The positive controls
// are green both before and after.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of the project,
// and I did not bypass the ban with an intermediary shell.
//
// Note of 13 November 2026 (executor): a second group of checks is added below, about the range of the gate's three
// fractions (the work item "The router's snapshot does not issue a permission to itself", record R19 in the
// unified transfer registry). The former text above is preserved as historical and relates to the first
// group. For the new group the build and the run by the filter of this file were permitted by the work order and
// performed. The sensitivity was taken by four breakages of the product, one at a time, each with the code restored
// and a green result confirmed after the restore; named below is what exactly was broken and which checks turned red
// because of it, so that the log can be rechecked against the file and not taken on faith.
//
// Breakage one: exactly zero is removed from the interval of the measured fraction rule (the condition "not below zero"
// is replaced with "strictly greater than zero"). Two checks turned red:
// SnapshotWithRouteAccuracyExactlyZero_IsRefusedByTheThresholdNotByTheRange and
// MeasuredFractionRule_RefusesOutsideTheRangeAndAcceptsBothEdges.
//
// Breakage two: the gate's range step is moved below the comparison of the saved thresholds with the policy
// in force. One check turned red:
// SnapshotWithRouteAccuracyAboveOneAndUntrustedThreshold_IsRefusedByTheRangeFirst.
//
// Breakage three: the same range step is moved below the check of the gate's saved passed
// flag. Two checks turned red:
// SnapshotWithRouteAccuracyAboveOneAndItsOwnFailedGate_IsRefusedByTheRangeFirst (the expected one) and
// SnapshotWithRouteAccuracyAboveOneAndUntrustedThreshold_IsRefusedByTheRangeFirst (an unavoidable
// side one: the passed flag stands below the comparison of the thresholds, so a move under it carries the range
// step under the comparison of the thresholds too).
//
// Breakage four: the built-in guard of being measured is removed from the measured fraction rule, only
// the interval check is left. NOT ONE check turned red, and this is a finding and not a weakness of the checks:
// "not a number" and both infinities are refused by the interval itself ("not a number" is false in any comparison,
// plus infinity does not pass "not above one", minus infinity does not pass "not below zero"), so
// removing the guard does not change the behaviour at all, and there is nothing to turn red. The check
// MeasuredFractionRule_RefusesNumbersThatAreNotMeasured stayed green for this reason and not
// because it is blind: it requires the right behaviour, and the behaviour survived. The built-in guard in
// this predicate is a protection of the meaning for the future and not a behaviour in force; in the sensitivity log
// it cannot serve as a meter. The build after the breakage was checked separately: the built
// domain library is newer than the edited source, that is, the broken code was really built and
// was run.
public sealed class RoutingGateTrustedThresholdTests
{
    // The general mark of a gate refusal, which the former readers of the warnings read.
    private const string AggregateGateWarning = "request_routing_missing_or_failed_eval_gate";

    // ── The ordinary routing path: the trusted threshold ──────────────────────────

    [Fact]
    public async Task SnapshotCarryingItsOwnZeroThresholds_DoesNotOpenTheRoute()
    {
        // The snapshot brings ITS OWN zero thresholds and a passed flag, while the observations are weak.
        // The former check would compare the observations precisely with these zeros and would open the route.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.10,
            wrongAnnotationRate: 0.10,
            averageConfidence: 0.10,
            heldOutGatePassed: true,
            minimumRouteAccuracy: 0.0,
            minimumWrongAnnotationRate: 0.0,
            minimumAverageConfidence: 0.0));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // The route is not opened: the target handler must not be launched.
        Assert.False(decision.CanStartTargetRunner);
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, decision.DecisionStatus);
        // The exact field is named: the threshold of the snapshot does not match the policy in force.
        Assert.Contains("request_routing_gate_route_accuracy_threshold_untrusted", decision.Warnings);
        // The general mark is kept for the former readers.
        Assert.Contains(AggregateGateWarning, decision.Warnings);
        // The outward confidence stays a finite number.
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithNonFiniteRouteAccuracy_DoesNotOpenTheRoute()
    {
        // The thresholds are trusted, the passed flag is set, but the observation is not measured.
        // The former check would let it through: infinity is greater than any threshold.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: double.PositiveInfinity,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.90,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // The route is not opened, and the exact field is named with the general mark "not measured".
        Assert.False(decision.CanStartTargetRunner);
        Assert.Contains(
            "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix,
            decision.Warnings);
        // The outward confidence stays finite and not infinite.
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotRecordingItsOwnFailedGate_DoesNotOpenTheRoute()
    {
        // The observations and the thresholds are in order, but the snapshot itself recorded that the gate is not passed.
        // The saved flag can only forbid, and here it does forbid.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.99,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.95,
            heldOutGatePassed: false));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        Assert.False(decision.CanStartTargetRunner);
        Assert.Contains("request_routing_gate_not_passed_in_snapshot", decision.Warnings);
    }

    [Fact]
    public async Task HonestSnapshotWithTrustedThresholds_IsNotRefusedByTheGate()
    {
        // The positive control: trusted thresholds, a passed flag and observations not below the
        // thresholds. The gate has no right to refuse. Green both before and after the repair.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.99,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.95,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // Not one mark of a gate refusal: neither the general one nor one by an exact field.
        Assert.DoesNotContain(AggregateGateWarning, decision.Warnings);
        Assert.DoesNotContain(
            decision.Warnings,
            warning => warning.StartsWith("request_routing_gate_", StringComparison.Ordinal));
        // The outward confidence is finite. The choice of the route itself is not asserted here: behind it stands
        // a further confidence threshold, and this check is about the gate and not about that one.
        Assert.True(double.IsFinite(decision.Confidence));
    }

    // ── The ordinary routing path: the range of the three fractions ───────────────────────
    //
    // What is checked here, in human terms. The work item "The router's snapshot does not issue a permission
    // to itself" (record R19 in the unified transfer registry). The gate's three observations, the route
    // accuracy, the fraction of wrong marks and the average confidence, are FRACTIONS. Formerly the gate required
    // of them only finiteness and the comparison "not below the threshold", so a finite number above one,
    // for example an accuracy of 1.01, passed both steps and opened the route with a value that a fraction
    // cannot have. Now a range step stands between the measured check and the comparison of the thresholds.
    //
    // The red run on the former logic: the three checks "a fraction of 1.01" and the check of the lower bound would be
    // red, because the former gate let such a value through.

    [Fact]
    public async Task SnapshotWithRouteAccuracyAboveOne_DoesNotOpenTheRoute()
    {
        // An honest snapshot in which ONE fraction is substituted: a route accuracy of 1.01. The other fields
        // are admissible, the thresholds are trusted, the passed flag is set.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 1.01,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.90,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // The route is not opened: the target handler must not be launched.
        Assert.False(decision.CanStartTargetRunner);
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, decision.DecisionStatus);
        // The exact field and precisely the range reason are named, not "below the threshold" and not "not measured".
        Assert.Contains(
            "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        // The general mark is kept for the former readers of the warnings.
        Assert.Contains(AggregateGateWarning, decision.Warnings);
        // The outward confidence stays a finite number.
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithWrongAnnotationRateAboveOne_DoesNotOpenTheRoute()
    {
        // The same substitution, but in the second fraction: a fraction of wrong marks of 1.01.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.99,
            wrongAnnotationRate: 1.01,
            averageConfidence: 0.90,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        Assert.False(decision.CanStartTargetRunner);
        Assert.Contains(
            "request_routing_gate_wrong_annotation_rate_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        Assert.Contains(AggregateGateWarning, decision.Warnings);
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithAverageConfidenceAboveOne_DoesNotOpenTheRoute()
    {
        // The same substitution, but in the third fraction: an average confidence of 1.01.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.99,
            wrongAnnotationRate: 1.0,
            averageConfidence: 1.01,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        Assert.False(decision.CanStartTargetRunner);
        Assert.Contains(
            "request_routing_gate_average_confidence_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        Assert.Contains(AggregateGateWarning, decision.Warnings);
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithNegativeRouteAccuracy_DoesNotOpenTheRoute()
    {
        // The lower bound of the interval: a fraction of −0.01 is also an unfit number and not simply a low result.
        // The refusal must be called a range one and not "below the threshold in force": the range step stands
        // before the comparisons with the thresholds.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: -0.01,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.90,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        Assert.False(decision.CanStartTargetRunner);
        Assert.Contains(
            "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        Assert.DoesNotContain("request_routing_gate_route_accuracy_below_gate", decision.Warnings);
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithFractionsExactlyAtTheRangeEdge_IsNotRefusedByTheGate()
    {
        // The positive control of the boundary: a value EXACTLY at the boundary is legitimate. A fraction of wrong marks
        // of exactly one and an average confidence of exactly one are "all the marks are right" and "full
        // confidence", both are measurable and occur in honest runs.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.99,
            wrongAnnotationRate: 1.0,
            averageConfidence: 1.0,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // Not one mark of a gate refusal: neither the general one nor one by an exact field.
        Assert.DoesNotContain(AggregateGateWarning, decision.Warnings);
        Assert.DoesNotContain(
            decision.Warnings,
            warning => warning.StartsWith("request_routing_gate_", StringComparison.Ordinal));
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithRouteAccuracyExactlyZero_IsRefusedByTheThresholdNotByTheRange()
    {
        // The lower bound of the interval from the side of a legitimate value: a route accuracy of EXACTLY zero
        // is a legitimate fraction ("not a single right answer") and not an unfit number. Such a snapshot is
        // the only one in the whole file that distinguishes the inclusive bound "not less than zero" from the
        // strict "greater than zero": in all the other checks not one of the three fractions equals zero by the
        // moment of the range step, so a strict bound would leave them green.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 0.0,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.90,
            heldOutGatePassed: true));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // The route is still not opened: zero is legitimate as a fraction, but it is below the trusted threshold of 0.95.
        Assert.False(decision.CanStartTargetRunner);
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, decision.DecisionStatus);
        // The reason must be called the comparison with the threshold in force and not the range: zero
        // passed the range step and was rejected only by the comparison step.
        Assert.Contains("request_routing_gate_route_accuracy_below_gate", decision.Warnings);
        // A separate assertion about the absence of the range mark: it is precisely the one that turns red if
        // the inclusive lower bound of the predicate becomes strict.
        Assert.DoesNotContain(
            "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        // The general mark is kept for the former readers of the warnings.
        Assert.Contains(AggregateGateWarning, decision.Warnings);
        // The outward confidence stays a finite number.
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithRouteAccuracyAboveOneAndUntrustedThreshold_IsRefusedByTheRangeFirst()
    {
        // The first half of the declared order of the steps: the range step stands BEFORE the comparison of the saved
        // thresholds with the policy in force. The snapshot brings two troubles at once, an unfit fraction of 1.01 and
        // its own untrusted zero threshold of accuracy, and the one that must be named is the first one by the contract.
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 1.01,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.90,
            heldOutGatePassed: true,
            minimumRouteAccuracy: 0.0));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        // The route is not opened: the unfit fraction closes it by itself.
        Assert.False(decision.CanStartTargetRunner);
        // The range reason is named, so the range step worked before the comparison of the thresholds.
        Assert.Contains(
            "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        // A separate assertion about the absence of the untrusted threshold mark: it is precisely the one that turns red
        // if the range step is moved below the comparison of the thresholds.
        Assert.DoesNotContain("request_routing_gate_route_accuracy_threshold_untrusted", decision.Warnings);
        Assert.True(double.IsFinite(decision.Confidence));
    }

    [Fact]
    public async Task SnapshotWithRouteAccuracyAboveOneAndItsOwnFailedGate_IsRefusedByTheRangeFirst()
    {
        // The second half of the same order: the range step stands BEFORE the reading of the saved passed
        // flag. The snapshot brings an unfit fraction of 1.01 and its own "the gate is not passed".
        var snapshot = SnapshotWithGate(Gate(
            routeAccuracy: 1.01,
            wrongAnnotationRate: 1.0,
            averageConfidence: 0.90,
            heldOutGatePassed: false));

        var decision = await RouteThroughOrdinaryUnitAsync(snapshot);

        Assert.False(decision.CanStartTargetRunner);
        // The range reason is named, so the range step worked before the reading of the flag.
        Assert.Contains(
            "request_routing_gate_route_accuracy_" + ProjectWikiMeasuredNumberRule.FractionOutOfRangeReasonSuffix,
            decision.Warnings);
        // A separate assertion about the absence of the mark of a gate not passed: it is precisely the one that
        // turns red if the range step is moved below the reading of the passed flag.
        Assert.DoesNotContain("request_routing_gate_not_passed_in_snapshot", decision.Warnings);
        Assert.True(double.IsFinite(decision.Confidence));
    }

    // ── The "measured fraction" rule: a direct check of the predicate ──────────────────
    //
    // Why check the predicate directly if it is already visible through the gate. Through the gate not the
    // whole of its contract is visible: the gate has ITS OWN separate measured step, and it stands before the range
    // step, so the measured check built into the predicate is not observable by any path through
    // the gate. The predicate is a public member of the common home of the domain's rules, and its contract
    // is checked directly, on its own input.

    [Fact]
    public void MeasuredFractionRule_RefusesNumbersThatAreNotMeasured()
    {
        // "Not a number" is never a fraction, and one cannot rely on a comparison: with it any comparison
        // is false, so it is the predicate itself that must give the refusal.
        Assert.False(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(double.NaN));
        // Plus infinity is "greater than any threshold" but is not a measurement.
        Assert.False(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(double.PositiveInfinity));
        // Minus infinity is the same case from the other side.
        Assert.False(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(double.NegativeInfinity));
    }

    [Fact]
    public void MeasuredFractionRule_RefusesOutsideTheRangeAndAcceptsBothEdges()
    {
        // Below zero is an unfit number and not a low result.
        Assert.False(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(-0.01));
        // Above one is the same trouble from the other side of the interval.
        Assert.False(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(1.01));
        // Exactly zero is legitimate: "not a single right answer" is measurable and occurs in honest runs.
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(0.0));
        // Exactly one is legitimate: "all are right" and "full confidence" are measurable too.
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(1.0));
        // A value inside the interval is the positive control, so that the predicate does not refuse everyone.
        Assert.True(ProjectWikiMeasuredNumberRule.IsMeasuredFraction(0.5));
    }

    // ── Load road one: the checkpoint ─────────────────────────────

    [Fact]
    public void CheckpointClaimingAPassedGateWithLowAccuracy_IsRefusedBeforeStateChanges()
    {
        var machine = new OrchestrationPlanMachine();
        // The original observable state is remembered before the load attempt.
        var before = ExportSummary(machine);

        // The checkpoint claims a passed threshold with an accuracy of one tenth.
        var checkpoint = machine.ExportCheckpoint() with
        {
            LastEvaluationGate = new OrchestrationPlanEvaluationGate(
                "eval-low",
                4,
                0.10,
                true,
                "stored gate claiming passage",
                DateTimeOffset.UtcNow,
                false)
        };

        var imported = machine.ImportCheckpoint(checkpoint);

        // A refusal with the exact reason and not a live state.
        Assert.False(imported.IsSuccess);
        Assert.Equal(
            OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode,
            imported.ErrorCode);
        // The reason names precisely "below the threshold in force". The comparison goes by the words and not by
        // the notation of the number: the notation depends on the culture of the environment, the words do not.
        Assert.Contains("is below the active threshold", imported.ErrorMessage);
        // The live state did not change: the former references and the former export accuracy.
        Assert.Equal(before, ExportSummary(machine));
    }

    [Fact]
    public void CheckpointClaimingAPassedGateWithNonFiniteAccuracy_IsRefusedBeforeStateChanges()
    {
        var machine = new OrchestrationPlanMachine();
        var before = ExportSummary(machine);

        // The same claim, but the number is not measured at all.
        var checkpoint = machine.ExportCheckpoint() with
        {
            LastEvaluationGate = new OrchestrationPlanEvaluationGate(
                "eval-nan",
                4,
                double.NaN,
                true,
                "stored gate claiming passage",
                DateTimeOffset.UtcNow,
                false)
        };

        var imported = machine.ImportCheckpoint(checkpoint);

        Assert.False(imported.IsSuccess);
        Assert.Equal(
            OrchestrationPlanMachine.ImportedGateContradictsEvidenceErrorCode,
            imported.ErrorCode);
        // The reason names precisely that it is not measured and not "below the threshold".
        Assert.Contains("not a measured number", imported.ErrorMessage);
        Assert.Equal(before, ExportSummary(machine));
    }

    [Fact]
    public async Task CheckpointWithAnHonestPassedGate_IsAcceptedAndBecomesTheExportedAccuracy()
    {
        // The positive control of the checkpoint road: an honest passed evaluation.
        var machine = new OrchestrationPlanMachine();
        var checkpoint = machine.ExportCheckpoint() with
        {
            LastEvaluationGate = new OrchestrationPlanEvaluationGate(
                "eval-honest",
                8,
                0.80,
                true,
                "stored gate with honest passage",
                DateTimeOffset.UtcNow,
                false)
        };

        var imported = machine.ImportCheckpoint(checkpoint);

        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        // The accepted evaluation is visible from outside through an ordinary export member.
        var export = await machine.ExportAsync();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        Assert.Equal(0.80, export.Value!.AccuracyAtExport);
        // And the references are signed with the identity of the evaluation and not with an unverified basis.
        Assert.Contains("eval/eval-honest", export.Value.ManifestRef);
    }

    // ── Load road two: the transfer record ───────────────────────────

    [Fact]
    public async Task ImportedExportWithLowAccuracy_DoesNotBecomeAPassedGate()
    {
        // An honest low accuracy: the load is permitted, but it does not become a passed threshold.
        // The former code declared any positive result passed.
        var machine = new OrchestrationPlanMachine();

        var imported = await machine.ImportAsync(ExportWithAccuracy(0.10, "eval-low"));

        // The load passed: an honest low result is not forbidden.
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        var export = await machine.ExportAsync();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        // But there is no passed gate: the export accuracy is zero, the references are from an unverified basis.
        Assert.Equal(0.0, export.Value!.AccuracyAtExport);
        Assert.Contains("baseline_unverified", export.Value.ManifestRef);
    }

    [Fact]
    public async Task ImportedExportWithHonestAccuracy_BecomesAPassedGate()
    {
        // The positive control of the transfer record road: an honest accuracy above the threshold.
        var machine = new OrchestrationPlanMachine();

        var imported = await machine.ImportAsync(ExportWithAccuracy(0.90, "eval-good"));

        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        var export = await machine.ExportAsync();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        // The passed gate is visible from outside: the accuracy and a reference signed with the identity.
        Assert.Equal(0.90, export.Value!.AccuracyAtExport);
        Assert.Contains("eval/eval-good", export.Value.ManifestRef);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // Gate evidence of the ordinary form. By default the thresholds are trusted, the same as in
    // the policy in force of the routing model.
    private static ProjectWikiRequestRoutingGateEvidence Gate(
        double routeAccuracy,
        double wrongAnnotationRate,
        double averageConfidence,
        bool heldOutGatePassed,
        double? minimumRouteAccuracy = null,
        double? minimumWrongAnnotationRate = null,
        double? minimumAverageConfidence = null)
        => new(
            "eval-routing",
            8,
            4,
            routeAccuracy,
            wrongAnnotationRate,
            averageConfidence,
            false,
            heldOutGatePassed,
            true,
            minimumRouteAccuracy ?? ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            minimumWrongAnnotationRate ?? ProjectWikiRequestRoutingTrainableModel.MinimumWrongAnnotationRate,
            minimumAverageConfidence ?? ProjectWikiRequestRoutingTrainableModel.MinimumAverageConfidence,
            ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin,
            ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence,
            []);

    // A snapshot with explicit biases and empty word weights is exactly the harness that the passport
    // names: the decision is determined by the biases, so the margin between the two best is knowingly above
    // the margin threshold, and the check reaches the gate itself.
    private static ProjectWikiRequestRoutingModelSnapshot SnapshotWithGate(
        ProjectWikiRequestRoutingGateEvidence gateEvidence)
    {
        // The length of the bias vector is taken from the model itself and not invented as a number.
        var baseline = ProjectWikiRequestRoutingTrainableModel.Train([]).ToSnapshot(gateEvidence);
        var biases = new double[baseline.Biases.Length];
        // An explicit winner and an explicit second: the margin between them is large.
        biases[0] = 0.50;
        biases[1] = 0.10;
        return baseline with { Biases = biases };
    }

    // The ordinary path: the ordinary routing unit with an input snapshot and an ordinary request envelope.
    private static async Task<ProjectWikiRequestRoutingDecision> RouteThroughOrdinaryUnitAsync(
        ProjectWikiRequestRoutingModelSnapshot snapshot)
    {
        var unit = new ProjectWikiRequestRoutingUnit();
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<ProjectWikiRequestRoutingInput>(
            "run-routing-gate",
            ProjectWikiRequestRoutingUnit.UnitId,
            ProjectWikiRequestRoutingUnit.UnitRole,
            ProjectWikiRequestRoutingUnit.DomainTag,
            new ProjectWikiRequestRoutingInput("Собери документацию по проекту", snapshot),
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        return answer.Value!.Output;
    }

    // A transfer record of the ordinary form with a reference signed with the identity of the evaluation.
    private static LearningMachineExport ExportWithAccuracy(double accuracy, string evaluationId)
        => new(
            OrchestrationPlanMachine.MachineId,
            OrchestrationPlanMachine.DomainTag,
            "0.2.0",
            $"{OrchestrationPlanMachine.MachineId}/0.2.0/eval/{evaluationId}/checkpoint",
            $"{OrchestrationPlanMachine.MachineId}/0.2.0/eval/{evaluationId}/manifest.json",
            accuracy,
            DateTimeOffset.UtcNow);

    // The state of the machine observable from outside: the version, both references and the export accuracy. This is
    // enough to see whether the live state changed after the refusal of the load.
    private static string ExportSummary(OrchestrationPlanMachine machine)
    {
        var export = machine.ExportAsync().GetAwaiter().GetResult();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        var value = export.Value!;
        return string.Join(
            "|",
            value.Version,
            value.CheckpointRef,
            value.ManifestRef,
            value.AccuracyAtExport.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
    }
}
