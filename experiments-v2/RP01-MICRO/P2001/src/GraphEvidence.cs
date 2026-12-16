namespace P2001;

using VectorSearch;

public partial class SeededHnswIndex
{
    private static (int Low, int High) Edge(int a, int b) => a < b ? (a, b) : (b, a);

    private HashSet<int> Reachable()
    {
        var found = new HashSet<int>();
        if (_entryPoint < 0) return found;
        var pending = new Queue<int>();
        pending.Enqueue(_entryPoint); found.Add(_entryPoint);
        while (pending.TryDequeue(out var node))
            foreach (var other in _graph[node][0])
                if (found.Add(other)) pending.Enqueue(other);
        return found;
    }

    public float[][] VectorsForEvidence() => _vectors.Select(v => v.ToArray()).ToArray();

    // Evaluator-only exhaustive reference. The native Search never calls this.
    public Hit ExactOracle(float[] query)
    {
        OracleScans++;
        var scored = new List<(int Index, float Score)>();
        for (var i = 0; i < _vectors.Count; i++)
        {
            OracleComparisons++;
            scored.Add((i, Distances.CosineSimilarity(query, _vectors[i])));
        }
        var best = scored.OrderByDescending(x => x.Score).ThenBy(x => x.Index).First();
        return new(_ids[best.Index], best.Score);
    }

    public GraphReceipt Evidence()
    {
        var reachable = Reachable().OrderBy(x => x).ToArray();
        var degree = _graph.Select(x => x[0].Count).ToArray();
        return new(Count, _entryPoint, _maxLevel, GeneratedLevels.ToArray(), _ids.ToArray(),
            reachable.Select(x => _ids[x]).ToArray(), degree, degree.Sum(),
            _graph.Sum(n => n.Sum(l => l.Count)), degree.Count(x => x > _m), degree.Count(x => x > 2 * _m),
            _protected.OrderBy(x => x.Low).ThenBy(x => x.High).Select(x => new ProtectedEdge(_ids[x.Low], _ids[x.High])).ToArray(),
            ReversePruneDecisions, ProtectionRegistrations, PreventedDirectedRemovals, ActualDirectedRemovals,
            ForcedParentConnections, ParentDistanceComparisons, OracleScans, OracleComparisons, (long)Count * 64 * sizeof(float),
            (long)_protected.Count * 2 * sizeof(int));
    }
}

public sealed record ProtectedEdge(string First, string Second);
public sealed record GraphReceipt(int Count, int EntryPoint, int MaxLevel, int[] Levels, string[] StoredIds,
    string[] ReachableIds, int[] Level0Degrees, int Level0DirectedEdges, int AllLevelsDirectedEdges,
    int NodesDegreeGreaterThanM, int NodesDegreeGreaterThanLevel0Cap, ProtectedEdge[] ProtectedEdges,
    int ReversePruneDecisions, int ProtectionRegistrations, int PreventedDirectedRemovals,
    int ActualDirectedRemovals, int ForcedParentConnections, int ParentDistanceComparisons, int OracleScans, int OracleComparisons,
    long VectorPayloadBytes, long ProtectedPairIntegerPayloadBytes);
public sealed record OracleReceipt<T>(string Id, float Score, T Output);
