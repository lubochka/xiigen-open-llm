using System.Text.Json;
using P2201;
using Tokenizer;
using HnswIndex = P2201.Native.HnswIndex;

namespace AgentInfrastructure.Logical;

// PRIMARY requires a frozen tokenizer and incremental Add, not Train's full rebuild.
// Native vectorizer, ExecuteAsync, Add/Search and graph persistence are retained.
public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    public static ExperimentProbe ActiveProbe { get; set; } = new();
    public GraphEvidence InspectIndex() => _index.Inspect();

    public static (KnnLogicalUnit<TInput,TOutput> Unit, float[][] Vectors) Prepare(
        IReadOnlyList<LogicalKnnTrainingExample<TInput,TOutput>> allTrain, Func<TInput,string> selector)
    {
        var tokenizer = new BpeTokenizer();
        ActiveProbe.BpeFitAttempts++;
        ActiveProbe.BpeInputRows += allTrain.Count;
        tokenizer.Train(string.Join(Environment.NewLine, allTrain.Select(x => selector(x.Input))), 320);
        ActiveProbe.BpeFitsCompleted++;
        var vectors = allTrain.Select(x => Vectorize(tokenizer, selector(x.Input), NormalizePredicates(x.PredicateIds), 64)).ToArray();
        ActiveProbe.PreparedUniqueVectors += vectors.Length;
        var manifest = new LogicalKnnModelManifest("order-memory", "action-order", "code-work-orchestration", 0,
            64, 1, 0, 0, 0, "BPE320 frozen", "native HNSW + common SplitMix64",
            ["01.Tokenizer:BpeTokenizer", "06.VectorSearch:HnswIndex"]);
        return (new("order-memory", "action-order", "code-work-orchestration", tokenizer,
            new HnswIndex(8,64,32,42), new(StringComparer.Ordinal), selector, 64,1,0,manifest), vectors);
    }
    public void ContinueAdd(LogicalKnnTrainingExample<TInput,TOutput> lesson, float[] frozenVector)
    {
        ActiveProbe.LessonPresentations++;
        ActiveProbe.TrainingAddAttempts++;
        _index.Add(frozenVector.ToArray(), lesson.ExampleId);
        _examples.Add(lesson.ExampleId, lesson);
        ActiveProbe.TrainingAddsCompleted++;
        Manifest = Manifest with { TrainingExampleCount = _examples.Count };
    }
    public void SaveExperimentState(string root, bool includeLegacy = false)
    {
        Directory.CreateDirectory(root);
        var errors = new List<Exception>();
        try { _tokenizer.Save(Path.Combine(root,"tokenizer.json")); } catch(Exception e) { errors.Add(e); }
        try { _index.Save(Path.Combine(root,"index.json")); } catch(Exception e) { errors.Add(e); }
        if (includeLegacy)
            try { _index.Save(Path.Combine(root,"index-legacy.json"), includeRng:false); } catch(Exception e) { errors.Add(e); }
        try { Program.WritePath(Path.Combine(root,"state.json"), new StateBundle<TInput,TOutput>(
            _unitId,_unitRole,_domainTag,_vectorDimensions,_k,_confidenceFloor,
            Manifest with { TrainingExampleCount = _examples.Count }, _examples.Values.ToArray())); } catch(Exception e) { errors.Add(e); }
        if(errors.Count>0) throw new AggregateException(errors);
    }
    public static KnnLogicalUnit<TInput,TOutput> RestoreExperimentState(string root, bool restoreRng, Func<TInput,string> selector)
    {
        ActiveProbe.RestoreAttempts++;
        var state = JsonSerializer.Deserialize<StateBundle<TInput,TOutput>>(File.ReadAllText(Path.Combine(root,"state.json")))!;
        var tokenizer = BpeTokenizer.Load(Path.Combine(root,"tokenizer.json"));
        var index = HnswIndex.Load(Path.Combine(root,restoreRng ? "index.json" : "index-legacy.json"),restoreRng);
        var result = new KnnLogicalUnit<TInput,TOutput>(state.UnitId,state.Role,state.Domain,tokenizer,index,
            state.Examples.ToDictionary(x=>x.ExampleId,StringComparer.Ordinal),selector,state.Dimensions,state.K,state.Floor,state.Manifest);
        ActiveProbe.RestoresCompleted++;
        return result;
    }
}
public sealed record StateBundle<TInput,TOutput>(string UnitId,string Role,string Domain,int Dimensions,int K,double Floor,
    LogicalKnnModelManifest Manifest,LogicalKnnTrainingExample<TInput,TOutput>[] Examples);
