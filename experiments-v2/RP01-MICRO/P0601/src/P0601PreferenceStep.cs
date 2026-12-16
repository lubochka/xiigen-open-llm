// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// Experiment P06-PRIMARY-01: a narrow experimental copy of the preference training step.
//
// Copied from the native path:
//   C:/Projects/llm_mvp_core/11.DPO/DpoTrainer.cs
//     StepVectorCore            : lines 886..1023 (the order of the step in full);
//     BatchLogProbs             : lines 1087..1092 (the score by the reference);
//     ForwardPolicyBatchLogProbs/ForwardPolicyLogProbs : lines 1094..1111;
//     TargetMask                : lines 1082..1085 (which positions are scored);
//     ObjectiveTerms/ExactObjective/LogOnePlusPositive : lines 1211..1231;
//     VectorSignal              : lines 1240..1247;
//     RequirePairAdmission      : lines 1266..1283;
//     AcquireMutationPermit     : lines 1288..1297;
//     ApplyOptimizer            : lines 1299..1306.
// The product file is not changed by a single byte.
//
// How this file differs from the same kind of copy in experiment P05. Here there is NOT one
// switch between the arms: both A and B go through one and the same code character for character,
// including the native VectorSignal. The only thing in which the arms differ is
// the values of the training vector materialised by the product materialiser
// (see src/B/P0601TeachingVectorFactor.cs). Therefore exactly what the passport assigned
// is checked: whether the present path reads the SIGNS of the vector or only its
// DENSITY.
//
// What is kept without relaxations (the guards and the recipient):
//   1) the permit to change the weights is issued only by the server side of the admission, and it
//      is requested BEFORE the first change of the weights;
//   2) each pair batch goes through the regular check of the exact material
//      DpoExactPairMaterial.CaptureAndValidate; it also takes copies of the mutable
//      tensors before any access to the model;
//   3) each pair must have an admission passport, and neither side may
//      be the output of a paid external model;
//   4) the recipient of the changes is only the number arrays that are explicitly allowed
//      a gradient; the frozen base and the reference are not touched.
//
// What the copy does NOT do: it does not publish a checkpoint by the means of the product
// trainer (the experiment itself does this by a separate saving of the weights) and does not roll back
// the step. These two parts of the native path do not belong to the factor under check and are
// named directly in the report.

namespace ContinuousLearning;

using DPO; // The permit to change the weights and its refusal are taken from here.
using DPO.Models; // The pair batch, the exact material and the admission passport are taken from here.
using TensorCore.Core; // The tensor of the model's output is taken from here.
using TrainingLoop.Optimizers; // The AdamW optimizer and its portable state are taken from here.
using TransformerModel; // The model itself lives here.

/// <summary>The readings of one preference training step of this experiment.</summary>
/// <param name="Step">The number of the update inside the arm.</param>
/// <param name="Loss">The loss on the set BEFORE the optimizer of this same step is applied.</param>
/// <param name="ChosenReward">The reward of the preferred side relative to the reference.</param>
/// <param name="RejectedReward">The reward of the rejected side relative to the reference.</param>
/// <param name="RewardMargin">The reward margin relative to the reference.</param>
/// <param name="ImprovedVersusReferenceShare">The share of pairs with a positive margin relative to the reference.</param>
/// <param name="ObjectiveVersion">The name of the experimental objective: this is NOT a native receipt.</param>
/// <param name="ReferenceForwards">How many forward passes the reference made.</param>
/// <param name="PolicyForwards">How many forward passes the trainable model made.</param>
/// <param name="Backwards">How many backward passes were performed.</param>
/// <param name="OptimizerApplications">How many times the optimizer was applied.</param>
/// <param name="Pairs">The per-row numbers for each pair of this step.</param>
public sealed record P0601StepMetrics(
    int Step,
    float Loss,
    float ChosenReward,
    float RejectedReward,
    float RewardMargin,
    float ImprovedVersusReferenceShare,
    string ObjectiveVersion,
    int ReferenceForwards,
    int PolicyForwards,
    int Backwards,
    int OptimizerApplications,
    IReadOnlyList<P0601PairStepRecord> Pairs);

/// <summary>The numbers of one pair at one step: everything needed for an honest report.</summary>
/// <param name="Prompt">The prompt of the pair.</param>
/// <param name="Chosen">The preferred answer.</param>
/// <param name="Rejected">The rejected answer.</param>
/// <param name="TeachingVector">The materialised values of this pair's training vector.</param>
/// <param name="ActiveSlots">How many cells of the vector are filled: this is the "density".</param>
/// <param name="VectorSignalValue">The multiplier that the native formula derived from this vector.</param>
/// <param name="PairWeight">The weight of the pair before the normalisation.</param>
/// <param name="NormalizedWeight">The weight of the pair after the normalisation over the set.</param>
/// <param name="ScaledWeight">The final strength of the pair's contribution: the normalised weight multiplied by the multiplier of the vector.</param>
/// <param name="ChosenScoredPositions">How many tokens are scored in the preferred side.</param>
/// <param name="RejectedScoredPositions">How many tokens are scored in the rejected side.</param>
/// <param name="PolicyChosenLogP">The score of the preferred side in the trainable model.</param>
/// <param name="PolicyRejectedLogP">The score of the rejected side in the trainable model.</param>
/// <param name="ReferenceChosenLogP">The same in the reference, the preferred side.</param>
/// <param name="ReferenceRejectedLogP">The same in the reference, the rejected side.</param>
/// <param name="Margin">The reward margin of this pair relative to the reference.</param>
/// <param name="Loss">The loss of this pair before the optimizer is applied.</param>
/// <param name="Derivative">The derivative of the loss with respect to the reward margin.</param>
/// <param name="UpstreamChosen">The multiplier from above that went into the backward pass of the preferred side.</param>
/// <param name="UpstreamRejected">The multiplier from above that went into the backward pass of the rejected side.</param>
public sealed record P0601PairStepRecord(
    string Prompt,
    string Chosen,
    string Rejected,
    IReadOnlyList<float> TeachingVector,
    int ActiveSlots,
    float VectorSignalValue,
    float PairWeight,
    float NormalizedWeight,
    float ScaledWeight,
    int ChosenScoredPositions,
    int RejectedScoredPositions,
    float PolicyChosenLogP,
    float PolicyRejectedLogP,
    float ReferenceChosenLogP,
    float ReferenceRejectedLogP,
    float Margin,
    float Loss,
    float Derivative,
    float UpstreamChosen,
    float UpstreamRejected);

/// <summary>
/// The preference training step of one arm of the experiment. It repeats the native order and
/// keeps all the guards; this code does not differ between the arms in anything.
/// </summary>
public sealed class P0601PreferenceStep
{
    // The coefficient of the reward margin. In the native trainer this is the closed
    // constant DpoTrainer.Beta = 0.1f; the passport of the experiment names the same number.
    private const float Beta = 0.1f;

    private readonly LlmModel _policy; // The trainable model of this arm.
    private readonly LlmModel _reference; // The unchanged reference of this arm.
    private readonly AdamW _optimizer; // The same optimizer and the same settings that the native trainer creates.
    private readonly float _learningRate; // The learning rate from the passport.
    private readonly DpoMutationAdmissionCapability _admission; // The permit to change the weights, issued by the server side.

    /// <summary>Creates the step of the arm and checks the permit at once, as the native trainer does.</summary>
    /// <param name="policy">The trainable model of the arm.</param>
    /// <param name="reference">A frozen copy of the saved start.</param>
    /// <param name="admission">The permit to change the weights from the server side of the admission.</param>
    /// <param name="learningRate">The learning rate.</param>
    public P0601PreferenceStep(
        LlmModel policy,
        LlmModel reference,
        DpoMutationAdmissionCapability admission,
        float learningRate)
    {
        ArgumentNullException.ThrowIfNull(policy); // Without a trainable model there is no step.
        ArgumentNullException.ThrowIfNull(reference); // Without the reference the reward margin is undefined.
        ArgumentNullException.ThrowIfNull(admission); // Without the permit the weights must not be changed.
        _policy = policy; // The trainable model is remembered.
        _reference = reference; // The reference is remembered.
        // The same optimizer settings that the native trainer creates:
        // the weight decay DpoTrainer.DefaultWeightDecay, the rest are the AdamW defaults.
        _optimizer = new AdamW(weightDecay: DpoTrainer.DefaultWeightDecay);
        _learningRate = learningRate; // The learning rate is remembered.
        _admission = admission; // The permit is remembered.

        // The native trainer checks the permit right in the constructor, before any
        // change of the files and the weights. The order is the same here.
        using var permit = _admission.AcquireMutationPermit();
    }

    /// <summary>The name of the experimental training objective: it honestly differs from the native receipt.</summary>
    public string ObjectiveVersion => "p0601-experimental-exact-response-sum-softplus-signal-weighted";

    /// <summary>The optimizer settings of this arm as they are.</summary>
    public (float LearningRate, float Beta1, float Beta2, float WeightDecay, float Epsilon) OptimizerSettings
        => (_learningRate, _optimizer.Beta1, _optimizer.Beta2, _optimizer.WeightDecay, _optimizer.Epsilon);

    /// <summary>Gives out the optimizer memory in the portable form, like the native ExportOptimizerState without a recipient.</summary>
    public AdamWPortableState ExportOptimizerState()
    {
        var checkpointEntries = _policy.GetCheckpointParameterEntries(); // The named entries of the checkpoint.
        var bindings = new AdamWParameterBinding[checkpointEntries.Count]; // The bindings "name -> number array".
        for (var index = 0; index < checkpointEntries.Count; index++)
        {
            var entry = checkpointEntries[index]; // One named entry.
            bindings[index] = new AdamWParameterBinding(entry.Key, entry.Parameter); // The binding for the portable state.
        }

        return _optimizer.ExportPortableState(bindings); // The portable optimizer state.
    }

    /// <summary>Carries the saved moments and the step counter over into the optimizer of this arm.</summary>
    public bool TryRestoreOptimizerState(AdamWPortableState? portableState)
    {
        if (portableState is null) return false; // An empty state is not restored silently.
        var checkpointEntries = _policy.GetCheckpointParameterEntries(); // The same named entries.
        var bindings = new AdamWParameterBinding[checkpointEntries.Count]; // The same bindings.
        for (var index = 0; index < checkpointEntries.Count; index++)
        {
            var entry = checkpointEntries[index]; // One named entry.
            bindings[index] = new AdamWParameterBinding(entry.Key, entry.Parameter); // The binding for the transfer.
        }

        return _optimizer.TryImportPortableState(bindings, portableState); // The refusal is returned honestly, without a silent substitution.
    }

    /// <summary>
    /// One weight update over the whole set of pairs. The order repeats the native
    /// StepVectorCore: the check of the batches -> the permit -> the score by the reference ->
    /// the score by the trainable model -> the margin -> the backward passes -> one optimizer
    /// step for the whole set.
    /// </summary>
    /// <param name="batches">The ready batches of pairs from the product materialiser.</param>
    /// <param name="step">The number of the update inside the arm.</param>
    public P0601StepMetrics Step(IReadOnlyList<DpoVectorBatch> batches, int step)
    {
        ArgumentNullException.ThrowIfNull(batches); // Without a set there is no step.
        if (batches.Count == 0)
            throw new ArgumentException("P0601_STEP_REQUIRES_AT_LEAST_ONE_PAIR", nameof(batches)); // An empty input teaches nothing.

        // GUARD 1. Each batch goes through the regular check of the exact material and
        // takes copies of the mutable tensors BEFORE any access to the model.
        var captured = batches.Select(vectorBatch =>
        {
            ArgumentNullException.ThrowIfNull(vectorBatch); // An empty batch is not allowed.
            ArgumentNullException.ThrowIfNull(vectorBatch.TeachingVector); // The training vector must be passed.
            var batch = DpoExactPairMaterial.CaptureAndValidate(
                vectorBatch.Batch,
                Math.Min(_policy.Config.VocabSize, _reference.Config.VocabSize), // The same vocabulary bound as in the product.
                Math.Min(_policy.Config.ContextLen, _reference.Config.ContextLen)); // The same window bound as in the product.
            return new DpoVectorBatch(batch, vectorBatch.TeachingVector.ToArray(), vectorBatch.Weight); // The checked copy of the batch.
        }).ToArray();

        // GUARD 2. Each pair must have an admission passport, and neither side
        // may be the output of a paid external model.
        foreach (var vectorBatch in captured) RequirePairAdmission(vectorBatch.Batch);

        // GUARD 3. The live server permit is taken before the first change of the weights.
        using var permit = _admission.AcquireMutationPermit();

        float lossSum = 0f; // The accumulated loss of the set.
        float chosenRewardSum = 0f; // The accumulated reward of the preferred sides.
        float rejectedRewardSum = 0f; // The accumulated reward of the rejected sides.
        float marginSum = 0f; // The accumulated reward margin.
        float improvedSum = 0f; // The accumulated share of pairs with a positive margin relative to the reference.
        var referenceForwards = 0; // The counter of the reference's forward passes.
        var policyForwards = 0; // The counter of the trainable model's forward passes.
        var backwards = 0; // The counter of backward passes.
        var pairRecords = new List<P0601PairStepRecord>(captured.Length); // The per-row numbers of the pairs.

        // The weight of each already admitted pair is bounded from below and normalized over
        // the set, exactly as in the native step.
        var totalWeight = Math.Max(1e-6f, captured.Sum(batch => Math.Max(0.01f, batch.Weight)));

        foreach (var vectorBatch in captured)
        {
            var batch = vectorBatch.Batch; // The pair batch itself.
            var vectorWeight = Math.Max(0.01f, vectorBatch.Weight) / totalWeight; // The normalised weight of the pair.
            var vectorSignal = NativeVectorSignal(vectorBatch.TeachingVector); // The same multiplier of the training vector as in the product.
            var scaledWeight = vectorWeight * vectorSignal; // The final strength of the pair's contribution.

            // The reference scores both sides without a derivative graph.
            var refChosen = Score(_reference, batch, chosen: true, training: false); // The score of the preferred side by the reference.
            referenceForwards++; // One forward pass of the reference took place.
            var refRejected = Score(_reference, batch, chosen: false, training: false); // The score of the rejected side by the reference.
            referenceForwards++; // One more forward pass of the reference.

            // The trainable model builds separate graphs for both sides.
            var polChosenLogits = _policy.Forward(ChosenOrRejectedIds(batch, chosen: true), training: true); // The forward pass of the preferred side.
            policyForwards++; // One forward pass of the trainable model.
            var polChosen = P0601ResponseLogProbs.Reduce(
                polChosenLogits, ChosenOrRejectedIds(batch, chosen: true), TargetMask(batch, chosen: true)); // The native score.
            var polRejectedLogits = _policy.Forward(ChosenOrRejectedIds(batch, chosen: false), training: true); // The forward pass of the rejected side.
            policyForwards++; // One more forward pass of the trainable model.
            var polRejected = P0601ResponseLogProbs.Reduce(
                polRejectedLogits, ChosenOrRejectedIds(batch, chosen: false), TargetMask(batch, chosen: false)); // The native score.

            float chosenReward = Beta * (polChosen.Value - refChosen.Value); // The reward of the preferred side.
            float rejectedReward = Beta * (polRejected.Value - refRejected.Value); // The reward of the rejected side.
            float margin = chosenReward - rejectedReward; // The reward margin relative to the reference.
            var objective = ExactObjective(margin); // The same training objective as in the product's exact material.
            float loss = objective.Loss; // The loss of this pair before the update.
            float gradMargin = objective.Derivative * scaledWeight; // The derivative of the loss with respect to the margin, with the pair's weight taken into account.
            float upstreamChosen = gradMargin * Beta; // The multiplier from above for the preferred side.
            float upstreamRejected = -gradMargin * Beta; // The multiplier from above for the rejected side.

            // The opposite signs strengthen the preferred side and weaken
            // the rejected one relative to the unchanged reference.
            P0601ResponseLogProbs.Backward(
                polChosenLogits, ChosenOrRejectedIds(batch, chosen: true), TargetMask(batch, chosen: true),
                upstreamChosen); // The backward pass of the preferred side.
            backwards++; // One backward pass took place.
            P0601ResponseLogProbs.Backward(
                polRejectedLogits, ChosenOrRejectedIds(batch, chosen: false), TargetMask(batch, chosen: false),
                upstreamRejected); // The backward pass of the rejected side.
            backwards++; // One more backward pass.

            // All the pairs accumulate their contribution into one shared optimizer step.
            lossSum += loss * scaledWeight; // The exact material is weighted by the full strength of the contribution, as in the product.
            chosenRewardSum += chosenReward * vectorWeight; // The contribution to the reward of the preferred sides.
            rejectedRewardSum += rejectedReward * vectorWeight; // The contribution to the reward of the rejected sides.
            marginSum += margin * vectorWeight; // The contribution to the reward margin.
            improvedSum += (margin > 0 ? 1f : 0f) * vectorWeight; // The contribution to the share of pairs that improved relative to the reference.

            var material = batch.ExactMaterial!; // The exact pair material: the texts and the lengths.
            pairRecords.Add(new P0601PairStepRecord(
                material.Prompt, // The prompt of the pair.
                material.Chosen, // The preferred answer.
                material.Rejected, // The rejected answer.
                vectorBatch.TeachingVector.ToArray(), // The materialised values of the training vector.
                CountActiveSlots(vectorBatch.TeachingVector), // The density of the vector: how many cells are filled.
                vectorSignal, // The multiplier derived by the native formula from this vector.
                vectorBatch.Weight, // The weight of the pair before the normalisation.
                vectorWeight, // The weight of the pair after the normalisation.
                scaledWeight, // The final strength of the pair's contribution.
                polChosen.ScoredPositions, // How many tokens are scored in the preferred side.
                polRejected.ScoredPositions, // How many tokens are scored in the rejected side.
                polChosen.Value, // The score of the preferred side in the trainable model.
                polRejected.Value, // The score of the rejected side in the trainable model.
                refChosen.Value, // The same in the reference.
                refRejected.Value, // The same in the reference.
                margin, // The reward margin of the pair.
                loss, // The loss of the pair.
                objective.Derivative, // The derivative of the loss with respect to the margin.
                upstreamChosen, // The multiplier from above of the preferred side.
                upstreamRejected)); // The multiplier from above of the rejected side.
        }

        // GUARD 4. The optimizer sees only the number arrays that are explicitly allowed
        // a gradient: the frozen base and the reference stay untouched.
        _optimizer.Step(_policy.Parameters().Where(parameter => parameter.Value.RequiresGrad), lr: _learningRate);
        _policy.ZeroGrad(); // The accumulated derivatives are removed, as in the native step.

        return new P0601StepMetrics(
            step, // The number of the update.
            lossSum, // The loss of the set BEFORE the optimizer of this same step is applied.
            chosenRewardSum, // The reward of the preferred sides.
            rejectedRewardSum, // The reward of the rejected sides.
            marginSum, // The reward margin.
            improvedSum, // The share of pairs with a positive margin relative to the reference.
            ObjectiveVersion, // The name of the experimental objective.
            referenceForwards, // The actual forward passes of the reference.
            policyForwards, // The actual forward passes of the trainable model.
            backwards, // The actual backward passes.
            1, // The optimizer is applied exactly once for the whole set.
            pairRecords); // The per-row numbers of the pairs.
    }

    /// <summary>The score of one side of a pair: one forward pass of the model and the native reduction.</summary>
    private static P0601LogProbOutcome Score(LlmModel model, DpoBatch batch, bool chosen, bool training)
    {
        var ids = ChosenOrRejectedIds(batch, chosen); // The token numbers of the needed side.
        var logits = model.Forward(ids, training); // The forward pass of the model.
        return P0601ResponseLogProbs.Reduce(logits, ids, TargetMask(batch, chosen)); // The native score of the answer.
    }

    /// <summary>The token numbers of the chosen side of the pair.</summary>
    private static Tensor ChosenOrRejectedIds(DpoBatch batch, bool chosen)
        => chosen ? batch.ChosenIds : batch.RejectedIds;

    /// <summary>
    /// Which positions are scored. It repeats the native TargetMask: for the exact
    /// material this is the answer mask, for the outdated one the mask of the whole sequence.
    /// The experiment works only on the exact material.
    /// </summary>
    private static Tensor TargetMask(DpoBatch batch, bool chosen)
        => batch.MaterialVersion == DpoExactPairMaterial.Version
            ? (chosen ? batch.ChosenResponseMask! : batch.RejectedResponseMask!) // Only the tokens of the answer.
            : (chosen ? batch.ChosenMask : batch.RejectedMask); // The whole sequence in the outdated material.

    /// <summary>
    /// The same multiplier of the training vector that the native step computes
    /// (11.DPO/DpoTrainer.cs::VectorSignal, lines 1240..1247). The formula is open
    /// to the outside only so that the experiment can write its value into the readings;
    /// the formula itself is not changed by a single character and is the same in both arms.
    /// </summary>
    public static float NativeVectorSignal(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0) return 1f; // An empty vector strengthens nothing.
        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f); // How many cells of the vector are filled.
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f); // The same bound of the strengthening as in the product.
    }

    /// <summary>The density of the vector: how many cells the native formula counts as filled.</summary>
    public static int CountActiveSlots(IReadOnlyList<float> vector)
        => vector.Count(value => MathF.Abs(value) > 1e-6f); // The same threshold as in the native formula.

    /// <summary>The pair's admission passport must exist and must not contain a paid external side.</summary>
    private static void RequirePairAdmission(DpoBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch); // An empty batch is not allowed.
        var admission = batch.Admission; // The pair's admission passport.
        if (admission is null)
            throw new DpoMutationAdmissionException(
                "A DPO pair admission passport is required before trainer mutation.",
                DpoTrainerPairAdmission.MissingErrorCode); // The same refusal as in the product.

        if (admission.HasPaidExternalModelSide)
            throw new DpoMutationAdmissionException(
                "A paid external model output cannot be a DPO trainer pair side.",
                DpoTrainerPairAdmission.PaidExternalModelSideErrorCode); // The same refusal as in the product.
    }

    /// <summary>The same training objective of the exact material as in the native trainer.</summary>
    public static (float Loss, float Derivative) ExactObjective(float margin)
    {
        var tail = MathF.Exp(-MathF.Abs(margin)); // The stable tail of the softplus.
        var loss = MathF.Max(0f, -margin) + LogOnePlusPositive(tail); // The softplus loss.
        var derivative = margin >= 0f ? -tail / (1f + tail) : -1f / (1f + tail); // The derivative without a loss of precision at large margins.
        return (loss, derivative); // The loss and the derivative with respect to the margin.
    }

    /// <summary>The same stable logarithm of one plus a non-negative number as in the product.</summary>
    private static float LogOnePlusPositive(float z)
    {
        var sum = 1d + z; // The addition in double precision compensates the rounding.
        return sum == 1d ? z : (float)(Math.Log(sum) * (z / (sum - 1d))); // When z is lost, the logarithm is rounded to z itself.
    }
}
