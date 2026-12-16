// The descriptor and the meter of the recovery of the native trainer's already damaged memory.
// Work identifier: TEST-COLLISION-REPAIR, input question Q44 of card 59.
// There is no model here, no trainer, no vocabulary and no access to weights: the subject
// of the check is the saved readings of the accepted experiment, which are read once.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using System.Text.Json;

/// <summary>
/// One reading of one row of the task: how many answer tokens are guessed, what
/// the denominator of the answer mask is, what the mean logarithmic preference margin
/// is and whether the answer was guessed in full.
/// </summary>
internal sealed record CollisionRepairRowReadout(
    string RowName,
    int CorrectTokens,
    int ResponseTargetDenominator,
    double MeanLogProbabilityMargin,
    double ChosenNegativeLogLikelihood,
    bool TeacherForcedResponseExact)
{
    /// <summary>A full answer: all the answer tokens are correct, the denominator is non-zero.</summary>
    internal bool WholeAnswerExact
        // An answer counts as full only with a non-zero denominator and a full match.
        => ResponseTargetDenominator > 0 && CorrectTokens == ResponseTargetDenominator;
}

/// <summary>
/// One lesson of an arm: its number, which text was presented, what the reading of the target
/// row showed after this lesson and what the margin of the previously known neighbour is.
/// </summary>
internal sealed record CollisionRepairLessonStep(
    int Lesson,
    string PresentedText,
    int CorrectTokens,
    int ResponseTargetDenominator,
    double MeanLogProbabilityMargin,
    double NeighbourNegateHeldoutMargin);

/// <summary>
/// One arm of the accepted experiment: its name, the four row readings after supervised
/// training and the full curve of the presented lessons.
/// </summary>
internal sealed record CollisionRepairArmReadout(
    string ArmName,
    IReadOnlyList<CollisionRepairRowReadout> Rows,
    IReadOnlyList<CollisionRepairLessonStep> Lessons);

/// <summary>A snapshot of the accepted experiment: the untouched arm and the repairing arm.</summary>
internal sealed record CollisionRepairAcceptedSnapshot(
    CollisionRepairArmReadout UntreatedArm,
    CollisionRepairArmReadout RepairedArm);

/// <summary>
/// The verdict on a lesson window. It separates two different questions: whether a new correct
/// token appeared and whether the preference margin grew.
/// </summary>
internal enum CollisionRepairWindowVerdict
{
    /// <summary>Neither the number of correct tokens nor the margin changed.</summary>
    NoChange,

    /// <summary>New correct tokens appeared: this is exactly the recovery of the answer.</summary>
    TokenRecovered,

    /// <summary>There are fewer correct tokens: the answer is lost, not recovered.</summary>
    TokenLost,

    /// <summary>
    /// The margin grew, but not a single new correct token appeared. This is a gain
    /// only along the preference axis; it is not the recovery of one more token.
    /// </summary>
    PreferenceGainOnly
}

/// <summary>
/// The reading of the accepted experiment and the recovery meters. All the values belong
/// to their owner and are only read here: nothing is re-measured and nothing is recomputed.
/// </summary>
internal static class CollisionRepairRecoveryFixture
{
    /// <summary>Refusal: the directory of the accepted experiment is not found from the launch location.</summary>
    internal const string AcceptedSourceNotFoundErrorCode =
        "COLLISION_REPAIR_ACCEPTED_SOURCE_NOT_FOUND";

    /// <summary>Refusal: the answer mask is empty, the denominator equals zero.</summary>
    internal const string EmptyResponseMaskErrorCode =
        "COLLISION_REPAIR_EMPTY_RESPONSE_MASK";

    /// <summary>Refusal: there are more correct tokens than answer targets.</summary>
    internal const string CorrectExceedsDenominatorErrorCode =
        "COLLISION_REPAIR_CORRECT_EXCEEDS_DENOMINATOR";

    /// <summary>Refusal: the score is not taken from the state after the last step.</summary>
    internal const string ScoreNotFromStateAfterStepErrorCode =
        "COLLISION_REPAIR_SCORE_NOT_FROM_STATE_AFTER_STEP";

    /// <summary>Refusal: the boundaries of the lesson window are not given in ascending order.</summary>
    internal const string LessonWindowNotOrderedErrorCode =
        "COLLISION_REPAIR_LESSON_WINDOW_NOT_ORDERED";

    /// <summary>The name of the target row of the task, the one the lessons restore.</summary>
    internal const string TargetRowName = "Abs";

    /// <summary>The name of the previously known neighbour, which the lessons did not present.</summary>
    internal const string NeighbourRowName = "Negate";

    /// <summary>The label of a lesson that presented the correct text of the target row.</summary>
    internal const string CorrectedLessonText = "corrected";

    /// <summary>The label of a lesson that presented the wrong text of the target row.</summary>
    internal const string StaleLessonText = "stale";

    // The order of the four rows in the saved readings of the accepted experiment.
    // It is set by the experiment itself and is only given human names here.
    private static readonly string[] RowNamesInReadoutOrder =
        { "Abs", "Magnitude", "Sign", "Negate" };

    // The counter of readings of the accepted experiment: the card requires it to be read once.
    private static int _acceptedSourceReadCount;

    // A deferred single reading: the first request reads, the rest take the ready result.
    private static readonly Lazy<OperationResult<CollisionRepairAcceptedSnapshot>> LazySnapshot =
        new(ReadAcceptedSourceOnce, isThreadSafe: true);

    /// <summary>How many times the saved readings were read from disk.</summary>
    internal static int AcceptedSourceReadCount
        // The current value of the reading counter is returned without changing it.
        => Volatile.Read(ref _acceptedSourceReadCount);

    /// <summary>The snapshot of the accepted experiment; the reading from disk is performed once.</summary>
    internal static OperationResult<CollisionRepairAcceptedSnapshot> Snapshot()
        // The deferred value guarantees that the files are read no more than once.
        => LazySnapshot.Value;

    /// <summary>
    /// The check of the answer mask: the denominator must be positive, and the number
    /// of correct tokens must lie within the denominator. An empty mask is a diagnosis before
    /// training, not a zero training result.
    /// </summary>
    internal static OperationResult<bool> ValidateResponseMask(CollisionRepairRowReadout readout)
    {
        // An absent reading must not be interpreted as a measured zero.
        if (readout is null)
            return OperationResult<bool>.Fail(
                "Чтение строки отсутствует: это отказ измерителя, а не нулевой результат.",
                EmptyResponseMaskErrorCode);

        // An empty answer mask means that there was nothing to check.
        if (readout.ResponseTargetDenominator <= 0)
            return OperationResult<bool>.Fail(
                $"Ответная маска строки {readout.RowName} пуста: знаменатель " +
                $"{readout.ResponseTargetDenominator}. Пустое чтение — диагноз до обучения.",
                EmptyResponseMaskErrorCode);

        // A negative number of correct tokens is impossible in any reading.
        if (readout.CorrectTokens < 0)
            return OperationResult<bool>.Fail(
                $"У строки {readout.RowName} отрицательное число верных позиций " +
                $"{readout.CorrectTokens}.",
                CorrectExceedsDenominatorErrorCode);

        // There cannot be more correct tokens than answer targets in the mask.
        if (readout.CorrectTokens > readout.ResponseTargetDenominator)
            return OperationResult<bool>.Fail(
                $"У строки {readout.RowName} верных позиций {readout.CorrectTokens} " +
                $"больше знаменателя {readout.ResponseTargetDenominator}.",
                CorrectExceedsDenominatorErrorCode);

        // The mask is not empty and the score lies within the denominator: the reading is usable.
        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// The check of which state the score belongs to: the panel after training must match
    /// the reading of the LAST completed lesson, not the pre-step reading.
    /// </summary>
    internal static OperationResult<bool> ValidateScoreBelongsToStateAfterStep(
        CollisionRepairRowReadout panelAfterLastStep,
        IReadOnlyList<CollisionRepairLessonStep> lessons)
    {
        // Without a panel there is nothing to compare, so this is a refusal of the meter.
        if (panelAfterLastStep is null)
            return OperationResult<bool>.Fail(
                "Панель после обучения отсутствует.",
                ScoreNotFromStateAfterStepErrorCode);

        // Without a lesson curve it is impossible to prove which state the score belongs to.
        if (lessons is null || lessons.Count == 0)
            return OperationResult<bool>.Fail(
                "Кривая уроков пуста: принадлежность счёта недоказуема.",
                ScoreNotFromStateAfterStepErrorCode);

        // The state after the step is the completed lesson with the last number.
        var stateAfterLastStep = lessons.OrderBy(step => step.Lesson).Last();

        // The number of correct tokens of the panel must match the last lesson.
        if (panelAfterLastStep.CorrectTokens != stateAfterLastStep.CorrectTokens)
            return OperationResult<bool>.Fail(
                $"Счёт панели {panelAfterLastStep.CorrectTokens} не совпал с состоянием " +
                $"после урока {stateAfterLastStep.Lesson} ({stateAfterLastStep.CorrectTokens}).",
                ScoreNotFromStateAfterStepErrorCode);

        // The denominator of the answer mask must match: otherwise different target maps are compared.
        if (panelAfterLastStep.ResponseTargetDenominator != stateAfterLastStep.ResponseTargetDenominator)
            return OperationResult<bool>.Fail(
                $"Знаменатель панели {panelAfterLastStep.ResponseTargetDenominator} не совпал " +
                $"со знаменателем урока {stateAfterLastStep.ResponseTargetDenominator}.",
                ScoreNotFromStateAfterStepErrorCode);

        // The margin of the panel must match the margin of the last lesson within the precision of the record.
        if (Math.Abs(panelAfterLastStep.MeanLogProbabilityMargin
                     - stateAfterLastStep.MeanLogProbabilityMargin) > 1e-7)
            return OperationResult<bool>.Fail(
                $"Отступ панели {panelAfterLastStep.MeanLogProbabilityMargin} не совпал " +
                $"с отступом после урока {stateAfterLastStep.Lesson} " +
                $"({stateAfterLastStep.MeanLogProbabilityMargin}): счёт взят не у состояния после шага.",
                ScoreNotFromStateAfterStepErrorCode);

        // All three features matched: the score belongs to the state after the last step.
        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// The verdict on a lesson window. The decisive rule of the work: a growth of the margin with an unchanged
    /// number of correct positions is a preference gain, NOT the recovery of one more
    /// token. A recovery is named only by the number of correct tokens.
    /// </summary>
    internal static OperationResult<CollisionRepairWindowVerdict> ClassifyLessonWindow(
        CollisionRepairLessonStep windowStart,
        CollisionRepairLessonStep windowEnd)
    {
        // Without both boundaries the window is not defined.
        if (windowStart is null || windowEnd is null)
            return OperationResult<CollisionRepairWindowVerdict>.Fail(
                "Границы окна уроков не заданы.",
                LessonWindowNotOrderedErrorCode);

        // The end of the window must come after the start, otherwise the direction of the change is unknown.
        if (windowEnd.Lesson <= windowStart.Lesson)
            return OperationResult<CollisionRepairWindowVerdict>.Fail(
                $"Окно задано не по возрастанию: начало {windowStart.Lesson}, " +
                $"конец {windowEnd.Lesson}.",
                LessonWindowNotOrderedErrorCode);

        // Comparing the number of correct tokens is allowed only with one and the same denominator.
        if (windowStart.ResponseTargetDenominator != windowEnd.ResponseTargetDenominator)
            return OperationResult<CollisionRepairWindowVerdict>.Fail(
                $"Знаменатели окна различны: {windowStart.ResponseTargetDenominator} " +
                $"и {windowEnd.ResponseTargetDenominator}.",
                LessonWindowNotOrderedErrorCode);

        // The change in the number of correct answer tokens over the window.
        var correctDelta = windowEnd.CorrectTokens - windowStart.CorrectTokens;

        // A loss of correct tokens is called a loss even if the margin grew at the same time.
        if (correctDelta < 0)
            return OperationResult<CollisionRepairWindowVerdict>.Ok(
                CollisionRepairWindowVerdict.TokenLost);

        // Only the appearance of new correct tokens is called a recovery of the answer.
        if (correctDelta > 0)
            return OperationResult<CollisionRepairWindowVerdict>.Ok(
                CollisionRepairWindowVerdict.TokenRecovered);

        // The change of the preference margin over the same window.
        var marginDelta = windowEnd.MeanLogProbabilityMargin - windowStart.MeanLogProbabilityMargin;

        // A grown margin with an unchanged score remains only a preference gain.
        if (marginDelta > 0)
            return OperationResult<CollisionRepairWindowVerdict>.Ok(
                CollisionRepairWindowVerdict.PreferenceGainOnly);

        // Neither the tokens nor the margin improved: there is no change.
        return OperationResult<CollisionRepairWindowVerdict>.Ok(
            CollisionRepairWindowVerdict.NoChange);
    }

    /// <summary>The reading of a row of the arm by its human name.</summary>
    internal static OperationResult<CollisionRepairRowReadout> Row(
        CollisionRepairArmReadout arm,
        string rowName)
    {
        // Without an arm there is nowhere to look for the row.
        if (arm is null)
            return OperationResult<CollisionRepairRowReadout>.Fail(
                "Плечо не задано.",
                AcceptedSourceNotFoundErrorCode);

        // The row is looked up by its exact human name from the reading order.
        var found = arm.Rows.FirstOrDefault(row => row.RowName == rowName);

        // A missing row is a refusal, not an empty reading.
        return found is null
            ? OperationResult<CollisionRepairRowReadout>.Fail(
                $"Строка {rowName} в плече {arm.ArmName} не найдена.",
                AcceptedSourceNotFoundErrorCode)
            : OperationResult<CollisionRepairRowReadout>.Ok(found);
    }

    // ── The only reading of the saved readings ───────────────────────────────

    // Reading the accepted experiment from disk: performed exactly once per process.
    private static OperationResult<CollisionRepairAcceptedSnapshot> ReadAcceptedSourceOnce()
    {
        // A mark that the reading took place: the counter makes it possible to prove that it happened once.
        Interlocked.Increment(ref _acceptedSourceReadCount);

        // Looking up the directory of the accepted experiment on recovery after a corruption at the very end.
        var directory = AcceptedSourceDirectory();

        // Without the directory there is nothing to read: this is a concrete missing input.
        if (directory is null)
            return OperationResult<CollisionRepairAcceptedSnapshot>.Fail(
                "Каталог принятого опыта CDG18/results-01 не найден от места запуска.",
                AcceptedSourceNotFoundErrorCode);

        // The path to the saved panels and arms of the accepted experiment.
        var probePath = Path.Combine(directory, "n63c-probe.json");

        // The path to the curve of the untouched arm, where the batch stands at the very end.
        var untreatedCurvePath = Path.Combine(directory, "A_batch_at_very_end", "dose-curve.json");

        // The path to the curve of the repairing arm, where ten corrections follow the corruption.
        var repairedCurvePath = Path.Combine(directory, "B_batch_then_ten_fixes", "dose-curve.json");

        // Each of the three inputs must exist, otherwise it is a missing input.
        foreach (var required in new[] { probePath, untreatedCurvePath, repairedCurvePath })
            if (!File.Exists(required))
                return OperationResult<CollisionRepairAcceptedSnapshot>.Fail(
                    $"Назначенный вход отсутствует: {required}.",
                    AcceptedSourceNotFoundErrorCode);

        // Parsing the saved panels and arms of the accepted experiment.
        using var probe = JsonDocument.Parse(File.ReadAllText(probePath));

        // The array of arms of the accepted experiment: the untouched one and the repairing one.
        var arms = probe.RootElement.GetProperty("arms");

        // The untouched arm is named in the readings as the batch at the very end.
        var untreated = ArmByName(arms, "A_batch_at_very_end", untreatedCurvePath);

        // The repairing arm is named as the batch followed by ten corrections.
        var repaired = ArmByName(arms, "B_batch_then_ten_fixes", repairedCurvePath);

        // Any arm that is not found makes the snapshot unusable.
        if (untreated is null || repaired is null)
            return OperationResult<CollisionRepairAcceptedSnapshot>.Fail(
                "В показаниях принятого опыта не найдено одно из двух назначенных плеч.",
                AcceptedSourceNotFoundErrorCode);

        // The snapshot is assembled: both arms carry four row readings and their own lesson curve.
        return OperationResult<CollisionRepairAcceptedSnapshot>.Ok(
            new CollisionRepairAcceptedSnapshot(untreated, repaired));
    }

    // Assembling one arm: its four row readings after supervised training and its curve.
    private static CollisionRepairArmReadout? ArmByName(
        JsonElement arms,
        string armName,
        string curvePath)
    {
        // Walking through the arms until the name declared by the experiment itself matches.
        foreach (var arm in arms.EnumerateArray())
        {
            // The name of the arm in the saved readings.
            if (arm.GetProperty("arm").GetString() != armName)
                continue;

            // The four row readings after supervised training, in the order of the experiment itself.
            var rows = arm.GetProperty("afterSft")
                .EnumerateArray()
                .Select((row, index) => new CollisionRepairRowReadout(
                    // The human name of the row is taken from the declared reading order.
                    RowNamesInReadoutOrder[index],
                    // The number of guessed answer tokens with the correct previous ones substituted.
                    row.GetProperty("chosenCorrectTokens").GetInt32(),
                    // The denominator of the answer mask: how many answer targets were checked.
                    row.GetProperty("chosenTargetDenominator").GetInt32(),
                    // The mean logarithmic margin of the chosen answer over the rejected one.
                    row.GetProperty("margin").GetDouble(),
                    // Minus the mean log-likelihood of the chosen answer.
                    row.GetProperty("chosenNll").GetDouble(),
                    // The flag of a full match of the answer with the correct previous tokens substituted.
                    row.GetProperty("teacherForcedResponseExact").GetBoolean()))
                .ToList();

            // Parsing the lesson curve of this arm.
            using var curve = JsonDocument.Parse(File.ReadAllText(curvePath));

            // Each lesson carries the presented text and the reading of the target row after it.
            var lessons = curve.RootElement
                .EnumerateArray()
                .Select(step => new CollisionRepairLessonStep(
                    // The number of the lesson in the training stream of this arm.
                    step.GetProperty("lesson").GetInt32(),
                    // The label of the presented text: correct or wrong.
                    step.GetProperty("text").GetString() ?? string.Empty,
                    // The correct answer tokens of the target row after this lesson.
                    step.GetProperty("chosenCorrectTokens").GetInt32(),
                    // The denominator of the answer mask of the target row.
                    step.GetProperty("denominator").GetInt32(),
                    // The margin of the target row after this lesson.
                    step.GetProperty("meanLogPMargin").GetDouble(),
                    // The margin of the third observed neighbour: this is the previously known Negate.
                    step.GetProperty("heldoutMarginThree").GetDouble()))
                .ToList();

            // The arm is fully assembled.
            return new CollisionRepairArmReadout(armName, rows, lessons);
        }

        // There is no arm with this name in the readings.
        return null;
    }

    // Climbing from the build folder to the repository root and descending into the directory of the accepted experiment.
    private static string? AcceptedSourceDirectory()
    {
        // The search starts from the directory from which the test assembly is launched.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb continues while there is a parent directory.
        while (current is not null)
        {
            // The repository root is identified by the solution file.
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return Path.Combine(
                    current.FullName,
                    "experiments-v2",
                    "RP01-MICRO",
                    "CDG18",
                    "results-01");

            // One step up the directory tree.
            current = current.Parent;
        }

        // The repository root is not found: the path to the accepted experiment is unknown.
        return null;
    }
}
