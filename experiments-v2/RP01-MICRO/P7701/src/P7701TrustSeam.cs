namespace P7701Experiment;

// An exact mechanical copy of the "training/reading" seam of the unit of trust in a source.
// The origin: 35.ExperimentsV2/Experiments/E40TrustScorerV2.cs:
//   - the record of the features of a source (SourceFeatures), lines 22-29;
//   - the constant labels of the levels of trust, lines 16-20;
//   - the construction of the vector of features (ToVector), lines 102-111;
//   - the Euclidean distance (EuclideanDist), lines 113-114;
//   - the training pass (the assembly of the table of vectors and labels), line 54;
//   - the vote of the five nearest neighbours, lines 58-63.
// In the product code these members are private and live inside the method Run,
// they cannot be called from outside. Therefore the passport requires separating them mechanically
// into a separate bounded seam. The meaning of the computation was not changed in a single place:
// only a record of the chosen five neighbours is added to prove
// the mechanism, and it does not take part in the choice of the label.
public static class P7701TrustSeam
{
    // The constant labels of the levels of trust, a copy of lines 16-18 of the original.
    public const int LOW    = 0;
    public const int MEDIUM = 1;
    public const int HIGH   = 2;

    // The human names of the levels, a copy of line 20 of the original.
    public static readonly string[] TrustNames = ["LOW", "MEDIUM", "HIGH"];

    // The features of a source of code, a copy of lines 22-29 of the original.
    // In human terms: is this own code, does continuous integration pass, are there
    // tests, how many days have passed since the update, the popularity score, whether
    // the source is official documentation, whether the subject area matches.
    public sealed record SourceFeatures(
        bool IsInternal,
        bool HasCIPassing,
        bool HasTests,
        int  UpdateDaysAgo,
        int  PopularityScore,
        bool IsOfficialDocs,
        bool DomainMatch);

    // One row of the set: the features plus the right level of trust.
    // The right level lives separately from the reader: only the vector of features
    // is passed into the seam for a prediction, the seam does not see the label.
    public sealed record Row(SourceFeatures Features, int TrustLevel, string Id);

    // One row of the trained memory: the vector of features and the label of the level of trust.
    public readonly record struct MemoryEntry(float[] Vec, int Trust, string Id);

    // One chosen neighbour: who it is, at which distance and with which label.
    public sealed record Neighbour(string Id, double Distance, int Trust, string TrustName);

    // The full output of one reading: the chosen label, the chosen five neighbours
    // and the votes by labels inside these five.
    public sealed record ReadOutcome(
        int Predicted,
        string PredictedName,
        List<Neighbour> ChosenNeighbours,
        Dictionary<string, int> VotesByLabel,
        bool HadDistanceTieInsideWindow,
        bool HadVoteCountTie);

    // The construction of the vector of features, a verbatim copy of lines 102-111 of the original.
    // Three features are binary; the fourth is the freshness of the update with a cut-off from below;
    // the fifth is the popularity divided by three; the sixth and the seventh are binary.
    public static float[] ToVector(SourceFeatures f) =>
    [
        f.IsInternal      ? 1f : 0f,
        f.HasCIPassing    ? 1f : 0f,
        f.HasTests        ? 1f : 0f,
        Math.Max(0, 1f - f.UpdateDaysAgo / 365f),
        f.PopularityScore / 3f,
        f.IsOfficialDocs  ? 1f : 0f,
        f.DomainMatch     ? 1f : 0f,
    ];

    // The Euclidean distance, a verbatim copy of lines 113-114 of the original.
    public static double EuclideanDist(float[] a, float[] b)
        => Math.Sqrt(a.Zip(b).Sum(p => Math.Pow(p.First - p.Second, 2)));

    // THE TRAINING PASS (writing a lesson into the trained memory).
    // A copy of line 54 of the original: for every training row the vector
    // of features is computed and its label is put next to it. This is the whole trained state
    // of this unit: a table "vector + label". There are no neural updates here
    // by the design of the unit and not because a step was skipped.
    public static List<MemoryEntry> Fit(IReadOnlyList<Row> trainRows)
        => trainRows.Select(x => new MemoryEntry(ToVector(x.Features), x.TrustLevel, x.Id)).ToList();

    // THE READING OF THE TRAINED MEMORY (the vote of the five nearest neighbours).
    // The choice of the label is verbatim the chain of lines 58-63 of the original: sort by
    // the distance, take the first five, group by the label, sort
    // the groups by the descending NUMBER of votes and take the key of the first group. The distance
    // affects only the selection of the five but NOT the weight of a vote.
    public static ReadOutcome Read(List<MemoryEntry> memory, float[] query)
    {
        // The verbatim product chain of choosing the label.
        int predicted = memory
            .OrderBy(t => EuclideanDist(query, t.Vec))
            .Take(5)
            .GroupBy(t => t.Trust)
            .OrderByDescending(g => g.Count())
            .First().Key;

        // The very same sorted five, recorded for the proof.
        // The sorting in LINQ is stable, the list of the memory is immutable, so
        // these five are identical to those by which the label was chosen above.
        var window = memory
            .OrderBy(t => EuclideanDist(query, t.Vec))
            .Take(5)
            .Select(t => new Neighbour(t.Id, EuclideanDist(query, t.Vec), t.Trust, TrustNames[t.Trust]))
            .ToList();

        // The votes by labels inside the five, for a human reading of the report.
        var votes = new Dictionary<string, int>();
        foreach (var n in window)
        {
            votes.TryGetValue(n.TrustName, out int had);
            votes[n.TrustName] = had + 1;
        }

        // Equal distances inside the five: with them the order of the neighbours depends
        // on the stability of the sorting, and this must be said directly.
        bool distanceTie = window
            .GroupBy(n => Math.Round(n.Distance, 12))
            .Any(g => g.Count() > 1);

        // An equal number of votes of two labels: with it the winner is determined by
        // the order in which the group appeared and not by a preponderance of votes.
        int topVotes = votes.Count == 0 ? 0 : votes.Values.Max();
        bool voteTie = votes.Values.Count(v => v == topVotes) > 1;

        return new ReadOutcome(predicted, TrustNames[predicted], window, votes, distanceTie, voteTie);
    }
}
