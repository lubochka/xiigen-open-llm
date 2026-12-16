// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The common builder of the derived accuracy figures of experiment P10-PRIMARY-01.
//
// What these figures are. The experiment compares two ways of obtaining one and the same
// derivative: the analytic one, taken from the real step of preference training,
// and the crude brute-force one, the central finite difference. Six comparisons (two
// coordinates times three values of the perturbation step) give six errors. From them
// the figures are derived that then get into the human report: the largest
// absolute error, the largest relative error, the largest
// half-sum of the margins under a symmetric perturbation and how many times the measured
// error is smaller than the permitted tolerance.
//
// The defect being closed. Formerly these derived figures were computed by hand right when
// the report was written, and not a single line of code compared the bound stated in the text
// with the measured worst value. So what got into the report is "with a margin of no
// less than four times", although the margin over the absolute tolerance equals 3.713, and "no
// worse than 3.6e-4" for the half-sum of the margins, although the measured half-sum equals
// 3.6132e-4. Both bounds are stated in the favourable direction. Here the derived figures
// are computed by the code, and each stated bound is compared with the measured one.
//
// The second defect being closed. The only overall verdict that the experiment's host
// wrote into the saved file was called "each coordinate agreed at least
// at one perturbation step". It is weaker than the report's statement "all six
// comparisons passed": a coordinate could diverge at one step and still
// get into the overall "yes". Here the agreement is computed over each comparison
// separately, and the former weaker verdict is kept next to it as a separate
// field, so that they cannot be confused.
//
// There are no accesses to a model in this file: it works only with figures already
// computed. The same file is compiled both into the experiment's host and into the checks.

namespace P1001Experiment;

/// <summary>One comparison of the two ways of obtaining one and the same derivative.</summary>
internal sealed record P1001DerivativeComparison
{
    /// <summary>The short name of the coordinate, for example the query projection.</summary>
    public required string Coordinate { get; init; }

    /// <summary>The binding name of this coordinate in the checkpoint.</summary>
    public required string BindingKey { get; init; }

    /// <summary>The number's index inside the matrix of the low-rank adapter.</summary>
    public required int Index { get; init; }

    /// <summary>The value of the perturbation step at which the finite difference was taken.</summary>
    public required double Epsilon { get; init; }

    /// <summary>The analytic derivative of the loss value without the contribution multiplier.</summary>
    public required double AnalyticDerivative { get; init; }

    /// <summary>The independent central finite difference of the same value.</summary>
    public required double FiniteDifference { get; init; }

    /// <summary>The absolute error of the agreement, saved in the raw file.</summary>
    public required double AbsoluteError { get; init; }

    /// <summary>The relative error of the agreement, saved in the raw file.</summary>
    public required double RelativeError { get; init; }

    /// <summary>The flag that the finite difference is near-zero.</summary>
    public required bool NearZeroFiniteDifference { get; init; }

    /// <summary>The half-sum of the preference margins under a symmetric perturbation.</summary>
    public required double MarginSymmetry { get; init; }

    /// <summary>The human identification of the comparison for refusal messages and for the report.</summary>
    public string RowId => $"{Coordinate}[{Index}] шаг {Epsilon.ToString("E1", System.Globalization.CultureInfo.InvariantCulture)}";
}

/// <summary>The comparison of the bound stated in the report with the measured worst value.</summary>
/// <param name="Id">The short name of the statement that is checked.</param>
/// <param name="Direction">Which bound this is: the lower one for a margin or the upper one for an error.</param>
/// <param name="Stated">The number stated by the human text of the report.</param>
/// <param name="Measured">The number measured by the saved comparisons.</param>
/// <param name="Holds">Whether the stated bound holds against the measured value.</param>
/// <param name="Human">The human explanation of the result of the comparison.</param>
internal sealed record P1001StatedBound(string Id, string Direction, double Stated, double Measured, bool Holds, string Human);

/// <summary>The derived accuracy figures computed by the saved comparisons.</summary>
internal sealed record P1001DerivativeAccuracyFigures
{
    /// <summary>How many comparisons entered the computation.</summary>
    public required int ComparisonCount { get; init; }

    /// <summary>How many comparisons fitted into the tolerance separately.</summary>
    public required int AgreedComparisonCount { get; init; }

    /// <summary>Whether all the comparisons without exception fitted into the tolerance.</summary>
    public required bool AllComparisonsAgreed { get; init; }

    /// <summary>The former weaker verdict: each coordinate agreed at least at one step.</summary>
    public required bool EveryCoordinateAgreedOnSomeEpsilon { get; init; }

    /// <summary>The largest absolute error among all the comparisons.</summary>
    public required double MaxAbsoluteError { get; init; }

    /// <summary>The identification of the comparison that gave the largest absolute error.</summary>
    public required string MaxAbsoluteErrorRow { get; init; }

    /// <summary>The largest relative error among all the comparisons.</summary>
    public required double MaxRelativeError { get; init; }

    /// <summary>The identification of the comparison that gave the largest relative error.</summary>
    public required string MaxRelativeErrorRow { get; init; }

    /// <summary>The half-sum of the margins under a symmetric perturbation that is the largest in absolute value.</summary>
    public required double MaxAbsoluteMarginSymmetry { get; init; }

    /// <summary>The identification of the comparison with the largest half-sum of the margins.</summary>
    public required string MaxAbsoluteMarginSymmetryRow { get; init; }

    /// <summary>How many times the absolute tolerance is greater than the largest absolute error.</summary>
    public required double AbsoluteToleranceMarginFactor { get; init; }

    /// <summary>How many times the relative tolerance is greater than the largest relative error.</summary>
    public required double RelativeToleranceMarginFactor { get; init; }

    /// <summary>How many finite differences turned out near-zero.</summary>
    public required int NearZeroComparisonCount { get; init; }

    /// <summary>Whether the rule "compare a near-zero value only by the absolute error" was applied.</summary>
    public required bool NearZeroRuleApplied { get; init; }
}

/// <summary>The current builder of the derived accuracy figures of the derivatives' agreement.</summary>
internal static class P1001DerivativeAccuracySummary
{
    /// <summary>The permitted divergence when the saved errors are recomputed from the original numbers.</summary>
    private const double StoredFieldRecomputeTolerance = 1e-12;

    /// <summary>Compute the derived accuracy figures over a set of comparisons.</summary>
    /// <param name="comparisons">The comparisons of the two ways of obtaining the derivative.</param>
    /// <param name="maxAbsoluteTolerance">The limiting absolute error of the agreement.</param>
    /// <param name="maxRelativeTolerance">The limiting relative error of the agreement.</param>
    /// <param name="nearZeroThreshold">The threshold below which a finite difference is considered near-zero.</param>
    internal static P1001DerivativeAccuracyFigures Build(
        IReadOnlyList<P1001DerivativeComparison> comparisons,
        double maxAbsoluteTolerance,
        double maxRelativeTolerance,
        double nearZeroThreshold)
    {
        if (comparisons is null || comparisons.Count == 0) // An empty set must not be turned into a zero error.
            throw new InvalidOperationException("P1001_DERIVED_NO_COMPARISONS");
        if (!(maxAbsoluteTolerance > 0d) || !(maxRelativeTolerance > 0d) || !(nearZeroThreshold > 0d)) // A tolerance must be a positive number.
            throw new InvalidOperationException("P1001_DERIVED_TOLERANCE_NOT_POSITIVE");

        var seen = new HashSet<string>(StringComparer.Ordinal); // The identifications of the comparisons, so as to catch a repeat.
        foreach (var row in comparisons) // Each comparison is checked before any figures are derived.
        {
            if (!seen.Add(row.RowId)) // One and the same comparison taken twice would distort both the worst value and the count.
                throw new InvalidOperationException("P1001_DERIVED_DUPLICATE_COMPARISON:" + row.RowId);
            if (!IsFinite(row.Epsilon) || !IsFinite(row.AnalyticDerivative) || !IsFinite(row.FiniteDifference)
                || !IsFinite(row.AbsoluteError) || !IsFinite(row.RelativeError) || !IsFinite(row.MarginSymmetry)) // Empty and non-numeric fields do not turn into zeros.
                throw new InvalidOperationException("P1001_DERIVED_NON_FINITE:" + row.RowId);
            if (!(row.Epsilon > 0d)) // The perturbation step must be positive, otherwise the finite difference is meaningless.
                throw new InvalidOperationException("P1001_DERIVED_EPSILON_NOT_POSITIVE:" + row.RowId);

            var recomputedAbsolute = Math.Abs(row.AnalyticDerivative - row.FiniteDifference); // The absolute error anew from the original numbers.
            if (!Close(recomputedAbsolute, row.AbsoluteError)) // The saved field must agree with the original numbers of the row.
                throw new InvalidOperationException("P1001_DERIVED_ABSOLUTE_ERROR_MISMATCH:" + row.RowId);

            var scale = Math.Max(Math.Abs(row.AnalyticDerivative), Math.Abs(row.FiniteDifference)); // The scale of the relative error.
            var recomputedRelative = scale > 0d ? recomputedAbsolute / scale : 0d; // The relative error anew from the original numbers.
            if (!Close(recomputedRelative, row.RelativeError)) // The saved field must agree here too.
                throw new InvalidOperationException("P1001_DERIVED_RELATIVE_ERROR_MISMATCH:" + row.RowId);

            var recomputedNearZero = Math.Abs(row.FiniteDifference) < nearZeroThreshold; // The flag of a near-zero value anew from the threshold.
            if (recomputedNearZero != row.NearZeroFiniteDifference) // The flag must not be set by hand in disagreement with the threshold.
                throw new InvalidOperationException("P1001_DERIVED_NEAR_ZERO_FLAG_MISMATCH:" + row.RowId);
        }

        var agreed = comparisons.Where(row => Agreed(row, maxAbsoluteTolerance, maxRelativeTolerance)).ToArray(); // The comparisons that fitted into the tolerance separately.
        var worstAbsolute = comparisons.MaxBy(row => row.AbsoluteError)!; // The comparison with the largest absolute error.
        var worstRelative = comparisons.MaxBy(row => row.RelativeError)!; // The comparison with the largest relative error.
        var worstSymmetry = comparisons.MaxBy(row => Math.Abs(row.MarginSymmetry))!; // The comparison with the largest half-sum of the margins.

        var perCoordinate = comparisons
            .GroupBy(row => row.Coordinate + "|" + row.Index.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparer.Ordinal)
            .ToArray(); // Grouping by coordinate so as to compute the former weaker verdict.
        var everyCoordinateAgreedOnSome = perCoordinate
            .All(group => group.Any(row => Agreed(row, maxAbsoluteTolerance, maxRelativeTolerance))); // The former verdict: at least one step per coordinate.

        return new P1001DerivativeAccuracyFigures
        {
            ComparisonCount = comparisons.Count, // How many comparisons really took part.
            AgreedComparisonCount = agreed.Length, // How many of them fitted into the tolerance.
            AllComparisonsAgreed = agreed.Length == comparisons.Count, // The agreement is computed over each comparison and not by coordinate.
            EveryCoordinateAgreedOnSomeEpsilon = everyCoordinateAgreedOnSome, // The former weaker verdict is kept in a separate field.
            MaxAbsoluteError = worstAbsolute.AbsoluteError, // The worst value, not the average one and not the first one.
            MaxAbsoluteErrorRow = worstAbsolute.RowId, // Which exact comparison turned out the worst.
            MaxRelativeError = worstRelative.RelativeError, // The worst relative error.
            MaxRelativeErrorRow = worstRelative.RowId, // Which comparison gave it.
            MaxAbsoluteMarginSymmetry = Math.Abs(worstSymmetry.MarginSymmetry), // The deviation of the half-sum of the margins from zero that is the largest in absolute value.
            MaxAbsoluteMarginSymmetryRow = worstSymmetry.RowId, // Which comparison gave it.
            AbsoluteToleranceMarginFactor = MarginFactor(maxAbsoluteTolerance, worstAbsolute.AbsoluteError), // The margin over the absolute tolerance.
            RelativeToleranceMarginFactor = MarginFactor(maxRelativeTolerance, worstRelative.RelativeError), // The margin over the relative tolerance: a separate axis.
            NearZeroComparisonCount = comparisons.Count(row => row.NearZeroFiniteDifference), // How many finite differences are near-zero.
            NearZeroRuleApplied = comparisons.Any(row => row.NearZeroFiniteDifference) // Whether the special rule of a near-zero value was applied.
        };
    }

    /// <summary>Compare the stated lower bound of a margin with the measured margin.</summary>
    /// <param name="id">The short name of the statement from the report.</param>
    /// <param name="stated">The margin, as a number of times, stated by the human text.</param>
    /// <param name="measured">The margin, as a number of times, measured by the saved comparisons.</param>
    internal static P1001StatedBound CheckLowerBound(string id, double stated, double measured)
    {
        var holds = LowerBoundHolds(stated, measured); // A stated lower bound cannot be higher than the measured value.
        var human = holds // The human explanation is written at once, so that the report does not retell the field anew.
            ? $"заявленная нижняя граница {Text(stated)} не выше измеренной величины {Text(measured)}"
            : $"заявленная нижняя граница {Text(stated)} ВЫШЕ измеренной величины {Text(measured)}: заявление завышено";
        return new P1001StatedBound(id, "нижняя", stated, measured, holds, human); // The result of comparing one bound.
    }

    /// <summary>Compare the stated upper bound of an error with the measured error.</summary>
    /// <param name="id">The short name of the statement from the report.</param>
    /// <param name="stated">Which upper bound is stated by the human text.</param>
    /// <param name="measured">Which error is measured by the saved comparisons.</param>
    internal static P1001StatedBound CheckUpperBound(string id, double stated, double measured)
    {
        var holds = UpperBoundHolds(stated, measured); // A stated upper bound cannot be lower than the measured value.
        var human = holds // The human explanation is written at once together with the numbers.
            ? $"заявленная верхняя граница {Text(stated)} не ниже измеренной величины {Text(measured)}"
            : $"заявленная верхняя граница {Text(stated)} НИЖЕ измеренной величины {Text(measured)}: заявление занижено";
        return new P1001StatedBound(id, "верхняя", stated, measured, holds, human); // The result of comparing one bound.
    }

    /// <summary>The rule of the lower bound: "no less than" is stated, so what is stated is not higher than what is measured.</summary>
    private static bool LowerBoundHolds(double stated, double measured) => stated <= measured;

    /// <summary>The rule of the upper bound: "no worse than" is stated, so what is stated is not lower than what is measured.</summary>
    private static bool UpperBoundHolds(double stated, double measured) => stated >= measured;

    /// <summary>The rule of the agreement of one comparison, repeating the rule of the experiment's host without changes.</summary>
    private static bool Agreed(P1001DerivativeComparison row, double maxAbsoluteTolerance, double maxRelativeTolerance)
        => row.NearZeroFiniteDifference
            ? row.AbsoluteError <= maxAbsoluteTolerance // A near-zero value is compared only by the absolute error.
            : row.AbsoluteError <= maxAbsoluteTolerance || row.RelativeError <= maxRelativeTolerance; // Otherwise one of the two tolerances is enough.

    /// <summary>How many times the tolerance is greater than the measured error.</summary>
    private static double MarginFactor(double tolerance, double worstError)
        => worstError > 0d ? tolerance / worstError : double.PositiveInfinity; // A zero error means an unlimited margin.

    /// <summary>The number is finite and suitable for the computation.</summary>
    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    /// <summary>Two numbers match within the permitted divergence of the recomputation.</summary>
    private static bool Close(double left, double right)
    {
        var scale = Math.Max(1d, Math.Max(Math.Abs(left), Math.Abs(right))); // The scale of the comparison, so that the tolerance works on large numbers too.
        return Math.Abs(left - right) <= StoredFieldRecomputeTolerance * scale; // A divergence larger than this means an adjusted raw file.
    }

    /// <summary>The single human form of a number for the messages of the comparison.</summary>
    private static string Text(double value) => value.ToString("G10", System.Globalization.CultureInfo.InvariantCulture);
}
