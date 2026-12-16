// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProjectWikiDomain;

/// <summary>
/// The neutral home of the single rule "the number is measured" for the domain of project
/// knowledge pages.
///
/// Why a separate file if the rule had already been written. The rule was born
/// inside the publication door by the preference training metrics
/// (DPO, Direct Preference Optimization)
/// and lived there. While only the training pipelines asked it, this was
/// tolerable: they decide the question of publication themselves. But the same rule is now needed
/// by the SELECTION doors: the prompt flow grounding model, the orchestration plan
/// machine and the trainable request routing model. These places know
/// nothing about publication and must not know: "can this number be trusted"
/// and "can this model be published" are different questions, and a dependency of selection
/// on the publication door points the wrong way. Therefore the rule moved here, to
/// a place without an opinion of its own about publication, and the publication door became
/// just another asker like all the others.
///
/// What the rule states. Only a real finite number counts as a
/// measurement. "Not a number" and both infinities are not a measurement.
///
/// Why a comparison with the threshold alone is not enough. In this language any
/// comparison with "not a number" is false. Therefore a door of the form "refuse if
/// the metric is below the threshold" silently answers "the threshold is
/// passed" for an unmeasured number and lets an unusable value through. With plus infinity the trouble
/// is the mirror image: it is greater than any threshold, so the positive form of the check
/// declares it a success. Neither of the two forms can be relied on as
/// protection, and taking a minimum or clamping to an interval is no protection either: the minimum
/// of one and "not a number" is again "not a number".
///
/// What this rule does NOT close. The former wording is kept in full as
/// HISTORICAL (in force until 13 November 2026): "It rejects exactly
/// 'not a number' and both infinities. A finite meaningless value, for example
/// an accuracy of the order of 1e308, stays measured by this rule and passes
/// the threshold. This is a separate open finding: forbidding a meaningless range
/// changes the meaning of acceptance and requires a decision of the owner, so it is not
/// introduced here."
///
/// The current state as of 13 November 2026. The owner's decision has come, but exactly for
/// THREE fractions of the held-out evaluation gate of the trainable request routing
/// model: the route accuracy, the fraction of wrong marks and the average confidence
/// (the work item "The router snapshot does not issue itself permission", entry R19
/// in the unified transfer registry). For them a SECOND rule appeared below,
/// the "measured fraction". The rule of being measured did not change: it is also
/// asked by the SELECTION doors about route scores, and a score is not a fraction
/// and legitimately may be greater than one. A general prohibition of a meaningless
/// range for all other numbers of the domain remains an open finding and
/// still waits for a separate decision of the owner.
/// </summary>
public static class ProjectWikiMeasuredNumberRule
{
    // The common human-readable tail of the reason name "the number was not measured". It lives
    // here and not in the publication door for the same reason as the rule itself:
    // the selection doors must name this illness without knowing anything about
    // publication. Needed so that all doors call it the same and a person reading
    // the report tells it at once from "the metric is below the threshold": these are different troubles, and
    // they are cured differently: the first by repairing the measurement or the trained
    // state, the second by improving the model.
    public const string NotMeasuredReasonSuffix = "not_measured";

    // The common human-readable tail of the reason name "the fraction is outside the interval from zero to
    // one". It stands next to the "not measured" tail and lives here for the same
    // reason: so that all doors call this illness the same. A separate name
    // is needed because the troubles are different and are cured differently: "not measured" means
    // there is no measurement at all, repaired by the measurement or the trained state; "outside
    // the interval" means there is a measurement, but such a number cannot be a fraction, repaired
    // by whoever computed this number.
    public const string FractionOutOfRangeReasonSuffix = "out_of_range";

    /// <summary>
    /// The single definition of "the number is measured" for the whole domain. All doors
    /// ask it and none repeats it: copies of the condition would diverge exactly
    /// as three separate records of the publication threshold once diverged.
    /// </summary>
    public static bool IsMeasured(double value)
        // Only a real finite number counts as a measurement: neither "not a number"
        // nor plus or minus infinity is a measurement.
        => !double.IsNaN(value) && !double.IsInfinity(value);

    /// <summary>
    /// The SECOND rule of the domain: a "measured fraction" is a measured number that lies in
    /// the interval from zero to one inclusive.
    ///
    /// Why a separate rule and not a tightening of the first one. The rule of being measured
    /// is also asked by the SELECTION doors about route scores. A score is not a fraction
    /// and legitimately may be greater than one, so tightening the first
    /// rule would refuse legitimate values. A fraction outside the interval, however, cannot be returned
    /// by any honest measurement.
    ///
    /// Why being measured alone is not enough. A finite number above one, for example
    /// an accuracy of 1.01, passes the rule of being measured as a real number and
    /// passes the comparison "not below the threshold 0.95", that is, it opens the door
    /// with a value that a fraction cannot have. This is not a low result but
    /// an unusable number.
    ///
    /// The bounds are included deliberately. Exactly zero and exactly one are legitimate fractions:
    /// "not a single correct answer" and "all correct" are measurable and occur in
    /// honest runs.
    ///
    /// The honest limit of this home. A second home of the same condition lives today
    /// inside the orchestration plan machine: there the accuracy range of the gate
    /// evidence is checked by its own comparison. Merging the two
    /// homes is separate work, and it is not done here.
    /// </summary>
    public static bool IsMeasuredFraction(double value)
        // First whether it is measured, by the same single rule, and only then
        // the interval: for "not a number" any comparison is false, so the interval
        // check by itself is not a protection.
        => IsMeasured(value) && value is >= 0.0 and <= 1.0;

    /// <summary>
    /// The short answer "at least one of these numbers is not measured" for doors
    /// that decide the passage by several metrics at once.
    ///
    /// The default fallback here is a refusing one, not a permitting one. A null reference
    /// means "there is nothing to confirm the measurement with", and for a door this is a refusal:
    /// a permitting answer would open the door exactly when there turned out
    /// to be nothing to check, that is, it would repeat the very illness against which
    /// this whole rule stands: a condition that in trouble is unable to give
    /// a refusal. "Could not confirm" never equals "confirmed".
    /// </summary>
    public static bool AnyNotMeasured(params double[]? values)
        // A null reference is an immediate refusal; otherwise each value is checked by the same
        // single rule of being measured.
        => values is null || values.Any(value => !IsMeasured(value));
}
