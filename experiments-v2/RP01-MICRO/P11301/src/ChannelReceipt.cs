namespace P11301;

using Tokenizer;

// A receipt of the channels of one request: what was in every half of the vector before
// the normalization, what became after it, and which answer came out at that.
//
// THE HONEST BOUNDARY OF THESE NUMBERS. The inner vector of the trained unit is not given
// out either in arm A or in arm B. Therefore the numbers of the channels are computed by the reducer
// function of this host by THE SAME trained word-piece vocabulary
// of the same unit and by the same arithmetic of the slots. This is not "an inner
// observation of the unit": this is a recomputation by its trained state. The faithfulness
// of the recomputation is checked separately and observably: the nearest neighbour predicted by the reducer
// function and its cosine are compared with the actual answer
// of the trained unit on every request.
public sealed record ChannelReceipt(
    string RowId,
    string Split,
    string Arm,
    string Policy,
    string Input,
    string InputSha256,
    string[] ClaimedPredicates,
    int[] PredicateSlots,
    int TokenCount,
    double RawTextEnergy,
    double RawPredicateEnergy,
    double RawTextNorm,
    double RawPredicateNorm,
    double RawPredicateEnergyFraction,
    double NormalizedTextNorm,
    double NormalizedPredicateNorm,
    double NormalizedPredicateEnergyFraction,
    double FinalNorm,
    bool TextHalfZero,
    bool PredicateHalfZero,
    bool AllComponentsFinite,
    float[] NormalizedTextHalf,
    float[] NormalizedPredicateHalf);

// The reducer function of the experiment: it repeats the arithmetic of the representation of both arms and
// assembles a receipt of the channels. There is no training here in any form.
public static class ChannelReducer
{
    // The name of the policy of arm A: a common normalization of the whole vector (the product code).
    public const string PolicyGlobal = "A:общая L2 по всем 64 числам";

    // The name of the policy of arm B: a separate normalization of every half and the weight 1/√2.
    public const string PolicyPerTier = "B:раздельная L2 по каждой половине 32, вес 1/корень из 2";

    // Building the vector by the same arithmetic as in the mechanism being studied.
    // The only difference of the policies is the section of the normalization, as in the experiment too.
    public static float[] Vectorize(
        BpeTokenizer tokenizer,
        string text,
        string[] predicates,
        int dimensions,
        string policy,
        CallLedger? ledger = null,
        string rowId = "")
    {
        // The halves of the vector: the counters of word pieces and the counters of the features of the task.
        var vector = new float[dimensions];
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        var predicateTierOffset = tokenTierWidth;
        var predicateTierWidth = dimensions - predicateTierOffset;

        // A call of the trained word-piece vocabulary is recorded in the ledger.
        ledger?.RecordReducerEncode(rowId);

        // The counters of the word pieces of the text go into the first half.
        foreach (var token in tokenizer.Encode(text ?? string.Empty))
        {
            var slot = Math.Abs(token) % tokenTierWidth;
            vector[slot] += 1.0f;
        }

        // The counters of the features of the task go into the second half with the weight 2.
        if (predicateTierWidth > 0)
        {
            foreach (var predicate in Normalize(predicates))
            {
                var slot = predicateTierOffset + (StableHash(predicate) % predicateTierWidth);
                vector[slot] += 2.0f;
            }
        }

        // The policy of arm B brings every non-empty half to one and gives
        // it the weight 1/√2; an empty half stays zero.
        if (policy == PolicyPerTier)
        {
            for (var tier = 0; tier < 2; tier++)
            {
                var tierStart = tier == 0 ? 0 : predicateTierOffset;
                var tierEnd = tier == 0 ? tokenTierWidth : dimensions;

                var tierNorm = 0.0f;
                for (var i = tierStart; i < tierEnd; i++)
                    tierNorm += vector[i] * vector[i];
                tierNorm = MathF.Sqrt(tierNorm);

                if (tierNorm <= 1e-6f)
                    continue;

                var tierScale = (1.0f / MathF.Sqrt(2.0f)) / tierNorm;
                for (var i = tierStart; i < tierEnd; i++)
                    vector[i] *= tierScale;
            }
        }

        // The common normalization is the same in both arms.
        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f)
            return vector;

        for (var i = 0; i < vector.Length; i++)
            vector[i] /= norm;

        return vector;
    }

    // The assembly of a receipt of the channels: the raw energies of the halves and their values after
    // the normalization are computed by one and the same input.
    public static ChannelReceipt Build(
        string rowId,
        string split,
        string arm,
        string policy,
        BpeTokenizer tokenizer,
        string input,
        string[] predicates,
        int dimensions,
        CallLedger? ledger = null)
    {
        // The halves of the vector.
        var tokenTierWidth = Math.Max(1, dimensions / 2);

        // The raw vector before any normalization: needed for the raw energies of the channels.
        var raw = new float[dimensions];
        ledger?.RecordReducerEncode(rowId);
        var tokens = tokenizer.Encode(input ?? string.Empty);
        foreach (var token in tokens)
            raw[Math.Abs(token) % tokenTierWidth] += 1.0f;
        var slots = new List<int>();
        foreach (var predicate in Normalize(predicates))
        {
            var slot = tokenTierWidth + (StableHash(predicate) % (dimensions - tokenTierWidth));
            raw[slot] += 2.0f;
            slots.Add(slot);
        }

        // The raw energies of the channels: the sum of the squares of the counters of every half.
        var rawTextEnergy = Energy(raw, 0, tokenTierWidth);
        var rawPredicateEnergy = Energy(raw, tokenTierWidth, dimensions);
        var rawTotal = rawTextEnergy + rawPredicateEnergy;

        // The vector after the normalization policy of this arm.
        var normalized = Vectorize(tokenizer, input, predicates, dimensions, policy, ledger, rowId);

        // The energies of the halves after the normalization.
        var normTextEnergy = Energy(normalized, 0, tokenTierWidth);
        var normPredicateEnergy = Energy(normalized, tokenTierWidth, dimensions);
        var normTotal = normTextEnergy + normPredicateEnergy;

        // A full receipt with both halves and the marks of the finiteness of the numbers.
        return new ChannelReceipt(
            rowId,
            split,
            arm,
            policy,
            input,
            Evidence.TextSha256(input),
            [.. predicates],
            [.. slots],
            tokens.Count,
            Round(rawTextEnergy),
            Round(rawPredicateEnergy),
            Round(Math.Sqrt(rawTextEnergy)),
            Round(Math.Sqrt(rawPredicateEnergy)),
            rawTotal <= 0 ? 0.0 : Round(rawPredicateEnergy / rawTotal),
            Round(Math.Sqrt(normTextEnergy)),
            Round(Math.Sqrt(normPredicateEnergy)),
            normTotal <= 0 ? 0.0 : Round(normPredicateEnergy / normTotal),
            Round(Math.Sqrt(normTotal)),
            rawTextEnergy <= 0,
            rawPredicateEnergy <= 0,
            normalized.All(float.IsFinite),
            [.. normalized.Take(tokenTierWidth)],
            [.. normalized.Skip(tokenTierWidth)]);
    }

    // The cosine of two vectors. Both vectors are already normalized, so this is
    // a scalar product; a zero length returns zero and not NaN.
    public static double Cosine(float[] left, float[] right)
    {
        // The scalar product and the lengths are computed in one pass.
        var dot = 0.0;
        var leftNorm = 0.0;
        var rightNorm = 0.0;
        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * (double)right[i];
            leftNorm += left[i] * (double)left[i];
            rightNorm += right[i] * (double)right[i];
        }

        // A zero vector does not give a confident similarity.
        if (leftNorm <= 0 || rightNorm <= 0)
            return 0.0;

        // The cosine is returned as it is, without a rounding to the confidence.
        return dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }

    // The energy of a section of the vector: the sum of the squares of its numbers.
    public static double Energy(float[] vector, int start, int end)
    {
        // The accumulation goes in double precision so that a long text does not lose digits.
        var energy = 0.0;
        for (var i = start; i < end; i++)
            energy += vector[i] * (double)vector[i];
        return energy;
    }

    // Bringing the names of the features to the same rules as in the mechanism.
    public static string[] Normalize(string[]? predicates)
    {
        // The spaces are removed, empty names are dropped, the case is upper.
        return (predicates ?? [])
            .Select(predicate => predicate.Trim())
            .Where(predicate => !string.IsNullOrWhiteSpace(predicate))
            .Select(predicate => predicate.ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    // The same stable hash of the slot of a feature as in the mechanism.
    public static int StableHash(string value)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in value)
                hash = (hash * 31) + ch;
            return Math.Abs(hash);
        }
    }

    // The slot of a feature in the second half of the vector.
    public static int SlotOf(string predicate, int dimensions)
    {
        // The offset of the second half and its width are the same as in the mechanism.
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        return tokenTierWidth + (StableHash(predicate.ToUpperInvariant()) % (dimensions - tokenTierWidth));
    }

    // A rounding for writing into the evidence: six digits after the point.
    private static double Round(double value)
    {
        // A non-finite value is kept as it is so that a corruption is visible.
        return double.IsFinite(value) ? Math.Round(value, 6) : value;
    }
}
