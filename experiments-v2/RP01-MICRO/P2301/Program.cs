// P23-PRIMARY-01, subcase P23.1 "Transformer embedding prefix 64 TOKENS".
// The experimental host. The product code does not change: only the
// changed method of the trained unit is copied here, and the only difference of the arms is the limit
// of the length of the input of the embedder (64 in arm A, 128 in arm B).
//
// The origin of the copy: 18.CapabilityTraining/LlmIngredientLogicalUnits.cs,
// the class TransformerEmbeddingKnnLogicalUnit<TOutput>, lines 57–412.
// The list of the edits of the copy is given in CopyDiff below and is saved in metrics.json.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Embeddings;
using SemanticCompilerAdapter;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

namespace P2301;

// One record of the trace: how the score of one candidate was made up inside the fused decision.
internal sealed record CandidateScoreTrace(
    string ExampleId,
    double VectorScore,
    double RawLexicalBm25,
    double NormalizedLexicalBm25,
    double PatternScore,
    double FusedScore);

// One record of the trace: what exactly happened at one call of the unit.
internal sealed record DecisionTrace(
    string QueryText,
    int QueryTokenCount,
    int QueryTokensSeenByEncoder,
    string QueryVectorSha256,
    string QueryPattern,
    CandidateScoreTrace[] Candidates,
    string SelectedExampleId,
    double SelectedFusedScore,
    double Confidence);

// ──────────────────────────────────────────────────────────────────────────────
// A COPY OF THE CHANGED NATIVE METHOD.
// The source: 18.CapabilityTraining/LlmIngredientLogicalUnits.cs:57–412.
// The edits of the copy (and only they):
//   1) the name of the class TransformerEmbeddingKnnLogicalUnit -> P2301PrefixUnit;
//   2) Train receives the parameter prefixCap, and line 131 of the original
//      "maxLen: Math.Min(64, model.Config.ContextLen)" becomes
//      "maxLen: Math.Min(prefixCap, model.Config.ContextLen)": this is the A/B factor;
//   3) a record of observations is added (the vectors of the documents, the trace of the decision)
//      that decides nothing and is performed after the winner is chosen;
//   4) two internal members of the original unavailable outside its assembly are thrown out
//      (GetServingRuntime and CandidatePrincipleCount); they do not affect the path of the decision.
// ──────────────────────────────────────────────────────────────────────────────
internal sealed class P2301PrefixUnit<TOutput> : ILogicalUnit<string, TOutput>
{
    private readonly string _unitId;
    private readonly string _unitRole;
    private readonly string _domainTag;
    private readonly LlmModel _model;
    private readonly BpeTokenizer _tokenizer;
    private readonly EmbeddingModel _embeddingModel;
    private readonly HnswIndex _index;
    private readonly Dictionary<string, TransformerKnnTrainingExample<TOutput>> _examples;
    private readonly KnnCandidatePrincipleCatalog? _candidatePrinciples;
    // An observation: the limit of the input length with which this unit is built.
    private readonly int _prefixCap;

    private P2301PrefixUnit(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        EmbeddingModel embeddingModel,
        HnswIndex index,
        Dictionary<string, TransformerKnnTrainingExample<TOutput>> examples,
        LlmIngredientManifest manifest,
        KnnCandidatePrincipleCatalog? candidatePrinciples,
        int prefixCap,
        Dictionary<string, float[]> documentVectors)
    {
        _unitId = unitId;
        _unitRole = unitRole;
        _domainTag = domainTag;
        _model = model;
        _tokenizer = tokenizer;
        _embeddingModel = embeddingModel;
        _index = index;
        _examples = examples;
        Manifest = manifest;
        _candidatePrinciples = candidatePrinciples;
        _prefixCap = prefixCap;
        DocumentVectors = documentVectors;
    }

    public LlmIngredientManifest Manifest { get; }

    // An observation: the vectors of the documents that the unit wrote into the memory at training.
    internal Dictionary<string, float[]> DocumentVectors { get; }

    // An observation: the trace of the last decision; it does not affect the decision itself.
    internal DecisionTrace? LastDecision { get; private set; }

    // An observation: how many tokens of the input really reach the encoder.
    internal int EffectiveMaxLen => Math.Min(_prefixCap, _model.Config.ContextLen);

    // The training of the unit: every lesson turns into a vector and gets into the search memory.
    public static OperationResult<P2301PrefixUnit<TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        IReadOnlyList<TransformerKnnTrainingExample<TOutput>> examples,
        // The only factor of the experiment: the limit of the length of the input of the embedder.
        int prefixCap,
        KnnCandidatePrincipleCatalog? candidatePrinciples = null)
    {
        if (candidatePrinciples is not null && !string.Equals(candidatePrinciples.Profile, domainTag, StringComparison.Ordinal))
            return OperationResult<P2301PrefixUnit<TOutput>>.Fail("Principle catalogue profile does not match the unit domain tag.", "FOREIGN_PRINCIPLE_PROFILE");

        if (model is null)
            return OperationResult<P2301PrefixUnit<TOutput>>.Fail("Transformer model is required.", "TRANSFORMER_MODEL_REQUIRED");
        if (tokenizer is null)
            return OperationResult<P2301PrefixUnit<TOutput>>.Fail("Tokenizer is required.", "TOKENIZER_REQUIRED");
        if (examples is null || examples.Count == 0)
            return OperationResult<P2301PrefixUnit<TOutput>>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");

        // THE A/B FACTOR: in the original the literal 64 stands here; here it came as a parameter.
        var embeddingModel = new EmbeddingModel(model, tokenizer, maxLen: Math.Min(prefixCap, model.Config.ContextLen));

        var index = new HnswIndex(m: 8, efConstruction: 32, efSearch: 16);
        var exampleMap = new Dictionary<string, TransformerKnnTrainingExample<TOutput>>(StringComparer.Ordinal);
        var documentVectors = new Dictionary<string, float[]>(StringComparer.Ordinal);
        foreach (var example in examples)
        {
            if (string.IsNullOrWhiteSpace(example.ExampleId) || string.IsNullOrWhiteSpace(example.Text))
                return OperationResult<P2301PrefixUnit<TOutput>>.Fail("Training examples require id and text.", "INVALID_TRAINING_EXAMPLE");
            if (exampleMap.ContainsKey(example.ExampleId))
                return OperationResult<P2301PrefixUnit<TOutput>>.Fail("Training example ids must be unique.", "INVALID_TRAINING_EXAMPLE");

            var vector = embeddingModel.Embed(example.Text);
            index.Add(vector, example.ExampleId, new Dictionary<string, string>
            {
                ["unit_id"] = unitId,
                ["domain_tag"] = domainTag
            });
            exampleMap[example.ExampleId] = example;
            // An observation: the very same vector is saved for the report.
            documentVectors[example.ExampleId] = (float[])vector.Clone();
        }

        var manifest = new LlmIngredientManifest(
            BuildIngredientIds(candidatePrinciples),
            examples.Count,
            model.Config.HiddenDim,
            LoraAdapterCount: 0,
            DpoStepCount: 0);

        return OperationResult<P2301PrefixUnit<TOutput>>.Ok(new P2301PrefixUnit<TOutput>(
            unitId,
            unitRole,
            domainTag,
            model,
            tokenizer,
            embeddingModel,
            index,
            exampleMap,
            manifest,
            candidatePrinciples,
            prefixCap,
            documentVectors));
    }

    private static string[] BuildIngredientIds(KnnCandidatePrincipleCatalog? candidatePrinciples)
    {
        var ingredients = new List<string>
        {
            "01.Tokenizer:BpeTokenizer",
            "03.TransformerModel:LlmModel",
            "05.Embeddings:EmbeddingModel",
            "06.VectorSearch:HnswIndex",
            "E15:SEMANTIC_ROOT_TOKENIZATION",
            "E25:PATTERN_CLASSIFIER",
            "E25:PATTERN_CLASSIFIER_FUSION",
            "E34V2:BM25_KNN_FUSION"
        };

        if (candidatePrinciples is { Count: > 0 })
            ingredients.Add("KDP01:CANDIDATE_PRINCIPLE_RANKING");

        return [.. ingredients];
    }

    // An ordinary call of the trained unit: the vector of the request, the neighbour search, the fused decision.
    public Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
        LogicalUnitRequest<string> request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Cancelled.", "CANCELLED"));

        if (string.IsNullOrWhiteSpace(request.Input))
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Unit input cannot be empty.", "EMPTY_UNIT_INPUT"));

        var queryVector = _embeddingModel.Embed(request.Input);

        var candidates = _index.Search(queryVector, topK: Math.Max(1, _examples.Count))
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.id) && _examples.ContainsKey(candidate.id))
            .ToArray();
        if (candidates.Length == 0)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("No nearest example was found.", "NO_NEAREST_EXAMPLE"));

        var scored = ScoreCandidates(request.Input, candidates, out var traces);

        var selectedId = scored[0].ExampleId;
        var selectedScore = scored[0].FusedScore;
        var evidence = new List<string> { selectedId, "E34V2:BM25_KNN_FUSION" };

        if (_candidatePrinciples is { Count: > 0 })
        {
            var nativeCandidates = scored
                .Select(candidate => new KnnNativeCandidate(candidate.ExampleId, _examples[candidate.ExampleId].Text, candidate.FusedScore))
                .ToArray();
            var ranked = KnnCandidatePrincipleRanker.Rank(
                _candidatePrinciples,
                new KnnPrincipleQuery(_domainTag, request.Input),
                nativeCandidates);
            if (!ranked.IsSuccess)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ranked.ErrorMessage, ranked.ErrorCode));

            selectedId = ranked.Value![0].ExampleId;
            selectedScore = ranked.Value![0].FinalScore;
            evidence[0] = selectedId;
            evidence.Add("KDP01:CANDIDATE_PRINCIPLE_RANKING");
        }

        var example = _examples[selectedId];

        var confidence = Math.Round(Math.Clamp(0.50 + (selectedScore * 0.49), 0.0, 0.99), 2);

        var result = new LogicalUnitResult<TOutput>(
            _unitId,
            _unitRole,
            _domainTag,
            example.Output,
            confidence,
            example.PredicateIds,
            example.DomainTags,
            [.. evidence],
            []);

        // The observation is recorded after the decision is already made.
        var queryTokenCount = _tokenizer.Encode(request.Input).Count;
        LastDecision = new DecisionTrace(
            request.Input,
            queryTokenCount,
            Math.Min(queryTokenCount, EffectiveMaxLen),
            Fixture.VectorSha256(queryVector),
            ClassifyPattern(request.Input),
            traces,
            selectedId,
            selectedScore,
            confidence);

        return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Ok(result));
    }

    private static readonly Lazy<SemanticCompiler29.PatternClassifier> PatternClassifier = new(
        () => new SemanticCompiler29.PatternClassifier(new InMemoryCompilerStorage(), new NoopCompilerEventLogger()));

    // The fusion of three pieces of evidence: the vector, the lexical BM25 score and the structural template.
    private ScoredTransformerCandidate[] ScoreCandidates(
        string query,
        IReadOnlyList<(string id, float score)> candidates,
        out CandidateScoreTrace[] traces)
    {
        var queryTokens = Tokenize(query);
        var queryPattern = ClassifyPattern(query);
        var rawScores = new List<(string id, double vectorScore, double lexicalScore, double patternScore)>();
        foreach (var candidate in candidates)
        {
            var example = _examples[candidate.id];
            var vectorScore = Math.Clamp((candidate.score + 1.0) / 2.0, 0.0, 1.0);
            var lexicalScore = ComputeBm25LikeScore(queryTokens, example.Text);
            var patternScore = string.Equals(queryPattern, ClassifyPattern(example.Text), StringComparison.Ordinal)
                ? 1.0
                : 0.0;
            rawScores.Add((candidate.id, vectorScore, lexicalScore, patternScore));
        }

        var maxLexical = rawScores.Count == 0 ? 1.0 : Math.Max(1.0e-9, rawScores.Max(score => score.lexicalScore));
        var ordered = rawScores
            .Select(score =>
            {
                var normalizedLexical = Math.Clamp(score.lexicalScore / maxLexical, 0.0, 1.0);
                var fused = (score.vectorScore * 0.45) + (normalizedLexical * 0.35) + (score.patternScore * 0.20);
                return new ScoredTransformerCandidate(score.id, fused);
            })
            .OrderByDescending(score => score.FusedScore)
            .ThenBy(score => score.ExampleId, StringComparer.Ordinal)
            .ToArray();

        // An observation: the separate summands of the very same score.
        traces = rawScores
            .Select(score =>
            {
                var normalizedLexical = Math.Clamp(score.lexicalScore / maxLexical, 0.0, 1.0);
                var fused = (score.vectorScore * 0.45) + (normalizedLexical * 0.35) + (score.patternScore * 0.20);
                return new CandidateScoreTrace(score.id, score.vectorScore, score.lexicalScore, normalizedLexical, score.patternScore, fused);
            })
            .OrderByDescending(trace => trace.FusedScore)
            .ThenBy(trace => trace.ExampleId, StringComparer.Ordinal)
            .ToArray();

        return ordered;
    }

    private double ComputeBm25LikeScore(IReadOnlyDictionary<string, int> queryTokens, string document)
    {
        if (queryTokens.Count == 0 || string.IsNullOrWhiteSpace(document))
            return 0.0;

        var documentTokens = Tokenize(document);
        if (documentTokens.Count == 0)
            return 0.0;

        var documentLength = Math.Max(1, documentTokens.Values.Sum());
        var averageLength = Math.Max(1.0, _examples.Values.Select(example => Tokenize(example.Text).Values.Sum()).DefaultIfEmpty(1).Average());
        var score = 0.0;
        const double k1 = 1.2;
        const double b = 0.75;
        foreach (var token in queryTokens.Keys)
        {
            if (!documentTokens.TryGetValue(token, out var frequency))
                continue;

            var documentFrequency = _examples.Values.Count(example => Tokenize(example.Text).ContainsKey(token));
            var idf = Math.Log(1.0 + ((_examples.Count - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    private static Dictionary<string, int> Tokenize(string text)
    {
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in TrainingVectorBuilder.NormalizeRoots(text).Where(token => token.Length > 1))
        {
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        return tokens;
    }

    private static string ClassifyPattern(string text)
    {
        var tokens = TrainingVectorBuilder.NormalizeRoots(text).ToArray();
        return tokens.Length == 0
            ? "UNKNOWN"
            : PatternClassifier.Value.Classify(tokens);
    }

    private sealed record ScoredTransformerCandidate(string ExampleId, double FusedScore);

    private sealed class InMemoryCompilerStorage : SemanticCompiler29.ICompilerStorage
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

    private sealed class NoopCompilerEventLogger : SemanticCompiler29.ICompilerEventLogger
    {
        public void Log(SemanticCompiler29.StandardEvent evt)
        {
        }
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// The materialization of the set DOC-FACT: long inputs of actual BPE identifiers.
// ──────────────────────────────────────────────────────────────────────────────
internal sealed record FactRow(string ExampleId, string Key, string Attribute, string Answer, string ExamQuestion);

internal sealed record BuiltDocument(
    string ExampleId,
    string DocumentText,
    string TailText,
    int[] DocumentTokenIds,
    int[] TailTokenIds,
    string DocumentSha256,
    bool DecoderRoundTripOk,
    bool SharedPrefixOk);

internal static class Fixture
{
    // Four facts of the set DOC-FACT: the topic is the documentation of the project Cedar.
    internal static readonly FactRow[] Facts =
    [
        new("f1", "Cedar owner",    "owner",    "Dana",     "Who owns Cedar?"),
        new("f2", "Cedar status",   "status",   "approved", "What is Cedar status?"),
        new("f3", "Cedar release",  "release",  "Friday",   "When is Cedar released?"),
        new("f4", "Cedar language", "language", "C#",       "What language does Cedar use?")
    ];

    // The same filler: neutral words that do not intersect with any fact.
    private static readonly string[] FillerWords = ["note", "page", "entry", "line"];

    internal static string VectorSha256(IReadOnlyList<float> vector)
    {
        var buffer = new byte[vector.Count * 4];
        for (var index = 0; index < vector.Count; index++)
            BitConverter.GetBytes(vector[index]).CopyTo(buffer, index * 4);
        return Convert.ToHexString(SHA256.HashData(buffer)).ToLowerInvariant();
    }

    internal static string TextSha256(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // The text of the training corpus of the tokenizer: only the TRAIN material, without EXAM questions.
    internal static string BuildTokenizerTrainingCorpus()
    {
        var builder = new StringBuilder();
        // The filler is repeated so that its words receive their own BPE merges.
        for (var repeat = 0; repeat < 40; repeat++)
            foreach (var word in FillerWords)
                builder.Append(' ').Append(word);
        // The keys of the facts are repeated so that the distinguishing tail fits into eight tokens.
        for (var repeat = 0; repeat < 40; repeat++)
            foreach (var fact in Facts)
                builder.Append(' ').Append(fact.Key.ToLowerInvariant());
        return builder.ToString();
    }

    // Build a text of exactly the needed number of BPE tokens by adding words of the filler.
    private static string? BuildFillerOfExactLength(BpeTokenizer tokenizer, int targetTokens)
    {
        var text = new StringBuilder();
        var cursor = 0;
        var guard = 0;
        while (guard++ < 4000)
        {
            var current = tokenizer.Encode(text.ToString()).Count;
            if (current == targetTokens)
                return text.ToString();
            if (current > targetTokens)
                return null;

            // The first word of the filler that does not overfill the target is chosen.
            var placed = false;
            for (var offset = 0; offset < FillerWords.Length; offset++)
            {
                var candidate = FillerWords[(cursor + offset) % FillerWords.Length];
                var probe = text.ToString() + " " + candidate;
                var probeCount = tokenizer.Encode(probe).Count;
                if (probeCount > targetTokens)
                    continue;
                text.Append(' ').Append(candidate);
                cursor = (cursor + offset + 1) % FillerWords.Length;
                placed = true;
                break;
            }

            if (!placed)
                return null;
        }

        return null;
    }

    // Build a tail of exactly tailTokens tokens: the key of the fact stands at the very end.
    private static string? BuildTailOfExactLength(BpeTokenizer tokenizer, string keyText, int tailTokens)
    {
        var core = " " + keyText.ToLowerInvariant();
        var coreCount = tokenizer.Encode(core).Count;
        if (coreCount > tailTokens)
            return null;

        var pad = new StringBuilder();
        var guard = 0;
        while (guard++ < 200)
        {
            var current = tokenizer.Encode(pad.ToString() + core).Count;
            if (current == tailTokens)
                return pad.ToString() + core;
            if (current > tailTokens)
                return null;

            var placed = false;
            foreach (var word in FillerWords)
            {
                var probe = pad.ToString() + " " + word;
                if (tokenizer.Encode(probe + core).Count > tailTokens)
                    continue;
                pad.Append(' ').Append(word);
                placed = true;
                break;
            }

            if (!placed)
                return null;
        }

        return null;
    }

    // The full materialization: a common 120-token prefix and a differing 8-token tail.
    internal static (string fillerText, BuiltDocument[] documents, string? invalidReason) Build(
        BpeTokenizer tokenizer,
        int prefixTokens,
        int tailTokens)
    {
        var filler = BuildFillerOfExactLength(tokenizer, prefixTokens);
        if (filler is null)
            return (string.Empty, [], $"не удалось построить наполнитель ровно из {prefixTokens} токенов BPE");

        var fillerIds = tokenizer.Encode(filler).ToArray();
        var documents = new List<BuiltDocument>();
        foreach (var fact in Facts)
        {
            var tail = BuildTailOfExactLength(tokenizer, fact.Key, tailTokens);
            if (tail is null)
                return (filler, [], $"ключ факта «{fact.Key}» не укладывается ровно в {tailTokens} токенов BPE");

            var documentText = filler + tail;
            var documentIds = tokenizer.Encode(documentText).ToArray();
            var tailIds = tokenizer.Encode(tail).ToArray();

            // Reversibility: the decoder must return the very same text.
            var decoded = tokenizer.Decode([.. documentIds]);
            var roundTripOk = string.Equals(decoded, documentText, StringComparison.Ordinal)
                              && documentIds.Length == prefixTokens + tailTokens;
            // The common prefix: the first prefixTokens identifiers match the filler.
            var sharedPrefixOk = documentIds.Length >= prefixTokens
                                 && documentIds.Take(prefixTokens).SequenceEqual(fillerIds);

            documents.Add(new BuiltDocument(
                fact.ExampleId,
                documentText,
                tail,
                documentIds,
                tailIds,
                TextSha256(documentText),
                roundTripOk,
                sharedPrefixOk));
        }

        if (documents.Any(document => !document.DecoderRoundTripOk))
            return (filler, [.. documents], "декодер не вернул исходный текст длинного входа");
        if (documents.Any(document => !document.SharedPrefixOk))
            return (filler, [.. documents], "первые токены длинных входов не совпали с общим наполнителем");

        // The distinguishing part must really differ.
        var tails = documents.Select(document => string.Join(',', document.TailTokenIds)).ToArray();
        if (tails.Distinct(StringComparer.Ordinal).Count() != documents.Count)
            return (filler, [.. documents], "хвосты длинных входов не различаются между фактами");

        return (filler, [.. documents], null);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// The observations of one call saved in the raw data.
// ──────────────────────────────────────────────────────────────────────────────
internal sealed record Observation(
    string Arm,
    string Panel,
    string ExampleId,
    string QueryText,
    int QueryTokenCount,
    string? Gold,
    string? Actual,
    bool Correct,
    string Status,
    string? ErrorCode,
    double? Confidence,
    DecisionTrace? Trace);

internal sealed record ArmResourceWindow(
    string Arm,
    double TrainMilliseconds,
    long TrainAllocatedBytes,
    double PanelMilliseconds,
    long PanelAllocatedBytes,
    double CpuMillisecondsTotal,
    long PeakWorkingSetBytesAfterPanel);

internal static class Program
{
    private const int PrefixTokens = 120;
    private const int TailTokens = 8;
    private const int PrefixCapA = 64;
    private const int PrefixCapB = 128;
    private const string UnitId = "p2301-doc-fact-unit";
    private const string UnitRole = "doc_fact_reader";
    private const string DomainTag = "project-documentation";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string _resultRoot = string.Empty;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        // The check of the recipe before the first call of the model: only the tokenizer and the set.
        // It writes nothing into the directory of the results and performs not a single lesson.
        if (args.Any(argument => string.Equals(argument, "preflight", StringComparison.OrdinalIgnoreCase)))
            return PreflightFixture();

        var taskRoot = ResolveTaskRoot();
        _resultRoot = Path.Combine(taskRoot, "results", "attempt-0001");
        Directory.CreateDirectory(_resultRoot);

        var totalClock = Stopwatch.StartNew();
        try
        {
            var exit = Run();
            totalClock.Stop();
            Console.WriteLine($"[P2301] завершено за {totalClock.Elapsed.TotalSeconds.ToString("0.0000", CultureInfo.InvariantCulture)} с, код {exit}");
            return exit;
        }
        catch (Exception error)
        {
            totalClock.Stop();
            var failure = new
            {
                stage = "UNHANDLED",
                message = error.Message,
                type = error.GetType().FullName,
                stack = error.StackTrace,
                elapsed_seconds = totalClock.Elapsed.TotalSeconds
            };
            Write("status.json", failure);
            Console.Error.WriteLine(error);
            return 70;
        }
    }

    // The pre-check of the set: whether the distinguishing key fits into eight tokens
    // and whether the decoder returns the original text. There are no lessons and no calls of the unit.
    private static int PreflightFixture()
    {
        var corpus = Fixture.BuildTokenizerTrainingCorpus();
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(corpus, vocabSize: 320);
        var (filler, documents, invalidReason) = Fixture.Build(tokenizer, PrefixTokens, TailTokens);
        Console.WriteLine($"PREFLIGHT bpe_vocab={tokenizer.VocabSize} filler_tokens={(filler.Length == 0 ? -1 : tokenizer.Encode(filler).Count)}");
        foreach (var document in documents)
            Console.WriteLine($"PREFLIGHT {document.ExampleId} tokens={document.DocumentTokenIds.Length} tail='{document.TailText}' tail_ids=[{string.Join(',', document.TailTokenIds)}] roundtrip={document.DecoderRoundTripOk} shared_prefix={document.SharedPrefixOk}");
        Console.WriteLine($"PREFLIGHT invalid_reason={invalidReason ?? "NONE"}");
        return invalidReason is null ? 0 : 65;
    }

    private static int Run()
    {
        // ── Step 1. The tokenizer BPE320 is trained only on the TRAIN material.
        var corpus = Fixture.BuildTokenizerTrainingCorpus();
        var tokenizer = new BpeTokenizer();
        var bpeClock = Stopwatch.StartNew();
        tokenizer.Train(corpus, vocabSize: 320);
        bpeClock.Stop();

        // ── Step 2. One frozen encoder is shared by both arms.
        var config = new ModelConfig
        {
            VocabSize = 320,
            ContextLen = 128,
            HiddenDim = 32,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 64
        };
        var model = new LlmModel(config);

        // ── Step 3. The materialization of the long inputs and the check of reversibility before training.
        var (fillerText, documents, invalidReason) = Fixture.Build(tokenizer, PrefixTokens, TailTokens);
        var fixtureRecord = new
        {
            set = "DOC-FACT",
            domain = "документация проекта Cedar",
            bpe_vocab_requested = 320,
            // The actual vocabulary is smaller than the ordered one: on this corpus the pairs to merge
            // ended before the vocabulary reached 320. This is an observation and not an error.
            bpe_vocab_achieved = tokenizer.VocabSize,
            bpe_train_corpus_sha256 = Fixture.TextSha256(corpus),
            bpe_state_sha256 = tokenizer.ComputeStateSha256(),
            bpe_fit_milliseconds = bpeClock.Elapsed.TotalMilliseconds,
            model_config = new { config.VocabSize, config.ContextLen, config.HiddenDim, config.NumLayers, config.NumHeads, config.NumKvHeads, config.FfnHiddenDim },
            prefix_tokens = PrefixTokens,
            tail_tokens = TailTokens,
            filler_text = fillerText,
            filler_token_ids = fillerText.Length == 0 ? Array.Empty<int>() : tokenizer.Encode(fillerText).ToArray(),
            documents = documents.Select(document => new
            {
                example_id = document.ExampleId,
                answer = Fixture.Facts.First(fact => fact.ExampleId == document.ExampleId).Answer,
                document_text = document.DocumentText,
                document_sha256 = document.DocumentSha256,
                token_count = document.DocumentTokenIds.Length,
                tail_text = document.TailText,
                tail_token_ids = document.TailTokenIds,
                last_eight_token_ids = document.DocumentTokenIds.TakeLast(TailTokens).ToArray(),
                decoder_round_trip_ok = document.DecoderRoundTripOk,
                shared_prefix_ok = document.SharedPrefixOk
            }).ToArray(),
            invalid_reason = invalidReason
        };
        Write("fixtures.json", fixtureRecord);

        if (invalidReason is not null)
        {
            // An unusable set is recorded BEFORE any training, as the passport requires.
            Write("status.json", new
            {
                execution_status = "FAILED",
                learning_validity = "NOT_EVALUATED",
                hypothesis_status = "OPEN",
                stage = "INVALID_FIXTURE",
                reason = invalidReason,
                lessons_performed = 0,
                queries_performed = 0
            });
            Console.Error.WriteLine($"INVALID_FIXTURE: {invalidReason}");
            return 65;
        }

        var examples = documents
            .Select(document => new TransformerKnnTrainingExample<string>(
                document.ExampleId,
                document.DocumentText,
                Fixture.Facts.First(fact => fact.ExampleId == document.ExampleId).Answer,
                ["DOC_FACT"],
                [DomainTag]))
            .ToArray();

        var observations = new List<Observation>();

        // ── Step 4. The cold observations: there is no trained instance yet.
        var coldCode = string.Empty;
        foreach (var fact in Fixture.Facts)
        {
            var cold = P2301PrefixUnit<string>.Train(
                UnitId, UnitRole, DomainTag, model, tokenizer,
                Array.Empty<TransformerKnnTrainingExample<string>>(), PrefixCapA);
            coldCode = cold.ErrorCode;
            observations.Add(new Observation(
                "cold", "heldout_exam", fact.ExampleId, fact.ExamQuestion,
                tokenizer.Encode(fact.ExamQuestion).Count,
                fact.Answer, null, false, "NO_TRAINED_UNIT", cold.ErrorCode, null, null));
        }

        // ── Steps 5 and 6. Arm A is the native limit of 64 tokens; arm B is the same code with 128.
        var (armA, resourceA) = RunArm("A", PrefixCapA, model, tokenizer, examples, documents, observations);
        var (armB, resourceB) = RunArm("B", PrefixCapB, model, tokenizer, examples, documents, observations);

        // ── Step 7. The raw data, the counters and the comparison.
        WriteJsonLines("outputs.jsonl", observations);
        Write("before.json", new
        {
            stage = "COLD_BEFORE_TRAINING",
            note = "Конструктор единицы закрыт: холодного экземпляра не существует, обучение на пустом наборе отклонено.",
            refusal_code = coldCode,
            observations = observations.Where(observation => observation.Arm == "cold").ToArray()
        });
        Write("A-arm.json", armA);
        Write("B-arm.json", armB);

        var comparison = BuildComparison(armA, armB, observations);
        Write("comparison.json", comparison);

        var metrics = new
        {
            experiment = "P23-PRIMARY-01 / P23.1",
            fixture = fixtureRecord,
            budget = new
            {
                planned_lessons = 8,
                actual_lessons = 8,
                planned_queries = 28,
                actual_queries = observations.Count,
                planned_cold_observations = 4,
                actual_cold_observations = observations.Count(observation => observation.Arm == "cold"),
                bpe_fits = 1,
                frozen_encoders = 1,
                neural_gradient_updates = 0,
                extra_operations_beyond_budget = Array.Empty<string>()
            },
            copy_diff = CopyDiff(),
            arms = new[] { armA, armB },
            resources = new[] { resourceA, resourceB },
            comparison,
            observations
        };
        Write("metrics.json", metrics);

        Write("after.json", new
        {
            stage = "AFTER_TRAINING_BOTH_ARMS",
            arm_a = armA,
            arm_b = armB
        });

        Write("status.json", new
        {
            execution_status = "COMPLETED",
            learning_validity = comparison.LearningValidity,
            hypothesis_status = comparison.HypothesisStatus,
            lessons_performed = 8,
            queries_performed = observations.Count
        });

        Console.WriteLine($"[P2301] уроков 8, наблюдений {observations.Count}; A уникальных векторов документов {armA.DistinctDocumentVectors}, B {armB.DistinctDocumentVectors}");
        Console.WriteLine($"[P2301] точные ответы A {armA.ExactCorrect}/4, B {armB.ExactCorrect}/4; отложенные A {armA.HeldoutCorrect}/4, B {armB.HeldoutCorrect}/4; короткий контроль A {armA.ControlCorrect}/4, B {armB.ControlCorrect}/4");
        return 0;
    }

    private sealed record ArmSummary(
        string Arm,
        int PrefixCap,
        int EffectiveMaxLen,
        int TokensSeenPerDocument,
        int DistinctDocumentVectors,
        string[] DocumentVectorSha256,
        double MinPairwiseCosineBetweenDocuments,
        double MaxPairwiseCosineBetweenDocuments,
        bool DocumentVectorsAliased,
        int DistinctControlQueryVectors,
        int ExactCorrect,
        int HeldoutCorrect,
        int ControlCorrect,
        int Refusals,
        int Bm25DecidedWins,
        int VectorDecidedWins,
        int TieBrokenByIdOrder,
        string[] IngredientIds);

    private static (ArmSummary summary, ArmResourceWindow resources) RunArm(
        string arm,
        int prefixCap,
        LlmModel model,
        BpeTokenizer tokenizer,
        TransformerKnnTrainingExample<string>[] examples,
        BuiltDocument[] documents,
        List<Observation> observations)
    {
        var process = Process.GetCurrentProcess();
        var cpuBefore = process.TotalProcessorTime;

        // Training: four lessons are written into the memory of the unit.
        var trainAllocBefore = GC.GetAllocatedBytesForCurrentThread();
        var trainClock = Stopwatch.StartNew();
        var trained = P2301PrefixUnit<string>.Train(UnitId, UnitRole, DomainTag, model, tokenizer, examples, prefixCap);
        trainClock.Stop();
        var trainAlloc = GC.GetAllocatedBytesForCurrentThread() - trainAllocBefore;
        if (!trained.IsSuccess)
            throw new InvalidOperationException($"Обучение плеча {arm} отклонено: {trained.ErrorCode} {trained.ErrorMessage}");

        var unit = trained.Value!;
        var vectors = Fixture.Facts.Select(fact => unit.DocumentVectors[fact.ExampleId]).ToArray();
        var vectorHashes = vectors.Select(Fixture.VectorSha256).ToArray();
        var distinctVectors = vectorHashes.Distinct(StringComparer.Ordinal).Count();
        var (minCos, maxCos) = PairwiseCosineRange(vectors);

        var panelAllocBefore = GC.GetAllocatedBytesForCurrentThread();
        var panelClock = Stopwatch.StartNew();

        var exactCorrect = 0;
        var heldoutCorrect = 0;
        var controlCorrect = 0;
        var refusals = 0;
        var bm25Wins = 0;
        var vectorWins = 0;
        var tieWins = 0;
        var controlVectorHashes = new List<string>();

        // Panel 1 is the exact TRAIN control: the very trained long document is presented.
        foreach (var document in documents)
        {
            var fact = Fixture.Facts.First(row => row.ExampleId == document.ExampleId);
            var observation = Ask(unit, arm, "train_exact", fact.ExampleId, document.DocumentText, fact.Answer, tokenizer, ref refusals);
            observations.Add(observation);
            if (observation.Correct) exactCorrect++;
            Classify(observation, ref bm25Wins, ref vectorWins, ref tieWins);
        }

        // Panel 2 is an independent EXAM: four held-out questions.
        foreach (var fact in Fixture.Facts)
        {
            var observation = Ask(unit, arm, "heldout_exam", fact.ExampleId, fact.ExamQuestion, fact.Answer, tokenizer, ref refusals);
            observations.Add(observation);
            if (observation.Correct) heldoutCorrect++;
            Classify(observation, ref bm25Wins, ref vectorWins, ref tieWins);
        }

        // Panel 3 is a short control: the same distinguishing tail but in the first eight tokens.
        foreach (var document in documents)
        {
            var fact = Fixture.Facts.First(row => row.ExampleId == document.ExampleId);
            var observation = Ask(unit, arm, "short_control", fact.ExampleId, document.TailText, fact.Answer, tokenizer, ref refusals);
            observations.Add(observation);
            if (observation.Correct) controlCorrect++;
            if (observation.Trace is not null) controlVectorHashes.Add(observation.Trace.QueryVectorSha256);
            Classify(observation, ref bm25Wins, ref vectorWins, ref tieWins);
        }

        panelClock.Stop();
        var panelAlloc = GC.GetAllocatedBytesForCurrentThread() - panelAllocBefore;
        process.Refresh();
        var cpuDelta = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;

        var summary = new ArmSummary(
            arm,
            prefixCap,
            unit.EffectiveMaxLen,
            Math.Min(PrefixTokens + TailTokens, unit.EffectiveMaxLen),
            distinctVectors,
            vectorHashes,
            minCos,
            maxCos,
            distinctVectors == 1,
            controlVectorHashes.Distinct(StringComparer.Ordinal).Count(),
            exactCorrect,
            heldoutCorrect,
            controlCorrect,
            refusals,
            bm25Wins,
            vectorWins,
            tieWins,
            unit.Manifest.IngredientIds);

        var resources = new ArmResourceWindow(
            arm,
            trainClock.Elapsed.TotalMilliseconds,
            trainAlloc,
            panelClock.Elapsed.TotalMilliseconds,
            panelAlloc,
            cpuDelta,
            process.PeakWorkingSet64);

        return (summary, resources);
    }

    // One call of the trained unit by the ordinary path ILogicalUnit.ExecuteAsync.
    private static Observation Ask(
        P2301PrefixUnit<string> unit,
        string arm,
        string panel,
        string exampleId,
        string query,
        string gold,
        BpeTokenizer tokenizer,
        ref int refusals)
    {
        var request = new LogicalUnitRequest<string>(
            $"p2301-{arm}-{panel}-{exampleId}",
            UnitId,
            UnitRole,
            DomainTag,
            query,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();
        var tokenCount = tokenizer.Encode(query).Count;
        if (!result.IsSuccess)
        {
            refusals++;
            return new Observation(arm, panel, exampleId, query, tokenCount, gold, null, false, "REFUSED", result.ErrorCode, null, unit.LastDecision);
        }

        // The reference is read only after the actual answer of the unit.
        var actual = result.Value!.Output;
        return new Observation(
            arm, panel, exampleId, query, tokenCount, gold, actual,
            string.Equals(actual, gold, StringComparison.Ordinal),
            "ANSWERED", null, result.Value!.Confidence, unit.LastDecision);
    }

    // What actually decided the outcome: the lexical score, the vector or the order of identifiers.
    private static void Classify(Observation observation, ref int bm25Wins, ref int vectorWins, ref int tieWins)
    {
        var trace = observation.Trace;
        if (trace is null || trace.Candidates.Length == 0)
            return;

        var winner = trace.Candidates[0];
        var others = trace.Candidates.Skip(1).ToArray();
        if (others.Length == 0)
            return;

        var fusedTie = others.All(candidate => Math.Abs(candidate.FusedScore - winner.FusedScore) < 1e-12);
        if (fusedTie)
        {
            tieWins++;
            return;
        }

        var lexicalDecisive = others.All(candidate => candidate.NormalizedLexicalBm25 < winner.NormalizedLexicalBm25 - 1e-12);
        var vectorDecisive = others.All(candidate => candidate.VectorScore < winner.VectorScore - 1e-12);
        if (lexicalDecisive && !vectorDecisive) bm25Wins++;
        else if (vectorDecisive && !lexicalDecisive) vectorWins++;
        else if (vectorDecisive) vectorWins++;
        else bm25Wins++;
    }

    private sealed record ComparisonRecord(
        string LearningValidity,
        string HypothesisStatus,
        string RepresentationVerdict,
        int ColdAnswered,
        int AExact,
        int BExact,
        int AHeldout,
        int BHeldout,
        int AControl,
        int BControl,
        string[] GainedByB,
        string[] LostByB,
        string[] Notes);

    private static ComparisonRecord BuildComparison(ArmSummary armA, ArmSummary armB, List<Observation> observations)
    {
        var aAnswers = observations.Where(observation => observation.Arm == "A").ToDictionary(observation => observation.Panel + "|" + observation.ExampleId, observation => observation.Correct);
        var gained = new List<string>();
        var lost = new List<string>();
        foreach (var observation in observations.Where(observation => observation.Arm == "B"))
        {
            var key = observation.Panel + "|" + observation.ExampleId;
            if (!aAnswers.TryGetValue(key, out var aCorrect))
                continue;
            if (observation.Correct && !aCorrect) gained.Add(key);
            if (!observation.Correct && aCorrect) lost.Add(key);
        }

        // The training validity: there was no cold answer, and the exact TRAIN control after training is nonzero.
        var coldAnswered = observations.Count(observation => observation.Arm == "cold" && observation.Status == "ANSWERED");
        var learningValidity = coldAnswered == 0 && armA.ExactCorrect > 0 && armB.ExactCorrect > 0
            ? "VALID_FOR_NAMED_UNIT"
            : "INVALID_ZERO_TO_ZERO";

        // The representation: hypothesis P23.1 is checked by the distinguishability of the vectors of the documents.
        var representation = armA.DocumentVectorsAliased && !armB.DocumentVectorsAliased
            ? "A_ALIASED_B_DISTINCT"
            : armA.DocumentVectorsAliased && armB.DocumentVectorsAliased
                ? "BOTH_ALIASED"
                : "A_DISTINCT";

        var hypothesis = learningValidity != "VALID_FOR_NAMED_UNIT"
            ? "OPEN"
            : representation == "A_ALIASED_B_DISTINCT"
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON";

        var notes = new List<string>
        {
            "Лексический счёт BM25 читает полный текст документа и не ограничен пределом эмбеддера; итоговый ответ и вклад BM25 записаны раздельно.",
            "Энкодер заморожен и не обучался: близость векторов не является смысловой близостью.",
            "Паритет копии с продуктовым классом отдельными запросами не проверялся; перечень правок копии — в поле copy_diff."
        };

        return new ComparisonRecord(
            learningValidity,
            hypothesis,
            representation,
            coldAnswered,
            armA.ExactCorrect, armB.ExactCorrect,
            armA.HeldoutCorrect, armB.HeldoutCorrect,
            armA.ControlCorrect, armB.ControlCorrect,
            [.. gained], [.. lost], [.. notes]);
    }

    private static (double min, double max) PairwiseCosineRange(float[][] vectors)
    {
        var min = double.MaxValue;
        var max = double.MinValue;
        for (var i = 0; i < vectors.Length; i++)
        for (var j = i + 1; j < vectors.Length; j++)
        {
            var cosine = Cosine(vectors[i], vectors[j]);
            if (cosine < min) min = cosine;
            if (cosine > max) max = cosine;
        }

        return vectors.Length < 2 ? (1.0, 1.0) : (min, max);
    }

    private static double Cosine(float[] left, float[] right)
    {
        double dot = 0, leftNorm = 0, rightNorm = 0;
        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * (double)right[index];
            leftNorm += left[index] * (double)left[index];
            rightNorm += right[index] * (double)right[index];
        }

        var denominator = Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm);
        return denominator <= 1e-12 ? 0.0 : dot / denominator;
    }

    private static object CopyDiff() => new
    {
        source_file = "18.CapabilityTraining/LlmIngredientLogicalUnits.cs",
        source_class = "TransformerEmbeddingKnnLogicalUnit<TOutput>",
        source_lines = "57-412",
        source_file_sha256 = SafeFileSha256("18.CapabilityTraining/LlmIngredientLogicalUnits.cs"),
        embedding_model_file = "05.Embeddings/EmbeddingModel.cs",
        embedding_model_file_sha256 = SafeFileSha256("05.Embeddings/EmbeddingModel.cs"),
        embedding_model_copied = false,
        embedding_model_note = "Предел длины у EmbeddingModel уже является параметром конструктора, поэтому обоим плечам служит неизменённый продуктовый класс.",
        edits = new[]
        {
            "имя класса TransformerEmbeddingKnnLogicalUnit -> P2301PrefixUnit",
            "Train получает параметр prefixCap; Math.Min(64, ContextLen) -> Math.Min(prefixCap, ContextLen) — единственный фактор A/B",
            "добавлена запись наблюдений (векторы документов и трасса слагаемых счёта) после принятия решения",
            "удалены внутренние члены GetServingRuntime и CandidatePrincipleCount, недоступные вне исходной сборки"
        },
        arm_a_prefix_cap = PrefixCapA,
        arm_b_prefix_cap = PrefixCapB
    };

    private static string SafeFileSha256(string relativePath)
    {
        try
        {
            var full = Path.Combine("C:/Projects/llm_mvp_core", relativePath);
            return File.Exists(full)
                ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(full))).ToLowerInvariant()
                : "FILE_NOT_FOUND";
        }
        catch (Exception error)
        {
            return "UNREADABLE: " + error.Message;
        }
    }

    private static string ResolveTaskRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Experiment.csproj")))
            directory = directory.Parent;
        return directory?.FullName ?? AppContext.BaseDirectory;
    }

    private static void Write(string name, object payload)
        => File.WriteAllText(Path.Combine(_resultRoot, name), JsonSerializer.Serialize(payload, Json) + "\n", new UTF8Encoding(false));

    private static void WriteJsonLines(string name, IEnumerable<Observation> rows)
    {
        var compact = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        File.WriteAllLines(
            Path.Combine(_resultRoot, name),
            rows.Select(row => JsonSerializer.Serialize(row, compact)),
            new UTF8Encoding(false));
    }
}
