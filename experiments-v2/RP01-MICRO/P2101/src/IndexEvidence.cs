using P2101;
namespace P2101.Native;

public partial class HnswIndex
{
    public bool GuardIngress { get; set; }
    public int ExpectedDimensions { get; set; } = 64;
    public int ShapeRejections { get; private set; }
    public int FiniteRejections { get; private set; }
    public float[] CopyStoredVector(int insertionId) => _vectors[insertionId].ToArray();
    // Structural evidence only: no Search, fitting, vectorization or repaired state.
    public IndexEvidence Inspect()
    {
        var seen = new HashSet<int>();
        var pending = new Queue<int>();
        if (_entryPoint >= 0) { seen.Add(_entryPoint); pending.Enqueue(_entryPoint); }
        while (pending.Count > 0)
        {
            var current = pending.Dequeue();
            if (_graph[current].Count == 0) continue;
            foreach (var next in _graph[current][0])
                if (seen.Add(next)) pending.Enqueue(next);
        }
        return new(_vectors.Count, _ids.ToArray(), _vectors.Select(x => x.Length).ToArray(),
            _vectors.Select(x => x.ToArray()).ToArray(),
            _graph.Select(x => x.Select(y => y.ToArray()).ToArray()).ToArray(),
            _entryPoint, _maxLevel, seen.Order().Select(x => _ids[x]).ToArray(),
            _graph.Sum(x => x.Count == 0 ? 0 : x[0].Count), ShapeRejections, FiniteRejections);
    }
}

