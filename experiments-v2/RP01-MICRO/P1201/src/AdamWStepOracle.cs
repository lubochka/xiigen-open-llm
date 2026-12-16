// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// An independent recomputation of one optimizer step: it checks which learning
// rate was ACTUALLY applied without believing a single number that
// the product reports itself.
//
// How this is done without a single extra pass over the model. The rule of AdamW
// is fixed in advance and written down here in words:
//   1) the first moment:   m' = b1*m + (1-b1)*g;
//   2) the second moment:  v' = b2*v + (1-b2)*g*g;
//   3) the corrections:    mH = m'/(1-b1^s),  vH = v'/(1-b2^s), where s is the number of the step;
//   4) the decay:          w  = w * (1 - lr*wd);
//   5) the step itself:    w  = w - lr * mH / (sqrt(vH) + eps).
//
// The moments BEFORE and AFTER the step are exported by the standard product portable
// state. From point 1 the gradient is restored exactly:
//   g = (m' - b1*m) / (1 - b1).
// Point 2 serves as an independent comparison: the predicted v' must match
// the actual one. After that by points 3-5 the expected weight is computed at
// the named rate, and also the inverse problem: which rate explains
// the observed shift of a weight. The oracle writes its numbers itself and nowhere takes
// the value "lr" from the product.

using System.Globalization; // Needed for the numbers in an invariant machine form.

namespace P1201Experiment;

/// <summary>The outcome of an independent comparison of one optimizer step over one trained array.</summary>
internal sealed record AdamWOracleKeyResult(
    string Key, // The name of the trained array in the checkpoint.
    int Coordinates, // How many numbers are in the array.
    int MomentConsistencyMismatches, // In how many numbers the predicted second moment did not match.
    double MaxSecondMomentDeviation, // The largest divergence of the second moment.
    int WeightMismatches, // In how many numbers the expected weight did not match the actual one.
    double MaxAbsoluteWeightDeviation, // The largest divergence of a weight by magnitude.
    double MaxRelativeWeightDeviation, // The largest relative divergence of a weight.
    int ImpliedRateCoordinates, // By how many numbers the actual rate could be derived.
    double ImpliedRateMin, // The smallest derived rate.
    double ImpliedRateMax, // The largest derived rate.
    double ImpliedRateMedian, // The median derived rate.
    double MaxImpliedRateDeviationFromClaim); // The largest deviation of the derived rate from the named one.

/// <summary>An independent recomputation of an AdamW step: the own numbers of the oracle against the actual ones.</summary>
internal static class AdamWStepOracle
{
    /// <summary>Compares one trained array by the rule fixed above.</summary>
    public static AdamWOracleKeyResult CheckKey(
        string key, // The name of the trained array.
        float[] weightBefore, // The numbers of the array before the step.
        float[] weightAfter, // The numbers of the array after the step.
        float[] firstMomentBefore, // The first moment before the step.
        float[] secondMomentBefore, // The second moment before the step.
        float[] firstMomentAfter, // The first moment after the step.
        float[] secondMomentAfter, // The second moment after the step.
        int stepBefore, // The step counter of the optimizer before the call.
        double beta1, // The coefficient of the first moment.
        double beta2, // The coefficient of the second moment.
        double epsilon, // The smoothing of the denominator.
        double weightDecay, // The weight decay.
        double claimedRate, // The rate that the experiment considers applied.
        double maxAbsolute, // The limit of the absolute divergence declared in advance.
        double maxRelative, // The limit of the relative divergence declared in advance.
        double nearZero, // Below this a value is considered near zero.
        double unitFloor) // Below this the unit step is too small to derive a rate from it.
    {
        var count = weightBefore.Length; // How many numbers are checked.
        var step = stepBefore + 1; // The product increases the counter before the computation of the corrections.
        var bias1 = 1d - Math.Pow(beta1, step); // The correction of the first moment.
        var bias2 = 1d - Math.Pow(beta2, step); // The correction of the second moment.

        var momentMismatches = 0; // How many numbers did not pass the comparison of the second moment.
        var maxSecondDeviation = 0d; // The worst divergence of the second moment.
        var weightMismatches = 0; // How many numbers did not pass the comparison of the weight.
        var maxAbsoluteDeviation = 0d; // The worst absolute divergence of the weight.
        var maxRelativeDeviation = 0d; // The worst relative divergence of the weight.
        var impliedRates = new List<double>(count); // The rates derived by the fit numbers.

        for (var index = 0; index < count; index++)
        {
            var mBefore = (double)firstMomentBefore[index]; // The first moment before the step.
            var vBefore = (double)secondMomentBefore[index]; // The second moment before the step.
            var mAfter = (double)firstMomentAfter[index]; // The first moment after the step.
            var vAfter = (double)secondMomentAfter[index]; // The second moment after the step.

            var gradient = (mAfter - beta1 * mBefore) / (1d - beta1); // The gradient restored by point 1.
            var predictedSecond = beta2 * vBefore + (1d - beta2) * gradient * gradient; // The prediction by point 2.
            var secondDeviation = Math.Abs(predictedSecond - vAfter); // The divergence of the second moment.
            maxSecondDeviation = Math.Max(maxSecondDeviation, secondDeviation); // The worst divergence is remembered.
            var secondScale = Math.Abs(vAfter); // The scale of the actual second moment.
            var secondAgrees = secondDeviation <= maxAbsolute
                || (secondScale >= nearZero && secondDeviation <= maxRelative * secondScale); // An own tolerance.
            if (!secondAgrees) momentMismatches++; // A mismatch is counted explicitly.

            var correctedFirst = mAfter / bias1; // The corrected first moment by point 3.
            var correctedSecond = vAfter / bias2; // The corrected second moment by point 3.
            var unitStep = correctedFirst / (Math.Sqrt(correctedSecond) + epsilon); // The step at the rate 1.

            var decayed = weightBefore[index] * (1d - claimedRate * weightDecay); // Point 4 at the named rate.
            var expected = decayed - claimedRate * unitStep; // Point 5 at the named rate.
            var deviation = Math.Abs(expected - (double)weightAfter[index]); // The divergence of the weight.
            maxAbsoluteDeviation = Math.Max(maxAbsoluteDeviation, deviation); // The worst absolute divergence.
            var weightScale = Math.Abs((double)weightAfter[index]); // The scale of the actual weight.
            var relative = weightScale >= nearZero ? deviation / weightScale : 0d; // The relative divergence.
            maxRelativeDeviation = Math.Max(maxRelativeDeviation, relative); // The worst relative divergence.
            var weightAgrees = deviation <= maxAbsolute
                || (weightScale >= nearZero && deviation <= maxRelative * weightScale); // The declared tolerance of the passport.
            if (!weightAgrees) weightMismatches++; // A mismatch is counted explicitly.

            // The inverse problem: which rate explains the observed shift of this number.
            // The decay depends on the rate too, so a linear equation is solved
            // w' = w - lr*(w*wd + unit)  =>  lr = (w - w') / (w*wd + unit).
            var denominator = weightBefore[index] * weightDecay + unitStep; // The denominator of the inverse problem.
            if (Math.Abs(denominator) >= unitFloor) // Too small a denominator gives a meaningless quotient.
                impliedRates.Add(((double)weightBefore[index] - weightAfter[index]) / denominator); // The derived rate.
        }

        impliedRates.Sort(); // The sorting is needed for the median value.
        var median = impliedRates.Count == 0
            ? double.NaN
            : impliedRates[impliedRates.Count / 2]; // The median derived rate.
        var maxDeviationFromClaim = impliedRates.Count == 0
            ? double.NaN
            : impliedRates.Max(rate => Math.Abs(rate - claimedRate)); // The worst deviation from the named rate.

        return new AdamWOracleKeyResult(
            key, count, momentMismatches, maxSecondDeviation, weightMismatches,
            maxAbsoluteDeviation, maxRelativeDeviation, impliedRates.Count,
            impliedRates.Count == 0 ? double.NaN : impliedRates[0],
            impliedRates.Count == 0 ? double.NaN : impliedRates[^1],
            median, maxDeviationFromClaim);
    }

    /// <summary>A human line of the outcome over one array for the journal of the run.</summary>
    public static string Describe(AdamWOracleKeyResult result)
        => $"{result.Key}: чисел {result.Coordinates}, расхождений веса {result.WeightMismatches}, "
            + $"выведенная скорость от {result.ImpliedRateMin.ToString("G6", CultureInfo.InvariantCulture)} "
            + $"до {result.ImpliedRateMax.ToString("G6", CultureInfo.InvariantCulture)}";
}
