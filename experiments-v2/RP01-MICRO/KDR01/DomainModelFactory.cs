// Experiment KNN-DOMAIN-CONSTRUCTOR-ROUTE-01. The binding "profile -> state + array of
// functions" and the factory of the trainable model.
//
// The registry only resolves a reference to artifacts pinned in advance; it does NOT
// classify the query: the trained router does that. The state and
// the array are taken as ONE binding, so that the model of one
// profile cannot be crossed with the function of another.
namespace Kdp01Probe;

using System.Text.Json;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

// One record of the registry. The identities are checked before the first answer.
public sealed record ProfileBinding(
    string Profile,
    string ModelKind,
    string MemorySchema,
    string StateRef,
    IReadOnlyList<string> PrincipleSpecs);

public sealed class BindingException(string message) : Exception(message);

public sealed class DomainModelFactory
{
    private readonly IReadOnlyDictionary<string, ProfileBinding> _bindings;
    private readonly Dictionary<string, LearnedDomainState> _stateCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DomainKnnLearningModel> _learnerCache = new(StringComparer.Ordinal);

    public DomainModelFactory(IReadOnlyDictionary<string, ProfileBinding> bindings)
        => _bindings = bindings;

    public int ConstructorCalls { get; private set; }

    public int StateLoads { get; private set; }

    public ProfileBinding Resolve(string profile)
    {
        // A missing binding is an explicit error. There is no silent fallback to CS.
        if (!_bindings.TryGetValue(profile, out var binding))
            throw new BindingException($"NO_BINDING_FOR_PROFILE:{profile}");

        return binding;
    }

    public LearnedDomainState LoadState(ProfileBinding binding)
    {
        if (_stateCache.TryGetValue(binding.StateRef, out var cached))
            return cached;

        var loaded = LoadFreshState(binding);
        _stateCache[binding.StateRef] = loaded;
        return loaded;
    }

    // The same load past the cache: needed when the state will be extended with a new
    // lesson and the original one must stay unchanged.
    public LearnedDomainState LoadFreshState(ProfileBinding binding)
    {
        var directory = binding.StateRef;
        if (!Directory.Exists(directory) || !File.Exists(Path.Combine(directory, "bundle.json")))
            throw new BindingException($"MISSING_TRAINED_STATE:{binding.StateRef}");

        var model = new LlmModel(new ModelConfig
        {
            VocabSize = 512,
            ContextLen = 64,
            HiddenDim = 16,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 32
        });
        model.LoadCheckpoint(Path.Combine(directory, "model.bin"));
        var tokenizer = BpeTokenizer.Load(Path.Combine(directory, "tokenizer.json"));
        // The graph is loaded and not rebuilt from the vectors.
        var index = HnswIndex.Load(Path.Combine(directory, "index.json"));
        var examples = File.ReadAllLines(Path.Combine(directory, "examples.jsonl"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonSerializer.Deserialize<LearnedCandidate>(line)!)
            .ToArray();
        if (examples.Length == 0)
            throw new BindingException($"EMPTY_TRAINED_STATE:{binding.StateRef}");

        StateLoads++;
        return new LearnedDomainState(binding.Profile, binding.StateRef, model, tokenizer, index, examples);
    }

    // The catalogue restores the functions by identifier and version: arbitrary
    // delegates are not serialised.
    public static IKnnPrinciple CreatePrinciple(string spec)
    {
        var parts = spec.Split('/');
        if (parts.Length != 2)
            throw new BindingException($"MALFORMED_PRINCIPLE_SPEC:{spec}");
        var id = parts[0];
        var version = parts[1];
        if (!string.Equals(version, "v1", StringComparison.Ordinal))
            throw new BindingException($"UNKNOWN_PRINCIPLE_VERSION:{spec}");

        return id switch
        {
            "cs.ast-path" => new CsharpAstPathPrinciple(),
            "cs.predecessors" => new CsharpPredecessorsPrinciple(),
            "en.time-frame" => new TimeFramePrinciple("EN", ["every day", "each day", "daily"], ["yesterday", "last night"], ["tomorrow"], ["not"], allowEventLink: true),
            "en.construction" => new EnglishConstructionPrinciple(),
            "en.prefix-frequency" => new PrefixFrequencyPrinciple("EN"),
            "ru.time-frame" => new TimeFramePrinciple("RU", ["каждый день", "ежедневно"], ["вчера", "прошлой ночью"], ["завтра"], ["не"], allowEventLink: false),
            "ru.prefix-frequency" => new PrefixFrequencyPrinciple("RU"),
            "he.time-frame" => new TimeFramePrinciple("HE", ["כל יום"], ["אתמול"], ["מחר"], ["לא"], allowEventLink: false),
            "he.prefix-frequency" => new PrefixFrequencyPrinciple("HE"),
            "or.parent-goal" => new OrchestrationParentGoalPrinciple(),
            "or.predecessor-stage" => new OrchestrationPredecessorStagePrinciple(),
            _ => throw new BindingException($"UNKNOWN_PRINCIPLE_ID:{spec}")
        };
    }

    // The model is built from one binding. The cache key includes the profile, the reference to
    // the state and the versions of the functions: the cache does not return the first object ever
    // created for all queries.
    public (DomainKnnLearningModel Learner, LearnedDomainState State, IReadOnlyList<string> Specs) Create(
        string profile,
        bool withPrinciples)
    {
        var binding = Resolve(profile);
        var state = LoadState(binding);
        var specs = withPrinciples ? binding.PrincipleSpecs : [];
        var key = $"{binding.Profile}|{binding.StateRef}|{string.Join(',', specs)}";
        if (_learnerCache.TryGetValue(key, out var cached))
            return (cached, state, specs);

        var principles = specs.Select(CreatePrinciple).ToArray();
        // A function of a foreign profile is rejected by the constructor itself before the answer.
        var learner = new DomainKnnLearningModel(state, principles);
        _learnerCache[key] = learner;
        ConstructorCalls++;
        return (learner, state, specs);
    }

    // The same binding, but on an explicitly given state: needed to continue
    // the training of the chosen model and for reading after a reload.
    public (DomainKnnLearningModel Learner, IReadOnlyList<string> Specs) CreateOn(
        LearnedDomainState state,
        string profile,
        bool withPrinciples)
    {
        var binding = Resolve(profile);
        var specs = withPrinciples ? binding.PrincipleSpecs : [];
        var learner = new DomainKnnLearningModel(state, specs.Select(CreatePrinciple).ToArray());
        ConstructorCalls++;
        return (learner, specs);
    }
}
