// A check of the recovery of the native trainer's already damaged memory from
// the saved readings of the accepted experiment. Work identifier TEST-COLLISION-REPAIR,
// input question Q44 of card 59.
//
// The decisive rule of this check: a growth of the preference margin with an unchanged number
// of correct positions is NOT the recovery of one more token. Twenty-two
// correct positions of one answer do not make twenty-two solved tasks.
//
// Model expense: 0 forward passes, 0 backward passes, 0 updates, 0 weight
// loads. The numbers belong to their owner and are only read here.

namespace LlmFromScratch.Tests.ExperimentFixes;

using Xunit;

/// <summary>
/// The six requirements of the card for a separate recovery check: the readability
/// of the "before" state, the answer mask and the score belonging to the state after the step,
/// a single reading of the target row, separate numbers for the target row and for the neighbour,
/// the composition of the presented lessons and the substitution of the correct previous tokens.
/// </summary>
public sealed class CollisionRepairRecoveryCoverageTests
{
    /// <summary>
    /// Requirement 1. The restored "before" state reads the assigned answer:
    /// the reading is not empty, the denominator is positive, there are twenty correct positions out of
    /// twenty-three. An empty reading would be a missing input here.
    /// </summary>
    [Fact]
    public void DamagedBeforeStateReadsAssignedAnswerWithNonEmptyResponseMask()
    {
        // The only reading of the accepted experiment.
        var snapshot = CollisionRepairRecoveryFixture.Snapshot();

        // A missing snapshot would mean a missing assigned input.
        Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

        // The damaged "before" state is observed in the untouched arm.
        var damagedTarget = CollisionRepairRecoveryFixture.Row(
            snapshot.Value!.UntreatedArm,
            CollisionRepairRecoveryFixture.TargetRowName);

        // The target row must be found in the reading of the arm.
        Assert.True(damagedTarget.IsSuccess, damagedTarget.ErrorMessage);

        // The answer mask of the damaged state must be usable.
        var mask = CollisionRepairRecoveryFixture.ValidateResponseMask(damagedTarget.Value!);

        // An unusable mask would mean that there is nothing to check in the "before" state.
        Assert.True(mask.IsSuccess, mask.ErrorMessage);

        // The denominator of the answer mask of the target row is twenty-three answer targets.
        Assert.Equal(23, damagedTarget.Value!.ResponseTargetDenominator);

        // The assigned answer is read: twenty correct positions, not an empty reading.
        Assert.Equal(20, damagedTarget.Value!.CorrectTokens);

        // The damaged state carries non-zero acquired knowledge: this is not zero to zero.
        Assert.True(damagedTarget.Value!.CorrectTokens > 0);
    }

    /// <summary>
    /// Requirement 1, the negative case. An empty reading with a denominator of zero
    /// is a diagnosis before training, not a correct zero training result, and
    /// the meter must refuse with the identification of an empty mask.
    /// </summary>
    [Fact]
    public void EmptyResponseMaskIsRefusedInsteadOfBeingReadAsZeroLearning()
    {
        // An artificial empty reading: there are no answer targets at all.
        var emptyReadout = new CollisionRepairRowReadout(
            CollisionRepairRecoveryFixture.TargetRowName, 0, 0, 0.0, 0.0, false);

        // The meter must refuse such a reading.
        var mask = CollisionRepairRecoveryFixture.ValidateResponseMask(emptyReadout);

        // An empty mask is not recognised as a usable reading.
        Assert.False(mask.IsSuccess);

        // The refusal is named precisely as an empty answer mask.
        Assert.Equal(
            CollisionRepairRecoveryFixture.EmptyResponseMaskErrorCode,
            mask.ErrorCode);

        // A corrupted reading with a score above the denominator must be rejected too.
        var overCounted = new CollisionRepairRowReadout(
            CollisionRepairRecoveryFixture.TargetRowName, 24, 23, 0.0, 0.0, false);

        // The second refusal has its own identification: the score exceeded the denominator.
        Assert.Equal(
            CollisionRepairRecoveryFixture.CorrectExceedsDenominatorErrorCode,
            CollisionRepairRecoveryFixture.ValidateResponseMask(overCounted).ErrorCode);
    }

    /// <summary>
    /// Requirement 2. The answer mask is usable for all four rows that were read, and
    /// the panel score belongs to the state AFTER the last completed step, not
    /// to the pre-step reading.
    /// </summary>
    [Fact]
    public void ResponseMaskIsValidAndScoreBelongsToStateAfterStepNotBeforeIt()
    {
        // The only reading of the accepted experiment.
        var snapshot = CollisionRepairRecoveryFixture.Snapshot();

        // The snapshot must be usable.
        Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

        // The repairing arm: this is the one in which the ten corrections were performed.
        var repaired = snapshot.Value!.RepairedArm;

        // The mask of each of the four rows that were read must be usable.
        foreach (var row in repaired.Rows)
            Assert.True(
                CollisionRepairRecoveryFixture.ValidateResponseMask(row).IsSuccess,
                $"Непригодная маска строки {row.RowName}.");

        // The panel of the target row after supervised training.
        var panel = CollisionRepairRecoveryFixture.Row(
            repaired, CollisionRepairRecoveryFixture.TargetRowName);

        // The panel must be found.
        Assert.True(panel.IsSuccess, panel.ErrorMessage);

        // Whether the score belongs to the state after the last step.
        var belongs = CollisionRepairRecoveryFixture.ValidateScoreBelongsToStateAfterStep(
            panel.Value!, repaired.Lessons);

        // The panel score must match the reading after the last lesson.
        Assert.True(belongs.IsSuccess, belongs.ErrorMessage);

        // The pre-step reading is taken from the second-to-last lesson of the arm.
        var beforeLastStep = repaired.Lessons
            .OrderBy(step => step.Lesson)
            .ToList()[repaired.Lessons.Count - 2];

        // Replacing the panel with the pre-step reading must be rejected.
        var substituted = CollisionRepairRecoveryFixture.ValidateScoreBelongsToStateAfterStep(
            new CollisionRepairRowReadout(
                CollisionRepairRecoveryFixture.TargetRowName,
                beforeLastStep.CorrectTokens,
                beforeLastStep.ResponseTargetDenominator,
                beforeLastStep.MeanLogProbabilityMargin,
                0.0,
                false),
            repaired.Lessons);

        // The pre-step score is not passed off as the outcome of training.
        Assert.False(substituted.IsSuccess);

        // The refusal is named precisely as the score belonging to the wrong state.
        Assert.Equal(
            CollisionRepairRecoveryFixture.ScoreNotFromStateAfterStepErrorCode,
            substituted.ErrorCode);
    }

    /// <summary>
    /// Requirements 3 and 4. The actual result of the target row is read once, and
    /// the numbers of the target row and of the previously known neighbour are shown SEPARATELY:
    /// recovery and retention are different questions.
    /// </summary>
    [Fact]
    public void TargetAbsAndNeighbourNegateAreReportedSeparatelyFromOneRead()
    {
        // The only reading of the accepted experiment.
        var snapshot = CollisionRepairRecoveryFixture.Snapshot();

        // The snapshot must be usable.
        Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

        // The target row before the corrections: the untouched arm.
        var targetBefore = CollisionRepairRecoveryFixture.Row(
            snapshot.Value!.UntreatedArm, CollisionRepairRecoveryFixture.TargetRowName).Value!;

        // The target row after ten corrections: the repairing arm.
        var targetAfter = CollisionRepairRecoveryFixture.Row(
            snapshot.Value!.RepairedArm, CollisionRepairRecoveryFixture.TargetRowName).Value!;

        // The target row grew from twenty out of twenty-three.
        Assert.Equal(20, targetBefore.CorrectTokens);

        // To twenty-two out of twenty-three: two correct positions were added.
        Assert.Equal(22, targetAfter.CorrectTokens);

        // The denominator of the target row is one and the same, otherwise the comparison is illegitimate.
        Assert.Equal(targetBefore.ResponseTargetDenominator, targetAfter.ResponseTargetDenominator);

        // There is no full answer even after the recovery: twenty-two is not equal to twenty-three.
        Assert.False(targetAfter.WholeAnswerExact);

        // The previously known neighbour before the corrections.
        var neighbourBefore = CollisionRepairRecoveryFixture.Row(
            snapshot.Value!.UntreatedArm, CollisionRepairRecoveryFixture.NeighbourRowName).Value!;

        // The previously known neighbour after the corrections.
        var neighbourAfter = CollisionRepairRecoveryFixture.Row(
            snapshot.Value!.RepairedArm, CollisionRepairRecoveryFixture.NeighbourRowName).Value!;

        // The neighbour has its own denominator: seventeen answer targets, not twenty-three.
        Assert.Equal(17, neighbourAfter.ResponseTargetDenominator);

        // At the end of the repairing arm the neighbour is correct in one position out of seventeen.
        Assert.Equal(1, neighbourAfter.CorrectTokens);

        // In the untouched arm the neighbour was correct in two positions: retention got worse.
        Assert.Equal(2, neighbourBefore.CorrectTokens);

        // The directions of the two rows are opposite: the target one grew, the neighbour dropped.
        Assert.True(
            targetAfter.CorrectTokens > targetBefore.CorrectTokens
            && neighbourAfter.CorrectTokens < neighbourBefore.CorrectTokens,
            "Восстановление целевой строки и удержание соседа обязаны остаться разными вопросами.");

        // The denominators of the two rows are different, so their scores must not be added into one verdict.
        Assert.NotEqual(targetAfter.ResponseTargetDenominator, neighbourAfter.ResponseTargetDenominator);

        // The readings of the accepted experiment were read from disk exactly once.
        Assert.Equal(1, CollisionRepairRecoveryFixture.AcceptedSourceReadCount);
    }

    /// <summary>
    /// The main invariant of the work. From lesson 93 to lesson 100 the number of correct positions
    /// stays at twenty-two out of twenty-three, while the margin grows from 0.15153813 to
    /// 0.50870526. A growth of the margin with an unchanged score is a gain only along the
    /// preference axis, and it is NOT the recovery of one more token.
    /// </summary>
    [Fact]
    public void MarginGrowthWithUnchangedCorrectCountIsNotRecoveryOfAnotherToken()
    {
        // The only reading of the accepted experiment.
        var snapshot = CollisionRepairRecoveryFixture.Snapshot();

        // The snapshot must be usable.
        Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

        // The lessons of the repairing arm in ascending order of their numbers.
        var lessons = snapshot.Value!.RepairedArm.Lessons.OrderBy(step => step.Lesson).ToList();

        // The start of the window: lesson ninety-three, where the score has already returned to twenty-two.
        var windowStart = lessons.Single(step => step.Lesson == 93);

        // The end of the window: the hundredth lesson, the last one completed in this arm.
        var windowEnd = lessons.Single(step => step.Lesson == 100);

        // Inside the whole window the number of correct positions does not change at any lesson.
        foreach (var step in lessons.Where(step => step.Lesson is >= 93 and <= 100))
        {
            // There are exactly twenty-two correct positions at each lesson of the window.
            Assert.Equal(22, step.CorrectTokens);

            // The denominator of the answer mask is unchanged: twenty-three answer targets.
            Assert.Equal(23, step.ResponseTargetDenominator);
        }

        // The margin grew over the same window, that is, the preference axis really did improve.
        Assert.True(
            windowEnd.MeanLogProbabilityMargin > windowStart.MeanLogProbabilityMargin,
            "Окно выбрано неверно: отступ обязан вырасти, иначе инвариант не проверяется.");

        // The verdict on the window according to the meter.
        var verdict = CollisionRepairRecoveryFixture.ClassifyLessonWindow(windowStart, windowEnd);

        // A verdict must be obtained.
        Assert.True(verdict.IsSuccess, verdict.ErrorMessage);

        // A growth of the margin with an unchanged score is called only a preference gain.
        Assert.Equal(CollisionRepairWindowVerdict.PreferenceGainOnly, verdict.Value);

        // And it is not called the recovery of one more token, however much the margin grows.
        Assert.NotEqual(CollisionRepairWindowVerdict.TokenRecovered, verdict.Value);

        // A real recovery of tokens is visible in the number: lesson 92 gives twenty-one.
        var realRecovery = CollisionRepairRecoveryFixture.ClassifyLessonWindow(
            lessons.Single(step => step.Lesson == 91),
            lessons.Single(step => step.Lesson == 93));

        // Where the score really did grow, the verdict is called a recovery.
        Assert.Equal(CollisionRepairWindowVerdict.TokenRecovered, realRecovery.Value);

        // The exact margin is deliberately not fixed as an expectation for new training:
        // what is asserted is the relation of the values, not the value at the end of the window itself.
        Assert.True(windowEnd.MeanLogProbabilityMargin > 0.0);
    }

    /// <summary>
    /// Requirements 5 and 6. The composition of the presented lessons is shown explicitly: the corruption takes
    /// ten lessons, there are also ten corrections, and the neighbouring rows were not
    /// presented in the lessons. The score is obtained with the correct previous tokens substituted, that is,
    /// it is not a free output of the model.
    /// </summary>
    [Fact]
    public void PresentedLessonRowsAreNamedAndCountsAreTeacherForcedNotFreeGeneration()
    {
        // The only reading of the accepted experiment.
        var snapshot = CollisionRepairRecoveryFixture.Snapshot();

        // The snapshot must be usable.
        Assert.True(snapshot.IsSuccess, snapshot.ErrorMessage);

        // The lessons of the repairing arm in ascending order of their numbers.
        var lessons = snapshot.Value!.RepairedArm.Lessons.OrderBy(step => step.Lesson).ToList();

        // There are exactly one hundred lessons in the arm.
        Assert.Equal(100, lessons.Count);

        // The wrong text was presented in exactly ten lessons.
        var staleLessons = lessons
            .Where(step => step.PresentedText == CollisionRepairRecoveryFixture.StaleLessonText)
            .ToList();

        // The corruption batch is ten lessons.
        Assert.Equal(10, staleLessons.Count);

        // The corruption runs without gaps and ends at the ninetieth lesson.
        Assert.Equal(81, staleLessons.Min(step => step.Lesson));

        // The last wrong lesson is the ninetieth; after it come only corrections.
        Assert.Equal(90, staleLessons.Max(step => step.Lesson));

        // After the corruption exactly ten corrective lessons were presented.
        Assert.Equal(
            10,
            lessons.Count(step =>
                step.Lesson > 90
                && step.PresentedText == CollisionRepairRecoveryFixture.CorrectedLessonText));

        // There are no other labels of the presented text in the arm.
        Assert.All(lessons, step => Assert.Contains(
            step.PresentedText,
            new[]
            {
                CollisionRepairRecoveryFixture.CorrectedLessonText,
                CollisionRepairRecoveryFixture.StaleLessonText
            }));

        // The neighbouring rows were not presented in the lessons: the curve has a single trained denominator.
        Assert.All(lessons, step => Assert.Equal(23, step.ResponseTargetDenominator));

        // The margin of the neighbour is nevertheless recorded at each lesson: it is observed, not trained.
        Assert.All(lessons, step => Assert.True(step.NeighbourNegateHeldoutMargin < 0.0));

        // The score of the target row is obtained with the correct previous tokens substituted.
        var panel = CollisionRepairRecoveryFixture.Row(
            snapshot.Value!.RepairedArm, CollisionRepairRecoveryFixture.TargetRowName).Value!;

        // The flag of a full match of the answer is false, because twenty-two is less than twenty-three.
        Assert.False(panel.TeacherForcedResponseExact);

        // The full answer and the number of correct positions are consistent with each other.
        Assert.Equal(panel.WholeAnswerExact, panel.TeacherForcedResponseExact);

        // So the number of correct positions is not a free output and does not carry over to one.
        Assert.True(panel.CorrectTokens < panel.ResponseTargetDenominator);
    }
}
