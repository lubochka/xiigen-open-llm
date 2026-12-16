// Isolated implementations of two existing product contracts.
//
// Why they are here. The product route classifier
// `SemanticCompiler29.RouteClassifier` inherits the base service of project 29, and
// its constructor requires a storage and an event journal. Without them the object cannot
// be built. Therefore the experiment gives it two minimal implementations of the already existing
// contracts `ICompilerStorage` and `ICompilerEventLogger`.
//
// What they are NOT. This is not product code and not a copy of it: not a single line
// of a product algorithm is here. They do not enter the computation of the answer: both
// overloads of the classifier do not call the storage and the journal. The counters
// below exist exactly so that this can be checked by a number and not
// by a promise: the report gets how many times during the whole run the classifier
// saved, loaded or wrote anything into the journal.

namespace P3801Experiment;

using SemanticCompiler29;

// The storage of the experiment: it keeps the records in the memory of the process and counts the calls.
internal sealed class CountingInMemoryCompilerStorage : ICompilerStorage
{
    // The records themselves; zero records are expected during the whole run.
    private readonly Dictionary<string, PipelineOutput> _items = new(StringComparer.Ordinal);

    // How many times the storage was asked to save a result.
    public int SaveCalls { get; private set; }

    // How many times the storage was asked to return a result saved earlier.
    public int LoadCalls { get; private set; }

    // Save a result under a key, with a count of the call.
    public void Save(string key, PipelineOutput output)
    {
        SaveCalls++;
        _items[key] = output;
    }

    // Return a result saved earlier or null, with a count of the call.
    public PipelineOutput? Load(string key)
    {
        LoadCalls++;
        return _items.TryGetValue(key, out var output) ? output : null;
    }
}

// The event journal of the experiment: it prints nothing, it only counts the calls.
internal sealed class CountingCompilerEventLogger : ICompilerEventLogger
{
    // How many events the classifier recorded during the whole run; zero is expected.
    public int LogCalls { get; private set; }

    // Accept one event, with a count of the call and without side actions.
    public void Log(StandardEvent evt) => LogCalls++;
}
