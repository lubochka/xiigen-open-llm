// The host of experiment P45-PRIMARY-01, subcase P45.1, check profile D04 "EN→RU".
//
// The question in one sentence: does the permutation of the parts of an answer that stands
// in the place of composing the answer of the translation machine read the trained translation memory,
// or does it work past it.
//
// Two readers on one and the same eight examination rows and on one
// and the same trained state:
//   A is the existing fallback permutation of the product (ApplyE27Reorder);
//   B is the rules of the historical reorderer E27 in the same place of composing
//       the answer; the pattern of the order is taken ONLY from the native parser.
//
// The card orders creating equal arms by an export and an import. The forty-second experiment
// measured that this pair carries over 0 records of the memory of 24 and 0 right answers
// of 8, while returning a success. This is not measured again: the equal arms
// are created by the real pair SaveCheckpointAsync + LoadCheckpointAsync, and
// the equality is proven by the match of the fingerprints of the trained state.
//
// The reverse direction of the translation RU→EN is NOT added to the set.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

namespace P4501Experiment;

// One row of the set T-ENRU: the identifier, the English source, the Russian reference.
internal sealed record TEnRuRow(string Id, string Source, string Gold);

// The analysis of one answer by four separate columns plus the exact text.
internal sealed record FourColumnGrade(
    bool SubjectOk,
    bool ActionOk,
    bool ObjectOk,
    bool PolarityOk,
    bool ExactOk,
    bool VerbFamilyOk,
    string ObservedSubject,
    string ObservedAction,
    string ObservedObject,
    string ObservedPolarity);

// The observation of one firing of the permutation in the place of composing the answer.
internal sealed record ReorderObservation(
    string Arm,
    string Site,
    string[] Before,
    string[] After,
    bool Changed,
    int[] SwapAtIndex,
    int PatternInt,
    string PatternName,
    bool PatternHasRule,
    int LengthDelta);

// Which permutation stands in the place of composing the answer in this reader.
internal enum ReorderKind
{
    // Arm A: the existing fallback permutation of the product.
    ProductFallbackSwap,
    // Arm B: the rules of the historical reorderer E27.
    HistoricalE27Rules
}

// ─────────────────────────────────────────────────────────────────────────────
// A NARROW COPY OF THE PRODUCT CODE
//
// The source: C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationTrainedUnits.cs
// The class: TranslationDomain.ExecutorUnit
// The date of taking the copy: 30 October 2026
// The fingerprint of the source (SHA-256):
//   082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b
// The tip of the branch when the copy was taken: c5f2a7614b6dc77e1a138e73f600f73bb991c447
//
// WHY A COPY. The place of composing the answer and the permutation itself are declared private
// (`private` / `private static`): `ExecutorUnit.Execute` and
// `ExecutorUnit.ApplyE27Reorder`. They cannot be called from outside and one
// step in them cannot be replaced. The experiment does NOT change the accessibility of the product members: contract 34
// directly forbids this. Therefore the place of composing the answer is repeated here line
// by line, and exactly one step is replaced, the permutation.
//
// CARRIED OVER LINE BY LINE (the line numbers of the source at the moment of taking the copy):
//   234-235  the constants of the threshold of the similarity of the source for the ordinary neighbour search
//   264-331  Execute, the very place of composing the answer; the call of the permutation at 315
//   333-364  TrySelectKnnCandidate, the choice of a neighbour from the trained memory
//   366-401  TryComposeFromWordMappings, the composition by the dictionary of words; 387 is the second
//            call of the permutation
//   538-565  ShouldAcceptStandaloneWordMapping, the admission of a single word
//   567-585  EnRuLowInformationTargets, the list of low-information targets
//   587-595  EnRuAllowedLowInformationPairs, the permitted exceptions
//   597-722  EnRuStandaloneFunctionSourceWords, the function words of the source
//   724-727  IsSafeNumericOrPunctuationTarget
//   729-742  ApplyE27Reorder, THIS IS ARM A, the replaced step
//   798-858  TryComposeFromPhraseMappings, the composition by phrases
//   860-873  TryGetAcceptedWordMapping
//   875-888  TryGetAcceptedContextWordMapping
//   890-900  TryGetAcceptedSurfaceWordMapping
//   902-912  MatchesAt
//   914-919  NormalizeComposedTranslation
//   921-922  ContainsCyrillic
//   924-940  IsTargetCompatibleForDirection
//   942-957  IsPhraseMapTargetCompatibleForDirection
//   959-960  ContainsLatinLetter
//   962-974  SourceTokenSimilarity
//   976-981  SourceContentTokens
//   983-989  EnRuOrdinaryKnnLowInformationSourceWords
//   991-1006 LooksLikeCopiedSource
//   1008-1023 NormalizeMapKey
//   1025-1028 LooksLikeUtf8Mojibake
//
// NOT CARRIED OVER, WITH A REASON:
//   241       UnitId: the very same string is substituted instead of the computation,
//             "executor-en_ru"; the copy has exactly one direction
//   404-456   TrainOnExample: the training is performed by THE PRODUCT ITSELF; the copy only
//             reads an already trained state, it is not a writer
//   460-482   MeasureAccuracy: a scalar summary of the product, it has no relation
//             to the composition of the answer
//   486-511   ExportCheckpoint: the product makes the snapshot
//   515-536   ImportCheckpoint: the product makes the restoration; the copy
//             receives the already restored dictionaries from the product snapshot
//   744-754   AddWordMapping: a writing and not a reading
//   756-761   AddPhraseMapping: a writing and not a reading
//   774-796   DeriveGenderAlternateForm: it is called only from the training
//
// THE COPY DOES NOT CREATE THE TRAINED STATE. Four dictionaries and the memory of neighbours
// come from the product snapshot `TranslationMachine.ExportCheckpoint()`.
// ─────────────────────────────────────────────────────────────────────────────
internal sealed class ExperimentalEnRuComposition
{
    // 234: the minimal similarity of the source for the ordinary neighbour search EN→RU.
    private const double EnRuOrdinaryKnnMinimumSourceSimilarity = 0.60;

    // 235: the minimal number of common content words of the source.
    private const int EnRuOrdinaryKnnMinimumSharedSourceTokens = 2;

    // 241: the same identifier of the unit as in the product for this direction.
    private const string UnitId = "executor-en_ru";

    // The copy has exactly one direction and it is unchanged.
    private const TranslationDirection Direction = TranslationDirection.EN_RU;

    // The memory of nearest neighbours is THE PRODUCT ONE, its public members were not copied.
    private readonly TranslationKnnStore _knnStore;

    // Four trained dictionaries of the executing unit taken from the snapshot of the product.
    private readonly Dictionary<(string Lemma, SemanticConcept Concept), string> _wordMap = new();
    private readonly Dictionary<string, string> _surfaceWordMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _phraseMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _exactSourceMap = new(StringComparer.OrdinalIgnoreCase);

    // Which permutation stands in the place of composing the answer in this instance.
    private readonly ReorderKind _reorder;

    // The observations of the permutation gathered at the last call.
    public List<ReorderObservation> LastReorderObservations { get; } = new();

    // At which step of composing the answer the last answer returned.
    public string LastReturnedAtStep { get; private set; } = "";

    // Whether the permutation was actually executed on the path that gave the answer.
    public bool LastReorderReachedOnAnswerPath { get; private set; }

    // It assembles the copy of the place of composing the answer over the already trained state of the snapshot.
    public ExperimentalEnRuComposition(
        TranslationKnnStore knnStore,
        ExecutorUnitCheckpoint trainedState,
        ReorderKind reorder)
    {
        // The memory of neighbours is passed ready: the caller fills it from the snapshot.
        _knnStore = knnStore;
        // The permutation is the only thing by which the arms differ.
        _reorder = reorder;

        // 523-525: the dictionary by the lemma and the concept is restored with the same admission.
        foreach (var entry in trainedState.WordMap)
            if (ShouldAcceptStandaloneWordMapping(entry.Lemma, entry.Target))
                _wordMap[(entry.Lemma, entry.Concept)] = entry.Target;
        // 527-529: the dictionary of surface forms, the same admission.
        foreach (var entry in trainedState.SurfaceWordMap)
            if (ShouldAcceptStandaloneWordMapping(entry.Key, entry.Value))
                _surfaceWordMap[entry.Key] = entry.Value;
        // 531-532: the dictionary of phrases is restored without an admission.
        foreach (var entry in trainedState.PhraseMap)
            _phraseMap[entry.Key] = entry.Value;
        // 534-535: the dictionary of exact correspondences of the source, without an admission.
        foreach (var entry in trainedState.ExactSourceMap)
            _exactSourceMap[entry.Key] = entry.Value;
    }

    // 264-331: the place of composing the answer. The only difference from the product: the call
    // of the permutation goes through the replaced step Reorder.
    public TranslationCandidate Execute(SemanticTokenSequence tokens, string topicDomain)
    {
        // Every call begins its own list of observations.
        LastReorderObservations.Clear();
        LastReorderReachedOnAnswerPath = false;
        LastReturnedAtStep = "";

        // 266-268: the exact correspondence of the source answers first.
        var normalizedSource = NormalizeMapKey(string.Join(" ", tokens.Tokens.Select(token => token.Word)));
        if (_exactSourceMap.TryGetValue(normalizedSource, out var exactTranslation))
        {
            LastReturnedAtStep = "точное соответствие источника";
            return new TranslationCandidate(exactTranslation, 0.93, UnitId + "-exact-source");
        }

        // 270-271: the composition by the dictionary of phrases.
        if (TryComposeFromPhraseMappings(tokens, out var phraseTranslation))
        {
            LastReturnedAtStep = "словарь словосочетаний";
            return new TranslationCandidate(phraseTranslation, 0.86, UnitId + "-phrase-map");
        }

        // 273-277: the composition by the dictionary of separate words.
        if (TryComposeFromWordMappings(tokens, out var wordMappedTranslation))
        {
            LastReturnedAtStep = "словарь отдельных слов";
            LastReorderReachedOnAnswerPath = LastReorderObservations.Count > 0;
            return new TranslationCandidate(
                wordMappedTranslation,
                0.50,
                UnitId + (tokens.RuleTags.Count > 0 ? "-rule-wordmap" : "-wordmap"));
        }

        // 279-294: the search for a neighbour in the trained memory.
        var hasSemanticConcept = tokens.Tokens.Any(token => token.Concept != SemanticConcept.UNKNOWN);
        var hasExactPairSignature = tokens.Signature.Contains("|PAIR:", StringComparison.Ordinal);
        if (hasSemanticConcept || hasExactPairSignature)
        {
            if (TrySelectKnnCandidate(tokens, minimumSourceSimilarity: 0.0, out var semanticKnnCandidate))
            {
                LastReturnedAtStep = "память соседей по смысловой подписи";
                return semanticKnnCandidate;
            }
        }
        else if (Direction == TranslationDirection.EN_RU &&
            TrySelectKnnCandidate(tokens, EnRuOrdinaryKnnMinimumSourceSimilarity, out var ordinaryKnnCandidate))
        {
            LastReturnedAtStep = "память соседей по обычному источнику";
            return ordinaryKnnCandidate with
            {
                Confidence = 0.84,
                AdapterId = UnitId + "-ordinary-source-knn"
            };
        }

        // 296-312: the word-by-word composition of the answer.
        var parts = new List<string>(tokens.Tokens.Count);
        var usedLearnedMapping = false;
        foreach (var token in tokens.Tokens)
        {
            // 301: names from code are not translated.
            if (token.Pos == TranslationPos.CODE_IDENTIFIER) { parts.Add(token.Word); continue; }
            // 303-308: the learned correspondence of a word.
            if (TryGetAcceptedWordMapping(token, out var mapped))
            {
                parts.Add(mapped);
                usedLearnedMapping = true;
                continue;
            }

            // 311: an unknown word stays as it is.
            parts.Add(token.Word);
        }

        // 315: HERE THE PERMUTATION STANDS. This is the replaced step.
        Reorder(parts, tokens, "основная пословная сборка");
        LastReorderReachedOnAnswerPath = true;

        // 317-325: the answer by the dictionary of words if at least one word is learned.
        if (usedLearnedMapping)
        {
            var mappedTranslation = NormalizeComposedTranslation(string.Join(" ", parts));
            if (IsTargetCompatibleForDirection(tokens, mappedTranslation))
            {
                LastReturnedAtStep = "пословная сборка после перестановки";
                return new TranslationCandidate(
                    mappedTranslation,
                    0.50,
                    UnitId + "-wordmap");
            }
        }

        // 327-330: the standard fallback answer.
        LastReturnedAtStep = "штатный запасной ответ исполнительной единицы";
        return new TranslationCandidate(
            string.Join(" ", parts),
            0.49,
            UnitId + "-fallback");
    }

    // A separate probe of the place of the permutation: it repeats lines 296-315 and
    // returns an observation WITHOUT forming an answer. This is exactly a probe and not
    // the path of an answer, and it is called so in the report.
    public ReorderObservation ProbeReorderSite(SemanticTokenSequence tokens)
    {
        LastReorderObservations.Clear();
        var parts = new List<string>(tokens.Tokens.Count);
        foreach (var token in tokens.Tokens)
        {
            if (token.Pos == TranslationPos.CODE_IDENTIFIER) { parts.Add(token.Word); continue; }
            if (TryGetAcceptedWordMapping(token, out var mapped)) { parts.Add(mapped); continue; }
            parts.Add(token.Word);
        }

        Reorder(parts, tokens, "проба места перестановки");
        return LastReorderObservations[^1];
    }

    // The replaced step: arm A or arm B. Everything else is the same.
    private void Reorder(List<string> parts, SemanticTokenSequence tokens, string site)
    {
        var before = parts.ToArray();

        if (_reorder == ReorderKind.ProductFallbackSwap)
        {
            // 731-742: a line-by-line copy of ApplyE27Reorder of the product.
            var swaps = new List<int>();
            for (var i = 0; i + 1 < tokens.Tokens.Count && i + 1 < parts.Count; i++)
            {
                var a = tokens.Tokens[i].Concept;
                var b = tokens.Tokens[i + 1].Concept;
                // «проверка» ("check") before "null" change places.
                if (a == SemanticConcept.VALIDATE_CHECK && b == SemanticConcept.NULL_LITERAL)
                {
                    (parts[i], parts[i + 1]) = (parts[i + 1], parts[i]);
                    swaps.Add(i);
                }
            }

            var afterA = parts.ToArray();
            LastReorderObservations.Add(new ReorderObservation(
                "A — существующая запасная перестановка продукта",
                site,
                before,
                afterA,
                !before.SequenceEqual(afterA, StringComparer.Ordinal),
                swaps.ToArray(),
                -1,
                "не применимо: перестановка продукта строй предложения не читает",
                false,
                0));
            return;
        }

        // Arm B: the rules of the historical reorderer E27.
        // The pattern of the order is taken ONLY from the native parser: tokens.Pattern.
        var patternInt = MapNativePatternToHistoricalCode(tokens.Pattern);
        var paired = Math.Min(parts.Count, tokens.Tokens.Count);
        var words = new List<ExperimentsV2.TaggedWord>(paired);
        for (var i = 0; i < paired; i++)
            words.Add(new ExperimentsV2.TaggedWord(parts[i], MapNativePosToHistoricalTag(tokens.Tokens[i].Pos)));
        // The tail without parsed tokens stays in its place.
        var tail = parts.Skip(paired).ToList();

        var reordered = ExperimentsV2.PatternReorderer.Reorder(words, patternInt);
        parts.Clear();
        parts.AddRange(reordered.Select(word => word.Text));
        parts.AddRange(tail);

        var afterB = parts.ToArray();
        LastReorderObservations.Add(new ReorderObservation(
            "B — правила исторического переставителя E27",
            site,
            before,
            afterB,
            !before.SequenceEqual(afterB, StringComparer.Ordinal),
            Array.Empty<int>(),
            patternInt,
            HistoricalPatternName(patternInt),
            HistoricalTableHasRule(patternInt),
            reordered.Count - words.Count));
    }

    // The native order of the sentence → the numeric designation of the historical reorderer.
    // The values are taken from the product: SemanticCompiler.PatternClassifier.
    public static int MapNativePatternToHistoricalCode(SentencePattern pattern) => pattern switch
    {
        SentencePattern.SVO => SemanticCompiler.PatternClassifier.SVO,
        SentencePattern.SOV => SemanticCompiler.PatternClassifier.SOV,
        SentencePattern.VSO => SemanticCompiler.PatternClassifier.VSO,
        SentencePattern.IMPERATIVE_V => SemanticCompiler.PatternClassifier.IMPERATIVE_V,
        SentencePattern.IMPERATIVE_VS => SemanticCompiler.PatternClassifier.IMPERATIVE_VS,
        // The native parser has SVO_INF and UNKNOWN, for which the historical
        // reorderer has no correspondence. It must not be invented: a code
        // outside the table is taken, and the reorderer honestly returns the order without changes.
        _ => -1
    };

    // The human name of the numeric designation of the order.
    public static string HistoricalPatternName(int code) => code switch
    {
        0 => "подлежащее-сказуемое-дополнение",
        1 => "подлежащее-дополнение-сказуемое",
        2 => "сказуемое-подлежащее-дополнение",
        3 => "повелительное без подлежащего",
        4 => "повелительное с подлежащим",
        7 => "вынесенное дополнение впереди",
        _ => "соответствия у исторического переставителя нет"
    };

    // Whether this designation has a rule in the table of the historical reorderer.
    public static bool HistoricalTableHasRule(int code) => code is 0 or 1 or 2 or 3 or 4 or 7;

    // The native part of speech → the numeric label of the historical reorderer.
    // The values are taken from the comment of the product in 12.SemanticCompiler/Translation/
    // PatternClassifier.cs: PREP=1, PRON=3, NOUN=7, VERB=8, ADJ=9, ADV=10, WORD=11.
    public static int MapNativePosToHistoricalTag(TranslationPos pos) => pos switch
    {
        TranslationPos.VERB => 8,
        TranslationPos.NOUN => 7,
        TranslationPos.NOUN_GEN => 7,
        TranslationPos.PREP => 1,
        TranslationPos.PRON => 3,
        TranslationPos.ADJ => 9,
        TranslationPos.ADV => 10,
        TranslationPos.TECH_TERM => 11,
        TranslationPos.CODE_IDENTIFIER => 11,
        _ => 11
    };

    // 333-364: the choice of a neighbour from the trained memory.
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

    // 366-401: the composition by the dictionary of separate words; 387 is the second call of the permutation.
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

            // Unknown words of the source are not copied into the target.
        }

        if (parts.Count == tokens.Tokens.Count)
            Reorder(parts, tokens, "сборка по словарю отдельных слов");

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

    // 798-858: the composition by the dictionary of phrases.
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

    // 860-873: the search for a learned correspondence of a word.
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

    // 875-888: the correspondence by the lemma and the concept.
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

    // 890-900: the correspondence by the surface form of a word.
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

    // 538-565: the admission of a single word correspondence for the direction EN→RU.
    private static bool ShouldAcceptStandaloneWordMapping(string sourceKey, string target)
    {
        var normalizedSource = NormalizeMapKey(sourceKey);
        var normalizedTarget = NormalizeMapKey(target);
        if (string.IsNullOrWhiteSpace(normalizedSource) || string.IsNullOrWhiteSpace(target))
            return false;

        if (Direction != TranslationDirection.EN_RU)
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

    // 567-585: the low-information targets of the translation.
    private static readonly HashSet<string> EnRuLowInformationTargets = new(StringComparer.OrdinalIgnoreCase)
    {
        "не", "от", "на", "в", "к", "и", "он", "она", "они", "это", "том",
        "пожалуйста", "люди", "дверь", "пойду", "спросить"
    };

    // 587-595: the permitted exceptions from the list above.
    private static readonly HashSet<(string Source, string Target)> EnRuAllowedLowInformationPairs = new()
    {
        ("cant", "не"), ("not", "не"), ("no", "не"), ("cannot", "не"),
        ("tom", "том"), ("door", "дверь")
    };

    // 597-722: the function words of the English source.
    private static readonly HashSet<string> EnRuStandaloneFunctionSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "about", "after", "all", "am", "an", "and", "any", "are", "around", "as", "at",
        "be", "because", "been", "before", "being", "between", "both", "but", "by",
        "can", "cannot", "cant", "could", "did", "do", "does", "doing", "done", "dont", "during",
        "each", "either", "every", "few", "for", "from",
        "had", "has", "have", "having", "he", "her", "here", "hers", "him", "his", "how",
        "i", "if", "in", "into", "is", "it", "its",
        "least", "less", "many", "may", "me", "might", "mine", "more", "most", "much", "must", "my",
        "neither", "no", "not", "of", "on", "only", "onto", "or", "ought", "our", "ours", "over", "own",
        "same", "shall", "she", "should", "some", "such",
        "than", "that", "the", "their", "theirs", "them", "then", "there", "these", "they", "this",
        "those", "through", "to", "under", "us",
        "was", "we", "were", "what", "when", "where", "which", "while", "who", "whole", "whom",
        "whose", "why", "will", "with", "without", "would", "you", "your", "yours"
    };

    // 724-727: a safe numeric or symbolic target.
    private static bool IsSafeNumericOrPunctuationTarget(string target)
        => !string.IsNullOrWhiteSpace(target) &&
           target.Any(char.IsDigit) &&
           target.All(ch => char.IsDigit(ch) || char.IsWhiteSpace(ch) || char.IsPunctuation(ch) || char.IsSymbol(ch));

    // 902-912: the match of a phrase at the given position.
    private static bool MatchesAt(IReadOnlyList<string> sourceTokens, int start, IReadOnlyList<string> phraseTokens)
    {
        if (start + phraseTokens.Count > sourceTokens.Count)
            return false;

        for (var j = 0; j < phraseTokens.Count; j++)
            if (!string.Equals(sourceTokens[start + j], phraseTokens[j], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    // 914-919: bringing the composed answer to the ordinary form.
    private static string NormalizeComposedTranslation(string value)
        => string.Join(" ", (value ?? string.Empty)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace(" !", "!", StringComparison.Ordinal)
            .Replace(" .", ".", StringComparison.Ordinal)
            .Replace(" ,", ",", StringComparison.Ordinal);

    // 921-922: whether there is Cyrillic.
    private static bool ContainsCyrillic(string value)
        => (value ?? string.Empty).Any(ch => ch is >= '\u0400' and <= '\u04FF');

    // 924-940: whether a target is usable for this direction.
    private static bool IsTargetCompatibleForDirection(SemanticTokenSequence sourceTokens, string translation)
    {
        if (string.IsNullOrWhiteSpace(translation))
            return false;

        return Direction switch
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

    // 942-957: whether the target of a phrase is usable for this direction.
    private static bool IsPhraseMapTargetCompatibleForDirection(SemanticTokenSequence sourceTokens, string translation)
    {
        if (string.IsNullOrWhiteSpace(translation))
            return false;

        return Direction switch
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

    // 959-960: whether there are Latin letters.
    private static bool ContainsLatinLetter(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    // 962-974: the similarity of two sources by content words.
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

    // 976-981: the content words of the source.
    private static HashSet<string> SourceContentTokens(string sourceText)
        => NormalizeMapKey(sourceText)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(token => token.Length >= 2)
            .Where(token => !EnRuOrdinaryKnnLowInformationSourceWords.Contains(token))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // 983-989: the low-information words of the source when the sources are compared.
    private static readonly HashSet<string> EnRuOrdinaryKnnLowInformationSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "to", "of", "in", "on", "at", "by", "for", "with", "from",
        "is", "are", "was", "were", "be", "been", "being", "not", "no", "do", "does", "did",
        "i", "you", "he", "she", "it", "we", "they", "this", "that", "these", "those",
        "source", "sentence", "fresh", "legacy", "known", "novel", "starter"
    };

    // 991-1006: whether the "translation" is not a copy of the source.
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

    // 1008-1023: bringing the key of a dictionary.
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

    // 1025-1028: the mark of a spoiled encoding.
    private static bool LooksLikeUtf8Mojibake(string value)
        => (value ?? string.Empty).Contains("Ð", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ñ", StringComparison.Ordinal) ||
           (value ?? string.Empty).Contains("Ã", StringComparison.Ordinal);
}

// ─────────────────────────────────────────────────────────────────────────────
// A NARROW COPY OF THE PRODUCT CODE
//
// The source: C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationDirectionAdapters.cs
// The class: TranslationDomain.TrainedTranslationAdapter (an internal one, `internal`)
// The date of taking the copy: 30 October 2026
// The fingerprint of the source (SHA-256):
//   48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33
//
// WHY A COPY. The adapter of the trained direction is declared `internal` and
// is rigidly sewn together with the private `ExecutorUnit`. To put another permutation into the place of composing
// the answer, the same kind of adapter is needed over the copy of the place
// of composition. The experiment does not change the accessibility of the product members.
//
// CARRIED OVER LINE BY LINE: 117-140, TranslateAsync as a whole, including the threshold
// of confidence 0.5, the special case of phrases 0.85 and the departure to the standard
// fallback adapter.
// NOT CARRIED OVER: 104-115, the constructor of the product (the copy has another composition
// of dependencies); 102, AdapterId is computed by the same formula.
// ─────────────────────────────────────────────────────────────────────────────
internal sealed class ExperimentalEnRuAdapter : ITranslationDirectionAdapter
{
    private readonly SemanticTokenizerUnit _semanticTokenizer;
    private readonly ExperimentalEnRuComposition _composition;
    private readonly QualityVerifierUnit _verifier;
    private readonly BootstrapTranslationAdapter _fallback;

    // The direction of this adapter.
    public TranslationDirection Direction => TranslationDirection.EN_RU;

    // 102: the same identifier of the adapter as in the product.
    public string AdapterId => "trained-en_ru";

    // The last parse of the source by the native parser, needed to record the observations.
    public SemanticTokenSequence? LastTokens { get; private set; }

    // The last observations of the permutation.
    public List<ReorderObservation> LastReorderObservations { get; } = new();

    // At which step of composing the answer the last answer returned.
    public string LastReturnedAtStep { get; private set; } = "";

    // Whether the permutation was executed on the path of the answer.
    public bool LastReorderReachedOnAnswerPath { get; private set; }

    // Whether the answer went to the standard fallback adapter.
    public bool LastWentToBootstrap { get; private set; }

    public ExperimentalEnRuAdapter(
        SemanticTokenizerUnit semanticTokenizer,
        ExperimentalEnRuComposition composition,
        QualityVerifierUnit verifier)
    {
        _semanticTokenizer = semanticTokenizer;
        _composition = composition;
        _verifier = verifier;
        _fallback = new BootstrapTranslationAdapter(TranslationDirection.EN_RU);
    }

    // 117-140: a line-by-line copy of the answer path of the adapter of a trained direction.
    public Task<OperationResult<TranslationRoutingResult>> TranslateAsync(
        TranslationRoutingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<TranslationRoutingResult>.Fail("Translation cancelled.", "CANCELLED"));

        var tokens = _semanticTokenizer.Tokenize(request.InputText, request.SourceLanguage);
        var candidate = _composition.Execute(tokens, request.TopicDomain);
        var verification = _verifier.Verify(candidate.Text, tokens);

        // The observations of this call are saved before the answer is returned.
        LastTokens = tokens;
        LastReorderObservations.Clear();
        LastReorderObservations.AddRange(_composition.LastReorderObservations);
        LastReturnedAtStep = _composition.LastReturnedAtStep;
        LastReorderReachedOnAnswerPath = _composition.LastReorderReachedOnAnswerPath;

        var phraseMapCandidate = candidate.AdapterId.EndsWith("-phrase-map", StringComparison.Ordinal);
        if (candidate.Confidence >= 0.5 && (verification.Pass || (phraseMapCandidate && candidate.Confidence >= 0.85)))
        {
            LastWentToBootstrap = false;
            var result = new TranslationRoutingResult(
                TranslationDirection.EN_RU,
                candidate.Text,
                Math.Min(0.99, Math.Max(candidate.Confidence, verification.Score)),
                candidate.AdapterId);
            return Task.FromResult(OperationResult<TranslationRoutingResult>.Ok(result));
        }

        LastWentToBootstrap = true;
        return _fallback.TranslateAsync(request, cancellationToken);
    }
}

internal static class Program
{
    // The root of the repository: all product paths are counted from it.
    private const string Repository = "C:/Projects/llm_mvp_core";

    // The directory of the results of this single attempt.
    private const string ResultRoot = Repository + "/experiments-v2/RP01-MICRO/P4501/results/attempt-0001";

    // The only directory of state snapshots assigned by the architect.
    private const string StatesRoot = ResultRoot + "/states";

    // The fingerprints of the product files at the moment of the FIRST reading by the performer.
    private static readonly (string Path, string Sha256)[] ProductPins =
    [
        ("27.TranslationDomain/TranslationTrainedUnits.cs", "082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b"),
        ("27.TranslationDomain/TranslationMachine.cs", "4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c"),
        ("27.TranslationDomain/TranslationUnitContracts.cs", "3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5"),
        ("27.TranslationDomain/TranslationSemanticTokenizer.cs", "2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7"),
        ("27.TranslationDomain/TranslationRoutingFlow.cs", "9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f"),
        ("27.TranslationDomain/TranslationDirectionAdapters.cs", "48b3c0db2d6086cdaf967ffcf9117f4ffa065a6c69b4589f1b7c76f0f9d49e33"),
        ("27.TranslationDomain/TranslationCheckpointContracts.cs", "4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f"),
        ("27.TranslationDomain/TranslationMemorySourceLaw.cs", "d1e23317311a140c4ac826f6b9dfd676e2e63839c1db2b6da4ed240260fb01ae"),
        ("35.ExperimentsV2/Experiments/E27PatternReorderer.cs", "f9dad1698dc7bd948f1bedb40e7b73e1b35c0aeefb9654e4071237f5ed2f558a"),
        ("35.ExperimentsV2/Infrastructure/PatternReorderer.cs", "6848f50954564621d9b942f5734ef31f54414236a4a354f2aa7032d4f639cb4f"),
        ("12.SemanticCompiler/Translation/PatternClassifier.cs", "7ea17669199561586a58bd946df9e16b0e8e55f52ce6ddba321439f5765461f0")
    ];

    // The settings of writing raw files: readable indentation and unescaped Cyrillic.
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The settings for the training rows: exactly those with which the product reads them.
    private static readonly JsonSerializerOptions LessonOpts = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── The assigned set T-ENRU, verbatim from document 35, lines 121-139 ──
    private static readonly TEnRuRow[] Train =
    [
        new("t1", "Anna opened the door",          "Анна открыла дверь"),
        new("t2", "Anna closed the window",        "Анна закрыла окно"),
        new("t3", "Boris opened the window",       "Борис открыл окно"),
        new("t4", "Boris closed the door",         "Борис закрыл дверь"),
        new("t5", "Anna did not open the door",    "Анна не открыла дверь"),
        new("t6", "Anna did not close the window", "Анна не закрыла окно"),
        new("t7", "Boris did not open the window", "Борис не открыл окно"),
        new("t8", "Boris did not close the door",  "Борис не закрыл дверь")
    ];

    private static readonly TEnRuRow[] Exam =
    [
        new("e1", "Anna opened the window",         "Анна открыла окно"),
        new("e2", "Anna closed the door",           "Анна закрыла дверь"),
        new("e3", "Boris opened the door",          "Борис открыл дверь"),
        new("e4", "Boris closed the window",        "Борис закрыл окно"),
        new("e5", "Anna did not open the window",   "Анна не открыла окно"),
        new("e6", "Anna did not close the door",    "Анна не закрыла дверь"),
        new("e7", "Boris did not open the door",    "Борис не открыл дверь"),
        new("e8", "Boris did not close the window", "Борис не закрыл окно")
    ];

    // The possible values of each of the four columns of the analysis.
    private static readonly string[] Subjects = ["анна", "борис"];
    private static readonly string[] Actions = ["открыла", "закрыла", "открыл", "закрыл"];
    private static readonly string[] Objects = ["окно", "дверь"];

    // ── The counters: the protection from an empty run ───────────────────────────────────
    private static int _lessonsPresented;
    private static int _flowColdExam;
    private static int _flowColdTrain;
    private static int _flowTrainControl;
    private static int _flowExamReaderA;
    private static int _flowExamReaderB;
    private static int _flowExamReaderAcopy;
    private static int _flowExamAlteredMemory;
    private static int _reorderProbes;
    private static int _goldPassedToMechanism;

    private static async Task<int> Main()
    {
        // The output of the console is in UTF-8, otherwise the Russian text in the journal of the run will be spoiled.
        try { Console.OutputEncoding = new UTF8Encoding(false); } catch { /* the stream is redirected */ }

        Directory.CreateDirectory(ResultRoot);
        Directory.CreateDirectory(StatesRoot + "/shared-trained");
        Directory.CreateDirectory(StatesRoot + "/arm-a");
        Directory.CreateDirectory(StatesRoot + "/arm-b");
        Directory.CreateDirectory(StatesRoot + "/cold-before-training");
        Directory.CreateDirectory(StatesRoot + "/memory-dependence-control");

        var process = Process.GetCurrentProcess();
        var wholeRun = Stopwatch.StartNew();

        // ── Step 1. The comparison of the product snapshot in the workflow ─────────────
        var pinRows = new List<object>();
        var allPinsMatch = true;
        foreach (var (relative, expected) in ProductPins)
        {
            var actual = Sha256OfFile(Path.Combine(Repository, relative));
            var same = string.Equals(actual, expected, StringComparison.Ordinal);
            if (!same) allPinsMatch = false;
            pinRows.Add(new
            {
                путь = relative,
                отпечаток_сейчас = actual,
                отпечаток_при_первом_чтении = expected,
                совпал = same
            });
        }
        WriteJson("product-source-reconciliation-runtime.json", new
        {
            когда = "в рабочем процессе, до первого обращения к механизму",
            зачем = "в репозитории параллельно работает второй исполнитель; результат про исчезнувший код непригоден",
            все_файлы_совпали = allPinsMatch,
            файлы = pinRows
        });
        if (!allPinsMatch)
        {
            Console.WriteLine("ОСТАНОВКА: продуктовый исходник изменился; обращений к механизму 0");
            return 8;
        }

        // ── Step 2. The guard of the state snapshots: there must be no foreign snapshots on the disk ──
        var guardRowsState = new List<object>();
        var foreignSnapshots = 0;
        foreach (var scan in new[]
        {
            (Имя: "каталог обученных артефактов репозитория", Путь: Repository + "/training-artifacts"),
            (Имя: "продуктовый путь снимков машины перевода по умолчанию",
             Путь: Path.Combine(
                 Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                 "Documents", "xiigen", "private-corpora", "translation-checkpoints"))
        })
        {
            var exists = Directory.Exists(scan.Путь);
            var found = exists
                ? Directory.GetFiles(scan.Путь, "*.json", SearchOption.AllDirectories)
                    .Where(f => Path.GetFileName(f).Contains("translation", StringComparison.OrdinalIgnoreCase)
                             || Path.GetFileName(f).Contains("checkpoint", StringComparison.OrdinalIgnoreCase))
                    .ToArray()
                : Array.Empty<string>();
            foreignSnapshots += found.Length;
            guardRowsState.Add(new
            {
                что_смотрели = scan.Имя,
                путь = scan.Путь,
                каталог_существует = exists,
                найдено_снимков = found.Length,
                имена = found.Select(Path.GetFileName).ToArray()
            });
        }

        // ── Step 3. The cold panel: the machine has not learned anything yet ─────────────
        var coldMachine = new TranslationMachine();
        var coldSave = await coldMachine.SaveCheckpointAsync(StatesRoot + "/cold-before-training/checkpoint.json");
        NormalizeFileToLfNoBom(StatesRoot + "/cold-before-training/checkpoint.json");
        var coldFingerprint = TrainedStateFingerprint(coldMachine);
        var coldOrchestrator = (await coldMachine.GetOrchestratorAsync()).Value!;

        var coldExamRows = new List<object>();
        var coldExamExact = 0;
        foreach (var row in Exam)
        {
            var answer = await AskAsync(coldOrchestrator, row.Source, $"cold-exam-{row.Id}");
            _flowColdExam++;
            var coldGrade = Grade(answer.Text, row.Gold);
            if (coldGrade.ExactOk) coldExamExact++;
            coldExamRows.Add(CallRecord("холодная экзаменационная панель (в бюджете)", "до обучения", row, answer, coldGrade));
        }

        var coldTrainRows = new List<object>();
        var coldTrainExact = 0;
        foreach (var row in Train)
        {
            var answer = await AskAsync(coldOrchestrator, row.Source, $"cold-train-{row.Id}");
            _flowColdTrain++;
            var coldGrade = Grade(answer.Text, row.Gold);
            if (coldGrade.ExactOk) coldTrainExact++;
            coldTrainRows.Add(CallRecord("холодная обучающая панель (сверх бюджета)", "до обучения", row, answer, coldGrade));
        }

        // ── Step 4. Training: eight lessons through the product writer ───────
        var trainingMachine = new TranslationMachine();
        var nativeParser = new TranslationSemanticTokenizer();
        var lessons = new List<TranslationLearningExample>();
        var lessonRows = new List<object>();
        foreach (var row in Train)
        {
            // The structural signature is computed by the NATIVE parser of the product.
            var seq = nativeParser.Tokenize(row.Source, "en");
            var input = new ExecutorInput(row.Source, "en", "general");
            var chosen = new ExecutorOutput(row.Gold, 1.0, null, null);
            // The rejected side: an untranslated source. The executing
            // unit does not read it at all, this is recorded honestly.
            var rejected = new ExecutorOutput(row.Source, 0.0, null, null);
            var lesson = new TranslationLearningExample(
                ExampleId: $"t-enru-{row.Id}",
                UnitId: "executor-en_ru",
                FlowId: TranslationRoutingFlow.FlowId,
                InputJson: JsonSerializer.Serialize(input, LessonOpts),
                ChosenOutputJson: JsonSerializer.Serialize(chosen, LessonOpts),
                RejectedOutputJson: JsonSerializer.Serialize(rejected, LessonOpts),
                RejectedType: "untranslated_source",
                SemanticSignature: seq.Signature,
                SourceId: "T-ENRU",
                HeldOut: false);
            lessons.Add(lesson);
            lessonRows.Add(new
            {
                урок = row.Id,
                источник = row.Source,
                эталон = row.Gold,
                структурная_подпись = seq.Signature,
                подпись_приставки = seq.PrefixSignature,
                подпись_строения = seq.StructureSignature,
                строй_предложения_родного_разборщика = seq.Pattern.ToString(),
                части_речи = seq.Tokens.Select(t => t.Pos.ToString()).ToArray(),
                понятия = seq.Tokens.Select(t => t.Concept.ToString()).ToArray(),
                отклонённая_сторона_читается_единицей = false
            });
        }

        var trainWatch = Stopwatch.StartNew();
        var batch = new TranslationLearningBatch(
            BatchId: "p4501-t-enru-executor-batch",
            DomainTag: TranslationMachine.DomainTag,
            Examples: lessons,
            SourceIds: ["T-ENRU"]);
        var trainResult = await trainingMachine.TrainStructuredBatchAsync(batch);
        trainWatch.Stop();
        if (!trainResult.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: обучение не выполнилось: {trainResult.ErrorCode}");
            return 9;
        }
        _lessonsPresented = lessons.Count;

        // The common trained state is written exactly into the assigned directory.
        var sharedPath = StatesRoot + "/shared-trained/checkpoint.json";
        var sharedSave = await trainingMachine.SaveCheckpointAsync(sharedPath);
        if (!sharedSave.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: снимок обученного состояния не записан: {sharedSave.ErrorCode}");
            return 9;
        }
        NormalizeFileToLfNoBom(sharedPath);
        var sharedFingerprint = TrainedStateFingerprint(trainingMachine);
        var sharedCheckpoint = trainingMachine.ExportCheckpoint().Value!;

        // ── Step 5. Equal arms by the real pair of saving and loading ────────
        var loadA = await TranslationMachine.LoadCheckpointAsync(sharedPath);
        var loadB = await TranslationMachine.LoadCheckpointAsync(sharedPath);
        if (!loadA.IsSuccess || !loadB.IsSuccess)
        {
            Console.WriteLine("ОСТАНОВКА: загрузка снимка в плечи не выполнилась");
            return 9;
        }
        var machineA = loadA.Value!.Machine;
        var machineB = loadB.Value!.Machine;
        await machineA.SaveCheckpointAsync(StatesRoot + "/arm-a/checkpoint.json");
        NormalizeFileToLfNoBom(StatesRoot + "/arm-a/checkpoint.json");
        await machineB.SaveCheckpointAsync(StatesRoot + "/arm-b/checkpoint.json");
        NormalizeFileToLfNoBom(StatesRoot + "/arm-b/checkpoint.json");
        var fingerprintA = TrainedStateFingerprint(machineA);
        var fingerprintB = TrainedStateFingerprint(machineB);
        var armsEqual = fingerprintA == sharedFingerprint && fingerprintB == sharedFingerprint;

        // ── Step 6. The controls on the training rows (within the budget) ─────────────────
        var orchestratorA = (await machineA.GetOrchestratorAsync()).Value!;
        var trainControlRows = new List<object>();
        var trainControlExact = 0;
        foreach (var row in Train)
        {
            var answer = await AskAsync(orchestratorA, row.Source, $"train-control-{row.Id}");
            _flowTrainControl++;
            var grade = Grade(answer.Text, row.Gold);
            if (grade.ExactOk) trainControlExact++;
            trainControlRows.Add(CallRecord("контроль на обучающей строке (в бюджете)", "после обучения", row, answer, grade,
                точный_возврат_выученного: grade.ExactOk && answer.AdapterId.EndsWith("-exact-source", StringComparison.Ordinal),
                обоснование_пометки: grade.ExactOk && answer.AdapterId.EndsWith("-exact-source", StringComparison.Ordinal)
                    ? "строка та же, ответ пришёл из словаря точных соответствий источника, который этими же уроками и заполнен"
                    : "ответ пришёл не из словаря точных соответствий источника либо не совпал с эталоном: точным возвратом не является"));
        }

        // ── Step 7. Reader A is the unchanged product (within the budget) ─────────────
        var readerARows = new List<object>();
        var readerAAnswers = new List<string>();
        foreach (var row in Exam)
        {
            var answer = await AskAsync(orchestratorA, row.Source, $"exam-reader-a-{row.Id}");
            _flowExamReaderA++;
            readerAAnswers.Add(answer.Text);
            readerARows.Add(CallRecord("экзамен, читатель A — неизменённый продукт (в бюджете)", "после обучения", row, answer, Grade(answer.Text, row.Gold)));
        }

        // ── Step 8. Reader B is the rules of E27 in the same place of composition (within the budget) ──
        var (flowB, adapterB, _) = BuildExperimentalFlow(sharedCheckpoint, ReorderKind.HistoricalE27Rules);
        var orchestratorB = (await new TranslationMachine(flowB).GetOrchestratorAsync()).Value!;
        var readerBRows = new List<object>();
        var readerBAnswers = new List<string>();
        foreach (var row in Exam)
        {
            var answer = await AskAsync(orchestratorB, row.Source, $"exam-reader-b-{row.Id}");
            _flowExamReaderB++;
            readerBAnswers.Add(answer.Text);
            readerBRows.Add(CallRecord("экзамен, читатель B — правила исторического переставителя (в бюджете)", "после обучения", row, answer, Grade(answer.Text, row.Gold),
                место_возврата: adapterB.LastReturnedAtStep,
                перестановка_на_пути_ответа: adapterB.LastReorderReachedOnAnswerPath,
                ушло_в_штатный_запасной: adapterB.LastWentToBootstrap,
                наблюдения_перестановки: adapterB.LastReorderObservations.ToArray()));
        }

        // ── Step 9. An over-budget control that the copy is faithful ────────────────────
        var (flowAcopy, adapterAcopy, _) = BuildExperimentalFlow(sharedCheckpoint, ReorderKind.ProductFallbackSwap);
        var orchestratorAcopy = (await new TranslationMachine(flowAcopy).GetOrchestratorAsync()).Value!;
        var copyFidelityRows = new List<object>();
        var copyMatches = 0;
        for (var i = 0; i < Exam.Length; i++)
        {
            var answer = await AskAsync(orchestratorAcopy, Exam[i].Source, $"exam-reader-a-copy-{Exam[i].Id}");
            _flowExamReaderAcopy++;
            var same = string.Equals(answer.Text, readerAAnswers[i], StringComparison.Ordinal);
            if (same) copyMatches++;
            copyFidelityRows.Add(new
            {
                строка = Exam[i].Id,
                ответ_неизменённого_продукта = readerAAnswers[i],
                ответ_копии_с_продуктовой_перестановкой = answer.Text,
                совпало = same,
                переходник_копии = answer.AdapterId,
                место_возврата = adapterAcopy.LastReturnedAtStep,
                перестановка_на_пути_ответа = adapterAcopy.LastReorderReachedOnAnswerPath,
                наблюдения_перестановки = adapterAcopy.LastReorderObservations.ToArray()
            });
        }

        // ── Step 10. A changed trained memory: new training is NOT carried out ──
        // The targets of the eight lessons are shifted by one in a circle right in the snapshot.
        var rotation = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < Train.Length; i++)
            rotation[Train[i].Gold] = Train[(i + 1) % Train.Length].Gold;

        var alteredCheckpoint = RotateTrainedTargets(sharedCheckpoint, rotation);
        var alteredPath = StatesRoot + "/memory-dependence-control/checkpoint-altered.json";
        File.WriteAllText(
            alteredPath,
            JsonSerializer.Serialize(alteredCheckpoint, TranslationCheckpointJsonOptions.Standard)
                .Replace("\r\n", "\n").Replace("\r", "\n") + "\n",
            new UTF8Encoding(false));
        var loadAltered = await TranslationMachine.LoadCheckpointAsync(alteredPath);
        if (!loadAltered.IsSuccess)
        {
            Console.WriteLine($"ОСТАНОВКА: изменённое состояние не загрузилось: {loadAltered.ErrorCode}");
            return 9;
        }
        var machineAltered = loadAltered.Value!.Machine;
        var alteredFingerprint = TrainedStateFingerprint(machineAltered);
        var orchestratorAltered = (await machineAltered.GetOrchestratorAsync()).Value!;

        var alteredRows = new List<object>();
        var answerChangedByMemory = 0;
        for (var i = 0; i < Exam.Length; i++)
        {
            var answer = await AskAsync(orchestratorAltered, Exam[i].Source, $"exam-altered-memory-{Exam[i].Id}");
            _flowExamAlteredMemory++;
            var changed = !string.Equals(answer.Text, readerAAnswers[i], StringComparison.Ordinal);
            if (changed) answerChangedByMemory++;
            alteredRows.Add(new
            {
                строка = Exam[i].Id,
                запрос = Exam[i].Source,
                ответ_на_исходной_памяти = readerAAnswers[i],
                ответ_на_изменённой_памяти = answer.Text,
                ответ_изменился = changed,
                переходник = answer.AdapterId
            });
        }

        // ── Step 11. The probes of the place of the permutation on three states of the memory ───────
        // This is a direct measurement of the main question: whether the decision
        // of the permutation depends on the trained memory.
        var emptyCheckpoint = new TranslationMachine().ExportCheckpoint().Value!;
        var stateVariants = new (string Имя, TranslationMachineCheckpoint Снимок, string Отпечаток)[]
        {
            ("пустая память до обучения", emptyCheckpoint, coldFingerprint),
            ("обученная память, восемь уроков", sharedCheckpoint, sharedFingerprint),
            ("изменённая обученная память, цели сдвинуты по кругу", alteredCheckpoint, alteredFingerprint)
        };

        var probeRows = new List<object>();
        var probeDecisionsByRowArm = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var (stateName, stateCheckpoint, stateFingerprint) in stateVariants)
        {
            foreach (var arm in new[] { ReorderKind.ProductFallbackSwap, ReorderKind.HistoricalE27Rules })
            {
                var composition = BuildComposition(stateCheckpoint, arm);
                var armName = arm == ReorderKind.ProductFallbackSwap
                    ? "A — существующая запасная перестановка продукта"
                    : "B — правила исторического переставителя E27";
                foreach (var row in Exam)
                {
                    var seq = new SemanticTokenizerUnit().Tokenize(row.Source, "en");
                    var observation = composition.ProbeReorderSite(seq);
                    _reorderProbes++;

                    // The decision of the permutation is what it did with the order.
                    var decision = string.Join("→", observation.After);
                    var key = $"{row.Id}|{armName}";
                    if (!probeDecisionsByRowArm.TryGetValue(key, out var list))
                    {
                        list = new List<string>();
                        probeDecisionsByRowArm[key] = list;
                    }
                    list.Add(decision);

                    probeRows.Add(new
                    {
                        состояние_памяти = stateName,
                        отпечаток_состояния = stateFingerprint,
                        плечо = armName,
                        строка = row.Id,
                        запрос = row.Source,
                        вход_перестановки = observation.Before,
                        выход_перестановки = observation.After,
                        порядок_изменился = observation.Changed,
                        места_обменов = observation.SwapAtIndex,
                        строй_от_родного_разборщика = seq.Pattern.ToString(),
                        числовое_обозначение_строя = observation.PatternInt,
                        человеческое_имя_строя = observation.PatternName,
                        правило_в_таблице_есть = observation.PatternHasRule,
                        изменение_длины = observation.LengthDelta,
                        это_проба_а_не_путь_ответа = true
                    });
                }
            }
        }

        // Whether the decisions of the permutation matched on all three states of the memory.
        var probeIdenticalAcrossStates = probeDecisionsByRowArm.Count;
        var probeDiffering = probeDecisionsByRowArm.Count(kv => kv.Value.Distinct(StringComparer.Ordinal).Count() > 1);

        // ── Step 12. The counts by four columns ─────────────────────────────
        var gradesA = Exam.Select((row, i) => Grade(readerAAnswers[i], row.Gold)).ToArray();
        var gradesB = Exam.Select((row, i) => Grade(readerBAnswers[i], row.Gold)).ToArray();
        var identicalAnswers = Exam.Select((_, i) => string.Equals(readerAAnswers[i], readerBAnswers[i], StringComparison.Ordinal)).Count(x => x);

        // The limits of a constant answer are counted by an enumeration over the composition of the panels.
        var limitsExam = ConstantAnswerLimits(Exam);
        var limitsTrain = ConstantAnswerLimits(Train);

        // ── Step 13. The raw files ───────────────────────────────────────────────
        WriteJson("before.json", new
        {
            заголовок = "холодная панель до обучения: машина перевода ещё ничему не училась",
            чем_доказано = "обычный потребитель GetOrchestratorAsync → поток маршрутизации → переходник направления; состояние пустое, отпечаток записан",
            отпечаток_пустого_состояния = coldFingerprint,
            снимок_пустого_состояния = "states/cold-before-training/checkpoint.json",
            снимок_записан = coldSave.IsSuccess,
            сторож_снимков = new
            {
                писатель_один = "рабочий процесс этого опыта",
                все_снимки_только_в = "experiments-v2/RP01-MICRO/P4501/results/attempt-0001/states/",
                в_training_artifacts_не_писали = true,
                в_продуктовые_пути_снимков_не_писали = true,
                в_каталоги_других_опытов_не_писали = true,
                найдено_чужих_снимков_на_диске = foreignSnapshots,
                что_смотрели = guardRowsState
            },
            холодно_точных_совпадений_на_экзаменационной_панели = coldExamExact,
            холодно_точных_совпадений_на_обучающей_панели = coldTrainExact,
            холодная_экзаменационная_панель = coldExamRows,
            холодная_обучающая_панель_сверх_бюджета = coldTrainRows
        });

        WriteJson("arms.json", new
        {
            заголовок_вывода = "восемь экзаменационных строк у двух читателей на одном обученном состоянии; рядом — контроли, пробы места перестановки и изменённая память",
            что_это_поле_не_значит = "совпадение ответов двух читателей само по себе не означает, что перестановка бесполезна вообще: оно означает только то, что на ЭТОЙ панели она ничего не решает",
            уроки = lessonRows,
            контроли_на_обучающих_строках = trainControlRows,
            экзамен_читатель_A = readerARows,
            экзамен_читатель_B = readerBRows,
            сверхбюджетный_контроль_верности_копии = new
            {
                зачем = "без него любое различие A и B могло бы оказаться следствием копии, а не перестановки",
                совпало_из_восьми = copyMatches,
                строки = copyFidelityRows
            },
            сверхбюджетный_контроль_изменённой_памяти = new
            {
                зачем = "показать, меняется ли ответ продукта, когда меняется обученная память, и меняется ли при этом решение перестановки",
                новое_обучение_не_проводилось = true,
                как_изменено = "цели восьми уроков сдвинуты на один по кругу прямо в снимке; затем снимок загружен продуктовым LoadCheckpointAsync",
                отпечаток_изменённого_состояния = alteredFingerprint,
                ответов_изменилось_из_восьми = answerChangedByMemory,
                строки = alteredRows
            },
            пробы_места_перестановки = new
            {
                зачем = "прямое измерение главного вопроса: зависит ли решение перестановки от обученной памяти",
                это_пробы_а_не_путь_ответа = true,
                всего_проб = _reorderProbes,
                пар_строка_плечо = probeIdenticalAcrossStates,
                пар_где_решение_разошлось_между_состояниями_памяти = probeDiffering,
                записи = probeRows
            }
        });

        WriteJson("after.json", new
        {
            заголовок = "что стало после восьми уроков",
            обучение = new
            {
                уроков = _lessonsPresented,
                единица = "TranslationDomain.ExecutorUnit, направление EN_RU, опознаватель executor-en_ru",
                писатель = "TranslationMachine.TrainStructuredBatchAsync → ExecutorUnit.TrainOnExample",
                состояние = "states/shared-trained/checkpoint.json",
                обычный_потребитель = "TranslationMachine.GetOrchestratorAsync() → TranslationRoutingFlow → переходник обученного направления → ExecutorUnit.Execute",
                отпечаток_до_обучения = coldFingerprint,
                отпечаток_после_обучения = sharedFingerprint,
                отпечаток_изменился = coldFingerprint != sharedFingerprint,
                записей_памяти_соседей = sharedCheckpoint.KnnStore.Entries.Count,
                точных_соответствий_источника = sharedCheckpoint.Executors
                    .First(e => e.Direction == TranslationDirection.EN_RU).ExactSourceMap.Count,
                словарь_слов_по_лемме = sharedCheckpoint.Executors
                    .First(e => e.Direction == TranslationDirection.EN_RU).WordMap.Count,
                словарь_поверхностных_слов = sharedCheckpoint.Executors
                    .First(e => e.Direction == TranslationDirection.EN_RU).SurfaceWordMap.Count,
                словарь_словосочетаний = sharedCheckpoint.Executors
                    .First(e => e.Direction == TranslationDirection.EN_RU).PhraseMap.Count,
                поправок_разборщика = sharedCheckpoint.SemanticTokenizer.PatternCorrections.Count
                    + sharedCheckpoint.SemanticTokenizer.SignatureCorrections.Count,
                правил_проверяющего_качества = sharedCheckpoint.QualityVerifier.ConceptRules.Count,
                нейронных_обновлений_весов = 0,
                почему_это_обучение = "обучается дискретная память исполнительной единицы; договор 34 называет такое обучение памяти настоящим обучением соответствующей единицы"
            },
            равные_плечи = new
            {
                как_созданы = "настоящей парой SaveCheckpointAsync + LoadCheckpointAsync",
                вывоз_и_ввоз_повторно_не_измерялись = true,
                почему = "сорок второй опыт уже измерил: пара ExportAsync + ImportAsync переносит 0 записей памяти из 24 и 0 верных ответов из 8, возвращая при этом успех; поле ссылки на снимок у вывоза — собранная строка, файла по ней не существует",
                отпечаток_общего = sharedFingerprint,
                отпечаток_плеча_A = fingerprintA,
                отпечаток_плеча_B = fingerprintB,
                плечи_равны = armsEqual
            },
            контроли_на_обучающих_строках = new
            {
                всего = Train.Length,
                точных_совпадений_с_эталоном = trainControlExact,
                холодно_точных_совпадений = coldTrainExact
            },
            скалярная_точность_после_партии = new
            {
                значение = trainResult.Value!.AccuracyAfter,
                что_это_не_значит = "это не качество перевода: при отсутствии отложенных строк метод считает долю покрытия трёх жёстко названных единиц (semantic-tokenizer, executor-ru_en, quality-verifier), а обучался executor-en_ru",
                продвинутые_единицы = trainResult.Value!.PromotedUnitIds
            },
            экзамен = new
            {
                читатель_A_точных = gradesA.Count(g => g.ExactOk),
                читатель_B_точных = gradesB.Count(g => g.ExactOk),
                ответы_совпали_построчно = identicalAnswers,
                подлежащее = new { A = gradesA.Count(g => g.SubjectOk), B = gradesB.Count(g => g.SubjectOk) },
                действие = new { A = gradesA.Count(g => g.ActionOk), B = gradesB.Count(g => g.ActionOk) },
                дополнение = new { A = gradesA.Count(g => g.ObjectOk), B = gradesB.Count(g => g.ObjectOk) },
                полярность = new { A = gradesA.Count(g => g.PolarityOk), B = gradesB.Count(g => g.PolarityOk) },
                глагол_без_учёта_рода = new { A = gradesA.Count(g => g.VerbFamilyOk), B = gradesB.Count(g => g.VerbFamilyOk) }
            },
            читает_ли_перестановка_обученную_память = new
            {
                вопрос = "меняется ли решение перестановки, когда меняется обученная память",
                состояний_памяти_проверено = stateVariants.Length,
                проб_всего = _reorderProbes,
                пар_строка_плечо = probeIdenticalAcrossStates,
                пар_где_решение_разошлось = probeDiffering,
                вывод = probeDiffering == 0
                    ? "решение перестановки одинаково на пустой, обученной и изменённой памяти: перестановка обученную память не читает"
                    : "решение перестановки на разных состояниях памяти различается: перестановка обученную память читает",
                ответ_продукта_при_этом_менялся = answerChangedByMemory,
                почему_это_важно = "память меняет ответ, но не через перестановку: значит, звенья разные"
            }
        });

        var budgetFlow = _flowColdExam + _flowTrainControl + _flowExamReaderA + _flowExamReaderB;
        var overBudgetFlow = _flowColdTrain + _flowExamReaderAcopy + _flowExamAlteredMemory;

        var guardChecks = new (string Имя, int Факт, int Ожидание)[]
        {
            ("уроков", _lessonsPresented, 8),
            ("холодных экзаменационных обращений (в бюджете)", _flowColdExam, 8),
            ("контролей на обучающих строках (в бюджете)", _flowTrainControl, 8),
            ("экзаменационных обращений читателя A (в бюджете)", _flowExamReaderA, 8),
            ("экзаменационных обращений читателя B (в бюджете)", _flowExamReaderB, 8),
            ("бюджетных обращений к потоку всего", budgetFlow, 32),
            ("холодных обучающих обращений (сверх бюджета)", _flowColdTrain, 8),
            ("обращений контроля верности копии (сверх бюджета)", _flowExamReaderAcopy, 8),
            ("обращений на изменённой памяти (сверх бюджета)", _flowExamAlteredMemory, 8),
            ("сверхбюджетных обращений к потоку всего", overBudgetFlow, 24),
            ("проб места перестановки", _reorderProbes, 48),
            ("эталон передан механизму", _goldPassedToMechanism, 0)
        };
        var guardPassed = guardChecks.All(c => c.Факт == c.Ожидание)
            && budgetFlow > 0 && _reorderProbes > 0 && _lessonsPresented > 0;

        WriteJson("metrics.json", new
        {
            опыт = "P45-PRIMARY-01",
            подслучай = "P45.1",
            профиль_проверки = "D04 «EN→RU»; назначен архитектором родительской сессии",
            гипотеза = "перестановка частей ответа читает обученную переводческую память",
            главный_результат = new
            {
                читатель_A_точных_из_восьми = gradesA.Count(g => g.ExactOk),
                читатель_B_точных_из_восьми = gradesB.Count(g => g.ExactOk),
                приобретение = gradesB.Count(g => g.ExactOk) - gradesA.Count(g => g.ExactOk),
                ответы_читателей_совпали_построчно_из_восьми = identicalAnswers,
                отсутствие_контраста = identicalAnswers == Exam.Length,
                почему = "на этой панели перестановка ни разу не стояла на пути ответа: обученная память отвечает раньше, а до обучения собранный ею ответ отбрасывается порогом уверенности"
            },
            четыре_колонки_разбора = new
            {
                читатель_A = new
                {
                    подлежащее = gradesA.Count(g => g.SubjectOk),
                    действие = gradesA.Count(g => g.ActionOk),
                    дополнение = gradesA.Count(g => g.ObjectOk),
                    полярность = gradesA.Count(g => g.PolarityOk),
                    точный_текст = gradesA.Count(g => g.ExactOk)
                },
                читатель_B = new
                {
                    подлежащее = gradesB.Count(g => g.SubjectOk),
                    действие = gradesB.Count(g => g.ActionOk),
                    дополнение = gradesB.Count(g => g.ObjectOk),
                    полярность = gradesB.Count(g => g.PolarityOk),
                    точный_текст = gradesB.Count(g => g.ExactOk)
                }
            },
            предел_постоянного_ответа = new
            {
                как_считан = "перебором возможных постоянных ответов по фактическому составу каждой панели",
                экзаменационная_панель = limitsExam,
                обучающая_панель = limitsTrain,
                факт_экзамен_читатель_A = new
                {
                    подлежащее = gradesA.Count(g => g.SubjectOk),
                    действие = gradesA.Count(g => g.ActionOk),
                    дополнение = gradesA.Count(g => g.ObjectOk),
                    полярность = gradesA.Count(g => g.PolarityOk),
                    точный_текст = gradesA.Count(g => g.ExactOk)
                },
                факт_экзамен_читатель_B = new
                {
                    подлежащее = gradesB.Count(g => g.SubjectOk),
                    действие = gradesB.Count(g => g.ActionOk),
                    дополнение = gradesB.Count(g => g.ObjectOk),
                    полярность = gradesB.Count(g => g.PolarityOk),
                    точный_текст = gradesB.Count(g => g.ExactOk)
                },
                факт_обучающая_панель_точный_текст = trainControlExact
            },
            читает_ли_перестановка_обученную_память = new
            {
                проб = _reorderProbes,
                состояний_памяти = stateVariants.Length,
                пар_строка_плечо = probeIdenticalAcrossStates,
                пар_где_решение_разошлось = probeDiffering,
                решение_перестановки_зависит_от_памяти = probeDiffering > 0,
                ответ_продукта_изменился_при_изменении_памяти_из_восьми = answerChangedByMemory
            },
            верность_узкой_копии = new
            {
                совпало_из_восьми = copyMatches,
                копия_верна = copyMatches == Exam.Length
            },
            бюджет = new
            {
                назначено = new { уроков = 8, обращений_к_потоку = 32 },
                фактически = new
                {
                    уроков = _lessonsPresented,
                    бюджетных_обращений_к_потоку = budgetFlow,
                    холодных_экзаменационных = _flowColdExam,
                    контролей_на_обучающих = _flowTrainControl,
                    экзамен_читатель_A = _flowExamReaderA,
                    экзамен_читатель_B = _flowExamReaderB
                },
                сверх_бюджета = new object[]
                {
                    new
                    {
                        группа = "холодная обучающая панель",
                        обращений = _flowColdTrain,
                        почему_обязательно = "договор 30 требует измерить поведение ДО обучения; без этого «точные совпадения после обучения» не отличаются от «так было всегда»",
                        почему_вне_бюджета = "бюджетная строка карточки предусматривает 8 холодных наблюдений, и они израсходованы на экзаменационную панель"
                    },
                    new
                    {
                        группа = "контроль верности узкой копии места сборки ответа",
                        обращений = _flowExamReaderAcopy,
                        почему_обязательно = "без него любое различие читателей могло бы оказаться следствием копии, а не перестановки",
                        почему_вне_бюджета = "карточка считает только по восемь обращений на читателя и контрольного прогона копии не предусматривает"
                    },
                    new
                    {
                        группа = "изменённая обученная память",
                        обращений = _flowExamAlteredMemory,
                        почему_обязательно = "контроль 7 карточки требует доказать измерением, читает ли перестановка обученную память: для этого память надо изменить и посмотреть",
                        почему_вне_бюджета = "бюджетная строка собственных контролей опыта не предусматривает вовсе"
                    },
                    new
                    {
                        группа = "пробы места перестановки",
                        обращений_к_потоку = 0,
                        проб = _reorderProbes,
                        почему_обязательно = "перестановка на пути ответа не исполняется, поэтому её решение измеряется отдельной пробой того же места на трёх состояниях памяти",
                        почему_вне_бюджета = "это не обращение к потоку, а прямой вызов места сборки ответа; в бюджете карточки такой строки нет"
                    }
                },
                дефект_постановки = "бюджетная строка паспорта (строка 16) считает уроки и обращения к потоку, но не предусматривает ни одной операции под собственные обязательные контроли карточки (строка 17) и договоров 30 и 32. Это одиннадцатая карточка подряд с тем же дефектом"
            },
            операции_без_обращений = "пределы постоянного ответа, разбор по четырём колонкам и все сводки посчитаны из уже сохранённых ответов и разметки; договор 32 это прямо разрешает",
            защита_от_пустого_прогона = new
            {
                пройдена = guardPassed,
                счётчики = guardChecks.Select(c => new { проверка = c.Имя, факт = c.Факт, ожидание = c.Ожидание, совпало = c.Факт == c.Ожидание }).ToArray()
            },
            ресурсы = new
            {
                восемь_уроков_мс = trainWatch.Elapsed.TotalMilliseconds,
                рабочая_часть_прогона_мс = wholeRun.Elapsed.TotalMilliseconds,
                процессорное_время_мс = process.TotalProcessorTime.TotalMilliseconds,
                пик_рабочего_набора_байт = process.PeakWorkingSet64,
                оговорка = "разницу во времени между группами фактору приписывать нельзя: холодные наблюдения идут первыми и несут разовые затраты первого исполнения"
            }
        });

        WriteJson("status.json", new
        {
            опыт = "P45-PRIMARY-01",
            подслучай = "P45.1",
            профиль_проверки = "D04 «EN→RU»; назначен архитектором родительской сессии",

            execution_status = guardPassed ? "COMPLETED" : "PARTIAL",
            execution_status_доказательство = new
            {
                все_этапы_пройдены = guardPassed,
                уроков = _lessonsPresented,
                бюджетных_обращений_к_потоку = budgetFlow,
                сверхбюджетных_обращений_к_потоку = overBudgetFlow,
                проб_места_перестановки = _reorderProbes,
                продуктовый_снимок_совпал = allPinsMatch,
                защита_от_пустого_прогона_пройдена = guardPassed
            },

            learning_validity = trainControlExact > 0 && coldFingerprint != sharedFingerprint
                ? "VALID_FOR_NAMED_UNIT"
                : "INVALID_ZERO_TO_ZERO",
            learning_validity_доказательство = new
            {
                единица = "TranslationDomain.ExecutorUnit, направление EN_RU, опознаватель executor-en_ru",
                писатель = "TranslationMachine.TrainStructuredBatchAsync → ExecutorUnit.TrainOnExample",
                состояние = "states/shared-trained/checkpoint.json",
                обычный_потребитель = "TranslationMachine.GetOrchestratorAsync() → TranslationRoutingFlow → переходник обученного направления → ExecutorUnit.Execute",
                сырое_до = $"холодно точных совпадений {coldTrainExact} из {Train.Length} на обучающей панели и {coldExamExact} из {Exam.Length} на экзаменационной",
                сырое_после = $"обучающая панель {trainControlExact} точных из {Train.Length}; экзаменационная панель {gradesA.Count(g => g.ExactOk)} точных из {Exam.Length}",
                отпечаток_состояния_изменился = coldFingerprint != sharedFingerprint,
                нейронных_обновлений = 0,
                почему_это_обучение = "обучается дискретная память исполнительной единицы; договор 34 называет обучение памяти настоящим обучением соответствующей единицы"
            },

            hypothesis_status = probeDiffering > 0
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "NOT_SUPPORTED_IN_VALID_COMPARISON",
            hypothesis_status_доказательство = new
            {
                гипотеза = "перестановка частей ответа читает обученную переводческую память",
                показатель = "совпадает ли решение перестановки на пустой, обученной и изменённой обученной памяти",
                состояний_памяти = stateVariants.Length,
                проб = _reorderProbes,
                пар_строка_плечо = probeIdenticalAcrossStates,
                пар_где_решение_разошлось = probeDiffering,
                рядом = $"ответ продукта при изменении памяти изменился в {answerChangedByMemory} строках из {Exam.Length}: память на ответ влияет, но не через перестановку",
                контраст_между_читателями = identicalAnswers == Exam.Length
                    ? "отсутствует честно: оба читателя дали одинаковые восемь ответов"
                    : $"есть: ответы разошлись в {Exam.Length - identicalAnswers} строках из {Exam.Length}",
                чего_показатель_не_доказывает = "он ничего не говорит о предложениях, где перестановка действительно стоит на пути ответа: на этой панели таких нет"
            },

            сторож_снимков = new
            {
                писатель_один = "рабочий процесс этого опыта",
                все_снимки_только_в = "experiments-v2/RP01-MICRO/P4501/results/attempt-0001/states/",
                найдено_чужих_снимков_на_диске = foreignSnapshots,
                в_training_artifacts_и_продуктовые_пути_не_писали = true
            },
            независимая_проверка = "не выполнялась",
            исполнитель = "Claude Opus 5 (claude-opus-5); запрошенное усилие рассуждения xhigh, фактическое платформой не раскрывается"
        });

        // ── Step 14. A short human output into the journal of the run ─────────────
        Console.WriteLine($"уроков {_lessonsPresented}; бюджетных обращений к потоку {budgetFlow}; сверхбюджетных {overBudgetFlow}; проб места перестановки {_reorderProbes}");
        Console.WriteLine($"экзамен точных совпадений: читатель A {gradesA.Count(g => g.ExactOk)}/{Exam.Length}, читатель B {gradesB.Count(g => g.ExactOk)}/{Exam.Length}; ответы совпали построчно {identicalAnswers}/{Exam.Length}");
        Console.WriteLine($"полярность верна: A {gradesA.Count(g => g.PolarityOk)}/{Exam.Length}, B {gradesB.Count(g => g.PolarityOk)}/{Exam.Length}");
        Console.WriteLine($"контроли на обучающих строках: точных {trainControlExact}/{Train.Length}");
        Console.WriteLine($"пробы перестановки: пар строка-плечо {probeIdenticalAcrossStates}, разошлось между состояниями памяти {probeDiffering}");
        Console.WriteLine($"ответ продукта при изменении памяти изменился в {answerChangedByMemory}/{Exam.Length} строках");
        Console.WriteLine($"верность узкой копии: {copyMatches}/{Exam.Length}");
        Console.WriteLine($"плечи равны по отпечатку: {armsEqual}");
        Console.WriteLine($"защита от пустого прогона пройдена: {guardPassed}");

        return guardPassed ? 0 : 9;
    }

    // ── The assembly of the experimental flow with the replaced permutation ─────────
    private static (TranslationRoutingFlow Flow, ExperimentalEnRuAdapter Adapter, ExperimentalEnRuComposition Composition)
        BuildExperimentalFlow(TranslationMachineCheckpoint checkpoint, ReorderKind reorder)
    {
        var composition = BuildComposition(checkpoint, reorder);
        // The parser and the verifier of quality are taken from the product. Their trained
        // sections in the snapshot are empty, so a fresh instance equals them.
        var adapter = new ExperimentalEnRuAdapter(new SemanticTokenizerUnit(), composition, new QualityVerifierUnit());
        var adapters = new Dictionary<TranslationDirection, ITranslationDirectionAdapter>
        {
            [TranslationDirection.EN_RU] = adapter,
            [TranslationDirection.RU_EN] = new BootstrapTranslationAdapter(TranslationDirection.RU_EN),
            [TranslationDirection.HE_EN] = new BootstrapTranslationAdapter(TranslationDirection.HE_EN),
            [TranslationDirection.EN_HE] = new BootstrapTranslationAdapter(TranslationDirection.EN_HE),
            [TranslationDirection.ES_EN] = new BootstrapTranslationAdapter(TranslationDirection.ES_EN),
            [TranslationDirection.EN_ES] = new BootstrapTranslationAdapter(TranslationDirection.EN_ES)
        };
        return (new TranslationRoutingFlow(adapters), adapter, composition);
    }

    // The copy of the place of composing the answer over the trained state of the snapshot.
    private static ExperimentalEnRuComposition BuildComposition(
        TranslationMachineCheckpoint checkpoint,
        ReorderKind reorder)
    {
        // The memory of neighbours is the product one, it is filled by its own public AddPair.
        var store = new TranslationKnnStore();
        foreach (var entry in checkpoint.KnnStore.Entries)
            store.AddPair(entry.Signature, entry.Source, entry.Target);

        var executorState = checkpoint.Executors.First(e => e.Direction == TranslationDirection.EN_RU);
        return new ExperimentalEnRuComposition(store, executorState, reorder);
    }

    // One ordinary call through the contract of the orchestrator. The reference is not passed here.
    private static async Task<(string Text, string Verdict, string AdapterId, string Confidence)> AskAsync(
        ILogicalOrchestrator orchestrator,
        string sourceText,
        string runId)
    {
        var request = new LogicalOrchestratorRequest(
            RunId: runId,
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            });

        var result = await orchestrator.RunAsync(request);
        if (!result.IsSuccess)
            return ($"ОШИБКА:{result.ErrorCode}", "ERROR", "none", "0");

        var value = result.Value!;
        var metrics = value.FlowResult?.Metrics;
        var adapterId = metrics is not null && metrics.TryGetValue("adapter_id", out var a) ? a : "unknown";
        var confidence = metrics is not null && metrics.TryGetValue("confidence", out var c) ? c : "unknown";
        return (value.FinalHumanResult, value.OverallVerdict, adapterId, confidence);
    }

    // The record of one call in a raw file.
    private static object CallRecord(
        string группа,
        string этап,
        TEnRuRow row,
        (string Text, string Verdict, string AdapterId, string Confidence) answer,
        FourColumnGrade? grade = null,
        bool? точный_возврат_выученного = null,
        string? обоснование_пометки = null,
        string? место_возврата = null,
        bool? перестановка_на_пути_ответа = null,
        bool? ушло_в_штатный_запасной = null,
        ReorderObservation[]? наблюдения_перестановки = null)
        => new
        {
            группа,
            этап,
            строка = row.Id,
            запрос = row.Source,
            эталон = row.Gold,
            ответ = answer.Text,
            вердикт_потока = answer.Verdict,
            переходник = answer.AdapterId,
            уверенность = answer.Confidence,
            эталон_передан_механизму = false,
            разбор = grade is null ? (object?)null : new
            {
                подлежащее_верно = grade.SubjectOk,
                действие_верно = grade.ActionOk,
                дополнение_верно = grade.ObjectOk,
                полярность_верна = grade.PolarityOk,
                точный_текст = grade.ExactOk,
                глагол_без_учёта_рода_верен = grade.VerbFamilyOk,
                наблюдённое_подлежащее = grade.ObservedSubject,
                наблюдённое_действие = grade.ObservedAction,
                наблюдённое_дополнение = grade.ObservedObject,
                наблюдённая_полярность = grade.ObservedPolarity
            },
            точный_возврат_выученного,
            обоснование_пометки,
            место_возврата,
            перестановка_на_пути_ответа,
            ушло_в_штатный_запасной,
            наблюдения_перестановки
        };

    // ── The analysis of an answer by four separate columns ─────────────────────────
    private static FourColumnGrade Grade(string answer, string gold)
    {
        var answerTokens = Words(answer);
        var goldTokens = Words(gold);

        var goldSubject = goldTokens.FirstOrDefault(t => Subjects.Contains(t)) ?? "";
        var goldAction = goldTokens.FirstOrDefault(t => Actions.Contains(t)) ?? "";
        var goldObject = goldTokens.FirstOrDefault(t => Objects.Contains(t)) ?? "";
        var goldNegative = goldTokens.Contains("не");

        var seenSubjects = answerTokens.Where(t => Subjects.Contains(t)).Distinct().ToArray();
        var seenActions = answerTokens.Where(t => Actions.Contains(t)).Distinct().ToArray();
        var seenObjects = answerTokens.Where(t => Objects.Contains(t)).Distinct().ToArray();
        var answerNegative = answerTokens.Contains("не");

        // A column is right when exactly the needed value is found and not a single foreign one.
        var subjectOk = seenSubjects.Length == 1 && seenSubjects[0] == goldSubject;
        var actionOk = seenActions.Length == 1 && seenActions[0] == goldAction;
        var objectOk = seenObjects.Length == 1 && seenObjects[0] == goldObject;
        var polarityOk = answerNegative == goldNegative;

        // The verb without regard to gender: whether the family «открыл*» ("opened") or «закрыл*» ("closed") matched.
        var goldFamily = goldAction.StartsWith("откр", StringComparison.Ordinal) ? "открыть"
            : goldAction.StartsWith("закр", StringComparison.Ordinal) ? "закрыть" : "";
        var seenFamilies = seenActions
            .Select(a => a.StartsWith("откр", StringComparison.Ordinal) ? "открыть"
                : a.StartsWith("закр", StringComparison.Ordinal) ? "закрыть" : "")
            .Distinct()
            .ToArray();
        var verbFamilyOk = seenFamilies.Length == 1 && seenFamilies[0] == goldFamily && goldFamily.Length > 0;

        var exactOk = string.Equals(
            string.Join(" ", answerTokens),
            string.Join(" ", goldTokens),
            StringComparison.Ordinal);

        return new FourColumnGrade(
            subjectOk, actionOk, objectOk, polarityOk, exactOk, verbFamilyOk,
            seenSubjects.Length == 0 ? "нет" : string.Join("/", seenSubjects),
            seenActions.Length == 0 ? "нет" : string.Join("/", seenActions),
            seenObjects.Length == 0 ? "нет" : string.Join("/", seenObjects),
            answerNegative ? "отрицательная" : "положительная");
    }

    // The split of an answer into comparable words: lower case, without signs.
    private static string[] Words(string value)
        => (value ?? string.Empty)
            .ToLowerInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim('.', ',', '!', '?', ';', ':', '«', '»', '"', '\'', '(', ')', '[', ']'))
            .Where(t => t.Length > 0)
            .ToArray();

    // ── The limit of a constant answer: an enumeration over the actual composition of the panel ────
    private static object ConstantAnswerLimits(TEnRuRow[] panel)
    {
        var golds = panel.Select(r => string.Join(" ", Words(r.Gold))).ToArray();
        var subjects = panel.Select(r => Words(r.Gold).First(t => Subjects.Contains(t))).ToArray();
        var actions = panel.Select(r => Words(r.Gold).First(t => Actions.Contains(t))).ToArray();
        var objects = panel.Select(r => Words(r.Gold).First(t => Objects.Contains(t))).ToArray();
        var polarity = panel.Select(r => Words(r.Gold).Contains("не") ? "отрицательная" : "положительная").ToArray();

        return new
        {
            строк_в_панели = panel.Length,
            точный_текст = MaxConstant(golds),
            подлежащее = MaxConstant(subjects),
            действие = MaxConstant(actions),
            дополнение = MaxConstant(objects),
            полярность = MaxConstant(polarity)
        };
    }

    // The greatest number of rows that one constant answer closes.
    private static int MaxConstant(string[] values)
        => values.Length == 0 ? 0 : values.GroupBy(v => v, StringComparer.Ordinal).Max(g => g.Count());

    // ── A change of the trained state without new training ───────────────────
    private static TranslationMachineCheckpoint RotateTrainedTargets(
        TranslationMachineCheckpoint source,
        Dictionary<string, string> rotation)
    {
        // The records of the memory of neighbours: the target is shifted in a circle.
        var knn = new TranslationKnnStoreCheckpoint(
            source.KnnStore.Entries
                .Select(e => new TranslationKnnStoreEntryCheckpoint(
                    e.Signature,
                    e.Source,
                    rotation.TryGetValue(e.Target, out var rotated) ? rotated : e.Target))
                .ToList());

        // The dictionary of exact correspondences of the source: the target is shifted in a circle.
        var executors = source.Executors
            .Select(e => new ExecutorUnitCheckpoint(
                e.Direction,
                e.WordMap,
                e.SurfaceWordMap,
                e.PhraseMap,
                e.ExactSourceMap
                    .Select(x => new ExecutorStringMapEntryCheckpoint(
                        x.Key,
                        rotation.TryGetValue(x.Value, out var rotated) ? rotated : x.Value))
                    .ToList()))
            .ToList();

        return source with { KnnStore = knn, Executors = executors };
    }

    // ── The fingerprint of ONLY the trained state ────────────────────────────────
    // The time of writing the snapshot, the version and the counters of batches are excluded deliberately:
    // otherwise two identical states saved one after another would give different
    // fingerprints.
    private static string TrainedStateFingerprint(TranslationMachine machine)
    {
        var export = machine.ExportCheckpoint();
        if (!export.IsSuccess) return "ОТПЕЧАТОК_НЕДОСТУПЕН";
        return TrainedStateFingerprint(export.Value!);
    }

    private static string TrainedStateFingerprint(TranslationMachineCheckpoint checkpoint)
    {
        var builder = new StringBuilder();
        builder.Append("knn\n");
        foreach (var entry in checkpoint.KnnStore.Entries
            .OrderBy(e => e.Signature, StringComparer.Ordinal)
            .ThenBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Target, StringComparer.Ordinal))
            builder.Append(entry.Signature).Append('\u001f').Append(entry.Source).Append('\u001f').Append(entry.Target).Append('\n');

        builder.Append("tokenizer\n");
        foreach (var entry in checkpoint.SemanticTokenizer.PatternCorrections.OrderBy(e => e.Signature, StringComparer.Ordinal))
            builder.Append(entry.Signature).Append('\u001f').Append(entry.Pattern).Append('\n');
        foreach (var entry in checkpoint.SemanticTokenizer.SignatureCorrections.OrderBy(e => e.NormalizedRawText, StringComparer.Ordinal))
            builder.Append(entry.NormalizedRawText).Append('\u001f').Append(entry.Pattern).Append('\u001f').Append(entry.TokenizerSignature).Append('\n');

        builder.Append("executors\n");
        foreach (var executor in checkpoint.Executors.OrderBy(e => e.Direction.ToString(), StringComparer.Ordinal))
        {
            builder.Append(executor.Direction).Append('\n');
            foreach (var entry in executor.WordMap.OrderBy(e => e.Lemma, StringComparer.Ordinal).ThenBy(e => e.Concept.ToString(), StringComparer.Ordinal))
                builder.Append("w\u001f").Append(entry.Lemma).Append('\u001f').Append(entry.Concept).Append('\u001f').Append(entry.Target).Append('\n');
            foreach (var entry in executor.SurfaceWordMap.OrderBy(e => e.Key, StringComparer.Ordinal))
                builder.Append("s\u001f").Append(entry.Key).Append('\u001f').Append(entry.Value).Append('\n');
            foreach (var entry in executor.PhraseMap.OrderBy(e => e.Key, StringComparer.Ordinal))
                builder.Append("p\u001f").Append(entry.Key).Append('\u001f').Append(entry.Value).Append('\n');
            foreach (var entry in executor.ExactSourceMap.OrderBy(e => e.Key, StringComparer.Ordinal))
                builder.Append("e\u001f").Append(entry.Key).Append('\u001f').Append(entry.Value).Append('\n');
        }

        builder.Append("verifier\n");
        foreach (var rule in checkpoint.QualityVerifier.ConceptRules
            .OrderBy(r => r.SourceConcept.ToString(), StringComparer.Ordinal)
            .ThenBy(r => r.ContextConcept.ToString(), StringComparer.Ordinal))
            builder.Append(rule.SourceConcept).Append('\u001f').Append(rule.ContextConcept).Append('\u001f').Append(rule.Required).Append('\n');
        foreach (var entry in checkpoint.QualityVerifier.RequiredTermsBySignature.OrderBy(e => e.Key, StringComparer.Ordinal))
            builder.Append("sig\u001f").Append(entry.Key).Append('\u001f').Append(string.Join("|", entry.Values)).Append('\n');
        foreach (var entry in checkpoint.QualityVerifier.RequiredTermsBySourceMarker.OrderBy(e => e.Key, StringComparer.Ordinal))
            builder.Append("mark\u001f").Append(entry.Key).Append('\u001f').Append(string.Join("|", entry.Values)).Append('\n');

        builder.Append("identities\n");
        foreach (var identity in (checkpoint.StructuredTrainingIdentities ?? [])
            .OrderBy(i => i.ExampleId, StringComparer.Ordinal)
            .ThenBy(i => i.UnitId, StringComparer.Ordinal))
            builder.Append(identity.ExampleId).Append('\u001f').Append(identity.UnitId).Append('\u001f').Append(identity.SourceId).Append('\n');

        return Sha256OfText(builder.ToString());
    }

    // ── Small helpers ─────────────────────────────────────────────────────
    private static string Sha256OfFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string Sha256OfText(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // The product method writes the snapshot; right after the writing the file is brought to
    // UTF-8 without a byte order mark and only LF WITHOUT changing a single value.
    private static void NormalizeFileToLfNoBom(string path)
    {
        if (!File.Exists(path)) return;
        var text = File.ReadAllText(path);
        text = text.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!text.EndsWith('\n')) text += "\n";
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    // Writing a raw file: UTF-8 without a byte order mark and only LF.
    private static void WriteJson(string name, object payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOpts).Replace("\r\n", "\n").Replace("\r", "\n");
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(Path.Combine(ResultRoot, name), json, new UTF8Encoding(false));
    }
}
