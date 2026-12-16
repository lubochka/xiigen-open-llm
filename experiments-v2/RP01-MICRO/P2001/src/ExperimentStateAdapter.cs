using P2001;

namespace AgentInfrastructure.Logical;

public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    public static ExperimentProbe ActiveProbe { get; set; } = new();
    public GraphReceipt GraphEvidence() => _index.Evidence();
    public float[][] TrainedVectors() => _index.VectorsForEvidence();
    public OracleReceipt<TOutput> ExactOracle(float[] alreadyConsumedQuery)
    {
        var hit = _index.ExactOracle(alreadyConsumedQuery);
        return new(hit.Id, hit.Score, _examples[hit.Id].Output);
    }
    public void SaveExperimentState(string root)
    {
        Directory.CreateDirectory(root);
        var errors = new List<Exception>();
        try { _tokenizer.Save(Path.Combine(root, "tokenizer.json")); } catch (Exception e) { errors.Add(e); }
        try { _index.Save(Path.Combine(root, "index.json")); } catch (Exception e) { errors.Add(e); }
        try { Program.WritePath(Path.Combine(root, "graph-evidence.json"), GraphEvidence()); } catch (Exception e) { errors.Add(e); }
        try
        {
            Program.WritePath(Path.Combine(root, "state.json"), new
            {
                UnitId = _unitId, Role = _unitRole, Domain = _domainTag,
                Dimensions = _vectorDimensions, K = _k, ConfidenceFloor = _confidenceFloor,
                Manifest, Examples = _examples.Values.ToArray(), RestoreClaimed = false,
                GraphRng = "Per-index Random(42), original RandomLevel; generated levels recorded"
            });
        }
        catch (Exception e) { errors.Add(e); }
        if (errors.Count != 0) throw new AggregateException(errors);
    }
}
