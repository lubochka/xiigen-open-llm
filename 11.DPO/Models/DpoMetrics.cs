// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Text.Json.Serialization;

namespace DPO.Models;

/// <summary>
/// A receipt for one preference-training step. It contains only values
/// that the trainer actually computed on the processed set of pairs. No field
/// in this record is the fraction of correct answers the model gives
/// to an ordinary consumer: answer correctness is measured by a separate readout
/// panel, not by this receipt.
/// </summary>
public record DpoMetrics
{
    /// <summary>The training-step number attached to this receipt.</summary>
    public int    Step          { get; init; }

    /// <summary>The step objective value; for exact pairs, this is softplus(-margin).</summary>
    public float  Loss          { get; init; }

    /// <summary>Beta multiplied by the difference between the policy and frozen-reference log probabilities of the preferred side.</summary>
    public float  ChosenReward  { get; init; }

    /// <summary>Beta multiplied by the same difference for the rejected side.</summary>
    public float  RejectedReward { get; init; }

    /// <summary>
    /// Reward margin: <see cref="ChosenReward"/> minus <see cref="RejectedReward"/>.
    /// This is a policy shift relative to the reference, not a gradient norm or update
    /// magnitude: calling it a gradient norm or strength without separately measuring
    /// that quantity is prohibited.
    /// </summary>
    public float  RewardMargin  { get; init; }

    /// <summary>
    /// The historical field name, retained for compatibility with receipts already written.
    /// Stores the fraction of processed pairs whose <see cref="RewardMargin"/> is strictly greater than
    /// zero, that is, pairs where the policy shifted toward the preferred answer
    /// MORE THAN the unchanged reference. In the single-step, grouped-step, and
    /// evaluation paths, this is an ordinary mean over the set's pairs; in the vector path, it is a mean
    /// weighted by pair weights normalized to sum to one. In the vector path, each
    /// pair's weight is additionally floored at 0.01 in both the numerator and the
    /// normalization denominator, so a zero-weight pair contributes not zero
    /// but 0.01 divided by the sum of the set's floored weights.
    /// This quantity does NOT equal the fraction of pairs for which the policy itself assigns
    /// a higher log probability to the preferred side than the rejected side, and does NOT equal the fraction
    /// of correct answers for an ordinary consumer. The explicit name for the same quantity is
    /// <see cref="ReferenceRelativeImprovementRate"/>.
    /// </summary>
    public float  Accuracy      { get; init; }

    /// <summary>
    /// An explicitly named view of the same quantity stored in the historical field
    /// <see cref="Accuracy"/>: the fraction of pairs with a positive reward margin
    /// relative to the frozen reference. The field was added so receipt readers
    /// can see the number's meaning in its name and do not mistake it for answer correctness.
    /// The value deliberately matches <see cref="Accuracy"/>: this renames
    /// the label; it is not a new measurement or a training improvement.
    /// The field is deliberately excluded from the receipt itself: the current compatibility guard
    /// requires a stored receipt to be read and written back with identical
    /// bytes. The explicit name is intended for code consumers and report writers,
    /// who must display it instead of the historical name.
    /// </summary>
    [JsonIgnore]
    public float ReferenceRelativeImprovementRate => Accuracy;

    /// <summary>The objective version name when the pair has passed exact-material admission.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ObjectiveVersion { get; init; }

    /// <summary>
    /// The same step objective, accumulated WITHOUT the training-vector density
    /// factor: each row's contribution is multiplied only by its normalized weight.
    ///
    /// Why this field is needed. In the vector path, <see cref="Loss"/> is multiplied
    /// by training-vector density, and only on the exact-pair branch. Meanwhile,
    /// <see cref="ChosenReward"/>, <see cref="RejectedReward"/>,
    /// <see cref="RewardMargin"/> and <see cref="Accuracy"/> accumulate using only
    /// the normalized weight. Thus loss is scaled differently from every
    /// quantity printed alongside it, and from the same loss on the adjacent
    /// path. The training-stop guard compares loss with a FIXED
    /// threshold, so the threshold ended up depending on vector density — a property
    /// of the data, not training progress.
    ///
    /// How this quantity is accumulated, and why. Row by row, BEFORE
    /// each row is individually scaled: the sum of each row's loss
    /// multiplied by its normalized weight. It CANNOT be obtained by dividing the total weighted
    /// loss by average density: with different densities in one
    /// batch, that division yields a different number. The counterexample recorded in the repair
    /// contract uses row weights of one half, densities of one and two, and losses of two tenths and
    /// eight tenths: these yield a weighted loss of nine tenths, the correct
    /// unscaled loss of one half, and, on division by average density, six
    /// tenths.
    ///
    /// Null versus zero. Null means "not computed," for example in a
    /// receipt written before this field existed. Zero means "computed and
    /// equal to zero." These are different and must not be conflated: zero in place of
    /// an unknown is read as a measured fact.
    ///
    /// The field is optional and omitted when absent, using the same
    /// approach as <see cref="ObjectiveVersion"/>. Thus receipts already written
    /// are read and written back with identical bytes, preserving the current
    /// compatibility guard. The existing <see cref="Loss"/> field
    /// changes neither name nor value: this is an addition alongside it, not a replacement.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? UnscaledLoss { get; init; }

    /// <summary>
    /// Whether a weight update was applied on this step.
    ///
    /// Why this field is needed. The vector path now has a case where the pair set has been read,
    /// admitted, and found valid, but none of its pairs requests inclusion: every raw pair weight is
    /// exactly zero. Such a set teaches nothing, the weight updater is not called, the
    /// checkpoint name is not reserved, and no completed-step receipt is published. Without
    /// a separate field, this case would be indistinguishable from an ordinary step where all accumulated
    /// values happened to be zero, which is a different situation that receipt readers must
    /// distinguish.
    ///
    /// Null versus false. Null means "not stated": this is how all other
    /// step paths and all receipts written before this field existed appear. False means
    /// "no update occurred," and exactly one case sets it: an empty active set in the
    /// vector path. This field is never set to true: the ordinary path leaves
    /// it null so receipts already written and receipts for ordinary steps can be read and
    /// written back with identical bytes.
    ///
    /// What this field does NOT mean. It says nothing about training quality, answer
    /// correctness, or update magnitude. It answers exactly one question: did a weight-changing
    /// step occur at all?
    ///
    /// The field is optional and omitted when absent, using the same approach as
    /// <see cref="ObjectiveVersion"/> and <see cref="UnscaledLoss"/>. Existing fields
    /// change neither name nor value: this is an addition alongside them, not a replacement.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? UpdateApplied { get; init; }
}
