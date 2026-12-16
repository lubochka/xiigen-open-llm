using System.Text.Json;
using P1701;
using Tokenizer;
using VectorSearch;

namespace AgentInfrastructure.Logical;

// Experimental state seam around the unchanged native vectorizer/consumer.
public sealed partial class KnnLogicalUnit<TInput, TOutput>
{
    public static ExperimentProbe ActiveProbe { get; set; } = new();

    public void SaveExperimentState(string root)
    {
        Directory.CreateDirectory(root);
        // Each independent state is attempted even if another writer fails.
        var errors = new List<Exception>();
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

    // Assigned negative control: eight encodes, no BPE fit/index build/query.
    public object NoRefitControl(string savedRoot)
    {
        var saved = ReadIndex(savedRoot);
        var cases = _examples.Values.Select(example =>
        {
            ActiveProbe.NoRefitControlEncodes++;
            var vector = Vectorize(_tokenizer, _textSelector(example.Input), NormalizePredicates(example.PredicateIds), _vectorDimensions);
            var stored = saved.Vectors[Array.IndexOf(saved.Ids, example.ExampleId)];
            return new { example.ExampleId, Equal = vector.SequenceEqual(stored), Original = stored, Reencoded = vector };
        }).ToArray();
        Program.Require(cases.All(x => x.Equal), "No-refit component control: vectors differ");
        return new { Cases = cases, AdditionalFits = 0, AdditionalQueries = 0, Scope = "Vector equality on same tokenizer; not an extra behavioral panel" };
    }

    // A intentionally retains stale coordinates. B follows native Train's full reencoding.
    public KnnLogicalUnit<TInput, TOutput> AddWithRefit(
        LogicalKnnTrainingExample<TInput, TOutput> added, bool reencodeOld, string savedRoot, string armRoot,
        out ResourceResult refitResources, out ResourceResult rebuildResources)
    {
        var all = _examples.Values.Append(added).ToArray();
        var saved = ReadIndex(savedRoot);
        var tokenizer = new BpeTokenizer();
        Directory.CreateDirectory(armRoot);
        var fit = new ResourceWindow();
        ActiveProbe.NewLessons++;
        ActiveProbe.BpeInputRows += all.Length;
        ActiveProbe.BpeFitAttempts++;
        tokenizer.Train(string.Join(Environment.NewLine, all.Select(x => _textSelector(x.Input))), 320);
        ActiveProbe.BpeFitsCompleted++;
        refitResources = fit.End();
        // Persist the paid tokenizer before any later build/measurement failure.
        tokenizer.Save(Path.Combine(armRoot, "refitted-tokenizer.json"));
        var index = new HnswIndex(m: 8, efConstruction: 64, efSearch: 32);
        var window = new ResourceWindow();
        ActiveProbe.RebuildAttempts++;
        try
        {
            foreach (var example in all)
            {
                float[] vector;
                var oldPosition = Array.IndexOf(saved.Ids, example.ExampleId);
                if (!reencodeOld && oldPosition >= 0)
                {
                    vector = saved.Vectors[oldPosition].ToArray();
                    ActiveProbe.ReusedOldVectors++;
                }
                else
                {
                    vector = Vectorize(tokenizer, _textSelector(example.Input), NormalizePredicates(example.PredicateIds), _vectorDimensions);
                    ActiveProbe.TrainingTokens[example.ExampleId] = ActiveProbe.LastTokenIds.ToArray();
                    ActiveProbe.RebuildEncodedRows++;
                }
                index.Add(vector, example.ExampleId);
                ActiveProbe.IndexAddsCompleted++;
            }
            ActiveProbe.RebuildsCompleted++;
            rebuildResources = window.End();
        }
        finally
        {
            // Native Save includes graph/levels, vectors, ids and index config.
            index.Save(Path.Combine(armRoot, "paid-rebuild-index.json"));
            Program.WritePath(Path.Combine(armRoot, "paid-examples.json"), all);
        }
        var manifest = Manifest with
        {
            TrainingExampleCount = all.Length,
            TrainingTimeMs = refitResources.WallMilliseconds + rebuildResources.WallMilliseconds,
            ManagedAllocationBytes = refitResources.AllocatedBytes + rebuildResources.AllocatedBytes
        };
        return new(_unitId, _unitRole, _domainTag, tokenizer, index,
            all.ToDictionary(x => x.ExampleId, StringComparer.Ordinal), _textSelector, _vectorDimensions, _k, _confidenceFloor, manifest);
    }

    private static SavedIndex ReadIndex(string root) =>
        JsonSerializer.Deserialize<SavedIndex>(File.ReadAllText(Path.Combine(root, "index.json")))!;
}

public sealed record StateBundle<TInput, TOutput>(string UnitId, string Role, string Domain, int Dimensions,
    int K, double Floor, LogicalKnnModelManifest Manifest, LogicalKnnTrainingExample<TInput, TOutput>[] Examples);
public sealed record SavedIndex(float[][] Vectors, string[] Ids);
