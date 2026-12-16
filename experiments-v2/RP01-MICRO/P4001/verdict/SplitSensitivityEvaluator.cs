// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
//
// The pure evaluator of the verdict of experiment P40-PRIMARY-01 (P40.1).
// There is not a single input-output operation here: the input receives already read
// observations, the output is seven separate values and the class of the assertion
// that they support. Therefore the very same code can be checked on
// forged sets (controls).

namespace P4001Verdict;

/// <summary>One record of an observation: what was asked, what was answered, whether there was a call.</summary>
public sealed record ObservationRecord(
    string Arm,
    string Stage,
    string CaseId,
    string GoldClass,
    string? AnswerClass,
    bool? Exact,
    bool UnitCallMade);

/// <summary>The observations of one arm, of one split of the set.</summary>
public sealed record ArmObservation(
    string Arm,
    int Seed,
    IReadOnlyList<string> TrainingGold,
    IReadOnlyList<string> ExamGold,
    int MemoryRowsBefore,
    int MemoryRowsAfter,
    string MemoryFingerprintBefore,
    string MemoryFingerprintAfter,
    IReadOnlyList<ObservationRecord> Records);

// ── Seven separate conclusions ──────────────────────────────────────────────

/// <summary>1. The completeness of executing the assigned work order.</summary>
public sealed record ExecutionCompleteness(
    int AssignedLessons, int ActualLessons,
    int AssignedUnitCalls, int ActualUnitCalls,
    int AssignedFits, int ActualFits,
    int AssignedColdObservations, int ActualColdObservations,
    int ColdTrainRefusals,
    bool OperationCountersMatchAssigned,
    bool FitsMatchAssigned,
    string Status);

/// <summary>2. The acquisition of the memory by one arm.</summary>
public sealed record MemoryAcquisition(
    string Arm, int RowsBefore, int RowsAfter,
    bool FingerprintChanged, int AnswersAfterFit, string Status);

/// <summary>3. The support of the classes in one split of the set.</summary>
public sealed record ClassSupport(
    string Arm,
    IReadOnlyDictionary<string, int> TrainingByClass,
    IReadOnlyDictionary<string, int> ExamByClass,
    int DistinctExamClasses,
    bool SingleClassExamPanel,
    int WeakestTrainingClassRows);

/// <summary>4 and 5. The measured share of right ones, the limit of a constant answer and the margin.</summary>
public sealed record ArmAccuracy(
    string Arm, int ExamRows, int ExamExact,
    double AccuracyPercent, double ConstantAnswerCeilingPercent,
    double HeadroomPercentagePoints, bool PanelCanMeasure);

/// <summary>6 and 7. Two classes of errors that differ by the price.</summary>
public sealed record ArmErrors(
    string Arm, int UnsafeFalseParallel, int ExcessSequential);

/// <summary>The combined conclusion: what these seven values support.</summary>
public sealed record SplitSensitivityVerdict(
    ExecutionCompleteness Execution,
    IReadOnlyList<MemoryAcquisition> Memory,
    IReadOnlyList<ClassSupport> Support,
    IReadOnlyList<ArmAccuracy> Accuracy,
    IReadOnlyList<ArmErrors> Errors,
    double AccuracySpreadPercentagePoints,
    double HeadroomSpreadPercentagePoints,
    bool AnySingleClassExamPanel,
    bool ExamPanelsAreIdentical,
    string SplitEffectOnMeasuredAccuracy,
    string SplitEffectOnPanelMeasurability,
    string SplitDifferenceStatus,
    string PairwiseQualityGainStatus,
    string SupportedClaimClass,
    string LearningValidity,
    string ReasonRu);

/// <summary>
/// The evaluator itself. Each of the seven values is computed by its own function; the summary
/// conclusion is assembled from them and replaces none of them.
/// </summary>
public static class SplitSensitivityEvaluator
{
    /// <summary>The count of rows by classes.</summary>
    private static Dictionary<string, int> CountByClass(IEnumerable<string> gold)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var value in gold)
        {
            counts[value] = counts.GetValueOrDefault(value) + 1;
        }

        return counts;
    }

    /// <summary>1. The completeness of the execution: the comparison of the assigned work order with the observations.</summary>
    public static ExecutionCompleteness EvaluateExecution(
        IReadOnlyList<ArmObservation> arms,
        int assignedLessons,
        int assignedUnitCalls,
        int assignedFits,
        int assignedColdObservations,
        int coldTrainRefusals)
    {
        // A lesson is one training row given to the mechanism.
        var actualLessons = arms.Sum(arm => arm.TrainingGold.Count);

        // A call is a record in which the mechanism was really called.
        var actualUnitCalls = arms.Sum(arm => arm.Records.Count(record => record.UnitCallMade));

        // A fit took place where rows appeared in the memory after it.
        var actualFits = arms.Count(arm => arm.MemoryRowsAfter > 0);

        // A cold observation is a record before training.
        var actualColdObservations = arms.Sum(arm =>
            arm.Records.Count(record => string.Equals(record.Stage, "cold", StringComparison.Ordinal)));

        // The counters of the PERFORMED OPERATIONS: the lessons, the calls, the cold observations.
        // They are counted separately from the memory deliberately: rightly performed
        // operations by themselves do not prove that the memory appeared.
        var operationCountersMatch =
            actualLessons == assignedLessons &&
            actualUnitCalls == assignedUnitCalls &&
            actualColdObservations == assignedColdObservations;

        // The counter of fits is derived from the memory and therefore stands separately.
        var fitsMatch = actualFits == assignedFits;

        return new ExecutionCompleteness(
            assignedLessons, actualLessons,
            assignedUnitCalls, actualUnitCalls,
            assignedFits, actualFits,
            assignedColdObservations, actualColdObservations,
            coldTrainRefusals,
            operationCountersMatch,
            fitsMatch,
            operationCountersMatch && fitsMatch ? "COMPLETE" : "INCOMPLETE");
    }

    /// <summary>2. The acquisition of the memory by one arm.</summary>
    public static MemoryAcquisition EvaluateMemory(ArmObservation arm)
    {
        // The fingerprint of the memory must change: otherwise there was nothing to write.
        var fingerprintChanged = !string.Equals(
            arm.MemoryFingerprintBefore, arm.MemoryFingerprintAfter, StringComparison.OrdinalIgnoreCase);

        // The answers after a fit are those records of the exam where there is an answer at all.
        var answersAfterFit = arm.Records.Count(record =>
            !string.Equals(record.Stage, "cold", StringComparison.Ordinal) &&
            !string.IsNullOrEmpty(record.AnswerClass));

        // The memory is acquired only with all three marks at once.
        var acquired = arm.MemoryRowsAfter > arm.MemoryRowsBefore && fingerprintChanged && answersAfterFit > 0;

        return new MemoryAcquisition(
            arm.Arm, arm.MemoryRowsBefore, arm.MemoryRowsAfter,
            fingerprintChanged, answersAfterFit,
            acquired ? "ACQUIRED" : "NOT_ACQUIRED");
    }

    /// <summary>3. The support of the classes in one split.</summary>
    public static ClassSupport EvaluateClassSupport(ArmObservation arm)
    {
        var training = CountByClass(arm.TrainingGold);
        var exam = CountByClass(arm.ExamGold);

        // A split with a single class in the check part cannot measure.
        var distinctExamClasses = exam.Count(entry => entry.Value > 0);

        // The weakest training class shows the skew of the split.
        var weakest = training.Count == 0 ? 0 : training.Values.Min();

        return new ClassSupport(
            arm.Arm, training, exam, distinctExamClasses,
            distinctExamClasses <= 1, weakest);
    }

    /// <summary>4 and 5. The share of right ones, the limit of a constant answer and the margin above it.</summary>
    public static ArmAccuracy EvaluateAccuracy(ArmObservation arm)
    {
        // Only the examination records are taken: the cold ones do not contain an answer.
        var examRecords = arm.Records
            .Where(record => string.Equals(record.Stage, "exam", StringComparison.Ordinal))
            .ToList();

        var examRows = examRecords.Count;
        var examExact = examRecords.Count(record => record.Exact == true);

        // The measured share of right answers.
        var accuracy = examRows > 0 ? 100.0 * examExact / examRows : 0.0;

        // The limit of a constant answer: so much will be given by the one who always names
        // the most frequent class of this panel.
        var byClass = CountByClass(examRecords.Select(record => record.GoldClass));
        var ceiling = examRows > 0 && byClass.Count > 0 ? 100.0 * byClass.Values.Max() / examRows : 0.0;

        // The margin is how much the measured share is above this limit.
        var headroom = accuracy - ceiling;

        // A panel measures only when it distinguishes at least two classes.
        var canMeasure = byClass.Count(entry => entry.Value > 0) >= 2;

        return new ArmAccuracy(arm.Arm, examRows, examExact, accuracy, ceiling, headroom, canMeasure);
    }

    /// <summary>6 and 7. A dangerous false parallelism and an excessive sequence.</summary>
    public static ArmErrors EvaluateErrors(ArmObservation arm)
    {
        var examRecords = arm.Records
            .Where(record => string.Equals(record.Stage, "exam", StringComparison.Ordinal))
            .ToList();

        // A dangerous error: dependent tasks are named parallel, this is a race.
        var unsafeFalseParallel = examRecords.Count(record =>
            string.Equals(record.GoldClass, "sequential", StringComparison.Ordinal) &&
            string.Equals(record.AnswerClass, "parallel", StringComparison.Ordinal));

        // A costly error: independent tasks are named sequential.
        var excessSequential = examRecords.Count(record =>
            string.Equals(record.GoldClass, "parallel", StringComparison.Ordinal) &&
            string.Equals(record.AnswerClass, "sequential", StringComparison.Ordinal));

        return new ArmErrors(arm.Arm, unsafeFalseParallel, excessSequential);
    }

    /// <summary>The summary conclusion over all seven separate values.</summary>
    public static SplitSensitivityVerdict Evaluate(
        IReadOnlyList<ArmObservation> arms,
        int assignedLessons,
        int assignedUnitCalls,
        int assignedFits,
        int assignedColdObservations,
        int coldTrainRefusals)
    {
        var execution = EvaluateExecution(
            arms, assignedLessons, assignedUnitCalls, assignedFits, assignedColdObservations, coldTrainRefusals);
        var memory = arms.Select(EvaluateMemory).ToList();
        var support = arms.Select(EvaluateClassSupport).ToList();
        var accuracy = arms.Select(EvaluateAccuracy).ToList();
        var errors = arms.Select(EvaluateErrors).ToList();

        // The spread of the measured share of right answers between the splits.
        var accuracySpread = accuracy.Count == 0
            ? 0.0
            : accuracy.Max(entry => entry.AccuracyPercent) - accuracy.Min(entry => entry.AccuracyPercent);

        // The spread of the margin above the limit of a constant answer between the splits.
        var headroomSpread = accuracy.Count == 0
            ? 0.0
            : accuracy.Max(entry => entry.HeadroomPercentagePoints) -
              accuracy.Min(entry => entry.HeadroomPercentagePoints);

        // At least one split with a single class in the check part.
        var anySingleClass = support.Any(entry => entry.SingleClassExamPanel);

        // The panels match if their check parts consist of one and the same
        // observations: only then a paired comparison is defined at all.
        var examPanelSignatures = arms
            .Select(arm => string.Join("|", arm.Records
                .Where(record => string.Equals(record.Stage, "exam", StringComparison.Ordinal))
                .Select(record => record.CaseId + ":" + record.GoldClass)
                .OrderBy(value => value, StringComparer.Ordinal)))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var panelsIdentical = examPanelSignatures.Count == 1;

        // Two separate sides of the influence of the split.
        var effectOnAccuracy = accuracySpread > 0.0 ? "OBSERVED" : "NOT_OBSERVED";
        var effectOnMeasurability = headroomSpread > 0.0 || anySingleClass ? "OBSERVED" : "NOT_OBSERVED";

        // The assertion about a difference of the splits is confirmed only by an observation.
        var splitDifference = effectOnAccuracy == "OBSERVED" || effectOnMeasurability == "OBSERVED"
            ? "SUPPORTED"
            : "NOT_SUPPORTED";

        // A paired gain of quality is defined only on identical panels.
        string pairwise;
        if (!panelsIdentical)
        {
            pairwise = "UNDEFINED_PANELS_DIFFER";
        }
        else if (accuracySpread > 0.0)
        {
            pairwise = "GAIN_OBSERVED";
        }
        else
        {
            pairwise = "NO_GAIN_OBSERVED";
        }

        // The class of the supported assertion: diagnostics or a paired gain.
        string claimClass;
        if (splitDifference == "NOT_SUPPORTED")
        {
            claimClass = "NO_SPLIT_EFFECT_OBSERVED";
        }
        else if (pairwise == "GAIN_OBSERVED")
        {
            claimClass = "PAIRWISE_QUALITY_GAIN";
        }
        else
        {
            claimClass = "DIAGNOSTIC_ABOUT_PANEL_MEASURABILITY";
        }

        // The validity of the training requires a memory in every arm and answers after it;
        // counters of operations that agreed do not replace it.
        var allArmsAcquired = memory.Count > 0 && memory.All(entry => entry.Status == "ACQUIRED");
        var learningValidity = allArmsAcquired ? "VALID_FOR_NAMED_UNIT" : "NOT_VALID";

        // The reason is written so that it can be read without the code.
        var reason =
            "разброс измеренной доли верных ответов между делениями: " + accuracySpread + " п.п.; " +
            "разброс запаса над пределом постоянного ответа: " + headroomSpread + " п.п.; " +
            "деление с единственным классом на проверочной части: " + (anySingleClass ? "обнаружено" : "не обнаружено") +
            "; проверочные панели делений " + (panelsIdentical ? "совпадают" : "различаются") +
            ", поэтому парный выигрыш качества " + pairwise;

        return new SplitSensitivityVerdict(
            execution, memory, support, accuracy, errors,
            accuracySpread, headroomSpread, anySingleClass, panelsIdentical,
            effectOnAccuracy, effectOnMeasurability, splitDifference, pairwise,
            claimClass, learningValidity, reason);
    }
}
