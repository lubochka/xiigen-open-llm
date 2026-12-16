// The host of experiment one hundred and ten. The numeric verifier of the output.
//
// WHY, AND WHY EXACTLY SO. The requirement of the check of the executor (document 41,
// the section "The evaluator must not know which error is expected of it") and the clarification
// of the card say one and the same thing: the verifier receives only the data and
// the unchanged expectations. It is NOT given the name of the corrupted branch, the expected answer
// "passed" or "not passed", or a ready flag. The honest and the corrupted input
// go through ONE AND THE SAME callable method with ONE AND THE SAME settings.
//
// Therefore the method Verify below has not a single input with the name of the arm, the number
// of the presentation or the expected outcome. It is not able to recompute the reference: the reference
// comes as a ready array from outside, and inside there is not a single line that
// would compute it from the output under check.

namespace P11001;

// The result of the check of one output. Pure observations, without a conclusion about the cause.
internal sealed record NumericVerdict(
    bool Accepted,            // whether the output is accepted within the declared tolerance
    double MaxAbsoluteError,  // the largest absolute difference from the reference
    double MaxRelativeError,  // the largest relative difference from the reference
    int WorstIndex,           // the coordinate where the difference is the largest
    int FirstFailingIndex,    // the first coordinate outside the tolerance, otherwise minus one
    int FailingCount,         // how many coordinates are outside the tolerance
    int ComparedCount);       // how many coordinates were compared

// The verifier of the numbers and not of the class of the answer.
internal static class NumericOutputVerifier
{
    // Check the output against the ready reference and the ready tolerance.
    // There is not a single input here about the name of a branch, an expectation or an outcome.
    public static NumericVerdict Verify(double[] expected, float[] actual, double[] absoluteTolerance)
    {
        // A mismatch of the lengths is an error of matching the shape and not a difference of the numbers.
        if (expected.Length != actual.Length)
            throw new ArgumentException($"Длины не совпали: эталон {expected.Length}, выход {actual.Length}.");
        if (absoluteTolerance.Length != expected.Length)
            throw new ArgumentException($"Длина допуска {absoluteTolerance.Length} не равна длине эталона {expected.Length}.");

        // The accumulators of the observations.
        double maxAbs = 0.0, maxRel = 0.0;
        int worst = 0, firstFailing = -1, failing = 0;
        // Each coordinate of the output is compared separately.
        for (int i = 0; i < expected.Length; i++)
        {
            // The absolute difference between the output and the reference.
            double abs = Math.Abs(actual[i] - expected[i]);
            // The relative difference; the denominator is protected from zero.
            double denom = Math.Max(Math.Abs(expected[i]), 1e-30);
            double rel = abs / denom;
            // The largest absolute difference and its coordinate are remembered.
            if (abs > maxAbs) { maxAbs = abs; worst = i; }
            // The largest relative difference is remembered separately.
            if (rel > maxRel) maxRel = rel;
            // A coordinate outside its declared tolerance is considered a refusal.
            if (abs > absoluteTolerance[i])
            {
                // The counter of coordinates outside the tolerance.
                failing++;
                // The first such coordinate is remembered once.
                if (firstFailing < 0) firstFailing = i;
            }
        }
        // The output is accepted only if not a single coordinate went beyond the tolerance.
        return new NumericVerdict(failing == 0, maxAbs, maxRel, worst, firstFailing, failing, expected.Length);
    }
}
