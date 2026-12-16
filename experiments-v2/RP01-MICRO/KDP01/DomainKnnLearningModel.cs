// Experiment KNN-DOMAIN-PRINCIPLES-01. An experimental shell over the trained
// KNN memory of project 18.
//
// The provenance of the copy: the logic of choosing the candidate is a line-by-line copy of
// TransformerEmbeddingKnnLogicalUnit.ScoreCandidates and ExecuteAsync from
// 18.CapabilityTraining/LlmIngredientLogicalUnits.cs (lines 190-275 at the slice
// b917116b1b85f25df9a9e69a114cae29c336ba6b). The fusion weights .45/.35/.20, the way
// of normalising BM25, the order on a tie and the confidence formula are kept character
// for character. The product file was not changed; the match of the copy with the real module
// is checked by a separate panel of 40 answers of the live native Unit.
namespace Kdp01Probe;

using System.Globalization;
using Embeddings;
using SemanticCompilerAdapter;
using Tokenizer;
using TransformerModel;
using VectorSearch;

// The trained state of the profile: the frozen encoder, the tokenizer, the index and
// the learned examples themselves. The answer is always taken from here.
public sealed class LearnedDomainState
{
    public LearnedDomainState(
        string profile,
        string stateName,
        LlmModel model,
        BpeTokenizer tokenizer,
        HnswIndex index,
        IReadOnlyList<LearnedCandidate> examples)
    {
        Profile = profile;
        StateName = stateName;
        Model = model;
        Tokenizer = tokenizer;
        Index = index;
        Examples = examples;
        ById = examples.ToDictionary(example => example.ExampleId, StringComparer.Ordinal);
        PrincipleState = new ReadOnlyPrincipleState(examples);
        Embedding = new EmbeddingModel(model, tokenizer, maxLen: Math.Min(64, model.Config.ContextLen));
    }

    public string Profile { get; }

    public string StateName { get; }

    public LlmModel Model { get; }

    public BpeTokenizer Tokenizer { get; }

    public HnswIndex Index { get; }

    public IReadOnlyList<LearnedCandidate> Examples { get; }

    public IReadOnlyDictionary<string, LearnedCandidate> ById { get; }

    public ReadOnlyPrincipleState PrincipleState { get; }

    public EmbeddingModel Embedding { get; }
}

// A candidate with the native score already computed. One and the same list is given to all
// the arms of one query and state; this is a requirement of the card.
public sealed record NativeScoredCandidate(string ExampleId, double NativeScore);

// The model's answer: either a chosen learned example or an explicit absence of an answer.
public sealed record DomainKnnAnswer(
    bool HasAnswer,
    string? ExampleId,
    string? Output,
    double Confidence,
    string ErrorCode,
    IReadOnlyList<string> CandidateIds,
    IReadOnlyDictionary<string, double> NativeScores,
    IReadOnlyDictionary<string, double> FinalScores,
    IReadOnlyList<string> PrincipleNotes);

public sealed class DomainKnnLearningModel
{
    private const double PrincipleBudget = 0.20;

    private readonly LearnedDomainState _state;
    private readonly IKnnPrinciple[] _principles;
    private readonly double _weight;

    // The former call: the ranking is exactly as in project 18.
    public DomainKnnLearningModel(LearnedDomainState state)
        : this(state, [])
    {
    }

    // An additional constructor: the same answer from memory plus an array of functions.
    public DomainKnnLearningModel(LearnedDomainState state, IReadOnlyList<IKnnPrinciple> principles)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(principles);

        _state = state;
        // The array is copied: a later change of the original list does not change the model.
        _principles = [.. principles];

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var principle in _principles)
        {
            var descriptor = principle.Descriptor;
            // The checks before any answer and before any training.
            if (!seen.Add(descriptor.Id))
                throw new ArgumentException($"DUPLICATE_PRINCIPLE_ID:{descriptor.Id}");
            if (double.IsNaN(descriptor.Weight) || descriptor.Weight < 0.0)
                throw new ArgumentException($"INVALID_PRINCIPLE_WEIGHT:{descriptor.Id}");
            if (!string.Equals(descriptor.Profile, state.Profile, StringComparison.Ordinal))
                throw new ArgumentException($"FOREIGN_PRINCIPLE_PROFILE:{descriptor.Id}:{descriptor.Profile}");
            if (!string.Equals(descriptor.Version, "v1", StringComparison.Ordinal))
                throw new ArgumentException($"UNKNOWN_PRINCIPLE_VERSION:{descriptor.Id}:{descriptor.Version}");
        }

        // The weights in this experiment are equal: 1/m for each assigned function.
        _weight = _principles.Length == 0 ? 0.0 : 1.0 / _principles.Length;
    }

    public int PrincipleCount => _principles.Length;

    // The native search and the native fusion of scores: computed once per query and
    // state, then reused by all the arms.
    public IReadOnlyList<NativeScoredCandidate> NativeCandidates(string input)
    {
        if (_state.Examples.Count == 0)
            return [];

        var queryVector = _state.Embedding.Embed(input);
        var found = _state.Index
            .Search(queryVector, topK: Math.Max(1, _state.Examples.Count))
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.id) && _state.ById.ContainsKey(candidate.id))
            .ToArray();
        if (found.Length == 0)
            return [];

        var queryTokens = Tokenize(input);
        var raw = new List<(string Id, double Vector, double Lexical, double Pattern)>();
        foreach (var candidate in found)
        {
            var example = _state.ById[candidate.id];
            var vectorScore = Math.Clamp((candidate.score + 1.0) / 2.0, 0.0, 1.0);
            var lexicalScore = Bm25Like(queryTokens, example.Text);
            var patternScore = string.Equals(ClassifyPattern(input), ClassifyPattern(example.Text), StringComparison.Ordinal)
                ? 1.0
                : 0.0;
            raw.Add((candidate.id, vectorScore, lexicalScore, patternScore));
        }

        var maxLexical = raw.Count == 0 ? 1.0 : Math.Max(1.0e-9, raw.Max(score => score.Lexical));
        return raw
            .Select(score =>
            {
                var normalizedLexical = Math.Clamp(score.Lexical / maxLexical, 0.0, 1.0);
                var fused = (score.Vector * 0.45) + (normalizedLexical * 0.35) + (score.Pattern * 0.20);
                return new NativeScoredCandidate(score.Id, fused);
            })
            .ToArray();
    }

    // The answer: the array of functions changes only the order of the candidates already found.
    public DomainKnnAnswer Answer(QueryContext query, IReadOnlyList<NativeScoredCandidate> candidates)
    {
        if (_state.Examples.Count == 0)
            return Empty("NO_LEARNED_EXAMPLES");
        if (candidates.Count == 0)
            return Empty("NO_NEAREST_EXAMPLE");

        var nativeScores = new Dictionary<string, double>(StringComparer.Ordinal);
        var finalScores = new Dictionary<string, double>(StringComparer.Ordinal);
        var notes = new List<string>();

        foreach (var candidate in candidates)
        {
            var example = _state.ById[candidate.ExampleId];
            nativeScores[candidate.ExampleId] = candidate.NativeScore;

            var added = 0.0;
            foreach (var principle in _principles)
            {
                var score = principle.Evaluate(query, example, _state.PrincipleState);
                // An inapplicable function stays zero; the weights of the others are not
                // renormalised, as set by the card.
                var value = score.Applicable ? Math.Clamp(score.Value, -1.0, 1.0) : 0.0;
                added += _weight * principle.Descriptor.Weight * value;
                notes.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{candidate.ExampleId}|{principle.Descriptor.Id}|applicable={score.Applicable}|value={value:0.0000}|{score.Reason}"));
            }

            // An empty array adds nothing and does not round anew.
            finalScores[candidate.ExampleId] = _principles.Length == 0
                ? candidate.NativeScore
                : candidate.NativeScore + (PrincipleBudget * added);
        }

        // On a tie, the original order by ExampleId, as in project 18.
        var selected = finalScores
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .First();
        var chosen = _state.ById[selected.Key];
        var confidence = Math.Round(Math.Clamp(0.50 + (selected.Value * 0.49), 0.0, 0.99), 2);

        return new DomainKnnAnswer(
            true,
            chosen.ExampleId,
            chosen.Output,
            confidence,
            string.Empty,
            candidates.Select(candidate => candidate.ExampleId).ToArray(),
            nativeScores,
            finalScores,
            notes);
    }

    private static DomainKnnAnswer Empty(string errorCode)
        => new(false, null, null, 0.0, errorCode, [], new Dictionary<string, double>(StringComparer.Ordinal),
            new Dictionary<string, double>(StringComparer.Ordinal), []);

    // Below is a copy of the auxiliary logic of project 18 without changes in substance.
    private static Dictionary<string, int> Tokenize(string text)
    {
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in TrainingVectorBuilder.NormalizeRoots(text).Where(token => token.Length > 1))
        {
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        return tokens;
    }

    private double Bm25Like(IReadOnlyDictionary<string, int> queryTokens, string document)
    {
        if (queryTokens.Count == 0 || string.IsNullOrWhiteSpace(document))
            return 0.0;

        var documentTokens = Tokenize(document);
        if (documentTokens.Count == 0)
            return 0.0;

        var documentLength = Math.Max(1, documentTokens.Values.Sum());
        var averageLength = Math.Max(1.0, _state.Examples.Select(example => Tokenize(example.Text).Values.Sum()).DefaultIfEmpty(1).Average());
        var score = 0.0;
        const double k1 = 1.2;
        const double b = 0.75;
        foreach (var token in queryTokens.Keys)
        {
            if (!documentTokens.TryGetValue(token, out var frequency))
                continue;

            var documentFrequency = _state.Examples.Count(example => Tokenize(example.Text).ContainsKey(token));
            var idf = Math.Log(1.0 + ((_state.Examples.Count - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    private static readonly Lazy<SemanticCompiler29.PatternClassifier> Classifier = new(
        () => new SemanticCompiler29.PatternClassifier(new MemoryStorage(), new SilentLogger()));

    private static string ClassifyPattern(string text)
    {
        var tokens = TrainingVectorBuilder.NormalizeRoots(text).ToArray();
        return tokens.Length == 0 ? "UNKNOWN" : Classifier.Value.Classify(tokens);
    }

    private sealed class MemoryStorage : SemanticCompiler29.ICompilerStorage
    {
        private readonly Dictionary<string, SemanticCompiler29.PipelineOutput> _items = new(StringComparer.Ordinal);

        public void Save(string key, SemanticCompiler29.PipelineOutput output)
        {
            if (!string.IsNullOrWhiteSpace(key))
                _items[key] = output;
        }

        public SemanticCompiler29.PipelineOutput? Load(string key)
            => string.IsNullOrWhiteSpace(key) ? null : _items.GetValueOrDefault(key);
    }

    private sealed class SilentLogger : SemanticCompiler29.ICompilerEventLogger
    {
        public void Log(SemanticCompiler29.StandardEvent evt)
        {
        }
    }
}
