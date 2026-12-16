// A controlled random value for both arms of the experiment "the choice of the sign of the result"
// (the card about the remainder of the protective return of the sampler, number 75, subcase
// 75.1, passport P75-PRIMARY-01).
//
// Why it is needed. The remainder of the protective return is a narrow boundary at the very top
// of the distribution. With an ordinary random number generator it would have to be observed
// by millions of outputs, and the budget of the experiment is twenty forward passes of the model. Therefore
// the random value is set directly, IDENTICALLY for the two arms: then
// the only difference stays the remainder itself and not different numbers.
//
// AN HONEST BOUNDARY OF THE CONCLUSION. A forced value evaluates a CONTROLLED BOUNDARY
// and not the frequency of an ordinary generator. The width of the gap of the remainder must not be passed off as
// the probability of an event in the product and must not be called a proof of training.
//
// This is not a substitution of the product randomness as a mechanism: the product code
// accepts System.Random through its own internal entry point and calls
// NextDouble of it exactly once. Here a descendant of System.Random is substituted
// that returns the given number and counts the calls.

namespace P7501Experiment.Forced;

/// <summary>A descendant of the ordinary generator that gives a value named in advance and counts the calls.</summary>
public sealed class P7501ForcedRandom : Random
{
    private readonly double _value; // The very value that the sampler will receive.

    /// <summary>Creates a source of one named value from the half-open interval from zero to one.</summary>
    public P7501ForcedRandom(double value)
    {
        if (!double.IsFinite(value) || value < 0d || value >= 1d)
            throw new ArgumentOutOfRangeException(nameof(value), "Величина обязана лежать в полуинтервале [0;1).");
        _value = value;
    }

    /// <summary>How many times the sampler asked for a random value. Exactly once is expected.</summary>
    public int Draws { get; private set; }

    /// <summary>The named value; every call is counted.</summary>
    public override double NextDouble()
    {
        Draws++;
        return _value;
    }
}
