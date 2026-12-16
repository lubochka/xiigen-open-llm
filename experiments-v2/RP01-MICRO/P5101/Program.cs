// The workflow of experiment P51-PRIMARY-01, subcase P51.1.
//
// The human meaning of the experiment. The translator remembers exact pairs "source string →
// translation". Now the address of this memory is only the source string itself. Therefore the word
// bank, which has the financial meaning «банк» (a bank) and the river meaning «берег» (a shore),
// takes one cell: the second lesson erases the first. The experiment checks whether
// the memory will tell the meanings apart if the topic of the request is added to the address of the cell.
//
// Arm A is the product mechanism without a single edit: the real translation machine
// (TranslationMachine), the real trainer (TrainStructuredBatchAsync), the real
// ordinary consumer (GetOrchestratorAsync → RunAsync).
// Arm B is a narrow copy of the executor (ExecutorUnit) inside this host in which
// exactly one factor is changed: the key of the exact memory. The copy is switched into the real
// routing flow (TranslationRoutingFlow) next to the real parser of words and
// the real verifier of quality.
// The control that the copy is faithful is the same copy with the factor switched off; its answers must
// match the answers of the product arm A, otherwise the A/B difference cannot be attributed
// to one factor.
//
// The product files are not changed by this process; it only calls them.

namespace P5101Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// ── The description of the data of the experiment ────────────────────────────────────────────────────

// Lesson is one lesson: the source string, its topic and the right translation.
internal sealed record Lesson(string ExampleId, string Source, string Topic, string Target);

// PanelRow is one row of the exam: the request, the topic and the expected answer.
// Target = null means that the right behaviour is an honest refusal.
internal sealed record PanelRow(string RowId, string Source, string Topic, string? Gold, string Kind);

// AnswerRecord is the actual answer of the ordinary consumer to one row of the panel.
internal sealed record AnswerRecord(
    string RowId,
    string Source,
    string Topic,
    string? Gold,
    string Text,
    string AdapterId,
    double Confidence,
    string Verdict,
    string AnswerKind);

// ProbeRecord is an actual reading of the exact component of the memory by one row of the panel.
internal sealed record ProbeRecord(
    string RowId,
    string Topic,
    string NormalizedSource,
    string Key,
    string Outcome,
    string? Value);

// ── A narrow copy of the product executor with one changed factor ─────────
//
// The source of the copy: 27.TranslationDomain/TranslationTrainedUnits.cs, the class ExecutorUnit.
// Copied verbatim except for three places marked "THE A/B FACTOR":
//   1) building the key of the exact memory when a lesson is written;
//   2) building the key of the exact memory when reading in Execute;
//   3) an explicit refusal "no match by the topic" on the exact path (only in arm B).
// All other paths (phrases, words, nearest neighbours, the word order, the admission of a target
// by the direction) are left without changes.
internal sealed class ExperimentalExecutorUnit : ITranslationUnitTrainer
{
    private const double EnRuOrdinaryKnnMinimumSourceSimilarity = 0.60;
    private const int EnRuOrdinaryKnnMinimumSharedSourceTokens = 2;

    private readonly TranslationDirection _direction;
    private readonly TranslationKnnStore _knnStore;

    // THE A/B FACTOR: it includes the topic in the address of the exact memory.
    private readonly bool _topicKeyedExactMap;

    private readonly Dictionary<(string Lemma, SemanticConcept Concept), string> _wordMap = new();
    private readonly Dictionary<string, string> _surfaceWordMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _phraseMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _exactSourceMap = new(StringComparer.OrdinalIgnoreCase);

    // The set of the normalized sources that the memory saw at all.
    // It is read only in arm B to tell "there is no such string at all"
    // from "there is the string but under another topic".
    private readonly HashSet<string> _knownNormalizedSources = new(StringComparer.OrdinalIgnoreCase);

    // The counters of the training: how many writes into the exact memory were actually made.
    public int ExactWritesPerformed { get; private set; }
    public int ExactNoTopicMatchObserved { get; private set; }
    public string LastExactOutcome { get; private set; } = "NOT_CALLED";
    public string LastNormalizedSource { get; private set; } = "";

    public string UnitId => $"executor-{_direction.ToString().ToLowerInvariant()}";

    public ExperimentalExecutorUnit(
        TranslationDirection direction,
        TranslationKnnStore knnStore,
        bool topicKeyedExactMap)
    {
        _direction = direction;
        _knnStore = knnStore;
        _topicKeyedExactMap = topicKeyedExactMap;
    }

    // THE A/B FACTOR. In arm A the address of a cell is only the normalized source.
    // In arm B the address is a pair (the normalized topic, the normalized source).
    private string BuildExactKey(string topicDomain, string normalizedSource)
        => _topicKeyedExactMap
            ? NormalizeTopicKey(topicDomain) + "\u0001" + normalizedSource
            : normalizedSource;

    private static string NormalizeTopicKey(string topicDomain)
        => string.IsNullOrWhiteSpace(topicDomain)
            ? "general"
            : topicDomain.Trim().ToLowerInvariant();

    public TranslationCandidate Execute(SemanticTokenSequence tokens, string topicDomain)
    {
        var normalizedSource = NormalizeMapKey(string.Join(" ", tokens.Tokens.Select(token => token.Word)));
        LastNormalizedSource = normalizedSource;
        LastExactOutcome = "NO_RECORD";

        // THE A/B FACTOR: the reading of the exact memory by the assembled address.
        if (_exactSourceMap.TryGetValue(BuildExactKey(topicDomain, normalizedSource), out var exactTranslation))
        {
            LastExactOutcome = "HIT";
            return new TranslationCandidate(exactTranslation, 0.93, UnitId + "-exact-source");
        }

        // THE A/B FACTOR, only arm B: the string is known to the memory but not under this topic.
        // The exact path refuses to answer and does not choose an arbitrary value.
        // The other paths below are executed without changes; their outcome is recorded
        // separately as the fallback path of the ordinary flow.
        if (_topicKeyedExactMap && _knownNormalizedSources.Contains(normalizedSource))
        {
            LastExactOutcome = "NO_TOPIC_MATCH";
            ExactNoTopicMatchObserved++;
        }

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

    public void TrainOnExample(TranslationLearningExample example)
    {
        if (example.HeldOut) return;

        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var input = JsonSerializer.Deserialize<ExecutorInput>(example.InputJson, opts);
        var chosen = JsonSerializer.Deserialize<ExecutorOutput>(example.ChosenOutputJson, opts);
        if (input is null || chosen is null) return;

        var normalizedSource = NormalizeMapKey(input.SourceText);
        if (!string.IsNullOrWhiteSpace(normalizedSource) && !string.IsNullOrWhiteSpace(chosen.Text))
        {
            // THE A/B FACTOR: the writing of a lesson by the assembled address.
            _exactSourceMap[BuildExactKey(input.TopicDomain, normalizedSource)] = chosen.Text;
            _knownNormalizedSources.Add(normalizedSource);
            ExactWritesPerformed++;
        }

        _knnStore.AddPair(example.SemanticSignature, input.SourceText, chosen.Text);

        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(input.SourceText, input.SourceLang);
        _knnStore.AddPair(sourceTokens.PrefixSignature, input.SourceText, chosen.Text);
        _knnStore.AddPair(sourceTokens.StructureSignature, input.SourceText, chosen.Text);

        if (chosen.WordMappings is not null)
        {
            foreach (var m in chosen.WordMappings)
            {
                AddWordMapping(m.SourceWord, m.Concept, m.TargetWord);

                var wordAlt = DeriveGenderAlternateForm(NormalizeMapKey(m.SourceWord));
                if (wordAlt is not null)
                    AddWordMapping(wordAlt, m.Concept, m.TargetWord);

                var matchingTokens = sourceTokens.Tokens.Where(token =>
                    token.Concept == m.Concept &&
                    string.Equals(NormalizeMapKey(token.Word), NormalizeMapKey(m.SourceWord), StringComparison.OrdinalIgnoreCase));
                foreach (var token in matchingTokens)
                {
                    AddWordMapping(token.Lemma, m.Concept, m.TargetWord);
                    var lemmaAlt = DeriveGenderAlternateForm(NormalizeMapKey(token.Lemma));
                    if (lemmaAlt is not null)
                        AddWordMapping(lemmaAlt, m.Concept, m.TargetWord);
                }
            }
        }

        if (chosen.PhraseMappings is not null)
            foreach (var phrase in chosen.PhraseMappings)
                AddPhraseMapping(phrase.SourcePhrase, phrase.TargetPhrase);
    }

    public double MeasureAccuracy(IReadOnlyList<TranslationLearningExample> heldOut) => 0.0;

    // ── Service windows into the state (reading, they do not change the behaviour) ─────────────

    // ProbeExact is a direct reading of the exact component of the memory by the same scheme of the address
    // as Execute. It is used as "a reading of the exact component" by the budget.
    public ProbeRecord ProbeExact(string rowId, SemanticTokenSequence tokens, string topicDomain)
    {
        var normalizedSource = NormalizeMapKey(string.Join(" ", tokens.Tokens.Select(token => token.Word)));
        var key = BuildExactKey(topicDomain, normalizedSource);
        if (_exactSourceMap.TryGetValue(key, out var hit))
            return new ProbeRecord(rowId, topicDomain, normalizedSource, key, "HIT", hit);
        if (_topicKeyedExactMap && _knownNormalizedSources.Contains(normalizedSource))
            return new ProbeRecord(rowId, topicDomain, normalizedSource, key, "NO_TOPIC_MATCH", null);
        return new ProbeRecord(rowId, topicDomain, normalizedSource, key, "NO_RECORD", null);
    }

    public IReadOnlyList<KeyValuePair<string, string>> ExactSourceMapSnapshot()
        => _exactSourceMap
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public int WordMapCount => _wordMap.Count;
    public int SurfaceWordMapCount => _surfaceWordMap.Count;
    public int PhraseMapCount => _phraseMap.Count;
    public int ExactSourceMapCount => _exactSourceMap.Count;

    // ── Verbatim copied inner parts of the product ExecutorUnit ────

    private bool TrySelectKnnCandidate(
        SemanticTokenSequence tokens,
        double minimumSourceSimilarity,
        out TranslationCandidate candidate)
    {
        candidate = new TranslationCandidate(string.Empty, 0.0, UnitId);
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

    private void AddWordMapping(string sourceWord, SemanticConcept concept, string targetWord)
    {
        var key = NormalizeMapKey(sourceWord);
        if (!string.IsNullOrWhiteSpace(key) &&
            !string.IsNullOrWhiteSpace(targetWord) &&
            ShouldAcceptStandaloneWordMapping(key, targetWord))
        {
            _wordMap[(key, concept)] = targetWord;
            _surfaceWordMap[key] = targetWord;
        }
    }

    private void AddPhraseMapping(string sourcePhrase, string targetPhrase)
    {
        var key = NormalizeMapKey(sourcePhrase);
        if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(targetPhrase))
            _phraseMap[key] = targetPhrase.Trim();
    }

    private static string? DeriveGenderAlternateForm(string normalizedWord)
    {
        if (string.IsNullOrWhiteSpace(normalizedWord) || normalizedWord.Length < 3)
            return null;

        if (!normalizedWord.Any(ch => ch > 'z'))
            return null;

        if (normalizedWord.EndsWith("ла", StringComparison.Ordinal) && normalizedWord.Length > 3)
            return normalizedWord[..^1];

        if (normalizedWord.EndsWith("л", StringComparison.Ordinal) &&
            !normalizedWord.EndsWith("ла", StringComparison.Ordinal) &&
            normalizedWord.Length > 2)
            return normalizedWord + "а";

        return null;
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

// ── A narrow copy of the product direction adapter ───────────────────────
//
// The source: 27.TranslationDomain/TranslationDirectionAdapters.cs,
// the class TrainedTranslationAdapter. Copied verbatim; only the type
// of the executor is changed so that the experimental copy can be put into the flow.
internal sealed class ExperimentalTrainedAdapter : ITranslationDirectionAdapter
{
    private readonly SemanticTokenizerUnit _semanticTokenizer;
    private readonly ExperimentalExecutorUnit _executor;
    private readonly QualityVerifierUnit _verifier;
    private readonly BootstrapTranslationAdapter _fallback;

    public TranslationDirection Direction { get; }

    public string AdapterId => $"trained-{Direction.ToString().ToLowerInvariant()}";

    public ExperimentalTrainedAdapter(
        TranslationDirection direction,
        SemanticTokenizerUnit semanticTokenizer,
        ExperimentalExecutorUnit executor,
        QualityVerifierUnit verifier)
    {
        Direction = direction;
        _semanticTokenizer = semanticTokenizer;
        _executor = executor;
        _verifier = verifier;
        _fallback = new BootstrapTranslationAdapter(direction);
    }

    public Task<OperationResult<TranslationRoutingResult>> TranslateAsync(
        TranslationRoutingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<TranslationRoutingResult>.Fail("Translation cancelled.", "CANCELLED"));

        var tokens = _semanticTokenizer.Tokenize(request.InputText, request.SourceLanguage);
        var candidate = _executor.Execute(tokens, request.TopicDomain);
        var verification = _verifier.Verify(candidate.Text, tokens);

        var phraseMapCandidate = candidate.AdapterId.EndsWith("-phrase-map", StringComparison.Ordinal);
        if (candidate.Confidence >= 0.5 && (verification.Pass || (phraseMapCandidate && candidate.Confidence >= 0.85)))
        {
            var result = new TranslationRoutingResult(
                Direction,
                candidate.Text,
                Math.Min(0.99, Math.Max(candidate.Confidence, verification.Score)),
                candidate.AdapterId);
            return Task.FromResult(OperationResult<TranslationRoutingResult>.Ok(result));
        }

        return _fallback.TranslateAsync(request, cancellationToken);
    }
}

// ── An arm of the experiment on the experimental copy ───────────────────────────────────
internal sealed class CopyArm
{
    public string Name { get; }
    public bool TopicKeyed { get; }
    public ExperimentalExecutorUnit Executor { get; }
    public TranslationKnnStore KnnStore { get; }
    public SemanticTokenizerUnit Tokenizer { get; }
    public QualityVerifierUnit Verifier { get; }
    public TranslationRoutingFlow Flow { get; }
    public int TrainerInvocations { get; private set; }

    public CopyArm(string name, bool topicKeyed)
    {
        Name = name;
        TopicKeyed = topicKeyed;
        KnnStore = new TranslationKnnStore();
        Tokenizer = new SemanticTokenizerUnit();
        Verifier = new QualityVerifierUnit();
        Executor = new ExperimentalExecutorUnit(TranslationDirection.EN_RU, KnnStore, topicKeyed);

        var adapters = new Dictionary<TranslationDirection, ITranslationDirectionAdapter>
        {
            [TranslationDirection.EN_RU] = new ExperimentalTrainedAdapter(
                TranslationDirection.EN_RU, Tokenizer, Executor, Verifier)
        };
        Flow = new TranslationRoutingFlow(adapters);
    }

    // Train repeats the distribution of the lessons the same way as the product
    // TranslationMachine.TrainStructuredBatchAsync: by UnitId, skipping the postponed rows.
    public void Train(TranslationLearningBatch batch)
    {
        foreach (var example in batch.Examples.Where(example => !example.HeldOut))
        {
            if (!string.Equals(example.UnitId, Executor.UnitId, StringComparison.Ordinal))
                continue;
            Executor.TrainOnExample(example);
            TrainerInvocations++;
        }
    }

    // Ask is the ordinary consumer: the same call of the flow that
    // InlineTranslationOrchestrator makes inside TranslationMachine.
    public (string Text, string AdapterId, double Confidence) Ask(string source, string topic)
    {
        var request = new LogicalFlowRequest<TranslationRoutingRequest>(
            RunId: $"p5101-{Name}-{Guid.NewGuid():N}",
            FlowId: TranslationRoutingFlow.FlowId,
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            Input: new TranslationRoutingRequest("en", "ru", topic, source),
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = topic
            });

        var result = Flow.ExecuteAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
            return ($"[FLOW_ERROR:{result.ErrorCode}] {result.ErrorMessage}", "flow-error", 0.0);

        return (result.Value!.FinalHumanResult,
                result.Value.Metrics.TryGetValue("adapter_id", out var id) ? id : "unknown",
                double.Parse(result.Value.Metrics["confidence"], CultureInfo.InvariantCulture));
    }
}

internal static class Program
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions Compact = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The lessons of the experiment: three rows in the assigned order.
    private static readonly Lesson[] BaseLessons =
    [
        new("P51-t01", "bank", "finance", "банк"),
        new("P51-t02", "bank", "river",   "берег"),
        new("P51-t03", "file", "general", "файл")
    ];

    // Permuted lessons for the check of sensitivity: the labels of the topics are swapped.
    private static readonly Lesson[] MutatedLessons =
    [
        new("P51-m01", "bank", "finance", "берег"),
        new("P51-m02", "bank", "river",   "банк"),
        new("P51-m03", "file", "general", "файл")
    ];

    // The examination panel: the same three rows plus an unknown topic with an expected refusal.
    private static readonly PanelRow[] Panel =
    [
        new("E1", "bank", "finance", "банк",  "train_row"),
        new("E2", "bank", "river",   "берег", "train_row"),
        new("E3", "file", "general", "файл",  "train_row"),
        new("E4", "bank", "unknown", null,    "abstain_row")
    ];

    private static int _ordinaryCalls;
    private static int _componentReads;
    private static int _lessonPresentations;
    private static int _extraOrdinaryCalls;
    private static int _extraComponentReads;
    private static int _extraLessonPresentations;
    private static bool _countingExtra;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length < 1)
        {
            Console.Error.WriteLine("нужен путь к каталогу результатов первым доводом");
            return 2;
        }

        var resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);
        var problems = new List<string>();
        var stopwatchTotal = Stopwatch.StartNew();

        try
        {
            return Run(resultRoot, problems, stopwatchTotal);
        }
        catch (Exception ex)
        {
            var failure = new
            {
                stage = "unhandled",
                error = ex.ToString()
            };
            File.WriteAllText(Path.Combine(resultRoot, "status.json"), Serialize(failure), Utf8NoBom);
            Console.Error.WriteLine(ex);
            return 8;
        }
    }

    private static int Run(string resultRoot, List<string> problems, Stopwatch stopwatchTotal)
    {
        // ── Stage 0. The training data ──────────────────────────────────────────
        var tokenizerForFixtures = new TranslationSemanticTokenizer();
        var baseBatch = BuildBatch("p51-base", BaseLessons, tokenizerForFixtures);
        var mutatedBatch = BuildBatch("p51-mutated", MutatedLessons, tokenizerForFixtures);

        // The parse of the panel by the real parser: it is needed to read the exact component
        // by exactly the same address that Execute assembles.
        var panelTokens = Panel.ToDictionary(
            row => row.RowId,
            row => tokenizerForFixtures.Tokenize(row.Source, "en"));

        var tokenizationFacts = Panel.Select(row =>
        {
            var seq = panelTokens[row.RowId];
            return new
            {
                row_id = row.RowId,
                source = row.Source,
                tokens = seq.Tokens.Select(t => new { word = t.Word, lemma = t.Lemma, pos = t.Pos.ToString(), concept = t.Concept.ToString() }).ToArray(),
                pattern = seq.Pattern.ToString(),
                signature = seq.Signature,
                prefix_signature = seq.PrefixSignature,
                structure_signature = seq.StructureSignature,
                rule_tags = seq.RuleTags.ToArray(),
                joined_words = string.Join(" ", seq.Tokens.Select(t => t.Word))
            };
        }).ToArray();

        // ── Stage 1. The cold state and the cold answers ─────────────────────
        var coldMachine = new TranslationMachine();
        var coldAnswers = new List<AnswerRecord>();
        foreach (var row in Panel)
            coldAnswers.Add(AskNative(coldMachine, row, countAsOrdinary: true));

        var coldExactMap = ReadNativeExactMap(coldMachine);
        var coldCopyA = new CopyArm("A_copy", topicKeyed: false);
        var coldCopyB = new CopyArm("B_copy", topicKeyed: true);

        var before = new
        {
            stage = "before",
            description = "состояние до обучения: обученной единицы точной памяти нет",
            native_exact_map_entries = coldExactMap.Count,
            native_exact_map = coldExactMap,
            native_has_trained_unit = coldExactMap.Count > 0 ? "YES" : "NO_TRAINED_UNIT",
            copy_a_state = DumpCopyState(coldCopyA),
            copy_b_state = DumpCopyState(coldCopyB),
            copy_a_fingerprint = Fingerprint(DumpCopyState(coldCopyA)),
            copy_b_fingerprint = Fingerprint(DumpCopyState(coldCopyB)),
            cold_answers = coldAnswers,
            tokenization = tokenizationFacts
        };
        File.WriteAllText(Path.Combine(resultRoot, "before.json"), Serialize(before), Utf8NoBom);

        // ── Stage 2. Arm A: the product mechanism without changes ──────────────
        var armAMachine = new TranslationMachine();
        var allocBeforeA = GC.GetAllocatedBytesForCurrentThread();
        var swA = Stopwatch.StartNew();
        var trainA = armAMachine.TrainStructuredBatchAsync(baseBatch).GetAwaiter().GetResult();
        swA.Stop();
        var allocAfterA = GC.GetAllocatedBytesForCurrentThread();
        _lessonPresentations += BaseLessons.Length;
        if (!trainA.IsSuccess)
            problems.Add($"плечо A: обучение не прошло: {trainA.ErrorCode} {trainA.ErrorMessage}");

        var armAExactMap = ReadNativeExactMap(armAMachine);
        var armAProbes = Panel.Select(row => ProbeNative(armAExactMap, row, panelTokens[row.RowId])).ToList();
        var armAAnswers = Panel.Select(row => AskNative(armAMachine, row, countAsOrdinary: true)).ToList();
        var armATrainControls = BaseLessons
            .Select(lesson => AskNative(armAMachine,
                new PanelRow("C-" + lesson.ExampleId, lesson.Source, lesson.Topic, lesson.Target, "train_control"),
                countAsOrdinary: true))
            .ToList();
        var retainedAfterA = GC.GetTotalMemory(forceFullCollection: true);

        // ── Stage 3. Arm B: the copy with the topic in the address of the exact memory ────────────
        var armB = new CopyArm("B", topicKeyed: true);
        var allocBeforeB = GC.GetAllocatedBytesForCurrentThread();
        var swB = Stopwatch.StartNew();
        armB.Train(baseBatch);
        swB.Stop();
        var allocAfterB = GC.GetAllocatedBytesForCurrentThread();
        _lessonPresentations += BaseLessons.Length;

        var armBProbes = Panel.Select(row => CountProbe(armB.Executor.ProbeExact(row.RowId, panelTokens[row.RowId], row.Topic))).ToList();
        var armBAnswers = Panel.Select(row => AskCopy(armB, row, countAsOrdinary: true)).ToList();
        var armBTrainControls = BaseLessons
            .Select(lesson => AskCopy(armB,
                new PanelRow("C-" + lesson.ExampleId, lesson.Source, lesson.Topic, lesson.Target, "train_control"),
                countAsOrdinary: true))
            .ToList();
        var retainedAfterB = GC.GetTotalMemory(forceFullCollection: true);

        // ── Stage 4 (above the budget). The control that the copy is faithful ──────────────────
        // The same copy with the factor switched off must repeat the product arm A.
        _countingExtra = true;
        var armACopy = new CopyArm("A_copy", topicKeyed: false);
        var coldCopyAnswers = Panel.Select(row => AskCopy(armACopy, row, countAsOrdinary: true)).ToList();
        armACopy.Train(baseBatch);
        _extraLessonPresentations += BaseLessons.Length;
        var armACopyProbes = Panel.Select(row => CountProbe(armACopy.Executor.ProbeExact(row.RowId, panelTokens[row.RowId], row.Topic))).ToList();
        var armACopyAnswers = Panel.Select(row => AskCopy(armACopy, row, countAsOrdinary: true)).ToList();

        var copyFidelityMismatches = new List<string>();
        for (var i = 0; i < Panel.Length; i++)
        {
            if (!string.Equals(armAAnswers[i].Text, armACopyAnswers[i].Text, StringComparison.Ordinal))
                copyFidelityMismatches.Add(
                    $"{Panel[i].RowId}: продукт='{armAAnswers[i].Text}' копия='{armACopyAnswers[i].Text}'");
            if (!string.Equals(armAAnswers[i].AdapterId, armACopyAnswers[i].AdapterId, StringComparison.Ordinal))
                copyFidelityMismatches.Add(
                    $"{Panel[i].RowId}: путь ответа продукт='{armAAnswers[i].AdapterId}' копия='{armACopyAnswers[i].AdapterId}'");
        }
        var copyExactMap = armACopy.Executor.ExactSourceMapSnapshot()
            .Select(kv => new { key = kv.Key, value = kv.Value }).ToList();
        if (copyExactMap.Count != armAExactMap.Count)
            copyFidelityMismatches.Add(
                $"размер точной памяти: продукт={armAExactMap.Count} копия={copyExactMap.Count}");

        // ── Stage 5 (above the budget). The check of the sensitivity to a mutation ──────
        var mutA = new TranslationMachine();
        mutA.TrainStructuredBatchAsync(mutatedBatch).GetAwaiter().GetResult();
        _extraLessonPresentations += MutatedLessons.Length;
        var mutAAnswers = Panel.Select(row => AskNative(mutA, row, countAsOrdinary: true)).ToList();
        var mutAExactMap = ReadNativeExactMap(mutA);
        var mutAProbes = Panel.Select(row => ProbeNative(mutAExactMap, row, panelTokens[row.RowId])).ToList();

        var mutB = new CopyArm("B_mutated", topicKeyed: true);
        mutB.Train(mutatedBatch);
        _extraLessonPresentations += MutatedLessons.Length;
        var mutBAnswers = Panel.Select(row => AskCopy(mutB, row, countAsOrdinary: true)).ToList();
        var mutBProbes = Panel.Select(row => CountProbe(mutB.Executor.ProbeExact(row.RowId, panelTokens[row.RowId], row.Topic))).ToList();
        _countingExtra = false;

        // ── Stage 6. The count ─────────────────────────────────────────────────
        var coldScore = Score(coldAnswers);
        var scoreA = Score(armAAnswers);
        var scoreB = Score(armBAnswers);
        var scoreACopy = Score(armACopyAnswers);
        var scoreMutA = Score(mutAAnswers);
        var scoreMutB = Score(mutBAnswers);
        var scoreATrain = Score(armATrainControls);
        var scoreBTrain = Score(armBTrainControls);

        var componentScoreA = ScoreComponent(armAProbes);
        var componentScoreB = ScoreComponent(armBProbes);
        var componentScoreMutB = ScoreComponent(mutBProbes);

        var constantCeilingPanel = ConstantAnswerCeiling(Panel);
        var constantCeilingTrain = ConstantAnswerCeiling(
            BaseLessons.Select(l => new PanelRow("C-" + l.ExampleId, l.Source, l.Topic, l.Target, "train_control")).ToArray());

        var gainedLostA = GainedLost(coldAnswers, armAAnswers);
        var gainedLostB = GainedLost(coldAnswers, armBAnswers);

        // The sensitivity: the metric of arm B must fall on the permuted labels.
        var mutationDropB = scoreB.Correct - scoreMutB.Correct;
        var mutationDropBComponent = componentScoreB.Correct - componentScoreMutB.Correct;
        var mutationSensitive = mutationDropB > 0 && mutationDropBComponent > 0;

        // The checks of the integrity of the training.
        var assignedUpdatesA = BaseLessons.Length;
        // The performed updates of arm A are taken from the own counter of the product machine.
        var performedUpdatesA = trainA.IsSuccess ? trainA.Value!.RowsTrained : 0;
        var assignedUpdatesB = BaseLessons.Length;
        var performedUpdatesB = armB.Executor.ExactWritesPerformed;

        if (performedUpdatesB != assignedUpdatesB)
            problems.Add($"плечо B: назначено обновлений памяти {assignedUpdatesB}, выполнено {performedUpdatesB}");
        if (armACopy.Executor.ExactWritesPerformed != BaseLessons.Length)
            problems.Add($"контроль копии: назначено {BaseLessons.Length}, выполнено {armACopy.Executor.ExactWritesPerformed}");
        if (armAExactMap.Count == 0)
            problems.Add("плечо A: точная память осталась пустой — обучение не записалось");
        if (copyFidelityMismatches.Count > 0)
            problems.Add("контроль верности копии не сошёлся: " + string.Join("; ", copyFidelityMismatches));
        if (!mutationSensitive)
            problems.Add($"проверка чувствительности не уронила метрику плеча B: ответы {scoreB.Correct}->{scoreMutB.Correct}, компонент {componentScoreB.Correct}->{componentScoreMutB.Correct}");
        if (armAProbes.Count(p => p.Outcome == "HIT") == 0)
            problems.Add("плечо A: точный путь ни разу не был достигнут — адрес чтения не совпал с адресом записи");
        var fileRowA = armAAnswers.Single(a => a.RowId == "E3");
        var fileRowB = armBAnswers.Single(a => a.RowId == "E3");
        if (fileRowA.Verdict != "CORRECT" || fileRowB.Verdict != "CORRECT")
            problems.Add($"обязательное наблюдение file→файл не прошло: A={fileRowA.Verdict} B={fileRowB.Verdict}");
        var bothBankTopicsReadable = armBProbes.Count(p =>
            p.Outcome == "HIT" && (p.RowId == "E1" || p.RowId == "E2")) == 2;
        if (!bothBankTopicsReadable)
            problems.Add("обязательное наблюдение: в плече B не прочитаны обе темы слова bank");

        object? trainAResult = null;
        if (trainA.IsSuccess)
            trainAResult = new
            {
                rows_trained = trainA.Value!.RowsTrained,
                promoted = trainA.Value.PromotedUnitIds,
                accuracy_after = trainA.Value.AccuracyAfter,
                elapsed_ms = trainA.Value.ElapsedMs
            };

        var arms = new
        {
            stage = "arms",
            arm_a = new
            {
                name = "A — продуктовый код без изменений",
                mechanism = "TranslationMachine.TrainStructuredBatchAsync → ExecutorUnit.TrainOnExample → GetOrchestratorAsync → RunAsync",
                exact_key_shape = "NormalizeMapKey(SourceText)",
                train_result = trainAResult,
                exact_map_after = armAExactMap,
                component_probes = armAProbes,
                exam_answers = armAAnswers,
                train_controls = armATrainControls
            },
            arm_b = new
            {
                name = "B — копия исполнителя с темой в адресе точной памяти",
                mechanism = "CopyArm.Train (та же рассылка по UnitId) → ExperimentalExecutorUnit.TrainOnExample → TranslationRoutingFlow.ExecuteAsync",
                exact_key_shape = "NormalizeTopicKey(TopicDomain) + U+0001 + NormalizeMapKey(SourceText)",
                trainer_invocations = armB.TrainerInvocations,
                exact_writes_performed = armB.Executor.ExactWritesPerformed,
                no_topic_match_observed = armB.Executor.ExactNoTopicMatchObserved,
                state_after = DumpCopyState(armB),
                exact_map_after = armB.Executor.ExactSourceMapSnapshot().Select(kv => new { key = kv.Key, value = kv.Value }).ToList(),
                component_probes = armBProbes,
                exam_answers = armBAnswers,
                train_controls = armBTrainControls
            },
            copy_fidelity_control = new
            {
                purpose = "сверх бюджета: доказать, что копия с выключенным фактором повторяет продуктовое плечо A",
                cold_answers = coldCopyAnswers,
                exact_map_after = copyExactMap,
                component_probes = armACopyProbes,
                exam_answers = armACopyAnswers,
                mismatches = copyFidelityMismatches,
                verdict = copyFidelityMismatches.Count == 0 ? "ИДЕНТИЧНО" : "РАСХОЖДЕНИЕ"
            },
            mutation_probe = new
            {
                purpose = "сверх бюджета: переставленные ярлыки тем обязаны уронить метрику плеча B",
                mutated_lessons = MutatedLessons,
                arm_a_answers = mutAAnswers,
                arm_a_exact_map = mutAExactMap,
                arm_a_component_probes = mutAProbes,
                arm_b_answers = mutBAnswers,
                arm_b_component_probes = mutBProbes
            }
        };
        File.WriteAllText(Path.Combine(resultRoot, "arms.json"), Serialize(arms), Utf8NoBom);

        var after = new
        {
            stage = "after",
            copy_b_fingerprint_before = Fingerprint(DumpCopyState(coldCopyB)),
            copy_b_fingerprint_after = Fingerprint(DumpCopyState(armB)),
            copy_b_state_after = DumpCopyState(armB),
            native_exact_map_before = coldExactMap,
            native_exact_map_after = armAExactMap,
            knn_pairs_arm_b = armB.KnnStore.Count,
            knn_pairs_cold_copy = coldCopyB.KnnStore.Count
        };
        File.WriteAllText(Path.Combine(resultRoot, "after.json"), Serialize(after), Utf8NoBom);

        stopwatchTotal.Stop();
        var process = Process.GetCurrentProcess();

        var metrics = new
        {
            experiment = "P51-PRIMARY-01",
            subcase = "P51.1",
            domain = "перевод: выбор значения многозначного слова по теме запроса",
            direction = "EN_RU",
            unit = "executor-en_ru (ExecutorUnit), точная память exactSourceMap",
            factor = "адрес ячейки точной памяти: только источник (A) против пары тема+источник (B)",
            execution_status = problems.Count == 0 ? "COMPLETED" : "PARTIAL",
            learning_validity = problems.Count == 0 ? "VALID_FOR_NAMED_UNIT" : "UNKNOWN",
            training_evidence = new
            {
                arm_a_assigned_memory_updates = assignedUpdatesA,
                arm_a_performed_memory_updates = performedUpdatesA,
                arm_a_distinct_keys_after = armAExactMap.Count,
                arm_a_overwritten_keys = assignedUpdatesA - armAExactMap.Count,
                arm_b_assigned_memory_updates = assignedUpdatesB,
                arm_b_performed_memory_updates = performedUpdatesB,
                arm_b_distinct_keys_after = armB.Executor.ExactSourceMapCount,
                arm_b_overwritten_keys = assignedUpdatesB - armB.Executor.ExactSourceMapCount,
                arm_b_trainer_invocations = armB.TrainerInvocations,
                state_before_has_trained_unit = coldExactMap.Count > 0 ? "YES" : "NO_TRAINED_UNIT",
                state_after_has_trained_unit = armAExactMap.Count > 0 && armB.Executor.ExactSourceMapCount > 0 ? "YES" : "NO",
                copy_b_fingerprint_changed = Fingerprint(DumpCopyState(coldCopyB)) != Fingerprint(DumpCopyState(armB)),
                knn_side_writes_arm_b = armB.KnnStore.Count
            },
            constant_answer_ceiling = new
            {
                exam_panel_rows = Panel.Length,
                best_constant_correct = constantCeilingPanel.Correct,
                best_constant_accuracy = constantCeilingPanel.Accuracy,
                best_constant_answer = constantCeilingPanel.Answer,
                train_control_rows = BaseLessons.Length,
                best_constant_correct_on_train_controls = constantCeilingTrain.Correct,
                best_constant_answer_on_train_controls = constantCeilingTrain.Answer
            },
            ordinary_consumer = new
            {
                cold = coldScore,
                arm_a = scoreA,
                arm_b = scoreB,
                arm_a_train_controls = scoreATrain,
                arm_b_train_controls = scoreBTrain,
                copy_fidelity_arm_a = scoreACopy,
                mutated_arm_a = scoreMutA,
                mutated_arm_b = scoreMutB
            },
            exact_component = new
            {
                arm_a = componentScoreA,
                arm_b = componentScoreB,
                mutated_arm_b = componentScoreMutB
            },
            mutation_sensitivity = new
            {
                description = "ярлыки тем двух уроков bank переставлены местами, остальное не менялось",
                arm_b_answers_correct_before = scoreB.Correct,
                arm_b_answers_correct_after = scoreMutB.Correct,
                arm_b_component_correct_before = componentScoreB.Correct,
                arm_b_component_correct_after = componentScoreMutB.Correct,
                arm_a_answers_correct_before = scoreA.Correct,
                arm_a_answers_correct_after = scoreMutA.Correct,
                sensitive = mutationSensitive,
                note = "неизменная метрика плеча A ожидаема: его адрес не содержит темы, поэтому перестановка тем для него не наблюдаема"
            },
            gained_lost = new
            {
                arm_a = gainedLostA,
                arm_b = gainedLostB
            },
            mandatory_observations = new
            {
                file_to_fajl_arm_a = fileRowA.Verdict,
                file_to_fajl_arm_b = fileRowB.Verdict,
                both_bank_topics_readable_in_b = bothBankTopicsReadable,
                copy_fidelity_verdict = copyFidelityMismatches.Count == 0 ? "ИДЕНТИЧНО" : "РАСХОЖДЕНИЕ"
            },
            budget = new
            {
                planned_lessons = 6,
                actual_lessons = _lessonPresentations,
                planned_ordinary_calls = 18,
                actual_ordinary_calls = _ordinaryCalls,
                planned_component_reads = 8,
                actual_component_reads = _componentReads,
                planned_total = 26,
                actual_total = _lessonPresentations + _ordinaryCalls + _componentReads,
                over_budget_lessons = _extraLessonPresentations,
                over_budget_ordinary_calls = _extraOrdinaryCalls,
                over_budget_component_reads = _extraComponentReads,
                over_budget_reason = "два отдельно объявленных добавления: (1) контроль верности копии — без него разница A/B не приписывается одному фактору, потому что плечо B исполняется на копии; (2) проверка чувствительности к мутации — прямо предписана нарядом исполнителя"
            },
            resources = new
            {
                arm_a_train_wall_ms = swA.Elapsed.TotalMilliseconds,
                arm_b_train_wall_ms = swB.Elapsed.TotalMilliseconds,
                arm_a_train_allocated_bytes = allocAfterA - allocBeforeA,
                arm_b_train_allocated_bytes = allocAfterB - allocBeforeB,
                retained_heap_after_arm_a_bytes = retainedAfterA,
                retained_heap_after_arm_b_bytes = retainedAfterB,
                process_peak_working_set_bytes = process.PeakWorkingSet64,
                process_peak_note = "пик процесса общий для всего прогона, по плечам не разделяется",
                total_wall_ms = stopwatchTotal.Elapsed.TotalMilliseconds,
                cpu_per_arm = "не измерено",
                model_layers = "не применимо: обучается дискретная память единицы, нейронных слоёв нет"
            },
            problems
        };
        File.WriteAllText(Path.Combine(resultRoot, "metrics.json"), Serialize(metrics), Utf8NoBom);

        var exitCode = problems.Count == 0 ? 0 : 9;
        var status = new
        {
            experiment = "P51-PRIMARY-01",
            finished_utc = DateTimeOffset.UtcNow,
            exit_code = exitCode,
            execution_status = problems.Count == 0 ? "COMPLETED" : "PARTIAL",
            problems
        };
        File.WriteAllText(Path.Combine(resultRoot, "status.json"), Serialize(status), Utf8NoBom);

        Console.WriteLine($"уроков предъявлено: {_lessonPresentations} (+{_extraLessonPresentations} сверх бюджета)");
        Console.WriteLine($"обращений к обычному потребителю: {_ordinaryCalls} (+{_extraOrdinaryCalls} сверх бюджета)");
        Console.WriteLine($"чтений точного компонента: {_componentReads} (+{_extraComponentReads} сверх бюджета)");
        Console.WriteLine($"предел постоянного ответа на экзамене: {constantCeilingPanel.Correct} из {Panel.Length}");
        Console.WriteLine($"холодное состояние: {coldScore.Correct} из {Panel.Length}");
        Console.WriteLine($"плечо A (обычный потребитель): {scoreA.Correct} из {Panel.Length}");
        Console.WriteLine($"плечо B (обычный потребитель): {scoreB.Correct} из {Panel.Length}");
        Console.WriteLine($"плечо A (точный компонент): {componentScoreA.Correct} из {Panel.Length}");
        Console.WriteLine($"плечо B (точный компонент): {componentScoreB.Correct} из {Panel.Length}");
        Console.WriteLine($"чувствительность к мутации: {(mutationSensitive ? "метрика упала" : "МЕТРИКА НЕ УПАЛА")}");
        foreach (var problem in problems) Console.WriteLine("ЗАМЕЧАНИЕ: " + problem);
        Console.WriteLine($"код выхода: {exitCode}");
        return exitCode;
    }

    // ── Building the batch of lessons exactly by the common set 35 ───────────────────
    private static TranslationLearningBatch BuildBatch(
        string batchId,
        IReadOnlyList<Lesson> lessons,
        TranslationSemanticTokenizer tokenizer)
    {
        var examples = lessons.Select(lesson => new TranslationLearningExample(
            ExampleId: lesson.ExampleId,
            UnitId: TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(lesson.Source, "en", lesson.Topic), Compact),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(lesson.Target, 0.95, null, null), Compact),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null, null), Compact),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: tokenizer.Tokenize(lesson.Source, "en").Signature,
            SourceId: "p51-simulation-v1",
            HeldOut: false)).ToList();

        return new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["p51-simulation-v1"]);
    }

    // ── The call of the ordinary consumer of the product machine ──────────────────
    private static AnswerRecord AskNative(TranslationMachine machine, PanelRow row, bool countAsOrdinary)
    {
        if (countAsOrdinary) CountOrdinary();
        var orchestrator = machine.GetOrchestratorAsync().GetAwaiter().GetResult().Value!;
        var request = new LogicalOrchestratorRequest(
            RunId: $"p5101-native-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: row.Source,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = row.Topic
            });

        var result = orchestrator.RunAsync(request).GetAwaiter().GetResult();
        if (!result.IsSuccess)
            return Judge(row, $"[FLOW_ERROR:{result.ErrorCode}]", "flow-error", 0.0);

        var metrics = result.Value!.FlowResult.Metrics;
        return Judge(
            row,
            result.Value.FinalHumanResult,
            metrics.TryGetValue("adapter_id", out var id) ? id : "unknown",
            double.Parse(metrics["confidence"], CultureInfo.InvariantCulture));
    }

    private static AnswerRecord AskCopy(CopyArm arm, PanelRow row, bool countAsOrdinary)
    {
        if (countAsOrdinary) CountOrdinary();
        var (text, adapterId, confidence) = arm.Ask(row.Source, row.Topic);
        return Judge(row, text, adapterId, confidence);
    }

    // Judge is the analysis of one actual answer: what kind of answer it is and whether it is right.
    private static AnswerRecord Judge(PanelRow row, string text, string adapterId, double confidence)
    {
        var kind = ClassifyAnswer(text, row.Source);
        string verdict;
        if (row.Gold is null)
            verdict = kind == "concrete_translation" ? "FALSE_ACCEPT" : "CORRECT";
        else if (kind != "concrete_translation")
            verdict = "MISSED";
        else
            verdict = string.Equals(text.Trim(), row.Gold, StringComparison.OrdinalIgnoreCase) ? "CORRECT" : "WRONG";

        return new AnswerRecord(row.RowId, row.Source, row.Topic, row.Gold, text, adapterId, confidence, verdict, kind);
    }

    // ClassifyAnswer tells a real translation from an honest non-answer.
    private static string ClassifyAnswer(string text, string source)
    {
        if (string.IsNullOrWhiteSpace(text)) return "empty";
        if (text.Contains(":BOOTSTRAP]", StringComparison.Ordinal)) return "bootstrap_placeholder";
        if (text.StartsWith("[FLOW_ERROR", StringComparison.Ordinal)) return "flow_error";
        if (string.Equals(text.Trim(), source.Trim(), StringComparison.OrdinalIgnoreCase)) return "source_echo";
        return "concrete_translation";
    }

    // ── The reading of the exact component ────────────────────────────────────────────
    private static List<KeyValuePair<string, string>> ReadNativeExactMap(TranslationMachine machine)
    {
        var export = machine.ExportCheckpoint();
        if (!export.IsSuccess) return [];
        var executor = export.Value!.Executors.FirstOrDefault(e => e.Direction == TranslationDirection.EN_RU);
        if (executor is null) return [];
        return executor.ExactSourceMap
            .Select(e => new KeyValuePair<string, string>(e.Key, e.Value))
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static ProbeRecord ProbeNative(
        List<KeyValuePair<string, string>> exactMap,
        PanelRow row,
        SemanticTokenSequence tokens)
    {
        CountComponentRead();
        var joined = string.Join(" ", tokens.Tokens.Select(t => t.Word));
        var normalized = NormalizeLikeProduct(joined);
        var hit = exactMap.FirstOrDefault(kv => string.Equals(kv.Key, normalized, StringComparison.OrdinalIgnoreCase));
        return hit.Key is null
            ? new ProbeRecord(row.RowId, row.Topic, normalized, normalized, "NO_RECORD", null)
            : new ProbeRecord(row.RowId, row.Topic, normalized, normalized, "HIT", hit.Value);
    }

    private static ProbeRecord CountProbe(ProbeRecord probe)
    {
        CountComponentRead();
        return probe;
    }

    // The same normalization as in the product NormalizeMapKey.
    private static string NormalizeLikeProduct(string value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        return string.Join(" ", new string(trimmed
                .ToLowerInvariant()
                .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$' || char.IsWhiteSpace(ch))
                .ToArray())
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    // ── The counts ────────────────────────────────────────────────────────────
    private sealed record ScoreBlock(
        int Rows, int Correct, int Wrong, int Missed, int FalseAccept,
        int RefusalBootstrap, int RefusalSourceEcho, int RefusalEmpty, double Accuracy);

    private static ScoreBlock Score(IReadOnlyList<AnswerRecord> answers) => new(
        Rows: answers.Count,
        Correct: answers.Count(a => a.Verdict == "CORRECT"),
        Wrong: answers.Count(a => a.Verdict == "WRONG"),
        Missed: answers.Count(a => a.Verdict == "MISSED"),
        FalseAccept: answers.Count(a => a.Verdict == "FALSE_ACCEPT"),
        RefusalBootstrap: answers.Count(a => a.AnswerKind == "bootstrap_placeholder"),
        RefusalSourceEcho: answers.Count(a => a.AnswerKind == "source_echo"),
        RefusalEmpty: answers.Count(a => a.AnswerKind == "empty"),
        Accuracy: answers.Count == 0 ? 0.0 : answers.Count(a => a.Verdict == "CORRECT") / (double)answers.Count);

    private sealed record ComponentScoreBlock(
        int Rows, int Correct, int Wrong, int NoRecord, int NoTopicMatch, int Hit, double Accuracy);

    private static ComponentScoreBlock ScoreComponent(IReadOnlyList<ProbeRecord> probes)
    {
        var correct = 0;
        foreach (var probe in probes)
        {
            var row = Panel.Single(r => r.RowId == probe.RowId);
            if (row.Gold is null)
                correct += probe.Outcome == "HIT" ? 0 : 1;
            else
                correct += probe.Outcome == "HIT" &&
                           string.Equals(probe.Value, row.Gold, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        }

        return new ComponentScoreBlock(
            Rows: probes.Count,
            Correct: correct,
            Wrong: probes.Count - correct,
            NoRecord: probes.Count(p => p.Outcome == "NO_RECORD"),
            NoTopicMatch: probes.Count(p => p.Outcome == "NO_TOPIC_MATCH"),
            Hit: probes.Count(p => p.Outcome == "HIT"),
            Accuracy: probes.Count == 0 ? 0.0 : correct / (double)probes.Count);
    }

    private sealed record ConstantCeiling(string Answer, int Correct, double Accuracy);

    // ConstantAnswerCeiling is how many right answers the best strategy
    // "always answer one and the same thing" gives, including the strategy "always refuse".
    private static ConstantCeiling ConstantAnswerCeiling(IReadOnlyList<PanelRow> rows)
    {
        var candidates = rows.Where(r => r.Gold is not null).Select(r => r.Gold!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var best = new ConstantCeiling("всегда отказываться", rows.Count(r => r.Gold is null), 0.0);
        best = best with { Accuracy = rows.Count == 0 ? 0.0 : best.Correct / (double)rows.Count };
        foreach (var candidate in candidates)
        {
            var correct = rows.Count(r => r.Gold is not null && string.Equals(r.Gold, candidate, StringComparison.OrdinalIgnoreCase));
            if (correct > best.Correct)
                best = new ConstantCeiling($"всегда отвечать «{candidate}»", correct, rows.Count == 0 ? 0.0 : correct / (double)rows.Count);
        }

        return best;
    }

    private static object GainedLost(IReadOnlyList<AnswerRecord> before, IReadOnlyList<AnswerRecord> after)
    {
        var gained = new List<string>();
        var lost = new List<string>();
        for (var i = 0; i < after.Count; i++)
        {
            var b = before[i];
            var a = after[i];
            if (b.Verdict != "CORRECT" && a.Verdict == "CORRECT")
                gained.Add($"{a.RowId} ({a.Source}/{a.Topic}): было «{b.Text}» → стало «{a.Text}»");
            if (b.Verdict == "CORRECT" && a.Verdict != "CORRECT")
                lost.Add($"{a.RowId} ({a.Source}/{a.Topic}): было «{b.Text}» → стало «{a.Text}» ({a.Verdict})");
        }

        return new { gained_count = gained.Count, gained, lost_count = lost.Count, lost };
    }

    // ── The state and the fingerprint ───────────────────────────────────────────────
    private static object DumpCopyState(CopyArm arm) => new
    {
        topic_keyed_exact_map = arm.TopicKeyed,
        exact_source_map = arm.Executor.ExactSourceMapSnapshot().Select(kv => new { key = kv.Key, value = kv.Value }).ToList(),
        exact_source_map_count = arm.Executor.ExactSourceMapCount,
        word_map_count = arm.Executor.WordMapCount,
        surface_word_map_count = arm.Executor.SurfaceWordMapCount,
        phrase_map_count = arm.Executor.PhraseMapCount,
        knn_pairs = arm.KnnStore.Count
    };

    private static string Fingerprint(object state)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(state, Compact));
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static void CountOrdinary()
    {
        if (_countingExtra) _extraOrdinaryCalls++; else _ordinaryCalls++;
    }

    private static void CountComponentRead()
    {
        if (_countingExtra) _extraComponentReads++; else _componentReads++;
    }

    private static string Serialize(object value) => JsonSerializer.Serialize(value, Json);

    private static readonly UTF8Encoding Utf8NoBom = new(false);
}
