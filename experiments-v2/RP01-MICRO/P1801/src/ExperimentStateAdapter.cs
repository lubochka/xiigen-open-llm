using System.Text.Json;
using P1801;
using Tokenizer;
using VectorSearch;

namespace AgentInfrastructure.Logical;

// Local persistence/fault seam; the native training, vectorizer and HNSW stay in use.
public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    public static ExperimentProbe ActiveProbe { get; set; } = new();
    public bool GuardDimensions { get; set; }
    public bool TruncateNextQuery { get; set; }

    public void SaveExperimentState(string root)
    {
        Directory.CreateDirectory(root);
        var errors = new List<Exception>();
        // Preserve every available component even if a later write fails.
        try { _tokenizer.Save(Path.Combine(root, "tokenizer.json")); } catch (Exception e) { errors.Add(e); }
        try { _index.Save(Path.Combine(root, "index.json")); } catch (Exception e) { errors.Add(e); }
        try
        {
            Program.WritePath(Path.Combine(root, "state.json"), new StateBundle<TInput, TOutput>(
                _unitId, _unitRole, _domainTag, _vectorDimensions, _k, _confidenceFloor,
                Manifest, _examples.Values.ToArray()));
        }
        catch (Exception e) { errors.Add(e); }
        if (errors.Count != 0) throw new AggregateException(errors);
    }

    public static KnnLogicalUnit<TInput, TOutput> RestoreExperimentState(string root, Func<TInput, string> selector)
    {
        var state = JsonSerializer.Deserialize<StateBundle<TInput, TOutput>>(File.ReadAllText(Path.Combine(root, "state.json")))!;
        var tokenizer = BpeTokenizer.Load(Path.Combine(root, "tokenizer.json"));
        var index = HnswIndex.Load(Path.Combine(root, "index.json"));
        ActiveProbe.RestoresCompleted++;
        return new(state.UnitId, state.Role, state.Domain, tokenizer, index,
            state.Examples.ToDictionary(x => x.ExampleId, StringComparer.Ordinal), selector,
            state.Dimensions, state.K, state.Floor, state.Manifest);
    }
}

public sealed record StateBundle<TInput, TOutput>(string UnitId, string Role, string Domain, int Dimensions,
    int K, double Floor, LogicalKnnModelManifest Manifest, LogicalKnnTrainingExample<TInput, TOutput>[] Examples);
