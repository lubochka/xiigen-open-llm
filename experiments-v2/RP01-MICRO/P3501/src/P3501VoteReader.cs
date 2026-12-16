// ═══════════════════════════════════════════════════════════════════════════
// THE HEADER OF A NARROW COPY OF PRODUCT CODE
//
// The source of the copy:
//   the path          22.AgentAlgorithms/Context/PredicateDatasetRouter.cs
//   the date taken    29 October 2026
//   the SHA-256 fingerprint of the file
//                   d0c0307fda975e26fdc3d483cbc8dd3b601002fc836288aeb2be2eb1744607d7
//   the Git fingerprint   f9e1826ddcb051045ae0e5aa17fa50eb0ac1adc6
//   the design snapshot   6e58d068db4de36b82afff49fd8a8f98eba8eb9c, the same fingerprint
//                   of the content, that is, the file did not change since the moment the experiment
//                   was designed. The launcher rechecks this equality once
//                   more before the first lesson and records the result in
//                   results/attempt-0001/source-snapshot-compare.json.
//
// Why a copy is needed at all. The class `PredicateDatasetRouter` is declared
// `sealed`, its memory `_train`, the number of neighbours `_k`, the size of the vector of labels
// `_datasetCount` and the measure of proximity `JaccardDistance` are private. It is impossible to inherit
// and replace one condition of the vote. Therefore arm B reads the very
// same product trained state (through reflection) in the same order
// of selecting the neighbours and differs by exactly one comparison.
//
// WHAT IS COPIED LINE BY LINE (on the left is the line of the original):
//   33-34  the branch of an empty memory: "there is not a single row → return all sets
//          as true". Copied verbatim. The passport directly requires that
//          the branch of an empty memory stays the former one in both arms.
//   36-39  the selection of the neighbours: order the training rows by the Jaccard measure from
//          the request and take the first `_k`. Copied verbatim, including
//          `OrderBy` (a stable sorting: at equal distances the order
//          of the rows stays the order of adding them).
//   41-44  the blank of the vector of the answer and the count of the votes for every data
//          set. Copied verbatim.
//   45     THE ONLY CHANGED LINE. The original: `result[index] = votes
//          > _k / 2;`, the divisor is the GIVEN number of neighbours. Arm B:
//          `votes > actualN / 2`, where `actualN` is the ACTUALLY found number
//          of neighbours, that is, the length of the array `neighbours`. The integer
//          division is kept exactly the same as in the original, otherwise
//          two changes would be compared and not one.
//   48     the return of the vector of the answer. Copied verbatim.
//   84-91  the Jaccard measure `JaccardDistance`. Copied verbatim because
//          it is private (`private static`) and unavailable from the experiment, and the order
//          of the neighbours must match the product one.
//
// WHAT IS DELIBERATELY NOT CARRIED OVER AND WHY:
//   25-29  the writer of the memory `Train`. It is not copied: both arms are trained
//          by the REAL product writer, otherwise the training chain
//          "writer → state → reader" would be a forgery.
//   51-74  the producer of labels `AutoLabel`. It is not copied and not called:
//          the labels in this experiment are set by the passport literally (y and w), no text
//          is given at the input at all.
//   76-82  the mark of a missing null check `NeedsNullCheck`. It is not
//          copied: only `AutoLabel` needs it.
//   12-13  the list of the names of the data sets `DatasetNames`. It is not copied: it
//          is public and is read directly from the product.
//   19-23  the constructor. It is not copied: the experiment itself creates the instance by the product
//          constructor with an explicit number of neighbours 3.
//
// The copied lines of the product algorithm: 17 (33-34, 36-39, 41-45, 48,
// 84-91 without the empty ones). One of them is changed, line 45.
// ═══════════════════════════════════════════════════════════════════════════

namespace P3501Experiment;

using System.Reflection;
using AgentAlgorithms;

// The reader of the trained memory of the router. It can read it by two
// rules of the vote: the former one (the divisor is the given k) and the one being checked
// (the divisor is the actually found number of neighbours).
internal static class P3501VoteReader
{
    // Which rule of the vote to apply at the reading.
    internal enum VoteRule
    {
        // The former rule of the product: a vote passes when votes > k/2.
        LegacyAssignedK,

        // The rule being checked: a vote passes when votes > actualN/2.
        ActualNeighbourCount
    }

    // The full analysis of one reading of the memory: the answer itself and everything that explains it.
    internal sealed record ReadOutcome(
        bool[] Answer,
        int ActualNeighbours,
        int AssignedK,
        int[] VotesPerBucket,
        int ThresholdExclusive,
        string RuleText,
        bool EmptyMemoryBranch);

    // The reflection to the private memory of the product. This is a reading of the state and not an edit
    // of the product: not a single field is written here.
    private static readonly FieldInfo TrainField =
        typeof(PredicateDatasetRouter).GetField("_train", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("закрытое поле памяти _train у PredicateDatasetRouter не найдено");

    // The reflection to the private number of neighbours: it must be the same in the arms.
    private static readonly FieldInfo KField =
        typeof(PredicateDatasetRouter).GetField("_k", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("закрытое поле числа соседей _k у PredicateDatasetRouter не найдено");

    // The reflection to the private size of the vector of labels.
    private static readonly FieldInfo DatasetCountField =
        typeof(PredicateDatasetRouter).GetField("_datasetCount", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("закрытое поле размера вектора _datasetCount у PredicateDatasetRouter не найдено");

    // Read the training rows lying in the memory of the router right now.
    internal static List<(int[] Predicates, bool[] Datasets)> ReadMemory(PredicateDatasetRouter router) =>
        (List<(int[] Predicates, bool[] Datasets)>)TrainField.GetValue(router)!;

    // Read the given number of neighbours of this instance.
    internal static int ReadAssignedK(PredicateDatasetRouter router) =>
        (int)KField.GetValue(router)!;

    // Read the size of the vector of labels of this instance.
    internal static int ReadDatasetCount(PredicateDatasetRouter router) =>
        (int)DatasetCountField.GetValue(router)!;

    // One reading of the memory by the chosen rule of the vote.
    internal static ReadOutcome Read(PredicateDatasetRouter router, int[] queryPredicates, VoteRule rule)
    {
        // The same three values that the product Predict sees inside itself.
        var rows = ReadMemory(router);
        var assignedK = ReadAssignedK(router);
        var datasetCount = ReadDatasetCount(router);

        // A copy of lines 33-34 of the original: an empty memory answers "all sets
        // are true". This is the default "take everything" and not a prediction. The passport
        // requires keeping this branch the same in both arms.
        if (rows.Count == 0)
        {
            return new ReadOutcome(
                Enumerable.Repeat(true, datasetCount).ToArray(),
                0,
                assignedK,
                new int[datasetCount],
                -1,
                "ветка пустой памяти: правило голосования не применяется вовсе",
                true);
        }

        // A copy of lines 36-39 of the original: the neighbours are the first k rows by the ascending
        // Jaccard measure from the request.
        var neighbours = rows
            .OrderBy(row => JaccardDistance(queryPredicates, row.Predicates))
            .Take(assignedK)
            .ToArray();

        // The actually found number of neighbours. In the original this value is not used
        // anywhere: exactly this is the defect being checked.
        var actualNeighbours = neighbours.Length;

        // The threshold: a vote passes STRICTLY above the threshold. The integer division
        // is kept the same as in the original.
        var thresholdExclusive = rule == VoteRule.LegacyAssignedK
            ? assignedK / 2
            : actualNeighbours / 2;

        // The human name of the applied rule will get into the raw data.
        var ruleText = rule == VoteRule.LegacyAssignedK
            ? $"прежнее правило продукта: голос проходит при votes > k/2 = {assignedK}/2 = {thresholdExclusive}"
            : $"проверяемое правило: голос проходит при votes > actualN/2 = {actualNeighbours}/2 = {thresholdExclusive}";

        // A copy of lines 41-44 of the original: the vector of the answer and the count of the votes.
        var result = new bool[datasetCount];
        var votesPerBucket = new int[datasetCount];
        for (var index = 0; index < datasetCount; index++)
        {
            // How many of the found neighbours vote for this data set.
            var votes = neighbours.Count(row => index < row.Datasets.Length && row.Datasets[index]);

            // The votes are kept for the report: without them there is nothing to explain the answer by.
            votesPerBucket[index] = votes;

            // Line 45 of the original is THE ONLY changed place of the experiment.
            result[index] = votes > thresholdExclusive;
        }

        // A copy of line 48 of the original: return the vector of the answer.
        return new ReadOutcome(result, actualNeighbours, assignedK, votesPerBucket, thresholdExclusive, ruleText, false);
    }

    // A copy of lines 84-91 of the original: the Jaccard measure between two sets
    // of features. Copied verbatim because it is private in the product, and
    // the order of the neighbours in the arms must match.
    private static double JaccardDistance(int[] left, int[] right)
    {
        var leftSet = new HashSet<int>(left);
        var rightSet = new HashSet<int>(right);
        var intersection = leftSet.Count(rightSet.Contains);
        var union = leftSet.Count + rightSet.Count - intersection;
        return union == 0 ? 0.0 : 1.0 - (double)intersection / union;
    }
}
