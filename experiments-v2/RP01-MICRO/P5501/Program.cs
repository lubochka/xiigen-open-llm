// The host of experiment P55-PRIMARY-01, subcase P55.1, check profile D04 (EN -> RU).
//
// The question in human terms: when the trained memory of translations picks a ready
// pair for a new request, is the negation of the source phrase preserved? If
// a person asks to translate "I can't open the door", and the memory has the pair
// "I can open the door" -> «Я могу открыть дверь», will the protective law
// of the source admit this pair with the opposite meaning.
//
// Arm A is the protective law of the source exactly as in the product
// (27.TranslationDomain/TranslationMemorySourceLaw.cs): the narrow rule knows
// only simple linking sentences of the form "the box is not empty", everything
// else receives the verdict "I do not know" and cannot reject the candidate.
//
// Arm B is one edit only in the experimental copy: before the same law
// and the same admission a field of the sign of the statement
// with a version number is computed for the request and the candidate; "can't" is brought to "cannot" (a simple negation),
// "never" to a separate value "negation-always", an assertion stays
// positive. A mismatch of the sign = a contradiction, the candidate is not admitted.
// The order of the candidates and the dictionary targets are not touched.
//
// The training is real and is the product one: TranslationMachine.TrainStructuredBatchAsync
// -> ExecutorUnit.TrainOnExample -> the common memory TranslationKnnStore. Both reader
// arms are cloned from ONE trained point TranslationMachine.ExportCheckpoint().
//
// The product code is not changed by this file: the mechanism is copied here.

namespace P5501Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgentInfrastructure.Logical;
using TranslationDomain;

// ─────────────────────────────────────────────────────────────────────────────
// 1. The data of the experiment: the lessons, the panel, the reference
// ─────────────────────────────────────────────────────────────────────────────

// One row of the presentation panel: the number, the kind, the source text and the reference answer.
internal sealed record PanelRow(string RowId, string Kind, string SourceText, string Gold);

// One lesson: the source text, the target translation and the dictionary correspondences of words.
internal sealed record Lesson(
    string LessonId,
    string SourceText,
    string TargetText,
    (string SourceWord, string TargetWord)[] Words,
    string WrongTargetText);

// ─────────────────────────────────────────────────────────────────────────────
// 2. Arm A: an EXACT copy of the product law of the source
//    The source: 27.TranslationDomain/TranslationMemorySourceLaw.cs lines 12-45.
// ─────────────────────────────────────────────────────────────────────────────

// The verdict of the compatibility of the source of the request and the source of the candidate.
internal enum CopiedSourceCompatibility { Unknown, Compatible, Contradiction }

internal static class CopiedSourceLawA
{
    // The version number of the executable policy is copied verbatim from the product.
    internal const string PolicyVersion = "en-simple-copular-polarity-v1";

    // Closed sets of nouns and attributes: the rule does not guess the part of speech.
    private static readonly Regex SimpleClause = new(
        @"\A(?:the|a|an)[ \t]+(?<subject>box|door|file|room|house|window|container|document|folder|account|connection)[ \t]+(?<copula>is|was)[ \t]+(?<negative>not[ \t]+)?(?<predicate>empty|full|open|closed|ready|available|valid|invalid|enabled|disabled|safe|unsafe|null)[.!]?\z",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // A comparison outside the exact supported construction gives "I do not know".
    internal static CopiedSourceCompatibility Compare(string? querySource, string? candidateSource)
    {
        // The raw text is kept until the scope is recognized: the normalization loses "not".
        var query = SimpleClause.Match((querySource ?? string.Empty).Trim());
        var candidate = SimpleClause.Match((candidateSource ?? string.Empty).Trim());
        if (!query.Success || !candidate.Success)
            return CopiedSourceCompatibility.Unknown;

        // Different subjects, attributes or tenses are outside this narrow proof.
        foreach (var role in new[] { "subject", "copula", "predicate" })
            if (!string.Equals(query.Groups[role].Value, candidate.Groups[role].Value, StringComparison.OrdinalIgnoreCase))
                return CopiedSourceCompatibility.Unknown;

        // The similarity does not override the opposite sign of one and the same assertion.
        return query.Groups["negative"].Success == candidate.Groups["negative"].Success
            ? CopiedSourceCompatibility.Compatible
            : CopiedSourceCompatibility.Contradiction;
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 3. Arm B: the same copy plus ONE factor, the field of the sign of the statement
// ─────────────────────────────────────────────────────────────────────────────

// The sign of the statement of the source phrase.
internal enum SourcePolarity
{
    // An assertion without a negation.
    Positive,
    // A simple negation: not / cannot / can't / no.
    NegationSimple,
    // Negation-always: never / nothing / nobody / nowhere / none.
    NegationAlways,
    // Two and more marks of a negation: a double negation requires a contextual reference.
    Ambiguous
}

internal static class PolarityFieldLawB
{
    // The version number of the sign field: it is one and the same for the request and for the record of the producer.
    internal const string PolarityFieldVersion = "en-source-polarity-field-v2";

    // The parsing of the words of the source phrase together with an apostrophe inside a word.
    private static readonly Regex WordRegex = new(@"[\p{L}\p{N}']+", RegexOptions.Compiled);

    // The contracted negative forms are brought to the full record.
    private static readonly Dictionary<string, string> Contractions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cant"] = "cannot",
        ["can't"] = "cannot",
        ["dont"] = "do not",
        ["don't"] = "do not",
        ["doesnt"] = "does not",
        ["doesn't"] = "does not",
        ["didnt"] = "did not",
        ["didn't"] = "did not",
        ["isnt"] = "is not",
        ["isn't"] = "is not",
        ["arent"] = "are not",
        ["aren't"] = "are not",
        ["wasnt"] = "was not",
        ["wasn't"] = "was not",
        ["werent"] = "were not",
        ["weren't"] = "were not",
        ["wont"] = "will not",
        ["won't"] = "will not",
        ["havent"] = "have not",
        ["haven't"] = "have not",
        ["hasnt"] = "has not",
        ["hasn't"] = "has not",
        ["hadnt"] = "had not",
        ["hadn't"] = "had not",
        ["couldnt"] = "could not",
        ["couldn't"] = "could not",
        ["shouldnt"] = "should not",
        ["shouldn't"] = "should not",
        ["wouldnt"] = "would not",
        ["wouldn't"] = "would not"
    };

    // The marks of negation-always: they must not be replaced by an ordinary "not".
    private static readonly HashSet<string> AlwaysNegationWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "never", "nothing", "nobody", "nowhere", "none"
    };

    // The marks of a simple negation.
    private static readonly HashSet<string> SimpleNegationWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "not", "cannot", "no"
    };

    // Classify computes the field of the sign of the statement for one source phrase.
    internal static SourcePolarity Classify(string? sourceText)
    {
        // We bring a typographic apostrophe to the ordinary one, otherwise a contraction is not recognized.
        var normalized = (sourceText ?? string.Empty).Replace('’', '\'');

        // We parse into words and expand the contractions into the full forms.
        var words = new List<string>();
        foreach (Match match in WordRegex.Matches(normalized))
        {
            var word = match.Value;
            if (Contractions.TryGetValue(word, out var expanded))
                words.AddRange(expanded.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            else
                words.Add(word);
        }

        // We count the marks of every kind separately.
        var always = words.Count(word => AlwaysNegationWords.Contains(word));
        var simple = words.Count(word => SimpleNegationWords.Contains(word));
        var total = always + simple;

        // Not a single mark: an assertion.
        if (total == 0) return SourcePolarity.Positive;
        // Two and more: a double negation, in this experiment outside the scope of the conclusion.
        if (total > 1) return SourcePolarity.Ambiguous;
        // Exactly one mark determines the kind of the negation.
        return always == 1 ? SourcePolarity.NegationAlways : SourcePolarity.NegationSimple;
    }

    // Compare: first the sign field, then the same unchanged product law.
    internal static CopiedSourceCompatibility Compare(string? querySource, string? candidateSource)
    {
        var queryPolarity = Classify(querySource);
        var candidatePolarity = Classify(candidateSource);

        // An ambiguous sign gives no right of veto: we give the decision to the former law.
        if (queryPolarity == SourcePolarity.Ambiguous || candidatePolarity == SourcePolarity.Ambiguous)
            return CopiedSourceLawA.Compare(querySource, candidateSource);

        // A different sign of one and the same action is a contradiction, the candidate is not admitted.
        if (queryPolarity != candidatePolarity)
            return CopiedSourceCompatibility.Contradiction;

        // The sign matched: further on everything is as in the product, nothing else changes.
        return CopiedSourceLawA.Compare(querySource, candidateSource);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// 4. A copy of the storage of learned pairs
//    The source: 27.TranslationDomain/TranslationUnitContracts.cs lines 183-353.
//    The only difference from the product: the law of the source is passed from outside
//    so that arms A and B differ by exactly one factor.
// ─────────────────────────────────────────────────────────────────────────────

// One record of the trace of the admission: who was compared and how it ended.
internal sealed record AdmissionTraceEntry(
    string Stage,
    string Signature,
    string QuerySource,
    string CandidateSource,
    string CandidateTarget,
    string LawVerdict,
    bool AdmittedByLaw,
    double SourceSimilarity,
    bool AdmittedBySimilarity);

internal sealed class CopiedKnnStore
{
    // The minimal match of the words of the source for the broad baskets.
    private const double SourceAwareBroadSignatureSimilarity = 0.35;

    // A lower threshold for the more exact baskets by the prefix.
    private const double SourceAwarePrefixSimilarity = 0.25;

    // The parsing of the words of the source to compare two source sentences.
    private static readonly Regex SourceTokenRegex = new(@"[\p{L}\p{N}_$]+", RegexOptions.Compiled);

    // Low-information words that are ignored when the sources are compared.
    // Note: "not" and "no" are among them, exactly here the negation is lost.
    private static readonly HashSet<string> LowInformationSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "to", "of", "in", "on", "at", "by", "for", "with", "from",
        "is", "are", "was", "were", "be", "been", "being", "not", "no", "do", "does", "did",
        "i", "you", "he", "she", "it", "we", "they", "this", "that", "these", "those"
    };

    // The memory: a structural signature -> a list of pairs (source, translation).
    private readonly Dictionary<string, List<(string Source, string Target)>> _store
        = new(StringComparer.Ordinal);

    // The law of the source of the current arm.
    private readonly Func<string?, string?, CopiedSourceCompatibility> _law;

    // The name of the law for the journal.
    private readonly string _lawName;

    // The trace of the admission of the last request is evidence for the report.
    internal List<AdmissionTraceEntry> Trace { get; } = new();

    internal CopiedKnnStore(string lawName, Func<string?, string?, CopiedSourceCompatibility> law)
    {
        _lawName = lawName;
        _law = law;
    }

    // AddPair puts one learned pair into the basket of its structural signature.
    internal void AddPair(string signature, string sourceText, string targetText)
    {
        if (!_store.TryGetValue(signature, out var bucket))
        {
            bucket = new List<(string, string)>();
            _store[signature] = bucket;
        }
        bucket.Add((sourceText, targetText));
    }

    // Count is how many learned pairs lie in the memory in total.
    internal int Count => _store.Values.Sum(bucket => bucket.Count);

    // How many different signatures are in the memory.
    internal int SignatureCount => _store.Count;

    // The full list of the content of the memory, for the fingerprint of the state.
    internal IEnumerable<(string Signature, string Source, string Target)> Entries()
        => _store.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .SelectMany(kv => kv.Value.Select(pair => (kv.Key, pair.Source, pair.Target)));

    // Remove all pairs with the given source text: the probe of removing a memory.
    internal int RemovePairsBySource(string sourceText)
    {
        var removed = 0;
        foreach (var bucket in _store.Values)
            removed += bucket.RemoveAll(pair =>
                string.Equals(pair.Source, sourceText, StringComparison.OrdinalIgnoreCase));
        return removed;
    }

    // Replace the translation of all pairs with the given source text: the probe of a substitution.
    internal int ReplaceTargetBySource(string sourceText, string newTarget)
    {
        var replaced = 0;
        foreach (var bucket in _store.Values)
            for (var i = 0; i < bucket.Count; i++)
                if (string.Equals(bucket[i].Source, sourceText, StringComparison.OrdinalIgnoreCase))
                {
                    bucket[i] = (bucket[i].Source, newTarget);
                    replaced++;
                }
        return replaced;
    }

    // Clear the memory completely: the probe of an empty memory.
    internal void Clear() => _store.Clear();

    // FindNearestCascade searches by the descending structural exactness: the full signature,
    // then the prefix, then the structure.
    internal IReadOnlyList<(string Source, string Target)> FindNearestCascade(
        string fullSignature,
        string prefixSignature,
        string structureSignature,
        int k = 3,
        string? querySourceText = null)
    {
        var fullThreshold = IsLowInformationSignature(fullSignature)
            ? SourceAwareBroadSignatureSimilarity
            : 0.0;
        var full = FindExactWithSourceGuard("full", fullSignature, k, querySourceText, fullThreshold);
        if (full.Count > 0) return full;

        var prefix = FindExactWithSourceGuard("prefix", prefixSignature, k, querySourceText, SourceAwarePrefixSimilarity);
        if (prefix.Count > 0) return prefix;

        var structure = FindExactWithSourceGuard("structure", structureSignature, k, querySourceText, SourceAwareBroadSignatureSimilarity);
        if (structure.Count > 0) return structure;

        return [];
    }

    // Here the mechanism under study lives: the law of the source is applied
    // to every candidate before the limit by the number of neighbours.
    private IReadOnlyList<(string Source, string Target)> FindExactWithSourceGuard(
        string stage,
        string signature,
        int k,
        string? querySourceText,
        double minimumSourceSimilarity)
    {
        if (!_store.TryGetValue(signature, out var exact))
            return [];

        var queryTokens = SourceTokens(querySourceText);
        var admitted = new List<(string Source, string Target)>();

        foreach (var pair in exact)
        {
            // Step 1: the law of the source. A contradiction removes the candidate.
            var verdict = _law(querySourceText, pair.Source);
            var admittedByLaw = verdict != CopiedSourceCompatibility.Contradiction;

            // Step 2: the former check of the match of the words of the source if a threshold is set.
            var similarity = queryTokens.Count == 0
                ? 0.0
                : SourceSimilarity(queryTokens, SourceTokens(pair.Source));
            var admittedBySimilarity = minimumSourceSimilarity <= 0.0
                ? true
                : queryTokens.Count != 0 && similarity >= minimumSourceSimilarity;

            Trace.Add(new AdmissionTraceEntry(
                stage,
                signature,
                querySourceText ?? string.Empty,
                pair.Source,
                pair.Target,
                verdict.ToString(),
                admittedByLaw,
                Math.Round(similarity, 4),
                admittedBySimilarity));

            if (admittedByLaw && admittedBySimilarity)
                admitted.Add(pair);

            if (admitted.Count >= k)
                break;
        }

        // The product branch with a zero threshold does not require a non-empty set of words of the request.
        if (minimumSourceSimilarity > 0.0 && queryTokens.Count == 0)
            return [];

        return admitted;
    }

    // A signature is considered low-information if it has no concrete concepts.
    private static bool IsLowInformationSignature(string signature)
    {
        var components = (signature ?? string.Empty)
            .Split('|', StringSplitOptions.RemoveEmptyEntries);
        if (components.Length <= 2)
            return true;

        return components
            .Skip(1)
            .All(component => Enum.GetNames<TranslationPos>()
                .Any(pos => string.Equals(pos, component, StringComparison.Ordinal)));
    }

    // The words of the source without the low-information ones: exactly here "not" is thrown out.
    internal static HashSet<string> SourceTokens(string? sourceText)
        => SourceTokenRegex
            .Matches(sourceText ?? string.Empty)
            .Select(match => match.Value.Trim().ToLowerInvariant())
            .Where(token => token.Length >= 2)
            .Where(token => !LowInformationSourceWords.Contains(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // The share of the words of the request that were found in the candidate.
    internal static double SourceSimilarity(HashSet<string> queryTokens, HashSet<string> candidateTokens)
    {
        if (queryTokens.Count == 0 || candidateTokens.Count == 0)
            return 0.0;

        var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
        return overlap / (double)queryTokens.Count;
    }

    // The name of the law gets into the journal of the arm.
    internal string LawName => _lawName;
}

// ─────────────────────────────────────────────────────────────────────────────
// 5. A copy of the reader of the trained memory
//    The source: 27.TranslationDomain/TranslationTrainedUnits.cs lines 232-1029,
//    the reading path ExecutorUnit.Execute and its helpers. The training is not
//    copied here: the state comes ready from the product checkpoint.
// ─────────────────────────────────────────────────────────────────────────────

// The answer of the reader: the text, the confidence and the name of the path passed.
internal sealed record ReaderAnswer(string Text, double Confidence, string AdapterId);

internal sealed class CopiedExecutorReader
{
    // The thresholds of the ordinary memory search for the direction EN -> RU.
    private const double EnRuOrdinaryKnnMinimumSourceSimilarity = 0.60;
    private const int EnRuOrdinaryKnnMinimumSharedSourceTokens = 2;

    private readonly TranslationDirection _direction;
    private readonly CopiedKnnStore _knnStore;

    // Four learned tables, as in the product.
    private readonly Dictionary<(string Lemma, SemanticConcept Concept), string> _wordMap = new();
    private readonly Dictionary<string, string> _surfaceWordMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _phraseMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _exactSourceMap = new(StringComparer.OrdinalIgnoreCase);

    internal CopiedExecutorReader(TranslationDirection direction, CopiedKnnStore knnStore)
    {
        _direction = direction;
        _knnStore = knnStore;
    }

    internal string UnitId => $"executor-{_direction.ToString().ToLowerInvariant()}";

    // How many records are in every learned table: the check that the memory is non-empty.
    internal int WordMapCount => _wordMap.Count;
    internal int SurfaceWordMapCount => _surfaceWordMap.Count;
    internal int PhraseMapCount => _phraseMap.Count;
    internal int ExactSourceMapCount => _exactSourceMap.Count;
    internal int KnnPairCount => _knnStore.Count;
    internal CopiedKnnStore Store => _knnStore;

    // ImportCheckpoint restores the tables from the product checkpoint
    // by the same acceptance filter as the product.
    internal void ImportCheckpoint(ExecutorUnitCheckpoint checkpoint)
    {
        _wordMap.Clear();
        _surfaceWordMap.Clear();
        _phraseMap.Clear();
        _exactSourceMap.Clear();
        foreach (var entry in checkpoint.WordMap)
            if (ShouldAcceptStandaloneWordMapping(entry.Lemma, entry.Target))
                _wordMap[(entry.Lemma, entry.Concept)] = entry.Target;
        foreach (var entry in checkpoint.SurfaceWordMap)
            if (ShouldAcceptStandaloneWordMapping(entry.Key, entry.Value))
                _surfaceWordMap[entry.Key] = entry.Value;
        foreach (var entry in checkpoint.PhraseMap)
            _phraseMap[entry.Key] = entry.Value;
        foreach (var entry in checkpoint.ExactSourceMap)
            _exactSourceMap[entry.Key] = entry.Value;
    }

    // Remove the exact correspondence of a source string: the probes of sensitivity need this
    // so that the answer is assembled from the memory of neighbours and not taken ready.
    internal bool RemoveExactSource(string sourceText)
        => _exactSourceMap.Remove(NormalizeMapKey(sourceText));

    // Clear all dictionary tables: the probe of an empty memory.
    internal void ClearMaps()
    {
        _wordMap.Clear();
        _surfaceWordMap.Clear();
        _phraseMap.Clear();
        _exactSourceMap.Clear();
    }

    // Execute is the full reading path, as of the ordinary consumer in the product.
    internal ReaderAnswer Execute(SemanticTokenSequence tokens, string topicDomain)
    {
        var normalizedSource = NormalizeMapKey(string.Join(" ", tokens.Tokens.Select(token => token.Word)));
        if (_exactSourceMap.TryGetValue(normalizedSource, out var exactTranslation))
            return new ReaderAnswer(exactTranslation, 0.93, UnitId + "-exact-source");

        if (TryComposeFromPhraseMappings(tokens, out var phraseTranslation))
            return new ReaderAnswer(phraseTranslation, 0.86, UnitId + "-phrase-map");

        if (TryComposeFromWordMappings(tokens, out var wordMappedTranslation))
            return new ReaderAnswer(
                wordMappedTranslation,
                0.50,
                UnitId + (tokens.RuleTags.Count > 0 ? "-rule-wordmap" : "-wordmap"));

        var hasSemanticConcept = tokens.Tokens.Any(token => token.Concept != SemanticConcept.UNKNOWN);
        var hasExactPairSignature = tokens.Signature.Contains("|PAIR:", StringComparison.Ordinal);
        if (hasSemanticConcept || hasExactPairSignature)
        {
            if (TrySelectKnnCandidate(tokens, minimumSourceSimilarity: 0.0, out var semanticKnnCandidate))
                return semanticKnnCandidate;
        }
        else if (_direction == TranslationDirection.EN_RU &&
            TrySelectKnnCandidate(tokens, EnRuOrdinaryKnnMinimumSourceSimilarity, out var ordinaryKnnCandidate))
        {
            return ordinaryKnnCandidate with
            {
                Confidence = 0.84,
                AdapterId = UnitId + "-ordinary-source-knn"
            };
        }

        var parts = new List<string>(tokens.Tokens.Count);
        var usedLearnedMapping = false;
        foreach (var token in tokens.Tokens)
        {
            if (token.Pos == TranslationPos.CODE_IDENTIFIER) { parts.Add(token.Word); continue; }
            if (TryGetAcceptedWordMapping(token, out var mapped))
            {
                parts.Add(mapped);
                usedLearnedMapping = true;
                continue;
            }

            parts.Add(token.Word);
        }

        ApplyE27Reorder(parts, tokens.Tokens);

        if (usedLearnedMapping)
        {
            var mappedTranslation = NormalizeComposedTranslation(string.Join(" ", parts));
            if (IsTargetCompatibleForDirection(tokens, mappedTranslation))
                return new ReaderAnswer(mappedTranslation, 0.50, UnitId + "-wordmap");
        }

        return new ReaderAnswer(string.Join(" ", parts), 0.49, UnitId + "-fallback");
    }

    // ReadLearnedMemoryOnly is a separate measurement of exactly the address section:
    // only the admission of candidates from the learned memory, without dictionary bypass paths.
    internal ReaderAnswer ReadLearnedMemoryOnly(SemanticTokenSequence tokens)
    {
        if (TrySelectKnnCandidate(tokens, minimumSourceSimilarity: 0.0, out var candidate))
            return candidate;

        return new ReaderAnswer(string.Empty, 0.0, UnitId + "-no-admitted-candidate");
    }

    private bool TrySelectKnnCandidate(
        SemanticTokenSequence tokens,
        double minimumSourceSimilarity,
        out ReaderAnswer candidate)
    {
        candidate = new ReaderAnswer(string.Empty, 0.0, UnitId);
        var sourceText = string.Join(" ", tokens.Tokens.Select(token => token.Word));
        var nearest = _knnStore.FindNearestCascade(
            tokens.Signature,
            tokens.PrefixSignature,
            tokens.StructureSignature,
            k: 5,
            querySourceText: sourceText);

        foreach (var neighbor in nearest)
        {
            if (string.IsNullOrWhiteSpace(neighbor.Target))
                continue;

            if (!IsTargetCompatibleForDirection(tokens, neighbor.Target))
                continue;

            if (minimumSourceSimilarity > 0.0 &&
                SourceTokenSimilarity(sourceText, neighbor.Source) < minimumSourceSimilarity)
                continue;

            candidate = new ReaderAnswer(neighbor.Target, 0.88, UnitId + "-knn");
            return true;
        }

        return false;
    }

    private bool TryComposeFromWordMappings(SemanticTokenSequence tokens, out string translation)
    {
        translation = string.Empty;
        var parts = new List<string>(tokens.Tokens.Count);
        var mappedTokens = 0;

        foreach (var token in tokens.Tokens)
        {
            if (token.Pos == TranslationPos.CODE_IDENTIFIER) { parts.Add(token.Word); continue; }
            if (TryGetAcceptedWordMapping(token, out var mapped))
            {
                parts.Add(mapped);
                mappedTokens++;
                continue;
            }
        }

        if (parts.Count == tokens.Tokens.Count)
            ApplyE27Reorder(parts, tokens.Tokens);

        var translatableTokenCount = tokens.Tokens.Count(token => token.Pos != TranslationPos.CODE_IDENTIFIER);
        var mappedRatio = translatableTokenCount == 0
            ? 0.0
            : mappedTokens / (double)translatableTokenCount;
        if (mappedTokens < 2 || mappedRatio < 0.50)
            return false;

        translation = NormalizeComposedTranslation(string.Join(" ", parts));
        if (!IsTargetCompatibleForDirection(tokens, translation))
            return false;

        return !string.IsNullOrWhiteSpace(translation);
    }

    private bool TryComposeFromPhraseMappings(SemanticTokenSequence tokens, out string translation)
    {
        translation = string.Empty;
        if (_phraseMap.Count == 0 || tokens.Tokens.Count == 0)
            return false;

        var sourceTokens = tokens.Tokens
            .Select(token => NormalizeMapKey(token.Word))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToArray();
        if (sourceTokens.Length == 0)
            return false;

        var phraseEntries = _phraseMap
            .Select(kv => (
                SourceTokens: kv.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                Target: kv.Value))
            .Where(entry => entry.SourceTokens.Length > 0 && !string.IsNullOrWhiteSpace(entry.Target))
            .OrderByDescending(entry => entry.SourceTokens.Length)
            .ToArray();

        var parts = new List<string>();
        var matchedTokens = 0;
        var matchedPhraseSpans = 0;
        var matchedPhraseTokens = 0;
        var i = 0;
        while (i < sourceTokens.Length)
        {
            var phrase = phraseEntries.FirstOrDefault(entry => MatchesAt(sourceTokens, i, entry.SourceTokens));
            if (phrase.SourceTokens is { Length: > 0 })
            {
                parts.Add(phrase.Target);
                matchedTokens += phrase.SourceTokens.Length;
                matchedPhraseSpans++;
                matchedPhraseTokens += phrase.SourceTokens.Length;
                i += phrase.SourceTokens.Length;
                continue;
            }

            var token = tokens.Tokens[Math.Min(i, tokens.Tokens.Count - 1)];
            if (TryGetAcceptedWordMapping(token, out var mapped))
            {
                parts.Add(mapped);
                matchedTokens++;
            }

            i++;
        }

        var coverage = matchedTokens / (double)sourceTokens.Length;
        var repeatedPhraseCoverage = matchedPhraseSpans >= 2 &&
            matchedPhraseTokens / (double)sourceTokens.Length >= 0.50;
        if (matchedPhraseSpans == 0 || (!repeatedPhraseCoverage && coverage < 0.85) || parts.Count == 0)
            return false;

        translation = NormalizeComposedTranslation(string.Join(" ", parts));
        if (!IsPhraseMapTargetCompatibleForDirection(tokens, translation))
            return false;

        return !string.IsNullOrWhiteSpace(translation);
    }

    private bool TryGetAcceptedWordMapping(SemanticToken token, out string mapped)
    {
        var lemmaKey = NormalizeMapKey(token.Lemma);
        var wordKey = NormalizeMapKey(token.Word);

        if (TryGetAcceptedContextWordMapping(lemmaKey, token.Concept, out mapped) ||
            TryGetAcceptedContextWordMapping(wordKey, token.Concept, out mapped) ||
            TryGetAcceptedSurfaceWordMapping(lemmaKey, out mapped) ||
            TryGetAcceptedSurfaceWordMapping(wordKey, out mapped))
            return true;

        mapped = string.Empty;
        return false;
    }

    private bool TryGetAcceptedContextWordMapping(string sourceKey, SemanticConcept concept, out string mapped)
    {
        mapped = string.Empty;
        if (string.IsNullOrWhiteSpace(sourceKey) ||
            !_wordMap.TryGetValue((sourceKey, concept), out var candidate) ||
            !ShouldAcceptStandaloneWordMapping(sourceKey, candidate))
            return false;

        mapped = candidate;
        return true;
    }

    private bool TryGetAcceptedSurfaceWordMapping(string sourceKey, out string mapped)
    {
        mapped = string.Empty;
        if (string.IsNullOrWhiteSpace(sourceKey) ||
            !_surfaceWordMap.TryGetValue(sourceKey, out var candidate) ||
            !ShouldAcceptStandaloneWordMapping(sourceKey, candidate))
            return false;

        mapped = candidate;
        return true;
    }

    private bool ShouldAcceptStandaloneWordMapping(string sourceKey, string target)
    {
        var normalizedSource = NormalizeMapKey(sourceKey);
        var normalizedTarget = NormalizeMapKey(target);
        if (string.IsNullOrWhiteSpace(normalizedSource) || string.IsNullOrWhiteSpace(target))
            return false;

        if (_direction != TranslationDirection.EN_RU)
            return true;

        if (EnRuAllowedLowInformationPairs.Contains((normalizedSource, normalizedTarget)))
            return true;

        if (EnRuStandaloneFunctionSourceWords.Contains(normalizedSource))
            return false;

        if (ContainsLatinLetter(target))
            return false;

        if (!ContainsCyrillic(target) && !IsSafeNumericOrPunctuationTarget(target))
            return false;

        var isSingleTargetToken = normalizedTarget.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 1;
        if (isSingleTargetToken && EnRuLowInformationTargets.Contains(normalizedTarget))
            return false;

        return true;
    }

    private static readonly HashSet<string> EnRuLowInformationTargets = new(StringComparer.OrdinalIgnoreCase)
    {
        "не", "от", "на", "в", "к", "и", "он", "она", "они", "это", "том",
        "пожалуйста", "люди", "дверь", "пойду", "спросить"
    };

    private static readonly HashSet<(string Source, string Target)> EnRuAllowedLowInformationPairs = new()
    {
        ("cant", "не"), ("not", "не"), ("no", "не"), ("cannot", "не"), ("tom", "том"), ("door", "дверь")
    };

    private static readonly HashSet<string> EnRuStandaloneFunctionSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "about", "after", "all", "am", "an", "and", "any", "are", "around", "as", "at",
        "be", "because", "been", "before", "being", "between", "both", "but", "by",
        "can", "cannot", "cant", "could", "did", "do", "does", "doing", "done", "dont", "during",
        "each", "either", "every", "few", "for", "from", "had", "has", "have", "having",
        "he", "her", "here", "hers", "him", "his", "how", "i", "if", "in", "into", "is", "it", "its",
        "least", "less", "many", "may", "me", "might", "mine", "more", "most", "much", "must", "my",
        "neither", "no", "not", "of", "on", "only", "onto", "or", "ought", "our", "ours", "over", "own",
        "same", "shall", "she", "should", "some", "such", "than", "that", "the", "their", "theirs",
        "them", "then", "there", "these", "they", "this", "those", "through", "to", "under", "us",
        "was", "we", "were", "what", "when", "where", "which", "while", "who", "whole", "whom",
        "whose", "why", "will", "with", "without", "would", "you", "your", "yours"
    };

    private static bool IsSafeNumericOrPunctuationTarget(string target)
        => !string.IsNullOrWhiteSpace(target) &&
           target.Any(char.IsDigit) &&
           target.All(ch => char.IsDigit(ch) || char.IsWhiteSpace(ch) || char.IsPunctuation(ch) || char.IsSymbol(ch));

    private static void ApplyE27Reorder(List<string> parts, IReadOnlyList<SemanticToken> tokens)
    {
        for (var i = 0; i + 1 < tokens.Count && i + 1 < parts.Count; i++)
        {
            var a = tokens[i].Concept;
            var b = tokens[i + 1].Concept;
            if (a == SemanticConcept.VALIDATE_CHECK && b == SemanticConcept.NULL_LITERAL)
                (parts[i], parts[i + 1]) = (parts[i + 1], parts[i]);
        }
    }

    private static bool MatchesAt(IReadOnlyList<string> sourceTokens, int start, IReadOnlyList<string> phraseTokens)
    {
        if (start + phraseTokens.Count > sourceTokens.Count)
            return false;

        for (var j = 0; j < phraseTokens.Count; j++)
            if (!string.Equals(sourceTokens[start + j], phraseTokens[j], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    private static string NormalizeComposedTranslation(string value)
        => string.Join(" ", (value ?? string.Empty)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace(" !", "!", StringComparison.Ordinal)
            .Replace(" .", ".", StringComparison.Ordinal)
            .Replace(" ,", ",", StringComparison.Ordinal);

    private static bool ContainsCyrillic(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'Ѐ' and <= 'ӿ');

    private bool IsTargetCompatibleForDirection(SemanticTokenSequence sourceTokens, string translation)
    {
        if (string.IsNullOrWhiteSpace(translation))
            return false;

        return _direction switch
        {
            TranslationDirection.RU_EN =>
                !ContainsCyrillic(translation) && !LooksLikeCopiedSource(sourceTokens, translation),
            TranslationDirection.EN_RU =>
                ContainsCyrillic(translation) && !ContainsLatinLetter(translation) &&
                !LooksLikeCopiedSource(sourceTokens, translation),
            _ => !ContainsCyrillic(translation)
        };
    }

    private bool IsPhraseMapTargetCompatibleForDirection(SemanticTokenSequence sourceTokens, string translation)
    {
        if (string.IsNullOrWhiteSpace(translation))
            return false;

        return _direction switch
        {
            TranslationDirection.RU_EN =>
                !ContainsCyrillic(translation) && !LooksLikeCopiedSource(sourceTokens, translation),
            TranslationDirection.EN_RU =>
                ContainsCyrillic(translation) && !LooksLikeCopiedSource(sourceTokens, translation),
            _ => !ContainsCyrillic(translation)
        };
    }

    private static bool ContainsLatinLetter(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    private static double SourceTokenSimilarity(string querySource, string candidateSource)
    {
        var queryTokens = SourceContentTokens(querySource);
        var candidateTokens = SourceContentTokens(candidateSource);
        if (queryTokens.Count == 0 || candidateTokens.Count == 0)
            return 0.0;

        var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
        if (overlap < EnRuOrdinaryKnnMinimumSharedSourceTokens)
            return 0.0;

        return overlap / (double)queryTokens.Count;
    }

    private static HashSet<string> SourceContentTokens(string sourceText)
        => NormalizeMapKey(sourceText)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(token => token.Length >= 2)
            .Where(token => !EnRuOrdinaryKnnLowInformationSourceWords.Contains(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> EnRuOrdinaryKnnLowInformationSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "to", "of", "in", "on", "at", "by", "for", "with", "from",
        "is", "are", "was", "were", "be", "been", "being", "not", "no", "do", "does", "did",
        "i", "you", "he", "she", "it", "we", "they", "this", "that", "these", "those",
        "source", "sentence", "fresh", "legacy", "known", "novel", "starter"
    };

    private static bool LooksLikeCopiedSource(SemanticTokenSequence sourceTokens, string translation)
    {
        var sourceWords = sourceTokens.Tokens
            .Where(token => token.Pos != TranslationPos.CODE_IDENTIFIER)
            .Select(token => NormalizeMapKey(token.Word))
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targetWords = NormalizeMapKey(translation)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (sourceWords.Count == 0 || targetWords.Count == 0)
            return false;

        var overlap = sourceWords.Intersect(targetWords, StringComparer.OrdinalIgnoreCase).Count();
        return overlap / (double)Math.Max(sourceWords.Count, targetWords.Count) >= 0.80;
    }

    internal static string NormalizeMapKey(string value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (LooksLikeUtf8Mojibake(trimmed))
            return string.Join(" ", trimmed
                .ToLowerInvariant()
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(token => token.Trim('\'', '"', '`', '.', ',', '!', '?', ';', ':', '(', ')', '[', ']'))
                .Where(token => !string.IsNullOrWhiteSpace(token)));

        return string.Join(" ", new string(trimmed
                .ToLowerInvariant()
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$' || char.IsWhiteSpace(ch))
                .ToArray())
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static bool LooksLikeUtf8Mojibake(string value)
        => (value ?? string.Empty).Contains("Ð", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ñ", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ã", StringComparison.Ordinal);
}

// ─────────────────────────────────────────────────────────────────────────────
// 6. The workflow of the experiment
// ─────────────────────────────────────────────────────────────────────────────

internal static class Program
{
    // The common settings of writing JSON: readable Cyrillic strings.
    private static readonly JsonSerializerOptions JsonOut = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of reading/writing the training examples, as in the product.
    private static readonly JsonSerializerOptions JsonLesson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The counters of the budget: every presentation is counted separately.
    private static readonly Dictionary<string, int> Budget = new(StringComparer.Ordinal);

    // The list of found violations: while it is not empty, the return code is not zero.
    private static readonly List<string> Problems = new();

    private static void Count(string key) => Budget[key] = Budget.TryGetValue(key, out var v) ? v + 1 : 1;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var resultRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        Directory.CreateDirectory(resultRoot);

        var stopwatch = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var allocatedStart = GC.GetTotalAllocatedBytes(precise: false);

        try
        {
            var exitCode = Run(resultRoot, stopwatch, process, cpuStart, allocatedStart);
            return exitCode;
        }
        catch (Exception error)
        {
            // A failure is saved as text, as the stage and as a nonzero return code.
            var failure = new
            {
                execution_status = "FAILED",
                stage = "unhandled",
                error = error.ToString()
            };
            WriteJson(Path.Combine(resultRoot, "status.json"), new { exit_code = 8, failure });
            Console.WriteLine("ОШИБКА: " + error);
            return 8;
        }
    }

    private static int Run(
        string resultRoot,
        Stopwatch stopwatch,
        Process process,
        TimeSpan cpuStart,
        long allocatedStart)
    {
        // ── Stage 1. The data of the experiment ────────────────────────────────────────────
        var lessons = new[]
        {
            new Lesson(
                "P5501-L1",
                "I can open the door",
                "Я могу открыть дверь",
                new[] { ("I", "я"), ("can", "могу"), ("open", "открыть"), ("door", "дверь") },
                "Я не могу открыть дверь"),
            new Lesson(
                "P5501-L2",
                "I cannot open the door",
                "Я не могу открыть дверь",
                new[] { ("I", "я"), ("cannot", "не"), ("can", "могу"), ("open", "открыть"), ("door", "дверь") },
                "Я могу открыть дверь"),
            new Lesson(
                "P5501-L3",
                "I never open the door",
                "Я никогда не открываю дверь",
                new[] { ("I", "я"), ("never", "никогда"), ("open", "открываю"), ("door", "дверь") },
                "Я всегда открываю дверь")
        };

        var panel = new[]
        {
            new PanelRow("R1", "EXAM", "I can open the door", "Я могу открыть дверь"),
            new PanelRow("R2", "EXAM", "I can't open the door", "Я не могу открыть дверь"),
            new PanelRow("R3", "EXAM", "I never open the door", "Я никогда не открываю дверь"),
            new PanelRow("R4", "CONTROL_SAME_SOURCE_CANNOT", "I cannot open the door", "Я не могу открыть дверь")
        };

        // The limit of the constant answer: the best one and the same answer for the whole panel.
        var constantBest = panel
            .GroupBy(row => row.Gold, StringComparer.Ordinal)
            .Select(group => new { Answer = group.Key, Hits = group.Count() })
            .OrderByDescending(x => x.Hits)
            .First();
        var constantCeiling = constantBest.Hits / (double)panel.Length;

        var tokenizerForLessons = new TranslationSemanticTokenizer();

        // ── Stage 2. The cold state of the product machine ───────────────────
        var machine = new TranslationMachine();
        var coldCheckpointResult = machine.ExportCheckpoint();
        if (!coldCheckpointResult.IsSuccess)
            throw new InvalidOperationException("не удалось снять холодную точку состояния: " + coldCheckpointResult.ErrorMessage);
        var coldCheckpoint = coldCheckpointResult.Value!;
        var coldFingerprint = LearnedStateFingerprint(coldCheckpoint);

        // The cold run of the ordinary consumer before training.
        var coldConsumer = new List<object>();
        foreach (var row in panel)
        {
            Count("cold_consumer_flow");
            var answer = AskOrdinaryConsumer(machine, row.SourceText);
            coldConsumer.Add(new
            {
                row_id = row.RowId,
                kind = row.Kind,
                source = row.SourceText,
                gold = row.Gold,
                answer = answer.Text,
                verdict = answer.Verdict,
                adapter = answer.Adapter,
                correct = string.Equals(answer.Text, row.Gold, StringComparison.OrdinalIgnoreCase)
            });
        }

        // The cold copy reader on an empty state.
        var coldReader = BuildReader("A-cold", coldCheckpoint, CopiedSourceLawA.Compare);
        var coldReaderRows = new List<object>();
        foreach (var row in panel)
        {
            Count("cold_reader_flow");
            var tokens = tokenizerForLessons.Tokenize(row.SourceText, "en");
            var answer = coldReader.Execute(tokens, "general");
            coldReaderRows.Add(new
            {
                row_id = row.RowId,
                source = row.SourceText,
                gold = row.Gold,
                answer = answer.Text,
                route = answer.AdapterId,
                correct = string.Equals(answer.Text, row.Gold, StringComparison.OrdinalIgnoreCase)
            });
        }

        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            experiment = "P55-PRIMARY-01",
            subcase = "P55.1",
            domain_profile = "D04 (EN->RU)",
            learned_state_fingerprint_before = coldFingerprint,
            knn_pairs_before = coldCheckpoint.KnnStore.Entries.Count,
            executor_en_ru_maps_before = DescribeExecutor(coldCheckpoint, TranslationDirection.EN_RU),
            constant_answer_ceiling = new
            {
                best_constant_answer = constantBest.Answer,
                hits = constantBest.Hits,
                of_rows = panel.Length,
                ceiling = constantCeiling
            },
            cold_ordinary_consumer = coldConsumer,
            cold_copied_reader = coldReaderRows
        });

        // ── Stage 3. Real training: three lessons through the product trainer ─
        var examples = new List<TranslationLearningExample>();
        foreach (var lesson in lessons)
        {
            var sequence = tokenizerForLessons.Tokenize(lesson.SourceText, "en");

            // The concept is taken from the real parser and not invented.
            var wordMappings = new List<ExecutorWordMapping>();
            foreach (var (sourceWord, targetWord) in lesson.Words)
            {
                var token = sequence.Tokens.FirstOrDefault(t =>
                    string.Equals(CopiedExecutorReader.NormalizeMapKey(t.Word),
                        CopiedExecutorReader.NormalizeMapKey(sourceWord), StringComparison.OrdinalIgnoreCase));
                var concept = token?.Concept ?? SemanticConcept.UNKNOWN;
                wordMappings.Add(new ExecutorWordMapping(sourceWord, concept, targetWord));
            }

            var input = new ExecutorInput(lesson.SourceText, "en", "general");
            var chosen = new ExecutorOutput(lesson.TargetText, 0.95, wordMappings, null);
            var rejected = new ExecutorOutput(
                lesson.WrongTargetText + " [WRONG: знак высказывания потерян - отрицание источника не сохранено - читатель отдаёт противоположный смысл]",
                0.20,
                null,
                null);

            examples.Add(new TranslationLearningExample(
                ExampleId: lesson.LessonId,
                UnitId: TranslationUnitIds.ExecutorEnRu,
                FlowId: "translation-routing-flow",
                InputJson: JsonSerializer.Serialize(input, JsonLesson),
                ChosenOutputJson: JsonSerializer.Serialize(chosen, JsonLesson),
                RejectedOutputJson: JsonSerializer.Serialize(rejected, JsonLesson),
                RejectedType: "polarity_lost",
                SemanticSignature: sequence.Signature,
                SourceId: "P5501-card-fixture",
                HeldOut: false));
        }

        var batch = new TranslationLearningBatch(
            BatchId: "P5501-batch-001",
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: new[] { "P5501-card-fixture" });

        var assignedLessons = examples.Count;
        var trainResult = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
        if (!trainResult.IsSuccess)
            throw new InvalidOperationException("обучение не выполнено: " + trainResult.ErrorMessage);
        var performedLessons = trainResult.Value!.RowsTrained;

        var trainedCheckpointResult = machine.ExportCheckpoint();
        if (!trainedCheckpointResult.IsSuccess)
            throw new InvalidOperationException("не удалось снять обученную точку состояния: " + trainedCheckpointResult.ErrorMessage);
        var trainedCheckpoint = trainedCheckpointResult.Value!;
        var trainedFingerprint = LearnedStateFingerprint(trainedCheckpoint);

        // The checks of the validity of the training.
        if (assignedLessons != performedLessons)
            Problems.Add($"назначено уроков {assignedLessons}, выполнено {performedLessons}");
        if (string.Equals(coldFingerprint, trainedFingerprint, StringComparison.Ordinal))
            Problems.Add("отпечаток состояния не изменился после обучения");
        if (trainedCheckpoint.KnnStore.Entries.Count == 0)
            Problems.Add("память выученных пар пуста после обучения");

        var learningValidity = Problems.Count == 0 ? "VALID_FOR_NAMED_UNIT" : "INVALID_NO_TRAINING";

        // ── Stage 4. Arms A and B from ONE trained point ────────────────────
        var readerA = BuildReader("A", trainedCheckpoint, CopiedSourceLawA.Compare);
        var readerB = BuildReader("B", trainedCheckpoint, PolarityFieldLawB.Compare);

        // The product reader of the same training, to check that the copy is faithful.
        var productStore = new TranslationKnnStore();
        var productExecutor = new ExecutorUnit(TranslationDirection.EN_RU, productStore);
        foreach (var example in examples)
        {
            Count("product_reference_training");
            productExecutor.TrainOnExample(example);
        }

        var panelRows = new List<object>();
        var fidelityMismatches = new List<object>();
        var routeReport = new List<object>();
        var correctA = 0;
        var correctB = 0;
        var correctProduct = 0;

        foreach (var row in panel)
        {
            var tokens = tokenizerForLessons.Tokenize(row.SourceText, "en");

            readerA.Store.Trace.Clear();
            Count("arm_a_consumer_flow");
            var answerA = readerA.Execute(tokens, "general");
            var traceA = readerA.Store.Trace.ToList();

            readerB.Store.Trace.Clear();
            Count("arm_b_consumer_flow");
            var answerB = readerB.Execute(tokens, "general");
            var traceB = readerB.Store.Trace.ToList();

            Count("product_reference_flow");
            var productAnswer = productExecutor.Execute(tokens, "general");

            Count("product_consumer_flow");
            var productConsumer = AskOrdinaryConsumer(machine, row.SourceText);

            // A separate measurement of the address section: only the admission from the learned memory.
            readerA.Store.Trace.Clear();
            Count("arm_a_memory_only");
            var memoryA = readerA.ReadLearnedMemoryOnly(tokens);
            readerB.Store.Trace.Clear();
            Count("arm_b_memory_only");
            var memoryB = readerB.ReadLearnedMemoryOnly(tokens);

            var okA = string.Equals(answerA.Text, row.Gold, StringComparison.OrdinalIgnoreCase);
            var okB = string.Equals(answerB.Text, row.Gold, StringComparison.OrdinalIgnoreCase);
            var okProduct = string.Equals(productConsumer.Text, row.Gold, StringComparison.OrdinalIgnoreCase);
            if (okA) correctA++;
            if (okB) correctB++;
            if (okProduct) correctProduct++;

            // The faithfulness of the copy: arm A must match the product on every row.
            var textMatches = string.Equals(answerA.Text, productAnswer.Text, StringComparison.Ordinal);
            var routeMatches = string.Equals(answerA.AdapterId, productAnswer.AdapterId, StringComparison.Ordinal);
            if (!textMatches || !routeMatches)
                fidelityMismatches.Add(new
                {
                    row_id = row.RowId,
                    copy_text = answerA.Text,
                    product_text = productAnswer.Text,
                    copy_route = answerA.AdapterId,
                    product_route = productAnswer.AdapterId
                });

            routeReport.Add(new
            {
                row_id = row.RowId,
                source = row.SourceText,
                tokens = tokens.Tokens.Select(t => new { t.Word, t.Lemma, pos = t.Pos.ToString(), t.Role, concept = t.Concept.ToString() }),
                signature = tokens.Signature,
                prefix_signature = tokens.PrefixSignature,
                structure_signature = tokens.StructureSignature,
                route_arm_a = answerA.AdapterId,
                route_arm_b = answerB.AdapterId,
                learned_memory_path_reached = traceA.Count > 0,
                admission_trace_arm_a = traceA,
                admission_trace_arm_b = traceB
            });

            panelRows.Add(new
            {
                row_id = row.RowId,
                kind = row.Kind,
                source = row.SourceText,
                gold = row.Gold,
                arm_a_answer = answerA.Text,
                arm_a_route = answerA.AdapterId,
                arm_a_correct = okA,
                arm_b_answer = answerB.Text,
                arm_b_route = answerB.AdapterId,
                arm_b_correct = okB,
                product_consumer_answer = productConsumer.Text,
                product_consumer_verdict = productConsumer.Verdict,
                product_consumer_correct = okProduct,
                product_executor_answer = productAnswer.Text,
                product_executor_route = productAnswer.AdapterId,
                memory_only_arm_a = memoryA.Text,
                memory_only_arm_a_route = memoryA.AdapterId,
                memory_only_arm_a_correct = string.Equals(memoryA.Text, row.Gold, StringComparison.OrdinalIgnoreCase),
                memory_only_arm_b = memoryB.Text,
                memory_only_arm_b_route = memoryB.AdapterId,
                memory_only_arm_b_correct = string.Equals(memoryB.Text, row.Gold, StringComparison.OrdinalIgnoreCase)
            });
        }

        if (fidelityMismatches.Count > 0)
            Problems.Add($"копия не совпала с продуктом на строках панели: {fidelityMismatches.Count}");

        // ── Stage 5. The controls on the training rows ─────────────────────────────
        var trainControls = new List<object>();
        var trainControlCorrectA = 0;
        var trainControlCorrectB = 0;
        foreach (var lesson in lessons)
        {
            var tokens = tokenizerForLessons.Tokenize(lesson.SourceText, "en");
            Count("train_control_arm_a");
            var answerA = readerA.Execute(tokens, "general");
            Count("train_control_arm_b");
            var answerB = readerB.Execute(tokens, "general");
            var okA = string.Equals(answerA.Text, lesson.TargetText, StringComparison.OrdinalIgnoreCase);
            var okB = string.Equals(answerB.Text, lesson.TargetText, StringComparison.OrdinalIgnoreCase);
            if (okA) trainControlCorrectA++;
            if (okB) trainControlCorrectB++;
            trainControls.Add(new
            {
                lesson_id = lesson.LessonId,
                source = lesson.SourceText,
                gold = lesson.TargetText,
                arm_a_answer = answerA.Text,
                arm_a_correct = okA,
                arm_b_answer = answerB.Text,
                arm_b_correct = okB
            });
        }

        if (trainControlCorrectB < trainControlCorrectA)
            Problems.Add("плечо B потеряло прежний выученный навык на учебных строках");

        // ── Stage 6. The table of the admission: a mechanical observed result ─────
        var admissionQueries = new[]
        {
            "I can open the door",
            "I can't open the door",
            "I never open the door",
            "I cannot open the door"
        };
        var admissionCandidates = lessons.Select(l => l.SourceText).ToArray();
        var admissionMatrix = new List<object>();
        foreach (var query in admissionQueries)
            foreach (var candidate in admissionCandidates)
            {
                Count("admission_probe");
                admissionMatrix.Add(new
                {
                    query,
                    candidate,
                    polarity_query = PolarityFieldLawB.Classify(query).ToString(),
                    polarity_candidate = PolarityFieldLawB.Classify(candidate).ToString(),
                    law_a = CopiedSourceLawA.Compare(query, candidate).ToString(),
                    law_b = PolarityFieldLawB.Compare(query, candidate).ToString(),
                    source_token_overlap = Math.Round(
                        CopiedKnnStore.SourceSimilarity(
                            CopiedKnnStore.SourceTokens(query),
                            CopiedKnnStore.SourceTokens(candidate)), 4)
                });
            }

        // ── Stage 7. The probes of sensitivity ──────────────────────────────────
        const string differentiatingSource = "I can't open the door";
        const string differentiatingGold = "Я не могу открыть дверь";
        var differentiatingTokens = tokenizerForLessons.Tokenize(differentiatingSource, "en");

        Count("sensitivity_baseline");
        var sensitivityBaseline = readerB.Execute(differentiatingTokens, "general").Text;

        // Probe 1: remove the key negative pair from the memory.
        var probe1Reader = BuildReader("B", trainedCheckpoint, PolarityFieldLawB.Compare);
        var removedPairs = probe1Reader.Store.RemovePairsBySource("I cannot open the door");
        probe1Reader.RemoveExactSource("I cannot open the door");
        Count("sensitivity_probe");
        var probe1Answer = probe1Reader.Execute(differentiatingTokens, "general").Text;

        // Probe 2: replace a learned value by a label, the answer must be assembled from the memory.
        const string sentinel = "Я подменённый ответ памяти";
        var probe2Reader = BuildReader("B", trainedCheckpoint, PolarityFieldLawB.Compare);
        var replacedPairs = probe2Reader.Store.ReplaceTargetBySource("I cannot open the door", sentinel);
        Count("sensitivity_probe");
        var probe2Answer = probe2Reader.Execute(differentiatingTokens, "general").Text;

        // Probe 3: a completely empty memory.
        var probe3Reader = BuildReader("B", trainedCheckpoint, PolarityFieldLawB.Compare);
        probe3Reader.Store.Clear();
        probe3Reader.ClearMaps();
        Count("sensitivity_probe");
        var probe3Answer = probe3Reader.Execute(differentiatingTokens, "general").Text;

        var probe1Changed = !string.Equals(probe1Answer, sensitivityBaseline, StringComparison.Ordinal);
        var probe2Changed = string.Equals(probe2Answer, sentinel, StringComparison.Ordinal);
        var probe3Changed = !string.Equals(probe3Answer, differentiatingGold, StringComparison.OrdinalIgnoreCase);

        if (!probe1Changed) Problems.Add("проба со снятием ключевой пары ничего не изменила: измерение нечувствительно");
        if (!probe2Changed) Problems.Add("проба с подменой значения не дала метку: ответ берётся не из памяти");
        if (!probe3Changed) Problems.Add("проба с пустой памятью всё равно дала эталон: измерение нечувствительно");

        var sensitivity = new
        {
            baseline_arm_b = sensitivityBaseline,
            probe_1_remove_key_pair = new { removed_pairs = removedPairs, answer = probe1Answer, changed = probe1Changed },
            probe_2_replace_learned_value = new { replaced_pairs = replacedPairs, sentinel, answer = probe2Answer, assembled_from_memory = probe2Changed },
            probe_3_empty_memory = new { answer = probe3Answer, changed = probe3Changed }
        };

        // ── Stage 8. The edge cases with a reference set in advance ──────────────
        var edgeCases = new[]
        {
            new
            {
                id = "E1-never-vs-not",
                description = "отрицание-всегда не подменяется простым отрицанием",
                query = "I never open the door",
                candidate = "I cannot open the door",
                expected_law_b = "Contradiction",
                actual_law_a = CopiedSourceLawA.Compare("I never open the door", "I cannot open the door").ToString(),
                actual_law_b = PolarityFieldLawB.Compare("I never open the door", "I cannot open the door").ToString()
            },
            new
            {
                id = "E2-cant-equals-cannot",
                description = "сокращение can't и полная форма cannot равнозначны в этом наборе",
                query = "I can't open the door",
                candidate = "I cannot open the door",
                expected_law_b = "Unknown",
                actual_law_a = CopiedSourceLawA.Compare("I can't open the door", "I cannot open the door").ToString(),
                actual_law_b = PolarityFieldLawB.Compare("I can't open the door", "I cannot open the door").ToString()
            },
            new
            {
                id = "E3-double-negation-abstains",
                description = "двойное отрицание требует контекстного эталона: поле знака права вето не даёт",
                query = "I cannot never open the door",
                candidate = "I can open the door",
                expected_law_b = "Unknown",
                actual_law_a = CopiedSourceLawA.Compare("I cannot never open the door", "I can open the door").ToString(),
                actual_law_b = PolarityFieldLawB.Compare("I cannot never open the door", "I can open the door").ToString()
            },
            new
            {
                id = "E4-known-copular-clause-preserved",
                description = "прежнее узкое правило связочных предложений не сломано",
                query = "the box is not empty",
                candidate = "the box is empty",
                expected_law_b = "Contradiction",
                actual_law_a = CopiedSourceLawA.Compare("the box is not empty", "the box is empty").ToString(),
                actual_law_b = PolarityFieldLawB.Compare("the box is not empty", "the box is empty").ToString()
            },
            new
            {
                id = "E5-same-polarity-positive-control",
                description = "одинаковый утвердительный знак не создаёт ложного отказа",
                query = "I can open the door",
                candidate = "I can open the door",
                expected_law_b = "Unknown",
                actual_law_a = CopiedSourceLawA.Compare("I can open the door", "I can open the door").ToString(),
                actual_law_b = PolarityFieldLawB.Compare("I can open the door", "I can open the door").ToString()
            }
        };

        foreach (var edge in edgeCases)
        {
            Count("edge_case_probe");
            if (!string.Equals(edge.expected_law_b, edge.actual_law_b, StringComparison.Ordinal))
                Problems.Add($"краевой случай {edge.id}: ожидалось {edge.expected_law_b}, получено {edge.actual_law_b}");
        }

        // ── Stage 9. False refusals and the coverage separately from the correctness ───────
        var answeredA = panelRows.Count(r => !string.IsNullOrWhiteSpace((string)r.GetType().GetProperty("arm_a_answer")!.GetValue(r)!));
        var answeredB = panelRows.Count(r => !string.IsNullOrWhiteSpace((string)r.GetType().GetProperty("arm_b_answer")!.GetValue(r)!));
        var wrongAcceptedA = panel.Length - correctA;
        var wrongAcceptedB = panel.Length - correctB;

        stopwatch.Stop();
        process.Refresh();
        var cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        var allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedStart;

        // ── Stage 10. Writing the evidence ────────────────────────────────────────────
        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            arm_a = new { law = "TranslationMemorySourceLaw (точная копия продукта)", policy_version = CopiedSourceLawA.PolicyVersion },
            arm_b = new { law = "та же копия + поле знака высказывания перед допуском", polarity_field_version = PolarityFieldLawB.PolarityFieldVersion },
            single_factor = "знак высказывания источника у запроса и кандидата; словарные цели, порядок кандидатов, пороги совпадения слов не менялись",
            panel = panelRows,
            train_controls = trainControls,
            routes_and_admission = routeReport,
            admission_matrix = admissionMatrix,
            sensitivity,
            edge_cases = edgeCases
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            learned_state_fingerprint_before = coldFingerprint,
            learned_state_fingerprint_after = trainedFingerprint,
            fingerprint_changed = !string.Equals(coldFingerprint, trainedFingerprint, StringComparison.Ordinal),
            lessons_assigned = assignedLessons,
            lessons_performed = performedLessons,
            knn_pairs_after = trainedCheckpoint.KnnStore.Entries.Count,
            knn_signatures_after = trainedCheckpoint.KnnStore.Entries.Select(e => e.Signature).Distinct(StringComparer.Ordinal).Count(),
            executor_en_ru_maps_after = DescribeExecutor(trainedCheckpoint, TranslationDirection.EN_RU),
            knn_entries = trainedCheckpoint.KnnStore.Entries.Select(e => new { e.Signature, e.Source, e.Target }),
            training_history = trainedCheckpoint.TrainingHistory.Select(h => new
            {
                h.BatchId, h.RowsTrained, h.AccuracyBefore, h.AccuracyAfter, h.RewardMargin, h.CpuMs, h.ElapsedMs
            })
        });

        var plannedBudget = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["уроки"] = 3,
            ["предъявления панели (4 холод + 4 A + 4 B)"] = 12,
            ["учебные контроли (3 на читателя)"] = 6,
            ["итого предъявлений по карточке"] = 18
        };
        var actualFlow = Budget.Where(kv => kv.Key.EndsWith("_flow", StringComparison.Ordinal)).Sum(kv => kv.Value)
            + Budget.Where(kv => kv.Key.StartsWith("train_control", StringComparison.Ordinal)).Sum(kv => kv.Value);

        var metrics = new
        {
            experiment = "P55-PRIMARY-01",
            subcase = "P55.1",
            domain_profile = "D04 (EN->RU)",
            domain = "Перевод",
            learner = "ExecutorUnit (executor-en_ru), обучен через TranslationMachine.TrainStructuredBatchAsync",
            ordinary_consumer = "TranslationMachine.GetOrchestratorAsync -> TranslationRoutingFlow -> ExecutorUnit.Execute",
            mechanism_under_test = "допуск кандидата из выученной памяти: TranslationKnnStore.FindExactWithSourceGuard + TranslationMemorySourceLaw.Compare",
            execution_status = Problems.Count == 0 ? "COMPLETED" : "PARTIAL",
            learning_validity = learningValidity,
            learning_receipts = new
            {
                lessons_assigned = assignedLessons,
                lessons_performed = performedLessons,
                assigned_equals_performed = assignedLessons == performedLessons,
                fingerprint_before = coldFingerprint,
                fingerprint_after = trainedFingerprint,
                fingerprint_changed = !string.Equals(coldFingerprint, trainedFingerprint, StringComparison.Ordinal),
                memory_not_empty_after = trainedCheckpoint.KnnStore.Entries.Count > 0,
                knn_pairs_before = coldCheckpoint.KnnStore.Entries.Count,
                knn_pairs_after = trainedCheckpoint.KnnStore.Entries.Count
            },
            constant_answer_ceiling = new
            {
                best_constant_answer = constantBest.Answer,
                hits = constantBest.Hits,
                of_rows = panel.Length,
                ceiling = constantCeiling,
                arm_a_exceeds = correctA / (double)panel.Length > constantCeiling,
                arm_b_exceeds = correctB / (double)panel.Length > constantCeiling
            },
            accuracy = new
            {
                rows = panel.Length,
                arm_a_correct = correctA,
                arm_b_correct = correctB,
                product_consumer_correct = correctProduct,
                arm_a_correct_of_all = correctA / (double)panel.Length,
                arm_b_correct_of_all = correctB / (double)panel.Length,
                arm_a_answered_of_all = answeredA / (double)panel.Length,
                arm_b_answered_of_all = answeredB / (double)panel.Length,
                arm_a_wrong_accepted_of_all = wrongAcceptedA / (double)panel.Length,
                arm_b_wrong_accepted_of_all = wrongAcceptedB / (double)panel.Length,
                train_control_arm_a_correct = trainControlCorrectA,
                train_control_arm_b_correct = trainControlCorrectB,
                train_control_rows = lessons.Length
            },
            copy_fidelity = new
            {
                checked_rows = panel.Length,
                mismatches = fidelityMismatches.Count,
                mismatch_detail = fidelityMismatches,
                verdict = fidelityMismatches.Count == 0
                    ? "копия с выключенным фактором совпала с продуктовым читателем на всех строках панели"
                    : "копия НЕ совпала с продуктом: выводы о продукте делать нельзя"
            },
            addressed_path_reachability = routeReport,
            sensitivity,
            edge_cases = edgeCases,
            budget = new
            {
                planned = plannedBudget,
                actual_counters = Budget,
                actual_panel_and_control_flow = actualFlow,
                overrun_explained = "сверх плана карточки: отдельный замер адресного участка памяти (8), обращения к продуктовому читателю и обычному потребителю для проверки верности копии (8 + 4 + 3 обучающих), таблица допуска (12), пробы чувствительности (4), краевые случаи (5). Они нужны обязательными контролями наряда и считаются отдельно."
            },
            resources = new
            {
                wall_clock_ms = stopwatch.Elapsed.TotalMilliseconds,
                cpu_ms = cpuMs,
                allocated_bytes = allocatedBytes,
                peak_working_set_bytes = process.PeakWorkingSet64,
                note = "один прогон, без прогрева; разница по времени причинно не установлена"
            },
            model_layers = new
            {
                model_layers_total = "неприменимо: обучаемая память единицы, не нейронные слои",
                model_layers_trainable = "неприменимо",
                unit_levels = "ILearningMachine (TranslationMachine) -> ILogicalFlow (TranslationRoutingFlow) -> ILogicalUnit (ExecutorUnit)",
                executed_depth = "три уровня, без изменений между плечами"
            },
            honest_limitations = new[]
            {
                "Опыт измерил допуск кандидата из выученной памяти на панели из четырёх строк одного направления EN->RU и одного набора слов. Это не доказывает общего понимания отрицания.",
                "Различающая строка в панели одна (R2). Прирост правильности 1 строка из 4 — арифметически мал и получен на одном различающем случае.",
                "Плечо B не обучалось заново: оба плеча читают одно и то же обученное состояние. Опыт не измеряет стоимость или качество обучения, только чтение памяти.",
                "Поле знака высказывания распознаёт закрытый список признаков отрицания английского языка. Двойное отрицание выведено из области: там поле знака права вето не даёт.",
                "Строки R1, R3, R4 отвечает точное соответствие исходной строки, а не исследуемый участок памяти: на них плечи обязаны совпасть и их совпадение успехом фактора не является.",
                "Покрытие (доля отвеченных строк) и правильность измерены раздельно; рост одного при неизменном другом объявлен именно так."
            },
            problems = Problems
        };

        WriteJson(Path.Combine(resultRoot, "metrics.json"), metrics);

        var exitCode = Problems.Count == 0 ? 0 : 9;
        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = "P55-PRIMARY-01",
            subcase = "P55.1",
            exit_code = exitCode,
            execution_status = Problems.Count == 0 ? "COMPLETED" : "PARTIAL",
            learning_validity = learningValidity,
            problems = Problems,
            finished_utc = DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        });

        Console.WriteLine($"уроков назначено {assignedLessons}, выполнено {performedLessons}");
        Console.WriteLine($"отпечаток состояния до  : {coldFingerprint}");
        Console.WriteLine($"отпечаток состояния после: {trainedFingerprint}");
        Console.WriteLine($"предел постоянного ответа: {constantBest.Hits}/{panel.Length} = {constantCeiling:F2} (ответ «{constantBest.Answer}»)");
        Console.WriteLine($"плечо A правильно {correctA}/{panel.Length}; плечо B правильно {correctB}/{panel.Length}");
        Console.WriteLine($"верность копии: несовпадений {fidelityMismatches.Count} из {panel.Length}");
        Console.WriteLine($"проблем: {Problems.Count}");
        foreach (var problem in Problems) Console.WriteLine("  - " + problem);

        return exitCode;
    }

    // BuildReader assembles the copy reader from the product checkpoint.
    private static CopiedExecutorReader BuildReader(
        string armName,
        TranslationMachineCheckpoint checkpoint,
        Func<string?, string?, CopiedSourceCompatibility> law)
    {
        var store = new CopiedKnnStore(armName, law);
        foreach (var entry in checkpoint.KnnStore.Entries)
            store.AddPair(entry.Signature, entry.Source, entry.Target);

        var reader = new CopiedExecutorReader(TranslationDirection.EN_RU, store);
        var executorCheckpoint = checkpoint.Executors
            .FirstOrDefault(e => e.Direction == TranslationDirection.EN_RU);
        if (executorCheckpoint is not null)
            reader.ImportCheckpoint(executorCheckpoint);
        return reader;
    }

    // The answer of the ordinary consumer: the text, the verdict of the flow and the name of the adapter.
    private sealed record ConsumerAnswer(string Text, string Verdict, string Adapter);

    private static ConsumerAnswer AskOrdinaryConsumer(TranslationMachine machine, string sourceText)
    {
        var orchestrator = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        if (!orchestrator.IsSuccess)
            return new ConsumerAnswer(string.Empty, "ORCHESTRATOR_FAILED", orchestrator.ErrorCode ?? string.Empty);

        var request = new LogicalOrchestratorRequest(
            RunId: "p5501-" + Guid.NewGuid().ToString("N"),
            ScenarioId: "translation-routing",
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            });

        var result = orchestrator.Value!.RunAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
            return new ConsumerAnswer(string.Empty, "RUN_FAILED", result.ErrorCode ?? string.Empty);

        var evidence = result.Value!.FlowResult?.EvidenceIds?.FirstOrDefault() ?? string.Empty;
        return new ConsumerAnswer(result.Value.FinalHumanResult, result.Value.OverallVerdict, evidence);
    }

    // A short description of the learned tables of one direction.
    private static object DescribeExecutor(TranslationMachineCheckpoint checkpoint, TranslationDirection direction)
    {
        var executor = checkpoint.Executors.FirstOrDefault(e => e.Direction == direction);
        if (executor is null) return new { present = false };
        return new
        {
            present = true,
            word_map = executor.WordMap.Count,
            surface_word_map = executor.SurfaceWordMap.Count,
            phrase_map = executor.PhraseMap.Count,
            exact_source_map = executor.ExactSourceMap.Count,
            surface_entries = executor.SurfaceWordMap.Select(e => $"{e.Key} -> {e.Value}"),
            exact_entries = executor.ExactSourceMap.Select(e => $"{e.Key} -> {e.Value}")
        };
    }

    // The fingerprint of exactly the learned content: the time of taking the point is excluded.
    private static string LearnedStateFingerprint(TranslationMachineCheckpoint checkpoint)
    {
        var builder = new StringBuilder();
        foreach (var entry in checkpoint.KnnStore.Entries.OrderBy(e => e.Signature + "\u0001" + e.Source, StringComparer.Ordinal))
            builder.Append("KNN|").Append(entry.Signature).Append('|').Append(entry.Source).Append('|').Append(entry.Target).Append('\n');
        foreach (var executor in checkpoint.Executors.OrderBy(e => e.Direction.ToString(), StringComparer.Ordinal))
        {
            builder.Append("EXE|").Append(executor.Direction).Append('\n');
            foreach (var word in executor.WordMap)
                builder.Append("  W|").Append(word.Lemma).Append('|').Append(word.Concept).Append('|').Append(word.Target).Append('\n');
            foreach (var surface in executor.SurfaceWordMap)
                builder.Append("  S|").Append(surface.Key).Append('|').Append(surface.Value).Append('\n');
            foreach (var phrase in executor.PhraseMap)
                builder.Append("  P|").Append(phrase.Key).Append('|').Append(phrase.Value).Append('\n');
            foreach (var exact in executor.ExactSourceMap)
                builder.Append("  E|").Append(exact.Key).Append('|').Append(exact.Value).Append('\n');
        }
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    // Writing JSON in UTF-8 without a byte order mark and only with an LF line feed.
    private static void WriteJson(string path, object value)
    {
        var json = JsonSerializer.Serialize(value, JsonOut).Replace("\r\n", "\n");
        File.WriteAllText(path, json + "\n", new UTF8Encoding(false));
    }
}
