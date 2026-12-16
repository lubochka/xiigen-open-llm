// Experiment 85, subcase P85.1: "Compound obligations against a score by one label".
//
// WHAT LIES HERE AND WHAT IS NOT HERE.
// There is NO copy of the predictor here. The distance and the label are taken directly from the product:
//   SemanticCompiler.Prediction.MethodKnnPredictor.JaccardDistance (addresses 275-283)
//   SemanticCompiler.Prediction.MethodKnnPredictor.CanonicalType   (addresses 297-310)
// Both methods of the product are public static, so copying them would be a forgery.
//
// Exactly one private rule is copied that the product keeps in the private field
// _pairs: the training pairs are only neighbouring methods of one file (the product, addresses
// 198-205). Without this copy it is impossible to learn WHOM exactly the rank chose, because
// the product Predict returns one string and does not show the neighbour.
// The faithfulness of the copy is proven in the zero panel: the vote label of this seam
// must match the answer of the product Predict on all queries and with both
// settings of the number of neighbours; otherwise the experiment stops.
//
// THE ONLY CHANGE (the factor of the experiment) is the method Obligations below and the flag
// compositeObligations: arm A receives only the label (the only live channel),
// arm B receives the same label and additionally the set of obligations from the same
// set of features of the same chosen neighbour. The rank, the distance and the label do not change.

namespace P8501;

using SemanticCompiler.Prediction;

// One observed neighbour: the training pair chosen by the product rank.
public sealed record NeighbourRow(
    int PairIndex,
    string CurrentPacked,
    string NextPacked,
    string[] CurrentBag,
    string[] NextBag,
    double Distance,
    string NextLabel,
    string[] NextObligations);

// The answer to the consumer.
// The field Obligations of arm A is empty not because the set is empty but because
// the live return contract has no channel for the set: the prediction of the product
// is declared as string? (the record of the compilation result, address 50).
public sealed record ConsumerAnswer(
    string QueryName,
    string Arm,
    string Label,
    string[] Obligations,
    bool HasObligationChannel,
    int WinnerPairIndex,
    double WinnerDistance,
    int NeighboursVoted);

// The analysis of one verdict against the reference.
public sealed record Verdict(
    string QueryName,
    string Arm,
    string Label,
    string[] AnsweredObligations,
    string[] RequiredObligations,
    int Fulfilled,
    int RequiredCount,
    bool ExactSet,
    int Excess,
    bool MissedCritical,
    bool LegacyClassCorrect,
    bool LabelAgreesWithSet);

// The reference of one query: the set of obligations and the old priority label separately.
public sealed record Gold(string QueryName, string[] RequiredObligations, string LegacyClass);

public static class ObligationSeam
{
    // Exactly one obligation is declared critical: "asynchrony". Losing exactly it
    // forces the consumer to treat an asynchronous method as an ordinary one.
    public const string Critical = "Async";

    // A copy of the private rule of the product (addresses 198-205): neighbouring methods of one file.
    public static List<(PackedMethod Current, PackedMethod Next)> BuildPairs(
        IReadOnlyList<PackedMethod> methods)
    {
        var pairs = new List<(PackedMethod Current, PackedMethod Next)>();
        for (var index = 0; index < methods.Count - 1; index++)
        {
            if (methods[index].FileId == methods[index + 1].FileId &&
                methods[index + 1].IndexInFile == methods[index].IndexInFile + 1)
            {
                pairs.Add((methods[index], methods[index + 1]));
            }
        }

        return pairs;
    }

    // THE FACTOR OF THE EXPERIMENT. Four INDEPENDENT predicates directly over the set of tokens.
    // There is deliberately not a single early return here: it is the early return
    // of the product's priority chain that destroys the second obligation.
    public static string[] Obligations(IEnumerable<string> bag)
    {
        var set = new HashSet<string>(bag, StringComparer.Ordinal);
        var found = new List<string>(4);
        if (set.Contains("Try") || set.Contains("Catch")) found.Add("ErrorHandling");
        if (set.Contains("If") && set.Contains("Ret")) found.Add("Guard");
        if (set.Contains("For") || set.Contains("ForEach")) found.Add("Loop");
        if (set.Contains("Await")) found.Add("Async");
        found.Sort(StringComparer.Ordinal);
        return found.ToArray();
    }

    // The whole rank of the neighbours by the product distance, in the same order as in the product.
    // OrderBy in LINQ is stable, so equal distances are separated by the order of inserting the pairs,
    // exactly as in the product.
    public static NeighbourRow[] Rank(
        PackedMethod query,
        List<(PackedMethod Current, PackedMethod Next)> pairs)
    {
        return pairs
            .Select((pair, index) => (pair, index))
            .OrderBy(item => MethodKnnPredictor.JaccardDistance(query.KindBag, item.pair.Current.KindBag))
            .Select(item => new NeighbourRow(
                PairIndex: item.index,
                CurrentPacked: item.pair.Current.PackedString,
                NextPacked: item.pair.Next.PackedString,
                CurrentBag: Sorted(item.pair.Current.KindBag),
                NextBag: Sorted(item.pair.Next.KindBag),
                Distance: MethodKnnPredictor.JaccardDistance(query.KindBag, item.pair.Current.KindBag),
                NextLabel: MethodKnnPredictor.CanonicalType(item.pair.Next.KindBag),
                NextObligations: Obligations(item.pair.Next.KindBag)))
            .ToArray();
    }

    // The vote label: the same LINQ chain as in the product (addresses 264-271),
    // on the same pairs. It is used only as a checkable copy: its answer
    // is compared with the product Predict.
    public static string VoteLabel(
        PackedMethod query,
        List<(PackedMethod Current, PackedMethod Next)> pairs,
        int k)
    {
        if (pairs.Count == 0)
            return "Mixed";

        return pairs
            .OrderBy(pair => MethodKnnPredictor.JaccardDistance(query.KindBag, pair.Current.KindBag))
            .Take(k)
            .GroupBy(pair => MethodKnnPredictor.CanonicalType(pair.Next.KindBag))
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .First()
            .Key;
    }

    // The answer of one arm. The label is the same in both arms by the condition of the card:
    // the rank and the distance do not change. Only the presence of a channel for the set differs.
    public static ConsumerAnswer Answer(
        string queryName,
        string arm,
        PackedMethod query,
        List<(PackedMethod Current, PackedMethod Next)> pairs,
        int k,
        bool compositeObligations)
    {
        var label = VoteLabel(query, pairs, k);
        var ranked = Rank(query, pairs);
        var winner = ranked.Length == 0 ? null : ranked[0];

        // The set is taken from the same chosen neighbour (the nearest pair), as said
        // in the passport: "obligations from the KindBag of the chosen TRAIN next method".
        var obligations = compositeObligations && winner is not null
            ? winner.NextObligations
            : Array.Empty<string>();

        return new ConsumerAnswer(
            QueryName: queryName,
            Arm: arm,
            Label: label,
            Obligations: obligations,
            HasObligationChannel: compositeObligations,
            WinnerPairIndex: winner?.PairIndex ?? -1,
            WinnerDistance: winner?.Distance ?? 1.0,
            NeighboursVoted: Math.Min(k, pairs.Count));
    }

    // What the consumer actually received as the set of obligations.
    // Arm A has no channel, so the single label is its whole set.
    public static string[] AnsweredObligations(ConsumerAnswer answer)
    {
        if (answer.HasObligationChannel)
            return answer.Obligations;

        // "Simple" and "Mixed" are not obligations: this is the answer "there are no obligations".
        if (answer.Label is "Simple" or "Mixed")
            return Array.Empty<string>();

        return new[] { answer.Label };
    }

    // The analysis of the verdict against the reference: fulfilled, an exact match, superfluous ones,
    // a missed critical one, and separately whether the old label stayed right.
    public static Verdict Judge(ConsumerAnswer answer, Gold gold)
    {
        var answered = AnsweredObligations(answer);
        var answeredSet = new HashSet<string>(answered, StringComparer.Ordinal);
        var requiredSet = new HashSet<string>(gold.RequiredObligations, StringComparer.Ordinal);

        var fulfilled = requiredSet.Count(answeredSet.Contains);
        var excess = answeredSet.Count(token => !requiredSet.Contains(token));
        var exact = answeredSet.SetEquals(requiredSet);
        var missedCritical = requiredSet.Contains(Critical) && !answeredSet.Contains(Critical);

        return new Verdict(
            QueryName: answer.QueryName,
            Arm: answer.Arm,
            Label: answer.Label,
            AnsweredObligations: answered,
            RequiredObligations: gold.RequiredObligations,
            Fulfilled: fulfilled,
            RequiredCount: requiredSet.Count,
            ExactSet: exact,
            Excess: excess,
            MissedCritical: missedCritical,
            LegacyClassCorrect: string.Equals(answer.Label, gold.LegacyClass, StringComparison.Ordinal),
            LabelAgreesWithSet: answer.Label is "Simple" or "Mixed"
                ? answered.Length == 0
                : answeredSet.Contains(answer.Label));
    }

    // The fingerprint of the trained state the way the seam sees it: the number of pairs and
    // a stable string over the sorted pairs.
    public static string StateFingerprint(List<(PackedMethod Current, PackedMethod Next)> pairs)
    {
        var rows = pairs
            .Select(pair =>
                pair.Current.PackedString + " => " + pair.Next.PackedString +
                " [" + string.Join(",", Sorted(pair.Next.KindBag)) + "]")
            .OrderBy(row => row, StringComparer.Ordinal)
            .ToArray();

        var payload = pairs.Count + "|" + string.Join(";", rows);
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string[] Sorted(IEnumerable<string> tokens)
        => tokens.OrderBy(token => token, StringComparer.Ordinal).ToArray();
}
