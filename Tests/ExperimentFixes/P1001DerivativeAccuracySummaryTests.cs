// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Checks of the derived accuracy figures of experiment P10-PRIMARY-01, sub-case P10.1.
//
// The defect being closed. The derived accuracy figures, the largest error and how
// many times it is smaller than the tolerance, were computed by hand when the report was written, and
// not a single line of code compared the stated bound with the measured one. So what
// got into the report is "with a margin of no less than four times", although the margin over the absolute
// tolerance equals 3.713, and "no worse than 3.6e-4" for the half-sum of the margins, although
// the measured one equals 3.6132e-4. Both bounds are stated in the favourable direction.
//
// The second defect being closed. The only overall verdict of the saved file
// was called "each coordinate agreed at least at one step". It
// is weaker than the report's statement "all six comparisons passed": a coordinate could
// diverge at one step and still get into the overall "yes".
//
// The numbers of the base case are taken from the already saved attempt
// experiments-v2/RP01-MICRO/P1001/results/attempt-0001/derivative-comparison.json.
// There is not a single access to a model and not a single weight update here. The checks
// call the CURRENT builder, which is compiled both into the experiment's host and here.

namespace LlmFromScratch.Tests;

using P1001Experiment;

public sealed class P1001DerivativeAccuracySummaryTests
{
    /// <summary>The limiting absolute error of agreement, fixed by the experiment's passport.</summary>
    private const double MaxAbsoluteTolerance = 1e-4;

    /// <summary>The limiting relative error of agreement, fixed by the experiment's passport.</summary>
    private const double MaxRelativeTolerance = 1e-2;

    /// <summary>The threshold below which a finite difference is considered near-zero.</summary>
    private const double NearZeroThreshold = 1e-6;

    /// <summary>The statement of the primary report: the margin over the absolute tolerance is "no less than four times".</summary>
    private const double StatedAbsoluteMarginLowerBound = 4d;

    /// <summary>The statement of the primary report: the largest relative error is "4.1e-4".</summary>
    private const double StatedRelativeErrorUpperBound = 4.1e-4;

    /// <summary>The statement of the primary report: the half-sum of the margins is "no worse than 3.6e-4".</summary>
    private const double StatedMarginSymmetryUpperBound = 3.6e-4;

    /// <summary>
    /// The base case: all six saved comparisons pass separately, and
    /// the derived figures match a recomputation from the saved file.
    /// </summary>
    [Fact]
    public void SavedRunDerivedFiguresMatchTheSavedComparisons()
    {
        var figures = Build(SavedComparisons()); // The current builder on the saved numbers.

        Assert.Equal(6, figures.ComparisonCount); // Two coordinates times three values of the perturbation step.
        Assert.Equal(6, figures.AgreedComparisonCount); // Each comparison fitted into the tolerance separately.
        Assert.True(figures.AllComparisonsAgreed); // The experiment's result does not change: the derived figures are corrected.
        Assert.Equal(2.6932268261364856E-05, figures.MaxAbsoluteError); // The worst absolute error from the saved file.
        Assert.Equal("v_proj[0] шаг 1.0E-003", figures.MaxAbsoluteErrorRow); // The worst was the comparison of the value projection at the smallest step.
        Assert.Equal(0.00040615593886819115, figures.MaxRelativeError); // The worst relative error from the saved file.
        Assert.Equal(0.0003613174194470048, figures.MaxAbsoluteMarginSymmetry); // The worst half-sum of the margins from the saved file.
        Assert.Equal(3.7130181175067603, figures.AbsoluteToleranceMarginFactor, 10); // The margin over the absolute tolerance: 3.713, not four.
        Assert.Equal(24.62108526066703, figures.RelativeToleranceMarginFactor, 10); // The margin over the relative tolerance is a separate value.
        Assert.Equal(0, figures.NearZeroComparisonCount); // Not a single finite difference turned out near-zero.
        Assert.False(figures.NearZeroRuleApplied); // The special rule of a near-zero value was not applied.
    }

    /// <summary>
    /// The main defect being closed: the lower bound of the margin stated by the report, four
    /// times, is higher than the measured 3.713 and must be rejected.
    /// </summary>
    [Fact]
    public void PublishedClaimOfFourfoldAbsoluteMarginDoesNotHold()
    {
        var figures = Build(SavedComparisons()); // The margin measured by the saved numbers.

        var claim = P1001DerivativeAccuracySummary.CheckLowerBound(
            "отчёт: запас не менее четырёх раз", StatedAbsoluteMarginLowerBound, figures.AbsoluteToleranceMarginFactor);

        Assert.False(claim.Holds); // The statement is overstated: 4 is greater than the measured 3.713.
        Assert.Equal("нижняя", claim.Direction); // This is precisely the lower bound of the margin.
        Assert.Equal(4d, claim.Stated); // What was stated in human-readable text.
        Assert.Equal(3.7130181175067603, claim.Measured, 10); // What is measured by the saved comparisons.
        Assert.Contains("ВЫШЕ измеренной", claim.Human, StringComparison.Ordinal); // The human-readable explanation names the direction of the error.
    }

    /// <summary>
    /// The second defect of the same class being closed: the stated upper bound of the half-sum
    /// of the margins is lower than the measured one and must be rejected.
    /// </summary>
    [Fact]
    public void PublishedClaimOfMarginSymmetryUpperBoundDoesNotHold()
    {
        var figures = Build(SavedComparisons()); // The half-sum of the margins measured by the saved numbers.

        var claim = P1001DerivativeAccuracySummary.CheckUpperBound(
            "отчёт: полусумма запасов не хуже 3,6e-4", StatedMarginSymmetryUpperBound, figures.MaxAbsoluteMarginSymmetry);

        Assert.False(claim.Holds); // The statement is understated: 3.6e-4 is less than the measured 3.6132e-4.
        Assert.Equal("верхняя", claim.Direction); // This is precisely the upper bound of the error.
        Assert.Equal(0.0003613174194470048, claim.Measured); // The measured value from the saved file.
        Assert.Contains("НИЖЕ измеренной", claim.Human, StringComparison.Ordinal); // The human-readable explanation names the direction of the error.
    }

    /// <summary>
    /// A distinguishing check: the third statement of the report is right and must be accepted.
    /// Without it the comparison of bounds would reject everything and would not prove anything.
    /// </summary>
    [Fact]
    public void PublishedClaimOfRelativeErrorUpperBoundHolds()
    {
        var figures = Build(SavedComparisons()); // The measured relative error.

        var claim = P1001DerivativeAccuracySummary.CheckUpperBound(
            "отчёт: наибольшая относительная погрешность 4,1e-4", StatedRelativeErrorUpperBound, figures.MaxRelativeError);

        Assert.True(claim.Holds); // The stated bound of 4.1e-4 is not lower than the measured 4.0616e-4.
        Assert.Contains("не ниже измеренной", claim.Human, StringComparison.Ordinal); // The human-readable explanation confirms the acceptance.
    }

    /// <summary>
    /// The margin is computed by the worst comparison. By the average it would come out noticeably
    /// greater than four, and the report's statement would look right.
    /// </summary>
    [Fact]
    public void MarginIsComputedFromTheWorstComparisonNotFromTheAverage()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        var figures = Build(saved); // The derived figures by them.

        var meanAbsolute = saved.Average(row => row.AbsoluteError); // The average value of the error.
        var marginFromMean = MaxAbsoluteTolerance / meanAbsolute; // The margin that the average would have given.

        Assert.Equal(saved.Max(row => row.AbsoluteError), figures.MaxAbsoluteError); // It is precisely the worst comparison that is taken.
        Assert.Equal(8.619528526716854, marginFromMean, 10); // By the average the margin would have come out as 8.62.
        Assert.True(marginFromMean > StatedAbsoluteMarginLowerBound); // By the average the statement "no less than four" would look right.
        Assert.True(figures.AbsoluteToleranceMarginFactor < StatedAbsoluteMarginLowerBound); // By the worst it is wrong.
    }

    /// <summary>
    /// The margins over the absolute and over the relative tolerance are two different axes. The margin over
    /// the relative axis is greater than four and does not confirm the statement about the absolute one.
    /// </summary>
    [Fact]
    public void AbsoluteAndRelativeMarginsAreSeparateAxes()
    {
        var figures = Build(SavedComparisons()); // Both margins by the saved numbers.

        Assert.True(figures.AbsoluteToleranceMarginFactor < StatedAbsoluteMarginLowerBound); // The absolute axis: 3.713 is less than four.
        Assert.True(figures.RelativeToleranceMarginFactor > StatedAbsoluteMarginLowerBound); // The relative axis: 24.6 is greater than four.
        Assert.NotEqual(figures.AbsoluteToleranceMarginFactor, figures.RelativeToleranceMarginFactor, 6); // One axis must not be substituted for the other.
    }

    /// <summary>
    /// The former weaker verdict of the saved file, "each coordinate
    /// agreed at least at one step", does not equal the agreement of all the comparisons.
    /// </summary>
    [Fact]
    public void CoordinateAgreementOnSomeEpsilonIsNotAgreementOfEveryComparison()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        var withOneDivergence = saved.ToArray(); // A copy for a synthetic divergence.
        withOneDivergence[2] = Diverge(withOneDivergence[2]); // The query projection diverges at the largest step.

        var figures = Build(withOneDivergence); // The same builder on the synthetic set.

        Assert.True(figures.EveryCoordinateAgreedOnSomeEpsilon); // The former verdict still says "yes".
        Assert.False(figures.AllComparisonsAgreed); // The agreement over each comparison separately says "no".
        Assert.Equal(5, figures.AgreedComparisonCount); // Five comparisons out of six fitted into the tolerance.
        Assert.Equal(6, figures.ComparisonCount); // Not a single comparison is lost from the count.
    }

    /// <summary>
    /// The loss of the worst comparison must be visible in the count and not hide behind
    /// a grown margin: otherwise a result of six could be claimed from five rows.
    /// </summary>
    [Fact]
    public void DroppingTheWorstComparisonIsVisibleInTheCountAndTheMargin()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        var full = Build(saved); // The derived figures by the full set.
        var withoutWorst = saved.Where(row => row.RowId != full.MaxAbsoluteErrorRow).ToArray(); // The set without the worst comparison.

        var shortened = Build(withoutWorst); // The derived figures by the shortened set.

        Assert.Equal(5, shortened.ComparisonCount); // The count of comparisons decreased, and this is visible.
        Assert.True(shortened.AbsoluteToleranceMarginFactor > full.AbsoluteToleranceMarginFactor); // Without the worst row the margin grows.
        Assert.Equal(3.911021357916917, shortened.AbsoluteToleranceMarginFactor, 10); // It becomes 3.911 instead of 3.713.
        Assert.True(shortened.AbsoluteToleranceMarginFactor < StatedAbsoluteMarginLowerBound); // Even after losing the worst row the statement "no less than four" stays wrong.
    }

    /// <summary>A saved absolute error adjusted by hand is rejected.</summary>
    [Fact]
    public void TamperedSavedAbsoluteErrorIsRefused()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        saved[0] = saved[0] with { AbsoluteError = saved[0].AbsoluteError / 10d }; // The error is understated ten times.

        var error = Assert.Throws<InvalidOperationException>(() => Build(saved)); // The builder must refuse.

        Assert.StartsWith("P1001_DERIVED_ABSOLUTE_ERROR_MISMATCH", error.Message, StringComparison.Ordinal); // The refusal is named exactly.
    }

    /// <summary>A saved relative error adjusted by hand is rejected.</summary>
    [Fact]
    public void TamperedSavedRelativeErrorIsRefused()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        saved[3] = saved[3] with { RelativeError = saved[3].RelativeError / 2d }; // The error is understated by half.

        var error = Assert.Throws<InvalidOperationException>(() => Build(saved)); // The builder must refuse.

        Assert.StartsWith("P1001_DERIVED_RELATIVE_ERROR_MISMATCH", error.Message, StringComparison.Ordinal); // The refusal is named exactly.
    }

    /// <summary>A near-zero flag set in disagreement with the threshold is rejected.</summary>
    [Fact]
    public void NearZeroFlagThatDisagreesWithTheThresholdIsRefused()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        saved[5] = saved[5] with { NearZeroFiniteDifference = true }; // The flag is set by hand with a difference that is not near-zero.

        var error = Assert.Throws<InvalidOperationException>(() => Build(saved)); // The builder must refuse.

        Assert.StartsWith("P1001_DERIVED_NEAR_ZERO_FLAG_MISMATCH", error.Message, StringComparison.Ordinal); // The refusal is named exactly.
    }

    /// <summary>An empty set of comparisons does not turn into a zero error.</summary>
    [Fact]
    public void EmptyComparisonListIsRefused()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Build([])); // An empty set must be rejected.

        Assert.Equal("P1001_DERIVED_NO_COMPARISONS", error.Message); // The refusal is named exactly.
    }

    /// <summary>A repeat of one comparison is rejected: it would distort both the count and the worst value.</summary>
    [Fact]
    public void DuplicateComparisonIsRefused()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        saved[4] = saved[3]; // One comparison is repeated twice.

        var error = Assert.Throws<InvalidOperationException>(() => Build(saved)); // The builder must refuse.

        Assert.StartsWith("P1001_DERIVED_DUPLICATE_COMPARISON", error.Message, StringComparison.Ordinal); // The refusal is named exactly.
    }

    /// <summary>A non-numeric field does not turn into zero.</summary>
    [Fact]
    public void NonFiniteFieldIsRefused()
    {
        var saved = SavedComparisons(); // The saved comparisons of the attempt.
        saved[1] = saved[1] with { MarginSymmetry = double.NaN }; // The field became non-numeric.

        var error = Assert.Throws<InvalidOperationException>(() => Build(saved)); // The builder must refuse.

        Assert.StartsWith("P1001_DERIVED_NON_FINITE", error.Message, StringComparison.Ordinal); // The refusal is named exactly.
    }

    /// <summary>A non-positive tolerance is rejected before any figures are derived.</summary>
    [Fact]
    public void NonPositiveToleranceIsRefused()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            P1001DerivativeAccuracySummary.Build(SavedComparisons(), 0d, MaxRelativeTolerance, NearZeroThreshold)); // A zero tolerance is meaningless.

        Assert.Equal("P1001_DERIVED_TOLERANCE_NOT_POSITIVE", error.Message); // The refusal is named exactly.
    }

    /// <summary>A call of the current builder with the tolerances of the experiment's passport.</summary>
    private static P1001DerivativeAccuracyFigures Build(IReadOnlyList<P1001DerivativeComparison> comparisons)
        => P1001DerivativeAccuracySummary.Build(comparisons, MaxAbsoluteTolerance, MaxRelativeTolerance, NearZeroThreshold);

    /// <summary>Lead a comparison beyond both tolerances while keeping its fields consistent.</summary>
    private static P1001DerivativeComparison Diverge(P1001DerivativeComparison row)
    {
        var shifted = row.AnalyticDerivative * 0.5d; // The finite difference is moved to half of the analytic derivative.
        var absolute = Math.Abs(row.AnalyticDerivative - shifted); // The absolute error is recomputed honestly.
        var scale = Math.Max(Math.Abs(row.AnalyticDerivative), Math.Abs(shifted)); // The scale of the relative error.
        return row with
        {
            FiniteDifference = shifted, // The new finite difference.
            AbsoluteError = absolute, // A consistent absolute error.
            RelativeError = scale > 0d ? absolute / scale : 0d, // A consistent relative error.
            NearZeroFiniteDifference = Math.Abs(shifted) < NearZeroThreshold // The flag is recomputed by the same threshold.
        };
    }

    /// <summary>
    /// The six comparisons from the saved file of the attempt
    /// experiments-v2/RP01-MICRO/P1001/results/attempt-0001/derivative-comparison.json.
    /// The numbers are carried over without a change; there are no accesses to a model here.
    /// </summary>
    private static P1001DerivativeComparison[] SavedComparisons() =>
    [
        new()
        {
            Coordinate = "q_proj", BindingKey = "lora.block_0000.q_proj.lora_b", Index = 0, Epsilon = 0.001,
            AnalyticDerivative = -0.16927593784053738, FiniteDifference = -0.16927719116210938,
            AbsoluteError = 1.2533215719978674E-06, RelativeError = 7.403960116502737E-06,
            NearZeroFiniteDifference = false, MarginSymmetry = -3.5107077565044165E-06
        },
        new()
        {
            Coordinate = "q_proj", BindingKey = "lora.block_0000.q_proj.lora_b", Index = 0, Epsilon = 0.003,
            AnalyticDerivative = -0.16927593784053738, FiniteDifference = -0.16926725705464682,
            AbsoluteError = 8.680785890557985E-06, RelativeError = 5.128186558171974E-05,
            NearZeroFiniteDifference = false, MarginSymmetry = -3.258587094023824E-05
        },
        new()
        {
            Coordinate = "q_proj", BindingKey = "lora.block_0000.q_proj.lora_b", Index = 0, Epsilon = 0.01,
            AnalyticDerivative = -0.16927593784053738, FiniteDifference = -0.16925036907196045,
            AbsoluteError = 2.5568768576927914E-05, RelativeError = 0.00015104786246119872,
            NearZeroFiniteDifference = false, MarginSymmetry = -0.0003613174194470048
        },
        new()
        {
            Coordinate = "v_proj", BindingKey = "lora.block_0000.v_proj.lora_b", Index = 0, Epsilon = 0.001,
            AnalyticDerivative = -0.0662832350443607, FiniteDifference = -0.06631016731262207,
            AbsoluteError = 2.6932268261364856E-05, RelativeError = 0.00040615593886819115,
            NearZeroFiniteDifference = false, MarginSymmetry = -4.053144948557019E-07
        },
        new()
        {
            Coordinate = "v_proj", BindingKey = "lora.block_0000.v_proj.lora_b", Index = 0, Epsilon = 0.003,
            AnalyticDerivative = -0.0662832350443607, FiniteDifference = -0.06629029909769694,
            AbsoluteError = 7.064053336239273E-06, RelativeError = 0.00010656239951230952,
            NearZeroFiniteDifference = false, MarginSymmetry = -3.26038571074605E-06
        },
        new()
        {
            Coordinate = "v_proj", BindingKey = "lora.block_0000.v_proj.lora_b", Index = 0, Epsilon = 0.01,
            AnalyticDerivative = -0.0662832350443607, FiniteDifference = -0.06628334522247314,
            AbsoluteError = 1.1017811243907438E-07, RelativeError = 1.6622292080955333E-06,
            NearZeroFiniteDifference = false, MarginSymmetry = -3.6221754271537066E-05
        }
    ];
}
