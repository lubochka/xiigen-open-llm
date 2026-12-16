using TensorCore.Randomness;
namespace P2201.Native;

// Common instrumentation: records only draws actually consumed by Add.
public partial class HnswIndex
{
    public List<RngDraw> Draws { get; } = [];
    private double NextRecordedDouble()
    {
        var value = _rng.NextUnitDouble();
        Draws.Add(new(_ids[^1], _rng.CaptureState().ConsumedCursor, value));
        return value;
    }
    public SplitMix64RandomState RngState => _rng.CaptureState();
    public GraphEvidence Inspect() => new(_ids.ToArray(), _vectors.Select(x => x.ToArray()).ToArray(),
        _graph.Select(n => n.Select(l => l.ToArray()).ToArray()).ToArray(), _entryPoint, _maxLevel,
        _graph.Select(x => x.Count - 1).ToArray(), _graph.Sum(x => x[0].Count), RngState, Draws.ToArray());
}
