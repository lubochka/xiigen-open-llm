// The repeatable source of random values for both arms of the resource measurement R28-S1.
//
// Why it is needed. The expenditure can be compared only on ONE AND THE SAME numbers. The logits
// are the same in both arms (the saved readings of experiment eight), and the random
// values must match call for call too. An ordinary generator with a seed gives
// the same sequence only if its state is reset in the same way;
// here the sequence is prepared ONCE from the experiment's seed and then
// is replayed to each arm from one and the same place.
//
// This is not a replacement of the product randomness: the numbers are taken from the ordinary product
// generator System.Random with the experiment's seed 20261027, they are simply saved in advance.

namespace P0801SamplerResource;

/// <summary>The player of random values prepared in advance, from a common place.</summary>
internal sealed class ReplayRandom : Random
{
    private readonly double[] _draws; // The prepared random values of the experiment.
    private int _position; // The current reading place inside the prepared set.

    /// <summary>Creates the player on top of a ready set of random values.</summary>
    internal ReplayRandom(double[] draws)
    {
        ArgumentNullException.ThrowIfNull(draws); // Without a set there is nothing to play.
        if (draws.Length == 0)
            throw new ArgumentException("Набор случайных величин пуст.", nameof(draws));
        _draws = draws; // The set is not copied: it is shared and is only read.
    }

    /// <summary>Puts the reading at the given place: in this way both arms start from one value.</summary>
    internal void Seek(int position) => _position = position;

    /// <summary>How many values are already read from the beginning of the set.</summary>
    internal int Position => _position;

    /// <summary>The next random value of the set; upon exhaustion the reading goes round in a circle.</summary>
    public override double NextDouble()
    {
        // The modulo division is needed only as a protection against going beyond the edge of the set:
        // in the measurement itself the length of the set is calculated so that the circle does not close.
        var value = _draws[_position % _draws.Length]; // The value of the current place.
        _position++; // The next call will take the next value.
        return value; // The same value will come to the second arm at the same call number.
    }
}
