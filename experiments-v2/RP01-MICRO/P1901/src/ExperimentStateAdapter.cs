using P1901;

namespace AgentInfrastructure.Logical;

// Experiment-only observation/persistence seam. No load path: alias must stay live.
public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    public static ExperimentProbe ActiveProbe { get; set; } = new();

    public bool SharesOutputReference(string id, TOutput callerOutput) =>
        ReferenceEquals(_examples[id].Output, callerOutput);

    public TOutput StoredOutputForEvidence(string id) => _examples[id].Output;

    public void SaveExperimentState(string root)
    {
        Directory.CreateDirectory(root);
        var errors = new List<Exception>();
        try { _tokenizer.Save(Path.Combine(root, "tokenizer.json")); } catch (Exception e) { errors.Add(e); }
        try { _index.Save(Path.Combine(root, "index.json")); } catch (Exception e) { errors.Add(e); }
        try
        {
            Program.WritePath(Path.Combine(root, "state.json"), new
            {
                UnitId = _unitId, Role = _unitRole, Domain = _domainTag,
                Dimensions = _vectorDimensions, K = _k, ConfidenceFloor = _confidenceFloor,
                Manifest, Examples = _examples.Values.ToArray(), RestoreClaimed = false
            });
        }
        catch (Exception e) { errors.Add(e); }
        if (errors.Count != 0) throw new AggregateException(errors);
    }
}
