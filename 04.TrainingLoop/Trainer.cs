// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using DatasetPipeline;
using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using TrainingLoop.Schedulers;
using TransformerModel;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("LlmFromScratch.Tests")]

namespace TrainingLoop;

public enum TrainerRunState
{
    NotStarted,
    Running,
    Completed,
    Cancelled,
    Faulted,
}

// Junction of the transfers FIX-MS and FIX-LFT, cards 23-sft-response-mask.md and
// 55-frozen-linear-transpose-cache.md. Which shifted targets one step of the series
// is allowed to penalise.
//
// This is the carrier of a CHOICE for the series owner, not a second source that assigns
// the mode. The typed lesson mode belongs to the session composition
// (`ContinuousLearning.SupervisedTargetMode`), which lives in a project that
// references this one and is not visible from here at all; therefore the series owner carries
// the already made choice as its own value with the same two names. This value cannot choose
// the training objective: it is filled in by the caller that brought
// the ready lesson material.
public enum SupervisedStepTargetMode
{
    // The former training objective: all shifted targets of the lesson are penalised. Zero stands
    // here deliberately: an unfilled carrier means exactly the former mode, not
    // training on the answer only.
    AllTargets = 0,

    // Only the shifted targets of the answer, listed by the step mask, are penalised.
    ResponseTargets = 1,
}

// FIX-LFT transfer, plan 55-frozen-linear-transpose-cache.md, from experiment
// FTR01. One supervised step of a batch: the token sequence to learn and how
// heavily it counts. Carried as its own read-only value so the whole series is
// fixed before the model is taken into exclusive ownership.
//
// Note on the junction with card 23: the chosen target material, that is, the step mode
// and its mask, was added to the tokens and the weight. Both are ADDITIONAL init
// properties, so the earlier calls with two values compile as
// before and mean exactly the former "all targets" mode.
public readonly record struct SupervisedTokenStep(IReadOnlyList<int> TokenIds, float Weight)
{
    /// <summary>
    /// Which shifted targets of this step may be penalised: all targets at once or
    /// only the answer targets listed in <see cref="ResponseTargetMask"/>.
    /// </summary>
    /// <remarks>
    /// The same technique that is already adopted for the session request
    /// (`14.ContinuousLearning/Training/IncrementalTrainingSession.cs`, property
    /// `SupervisedTargetMode`): the mode is declared as an ADDITIONAL init
    /// property, not as one more positional value of the record. This is exactly what
    /// preserves the existing callers: the positional signature of two values does not
    /// change its shape, and an unfilled property means the former training
    /// objective. The default value <see cref="SupervisedStepTargetMode.AllTargets"/>
    /// is the zero of its enumeration, so even a zeroed record means
    /// the former mode, not training on the answer only.
    /// </remarks>
    // An unfilled property means the former training objective, not training on the answer only.
    public SupervisedStepTargetMode TargetMode { get; init; }
        = SupervisedStepTargetMode.AllTargets;

    /// <summary>
    /// The mask of this step: one value per shifted target of the lesson,
    /// 1 for an answer position and 0 for a prompt position.
    /// </summary>
    /// <remarks>
    /// The mask is needed and meaningful only with
    /// <see cref="SupervisedStepTargetMode.ResponseTargets"/>: it is itself the training
    /// objective of such a step. In the former "all targets" mode there is no mask, and
    /// the series owner refuses contradictory material before any work.
    /// </remarks>
    // An absent mask is the normal state of the former mode, not a missing value.
    public IReadOnlyList<float>? ResponseTargetMask { get; init; }
}

// Main pretraining loop:
//   1. Acquire a batch
//   2. Forward -> cross-entropy loss
//   3. Backward -> gradients
//   4. Clip gradients
//   5. Optimizer step
//   6. Clear gradients
//
// The pretraining run is one-shot. Supervised incremental steps keep their own
// scheduler counter and do not consume or advance the pretraining lifecycle.
public class Trainer
{
    private readonly TrainingConfig _cfg;
    private readonly CosineWithWarmup _scheduler;
    private int _supervisedStep;
    private int _completedSteps;
    private int _runState = (int)TrainerRunState.NotStarted;

    public TrainerRunState RunState
        => (TrainerRunState)Volatile.Read(ref _runState);

    public int CompletedSteps
        => Volatile.Read(ref _completedSteps);

    // Admission reads the same next-step rate that both supervised methods use.
    // Only the first warmup step substitutes step 1; the session counter is not restored.
    public float NextSupervisedLearningRate
        => _scheduler.GetLr(_supervisedStep == 0 && _cfg.WarmupSteps > 0 ? 1 : _supervisedStep);

    // Expose the actual clipping limit without introducing another configuration source.
    public float SupervisedGradientClipNorm => _cfg.GradClipNorm;

    public Trainer(TrainingConfig cfg)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        _cfg = cfg;
        _scheduler = new CosineWithWarmup(
            cfg.WarmupSteps,
            cfg.TotalSteps,
            cfg.MaxLr,
            cfg.MinLr);
    }

    /// <summary>
    /// Runs exactly one weighted, supervised next-token training step over one
    /// token sequence. The caller controls which parameters are trainable via
    /// <see cref="Tensor.RequiresGrad"/>; frozen parameters are never passed to
    /// clipping, the optimizer, or gradient clearing.
    /// </summary>
    public float TrainSupervisedNextTokenStep(
        LlmModel model,
        AdamW optimizer,
        IReadOnlyList<int> tokenIds,
        float weight)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(optimizer);
        ArgumentNullException.ThrowIfNull(tokenIds);

        if (tokenIds.Count < 2 || tokenIds.Count > model.Config.ContextLen + 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tokenIds),
                $"Token sequence length must be between 2 and {model.Config.ContextLen + 1}.");
        }

        if (!float.IsFinite(weight) || weight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be finite and positive.");
        if (!float.IsFinite(SupervisedGradientClipNorm) || SupervisedGradientClipNorm <= 0f)
        {
            throw new InvalidOperationException(
                "Gradient clipping norm must be finite and positive.");
        }

        for (var index = 0; index < tokenIds.Count; index++)
        {
            if (tokenIds[index] < 0 || tokenIds[index] >= model.Config.VocabSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tokenIds),
                    $"Token id at index {index} is outside the model vocabulary.");
            }
        }

        var sequenceLength = tokenIds.Count - 1;
        var inputs = new int[sequenceLength];
        var targets = new int[sequenceLength];
        for (var index = 0; index < sequenceLength; index++)
        {
            inputs[index] = tokenIds[index];
            targets[index] = tokenIds[index + 1];
        }

        var trainableParameters = model.Parameters()
            .Where(parameter => parameter.Value.RequiresGrad)
            .ToArray();
        if (trainableParameters.Length == 0)
            throw new InvalidOperationException("No trainable parameters are available.");

        // Warmup makes the schedule return exactly zero on the very first
        // supervised step, and a zero rate is a refusal below. Only that one
        // step reads the rate of step 1 instead; every later step keeps its own
        // product rate, so the schedule as a whole is not shifted.
        // The rate is read before any model call: an unusable rate must cost
        // zero forward passes, zero backward passes and zero optimizer steps.
        var learningRate = NextSupervisedLearningRate;
        if (!float.IsFinite(learningRate) || learningRate <= 0f)
        {
            // The gradient-clearing contract of the old refusal is preserved,
            // but no weight, moment, counter or random state has moved yet.
            ClearGradients(trainableParameters);
            throw new InvalidOperationException("Training learning rate must be finite and positive.");
        }

        var logits = model.Forward(ToTensor(inputs, batch: 1, sequenceLength), training: true);
        var loss = CrossEntropyLoss(logits, targets) * weight;
        if (!float.IsFinite(loss))
        {
            ClearGradients(trainableParameters);
            throw new InvalidOperationException("Supervised next-token loss is not finite.");
        }

        BackwardLoss(logits, targets, weight / sequenceLength);
        TensorOps.ClipGradNorm(trainableParameters, SupervisedGradientClipNorm);

        optimizer.Step(trainableParameters, learningRate);
        if (trainableParameters.Any(
                parameter => parameter.Value.Data.Any(value => !float.IsFinite(value))))
        {
            ClearGradients(trainableParameters);
            throw new InvalidOperationException(
                "Supervised next-token training produced a non-finite parameter.");
        }

        ClearGradients(trainableParameters);
        _supervisedStep++;

        return loss;
    }

    /// <summary>
    /// Runs exactly one weighted, supervised next-token training step over one
    /// token sequence, counting only the shifted targets the caller marks with
    /// weight 1. Every other rule of
    /// <see cref="TrainSupervisedNextTokenStep"/> is kept unchanged: the same
    /// guards, the same learning-rate refusal, the same clipping, the same
    /// finite checks, the same gradient clearing and the same supervised
    /// schedule counter.
    /// </summary>
    /// <remarks>
    /// FIX-MS transfer, plan 23-sft-response-mask.md, from experiment MS01.
    /// SFT (Supervised Fine-Tuning, supervised training on prepared answers) is
    /// handed one carrier that holds the task and the answer behind it. Only the
    /// answer is worth learning: the task already arrives on the input side, so
    /// penalising its targets spends the step on reproducing the question.
    /// <paramref name="targetMask"/> states which shifted targets are penalised:
    /// 1 for an answer position, 0 for a task position. The denominator stays the
    /// shifted target count T-1, exactly as in the unmasked step, so the mask
    /// changes which positions are penalised and not the scale of the step;
    /// dividing by the number of ones instead would be a different factor and is
    /// not what this transfer carries. A zero row loses its own direct loss
    /// gradient, which is not the same as having no gradient at all: the task
    /// prefix stays in the graph at full length and keeps feeding attention, so
    /// it can still receive a signal through the answer positions.
    /// The default supervised mode does not change. Every existing caller keeps
    /// calling <see cref="TrainSupervisedNextTokenStep"/> and keeps training all
    /// shifted targets; this method is reached only by a caller that supplies a
    /// mask explicitly, and it is a separate method rather than an optional
    /// argument so that no existing call can pick up the masked objective by
    /// default. Failures are reported the same way as in the unmasked sibling,
    /// which this method mirrors guard for guard.
    /// </remarks>
    public float TrainSupervisedNextTokenStepMasked(
        LlmModel model,
        AdamW optimizer,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<float> targetMask)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(optimizer);
        ArgumentNullException.ThrowIfNull(tokenIds);
        // The mask is part of the objective, so a missing mask is refused here
        // rather than silently treated as "train everything".
        ArgumentNullException.ThrowIfNull(targetMask);

        if (tokenIds.Count < 2 || tokenIds.Count > model.Config.ContextLen + 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tokenIds),
                $"Token sequence length must be between 2 and {model.Config.ContextLen + 1}.");
        }

        if (!float.IsFinite(weight) || weight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be finite and positive.");
        if (!float.IsFinite(SupervisedGradientClipNorm) || SupervisedGradientClipNorm <= 0f)
        {
            throw new InvalidOperationException(
                "Gradient clipping norm must be finite and positive.");
        }

        for (var index = 0; index < tokenIds.Count; index++)
        {
            if (tokenIds[index] < 0 || tokenIds[index] >= model.Config.VocabSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tokenIds),
                    $"Token id at index {index} is outside the model vocabulary.");
            }
        }

        var sequenceLength = tokenIds.Count - 1;
        // One mask value per shifted target: a shorter or longer mask would not
        // describe this sequence, so it is refused before any model call.
        if (targetMask.Count != sequenceLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetMask),
                "Target mask length must equal the shifted target count.");
        }

        // The mask is a selection, not a second weight: only exactly 0 and
        // exactly 1 are accepted, which also refuses a non-finite value, because
        // neither NaN nor an infinity equals 0 or 1.
        var maskedTargetCount = 0;
        for (var index = 0; index < sequenceLength; index++)
        {
            var maskValue = targetMask[index];
            if (maskValue != 0f && maskValue != 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(targetMask),
                    "Target mask values must be exactly 0 or 1.");
            }

            // Counted as an integer: this is the number of penalised positions,
            // reported in the refusal below and never used as the denominator.
            if (maskValue == 1f)
                maskedTargetCount++;
        }

        // An all-zero mask would ask for a step that penalises nothing, so it
        // costs zero forward passes, zero backward passes and zero updates.
        if (maskedTargetCount == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetMask),
                "At least one shifted target must carry weight 1.");
        }

        var inputs = new int[sequenceLength];
        var targets = new int[sequenceLength];
        for (var index = 0; index < sequenceLength; index++)
        {
            inputs[index] = tokenIds[index];
            targets[index] = tokenIds[index + 1];
        }

        var trainableParameters = model.Parameters()
            .Where(parameter => parameter.Value.RequiresGrad)
            .ToArray();
        if (trainableParameters.Length == 0)
            throw new InvalidOperationException("No trainable parameters are available.");

        // The same first-step warmup rule as the unmasked step, reading the same
        // supervised counter: the masked path is one more supervised step of the
        // same session, not a schedule of its own.
        // The rate is read before any model call here too, so an unusable rate
        // costs zero forward passes, zero backward passes and zero updates.
        var learningRate = NextSupervisedLearningRate;
        if (!float.IsFinite(learningRate) || learningRate <= 0f)
        {
            // The gradient-clearing contract of the unmasked refusal is kept,
            // and no weight, moment, counter or random state has moved yet.
            ClearGradients(trainableParameters);
            throw new InvalidOperationException("Training learning rate must be finite and positive.");
        }

        // The full sequence is sent forward: the mask selects what is penalised,
        // it never shortens the window, the prompt attention or the positions.
        var logits = model.Forward(ToTensor(inputs, batch: 1, sequenceLength), training: true);
        var loss = MaskedCrossEntropyLoss(logits, targets, targetMask) * weight;
        if (!float.IsFinite(loss))
        {
            ClearGradients(trainableParameters);
            throw new InvalidOperationException("Supervised next-token loss is not finite.");
        }

        // The same scale as the unmasked step, weight divided by the shifted
        // target count; the per-position mask is applied inside, so a selected
        // row gets exactly the unmasked row gradient and an unselected row zero.
        MaskedBackwardLoss(logits, targets, weight / sequenceLength, targetMask);
        TensorOps.ClipGradNorm(trainableParameters, SupervisedGradientClipNorm);

        optimizer.Step(trainableParameters, learningRate);
        if (trainableParameters.Any(
                parameter => parameter.Value.Data.Any(value => !float.IsFinite(value))))
        {
            ClearGradients(trainableParameters);
            throw new InvalidOperationException(
                "Supervised next-token training produced a non-finite parameter.");
        }

        ClearGradients(trainableParameters);
        _supervisedStep++;

        return loss;
    }

    /// <summary>
    /// Runs a fixed series of weighted, supervised next-token training steps while
    /// holding the model exclusively, and returns one loss per step in the order
    /// the caller gave them. Each step goes to the ready step its own target
    /// material names: the unmasked step for
    /// <see cref="SupervisedStepTargetMode.AllTargets"/> and the masked step with
    /// that step's own mask for
    /// <see cref="SupervisedStepTargetMode.ResponseTargets"/>. The series stops
    /// early on the boundaries described below, and every one of them leaves this
    /// method by THROWING, never by returning a short array: a requested
    /// cancellation, a refused per-step mutation permit, and a step that refuses
    /// itself — a non-finite loss among them, because both ready single steps
    /// throw on a non-finite loss before they ever return a number.
    /// </summary>
    /// <remarks>
    /// Correction of a wrong description, 23 November 2026. The earlier text of this
    /// description promised that on a non-finite loss the method WOULD RETURN the array of collected
    /// losses with this non-finite number last. There is no such return and there cannot
    /// be one: both existing single steps refuse by throwing before the number is returned
    /// (the refusal of the ordinary existing step in this file, lines 203-207; the refusal
    /// of the masked existing step, lines 372-376). Only the TEXT of the description was
    /// corrected; an unreachable finiteness-check branch was not added here to agree with
    /// the earlier promise: an unreachable branch is considered a defect
    /// in this project.
    /// </remarks>
    /// <remarks>
    /// FIX-LFT transfer, plan 55-frozen-linear-transpose-cache.md, from experiment
    /// FTR01. Each step is the same single step as before; the only difference is
    /// that the whole series runs inside one frozen-base scope of the model, so a
    /// base matrix that nothing trains is transposed once for the series instead of
    /// once per pass. Exclusive ownership of the model and its base for the whole
    /// call is what makes that reuse correct, and it is the price of this method:
    /// a caller that cannot promise it keeps using
    /// <see cref="TrainSupervisedNextTokenStep"/>, which is unchanged and caches
    /// nothing. Raw writes into a base matrix through the public tensor data
    /// between the steps of a series are outside this contract, including writes
    /// made one after another on this same thread.
    /// </remarks>
    /// <remarks>
    /// Note on the junction with card 23-sft-response-mask.md. The series no longer uses
    /// one mode for the whole series: it routes EACH step to the corresponding already
    /// existing step inside ONE freeze scope. An ordinary step goes to
    /// <see cref="TrainSupervisedNextTokenStep"/>, a step assigned "answer only" goes
    /// to <see cref="TrainSupervisedNextTokenStepMasked"/> with its own mask. The scope
    /// itself does not choose the training objective and knows nothing about modes: the choice
    /// is brought by the caller in the step material, and the scope only keeps the reuse of
    /// the transposed frozen base across the whole series.
    ///
    /// Unusable target material is rejected BEFORE the scope opens, together with the earlier
    /// checks of the series, so a step with unusable target material in the middle of the series
    /// costs zero passes and zero updates, including zero updates for
    /// the steps that stood before it. This promise concerns only the target
    /// material: the token count of the lesson, whether a token is in the model vocabulary and the
    /// step weight are still checked INSIDE the step itself, that is, already inside the scope,
    /// exactly as before this work, so a series of three lessons whose third lesson
    /// has a token outside the vocabulary will update the first two steps and only then refuse.
    /// Decision on an unusable mask: a step assigned "answer only" with
    /// a mask that is absent, empty, of mismatched length, non-integer or entirely
    /// zero is refused in the established way of this file:
    /// <see cref="ArgumentException"/> with the series parameter name and the step number.
    /// There is no silent fallback to training all targets for any unusable
    /// material, including an unknown mode value: it is exactly such a silent
    /// fallback that would have learned the prompt instead of the answer.
    /// </remarks>
    /// <remarks>
    /// Note on the two boundaries of the ordinary training loop when moving to the series
    /// (card 55-frozen-linear-transpose-cache.md, the requirement to preserve
    /// the cancellation checks and the refusal on a non-finite loss). Both boundaries are preserved,
    /// but they are held by different places, and exactly which ones is stated below.
    ///
    /// The first boundary is cancellation, and the series itself holds it.
    /// <paramref name="cancellationToken"/> is checked BEFORE each step and AFTER
    /// each step, inside the freeze scope, in the same way as
    /// the ordinary training loop of continuous learning does it (cancellation checks before the lesson
    /// and after the lesson in the training loop of continuous learning, file
    /// `14.ContinuousLearning/Training/IncrementalTrainer.cs`, lines 813 and 836).
    /// The parameter is optional: an unfilled token is never cancelled,
    /// so the existing three-argument callers mean exactly the former
    /// behaviour. The target material check stands BEFORE the scope opens and stays
    /// first, so unusable target material takes priority over a token cancelled
    /// at the same time: otherwise the cancellation would hide the unusable material.
    ///
    /// The second boundary is a non-finite loss, and the series does NOT hold it, because
    /// a non-finite number never reaches the series. Both existing single steps themselves
    /// refuse BY THROWING with the words "Supervised next-token loss is not finite"
    /// before the number is returned, and clear the gradients before the throw (the refusal of the
    /// ordinary existing step of this file, lines 203-207; the refusal of the masked existing
    /// step of this file, lines 372-376). Because of this throw the remaining lessons
    /// of the series are not executed, and the freeze scope is closed by its own `finally`
    /// in the scope owner (removal of the scope ownership flag in the model, file
    /// `03.TransformerModel/LlmModel.cs`, lines 508-513), that is, the required
    /// boundary is ensured even without a separate branch inside the series. There is deliberately
    /// no separate branch here: it would be unreachable, and no test
    /// could cover it.
    ///
    /// At the consumer this throw is considered non-fatal and yields the former training
    /// refusal code, while cancellation is considered fatal and passes outward
    /// uncaught (the split into fatal and non-fatal in the failure
    /// classifier, file `00.Core/SnapshotExceptionGraphClassifier.cs`, lines
    /// 26-37; catching of the non-fatal training failure with the former code
    /// "SUPERVISED_ADAPTER_TRAINING_FAILED" in the training loop of continuous
    /// learning, file `14.ContinuousLearning/Training/IncrementalTrainer.cs`,
    /// lines 840-846). So both boundaries of the ordinary loop are preserved when
    /// moving to the series: the same refusal code on a non-finite loss and the same
    /// cancellation that passes outward uncaught.
    ///
    /// There is one freeze scope for the whole series, and this is a NARROWING of the former
    /// behaviour, named deliberately: the ordinary training loop takes permission to change
    /// the model for EACH lesson separately (the issue of permission to change the model
    /// inside the loop over lessons in the training loop of continuous learning, file
    /// `14.ContinuousLearning/Training/IncrementalTrainer.cs`, lines 803-811), while
    /// the series caller holds exclusive ownership of the model for the whole series, that
    /// is, it takes such permission once per series, not per lesson. A caller
    /// that needs the former per-step issue of permission stays on
    /// <see cref="TrainSupervisedNextTokenStep"/>.
    /// </remarks>
    /// <remarks>
    /// The between-lessons right to change the model, restored on 23 November 2026.
    /// <paramref name="acquireStepMutationPermit"/> is a narrow acquisition of the right to
    /// change the model BEFORE EACH actual step of the series. The caller hands over
    /// here exactly the way to take the right and nothing more: the admission policy itself
    /// stays with whoever brought this way, and the series knows nothing about it and
    /// makes no admission decisions.
    ///
    /// Why this is needed exactly before each step. The single freeze scope for the whole
    /// series remains: it must not be split back up. But the right to change the model and
    /// the freeze scope are different things: the scope provides reuse of
    /// the transposed unchanging base, while the right answers the question whether
    /// changing the model is allowed at all RIGHT NOW. This right is checked only at the moment
    /// it is issued, so one right taken for the whole series will not notice a revocation
    /// that happened between lessons, and the second lesson would update the model already without the right.
    /// Issuing it before each lesson restores the former boundary.
    ///
    /// The right is HELD during the weight update itself, not taken and
    /// released before it: the obtained value is released only after
    /// the step is fully complete. Therefore an executing step is accounted for by the draining at
    /// the owner of the right, and there is no mere flag check here that would release the right
    /// before the update.
    ///
    /// The order inside a lesson repeats the former training loop to the letter: first
    /// the right is taken, then cancellation before the lesson is checked, then the lesson, then
    /// cancellation after the lesson is checked, and only then is the right released. So
    /// when the right is revoked and the token is cancelled at the same time, what stays observable
    /// is the refusal of the right, as it was before the move to the series.
    ///
    /// The parameter is OPTIONAL and stands last. Unfilled means exactly
    /// the former behaviour: no rights are taken at all, so all existing callers
    /// with three and four arguments do not change in any place, and none of them
    /// silently receives a new boundary.
    /// </remarks>
    public float[] TrainSupervisedNextTokenSteps(
        LlmModel model,
        AdamW optimizer,
        IReadOnlyList<SupervisedTokenStep> steps,
        // An optional cancellation token as the last parameter: the existing
        // three-argument callers do not change in any place.
        System.Threading.CancellationToken cancellationToken = default,
        // Optional acquisition of the right to change the model before each step:
        // unfilled means the former behaviour with no rights at all.
        System.Func<System.IDisposable>? acquireStepMutationPermit = null,
        System.Action<int, float>? stepCompleted = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(optimizer);
        ArgumentNullException.ThrowIfNull(steps);

        if (steps.Count == 0)
        {
            throw new ArgumentException(
                "A supervised batch must contain at least one step.",
                nameof(steps));
        }

        // The series is copied out and checked before the model is owned, so the
        // caller cannot change the list underneath a running batch and a step with
        // bad target material costs zero forward passes, zero backward passes and
        // zero updates. That promise covers target material only: the token count,
        // the vocabulary bound of a token and the step weight are still checked
        // inside the step itself, that is already inside the scope.
        var ordered = steps.ToArray();
        for (var index = 0; index < ordered.Length; index++)
        {
            if (ordered[index].TokenIds is null)
            {
                throw new ArgumentException(
                    $"Step at index {index} has no token sequence.",
                    nameof(steps));
            }

            // The target material is checked right here, next to the earlier token
            // check, that is, BEFORE the scope opens and before the first pass: a step with
            // unusable target material in the middle of the series must not cost the steps
            // that stood before it a single update.
            ValidateStepTargetMaterial(ordered[index], index, nameof(steps));
        }

        // One scope for the whole series; each element then runs the unchanged
        // single step, which keeps every existing check, loss, clip, update and
        // counter exactly as it was.
        return model.ExecuteWithFrozenBaseTransposes(() =>
        {
            var losses = new float[ordered.Length];
            for (var index = 0; index < ordered.Length; index++)
            {
                // The right to change the model is taken BEFORE this lesson and lives until
                // the end of the loop body, that is, it is held during the weight
                // update itself and released only after the lesson
                // is fully complete. If no way to take the right was given, the former
                // behaviour is preserved entirely: no rights are taken at all.
                using var stepMutationPermit = acquireStepMutationPermit?.Invoke();

                // The cancellation boundary BEFORE the step: a cancelled series does not start a new
                // lesson. The scope will close by itself, because the scope owner
                // holds it through using and removes the ownership flag in finally.
                // Cancellation is checked AFTER the right is obtained, exactly as in the former
                // training loop, so when the right is revoked and cancellation happens at the same
                // time, what stays observable is the refusal of the right, not the cancellation.
                cancellationToken.ThrowIfCancellationRequested();

                // The step is read once: the routing and the call itself must see
                // exactly the material that was checked above.
                var step = ordered[index];
                if (step.TargetMode == SupervisedStepTargetMode.ResponseTargets)
                {
                    // A step assigned "answer only" goes to the existing masked
                    // step with its OWN mask. The exclamation mark here is honest:
                    // in this mode the series has already rejected an absent mask before
                    // the scope, so it cannot reach this line.
                    losses[index] = TrainSupervisedNextTokenStepMasked(
                        model,
                        optimizer,
                        step.TokenIds,
                        step.Weight,
                        step.ResponseTargetMask!);
                }
                else
                {
                    // What remains is exactly the former "all targets" mode: any other
                    // mode value was rejected before the scope, so this branch
                    // cannot silently receive a step assigned to the answer.
                    losses[index] = TrainSupervisedNextTokenStep(
                        model,
                        optimizer,
                        step.TokenIds,
                        step.Weight);
                }

                // Observe only a returned native update, before post-step cancellation.
                stepCompleted?.Invoke(index, losses[index]);

                // The cancellation boundary AFTER the step: a series cancelled during a lesson does not
                // go on to the next lesson. The lesson itself is by then already
                // fully complete, exactly as in the ordinary training loop.
                cancellationToken.ThrowIfCancellationRequested();
            }

            return losses;
        });
    }

    // Junction of the transfers FIX-MS and FIX-LFT, cards 23-sft-response-mask.md and
    // 55-frozen-linear-transpose-cache.md. Check of the chosen target material
    // of one step of the series: it is performed before the freeze scope opens, so
    // any refusal below costs zero forward passes, zero backward passes and zero
    // updates. The parameter name is passed in the same way as the batch shape check
    // in this file already does, so that the refusal is named after the series.
    private static void ValidateStepTargetMaterial(
        SupervisedTokenStep step,
        int index,
        string parameterName)
    {
        // An unknown mode value is not silently turned into "all targets":
        // otherwise a step assigned to learn only the answer would quietly learn the prompt.
        if (step.TargetMode != SupervisedStepTargetMode.AllTargets
            && step.TargetMode != SupervisedStepTargetMode.ResponseTargets)
        {
            throw new ArgumentException(
                $"Step at index {index} names an unknown supervised target mode.",
                parameterName);
        }

        if (step.TargetMode == SupervisedStepTargetMode.AllTargets)
        {
            // A step of the former mode arrives without a mask. A mask in the "all
            // targets" mode is contradictory material: accepting it silently would mean
            // training all targets for a caller that brought an answer selection.
            if (step.ResponseTargetMask is not null)
            {
                throw new ArgumentException(
                    $"Step at index {index} trains every shifted target but still carries a response mask.",
                    parameterName);
            }

            // There is nothing more to check: this is exactly the former step of the series.
            return;
        }

        // An assigned answer mode without a mask is a refusal: the mask is itself the training
        // objective of such a step, not an optional addition to it.
        var responseMask = step.ResponseTargetMask;
        if (responseMask is null)
        {
            throw new ArgumentException(
                $"Step at index {index} is assigned response targets but carries no mask.",
                parameterName);
        }

        // One mask value per shifted target of the lesson: a mask of another length,
        // including an empty one, does not describe this lesson.
        var shiftedTargetCount = step.TokenIds.Count - 1;
        if (responseMask.Count != shiftedTargetCount)
        {
            throw new ArgumentException(
                $"Step at index {index} has a response mask of {responseMask.Count} values "
                + $"for {shiftedTargetCount} shifted targets.",
                parameterName);
        }

        // The mask is a selection, not a second weight: exactly 0 and exactly 1 are accepted, the same
        // contract as in the existing masked step. The same condition rejects
        // a not-a-number value, because no such value equals either 0 or 1.
        var selectedTargetCount = 0;
        for (var position = 0; position < responseMask.Count; position++)
        {
            var maskValue = responseMask[position];
            if (maskValue != 0f && maskValue != 1f)
            {
                throw new ArgumentException(
                    $"Step at index {index} has a response mask value at position {position} "
                    + "that is neither 0 nor 1.",
                    parameterName);
            }

            // The count of selected positions is needed only for the refusal below and does not
            // become the divisor: the divisor stays the number of shifted targets.
            if (maskValue == 1f)
                selectedTargetCount++;
        }

        // A mask of zeros only asks for a step that penalises nothing: such a step
        // is rejected here, that is, before any work of the series.
        if (selectedTargetCount == 0)
        {
            throw new ArgumentException(
                $"Step at index {index} has a response mask that selects no shifted target.",
                parameterName);
        }
    }

    public async Task TrainAsync(
        LlmModel model,
        AdamW optimizer,
        DataLoader loader,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(optimizer);
        ArgumentNullException.ThrowIfNull(loader);

        await RunPretrainingCoreAsync(
            model,
            optimizer,
            loader.NextBatch,
            model.SaveCheckpoint,
            ct);
    }

    internal async Task RunPretrainingCoreAsync(
        LlmModel model,
        AdamW optimizer,
        Func<(long[,] inputs, long[,] targets)> batchProvider,
        Action<string> checkpointSaver,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(optimizer);
        ArgumentNullException.ThrowIfNull(batchProvider);
        ArgumentNullException.ThrowIfNull(checkpointSaver);

        ValidatePretrainingConfiguration(model);
        var trainableParameters = model.Parameters()
            .Where(parameter => parameter.Value.RequiresGrad)
            .ToArray();
        if (trainableParameters.Length == 0)
            throw new InvalidOperationException("No trainable parameters are available.");

        ct.ThrowIfCancellationRequested();
        if (Interlocked.CompareExchange(
                ref _runState,
                (int)TrainerRunState.Running,
                (int)TrainerRunState.NotStarted)
            != (int)TrainerRunState.NotStarted)
        {
            throw new InvalidOperationException(
                "Pretraining can be started only once per Trainer instance.");
        }

        try
        {
            Directory.CreateDirectory(_cfg.CheckpointDir);

            while (CompletedSteps < _cfg.TotalSteps)
            {
                ct.ThrowIfCancellationRequested();
                float totalLoss = 0f;

                for (int accumulation = 0;
                     accumulation < _cfg.GradAccumSteps;
                     accumulation++)
                {
                    ct.ThrowIfCancellationRequested();
                    var (inputIds2d, targetIds2d) = batchProvider();
                    ct.ThrowIfCancellationRequested();
                    ValidateBatch(model, inputIds2d, targetIds2d);

                    int[] flatInput = Flatten2D(inputIds2d);
                    int[] flatTarget = Flatten2D(targetIds2d);
                    var inputTensor = ToTensor(
                        flatInput,
                        _cfg.BatchSize,
                        _cfg.SeqLen);

                    var logits = model.Forward(inputTensor, training: true);
                    float loss =
                        CrossEntropyLoss(logits, flatTarget) / _cfg.GradAccumSteps;
                    if (!float.IsFinite(loss))
                        throw new InvalidOperationException("Pretraining loss is not finite.");
                    totalLoss += loss;

                    BackwardLoss(
                        logits,
                        flatTarget,
                        1f / (_cfg.GradAccumSteps * _cfg.BatchSize * _cfg.SeqLen));
                }

                ct.ThrowIfCancellationRequested();

                TensorOps.ClipGradNorm(trainableParameters, _cfg.GradClipNorm);
                int previousCompletedSteps = CompletedSteps;
                float learningRate = _scheduler.GetLr(previousCompletedSteps);
                if (!float.IsFinite(learningRate) || learningRate < 0f)
                {
                    throw new InvalidOperationException(
                        "Pretraining learning rate must be finite and non-negative.");
                }

                ct.ThrowIfCancellationRequested();

                // Optimizer start is the commit boundary. Cancellation is next
                // observed only after the complete step transaction.
                optimizer.Step(trainableParameters, learningRate);
                int completedStep = checked(previousCompletedSteps + 1);
                Volatile.Write(ref _completedSteps, completedStep);
                ClearGradients(trainableParameters);

                if (completedStep % _cfg.LogEvery == 0)
                {
                    Console.WriteLine(
                        $"step={completedStep} loss={totalLoss:F4} lr={learningRate:E3}");
                }

                if (completedStep % _cfg.CheckpointEvery == 0)
                {
                    checkpointSaver(Path.Combine(
                        _cfg.CheckpointDir,
                        $"ckpt_{completedStep:D6}.bin"));
                }
            }

            checkpointSaver(Path.Combine(_cfg.CheckpointDir, "model-final.bin"));
            Volatile.Write(ref _runState, (int)TrainerRunState.Completed);
            await Task.CompletedTask;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            ClearGradients(trainableParameters);
            Volatile.Write(ref _runState, (int)TrainerRunState.Cancelled);
            throw;
        }
        catch
        {
            ClearGradients(trainableParameters);
            Volatile.Write(ref _runState, (int)TrainerRunState.Faulted);
            throw;
        }
    }

    private void ValidatePretrainingConfiguration(LlmModel model)
    {
        if (_cfg.BatchSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(_cfg.BatchSize));
        if (_cfg.SeqLen <= 0)
            throw new ArgumentOutOfRangeException(nameof(_cfg.SeqLen));
        if (_cfg.GradAccumSteps <= 0)
            throw new ArgumentOutOfRangeException(nameof(_cfg.GradAccumSteps));
        if (_cfg.TotalSteps <= 0)
            throw new ArgumentOutOfRangeException(nameof(_cfg.TotalSteps));
        if (_cfg.CheckpointEvery <= 0)
            throw new ArgumentOutOfRangeException(nameof(_cfg.CheckpointEvery));
        if (_cfg.LogEvery <= 0)
            throw new ArgumentOutOfRangeException(nameof(_cfg.LogEvery));
        if (_cfg.WarmupSteps < 0 || _cfg.WarmupSteps > _cfg.TotalSteps)
            throw new ArgumentOutOfRangeException(nameof(_cfg.WarmupSteps));
        if (!float.IsFinite(_cfg.MaxLr) || _cfg.MaxLr <= 0f)
            throw new ArgumentOutOfRangeException(nameof(_cfg.MaxLr));
        if (!float.IsFinite(_cfg.MinLr)
            || _cfg.MinLr < 0f
            || _cfg.MinLr > _cfg.MaxLr)
        {
            throw new ArgumentOutOfRangeException(nameof(_cfg.MinLr));
        }
        if (!float.IsFinite(_cfg.GradClipNorm) || _cfg.GradClipNorm <= 0f)
            throw new ArgumentOutOfRangeException(nameof(_cfg.GradClipNorm));
        if (!float.IsFinite(_cfg.WeightDecay) || _cfg.WeightDecay < 0f)
            throw new ArgumentOutOfRangeException(nameof(_cfg.WeightDecay));
        if (string.IsNullOrWhiteSpace(_cfg.CheckpointDir))
        {
            throw new ArgumentException(
                "Checkpoint directory cannot be empty.",
                nameof(_cfg.CheckpointDir));
        }
        if (_cfg.SeqLen > model.Config.ContextLen)
        {
            throw new ArgumentOutOfRangeException(
                nameof(_cfg.SeqLen),
                "Training sequence length exceeds the model context length.");
        }
    }

    private void ValidateBatch(
        LlmModel model,
        long[,] inputs,
        long[,] targets)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(targets);
        ValidateBatchShape(inputs, nameof(inputs));
        ValidateBatchShape(targets, nameof(targets));
        ValidateTokenRange(inputs, nameof(inputs), model.Config.VocabSize);
        ValidateTokenRange(targets, nameof(targets), model.Config.VocabSize);
    }

    private void ValidateBatchShape(long[,] batch, string parameterName)
    {
        if (batch.GetLength(0) != _cfg.BatchSize
            || batch.GetLength(1) != _cfg.SeqLen)
        {
            throw new ArgumentException(
                $"Training batch must have shape [{_cfg.BatchSize}, {_cfg.SeqLen}].",
                parameterName);
        }
    }

    private static void ValidateTokenRange(
        long[,] batch,
        string parameterName,
        int vocabSize)
    {
        foreach (long token in batch)
        {
            if (token < 0 || token >= vocabSize)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    $"Training token id {token} is outside the model vocabulary.");
            }
        }
    }

    private static void ClearGradients(IEnumerable<Parameter> parameters)
    {
        foreach (var parameter in parameters)
            parameter.ZeroGrad();
    }

    private static float CrossEntropyLoss(Tensor logits, int[] targets)
    {
        int batch = logits.Shape.Dimensions[0];
        int sequence = logits.Shape.Dimensions[1];
        int vocabulary = logits.Shape.Dimensions[2];

        var flatLogits = TensorOps.Reshape(
            logits,
            batch * sequence,
            vocabulary);
        return TensorOps.CrossEntropy(flatLogits, targets);
    }

    private static void BackwardLoss(Tensor logits, int[] targets, float scale)
    {
        int batch = logits.Shape.Dimensions[0];
        int sequence = logits.Shape.Dimensions[1];
        int vocabulary = logits.Shape.Dimensions[2];

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits);

        // One working array for the entire call: it stores the current row's
        // exponential values so they are not computed twice. For each subsequent row,
        // all its cells are overwritten below, so values from the previous row
        // cannot enter the gradient.
        var exponentials = new float[vocabulary];

        for (int position = 0; position < batch * sequence; position++)
        {
            float maxValue = float.NegativeInfinity;
            for (int token = 0; token < vocabulary; token++)
            {
                float value = logits.Data[position * vocabulary + token];
                if (value > maxValue)
                    maxValue = value;
            }

            float exponentialSum = 0f;
            for (int token = 0; token < vocabulary; token++)
            {
                // The exponential for this element is computed exactly once.
                float exponential = MathF.Exp(
                    logits.Data[position * vocabulary + token] - maxValue);
                // The same value is stored for the gradient loop below; the current
                // row's cell is overwritten, leaving no value from the previous row.
                exponentials[token] = exponential;
                // The same value immediately enters the denominator, that is, the row sum.
                exponentialSum += exponential;
            }

            for (int token = 0; token < vocabulary; token++)
            {
                // The element's proportion is taken from the value already computed; there is no
                // repeated exponential computation here.
                float softmax = exponentials[token] / exponentialSum;
                float oneHot = token == targets[position] ? 1f : 0f;
                logits.Grad.Data[position * vocabulary + token] +=
                    (softmax - oneHot) * scale;
            }
        }

        logits.Backward(logits.Grad);
    }

    // FIX-MS transfer, plan 23-sft-response-mask.md, from experiment MS01. The
    // same cross-entropy as the unmasked path, in the same row order and with
    // the same operations, with one difference: each row's negative log
    // probability is multiplied by that row's 0/1 mask value before it joins the
    // sum. The divisor is the row count, that is the shifted target count T-1,
    // and not the number of selected rows. Because multiplying by exactly 1 is
    // exact in floating point, an all-ones mask returns the very same number as
    // the unmasked loss; the unmasked path itself is untouched and keeps calling
    // TensorOps.CrossEntropy.
    private static float MaskedCrossEntropyLoss(
        Tensor logits,
        int[] targets,
        IReadOnlyList<float> mask)
    {
        int batch = logits.Shape.Dimensions[0];
        int sequence = logits.Shape.Dimensions[1];
        int vocabulary = logits.Shape.Dimensions[2];
        // The only caller builds a batch of one, so a row index is the index of
        // the shifted target the mask was already checked against.
        int rows = batch * sequence;
        float totalLoss = 0f;

        for (int position = 0; position < rows; position++)
        {
            // The row's largest logit, subtracted below so the exponentials stay
            // in range; this is the same guard the unmasked loss uses.
            float maxValue = float.NegativeInfinity;
            for (int token = 0; token < vocabulary; token++)
            {
                if (logits.Data[position * vocabulary + token] > maxValue)
                    maxValue = logits.Data[position * vocabulary + token];
            }

            // The row's normalising term: first the sum of the shifted
            // exponentials, then its logarithm.
            float logSumExp = 0f;
            for (int token = 0; token < vocabulary; token++)
                logSumExp += MathF.Exp(logits.Data[position * vocabulary + token] - maxValue);
            logSumExp = MathF.Log(logSumExp);

            // The log probability the model gives this row's correct token.
            float logP = logits.Data[position * vocabulary + targets[position]]
                - maxValue
                - logSumExp;
            // A selected row contributes its negative log probability; an
            // unselected row contributes exactly nothing.
            totalLoss -= logP * mask[position];
        }

        return totalLoss / rows;
    }

    // FIX-MS transfer, plan 23-sft-response-mask.md, from experiment MS01. The
    // same gradient write as the unmasked backward pass, including the single
    // working array per call, with the caller's 0/1 value folded into the row's
    // coefficient. An unselected row is still visited and still written, with a
    // coefficient of zero, so the graph keeps its full shape and the prompt
    // prefix keeps feeding attention exactly as before.
    private static void MaskedBackwardLoss(
        Tensor logits,
        int[] targets,
        float scale,
        IReadOnlyList<float> mask)
    {
        int batch = logits.Shape.Dimensions[0];
        int sequence = logits.Shape.Dimensions[1];
        int vocabulary = logits.Shape.Dimensions[2];

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits);

        // One working array for the entire call, as in the unmasked backward
        // pass: it holds the current row's exponential values so they are not
        // computed twice. Every cell is overwritten for each new row, so no
        // value from the previous row can enter the gradient.
        var exponentials = new float[vocabulary];

        // The only caller builds a batch of one, so a row index is the index of
        // the shifted target the mask was already checked against.
        for (int position = 0; position < batch * sequence; position++)
        {
            float maxValue = float.NegativeInfinity;
            for (int token = 0; token < vocabulary; token++)
            {
                float value = logits.Data[position * vocabulary + token];
                if (value > maxValue)
                    maxValue = value;
            }

            float exponentialSum = 0f;
            for (int token = 0; token < vocabulary; token++)
            {
                // The exponential for this element is computed exactly once.
                float exponential = MathF.Exp(
                    logits.Data[position * vocabulary + token] - maxValue);
                // The same value is stored for the gradient loop below; the current
                // row's cell is overwritten, leaving no value from the previous row.
                exponentials[token] = exponential;
                // The same value immediately enters the denominator, that is, the row sum.
                exponentialSum += exponential;
            }

            // This row's coefficient: the shared scale for a selected row, and
            // exactly zero for a row the mask leaves out. This single
            // multiplication is the whole difference from the unmasked pass.
            float positionScale = scale * mask[position];
            for (int token = 0; token < vocabulary; token++)
            {
                // The element's proportion is taken from the value already computed; there is no
                // repeated exponential computation here.
                float softmax = exponentials[token] / exponentialSum;
                float oneHot = token == targets[position] ? 1f : 0f;
                logits.Grad.Data[position * vocabulary + token] +=
                    (softmax - oneHot) * positionScale;
            }
        }

        logits.Backward(logits.Grad);
    }

    private static Tensor ToTensor(int[] ids, int batch, int sequenceLength)
    {
        var data = ids.Select(id => (float)id).ToArray();
        return new Tensor(data, new TensorShape(batch, sequenceLength));
    }

    private static int[] Flatten2D(long[,] values)
    {
        int batch = values.GetLength(0);
        int sequence = values.GetLength(1);
        var result = new int[batch * sequence];
        for (int row = 0; row < batch; row++)
        {
            for (int column = 0; column < sequence; column++)
                result[row * sequence + column] = (int)values[row, column];
        }

        return result;
    }
}
