// The summary quantities of the resource measurement R28-S1: the median, the quartiles, the spread.
//
// Why not the mean. On very small quantities (microseconds, bytes) one pause
// of the garbage collector or one move between processor cores shifts the mean
// much more strongly than the median. Therefore the main metric here is the median, and
// the spread is shown by the interquartile range: the distance between the quarter
// of the fastest calls and the quarter of the slowest ones.
//
// A separate quantity is the sample standard deviation over the medians of the blocks.
// The project's policy of measurement noise needs it: the policy computes the noise floor as
// a multiplier times this deviation over the declared number of repeats.

namespace P0801SamplerResource;

/// <summary>The summary of one set of measured values.</summary>
internal sealed record ValueSummary(
    int Count,
    double Minimum,
    double Percentile25,
    double Median,
    double Percentile75,
    double Maximum,
    double InterquartileRange,
    double Mean);

/// <summary>The computation of the medians, quartiles and deviations of the resource measurement.</summary>
internal static class Statistics
{
    /// <summary>The full summary of a set of values: the minimum, the quartiles, the median, the maximum, the range, the mean.</summary>
    internal static ValueSummary Summarize(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values); // Without values a summary is impossible.
        if (values.Count == 0)
            throw new ArgumentException("Набор значений пуст.", nameof(values));

        var sorted = values.ToArray(); // A copy, so as not to spoil the order of the original measurements.
        Array.Sort(sorted); // The order statistics are computed in ascending order.

        var p25 = Quantile(sorted, 0.25d); // The boundary of the quarter of the fastest calls.
        var median = Quantile(sorted, 0.50d); // The middle of the set.
        var p75 = Quantile(sorted, 0.75d); // The boundary of the quarter of the slowest calls.

        return new ValueSummary(
            sorted.Length, // How many measured calls entered the summary.
            sorted[0], // The fastest or the cheapest call of the set.
            p25, // The lower quartile.
            median, // The median, the main metric of this measurement.
            p75, // The upper quartile.
            sorted[^1], // The slowest or the most expensive call of the set.
            p75 - p25, // The interquartile range: the width of the middle half of the set.
            sorted.Average()); // The mean is shown only next to the median, not instead of it.
    }

    /// <summary>A quantile over an ascending set with linear interpolation between neighbours.</summary>
    internal static double Quantile(double[] sortedAscending, double quantile)
    {
        ArgumentNullException.ThrowIfNull(sortedAscending); // Without a set there is nothing to compute.
        if (sortedAscending.Length == 1) return sortedAscending[0]; // The only value is itself the answer.

        var position = quantile * (sortedAscending.Length - 1); // The fractional place inside the set.
        var lower = (int)Math.Floor(position); // The nearest neighbour on the left.
        var upper = (int)Math.Ceiling(position); // The nearest neighbour on the right.
        if (lower == upper) return sortedAscending[lower]; // The place hit an element exactly.

        var weight = position - lower; // How far the place is shifted towards the right neighbour.
        return sortedAscending[lower] + ((sortedAscending[upper] - sortedAscending[lower]) * weight);
    }

    /// <summary>
    /// The sample standard deviation with the divisor "the number of repeats minus one".
    /// The same formula as in the product policy of measurement noise
    /// (14.ContinuousLearning/Core/MeasurementNoise.cs, ComputeSampleStandardDeviation);
    /// is repeated here because the product check accepts only values
    /// from zero to one, while here the quantities are nanoseconds and bytes.
    /// </summary>
    internal static double SampleStandardDeviation(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values); // Without values the deviation is not defined.
        if (values.Count < 2)
            throw new ArgumentException("Нужно хотя бы два повтора.", nameof(values));

        var mean = values.Average(); // The mean over the repeats.
        var variance = values.Sum(value => (value - mean) * (value - mean)) / (values.Count - 1);
        return Math.Sqrt(Math.Max(0d, variance)); // The deviation cannot be negative.
    }
}
