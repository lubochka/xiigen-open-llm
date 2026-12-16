// A narrow copy of the changed mechanism for experiment 117. It is created mechanically from the bytes of the product
// (27.TranslationDomain/TranslationTrainedUnits.cs, lines 245..1185) by the script
// make-copy-q117.ps1. The product file was not changed.
//
// The assigned differences from the product, and only they:
//   1. the name of the class and of the constructor;
//   2. the flag of the arm _allowOrdinaryRuEnKnn and the gate IsOrdinaryKnnGateOpenForDirection() are added;
//   3. THE ONLY FACTOR: the ordinary branch of the search is opened to the direction RU_EN too;
//   4. the export/import of the trained state are made public for the control of the restoration;
//   5. NormalizeMapKey is made public, its body did not change.
// The thresholds, the cascade, the laws of the source and of the target, the maps of words and phrases did not change.
namespace P11701;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;
public sealed class ExecutorUnitOrdinaryKnnCopy : ITranslationUnitTrainer
{
    // Why the threshold is 0.60. This is the minimum share of shared meaningful words between the query and the stored
    // source for the ORDINARY English→Russian direction — that is, for the branch where the
    // parse carries not a single known semantic concept. In that branch the search has no support
    // of any kind other than a match of words: a structural address of the "subject-verb-
    // object" kind speaks only about the shape of the phrase, rather than about two phrases being about one subject.
    // Below 0.60 a learned answer about one subject began to answer a question about another.
    //
    // The threshold is tied to the DIRECTION and to the absence of semantic concepts, and not to the provenance of the key
    // and not to all branches at once. Where semantic concepts are present in the parse, support exists, and the already
    // permitted floor of 0.0 is kept unchanged. This threshold does not become a general prohibition.
    private const double EnRuOrdinaryKnnMinimumSourceSimilarity = 0.60;
    private const int EnRuOrdinaryKnnMinimumSharedSourceTokens = 2;

    // _direction is the translation direction this executor handles (RU_EN, HE_EN, etc.).
    private readonly TranslationDirection _direction;

    // UnitId is the direction-specific routing key.
    public string UnitId => $"executor-{_direction.ToString().ToLowerInvariant()}";

    // _knnStore is shared with the inference path — training writes, inference reads.
    private readonly TranslationKnnStore _knnStore;

    // _wordMap is the E26 contextual dictionary: (lemma, concept) → target word.
    // Populated during training; used at inference time to translate individual tokens.
    private readonly Dictionary<(string Lemma, SemanticConcept Concept), string> _wordMap = new();
    private readonly Dictionary<string, string> _surfaceWordMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _phraseMap = new(StringComparer.OrdinalIgnoreCase);
    // _exactTopicSourceMap is the exact translation memory addressed by the pair (topic, source).
    // The address used to be the source text alone, so the finance lesson and the river lesson
    // about the word "bank" shared one cell and the second lesson erased the first one. With the
    // typed pair address both known meanings of one word live side by side.
    private readonly Dictionary<TranslationExactSourceKey, string> _exactTopicSourceMap = new();

    // ExecutorUnit requires a shared KNN store so training and inference use the same data.
    public ExecutorUnitOrdinaryKnnCopy(TranslationDirection direction, TranslationKnnStore knnStore, bool allowOrdinaryRuEnKnn)
    {
        // Store the direction for UnitId generation and inference routing.
        _direction = direction;
        // Share the KNN store — this is the sole bridge between TrainBatchAsync and inference.
        _knnStore = knnStore;
        // The only factor of experiment 117: whether the ordinary branch of the search is permitted for RU_EN.
        _allowOrdinaryRuEnKnn = allowOrdinaryRuEnKnn;
    }

    // The flag of the arm. false = the behaviour of the product (arm A), true = the edit being checked (arm B).
    private readonly bool _allowOrdinaryRuEnKnn;

    // The gate of the ordinary branch of the search. With false only EN_RU is open, exactly as in the product.
    private bool IsOrdinaryKnnGateOpenForDirection()
        => _direction == TranslationDirection.EN_RU
           || (_allowOrdinaryRuEnKnn && _direction == TranslationDirection.RU_EN);

    // Execute assembles a translation for the given semantic token sequence.
    // Path: KNN lookup → exact match → return; fallback → E26 word map + E27 reorder.
    public TranslationCandidate Execute(SemanticTokenSequence tokens, string topicDomain)
    {
        // The request topic is no longer ignored: it is one half of the address of the cell.
        // Both halves are produced by the single shared builder that training also calls, so a
        // lesson can never be stored under an address this reader cannot reproduce.
        var exactKey = TranslationExactSourceKey.Create(
            string.Join(" ", tokens.Tokens.Select(token => token.Word)), topicDomain);
        // Read the cell of this exact topic only; another topic's lesson stays in its own cell.
        if (_exactTopicSourceMap.TryGetValue(exactKey, out var exactTranslation))
            return new TranslationCandidate(exactTranslation, 0.93, UnitId + "-exact-source");

        if (TryComposeFromPhraseMappings(tokens, out var phraseTranslation))
            return new TranslationCandidate(phraseTranslation, 0.86, UnitId + "-phrase-map");

        if (TryComposeFromWordMappings(tokens, out var wordMappedTranslation))
            return new TranslationCandidate(
                wordMappedTranslation,
                0.50,
                UnitId + (tokens.RuleTags.Count > 0 ? "-rule-wordmap" : "-wordmap"));

        // The only support for a search without a threshold — a real known semantic concept in
        // the parse. Formerly a second condition stood beside it: "the working key carries a provenance
        // segment". That was exactly the hole: a foreign training-pair id in the key by itself led
        // an ordinary row into the branch with a floor of zero, that is, provenance in effect cancelled the
        // direction confidence threshold. Provenance now lives in a separate field and has no influence
        // whatsoever on the choice of branch.
        var hasSemanticConcept = tokens.Tokens.Any(token => token.Concept != SemanticConcept.UNKNOWN);
        if (hasSemanticConcept)
        {
            if (TrySelectKnnCandidate(tokens, minimumSourceSimilarity: 0.0, out var semanticKnnCandidate))
                return semanticKnnCandidate;
        }
        else if (IsOrdinaryKnnGateOpenForDirection() &&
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
            // CODE_IDENTIFIERs are never translated — kept verbatim.
            if (token.Pos == TranslationPos.CODE_IDENTIFIER) { parts.Add(token.Word); continue; }
            // Check the E26 contextual word map first (concept-aware).
            if (TryGetAcceptedWordMapping(token, out var mapped))
            {
                parts.Add(mapped);
                usedLearnedMapping = true;
                continue;
            }

            // Fallback: use the original word (Bootstrap behaviour for unknown tokens).
            parts.Add(token.Word);
        }

        // Step 4: apply minimal E27 correction — TECH_TERM before VALIDATE_CHECK → swap.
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
        out TranslationCandidate candidate)
    {
        candidate = new TranslationCandidate(string.Empty, 0.0, UnitId);
        var sourceText = string.Join(" ", tokens.Tokens.Select(token => token.Word));
        var nearest = _knnStore.FindNearestCascade(
            tokens.Signature,
            tokens.PrefixSignature,
            tokens.StructureSignature,
            k: 5,
            querySourceText: sourceText,
            // Opt in to the English source polarity field for EN_RU only: a contracted
            // negation such as "can't" must not admit the positive memory entry and return
            // the opposite meaning. Every other direction keeps the legacy admission default.
            enableEnglishPolarityField: _direction == TranslationDirection.EN_RU,
            // Tell the lookup which stored pairs this direction can actually use, so that a tier
            // made up only of unusable targets no longer ends the search. Before this, such a tier
            // was returned as the answer, every candidate in it was then dropped by the checks in
            // the loop below, and this method reported "nothing learned" although the correct
            // translation was sitting one tier down: training writes every learned pair under the
            // full, the prefix and the structure address alike, so a usable answer is often there.
            //
            // The judgement asked here is exactly the one the loop below already applies to a
            // target: it must be non-empty and usable for this direction. The source-similarity
            // floor is deliberately NOT asked here. It stays after the cascade with its own
            // threshold untouched, because it is a separate decision about the source side.
            candidatePredicate: (_, target) =>
                !string.IsNullOrWhiteSpace(target) && IsTargetCompatibleForDirection(tokens, target));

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

            // Do not copy unknown source words into the target candidate here:
            // mixed-language output is not a learned translation.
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

    // TrainOnExample reads the chosen translation and stores it in the KNN store and E26 word map.
    public void TrainOnExample(TranslationLearningExample example)
    {
        if (example.HeldOut) return;

        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var input  = JsonSerializer.Deserialize<ExecutorInput>(example.InputJson, opts);
        var chosen = JsonSerializer.Deserialize<ExecutorOutput>(example.ChosenOutputJson, opts);
        if (input is null || chosen is null) return;

        // The lesson is written under the pair address (topic, source) built by the same shared
        // builder the reader uses. The topic comes from the lesson input and is never guessed.
        var exactKey = TranslationExactSourceKey.Create(input.SourceText, input.TopicDomain);
        // A lesson with an empty address half or an empty translation is not a usable cell.
        if (exactKey.IsAddressable && !string.IsNullOrWhiteSpace(chosen.Text))
            _exactTopicSourceMap[exactKey] = chosen.Text;

        // The learned translation is put into the nearest-neighbour memory under the CANONICAL lesson key.
        // Formerly the training-row key stood here as it is: in exact-pair mode it carries a provenance
        // segment, and such a lesson formed its own separate cell, which reading by
        // the parse of the text never reached.
        _knnStore.AddPair(
            TranslationSemanticKey.Canonicalize(example.SemanticSignature),
            input.SourceText,
            chosen.Text);

        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(input.SourceText, input.SourceLang);
        _knnStore.AddPair(sourceTokens.PrefixSignature, input.SourceText, chosen.Text);
        _knnStore.AddPair(sourceTokens.StructureSignature, input.SourceText, chosen.Text);

        // Store every individual word mapping from the chosen output into the E26 word map.
        // For each mapping, also store the opposite-gender past-tense form so that masculine
        // and feminine Russian verb forms (zabyl / zabyla) both map to the same English target.
        if (chosen.WordMappings is not null)
        {
            foreach (var m in chosen.WordMappings)
            {
                AddWordMapping(m.SourceWord, m.Concept, m.TargetWord);

                // Store the gender-alternate past-tense form so cross-gender sentences
                // ("ona otvetila" trained → "on otvetil" inferred) work without extra pairs.
                var wordAlt = DeriveGenderAlternateForm(NormalizeMapKey(m.SourceWord));
                if (wordAlt is not null)
                    AddWordMapping(wordAlt, m.Concept, m.TargetWord);

                var matchingTokens = sourceTokens.Tokens.Where(token =>
                    token.Concept == m.Concept &&
                    string.Equals(NormalizeMapKey(token.Word), NormalizeMapKey(m.SourceWord), StringComparison.OrdinalIgnoreCase));
                foreach (var token in matchingTokens)
                {
                    AddWordMapping(token.Lemma, m.Concept, m.TargetWord);
                    // Also store the gender alternate of the lemma form.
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

    // MeasureAccuracy evaluates held-out executor examples and returns the fraction
    // where the produced translation exactly matches the chosen translation (case-insensitive).
    public double MeasureAccuracy(IReadOnlyList<TranslationLearningExample> heldOut)
    {
        var relevant = heldOut.Where(e => e.HeldOut && e.UnitId == UnitId).ToList();
        if (relevant.Count == 0) return 0.0;

        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var tokenizer = new TranslationSemanticTokenizer();
        var correct = 0;
        foreach (var ex in relevant)
        {
            var input    = JsonSerializer.Deserialize<ExecutorInput>(ex.InputJson, opts);
            var expected = JsonSerializer.Deserialize<ExecutorOutput>(ex.ChosenOutputJson, opts);
            if (input is null || expected is null) continue;

            // Re-tokenize and run Execute, then compare text output.
            var seq    = tokenizer.Tokenize(input.SourceText, input.SourceLang);
            var result = Execute(seq, input.TopicDomain);
            if (string.Equals(result.Text, expected.Text, StringComparison.OrdinalIgnoreCase))
                correct++;
        }

        return (double)correct / relevant.Count;
    }

    // ExportCheckpoint builds an ExecutorUnitCheckpoint from all current trained maps.
    // All four dictionaries are exported in deterministic sorted order.
    public ExecutorUnitCheckpoint ExportCheckpoint()
    {
        // Export _wordMap: key is a (Lemma, Concept) tuple; sorted by lemma then concept name.
        var wordMap = _wordMap
            .OrderBy(kv => kv.Key.Lemma, StringComparer.Ordinal)
            .ThenBy(kv => kv.Key.Concept.ToString(), StringComparer.Ordinal)
            .Select(kv => new ExecutorWordMapEntryCheckpoint(kv.Key.Lemma, kv.Key.Concept, kv.Value))
            .ToList();
        // Export _surfaceWordMap: key is normalized surface form; sorted alphabetically.
        var surfaceWordMap = _surfaceWordMap
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new ExecutorStringMapEntryCheckpoint(kv.Key, kv.Value))
            .ToList();
        // Export _phraseMap: key is normalized source phrase; sorted alphabetically.
        var phraseMap = _phraseMap
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new ExecutorStringMapEntryCheckpoint(kv.Key, kv.Value))
            .ToList();
        // Export _exactTopicSourceMap: the address is the pair (topic, source); sorted by topic
        // and then by source so the written file is byte-stable for the same trained content.
        var topicSourceMap = _exactTopicSourceMap
            .OrderBy(kv => kv.Key.TopicDomain, StringComparer.Ordinal)
            .ThenBy(kv => kv.Key.Source, StringComparer.Ordinal)
            .Select(kv => new ExecutorTopicSourceMapEntryCheckpoint(
                kv.Key.TopicDomain, kv.Key.Source, kv.Value))
            .ToList();
        // Wrap the maps in the unit checkpoint record tagged with this executor's direction.
        // The legacy source-only list is written EMPTY on purpose: the file must carry exactly
        // one authoritative exact memory, never two competing sets the importer has to choose from.
        return new ExecutorUnitCheckpoint(
            _direction,
            wordMap,
            surfaceWordMap,
            phraseMap,
            ExactSourceMap: [],
            ExactSourceKeyVersion: TranslationExactSourceKey.ContextualTopicVersion,
            TopicSourceMap: topicSourceMap);
    }

    // ImportCheckpoint clears all four trained maps and restores them from the checkpoint.
    // The direction must match this executor's configured direction; caller validates before calling.
    public void ImportCheckpoint(ExecutorUnitCheckpoint checkpoint)
    {
        // Clear all four trained maps before restoring to avoid stale entries.
        _wordMap.Clear();
        _surfaceWordMap.Clear();
        _phraseMap.Clear();
        _exactTopicSourceMap.Clear();
        // Restore the contextual word map: rebuild (Lemma, Concept) tuple keys.
        foreach (var entry in checkpoint.WordMap)
            if (ShouldAcceptStandaloneWordMapping(entry.Lemma, entry.Target))
                _wordMap[(entry.Lemma, entry.Concept)] = entry.Target;
        // Restore the surface-form word map.
        foreach (var entry in checkpoint.SurfaceWordMap)
            if (ShouldAcceptStandaloneWordMapping(entry.Key, entry.Value))
                _surfaceWordMap[entry.Key] = entry.Value;
        // Restore the phrase map.
        foreach (var entry in checkpoint.PhraseMap)
            _phraseMap[entry.Key] = entry.Value;
        // Restore the exact memory from its pair address. The caller validated this content
        // beforehand, so here each stored pair is rebuilt into the typed address and nothing is
        // re-normalized into a different cell. A legacy saved file carries no contextual entries
        // at all, and the validator already refused a legacy file whose source-only memory was
        // non-empty — its topic is unrecoverable, so it is never silently relabelled "general".
        foreach (var entry in checkpoint.TopicSourceMap ?? [])
            if (TranslationExactSourceKey.TryCreateFromStoredPair(
                    entry.TopicDomain, entry.Source, out var exactKey))
                _exactTopicSourceMap[exactKey] = entry.Target;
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
        "не",
        "от",
        "на",
        "в",
        "к",
        "и",
        "он",
        "она",
        "они",
        "это",
        "том",
        "пожалуйста",
        "люди",
        "дверь",
        "пойду",
        "спросить"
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
        "a",
        "about",
        "after",
        "all",
        "am",
        "an",
        "and",
        "any",
        "are",
        "around",
        "as",
        "at",
        "be",
        "because",
        "been",
        "before",
        "being",
        "between",
        "both",
        "but",
        "by",
        "can",
        "cannot",
        "cant",
        "could",
        "did",
        "do",
        "does",
        "doing",
        "done",
        "dont",
        "during",
        "each",
        "either",
        "every",
        "few",
        "for",
        "from",
        "had",
        "has",
        "have",
        "having",
        "he",
        "her",
        "here",
        "hers",
        "him",
        "his",
        "how",
        "i",
        "if",
        "in",
        "into",
        "is",
        "it",
        "its",
        "least",
        "less",
        "many",
        "may",
        "me",
        "might",
        "mine",
        "more",
        "most",
        "much",
        "must",
        "my",
        "neither",
        "no",
        "not",
        "of",
        "on",
        "only",
        "onto",
        "or",
        "ought",
        "our",
        "ours",
        "over",
        "own",
        "same",
        "shall",
        "she",
        "should",
        "some",
        "such",
        "than",
        "that",
        "the",
        "their",
        "theirs",
        "them",
        "then",
        "there",
        "these",
        "they",
        "this",
        "those",
        "through",
        "to",
        "under",
        "us",
        "was",
        "we",
        "were",
        "what",
        "when",
        "where",
        "which",
        "while",
        "who",
        "whole",
        "whom",
        "whose",
        "why",
        "will",
        "with",
        "without",
        "would",
        "you",
        "your",
        "yours"
    };

    private static bool IsSafeNumericOrPunctuationTarget(string target)
        => !string.IsNullOrWhiteSpace(target) &&
           target.Any(char.IsDigit) &&
           target.All(ch => char.IsDigit(ch) || char.IsWhiteSpace(ch) || char.IsPunctuation(ch) || char.IsSymbol(ch));

    // ApplyE27Reorder swaps TECH_TERM (null) and VALIDATE_CHECK (check) when adjacent
    // to produce the correct English compound order "null check" instead of "check null".
    private static void ApplyE27Reorder(List<string> parts, IReadOnlyList<SemanticToken> tokens)
    {
        // Scan for adjacent VALIDATE_CHECK + TECH_TERM and swap them.
        for (var i = 0; i + 1 < tokens.Count && i + 1 < parts.Count; i++)
        {
            var a = tokens[i].Concept;
            var b = tokens[i + 1].Concept;
            // VALIDATE_CHECK followed by NULL_LITERAL → swap to "null check" (English ADJ+NOUN order).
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

    // DeriveGenderAlternateForm returns the opposite-gender Russian past-tense verb form
    // when derivable from the regular -l / -la alternation pattern.
    //
    // Regular pattern:
    //   Masculine past ends in -l  (zabyl, otvetil, napisal).
    //   Feminine  past ends in -la (zabyla, otvetila, napisala).
    //
    // When training on one form, storing the alternate ensures that "ona otvetila → she answered"
    // automatically teaches that "on otvetil" also maps to "answered". This is the core
    // subject-gender agreement transfer signal for RU→EN verb forms.
    // Only applied to non-ASCII strings (Cyrillic -l / -la; never touches English words).
    private static string? DeriveGenderAlternateForm(string normalizedWord)
    {
        // Too short to carry a meaningful Cyrillic ending.
        if (string.IsNullOrWhiteSpace(normalizedWord) || normalizedWord.Length < 3)
            return null;

        // Skip plain ASCII/Latin words — Cyrillic 'l' (U+043B) is above 'z' (U+007A).
        if (!normalizedWord.Any(ch => ch > 'z'))
            return null;

        // Feminine past -la → masculine -l: remove the trailing Cyrillic 'a' (zabyla → zabyl).
        if (normalizedWord.EndsWith("ла", StringComparison.Ordinal) && normalizedWord.Length > 3)
            return normalizedWord[..^1];

        // Masculine past -l → feminine -la: append Cyrillic 'a' (zabyl → zabyla).
        // Guard: must not already end in -la (handled above).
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

        // The learned phrases are read once into a shape both assemblers below can use: the address
        // the phrase is stored under, that address cut into words, and the learned translation.
        var phraseEntries = _phraseMap
            .Select(kv => (
                SourceKey: kv.Key,
                SourceTokens: kv.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                Target: kv.Value))
            .Where(entry => entry.SourceTokens.Length > 0 && !string.IsNullOrWhiteSpace(entry.Target))
            .OrderByDescending(entry => entry.SourceTokens.Length)
            .ToArray();

        // The translated pieces of the answer, and the three counters the thresholds below read.
        var parts = new List<string>();
        var matchedTokens = 0;
        var matchedPhraseSpans = 0;
        var matchedPhraseTokens = 0;

        if (IsPhraseCoveragePlannerScope(tokens, sourceTokens))
        {
            // Inside the admitted area the split is chosen as a whole instead of word by word, so a
            // long learned phrase can no longer swallow a source word that a different split would
            // have translated. This is the defect of experiment 54: on the lessons "close user",
            // "user session" and "close" the exam "close user session" took "close user" first,
            // lost "session", stayed at two covered words of three and the branch then refused.
            var plan = TranslationPhraseCompositionPlanner.Plan(
                sourceTokens,
                phraseEntries
                    .Select(entry => new TranslationPhraseEdge(
                        entry.SourceKey, entry.SourceTokens, entry.Target))
                    .ToArray());
            // The chosen translated pieces become the answer in the order the planner returned them.
            parts.AddRange(plan.Parts);
            // Inside this area no source word has an accepted single-word translation, so every
            // covered word was covered by a learned phrase and both counters read the same number.
            matchedTokens = plan.CoveredSourceTokens;
            matchedPhraseTokens = plan.CoveredSourceTokens;
            // How many separate learned phrases the chosen answer is built from.
            matchedPhraseSpans = plan.PhraseSpanCount;
        }
        else
        {
            // Outside the admitted area the earlier assembler stays exactly as it was: it walks the
            // source words from left to right, at each position takes the longest learned phrase
            // that starts there, and otherwise falls back to a learned single-word translation.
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

    // IsPhraseCoveragePlannerScope answers whether this request belongs to the narrow area where
    // the whole split is chosen by the planner instead of word by word from left to right.
    //
    // Three conditions, all required, and all of them are limits of what was actually agreed:
    //   * the direction is English into Russian, the only direction the full choice was prepared and
    //     measured for;
    //   * the sentence is short enough that the agreed cost of the full choice still applies;
    //   * not one source word has an accepted learned single-word translation. The planner chooses
    //     between learned phrases only; a request that also has single-word translations keeps the
    //     earlier assembler, whose own single-word fallback is a separate mechanism with its own
    //     known position defect, and that defect is not touched here.
    //
    // Outside this area nothing changes: the earlier assembler, the admission thresholds, the
    // target checks and the priority of the exact translation memory all stay as they were.
    private bool IsPhraseCoveragePlannerScope(
        SemanticTokenSequence tokens,
        IReadOnlyList<string> normalizedSourceTokens)
    {
        // Only English into Russian was prepared for the full choice; every other direction keeps
        // the earlier assembler untouched.
        if (_direction != TranslationDirection.EN_RU)
            return false;

        // A sentence longer than the agreed length keeps the earlier assembler, because the cost of
        // the full choice was only measured up to that length.
        if (normalizedSourceTokens.Count > TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens)
            return false;

        // One source word with an accepted learned single-word translation sends the whole request
        // back to the earlier assembler, which is the only one that can use such a translation.
        foreach (var token in tokens.Tokens)
            if (TryGetAcceptedWordMapping(token, out _))
                return false;

        // All three conditions hold, so this request is inside the admitted area of the planner.
        return true;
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
        => (value ?? string.Empty).Any(ch => ch is >= '\u0400' and <= '\u04FF');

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

    // NormalizeMapKey is the product normalizer of a dictionary address: trimmed, lower-cased
    // and stripped of punctuation. It is visible inside this assembly because the shared
    // exact-memory address builder must normalize the source half with exactly this rule and
    // never with a second copy of it that could drift away from the one used here.
    public static string NormalizeMapKey(string value)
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
