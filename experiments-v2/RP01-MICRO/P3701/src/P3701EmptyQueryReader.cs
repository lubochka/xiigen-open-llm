// ═══════════════════════════════════════════════════════════════════════════
// THE HEADER OF A NARROW COPY OF PRODUCT CODE
//
// The source of the copy:
//   the path          22.AgentAlgorithms/Context/PredicateDatasetRouter.cs
//   the date taken    29 October 2026
//   the SHA-256 fingerprint of the file
//                   7c425fac42bdffbf6164e6f28a28a198fc2b32d91cb4776c46ade31c7802f17e
//   the Git fingerprint   6dff162dc711636df7a9b6247e69dd8110bb714e
//   the tip of the branch 6aec654a9e692753b1eebb2b15e2a6af9a613bf8 at the moment of taking
//   the state of the file: AN UNCOMMITTED edit of another performer already lay in
//                   the working tree: the divisor of the threshold of votes was replaced from
//                   "half of the GIVEN number of neighbours" (`votes > _k / 2`) by
//                   "half of the ACTUALLY found number of neighbours"
//                   (`votes > actualNeighbourCount / 2`). Exactly the NEW divisor
//                   is copied. The launcher rechecks the fingerprint once
//                   more DIRECTLY before the run and records the result
//                   in results/attempt-0001/product-source-reconciliation.json;
//                   the host of the experiment itself repeats the same comparison already in the
//                   workflow and stops if the copy diverged from
//                   the executed source.
//
// Why a copy is needed at all. The class `PredicateDatasetRouter` is declared `sealed`,
// its memory `_train`, the number of neighbours `_k`, the size of the vector of labels
// `_datasetCount` and the measure of proximity `JaccardDistance` are private. It is impossible to inherit and
// insert one check before the neighbour search. Therefore reader B
// reads the very same product trained state (through reflection) in the same
// order of selecting the neighbours and differs by exactly one added check.
//
// WHAT IS COPIED LINE BY LINE (on the left is the line of the original at the moment of taking):
//   33-34  the branch of an empty memory: "there is not a single row → return all sets
//          as true". Copied verbatim and NOT changed: the assigned factor
//          lies in an empty REQUEST and not in an empty MEMORY.
//   36-39  the selection of the neighbours: order the training rows by the Jaccard measure from
//          the request and take the first `_k`. Copied verbatim, including
//          `OrderBy`: this is a stable sorting, so at equal
//          distances the order of the rows stays the order of adding them. Exactly
//          this fact is checked by the experiment.
//   43     `var actualNeighbourCount = neighbours.Length;` is the actually
//          found number of neighbours. Copied verbatim from the NEW state
//          of the product.
//   45-52  the blank of the vector of the answer, the count of the votes for every basket and
//          the comparison `votes > actualNeighbourCount / 2`. Copied
//          verbatim, the integer division is kept.
//   54     the return of the vector of the answer. Copied verbatim.
//   92-96  the body of the Jaccard measure `JaccardDistance`. Copied verbatim because
//          it is private (`private static`) and unavailable from the experiment, and
//          the order of the neighbours must match the product one.
//
// WHAT IS ADDED AND WHERE EXACTLY, THE ONLY FACTOR:
//   between lines 34 and 36 of the original one check is added:
//   "if there is not a single feature in the request, return all baskets as false".
//   It stands AFTER the branch of an empty memory and BEFORE the neighbour search, exactly as
//   assigned by the passport ("B before the search returns all-false for empty
//   features; the other requests are unchanged"). The branch of an empty memory is deliberately
//   left above the guard so that the factor does not touch the second case. In this
//   experiment reader B is called only on a TRAINED memory, so the order
//   of these two branches cannot affect a single measured answer; this
//   is checked in the raw journal by the field empty_memory_branch.
//
// WHAT IS DELIBERATELY NOT CARRIED OVER AND WHY:
//   25-29  the writer of the memory `Train`. It is not copied: both settings of the memory
//          are trained by the REAL product writer, otherwise the training chain
//          "writer → state → reader" would be a forgery.
//   57-80  the producer of labels `AutoLabel`. It is not copied and not called:
//          the labels in this experiment are set by the passport literally, no text
//          is given at the input at all.
//   82-88  the mark of a missing null check `NeedsNullCheck`. It is not
//          copied: only `AutoLabel` needs it.
//   12-13  the list of the names of the data sets `DatasetNames`. It is not copied: it
//          is public and is read directly from the product.
//   19-23  the constructor. It is not copied: the experiment itself creates the instances
//          by the product constructor with an explicit number of neighbours 1.
//
// The copied non-empty lines of the product algorithm: 18
// (33, 34, 36, 37, 38, 39, 43, 45, 46, 47, 48, 51, 52, 54, 92, 93, 94, 95, 96
//  without the comment lines of the original; lines 49-50 and 41-42 are comments
//  of the original, they are carried over by the meaning and not as executable code).
// Changed among the copied ones: NOT A SINGLE ONE. Added lines: one check.
// ═══════════════════════════════════════════════════════════════════════════

namespace P3701Experiment;

using System.Reflection;
using AgentAlgorithms;

// The reader of the trained memory of the router. It can read it by two
// rules: the former product one (without any guard of an empty request) and
// the one being checked (an empty request is a refusal to choose a basket).
internal static class P3701EmptyQueryReader
{
    // Which rule to apply at the reading.
    internal enum QueryGuardRule
    {
        // The former product behaviour: there is no guard of an empty request at all.
        // This is the control that the factor is the only one: its answer must match
        // the answer of the real product Predict on the same instance.
        LegacyNoGuard,

        // The behaviour of reader B being checked: a request without a single feature
        // receives the answer "not a single basket is chosen".
        EmptyQueryAbstain
    }

    // The full analysis of one reading of the memory: the answer itself and everything that explains it.
    internal sealed record ReadOutcome(
        bool[] Answer,
        bool EmptyMemoryBranch,
        bool EmptyQueryGuardFired,
        int ActualNeighbours,
        int AssignedK,
        int ThresholdExclusiveNewRule,
        int ThresholdExclusiveOldRule,
        int[] VotesPerBucket,
        string ChosenNeighbourHuman,
        double[] DistancesInMemoryOrder,
        string RuleText);

    // The reflection to the private memory of the product. This is a reading of the state and not an edit
    // of the product: not a single field is written here.
    private static readonly FieldInfo TrainField =
        typeof(PredicateDatasetRouter).GetField("_train", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("закрытое поле памяти _train у PredicateDatasetRouter не найдено");

    // The reflection to the private number of neighbours: it must be the same in both settings.
    private static readonly FieldInfo KField =
        typeof(PredicateDatasetRouter).GetField("_k", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("закрытое поле числа соседей _k у PredicateDatasetRouter не найдено");

    // The reflection to the private size of the vector of labels.
    private static readonly FieldInfo DatasetCountField =
        typeof(PredicateDatasetRouter).GetField("_datasetCount", BindingFlags.NonPublic | BindingFlags.Instance)
        ?? throw new InvalidOperationException("закрытое поле размера вектора _datasetCount у PredicateDatasetRouter не найдено");

    // The counters of the calls of private fields: they are neither lessons nor predictions,
    // so they go as a separate group in metrics.json.
    internal static int MemoryFieldReads { get; private set; }
    internal static int ConfigFieldReads { get; private set; }

    // Read the training rows lying in the memory of the router right now.
    internal static List<(int[] Predicates, bool[] Datasets)> ReadMemory(PredicateDatasetRouter router)
    {
        MemoryFieldReads++;
        return (List<(int[] Predicates, bool[] Datasets)>)TrainField.GetValue(router)!;
    }

    // Read the given number of neighbours of this instance.
    internal static int ReadAssignedK(PredicateDatasetRouter router)
    {
        ConfigFieldReads++;
        return (int)KField.GetValue(router)!;
    }

    // Read the size of the vector of labels of this instance.
    internal static int ReadDatasetCount(PredicateDatasetRouter router)
    {
        ConfigFieldReads++;
        return (int)DatasetCountField.GetValue(router)!;
    }

    // One reading of the memory by the chosen rule.
    internal static ReadOutcome Read(
        PredicateDatasetRouter router,
        int[] queryPredicates,
        QueryGuardRule rule)
    {
        // The same three values that the original uses: the memory, the given
        // number of neighbours and the size of the vector of labels.
        var train = ReadMemory(router);
        var k = ReadAssignedK(router);
        var datasetCount = ReadDatasetCount(router);

        // ── The copied lines 33-34: the branch of an empty memory ───────────────────
        // The passport did not assign changing it; the factor lies in an empty REQUEST.
        if (train.Count == 0)
        {
            return new ReadOutcome(
                Answer: Enumerable.Repeat(true, datasetCount).ToArray(),
                EmptyMemoryBranch: true,
                EmptyQueryGuardFired: false,
                ActualNeighbours: 0,
                AssignedK: k,
                ThresholdExclusiveNewRule: 0,
                ThresholdExclusiveOldRule: k / 2,
                VotesPerBucket: new int[datasetCount],
                ChosenNeighbourHuman: "память пуста: соседей нет вовсе",
                DistancesInMemoryOrder: [],
                RuleText: "ветка пустой памяти оригинала (строки 33-34): все корзины истинны");
        }

        // ── THE ONLY ADDED CHECK ─────────────────────────────────
        // It stands after the branch of an empty memory and BEFORE the neighbour search.
        if (rule == QueryGuardRule.EmptyQueryAbstain && queryPredicates.Length == 0)
        {
            return new ReadOutcome(
                Answer: new bool[datasetCount],
                EmptyMemoryBranch: false,
                EmptyQueryGuardFired: true,
                ActualNeighbours: 0,
                AssignedK: k,
                ThresholdExclusiveNewRule: 0,
                ThresholdExclusiveOldRule: k / 2,
                VotesPerBucket: new int[datasetCount],
                ChosenNeighbourHuman: "соседей не искали: в запросе нет ни одного признака",
                DistancesInMemoryOrder: train
                    .Select(row => JaccardDistance(queryPredicates, row.Predicates))
                    .ToArray(),
                RuleText: "добавленная охрана: запрос без признаков — ни одна корзина не выбрана");
        }

        // ── The copied lines 36-39: the selection of the neighbours ─────────────────────────
        var neighbours = train
            .OrderBy(row => JaccardDistance(queryPredicates, row.Predicates))
            .Take(k)
            .ToArray();

        // ── The copied line 43: the actually found number of neighbours ───────
        var actualNeighbourCount = neighbours.Length;

        // ── The copied lines 45-52: the votes and the threshold ────────────────────────
        var result = new bool[datasetCount];
        var votesPerBucket = new int[datasetCount];
        for (var index = 0; index < datasetCount; index++)
        {
            var votes = neighbours.Count(row => index < row.Datasets.Length && row.Datasets[index]);
            votesPerBucket[index] = votes;
            result[index] = votes > actualNeighbourCount / 2;
        }

        // The diagnostics that does NOT enter the answer: the distances to every row of the memory
        // in the order of putting them and a human description of the chosen neighbour.
        var distances = train
            .Select(row => JaccardDistance(queryPredicates, row.Predicates))
            .ToArray();
        var chosen = neighbours.Length == 0
            ? "соседей не найдено"
            : $"признаки [{string.Join(",", neighbours[0].Predicates)}]";

        // ── The copied line 54: the return of the answer ───────────────────────────
        return new ReadOutcome(
            Answer: result,
            EmptyMemoryBranch: false,
            EmptyQueryGuardFired: false,
            ActualNeighbours: actualNeighbourCount,
            AssignedK: k,
            ThresholdExclusiveNewRule: actualNeighbourCount / 2,
            ThresholdExclusiveOldRule: k / 2,
            VotesPerBucket: votesPerBucket,
            ChosenNeighbourHuman: chosen,
            DistancesInMemoryOrder: distances,
            RuleText: rule == QueryGuardRule.LegacyNoGuard
                ? "построчная копия продукта без охраны пустого запроса"
                : "построчная копия продукта; охрана пустого запроса не сработала, признаки есть");
    }

    // ── The copied lines 92-96: the Jaccard measure ──────────────────────────────
    // It is copied verbatim because it is private in the product, and the order
    // of the neighbours of the copy must match the product one.
    private static double JaccardDistance(int[] left, int[] right)
    {
        var leftSet = new HashSet<int>(left);
        var rightSet = new HashSet<int>(right);
        var intersection = leftSet.Count(rightSet.Contains);
        var union = leftSet.Count + rightSet.Count - intersection;
        return union == 0 ? 0.0 : 1.0 - (double)intersection / union;
    }
}
