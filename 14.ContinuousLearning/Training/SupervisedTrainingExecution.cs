// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ContinuousLearning;

using TensorCore.Layers;

/// <summary>
/// Which shifted targets one supervised training step is allowed to penalise.
/// The name and the value set are the ones the plan assigns in its wiring table
/// (plan 23-sft-response-mask.md, section 2): a typed <c>SupervisedTargetMode</c>
/// whose default is <see cref="AllTargets"/>.
/// </summary>
/// <remarks>
/// A mode is selected by the server's own configuration read. The continuous
/// learning configuration loader reads one environment setting, the chosen mode
/// travels on the session start request, the ordinary training loop reads it back
/// from that request, and the loop asks the step executor whether it supports the
/// mode before any mutation begins. The lesson-set fingerprint binds the mode as
/// it always did, so one set of lessons trained under two modes keeps two
/// different identities. Declaring the default
/// first is what keeps that order safe: a value of <see cref="AllTargets"/> means
/// exactly the objective every existing caller already trains, so naming the
/// default changes no behaviour anywhere.
/// The member order is deliberate. <see cref="AllTargets"/> is the first member
/// and therefore the value of a default-constructed field, so a mode that someone
/// forgets to set is the old objective rather than the response-only one.
/// One boundary is still open and is the next seam of this work: the production
/// executor below reaches the single masked step, not the series owner that runs
/// a whole supervised series inside one frozen-base scope.
/// </remarks>
public enum SupervisedTargetMode
{
    /// <summary>
    /// Penalise every shifted target: the task positions and the answer
    /// positions alike. This is the objective the product trains today and the
    /// default of this type, so it must stay the zero value.
    /// </summary>
    AllTargets = 0,

    /// <summary>
    /// Penalise only the shifted targets that belong to the answer. The task
    /// positions are carried as context and cost the step nothing. The server's
    /// configuration read is what selects this value, and the fingerprint tells
    /// this objective apart from <see cref="AllTargets"/>.
    /// </summary>
    ResponseTargets = 1,
}

/// <summary>
/// The seam between two enumerations of the objective mode: the typed mode of the session
/// composition <see cref="SupervisedTargetMode"/> in this project and the mode carrier of a series
/// step <see cref="TrainingLoop.SupervisedStepTargetMode"/> in the training
/// module.
/// </summary>
/// <remarks>
/// The separation of the enumerations is deliberate: there is no reverse visibility from the training
/// module into continuous learning, so the series owner carries the already made choice
/// as its own value. The contractual fact of both cards
/// (23-sft-response-mask.md and 55-frozen-linear-transpose-cache.md) requires that
/// the values be swept TOGETHER: a third mode value is either added to both
/// enumerations or rejected here with a loud refusal. Silently
/// mapping a new value to the former "all targets" mode is exactly the
/// error that would learn the prompt instead of the answer, so the mapping has
/// no default branch.
/// </remarks>
internal static class SupervisedTargetModeSeam
{
    /// <summary>
    /// The refusal name for an unmapped objective mode. The refusal is named so that the log
    /// shows exactly this reason and not a general training crash.
    /// </summary>
    internal const string UnmappedTargetModeErrorCode =
        "SUPERVISED_TARGET_MODE_UNMAPPED";

    /// <summary>
    /// Translates the objective mode of the session composition into the mode carrier of a series step.
    /// </summary>
    /// <remarks>
    /// The mapping is explicit, by value names: the two known modes map
    /// one to one, and any other value gets a refusal. This refusal is called
    /// DEFENSIVE, and for a reason: the ordinary training loop asks the executor about
    /// mode support BEFORE any mutation, and the product executor lists
    /// the supported modes by values, so in the product an unknown value
    /// does not reach the mapping. The defence is left in deliberately: it will turn red
    /// at once if a third mode is ever added to only one of the two
    /// enumerations.
    /// </remarks>
    internal static TrainingLoop.SupervisedStepTargetMode ToStepTargetMode(
        SupervisedTargetMode targetMode)
        => targetMode switch
        {
            // The former training objective: all shifted targets of the lesson are penalised.
            SupervisedTargetMode.AllTargets =>
                TrainingLoop.SupervisedStepTargetMode.AllTargets,
            // The assigned mode: only the answer targets are penalised, by the step mask.
            SupervisedTargetMode.ResponseTargets =>
                TrainingLoop.SupervisedStepTargetMode.ResponseTargets,
            // A loud refusal instead of a silent fallback to training all targets.
            _ => throw new NotSupportedException(
                "Назначенный режим цели не сопоставлен ни одному режиму шага "
                + "серии, поэтому обучение не выполняется: "
                + UnmappedTargetModeErrorCode),
        };
}

internal interface ISupervisedTrainingStepExecutor
{
    /// <summary>
    /// Refusal code of the default response-only path. An executor that was not
    /// built for the assigned mode reports exactly this code instead of quietly
    /// training every shifted target behind the caller's back.
    /// </summary>
    const string MaskedStepUnsupportedErrorCode =
        "SUPERVISED_MASKED_STEP_UNSUPPORTED";

    /// <summary>
    /// Answers whether this executor can train in the assigned objective mode.
    /// </summary>
    /// <remarks>
    /// The name and the meaning are taken from the wiring table of section 2 of card
    /// 23-sft-response-mask.md; they are not invented here. The question exists
    /// so that the ordinary training loop can ask about support BEFORE any
    /// mutation begins: before the adapters are attached, before a durable transaction starts and
    /// before the first training step. Then an unsupported mode costs zero model
    /// passes and zero updates, instead of surfacing as a refusal already in the middle
    /// of training.
    /// The default implementation allows only the former training objective. This is the same
    /// protection as the refusal in the body of <see cref="ExecuteMasked"/>: an executor
    /// that nobody taught the masked step does not silently receive recognition
    /// of the assigned mode by the mere fact of its existence.
    /// </remarks>
    bool SupportsTargetMode(SupervisedTargetMode targetMode)
        // Only the former training objective: this executor does not promise any other mode.
        => targetMode == SupervisedTargetMode.AllTargets;

    float Execute(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters);

    /// <summary>
    /// Runs one supervised training step that penalises only the shifted targets
    /// the caller marks with weight 1. Every value is the same as in
    /// <see cref="Execute"/>; <paramref name="targetMask"/> is the one addition
    /// and states which shifted targets are penalised: 1 for an answer position,
    /// 0 for a task position.
    /// </summary>
    /// <remarks>
    /// FIX-MS transfer, plan 23-sft-response-mask.md, execution seam only. The
    /// native step this seam leads to already exists as
    /// <c>Trainer.TrainSupervisedNextTokenStepMasked</c>; this member is the
    /// contract that lets a caller reach it. The default body is a refusal and
    /// is deliberately NOT a delegation to <see cref="Execute"/>: delegating
    /// would train the task targets too, which is exactly the forbidden silent
    /// behaviour in the assigned mode. The default body also keeps every
    /// existing executor compiling without a masked implementation of its own,
    /// so no test or consumer fake picks up the response-only objective by
    /// accident. The default supervised mode does not change here: the whole
    /// mask is supplied explicitly by the caller, and no caller of
    /// <see cref="Execute"/> is affected.
    /// </remarks>
    float ExecuteMasked(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters,
        IReadOnlyList<float> targetMask)
        // The refusal is the entire body, so nothing can run before it: zero
        // forward passes, zero backward passes and zero optimizer steps. An
        // executor that does not support the assigned mode performs no updates.
        => throw new NotSupportedException(
            "Этот исполнитель учебного шага не поддерживает обучение только по "
            + "ответу, поэтому обучение не выполняется: "
            + MaskedStepUnsupportedErrorCode);

    /// <summary>
    /// Runs ONE series of training lessons: one step per lesson, each with its own
    /// target material. The values are the same as in <see cref="Execute"/>, except that
    /// the lessons arrive all at once, as one list of ready steps, and the series returns
    /// one loss per lesson in the original order.
    /// </summary>
    /// <remarks>
    /// Transfer FIX-LFT, card 55-frozen-linear-transpose-cache.md: the point of
    /// the series is that the product implementation leads it into the already accepted series
    /// owner of the trainer, that is, ONE freeze scope covers all lessons and is not
    /// opened for each lesson. The adapters are passed here exactly so
    /// that the single steps receive them in the former way; they do not go into the trainer:
    /// this is the same boundary as in <see cref="Execute"/> and
    /// <see cref="ExecuteMasked"/>.
    ///
    /// The default body repeats TODAY'S behaviour of the training loop step for
    /// step: a cancellation check before the lesson, a call of the former path in the "all targets" mode
    /// and of the masked path in the assigned "answer only" mode, a refusal on
    /// a non-finite loss and a cancellation check after the lesson. Therefore no
    /// existing executor is obliged to write its own series implementation:
    /// the stand-in executors of the tests stay without edits, and their counters
    /// of the single paths keep counting the same calls as before the transfer.
    ///
    /// The refusal on a non-finite loss stands here and not at the caller, and this is NOT
    /// dead code: the existing single steps of the trainer do refuse
    /// by throwing before the number is returned, but this seam calls the executor by contract, and
    /// a test executor may itself return a non-finite number: such a test
    /// exists in the suite. The caller treats a throw from here as non-fatal and
    /// yields the former training refusal code, exactly as for a throw of the step itself.
    /// </remarks>
    /// <remarks>
    /// The between-lessons right to change the model, restored on 23 November 2026.
    /// <paramref name="acquireStepMutationPermit"/> is a narrow acquisition of the right to
    /// change the model BEFORE EACH actual lesson. The admission policy
    /// stays with whoever brought this way: the seam only calls it in time and
    /// releases the obtained value after the lesson, that is, the right is held during
    /// the update itself and not released before it.
    ///
    /// The parameter is OPTIONAL. It was the last one only on the day it
    /// appeared: now the completed-step flag
    /// <paramref name="stepCompleted"/> stands last. An unfilled acquisition of the right means
    /// exactly the former behaviour of this body: no rights are taken at all, and a stand-in
    /// test executor that uses this default body does not silently receive
    /// a new boundary.
    ///
    /// WHAT AN OPTIONAL PARAMETER DOES NOT GIVE: the earlier edition of these words
    /// claimed the opposite, which turned out to be untrue. Making the argument optional
    /// spares only the CALLERS from edits. For IMPLEMENTATIONS it gives
    /// nothing: C# treats as an implementation of a contract method only a method with the same
    /// full signature, so the last parameter added here silently
    /// detaches any implementation that declared the former signature. Such
    /// an implementation stops overriding the series without a single build error,
    /// this default body rules in its place, and a test stand-in
    /// meant to run the series itself imperceptibly turns into a set of single
    /// steps. This has already happened twice: the completed-step flag detached
    /// the update counter of publication recovery and the recording wrapper
    /// of the preference training wiring. Therefore, together with adding
    /// an optional parameter, IN THE SAME EDIT a pass over all
    /// implementations of the contract is mandatory: each one that declares this method is brought to
    /// the new signature in full; those that rely on this default body
    /// legitimately stay without edits.
    /// </remarks>
    float[] ExecuteSeries(
        IncrementalTrainingSession session,
        IReadOnlyList<TrainingLoop.SupervisedTokenStep> series,
        IReadOnlyList<Parameter> adapterParameters,
        CancellationToken cancellationToken,
        // Optional acquisition of the right to change the model before each lesson.
        Func<IDisposable>? acquireStepMutationPermit = null,
        Action<int, float>? stepCompleted = null)
    {
        // A null reference to the series is a call error, not a training case.
        ArgumentNullException.ThrowIfNull(series);

        // One loss per lesson, in the original order of the lessons.
        var losses = new float[series.Count];
        for (var index = 0; index < series.Count; index++)
        {
            // The right to change the model is taken BEFORE this lesson and lives until
            // the end of the loop body: it is released only after the lesson
            // is fully complete.
            using var stepMutationPermit = acquireStepMutationPermit?.Invoke();

            // The cancellation boundary BEFORE the lesson is the same one that was in the training loop, and
            // it stands AFTER the right is obtained, exactly as in the former training loop.
            cancellationToken.ThrowIfCancellationRequested();

            // The step is read once: the routing and the call see the same material.
            var step = series[index];
            var loss = step.TargetMode switch
            {
                // The former mode goes through the former call, line for line as before.
                TrainingLoop.SupervisedStepTargetMode.AllTargets => Execute(
                    session,
                    step.TokenIds,
                    step.Weight,
                    adapterParameters),
                // The assigned mode goes through the masked call with its own mask.
                TrainingLoop.SupervisedStepTargetMode.ResponseTargets =>
                    ExecuteMasked(
                        session,
                        step.TokenIds,
                        step.Weight,
                        adapterParameters,
                        // The mask is mandatory in this mode: its absence is
                        // unusable material, not a reason to train all targets.
                        step.ResponseTargetMask
                            ?? throw new ArgumentException(
                                $"Шаг серии под номером {index} назначен учить "
                                + "только ответ, но маски целей не несёт.",
                                nameof(series))),
                // An unknown mode value is rejected loudly: a silent
                // fallback to training all targets would substitute the training objective.
                _ => throw new NotSupportedException(
                    $"Шаг серии под номером {index} называет неизвестный режим "
                    + "цели, поэтому обучение не выполняется: "
                    + SupervisedTargetModeSeam.UnmappedTargetModeErrorCode),
            };

            // The former refusal of the training loop on a non-finite loss is preserved here,
            // and in the same words as in the existing steps of the trainer.
            if (!float.IsFinite(loss))
            {
                throw new InvalidOperationException(
                    "Supervised next-token loss is not finite.");
            }

            // The lesson loss is stored in its own place in the original order.
            losses[index] = loss;
            stepCompleted?.Invoke(index, loss);

            // The cancellation boundary AFTER the lesson is the same one that was in the training loop.
            cancellationToken.ThrowIfCancellationRequested();
        }

        return losses;
    }
}

internal sealed class ProductionSupervisedTrainingStepExecutor
    : ISupervisedTrainingStepExecutor
{
    // The product executor supports both modes, and it backs this promise
    // with action: it leads the former training objective into the former trainer step,
    // and training on the answer only into the existing masked step below. The list
    // of modes is enumerated by values, not by the word "any", so a future third
    // mode will not get support by default and will require an explicit decision here.
    public bool SupportsTargetMode(SupervisedTargetMode targetMode)
        => targetMode is SupervisedTargetMode.AllTargets
            or SupervisedTargetMode.ResponseTargets;

    public float Execute(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters)
        => session.Trainer.TrainSupervisedNextTokenStep(
            session.Model,
            session.Optimizer,
            tokenIds,
            weight);

    // The response-only step is handed to the session trainer exactly the way
    // the default step above is handed over: the session's own model and its own
    // optimizer, the caller's token identifiers and the caller's weight. The
    // adapter parameters stay here and are not passed into the trainer, which is
    // the same boundary the default step keeps; the trainer selects what it
    // trains from the model itself. The mask is forwarded unchanged, so every
    // mask rule stays with the single owner of the objective: length, values,
    // at-least-one-answer-position and the shifted-target denominator are all
    // checked inside the native masked step, not duplicated here.
    public float ExecuteMasked(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters,
        IReadOnlyList<float> targetMask)
        => session.Trainer.TrainSupervisedNextTokenStepMasked(
            session.Model,
            session.Optimizer,
            tokenIds,
            weight,
            targetMask);

    // And here is the transfer itself: the series of lessons goes to the accepted series owner of the
    // trainer in one call, so ONE freeze scope covers all lessons of the series
    // instead of a scope per lesson. The series owner itself routes each step to
    // the corresponding existing step by the target material, itself checks cancellation before and
    // after each lesson inside the scope, and itself rejects unusable target material
    // BEFORE the scope opens. There is no second mask implementation, no second choice of the training
    // objective and no second cache here. The adapters, as on the two single paths above,
    // stay here and are not passed to the trainer: the trainer chooses what to train from
    // the model itself.
    //
    // The way to take the right to change the model before each lesson goes to
    // the series owner UNCHANGED, as the same single argument with which it came
    // here: the admission policy stays with whoever brought this way, and no second
    // admission decision appears here.
    public float[] ExecuteSeries(
        IncrementalTrainingSession session,
        IReadOnlyList<TrainingLoop.SupervisedTokenStep> series,
        IReadOnlyList<Parameter> adapterParameters,
        CancellationToken cancellationToken,
        Func<IDisposable>? acquireStepMutationPermit = null,
        Action<int, float>? stepCompleted = null)
        => session.Trainer.TrainSupervisedNextTokenSteps(
            session.Model,
            session.Optimizer,
            series,
            cancellationToken,
            acquireStepMutationPermit,
            stepCompleted);
}
