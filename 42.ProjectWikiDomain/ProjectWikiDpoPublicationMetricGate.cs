// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

using AgentInfrastructure;

/// <summary>
/// The single publication door by the preference training metrics
/// (DPO, Direct Preference Optimization).
///
/// Why it is needed. Before this the publication threshold was written three times: once in
/// the manifest publisher and twice in the training pipeline. The expressions diverged:
/// the publisher refused by the condition "less than the threshold", while the pipeline permitted by
/// the condition "not less than the threshold". These two forms behave oppositely only
/// in the "NOT A NUMBER" case: a comparison with not-a-number is always false, so
/// "refuse if less" did not fire and publication went on, while
/// "permit if not less" refused correctly. On PLUS INFINITY, however,
/// neither of the two forms was right: infinity is greater than any threshold,
/// so the positive form of the pipeline PERMITTED it, and the negative form
/// of the publisher still did not refuse: both published. One common text of
/// the rule removes both the divergence on not-a-number and the common letting through of infinity
/// by construction.
///
/// What exactly is checked. The threshold's statement is a statement about what
/// the model has learned BY THE END of training, so only the fields of the final
/// state are read: the final accuracy on the training set, the final preference
/// margin on the training set and the final accuracy on the held-out sample.
/// The averages over the whole training trajectory live in separate diagnostic fields
/// and are not part of the publication decision.
/// </summary>
public static class ProjectWikiDpoPublicationMetricGate
{
    // Refusal code for the case when at least one of the numbers read is not measured:
    // not-a-number or infinity. A separate code is needed so that a person reading the report
    // can tell "the model did not reach the threshold" from "we did not get a number at all".
    public const string MetricsNotMeasuredErrorCode =
        "DPO_GATE_METRICS_NOT_MEASURED";

    // The historical refusal code "the metrics did not pass the threshold". Kept verbatim,
    // because reports and external readers may already rely on it.
    public const string MetricsBelowGateErrorCode = "DPO_GATE_NOT_PASSED";

    // The minimum final accuracy on the training set. The number is not changed by this
    // edit: 0.75 stood in the publisher and in two places of the pipeline.
    public const double MinimumFinalTrainingAccuracy = 0.75;

    // The minimum final accuracy on the held-out sample. The same number, 0.75.
    public const double MinimumFinalHeldOutAccuracy = 0.75;

    // The strict lower bound of the final preference margin: strictly
    // greater than zero is required. Zero and a negative value mean that by the end
    // of training the model does not prefer the correct answer to the wrong one.
    public const double ExclusiveFloorForFinalTrainingRewardMargin = 0.0;

    // The common human-readable tail of the reason name "the number was not measured". Needed
    // so that all acceptance doors call this illness the same and so that a person
    // reading the report tells it at once from "the metric is below the threshold": these are different
    // troubles, and they are cured differently. The value is verbatim the same as before and is not changed
    // by this edit; now it is taken from the neutral home of the rule,
    // because the same illness must also be named by the selection doors, which have no business
    // knowing about publication.
    public const string NotMeasuredReasonSuffix =
        ProjectWikiMeasuredNumberRule.NotMeasuredReasonSuffix;

    /// <summary>
    /// The single definition of "the number is measured" that all preference training acceptance
    /// doors in this domain ask.
    ///
    /// Why this name stayed here and to whom it speaks. The check
    /// "not a number or infinity" is needed not only by this door: the training
    /// pipelines read a dozen more metrics, each with its own comparison with
    /// a threshold, and all fourteen already published doors ask exactly
    /// this name. Therefore the name stays in place, but the condition itself is no longer
    /// written here: this is the publication-facing form of the single rule
    /// that lives in the neutral home of the domain. One concept, two forms of address,
    /// not a single copy of the condition. The rule moved because it is now also asked
    /// by the selection doors, and they have no business knowing about publication: a dependency
    /// of selection on the publication door points the wrong way.
    ///
    /// Why a comparison with the threshold is not enough. A comparison with "not a number" in C#
    /// is always false, so the check "refuse if the metric is below the threshold"
    /// silently answers "the threshold is passed" for an unmeasured number. With plus
    /// infinity the trouble is the reverse: it is greater than any threshold, so
    /// the positive form of the check declares it a success.
    ///
    /// Where this is most likely. The preference margin and the initial divergence
    /// of the trained and the reference model are differences of log probabilities; their
    /// range is unbounded by nature, a zero probability gives
    /// infinity, and subtracting infinities gives not-a-number. Accuracy
    /// metrics by their meaning must lie in the interval from zero to one, but
    /// there is no range check in this domain, neither here nor in the pipelines, so
    /// "accuracy is never large" is an expectation, not a guarantee of the code.
    ///
    /// What this rule does NOT close. It rejects exactly "not a number" and both
    /// infinities. A finite meaningless value, for example an accuracy on
    /// the held-out sample of the order of 1e308, stays measured by this rule
    /// and passes the threshold. This is a separate open finding: forbidding
    /// a meaningless range changes the meaning of acceptance and requires a decision
    /// of the owner, so it is not introduced here.
    /// </summary>
    public static bool IsMeasured(double value)
        // The condition is not repeated but asked of the neutral home of the rule:
        // this way this door and the selection doors keep exactly one concept
        // of being measured, which cannot diverge into copies.
        => ProjectWikiMeasuredNumberRule.IsMeasured(value);

    /// <summary>
    /// The short answer "at least one of these numbers is not measured" for doors
    /// that decide the passage by several metrics at once.
    ///
    /// The default fallback here is a refusing one, not a permitting one. A null reference
    /// means "there is nothing to confirm the measurement with", and for an acceptance door this is
    /// a refusal: a permitting answer would open the door exactly when there turned out to be nothing
    /// to check, that is, it would repeat the very illness against which
    /// this whole rule stands: a condition that in trouble is unable to give
    /// a refusal. For an acceptance door "could not confirm" never equals
    /// "confirmed".
    /// </summary>
    public static bool AnyNotMeasured(params double[]? values)
        // The same publication-facing form: the short answer is taken entirely
        // from the neutral home of the rule, together with the refusing default
        // fallback on a null reference described above.
        => ProjectWikiMeasuredNumberRule.AnyNotMeasured(values);

    /// <summary>
    /// Decides whether the final preference training metrics let this model into
    /// publication. Success means "the threshold is passed"; a refusal brings a person the reason
    /// and a code: either the numbers are not measured or they are below the threshold.
    /// </summary>
    public static OperationResult<bool> Evaluate(
        ProjectWikiDpoMetricRunResult? metrics)
    {
        // A missing run result is neither "zero" nor "passed": there was nothing
        // to measure, so the door is closed for the reason "not measured".
        if (metrics is null)
        {
            return OperationResult<bool>.Fail(
                "DPO metrics are required before publishing: no metric run result was supplied.",
                MetricsNotMeasuredErrorCode);
        }

        // All three numbers read must be real measurements. The check
        // stands BEFORE the comparison with the threshold, because a comparison with not-a-number
        // silently gives false and thereby lets an unusable model through.
        // The same short form is asked as at the pipeline doors: previously
        // three negations stood here by hand and repeated its work.
        if (AnyNotMeasured(
                metrics.FinalAccuracy,
                metrics.FinalRewardMargin,
                metrics.HeldOutAccuracy))
        {
            return OperationResult<bool>.Fail(
                "DPO metrics must be measured and finite before publishing: final training accuracy, final training reward margin, and final held-out accuracy cannot be NaN or infinity.",
                MetricsNotMeasuredErrorCode);
        }

        // The acceptance threshold itself, written once: the final accuracy on
        // the training set and on the held-out sample is not below 0.75, and the final
        // preference margin is strictly positive.
        if (metrics.FinalAccuracy < MinimumFinalTrainingAccuracy ||
            metrics.HeldOutAccuracy < MinimumFinalHeldOutAccuracy ||
            metrics.FinalRewardMargin <= ExclusiveFloorForFinalTrainingRewardMargin)
        {
            return OperationResult<bool>.Fail(
                "DPO metrics must pass before publishing.",
                MetricsBelowGateErrorCode);
        }

        // All conditions of the final state are met: the door is open.
        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// The short answer "yes or no" for places where the publication decision is assembled
    /// from several conditions and no refusal code is formed.
    /// </summary>
    public static bool Allows(ProjectWikiDpoMetricRunResult? metrics)
        // We reuse exactly the same rule so that "yes/no" and the refusal code
        // can never diverge from each other.
        => Evaluate(metrics).IsSuccess;

    // A number is considered measured when it is neither "not a number" nor infinity.
    // It was exactly these two cases that the former publisher check lacked.
    // The former name is kept because the condition in Evaluate is read by it,
    // but the rule itself is now asked of the public definition above:
    // this way this door and the fourteen doors of the training pipelines keep
    // exactly one concept of being measured, which cannot diverge into copies.
    private static bool IsMeasuredAndFinite(double value)
        => IsMeasured(value);
}
