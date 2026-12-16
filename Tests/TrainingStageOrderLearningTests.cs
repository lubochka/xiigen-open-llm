// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using ContinuousLearning;
using Xunit;

namespace LlmFromScratch.Tests;

// Test coverage of the ORDER of two training stages: preference training and
// supervised training. A transfer by the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/25-dpo-sft-order-learning-coverage.md
//
// Why this coverage exists. Both executors of the stages are in place in the product
// (14.ContinuousLearning/Training/IncrementalTrainer.cs:38 and :40), while the assigned
// training test of their order did not have a single occurrence in the whole tree: neither
// the test itself nor its setting. This was a lost coverage.
//
// What is checked here. The card directly names as a GOOD example checking
// which updated object the next executor received and when, and comparing
// the preference for the right answer on ONE AND THE SAME prompt in the final
// states of two schedules. Both tests below do exactly this.
//
// What is deliberately NOT checked: the superiority of any schedule.
// The card itself reports that the conclusion about the order did not withstand an extension
// of the trajectory (at step 290 one arm was ahead, at step 410 the order of the arms
// changed) and directly names as a bad example choosing an order by one
// lucky moment or requiring that the margin of the trainable part always
// win after a given number of lessons. The decisive argument: the final differences named in the card,
// +0.075713 and +0.076331, differ by six ten-thousandths;
// to assert the superiority of an arm on such a gap means to assert noise, and such
// a test would turn red from the weather and not from the code. Therefore the difference of the arms
// is recorded as an observation, without an assertion about its sign.
//
// The numbers of the card are not remeasured here: they are accepted by the owner. The pinned
// donor of section 3 of the card is verified and fit (all six fingerprints matched
// to the character, and these are real binary weights with their own format mark and not
// a pointer of the large file system) but is deliberately not used, because
// the mechanics under check is not determined by the size of the model, while the coverage required
// is minimal and fast.
//
// A bad example that is not here: a check of the queue of stage calls. It
// is useless precisely because the queue stays right even when
// the update of the first stage is thrown away: this is precisely what the third corruption shows.
public sealed class TrainingStageOrderLearningTests(Xunit.Abstractions.ITestOutputHelper output)
{
    // The threshold of the shift of the measured quantity. The condition of non-degeneracy: if on
    // a tiny model the updates move neither the fingerprint nor the quantity, then
    // the test checks nothing and must not be declared green.
    private const float MeasuredValueMoveFloor = 1e-6f;

    // The weight of one lesson of the supervised stage.
    private const float LessonWeight = 1f;

    // The step number of the preference stage: for each arm this is its first and
    // only such step.
    private const int PreferenceStep = 1;

    // TEST 1: the mechanics of the handover.
    //
    // It proves that the next executor receives the UPDATED state and
    // not the former one, and that this is the same live object and not a copy.
    //
    // Why it is precisely the identity of the object that is checked: in the product the updated
    // state is not passed between the stages by a separate parameter. The preference
    // stage receives the model of the session (IncrementalTrainer.cs:683), the supervised
    // stage receives the same session whole (same file :754), between them there is no
    // reload of the state (same file :738-753), and the executor of the supervised stage
    // does not even use the list of trainable parameters passed to it and trains
    // the model of the session with the session's own optimizer (SupervisedTrainingExecution.cs:101-110,
    // the explanation is at :112-120). So there is no observable handover object: there is
    // the identity of the object and an in-place change of the content of its tensors.
    [Fact]
    public void StageHandoff_TeacherStageReceivesSameLiveObjectCarryingPreferenceUpdate()
    {
        var sharedStartBytes = TrainingStageOrderFixture.CreateSharedStartBytes();
        var checkpointDirectory = TrainingStageOrderFixture.CreateTemporaryDirectory(
            "stage-order-handoff-");
        try
        {
            var arm = TrainingStageOrderFixture.CreateArm(
                checkpointDirectory,
                sharedStartBytes);

            // The original trainable state before any of the stages.
            var initialDigest = TrainingStageOrderFixture.DigestOf(arm.AdapterParameters);

            // The first stage: preference training. A real product
            // training module, a real update, no fakes.
            arm.PreferenceTrainer.Step(arm.TrainingBatch, PreferenceStep);
            var digestAfterPreference = TrainingStageOrderFixture.DigestOf(
                arm.AdapterParameters);

            // The condition of non-degeneracy: the first stage must change something,
            // otherwise there is nothing to hand over further and the test is empty.
            Assert.NotEqual(initialDigest, digestAfterPreference);

            // The second stage is called through THE SAME seam that the product
            // uses: the type of the executor of the supervised stage. The recording wrapper
            // substitutes nothing: it captures what came to the input and passes
            // the call to the real product executor.
            var recorder = new TrainingStageOrderFixture.RecordingTeacherStageEntry();
            ISupervisedTrainingStepExecutor teacherStage = recorder;
            teacherStage.Execute(
                arm.Session,
                TrainingStageOrderFixture.CreateSupervisedLesson(),
                LessonWeight,
                arm.AdapterParameters);

            // The second stage was really called, and exactly once.
            Assert.Equal(1, recorder.EntryCount);

            // The main assertion about the mechanics: THE SAME model object that the first stage
            // changed came to the input of the second stage. A copy here
            // would mean that the training of the first stage was silently thrown away.
            Assert.Same(arm.Policy, recorder.ModelSeenAtEntry);

            // And it came in an UPDATED form: the content of its trainable tensors
            // at the entry point matches the state after the first stage.
            Assert.Equal(digestAfterPreference, recorder.DigestSeenAtEntry);

            // And this is not the former state.
            Assert.NotEqual(initialDigest, recorder.DigestSeenAtEntry);

            // The second stage also really trained and did not run in vain.
            var digestAfterTeacher = TrainingStageOrderFixture.DigestOf(
                arm.AdapterParameters);
            Assert.NotEqual(digestAfterPreference, digestAfterTeacher);

            output.WriteLine(
                "механика передачи: исходный отпечаток "
                + $"{Short(initialDigest)}, после стадии предпочтений "
                + $"{Short(digestAfterPreference)}, на входе стадии с учителем "
                + $"{Short(recorder.DigestSeenAtEntry)}, после стадии с учителем "
                + $"{Short(digestAfterTeacher)}; тождество объекта модели на входе: да");
        }
        finally
        {
            TrainingStageOrderFixture.DeleteDirectoryIfExists(checkpointDirectory);
        }
    }

    // TEST 2: a comparison on one prompt in the final states.
    //
    // Two schedules from an identical original state:
    // A is preferences and then supervised; B is supervised and then preferences.
    // What is compared is the preference for the right answer on ONE AND THE SAME prompt,
    // and both sides are taken AFTER the update, which is proven by the fingerprint
    // of the trainable state at the very point of the measurement.
    //
    // There is no assertion here about which schedule is better, and there cannot be one.
    [Fact]
    public void BothOrders_CompareSameRequestInFinalStatesMeasuredAfterUpdate()
    {
        var sharedStartBytes = TrainingStageOrderFixture.CreateSharedStartBytes();
        var directoryA = TrainingStageOrderFixture.CreateTemporaryDirectory(
            "stage-order-arm-a-");
        var directoryB = TrainingStageOrderFixture.CreateTemporaryDirectory(
            "stage-order-arm-b-");
        try
        {
            // Both arms open THE SAME original bytes and attach
            // the adapters from one pinned seed.
            var armA = TrainingStageOrderFixture.CreateArm(directoryA, sharedStartBytes);
            var armB = TrainingStageOrderFixture.CreateArm(directoryB, sharedStartBytes);

            // The arms begin from an identical state: otherwise it would be unlawful to compare their
            // final states.
            var initialDigestA = TrainingStageOrderFixture.DigestOf(armA.AdapterParameters);
            var initialDigestB = TrainingStageOrderFixture.DigestOf(armB.AdapterParameters);
            Assert.Equal(initialDigestA, initialDigestB);

            // The exam prompt is one and the same for both arms. It is compared
            // byte for byte and not on trust in the equality of strings.
            var requestA = TrainingStageOrderFixture.CreateExamRequest(armA.Tokenizer);
            var requestB = TrainingStageOrderFixture.CreateExamRequest(armB.Tokenizer);
            Assert.Equal(requestA.ChosenIds.Data.ToArray(), requestB.ChosenIds.Data.ToArray());
            Assert.Equal(requestA.RejectedIds.Data.ToArray(), requestB.RejectedIds.Data.ToArray());
            Assert.Equal(requestA.ChosenMask.Data.ToArray(), requestB.ChosenMask.Data.ToArray());
            Assert.Equal(requestA.RejectedMask.Data.ToArray(), requestB.RejectedMask.Data.ToArray());

            // The preference margin BEFORE the updates. It is needed as a point of reference for
            // the condition of non-degeneracy and as that very "before" which proves
            // that the final reading is taken precisely after the update.
            var marginBeforeA = TrainingStageOrderFixture.MeasurePreferenceMargin(
                armA.Policy, requestA, armA.AdapterParameters);
            var marginBeforeB = TrainingStageOrderFixture.MeasurePreferenceMargin(
                armB.Policy, requestB, armB.AdapterParameters);

            // A consequence of the identical start: before the updates both arms are equal.
            Assert.Equal(marginBeforeA, marginBeforeB, 6);

            var teacherStage = new ProductionSupervisedTrainingStepExecutor();
            var lesson = TrainingStageOrderFixture.CreateSupervisedLesson();

            // Schedule A: first preference training, then supervised training.
            armA.PreferenceTrainer.Step(armA.TrainingBatch, PreferenceStep);
            teacherStage.Execute(armA.Session, lesson, LessonWeight, armA.AdapterParameters);

            // Schedule B: first supervised training, then preference training. The state
            // inside an arm is not reset between the stages: otherwise two independent
            // steps would be checked instead of the order of training.
            teacherStage.Execute(armB.Session, lesson, LessonWeight, armB.AdapterParameters);
            armB.PreferenceTrainer.Step(armB.TrainingBatch, PreferenceStep);

            // The final states of both arms.
            var finalDigestA = TrainingStageOrderFixture.DigestOf(armA.AdapterParameters);
            var finalDigestB = TrainingStageOrderFixture.DigestOf(armB.AdapterParameters);

            // The condition of non-degeneracy by the state: each arm really
            // trained.
            Assert.NotEqual(initialDigestA, finalDigestA);
            Assert.NotEqual(initialDigestB, finalDigestB);

            // The reading is taken in the final state. The fingerprint is taken
            // immediately before and immediately after the measurement: it
            // proves both that it was the final state that was measured and that the measurement itself
            // did not change the state.
            var digestAtReadoutA = TrainingStageOrderFixture.DigestOf(armA.AdapterParameters);
            var marginAfterA = TrainingStageOrderFixture.MeasurePreferenceMargin(
                armA.Policy, requestA, armA.AdapterParameters);
            var digestAfterReadoutA = TrainingStageOrderFixture.DigestOf(armA.AdapterParameters);
            Assert.Equal(finalDigestA, digestAtReadoutA);
            Assert.Equal(finalDigestA, digestAfterReadoutA);

            var digestAtReadoutB = TrainingStageOrderFixture.DigestOf(armB.AdapterParameters);
            var marginAfterB = TrainingStageOrderFixture.MeasurePreferenceMargin(
                armB.Policy, requestB, armB.AdapterParameters);
            var digestAfterReadoutB = TrainingStageOrderFixture.DigestOf(armB.AdapterParameters);
            Assert.Equal(finalDigestB, digestAtReadoutB);
            Assert.Equal(finalDigestB, digestAfterReadoutB);

            // The condition of non-degeneracy by the measured quantity: if the updates do not
            // move the margin itself, there is nothing to compare.
            Assert.True(
                Math.Abs(marginAfterA - marginBeforeA) > MeasuredValueMoveFloor,
                "Расписание A: отступ предпочтения не сдвинулся после обновлений, "
                + $"до {marginBeforeA:R}, после {marginAfterA:R}. Проверка выродилась.");
            Assert.True(
                Math.Abs(marginAfterB - marginBeforeB) > MeasuredValueMoveFloor,
                "Расписание B: отступ предпочтения не сдвинулся после обновлений, "
                + $"до {marginBeforeB:R}, после {marginAfterB:R}. Проверка выродилась.");

            // The raw difference of the arms is kept as an OBSERVATION. There is no assertion about its
            // sign here: the conclusion about the order did not withstand an extension
            // of the trajectory, and the gap between the arms in the original experiment was six
            // ten-thousandths.
            output.WriteLine(
                $"одинаковый запрос, конечные состояния: отступ до обновлений {marginBeforeA:R}; "
                + $"расписание A (предпочтения, затем учитель) {marginAfterA:R}; "
                + $"расписание B (учитель, затем предпочтения) {marginAfterB:R}; "
                + $"сырая разность B-A {marginAfterB - marginAfterA:R} "
                + "(наблюдение, знак не утверждается)");
            output.WriteLine(
                $"отпечатки: исходный общий {Short(initialDigestA)}; конечный A "
                + $"{Short(finalDigestA)}; конечный B {Short(finalDigestB)}; "
                + "показания сняты в конечных состояниях");
        }
        finally
        {
            TrainingStageOrderFixture.DeleteDirectoryIfExists(directoryA);
            TrainingStageOrderFixture.DeleteDirectoryIfExists(directoryB);
        }
    }

    // A short record of the fingerprint for the human-readable log of the test.
    private static string Short(string? digest)
        => digest is null
            ? "отсутствует"
            : digest[..Math.Min(12, digest.Length)];
}
