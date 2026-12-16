// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentAlgorithms;

// Production source for E22 dataset routing.
// Predicts the relevant dataset buckets from an E17 predicate vector with KNN voting.
public sealed class PredicateDatasetRouter
{
    public static readonly string[] DatasetNames =
        ["Generic", "CSharp", "TypeScript", "BugFix", "Orchestration", "Tests"];

    // Router memory: the table of accepted lessons. The field is deliberately not readonly:
    // batch admission publishes a new owned table instead of appending to the previous one.
    private List<(int[] Predicates, bool[] Datasets)> _train = [];
    private readonly int _k;
    private readonly int _datasetCount;

    public PredicateDatasetRouter(int k = 3, int datasetCount = 6)
    {
        _k = k;
        _datasetCount = datasetCount;
    }

    // Admit a lesson batch into router memory using owned copies of both arrays in each row.
    public void Train(IReadOnlyList<(int[] Predicates, bool[] Datasets)> examples)
    {
        // Build a new private table separately so that only owned arrays enter memory.
        var ownedRows = new List<(int[] Predicates, bool[] Datasets)>(examples.Count);

        // Transfer each batch row into memory through element-wise copying, not the caller's reference.
        foreach (var example in examples)
        {
            // Allocate an owned predicate array with exactly the length supplied by the caller.
            var ownedPredicates = new int[example.Predicates.Length];

            // Copy predicate values into the owned array: the caller's reference does not enter memory.
            Array.Copy(example.Predicates, ownedPredicates, ownedPredicates.Length);

            // Allocate an owned label array with the same length supplied by the caller:
            // preserve the existing width policy: reading pads a short mask with false values
            // and still ignores elements beyond the number of buckets.
            var ownedDatasets = new bool[example.Datasets.Length];

            // Copy label values into the owned array: the caller's second reference is detached as well.
            Array.Copy(example.Datasets, ownedDatasets, ownedDatasets.Length);

            // Add a row whose two arrays belong to the router to the memory table.
            ownedRows.Add((ownedPredicates, ownedDatasets));
        }

        // Publish the assembled table as a whole, making it the router memory.
        _train = ownedRows;
    }

    public bool[] Predict(int[] queryPredicates)
    {
        if (_train.Count == 0)
            return Enumerable.Repeat(true, _datasetCount).ToArray();

        // A query without any predicates has nothing to compare: Jaccard distance from an empty
        // set to every nonempty training row is one, so all lessons are
        // equally "close," and the stable sort below simply takes the first stored
        // lesson. Its label resembles a meaningful decision without a basis and depends on
        // lesson insertion order, not the query. The trained router therefore
        // refuses to choose here: return a vector of the required length with no
        // bucket selected. This check comes AFTER the empty-memory branch, so an untrained
        // router retains the previous "take all buckets" default, and BEFORE neighbor
        // search. The pattern `is { Length: 0 }` is deliberately used instead of `Length == 0`:
        // it does not match a null reference, preserving the previous handling of null.
        if (queryPredicates is { Length: 0 })
            // The new array of the required length is already filled with false: no bucket is selected.
            return new bool[_datasetCount];

        var neighbours = _train
            .OrderBy(row => JaccardDistance(queryPredicates, row.Predicates))
            .Take(_k)
            .ToArray();

        // Take(_k) yields fewer rows than _k when memory holds fewer than _k examples,
        // so the majority divisor is the neighbour count actually found, not the configured _k.
        var actualNeighbourCount = neighbours.Length;

        var result = new bool[_datasetCount];
        for (var index = 0; index < _datasetCount; index++)
        {
            var votes = neighbours.Count(row => index < row.Datasets.Length && row.Datasets[index]);
            // A bucket wins when its votes strictly exceed half of the neighbours actually found;
            // integer division is unchanged, so an even split still refuses the bucket.
            result[index] = votes > actualNeighbourCount / 2;
        }

        return result;
    }

    public static bool[] AutoLabel(string source)
    {
        var label = new bool[DatasetNames.Length];
        var lower = source.ToLowerInvariant();

        label[0] = source.Length > 100;
        label[1] = lower.Contains("namespace ", StringComparison.Ordinal) ||
                   lower.Contains("using system", StringComparison.Ordinal);
        label[2] = (lower.Contains("interface ", StringComparison.Ordinal) && lower.Contains("injectable", StringComparison.Ordinal)) ||
                   lower.Contains("export default", StringComparison.Ordinal) ||
                   lower.Contains("@module", StringComparison.Ordinal);
        label[3] = lower.Contains("throw ", StringComparison.Ordinal) ||
                   lower.Contains("catch (", StringComparison.Ordinal) ||
                   NeedsNullCheck(source);
        label[4] = (lower.Contains("flow", StringComparison.Ordinal) && lower.Contains("phase", StringComparison.Ordinal)) ||
                   lower.Contains("orchestrat", StringComparison.Ordinal) ||
                   lower.Contains("pipeline", StringComparison.Ordinal);
        label[5] = lower.Contains("[fact]", StringComparison.Ordinal) ||
                   lower.Contains("[test]", StringComparison.Ordinal) ||
                   lower.Contains("assert.", StringComparison.Ordinal) ||
                   lower.Contains("[testmethod]", StringComparison.Ordinal);

        return label;
    }

    private static bool NeedsNullCheck(string source)
    {
        var lower = source.ToLowerInvariant();
        return lower.Contains(".", StringComparison.Ordinal) &&
               !lower.Contains(" null", StringComparison.Ordinal) &&
               !lower.Contains("is null", StringComparison.Ordinal);
    }

    private static double JaccardDistance(int[] left, int[] right)
    {
        var leftSet = new HashSet<int>(left);
        var rightSet = new HashSet<int>(right);
        var intersection = leftSet.Count(rightSet.Contains);
        var union = leftSet.Count + rightSet.Count - intersection;
        return union == 0 ? 0.0 : 1.0 - (double)intersection / union;
    }
}
