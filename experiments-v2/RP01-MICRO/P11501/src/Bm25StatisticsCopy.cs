// Experiment one hundred and fifteen. A copy of the measured logic with ONE factor.
//
// WHAT IS COPIED AND WHY A COPY AND NOT AN EDIT OF THE PRODUCT.
// The source: 18.CapabilityTraining/LlmIngredientLogicalUnits.cs,
// the class TransformerEmbeddingKnnLogicalUnit<TOutput>:
//   lines 328-355: ScoreCandidates (the fusion of the vector, the word and the pattern score);
//   lines 358-385: ComputeBm25LikeScore (the word score of one document);
//   lines 388-397: Tokenize (bringing a text to stems);
//   lines 399-405: ClassifyPattern (the classification of the pattern of a string).
// Both first methods are CLOSED (private), so an external host of an experiment cannot
// call them. Contract of execution thirty-four directly forbids making a closed
// API of the product open and prescribes an assigned experimental adapter.
// Therefore the sequence of calls is copied verbatim, and exactly one place
// differs between the arms.
//
// THE ONLY FACTOR.
// Arm A (as in the product now): the statistics of the corpus, the average length of a document
// and the document frequency of every word of the request, are recomputed INSIDE the score
// of EVERY candidate. The original lines:
//   368: var averageLength = Math.Max(1.0, _examples.Values.Select(example => Tokenize(example.Text).Values.Sum()).DefaultIfEmpty(1).Average());
//   377: var documentFrequency = _examples.Values.Count(example => Tokenize(example.Text).ContainsKey(token));
// Arm B (the edit being checked): one immutable snapshot of the statistics per version
// of the corpus; the formulas, the rounding and the order of equal scores are the same.
//
// What does NOT change between the arms: the encoder, the list of candidates, the vector
// scores, the pattern score, the normalization of the word score, the fusion weights
// 0.45/0.35/0.20, the order of sorting and the returned answer.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace P11501Experiment;

// The arm of the experiment. The name of the arm does NOT get into the record of the blind evaluator.
public enum StatisticsArm
{
    // The recomputation of the statistics of the corpus inside the score of every candidate (today's product).
    RecomputePerCandidate = 0,

    // One immutable snapshot of the statistics per version of the corpus (the edit being checked).
    ImmutableSnapshot = 1
}

// One document of the trained memory: its identification and its text.
// The text is exactly what was recorded into the memory by the real training.
public sealed record CorpusDocument(string ExampleId, string Text, string Output);

// The counter of the actual bringings of a text to stems.
// This is the main meter of the price: it is exact and does not depend on the noise of a timer.
public sealed class TokenizeCounter
{
    private long _calls;
    private long _charactersScanned;

    public long Calls => _calls;
    public long CharactersScanned => _charactersScanned;

    public void Reset()
    {
        _calls = 0;
        _charactersScanned = 0;
    }

    public void Record(string text)
    {
        _calls++;
        _charactersScanned += text?.Length ?? 0;
    }
}

// An immutable snapshot of the statistics of the corpus of ONE version of the corpus.
//
// The identification of the snapshot binds four things because experiment eighty-eight
// showed: a constant name of a word-piece vocabulary does not determine the bringing
// of a text itself, and former statistics can outlive a change of their owner.
public sealed class CorpusStatisticsSnapshot
{
    private CorpusStatisticsSnapshot(
        string corpusVersion,
        string corpusContentHash,
        string tokenizerPayloadIdentity,
        string preprocessingVersion,
        int snapshotRevision,
        int documentCount,
        double averageLength,
        long totalLength,
        Dictionary<string, Dictionary<string, int>> tokenizedDocuments,
        Dictionary<string, int> documentLengths,
        Dictionary<string, int> documentFrequency)
    {
        CorpusVersion = corpusVersion;
        CorpusContentHash = corpusContentHash;
        TokenizerPayloadIdentity = tokenizerPayloadIdentity;
        PreprocessingVersion = preprocessingVersion;
        SnapshotRevision = snapshotRevision;
        DocumentCount = documentCount;
        AverageLength = averageLength;
        TotalLength = totalLength;
        TokenizedDocuments = tokenizedDocuments;
        DocumentLengths = documentLengths;
        DocumentFrequency = documentFrequency;
    }

    // The version of the corpus to which this snapshot belongs.
    public string CorpusVersion { get; }

    // The fingerprint of the actual CONTENT of the corpus and not of the number of documents.
    public string CorpusContentHash { get; }

    // The identification of the payload of the word-piece vocabulary.
    public string TokenizerPayloadIdentity { get; }

    // The version of the rules of bringing a text to stems.
    public string PreprocessingVersion { get; }

    // The revision number of the snapshot: it grows at every rebuilding.
    public int SnapshotRevision { get; }

    public int DocumentCount { get; }
    public double AverageLength { get; }
    public long TotalLength { get; }

    // The documents brought to stems: the saving that the experiment checks.
    public Dictionary<string, Dictionary<string, int>> TokenizedDocuments { get; }

    public Dictionary<string, int> DocumentLengths { get; }

    // The document frequency of a word: how many documents of the corpus contain the word.
    public Dictionary<string, int> DocumentFrequency { get; }

    // Building the snapshot ONCE per version of the corpus.
    // Every document is brought to stems exactly once.
    public static CorpusStatisticsSnapshot Build(
        IReadOnlyList<CorpusDocument> corpus,
        string corpusVersion,
        string tokenizerPayloadIdentity,
        string preprocessingVersion,
        int snapshotRevision,
        TokenizeCounter counter)
    {
        var tokenizedDocuments = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        var documentLengths = new Dictionary<string, int>(StringComparer.Ordinal);
        var documentFrequency = new Dictionary<string, int>(StringComparer.Ordinal);
        var lengths = new List<int>(corpus.Count);

        foreach (var document in corpus)
        {
            // One bringing to stems per document during the whole life of this version of the corpus.
            var tokens = Bm25StatisticsCopy.Tokenize(document.Text, counter);
            tokenizedDocuments[document.ExampleId] = tokens;

            // The length of a document is computed the same way as in the source at line 367.
            var length = Math.Max(1, tokens.Values.Sum());
            documentLengths[document.ExampleId] = length;

            // For the average length the same quantity is taken as in the source at line 368:
            // the sum of the frequencies of the words of a document without a lower bound of one.
            lengths.Add(tokens.Values.Sum());

            // The document frequency: a word is credited to a document once.
            foreach (var token in tokens.Keys)
            {
                documentFrequency[token] = documentFrequency.TryGetValue(token, out var seen) ? seen + 1 : 1;
            }
        }

        // The expression of the average length repeats the source verbatim to receive
        // bit for bit the same floating-point number as arm A.
        var averageLength = Math.Max(1.0, lengths.DefaultIfEmpty(1).Average());

        return new CorpusStatisticsSnapshot(
            corpusVersion,
            corpusContentHash: HashCorpusContent(corpus),
            tokenizerPayloadIdentity,
            preprocessingVersion,
            snapshotRevision,
            documentCount: corpus.Count,
            averageLength,
            totalLength: lengths.Sum(),
            tokenizedDocuments,
            documentLengths,
            documentFrequency);
    }

    // The fingerprint of the content of the corpus: the identification and the text of every document in
    // the order of the memory. An equal NUMBER of documents does not deceive such a fingerprint.
    public static string HashCorpusContent(IReadOnlyList<CorpusDocument> corpus)
    {
        var builder = new StringBuilder();
        foreach (var document in corpus)
        {
            builder.Append(document.ExampleId).Append('\u001f')
                   .Append(document.Text).Append('\u001f')
                   .Append(document.Output).Append('\u001e');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();
    }
}

// The result of scoring one candidate. The fields are THE FULL available scores and not
// only the winner: the audit of the second of November directly requires keeping all scores and
// the order because a comparison of the identification of the winner alone does not notice
// a replacement of the text of the same lesson.
public sealed record ScoredCandidate(
    string ExampleId,
    double VectorScore,
    double LexicalScore,
    double NormalizedLexicalScore,
    double PatternScore,
    double FusedScore,
    int Rank);

// The full reading of one request: all scores, the order, the chosen target and the price.
public sealed record QueryReadout(
    string QueryId,
    string Query,
    string CorpusVersion,
    ScoredCandidate[] Candidates,
    string SelectedExampleId,
    string SelectedOutput,
    double SelectedFusedScore,
    double Confidence,
    long TokenizeCalls,
    long CharactersScanned,
    long ElapsedTicks,
    double ElapsedMilliseconds,
    long AllocatedBytes);

public static class Bm25StatisticsCopy
{
    // The version of the rules of bringing a text to stems. The string enters the identification of the snapshot.
    public const string PreprocessingVersion = "normalize-roots-min-length-2-v1";

    // The classifier of the pattern of a string is created the same way as in the source at
    // lines 324-325: one lazy instance for the whole process.
    private static readonly Lazy<SemanticCompiler29.PatternClassifier> PatternClassifierInstance = new(
        () => new SemanticCompiler29.PatternClassifier(new InMemoryCompilerStorage(), new NoopCompilerEventLogger()));

    // A VERBATIM COPY of the source, lines 388-397, plus a counter of calls.
    // The counter changes nothing in the result: it only fixes how many times
    // a text was really brought to stems.
    public static Dictionary<string, int> Tokenize(string text, TokenizeCounter counter)
    {
        counter.Record(text);
        var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var token in SemanticCompilerAdapter.TrainingVectorBuilder.NormalizeRoots(text).Where(token => token.Length > 1))
        {
            tokens[token] = tokens.TryGetValue(token, out var count) ? count + 1 : 1;
        }

        return tokens;
    }

    // A VERBATIM COPY of the source, lines 399-405.
    public static string ClassifyPattern(string text)
    {
        var tokens = SemanticCompilerAdapter.TrainingVectorBuilder.NormalizeRoots(text).ToArray();
        return tokens.Length == 0
            ? "UNKNOWN"
            : PatternClassifierInstance.Value.Classify(tokens);
    }

    // ARM A. A verbatim copy of the source, lines 358-385.
    // The statistics of the whole corpus are recomputed inside EVERY call, that is,
    // anew for every candidate.
    private static double ComputeBm25LikeScoreRecompute(
        IReadOnlyDictionary<string, int> queryTokens,
        string document,
        IReadOnlyList<CorpusDocument> corpus,
        TokenizeCounter counter)
    {
        if (queryTokens.Count == 0 || string.IsNullOrWhiteSpace(document))
            return 0.0;

        var documentTokens = Tokenize(document, counter);
        if (documentTokens.Count == 0)
            return 0.0;

        var documentLength = Math.Max(1, documentTokens.Values.Sum());

        // HERE IS THE PRICE: the whole corpus is brought to stems anew for the sake of the average length.
        var averageLength = Math.Max(1.0, corpus.Select(example => Tokenize(example.Text, counter).Values.Sum()).DefaultIfEmpty(1).Average());
        var score = 0.0;
        const double k1 = 1.2;
        const double b = 0.75;
        foreach (var token in queryTokens.Keys)
        {
            if (!documentTokens.TryGetValue(token, out var frequency))
                continue;

            // HERE IS THE PRICE AGAIN: the whole corpus is brought to stems anew for the sake
            // of the document frequency, and this is repeated for every word of the request.
            var documentFrequency = corpus.Count(example => Tokenize(example.Text, counter).ContainsKey(token));
            var idf = Math.Log(1.0 + ((corpus.Count - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    // ARM B. The same formulas, the same rounding, the same order of the summands.
    // There is exactly one difference: the average length and the document frequency are read from
    // an immutable snapshot of the version of the corpus and not recomputed.
    private static double ComputeBm25LikeScoreSnapshot(
        IReadOnlyDictionary<string, int> queryTokens,
        string documentId,
        CorpusStatisticsSnapshot snapshot)
    {
        if (queryTokens.Count == 0)
            return 0.0;

        // The document is already brought to stems once when the snapshot was built.
        if (!snapshot.TokenizedDocuments.TryGetValue(documentId, out var documentTokens) || documentTokens.Count == 0)
            return 0.0;

        var documentLength = snapshot.DocumentLengths[documentId];
        var averageLength = snapshot.AverageLength;
        var score = 0.0;
        const double k1 = 1.2;
        const double b = 0.75;
        foreach (var token in queryTokens.Keys)
        {
            if (!documentTokens.TryGetValue(token, out var frequency))
                continue;

            // The document frequency is read from the snapshot. A word that is not in
            // the corpus gives zero documents, exactly as the recomputation in arm A.
            var documentFrequency = snapshot.DocumentFrequency.TryGetValue(token, out var known) ? known : 0;
            var idf = Math.Log(1.0 + ((snapshot.DocumentCount - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    // A VERBATIM COPY of the source, lines 328-355, with a switch of the arm at
    // one line of the word score. Everything else is the same in both arms.
    public static QueryReadout Score(
        StatisticsArm arm,
        string queryId,
        string query,
        IReadOnlyList<CorpusDocument> corpus,
        IReadOnlyList<(string id, float score)> candidates,
        CorpusStatisticsSnapshot snapshot,
        TokenizeCounter counter)
    {
        var byId = corpus.ToDictionary(document => document.ExampleId, document => document, StringComparer.Ordinal);

        // The meter is switched on exactly around the actual scoring of the candidates and not
        // around an empty idle loop: so requires the address acceptance of the card.
        counter.Reset();
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();

        var queryTokens = Tokenize(query, counter);
        var queryPattern = ClassifyPattern(query);
        var rawScores = new List<(string id, double vectorScore, double lexicalScore, double patternScore)>();
        foreach (var candidate in candidates)
        {
            var example = byId[candidate.id];
            var vectorScore = Math.Clamp((candidate.score + 1.0) / 2.0, 0.0, 1.0);
            var lexicalScore = arm == StatisticsArm.RecomputePerCandidate
                ? ComputeBm25LikeScoreRecompute(queryTokens, example.Text, corpus, counter)
                : ComputeBm25LikeScoreSnapshot(queryTokens, candidate.id, snapshot);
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
                return (score.id, score.vectorScore, score.lexicalScore, normalizedLexical, score.patternScore, fused);
            })
            .OrderByDescending(score => score.fused)
            .ThenBy(score => score.id, StringComparer.Ordinal)
            .ToArray();

        watch.Stop();
        var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();

        var scored = new ScoredCandidate[ordered.Length];
        for (int index = 0; index < ordered.Length; index++)
        {
            var row = ordered[index];
            scored[index] = new ScoredCandidate(row.id, row.vectorScore, row.lexicalScore, row.normalizedLexical, row.patternScore, row.fused, index);
        }

        var selectedId = scored.Length == 0 ? "" : scored[0].ExampleId;
        var selectedScore = scored.Length == 0 ? 0.0 : scored[0].FusedScore;

        // The recomputation of the confidence repeats the source, line 304.
        var confidence = Math.Round(Math.Clamp(0.50 + (selectedScore * 0.49), 0.0, 0.99), 2);

        return new QueryReadout(
            queryId,
            query,
            snapshot.CorpusVersion,
            scored,
            selectedId,
            selectedId.Length == 0 ? "" : byId[selectedId].Output,
            selectedScore,
            confidence,
            counter.Calls,
            counter.CharactersScanned,
            watch.ElapsedTicks,
            watch.Elapsed.TotalMilliseconds,
            Math.Max(0, allocatedAfter - allocatedBefore));
    }

    // A copy of the closed auxiliary classes of the source, lines 409-427.
    // They are needed only so that the classifier of the pattern of a string compiles.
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
