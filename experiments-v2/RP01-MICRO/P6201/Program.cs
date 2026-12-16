// The isolated host of the experiment "an additional note weakens the protection by the similarity
// of the source" (card P62, subcase P62.1, passport P62-PRIMARY-01).
//
// What happens here in plain words.
//   The translator learns from examples. When a new text comes, it looks among
//   the learned lessons for the most similar one and takes its translation. In order not to give a foreign
//   translation for a completely unknown text there is a protection: compare how
//   similar the source sentences are (the share of common significant words). The protection is not
//   always switched on: the active code considers the signature of a lesson "low-information" only
//   if it has not more than two parts or all parts after the first are names of parts
//   of speech. If a label about the syntax of a rule is added to the signature, the signature ceases
//   to be considered low-information, the threshold becomes zero and the check of the similarity
//   of the source is switched off.
//
//   Arm A is an exact copy of the active code.
//   Arm B is the same copy with a single change: the threshold of the full level is always
//   0.35 (the value already accepted in the product for the broad levels).
//
// The origin of the copies (the exact files, the fingerprints are recorded in the raw result):
//   27.TranslationDomain/TranslationUnitContracts.cs: the class TranslationKnnStore:
//       FindNearest, FindNearestCascade, FindExactWithSourceGuard,
//       IsLowInformationSignature, SourceTokens, SourceSimilarity, AddPair.
//   27.TranslationDomain/TranslationTrainedUnits.cs: the class ExecutorUnit:
//       the execution path Execute and all helpers it calls, ImportCheckpoint.
//   27.TranslationDomain/TranslationMemorySourceLaw.cs: the law of the compatibility
//       of sources (it is internal for the product assembly, so it is copied
//       verbatim and is the same in both arms).
//
// The training is not imitated here: the lessons pass through the product
// TranslationMachine.TrainStructuredBatchAsync -> ExecutorUnit.TrainOnExample,
// after which the product ExportCheckpoint gives one trained snapshot, and both
// readers are restored from one and the same text of this snapshot.
//
// The reference (gold) is not substituted into the answers: both arms receive only the source
// text and the restored trained state.

namespace P6201Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using TranslationDomain;

// ─────────────────────────────────────────────────────────────────────────────
// Section 1. A verbatim copy of the law of the compatibility of sources.
// The source: 27.TranslationDomain/TranslationMemorySourceLaw.cs.
// It is the same in both arms and does not change in this experiment.
// ─────────────────────────────────────────────────────────────────────────────
internal static class ExperimentalSourceLaw
{
    internal const string PolicyVersion = "en-simple-copular-polarity-v1";

    private static readonly Regex SimpleClause = new(
        @"\A(?:the|a|an)[ \t]+(?<subject>box|door|file|room|house|window|container|document|folder|account|connection)[ \t]+(?<copula>is|was)[ \t]+(?<negative>not[ \t]+)?(?<predicate>empty|full|open|closed|ready|available|valid|invalid|enabled|disabled|safe|unsafe|null)[.!]?\z",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static SourceCompatibility Compare(string? querySource, string? candidateSource)
    {
        var query = SimpleClause.Match((querySource ?? string.Empty).Trim());
        var candidate = SimpleClause.Match((candidateSource ?? string.Empty).Trim());
        if (!query.Success || !candidate.Success)
            return SourceCompatibility.Unknown;

        foreach (var role in new[] { "subject", "copula", "predicate" })
            if (!string.Equals(query.Groups[role].Value, candidate.Groups[role].Value, StringComparison.OrdinalIgnoreCase))
                return SourceCompatibility.Unknown;

        return query.Groups["negative"].Success == candidate.Groups["negative"].Success
            ? SourceCompatibility.Compatible
            : SourceCompatibility.Contradiction;
    }

    internal enum SourceCompatibility { Unknown, Compatible, Contradiction }
}

// ─────────────────────────────────────────────────────────────────────────────
// The observation of the cascade. This is only a record of what the copied
// algorithm computed: not a single field of the trace takes part in the decision.
// ─────────────────────────────────────────────────────────────────────────────
internal sealed class CascadeTierTrace
{
    public string Tier { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public bool StoreHasSignature { get; set; }
    public bool? SignatureLooksLowInformation { get; set; }
    public double ThresholdUsed { get; set; }
    public List<CandidateTrace> Candidates { get; } = new();
    public int ReturnedPairs { get; set; }
}

internal sealed class CandidateTrace
{
    public string CandidateSource { get; set; } = string.Empty;
    public string CandidateTarget { get; set; } = string.Empty;
    public string SourceLawVerdict { get; set; } = string.Empty;
    public bool AdmittedByLaw { get; set; }
    public double SourceSimilarity { get; set; }
    public bool PassedThreshold { get; set; }
}

internal sealed class CascadeTrace
{
    public List<CascadeTierTrace> Tiers { get; } = new();
    public string TierThatAnswered { get; set; } = "NONE";
}

// ─────────────────────────────────────────────────────────────────────────────
// Section 2. A copy of the memory of learned pairs (TranslationKnnStore).
// The only difference of arm B is the field _alwaysGuardFullTier and one line of choosing
// the threshold inside FindNearestCascade. Everything else is a verbatim copy.
// ─────────────────────────────────────────────────────────────────────────────
internal sealed class ExperimentalKnnStore
{
    private const double SourceAwareBroadSignatureSimilarity = 0.35;
    private const double SourceAwarePrefixSimilarity = 0.25;

    private static readonly Regex SourceTokenRegex = new(@"[\p{L}\p{N}_$]+", RegexOptions.Compiled);

    private static readonly HashSet<string> LowInformationSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "to", "of", "in", "on", "at", "by", "for", "with", "from",
        "is", "are", "was", "were", "be", "been", "being", "not", "no", "do", "does", "did",
        "i", "you", "he", "she", "it", "we", "they", "this", "that", "these", "those"
    };

    private readonly Dictionary<string, List<(string Source, string Target)>> _store
        = new(StringComparer.Ordinal);

    // The only switch of the arm: in arm B the threshold of the full level is always 0.35.
    private readonly bool _alwaysGuardFullTier;

    public ExperimentalKnnStore(bool alwaysGuardFullTier) => _alwaysGuardFullTier = alwaysGuardFullTier;

    public void AddPair(string signature, string sourceText, string targetText)
    {
        if (!_store.TryGetValue(signature, out var bucket))
        {
            bucket = new List<(string, string)>();
            _store[signature] = bucket;
        }
        bucket.Add((sourceText, targetText));
    }

    public IReadOnlyList<(string Source, string Target)> FindNearest(string signature, int k = 3)
    {
        if (_store.TryGetValue(signature, out var exact))
            return exact.Take(k).ToList();

        var queryComponents = new HashSet<string>(signature.Split('|'), StringComparer.Ordinal);
        return _store
            .Select(kv => (
                Score: kv.Key.Split('|').Count(c => queryComponents.Contains(c)),
                Pairs: kv.Value))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(k)
            .SelectMany(x => x.Pairs)
            .Take(k)
            .ToList();
    }

    public IReadOnlyList<(string Source, string Target)> FindNearestCascade(
        string fullSignature,
        string prefixSignature,
        string structureSignature,
        int k = 3,
        string? querySourceText = null,
        CascadeTrace? trace = null)
    {
        var looksLowInformation = IsLowInformationSignature(fullSignature);

        // THE ONLY difference of A and B. Arm A is the active choice of the product.
        // Arm B: the threshold of the full level always equals the threshold of the broad levels.
        var fullThreshold = _alwaysGuardFullTier
            ? SourceAwareBroadSignatureSimilarity
            : (looksLowInformation ? SourceAwareBroadSignatureSimilarity : 0.0);

        var full = FindExactWithSourceGuard(
            fullSignature, k, querySourceText, fullThreshold, trace, "full", looksLowInformation);
        if (full.Count > 0)
        {
            if (trace is not null) trace.TierThatAnswered = "full";
            return full;
        }

        var prefix = FindExactWithSourceGuard(
            prefixSignature, k, querySourceText, SourceAwarePrefixSimilarity, trace, "prefix", null);
        if (prefix.Count > 0)
        {
            if (trace is not null) trace.TierThatAnswered = "prefix";
            return prefix;
        }

        var structure = FindExactWithSourceGuard(
            structureSignature, k, querySourceText, SourceAwareBroadSignatureSimilarity, trace, "structure", null);
        if (structure.Count > 0)
        {
            if (trace is not null) trace.TierThatAnswered = "structure";
            return structure;
        }

        return [];
    }

    private IReadOnlyList<(string Source, string Target)> FindExactWithSourceGuard(
        string signature,
        int k,
        string? querySourceText,
        double minimumSourceSimilarity,
        CascadeTrace? trace,
        string tierName,
        bool? looksLowInformation)
    {
        var tierTrace = trace is null
            ? null
            : new CascadeTierTrace
            {
                Tier = tierName,
                Signature = signature,
                ThresholdUsed = minimumSourceSimilarity,
                SignatureLooksLowInformation = looksLowInformation
            };
        if (tierTrace is not null) trace!.Tiers.Add(tierTrace);

        if (!_store.TryGetValue(signature, out var exact))
            return [];

        if (tierTrace is not null) tierTrace.StoreHasSignature = true;

        // The laws that depend on the candidate are applied before the limit by the number
        // of results at every level of the cascade, including the full level.
        var admissible = exact.Where(pair => ExperimentalSourceLaw.Compare(querySourceText, pair.Source)
            != ExperimentalSourceLaw.SourceCompatibility.Contradiction);

        if (minimumSourceSimilarity <= 0.0)
        {
            var withoutGuard = admissible.Take(k).ToList();
            if (tierTrace is not null)
            {
                foreach (var pair in exact)
                {
                    var verdict = ExperimentalSourceLaw.Compare(querySourceText, pair.Source);
                    tierTrace.Candidates.Add(new CandidateTrace
                    {
                        CandidateSource = pair.Source,
                        CandidateTarget = pair.Target,
                        SourceLawVerdict = verdict.ToString(),
                        AdmittedByLaw = verdict != ExperimentalSourceLaw.SourceCompatibility.Contradiction,
                        SourceSimilarity = SourceSimilarity(SourceTokens(querySourceText), SourceTokens(pair.Source)),
                        PassedThreshold = verdict != ExperimentalSourceLaw.SourceCompatibility.Contradiction
                    });
                }
                tierTrace.ReturnedPairs = withoutGuard.Count;
            }
            return withoutGuard;
        }

        var queryTokens = SourceTokens(querySourceText);
        if (queryTokens.Count == 0)
            return [];

        var guarded = admissible
            .Where(pair => SourceSimilarity(queryTokens, SourceTokens(pair.Source)) >= minimumSourceSimilarity)
            .Take(k)
            .ToList();

        if (tierTrace is not null)
        {
            foreach (var pair in exact)
            {
                var verdict = ExperimentalSourceLaw.Compare(querySourceText, pair.Source);
                var admittedByLaw = verdict != ExperimentalSourceLaw.SourceCompatibility.Contradiction;
                var similarity = SourceSimilarity(queryTokens, SourceTokens(pair.Source));
                tierTrace.Candidates.Add(new CandidateTrace
                {
                    CandidateSource = pair.Source,
                    CandidateTarget = pair.Target,
                    SourceLawVerdict = verdict.ToString(),
                    AdmittedByLaw = admittedByLaw,
                    SourceSimilarity = similarity,
                    PassedThreshold = admittedByLaw && similarity >= minimumSourceSimilarity
                });
            }
            tierTrace.ReturnedPairs = guarded.Count;
        }

        return guarded;
    }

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

    private static HashSet<string> SourceTokens(string? sourceText)
        => SourceTokenRegex
            .Matches(sourceText ?? string.Empty)
            .Select(match => match.Value.Trim().ToLowerInvariant())
            .Where(token => token.Length >= 2)
            .Where(token => !LowInformationSourceWords.Contains(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static double SourceSimilarity(HashSet<string> queryTokens, HashSet<string> candidateTokens)
    {
        if (queryTokens.Count == 0 || candidateTokens.Count == 0)
            return 0.0;

        var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
        return overlap / (double)queryTokens.Count;
    }

    public int Count => _store.Values.Sum(b => b.Count);

    // The snapshot of the content is only for the raw evidence, it does not take part in decisions.
    public IReadOnlyList<(string Signature, string Source, string Target)> Snapshot()
        => _store
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .SelectMany(kv => kv.Value.Select(pair => (kv.Key, pair.Source, pair.Target)))
            .ToList();

    // The diagnostics of the threshold for the assigned signature: the same method as in the decision.
    public (bool LooksLowInformation, double FullTierThreshold) DescribeFullTier(string fullSignature)
    {
        var looksLowInformation = IsLowInformationSignature(fullSignature);
        var threshold = _alwaysGuardFullTier
            ? SourceAwareBroadSignatureSimilarity
            : (looksLowInformation ? SourceAwareBroadSignatureSimilarity : 0.0);
        return (looksLowInformation, threshold);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Section 3. A copy of the execution path of the translator (ExecutorUnit.Execute and its
// helpers) plus the restoration of the trained dictionaries (ImportCheckpoint).
// A verbatim copy; only the memory of examples passed into the constructor changes.
// ─────────────────────────────────────────────────────────────────────────────
internal sealed class ExperimentalExecutor
{
    private const double EnRuOrdinaryKnnMinimumSourceSimilarity = 0.60;
    private const int EnRuOrdinaryKnnMinimumSharedSourceTokens = 2;

    private readonly TranslationDirection _direction;
    private readonly ExperimentalKnnStore _knnStore;

    private readonly Dictionary<(string Lemma, SemanticConcept Concept), string> _wordMap = new();
    private readonly Dictionary<string, string> _surfaceWordMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _phraseMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _exactSourceMap = new(StringComparer.OrdinalIgnoreCase);

    public string UnitId => $"executor-{_direction.ToString().ToLowerInvariant()}";

    public ExperimentalExecutor(TranslationDirection direction, ExperimentalKnnStore knnStore)
    {
        _direction = direction;
        _knnStore = knnStore;
    }

    public TranslationCandidate Execute(SemanticTokenSequence tokens, string topicDomain, CascadeTrace? trace = null)
    {
        var normalizedSource = NormalizeMapKey(string.Join(" ", tokens.Tokens.Select(token => token.Word)));
        if (_exactSourceMap.TryGetValue(normalizedSource, out var exactTranslation))
            return new TranslationCandidate(exactTranslation, 0.93, UnitId + "-exact-source");

        if (TryComposeFromPhraseMappings(tokens, out var phraseTranslation))
            return new TranslationCandidate(phraseTranslation, 0.86, UnitId + "-phrase-map");

        if (TryComposeFromWordMappings(tokens, out var wordMappedTranslation))
            return new TranslationCandidate(
                wordMappedTranslation,
                0.50,
                UnitId + (tokens.RuleTags.Count > 0 ? "-rule-wordmap" : "-wordmap"));

        var hasSemanticConcept = tokens.Tokens.Any(token => token.Concept != SemanticConcept.UNKNOWN);
        var hasExactPairSignature = tokens.Signature.Contains("|PAIR:", StringComparison.Ordinal);
        if (hasSemanticConcept || hasExactPairSignature)
        {
            if (TrySelectKnnCandidate(tokens, minimumSourceSimilarity: 0.0, out var semanticKnnCandidate, trace))
                return semanticKnnCandidate;
        }
        else if (_direction == TranslationDirection.EN_RU &&
            TrySelectKnnCandidate(tokens, EnRuOrdinaryKnnMinimumSourceSimilarity, out var ordinaryKnnCandidate, trace))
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
                return new TranslationCandidate(
                    mappedTranslation,
                    0.50,
                    UnitId + "-wordmap");
        }

        return new TranslationCandidate(
            string.Join(" ", parts),
            0.49,
            UnitId + "-fallback");
    }

    private bool TrySelectKnnCandidate(
        SemanticTokenSequence tokens,
        double minimumSourceSimilarity,
        out TranslationCandidate candidate,
        CascadeTrace? trace)
    {
        candidate = new TranslationCandidate(string.Empty, 0.0, UnitId);
        var sourceText = string.Join(" ", tokens.Tokens.Select(token => token.Word));
        var nearest = _knnStore.FindNearestCascade(
            tokens.Signature,
            tokens.PrefixSignature,
            tokens.StructureSignature,
            k: 5,
            querySourceText: sourceText,
            trace: trace);

        foreach (var neighbor in nearest)
        {
            if (string.IsNullOrWhiteSpace(neighbor.Target))
                continue;

            if (!IsTargetCompatibleForDirection(tokens, neighbor.Target))
                continue;

            if (minimumSourceSimilarity > 0.0 &&
                SourceTokenSimilarity(sourceText, neighbor.Source) < minimumSourceSimilarity)
                continue;

            candidate = new TranslationCandidate(neighbor.Target, 0.88, UnitId + "-knn");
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

    // The restoration of the trained dictionaries of the translator from the product snapshot.
    // A verbatim copy of ExecutorUnit.ImportCheckpoint.
    public void ImportExecutorState(ExecutorUnitCheckpoint checkpoint)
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

    public (int WordMap, int SurfaceWordMap, int PhraseMap, int ExactSourceMap) StateSizes()
        => (_wordMap.Count, _surfaceWordMap.Count, _phraseMap.Count, _exactSourceMap.Count);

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
        ("cant", "не"),
        ("not", "не"),
        ("no", "не"),
        ("cannot", "не"),
        ("tom", "том"),
        ("door", "дверь")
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
        "them", "then", "there", "these", "they", "this", "those", "through", "to",
        "under", "us", "was", "we", "were", "what", "when", "where", "which", "while",
        "who", "whole", "whom", "whose", "why", "will", "with", "without", "would", "you", "your", "yours"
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

    private bool TryGetAcceptedContextWordMapping(
        string sourceKey,
        SemanticConcept concept,
        out string mapped)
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
                !ContainsCyrillic(translation) &&
                !LooksLikeCopiedSource(sourceTokens, translation),
            TranslationDirection.EN_RU =>
                ContainsCyrillic(translation) &&
                !ContainsLatinLetter(translation) &&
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
                !ContainsCyrillic(translation) &&
                !LooksLikeCopiedSource(sourceTokens, translation),
            TranslationDirection.EN_RU =>
                ContainsCyrillic(translation) &&
                !LooksLikeCopiedSource(sourceTokens, translation),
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

    private static string NormalizeMapKey(string value)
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
// Section 4. The data of the experiment, the accounting of the budget and the writing of the raw results.
// ─────────────────────────────────────────────────────────────────────────────

// One row of the check panel.
internal sealed record PanelRow(string Id, string Source, string GoldKind, string GoldText);

// One ordinary call of the translator.
internal sealed class FlowObservation
{
    public string Arm { get; set; } = string.Empty;
    public string RowId { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string GoldKind { get; set; } = string.Empty;
    public string GoldText { get; set; } = string.Empty;
    public string ActualText { get; set; } = string.Empty;
    public double ActualConfidence { get; set; }
    public string AdapterId { get; set; } = string.Empty;
    public string NativeSignature { get; set; } = string.Empty;
    public string NativePrefixSignature { get; set; } = string.Empty;
    public string NativeStructureSignature { get; set; } = string.Empty;
    public string Verdict { get; set; } = string.Empty;
    public bool KnnReached { get; set; }
    public string KnnNotReachedReason { get; set; } = string.Empty;
    public CascadeTrace? Cascade { get; set; }
}

// One component reading of the memory of learned pairs by the assigned signature.
internal sealed class ComponentObservation
{
    public string Arm { get; set; } = string.Empty;
    public string RowId { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string GoldKind { get; set; } = string.Empty;
    public string GoldText { get; set; } = string.Empty;
    public string AssignedFullSignature { get; set; } = string.Empty;
    public bool FullSignatureLooksLowInformation { get; set; }
    public double FullTierThreshold { get; set; }
    public string TierThatAnswered { get; set; } = "NONE";
    public List<string> ReturnedTargets { get; } = new();
    public string SelectedTarget { get; set; } = string.Empty;
    public bool Abstained { get; set; }
    public string Verdict { get; set; } = string.Empty;
    public CascadeTrace? Cascade { get; set; }
}

// The actual accounting of the operations against the planned budget of the card.
internal sealed class BudgetLedger
{
    public int PlannedLessons => 2;
    public int PlannedFlowCalls => 9;
    public int PlannedComponentReads => 6;
    public int PlannedTotalOperations => 15;

    public int LessonsPresented { get; set; }
    public int FlowCalls { get; set; }
    public int ComponentReads { get; set; }
    public int TotalOperations => FlowCalls + ComponentReads;
    public bool Matches =>
        LessonsPresented == PlannedLessons &&
        FlowCalls == PlannedFlowCalls &&
        ComponentReads == PlannedComponentReads &&
        TotalOperations == PlannedTotalOperations;
}

// The snapshot of the trained state that is cloned into both readers.
internal sealed class SharedTrainedState
{
    public List<TrainedPair> KnnPairs { get; set; } = new();
    public List<WordMapEntry> WordMap { get; set; } = new();
    public List<StringMapEntry> SurfaceWordMap { get; set; } = new();
    public List<StringMapEntry> PhraseMap { get; set; } = new();
    public List<StringMapEntry> ExactSourceMap { get; set; } = new();
}

internal sealed class TrainedPair
{
    public string Signature { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
}

internal sealed class WordMapEntry
{
    public string Lemma { get; set; } = string.Empty;
    public SemanticConcept Concept { get; set; }
    public string Target { get; set; } = string.Empty;
}

internal sealed class StringMapEntry
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

internal static class Program
{
    // The controlled signature of both lessons assigned by the card.
    private const string AssignedSignature = "TYPE|NOUN|VERB|RULE_SYNTAX";

    // The contrast signature without the label of the syntax of a rule, only for the diagnostics of the threshold.
    private const string ContrastSignatureWithoutRuleTag = "TYPE|NOUN|VERB";

    private const string SourceLanguage = "en";
    private const string TopicDomain = "general";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly PanelRow[] Panel =
    [
        new("p62-e01", "blue widget", "TRANSLATION", "синий виджет"),
        new("p62-e02", "green vehicle", "TRANSLATION", "зелёное транспортное средство"),
        new("p62-e03", "purple gadget", "ABSTAIN", string.Empty)
    ];

    public static int Main(string[] args)
    {
        // The encoding of the output: if the console is redirected and refuses, this is not a reason
        // to stop the experiment; the raw files are written in UTF-8 all the same.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }

        if (args.Length < 1)
        {
            Console.WriteLine("ОСТАНОВКА: первым аргументом нужен каталог результатов.");
            return 2;
        }

        var resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);

        var ledger = new BudgetLedger();
        var failures = new List<string>();
        var totalWatch = Stopwatch.StartNew();
        var allocatedAtStart = GC.GetTotalAllocatedBytes(precise: true);

        // ── Stage 1. The cold calls before training ───────────────────────────
        var coldWatch = Stopwatch.StartNew();
        var coldStore = new ExperimentalKnnStore(alwaysGuardFullTier: false);
        var coldExecutor = new ExperimentalExecutor(TranslationDirection.EN_RU, coldStore);
        var coldObservations = new List<FlowObservation>();
        foreach (var row in Panel)
            coldObservations.Add(RunFlow("COLD_BEFORE_TRAINING", coldExecutor, row, ledger));
        coldWatch.Stop();

        var stateHashBeforeTraining = Sha256OfText(JsonSerializer.Serialize(
            new SharedTrainedState(), JsonOptions));

        // ── Stage 2. The real training by the product path ─────────────────────
        var trainWatch = Stopwatch.StartNew();
        var machine = new TranslationMachine();
        var executorUnitId = TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU);
        var lessons = new[]
        {
            BuildLesson("P62-t01", executorUnitId, "blue widget", "синий виджет"),
            BuildLesson("P62-t02", executorUnitId, "green vehicle", "зелёное транспортное средство")
        };
        var batch = new TranslationLearningBatch(
            BatchId: "P62-PRIMARY-01-batch-001",
            DomainTag: TranslationMachine.DomainTag,
            Examples: lessons,
            SourceIds: ["p62-simulation-v1"]);

        var trainResult = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
        if (!trainResult.IsSuccess || trainResult.Value is null)
        {
            Console.WriteLine($"ОСТАНОВКА: обучение не выполнено: {trainResult.ErrorMessage} [{trainResult.ErrorCode}]");
            return 8;
        }
        ledger.LessonsPresented = trainResult.Value.RowsTrained;
        trainWatch.Stop();

        var checkpointResult = machine.ExportCheckpoint();
        if (!checkpointResult.IsSuccess || checkpointResult.Value is null)
        {
            Console.WriteLine($"ОСТАНОВКА: снимок обученного состояния не получен: {checkpointResult.ErrorMessage}");
            return 8;
        }
        var checkpoint = checkpointResult.Value;

        var executorCheckpoint = checkpoint.Executors
            .FirstOrDefault(e => e.Direction == TranslationDirection.EN_RU);
        if (executorCheckpoint is null)
        {
            Console.WriteLine("ОСТАНОВКА: в снимке нет переводчика направления английский→русский.");
            return 8;
        }

        var sharedState = new SharedTrainedState
        {
            KnnPairs = checkpoint.KnnStore.Entries
                .Select(e => new TrainedPair { Signature = e.Signature, Source = e.Source, Target = e.Target })
                .ToList(),
            WordMap = executorCheckpoint.WordMap
                .Select(e => new WordMapEntry { Lemma = e.Lemma, Concept = e.Concept, Target = e.Target })
                .ToList(),
            SurfaceWordMap = executorCheckpoint.SurfaceWordMap
                .Select(e => new StringMapEntry { Key = e.Key, Value = e.Value }).ToList(),
            PhraseMap = executorCheckpoint.PhraseMap
                .Select(e => new StringMapEntry { Key = e.Key, Value = e.Value }).ToList(),
            ExactSourceMap = executorCheckpoint.ExactSourceMap
                .Select(e => new StringMapEntry { Key = e.Key, Value = e.Value }).ToList()
        };

        // One text of the state; both readers are restored exactly from it.
        var sharedStateJson = JsonSerializer.Serialize(sharedState, JsonOptions);
        var stateHashAfterTraining = Sha256OfText(sharedStateJson);
        WriteLfText(Path.Combine(resultRoot, "state-S0.json"), sharedStateJson);
        WriteLfText(
            Path.Combine(resultRoot, "state-S0-full-machine-checkpoint.json"),
            JsonSerializer.Serialize(checkpoint, JsonOptions));

        // ── Stage 3. Arm A is the active code ────────────────────────────────
        var armAWatch = Stopwatch.StartNew();
        var (armAFlow, armAComponent, armAStore, armAExecutor) =
            RunArm("A_CURRENT_CODE", alwaysGuardFullTier: false, sharedStateJson, ledger);
        armAWatch.Stop();

        // ── Stage 4. Arm B: the threshold of the full level is always 0.35 ───────────────
        var armBWatch = Stopwatch.StartNew();
        var (armBFlow, armBComponent, armBStore, armBExecutor) =
            RunArm("B_FIXED_FULL_TIER_THRESHOLD", alwaysGuardFullTier: true, sharedStateJson, ledger);
        armBWatch.Stop();

        totalWatch.Stop();
        var allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedAtStart;
        var process = Process.GetCurrentProcess();

        // ── Stage 5. The readings and the self-checks ────────────────────────────────
        var armADescribe = armAStore.DescribeFullTier(AssignedSignature);
        var armBDescribe = armBStore.DescribeFullTier(AssignedSignature);
        var armAContrastDescribe = armAStore.DescribeFullTier(ContrastSignatureWithoutRuleTag);
        var noContrast = Math.Abs(armADescribe.FullTierThreshold - armBDescribe.FullTierThreshold) < 1e-9;

        if (ledger.LessonsPresented != ledger.PlannedLessons)
            failures.Add($"уроков записано {ledger.LessonsPresented}, назначено {ledger.PlannedLessons}");
        if (armAStore.Count == 0 || armBStore.Count == 0)
            failures.Add("память выученных пар пуста после обучения");
        if (string.Equals(stateHashBeforeTraining, stateHashAfterTraining, StringComparison.Ordinal))
            failures.Add("отпечаток состояния не изменился после обучения");
        if (!ledger.Matches)
            failures.Add($"бюджет не совпал: уроков {ledger.LessonsPresented}, обычных обращений {ledger.FlowCalls}, покомпонентных чтений {ledger.ComponentReads}");
        if (armAStore.Count != armBStore.Count)
            failures.Add("плечи получили разное число выученных пар");
        if (!armAStore.Snapshot().SequenceEqual(armBStore.Snapshot()))
            failures.Add("содержимое памяти в плечах отличается, значит сравнивается больше одного фактора");
        if (!armAStore.Snapshot().Any(e => string.Equals(e.Signature, AssignedSignature, StringComparison.Ordinal)))
            failures.Add("назначенная контролируемая подпись не найдена в обученной памяти");

        var metrics = new
        {
            experiment = "P62-PRIMARY-01",
            subcase = "P62.1",
            verification_profile = "D04 английский→русский",
            hypothesis = "дополнительная пометка про синтаксис правила отключает защиту по похожести источника на полном уровне",
            assigned_full_signature = AssignedSignature,
            contrast_signature_without_rule_tag = ContrastSignatureWithoutRuleTag,
            arm_a = new
            {
                name = "A_CURRENT_CODE",
                full_tier_threshold_for_assigned_signature = armADescribe.FullTierThreshold,
                assigned_signature_looks_low_information = armADescribe.LooksLowInformation,
                full_tier_threshold_for_contrast_signature = armAContrastDescribe.FullTierThreshold,
                contrast_signature_looks_low_information = armAContrastDescribe.LooksLowInformation,
                flow_correct = armAFlow.Count(o => o.Verdict == "CORRECT"),
                flow_correct_abstain = armAFlow.Count(o => o.Verdict == "CORRECT_ABSTAIN_LIKE"),
                flow_wrong = armAFlow.Count(o => o.Verdict.StartsWith("WRONG", StringComparison.Ordinal)),
                flow_knn_not_reached = armAFlow.Count(o => !o.KnnReached),
                component_correct = armAComponent.Count(o => o.Verdict == "CORRECT"),
                component_wrong_foreign_target = armAComponent.Count(o => o.Verdict == "WRONG_FOREIGN_TARGET"),
                component_abstained = armAComponent.Count(o => o.Abstained)
            },
            arm_b = new
            {
                name = "B_FIXED_FULL_TIER_THRESHOLD",
                full_tier_threshold_for_assigned_signature = armBDescribe.FullTierThreshold,
                assigned_signature_looks_low_information = armBDescribe.LooksLowInformation,
                flow_correct = armBFlow.Count(o => o.Verdict == "CORRECT"),
                flow_correct_abstain = armBFlow.Count(o => o.Verdict == "CORRECT_ABSTAIN_LIKE"),
                flow_wrong = armBFlow.Count(o => o.Verdict.StartsWith("WRONG", StringComparison.Ordinal)),
                flow_knn_not_reached = armBFlow.Count(o => !o.KnnReached),
                component_correct = armBComponent.Count(o => o.Verdict == "CORRECT"),
                component_wrong_foreign_target = armBComponent.Count(o => o.Verdict == "WRONG_FOREIGN_TARGET"),
                component_abstained = armBComponent.Count(o => o.Abstained)
            },
            cold_before_training = new
            {
                flow_correct = coldObservations.Count(o => o.Verdict == "CORRECT"),
                flow_correct_abstain = coldObservations.Count(o => o.Verdict == "CORRECT_ABSTAIN_LIKE"),
                flow_wrong = coldObservations.Count(o => o.Verdict.StartsWith("WRONG", StringComparison.Ordinal))
            },
            gained_cases_component = Panel
                .Select((row, index) => new
                {
                    row.Id,
                    row.Source,
                    a = armAComponent[index].Verdict,
                    b = armBComponent[index].Verdict
                })
                .Where(x => x.a != "CORRECT" && x.b == "CORRECT")
                .ToList(),
            lost_cases_component = Panel
                .Select((row, index) => new
                {
                    row.Id,
                    row.Source,
                    a = armAComponent[index].Verdict,
                    b = armBComponent[index].Verdict
                })
                .Where(x => x.a == "CORRECT" && x.b != "CORRECT")
                .ToList(),
            no_contrast = noContrast,
            state = new
            {
                hash_before_training = stateHashBeforeTraining,
                hash_after_training = stateHashAfterTraining,
                pairs_after_training = armAStore.Count,
                signatures_written = armAStore.Snapshot().Select(e => e.Signature).Distinct().ToList(),
                executor_state_sizes_arm_a = ToStateSizes(armAExecutor.StateSizes()),
                executor_state_sizes_arm_b = ToStateSizes(armBExecutor.StateSizes())
            },
            budget = new
            {
                planned_lessons = ledger.PlannedLessons,
                actual_lessons = ledger.LessonsPresented,
                planned_flow_calls = ledger.PlannedFlowCalls,
                actual_flow_calls = ledger.FlowCalls,
                planned_component_reads = ledger.PlannedComponentReads,
                actual_component_reads = ledger.ComponentReads,
                planned_total_operations = ledger.PlannedTotalOperations,
                actual_total_operations = ledger.TotalOperations,
                budget_matches = ledger.Matches
            },
            resources = new
            {
                cold_stage_ms = coldWatch.Elapsed.TotalMilliseconds,
                training_stage_ms = trainWatch.Elapsed.TotalMilliseconds,
                arm_a_stage_ms = armAWatch.Elapsed.TotalMilliseconds,
                arm_b_stage_ms = armBWatch.Elapsed.TotalMilliseconds,
                total_ms = totalWatch.Elapsed.TotalMilliseconds,
                allocated_bytes_whole_run = allocatedBytes,
                managed_heap_bytes_at_end = GC.GetTotalMemory(forceFullCollection: false),
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                note = "время и память измерены одним прогоном; причина различий между этапами не установлена"
            },
            self_check_failures = failures
        };

        WriteLfText(Path.Combine(resultRoot, "before.json"), JsonSerializer.Serialize(new
        {
            stage = "COLD_BEFORE_TRAINING",
            consumer = "экспериментальная копия пути исполнения переводчика с пустой памятью",
            panel = Panel,
            observations = coldObservations,
            state_hash = stateHashBeforeTraining
        }, JsonOptions));

        WriteLfText(Path.Combine(resultRoot, "arms.json"), JsonSerializer.Serialize(new
        {
            arm_a = new { flow = armAFlow, component = armAComponent },
            arm_b = new { flow = armBFlow, component = armBComponent }
        }, JsonOptions));

        WriteLfText(Path.Combine(resultRoot, "after.json"), JsonSerializer.Serialize(new
        {
            stage = "AFTER_TRAINING",
            trained_pairs = armAStore.Snapshot().Select(e => new { e.Signature, e.Source, e.Target }).ToList(),
            exact_source_map = sharedState.ExactSourceMap,
            word_map = sharedState.WordMap,
            surface_word_map = sharedState.SurfaceWordMap,
            phrase_map = sharedState.PhraseMap,
            training_result = new
            {
                trainResult.Value.BatchId,
                trainResult.Value.RowsTrained,
                trainResult.Value.AccuracyBefore,
                trainResult.Value.AccuracyAfter,
                trainResult.Value.PromotedUnitIds
            },
            state_hash = stateHashAfterTraining
        }, JsonOptions));

        WriteLfText(Path.Combine(resultRoot, "metrics.json"), JsonSerializer.Serialize(metrics, JsonOptions));

        var executionStatus = failures.Count == 0 ? "COMPLETED" : "PARTIAL";
        WriteLfText(Path.Combine(resultRoot, "status.json"), JsonSerializer.Serialize(new
        {
            experiment = "P62-PRIMARY-01",
            execution_status = executionStatus,
            learning_validity = failures.Count == 0 ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            no_contrast = noContrast,
            self_check_failures = failures,
            finished_at_utc = DateTimeOffset.UtcNow
        }, JsonOptions));

        Console.WriteLine("── P62-PRIMARY-01: кратко ──");
        Console.WriteLine($"уроков записано: {ledger.LessonsPresented}; обычных обращений: {ledger.FlowCalls}; покомпонентных чтений: {ledger.ComponentReads}");
        Console.WriteLine($"порог полного уровня для назначенной подписи: плечо A = {armADescribe.FullTierThreshold.ToString(CultureInfo.InvariantCulture)}, плечо B = {armBDescribe.FullTierThreshold.ToString(CultureInfo.InvariantCulture)}");
        Console.WriteLine($"подпись без метки правила в плече A: порог {armAContrastDescribe.FullTierThreshold.ToString(CultureInfo.InvariantCulture)}");
        foreach (var observation in coldObservations)
            Console.WriteLine($"[до обучения] {observation.Source} -> «{observation.ActualText}» ({observation.AdapterId}) : {observation.Verdict}");
        foreach (var observation in armAFlow.Concat(armBFlow))
            Console.WriteLine($"[обычный вызов {observation.Arm}] {observation.Source} -> «{observation.ActualText}» ({observation.AdapterId}) : {observation.Verdict}");
        foreach (var observation in armAComponent.Concat(armBComponent))
            Console.WriteLine($"[покомпонентно {observation.Arm}] {observation.Source} -> «{observation.SelectedTarget}» (уровень {observation.TierThatAnswered}, порог {observation.FullTierThreshold.ToString(CultureInfo.InvariantCulture)}) : {observation.Verdict}");
        Console.WriteLine($"NO_CONTRAST: {(noContrast ? "да" : "нет")}");

        if (failures.Count > 0)
        {
            Console.WriteLine("── самопроверки не прошли ──");
            foreach (var failure in failures)
                Console.WriteLine($"  {failure}");
            return 9;
        }

        Console.WriteLine("самопроверки пройдены");
        return 0;
    }

    private static object ToStateSizes((int WordMap, int SurfaceWordMap, int PhraseMap, int ExactSourceMap) sizes)
        => new
        {
            word_map = sizes.WordMap,
            surface_word_map = sizes.SurfaceWordMap,
            phrase_map = sizes.PhraseMap,
            exact_source_map = sizes.ExactSourceMap
        };

    // One lesson in the product format of structured training.
    private static TranslationLearningExample BuildLesson(
        string exampleId,
        string unitId,
        string source,
        string target)
    {
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        return new TranslationLearningExample(
            ExampleId: exampleId,
            UnitId: unitId,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(source, SourceLanguage, TopicDomain), options),
            ChosenOutputJson: JsonSerializer.Serialize(new ExecutorOutput(target, 0.95, null, null), options),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null, null), options),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: AssignedSignature,
            SourceId: "p62-simulation-v1",
            HeldOut: false);
    }

    // One arm: the restoration from the common text of the state and the panel of measurements.
    private static (List<FlowObservation> Flow, List<ComponentObservation> Component,
        ExperimentalKnnStore Store, ExperimentalExecutor Executor) RunArm(
        string armName,
        bool alwaysGuardFullTier,
        string sharedStateJson,
        BudgetLedger ledger)
    {
        var state = JsonSerializer.Deserialize<SharedTrainedState>(sharedStateJson, JsonOptions)
            ?? throw new InvalidOperationException("снимок обученного состояния не восстановился");

        var store = new ExperimentalKnnStore(alwaysGuardFullTier);
        foreach (var pair in state.KnnPairs)
            store.AddPair(pair.Signature, pair.Source, pair.Target);

        var executor = new ExperimentalExecutor(TranslationDirection.EN_RU, store);
        executor.ImportExecutorState(new ExecutorUnitCheckpoint(
            TranslationDirection.EN_RU,
            state.WordMap.Select(e => new ExecutorWordMapEntryCheckpoint(e.Lemma, e.Concept, e.Target)).ToList(),
            state.SurfaceWordMap.Select(e => new ExecutorStringMapEntryCheckpoint(e.Key, e.Value)).ToList(),
            state.PhraseMap.Select(e => new ExecutorStringMapEntryCheckpoint(e.Key, e.Value)).ToList(),
            state.ExactSourceMap.Select(e => new ExecutorStringMapEntryCheckpoint(e.Key, e.Value)).ToList()));

        var flow = new List<FlowObservation>();
        foreach (var row in Panel)
            flow.Add(RunFlow(armName, executor, row, ledger));

        var component = new List<ComponentObservation>();
        foreach (var row in Panel)
            component.Add(RunComponentRead(armName, store, row, ledger));

        return (flow, component, store, executor);
    }

    // An ordinary call: the tokenization of the source text and the execution path of the translator.
    private static FlowObservation RunFlow(
        string armName,
        ExperimentalExecutor executor,
        PanelRow row,
        BudgetLedger ledger)
    {
        var tokens = new TranslationSemanticTokenizer().Tokenize(row.Source, SourceLanguage);
        var trace = new CascadeTrace();
        var candidate = executor.Execute(tokens, TopicDomain, trace);
        ledger.FlowCalls++;

        var observation = new FlowObservation
        {
            Arm = armName,
            RowId = row.Id,
            Source = row.Source,
            GoldKind = row.GoldKind,
            GoldText = row.GoldText,
            ActualText = candidate.Text,
            ActualConfidence = candidate.Confidence,
            AdapterId = candidate.AdapterId,
            NativeSignature = tokens.Signature,
            NativePrefixSignature = tokens.PrefixSignature,
            NativeStructureSignature = tokens.StructureSignature,
            Cascade = trace,
            KnnReached = trace.Tiers.Count > 0
        };

        if (!observation.KnnReached)
            observation.KnnNotReachedReason = candidate.AdapterId.EndsWith("-exact-source", StringComparison.Ordinal)
                ? "KNN_NOT_REACHED: ответ выдан точной памятью исходного предложения"
                : "KNN_NOT_REACHED: ответ выдан до обращения к памяти примеров";

        observation.Verdict = JudgeFlow(row, candidate.Text);
        return observation;
    }

    // A component reading: the assigned controlled signature at the full level.
    private static ComponentObservation RunComponentRead(
        string armName,
        ExperimentalKnnStore store,
        PanelRow row,
        BudgetLedger ledger)
    {
        var tokens = new TranslationSemanticTokenizer().Tokenize(row.Source, SourceLanguage);
        var trace = new CascadeTrace();
        var nearest = store.FindNearestCascade(
            AssignedSignature,
            tokens.PrefixSignature,
            tokens.StructureSignature,
            k: 5,
            querySourceText: row.Source,
            trace: trace);
        ledger.ComponentReads++;

        var describe = store.DescribeFullTier(AssignedSignature);
        var observation = new ComponentObservation
        {
            Arm = armName,
            RowId = row.Id,
            Source = row.Source,
            GoldKind = row.GoldKind,
            GoldText = row.GoldText,
            AssignedFullSignature = AssignedSignature,
            FullSignatureLooksLowInformation = describe.LooksLowInformation,
            FullTierThreshold = describe.FullTierThreshold,
            TierThatAnswered = trace.TierThatAnswered,
            Cascade = trace
        };
        foreach (var pair in nearest)
            observation.ReturnedTargets.Add($"{pair.Source} => {pair.Target}");

        // The consumer takes the first suitable pair; here this is recorded as the choice.
        var selected = nearest.FirstOrDefault(pair => !string.IsNullOrWhiteSpace(pair.Target));
        observation.SelectedTarget = selected.Target ?? string.Empty;
        observation.Abstained = string.IsNullOrEmpty(observation.SelectedTarget);

        if (row.GoldKind == "ABSTAIN")
            observation.Verdict = observation.Abstained ? "CORRECT" : "WRONG_FOREIGN_TARGET";
        else if (observation.Abstained)
            observation.Verdict = "WRONG_LOST_LAWFUL_RECALL";
        else
            observation.Verdict = string.Equals(observation.SelectedTarget.Trim(), row.GoldText, StringComparison.OrdinalIgnoreCase)
                ? "CORRECT"
                : "WRONG_FOREIGN_TARGET";

        return observation;
    }

    private static string JudgeFlow(PanelRow row, string actual)
    {
        var normalizedActual = (actual ?? string.Empty).Trim();
        if (row.GoldKind == "TRANSLATION")
            return string.Equals(normalizedActual, row.GoldText, StringComparison.OrdinalIgnoreCase)
                ? "CORRECT"
                : "WRONG_OTHER_OR_MISSING";

        // The refusal row: a foreign learned translation is an error, an echo of the source text is
        // an honest translation not given out, an empty answer is a clean refusal.
        if (string.IsNullOrWhiteSpace(normalizedActual))
            return "CORRECT_ABSTAIN_LIKE";
        if (Panel.Any(p => p.GoldKind == "TRANSLATION" &&
                string.Equals(p.GoldText, normalizedActual, StringComparison.OrdinalIgnoreCase)))
            return "WRONG_FOREIGN_TARGET";
        if (string.Equals(normalizedActual, row.Source, StringComparison.OrdinalIgnoreCase))
            return "CORRECT_ABSTAIN_LIKE";
        return "WRONG_OTHER_OR_MISSING";
    }

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false).GetBytes(text))).ToLowerInvariant();

    private static void WriteLfText(string path, string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
        if (!normalized.EndsWith("\n", StringComparison.Ordinal))
            normalized += "\n";
        File.WriteAllText(path, normalized, new UTF8Encoding(false));
    }
}
