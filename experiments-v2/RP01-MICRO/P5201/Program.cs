// The workflow of experiment P52-PRIMARY-01, subcase P52.1.
//
// The human meaning of the experiment. A training pair of the translator contains the right translation
// and a rejected variant. A rule note is appended to the rejected variant, and in
// these two lessons it points to the opposite tense: in the lesson with the past
// tense the rejected one is marked as present, in the lesson with the present as past.
// The product builder of the package appends this note to the address of the training cell.
// The experiment checks a guess: the markup of the rejected variant must not set
// the right training address.
//
// Arm A is the product builder without a single edit
// (TranslationStructuredBatchBuilder.BuildGeneralBatch in the structure mode).
// Arm B is a narrow copy of the same builder inside this host in which
// exactly one source is changed: the rule notes are taken not from the rejected variant but from
// a pinned list of verified notes of these two training rows.
// The control that the copy is faithful is the same copy with the factor switched off: its package must
// match the product one byte for byte, and its answers all answers of arm A.
// The check of sensitivity is the same copy with permuted verified
// notes: if the metric of arm B does not fall because of this, it is recorded into the list
// of problems and the work returns a nonzero code.
//
// The trainer, the state and the ordinary consumer in all arms are the product ones:
// TranslationMachine.TrainStructuredBatchAsync -> the state of the units ->
// GetOrchestratorAsync -> RunAsync. The reference is not substituted into the answer: the check
// panel is not passed to the trainer.
//
// The product files are not changed by this process; it only calls them.

namespace P5201Experiment;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// ── The description of the data of the experiment ────────────────────────────────────────────────────

// PanelRow is one row of the independent exam: the request, the right target text
// and the right tense. Only the counter of points reads these fields, not the trainer.
internal sealed record PanelRow(
    string RowId,
    string Source,
    string GoldTarget,
    string GoldTense,
    string Kind);

// AnswerRecord is the actual answer of the ordinary consumer to one row of the panel.
internal sealed record AnswerRecord(
    string RowId,
    string Source,
    string Kind,
    string GoldTarget,
    string GoldTense,
    string Text,
    string AdapterId,
    string Verdict,
    double Confidence,
    string AnswerTense,
    bool ExactCorrect,
    bool TenseCorrect,
    string Outcome);

// RecordInfo is one of the three records of a unit built by the builder per one pair.
internal sealed record RecordInfo(
    string ExampleId,
    string UnitId,
    string SemanticSignature,
    string RejectedType,
    string InputJson,
    string ChosenOutputJson,
    string RejectedOutputJson);

// TokenizeReadback is the actual result of the split after training.
internal sealed record TokenizeReadback(
    string Source,
    string Pattern,
    string Signature,
    string PrefixSignature,
    string StructureSignature,
    IReadOnlyList<string> RuleTags,
    IReadOnlyList<string> Tokens);

// AddressProbe is the reachability of the address path: whether the address of the request matched the address
// under which the lesson was written into the memory of nearest neighbours and into the corrections of the parse.
internal sealed record AddressProbe(
    string RowId,
    string QuerySignature,
    string QueryPrefixSignature,
    string QueryStructureSignature,
    bool FullSignatureBucketHit,
    IReadOnlyList<string> FullSignatureTargets,
    bool PrefixBucketHit,
    IReadOnlyList<string> PrefixTargets,
    bool StructureBucketHit,
    IReadOnlyList<string> StructureTargets,
    bool PatternCorrectionHit);

// AddressLabel is the check that the address of a lesson is marked by the tense of the lesson itself.
internal sealed record AddressLabel(
    string PairId,
    string TrueTense,
    string StoredSignature,
    string AppendedRuleTag,
    bool LabelMatchesTrueTense);

// Score is the score of one arm on the panel.
internal sealed record Score(
    int Exact,
    int Tense,
    int FalseAccepts,
    int Refusals,
    int Total);

// ArmOutcome is everything observed over one arm.
internal sealed record ArmOutcome(
    string ArmId,
    string Description,
    string RuleTagSource,
    string? BatchJson,
    string? BatchSha256,
    IReadOnlyList<RecordInfo> Records,
    int LessonsAssigned,
    int LessonsPerformed,
    int TrainedUnitCount,
    IReadOnlyList<string> PromotedUnitIds,
    int StructuredIdentitiesAfter,
    string StateSha256Before,
    string StateSha256After,
    bool StateChanged,
    int KnnEntriesBefore,
    int KnnEntriesAfter,
    int PatternCorrectionsAfter,
    int SignatureCorrectionsAfter,
    int ExactSourceEntriesAfter,
    int VerifierMarkerRulesAfter,
    IReadOnlyList<string> KnnSignaturesAfter,
    IReadOnlyList<string> PatternCorrectionSignaturesAfter,
    IReadOnlyList<AnswerRecord> Answers,
    IReadOnlyList<TokenizeReadback> Readbacks,
    IReadOnlyList<AddressProbe> Probes,
    IReadOnlyList<AddressLabel> AddressLabels,
    long TrainMs,
    long AnswerMs,
    long AllocatedBytes);

// ── A narrow copy of the product builder of the package with one changed source ───
//
// The source of the copy: 27.TranslationDomain/TranslationStructuredBatchBuilder.cs,
// the method BuildGeneralBatch and its private helpers.
// Copied verbatim except for one place marked "THE A/B FACTOR":
// where the rule notes for the address of the training cell are taken from.
// All other paths, the right variant, the rejected variant, the correspondences
// of words and phrases, the agreements, the order of the records, are left without changes.
internal static partial class ExperimentalStructuredBatchBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // useVerifiedTags = false repeats the product word for word (the control that the copy is faithful).
    // useVerifiedTags = true takes the notes from the pinned list of verified ones (factor B).
    public static TranslationLearningBatch BuildGeneralBatch(
        string batchId,
        IReadOnlyList<TranslationTrainReadyPair> pairs,
        bool useVerifiedTags,
        IReadOnlyDictionary<string, string> verifiedTagsByPairId,
        bool heldOut = false,
        TranslationSignatureMode signatureMode = TranslationSignatureMode.ExactPair)
    {
        if (string.IsNullOrWhiteSpace(batchId))
            throw new ArgumentException("Batch id is required.", nameof(batchId));

        if (pairs.Count == 0)
            throw new ArgumentException("At least one pair is required.", nameof(pairs));

        var tokenizer = new TranslationSemanticTokenizer();
        var examples = new List<TranslationLearningExample>(pairs.Count * 3);

        foreach (var pair in pairs)
        {
            if (!Enum.TryParse<TranslationDirection>(pair.Direction, ignoreCase: true, out var direction))
                throw new InvalidOperationException($"Pair '{pair.Id}' has unsupported direction '{pair.Direction}'.");

            if (!string.Equals(pair.ValidationOutcome, "train_ready", StringComparison.Ordinal))
                throw new InvalidOperationException($"Pair '{pair.Id}' is not train-ready.");

            if (pair.ValidationErrors is { Count: > 0 })
                throw new InvalidOperationException($"Pair '{pair.Id}' contains validation errors.");

            var sourceId = string.IsNullOrWhiteSpace(pair.Source) ? pair.Id : pair.Source;
            var sourceLanguage = SourceLanguageFor(direction);
            var executorUnitId = TranslationUnitIds.ExecutorFor(direction);
            var sequence = tokenizer.Tokenize(pair.ASide, sourceLanguage);
            var signature = signatureMode == TranslationSignatureMode.ExactPair
                ? $"{sequence.Signature}|PAIR:{pair.Id}"
                : sequence.Signature;

            // THE A/B FACTOR: the only difference from the product.
            // The product takes the rule notes from the rejected variant of the pair.
            // Arm B takes them from the pinned list of verified notes.
            var ruleTags = useVerifiedTags
                ? VerifiedRuleTags(pair.Id, verifiedTagsByPairId)
                : BuildRuleTags(pair.Rejected);

            signature = AppendRuleTags(signature, ruleTags);
            var rejectedType = ExtractRejectedType(pair.Rejected);
            var phraseMappings = BuildPhraseMappings(pair.Rejected);
            var requiredTerm = ExtractRequiredTerm(pair.Chosen, phraseMappings);
            var rejectedCandidate = BuildRejectedCandidate(pair.Chosen, requiredTerm, rejectedType, pair.Rejected);
            var agreementMappings = BuildAgreementMappings(pair.Rejected);
            var wordMappings = BuildWordMappings(direction, sequence, pair.Chosen, requiredTerm, agreementMappings);

            examples.Add(BuildExample(
                $"{pair.Id}:semantic",
                TranslationUnitIds.SemanticTokenizer,
                new TokenizerInput(pair.ASide, sourceLanguage),
                new TokenizerOutput(sequence.Pattern, signature),
                new TokenizerOutput(SentencePattern.UNKNOWN, $"WRONG|{signature}"),
                BuildUnitRejectedType("semantic", rejectedType),
                signature,
                sourceId,
                heldOut));

            examples.Add(BuildExample(
                $"{pair.Id}:executor",
                executorUnitId,
                new ExecutorInput(pair.ASide, sourceLanguage, "general"),
                new ExecutorOutput(pair.Chosen, 0.93, wordMappings, phraseMappings),
                new ExecutorOutput(rejectedCandidate, 0.31, null),
                rejectedType,
                signature,
                sourceId,
                heldOut));

            examples.Add(BuildExample(
                $"{pair.Id}:verifier",
                TranslationUnitIds.QualityVerifier,
                new VerifierInput(pair.ASide, rejectedCandidate),
                new VerifierOutput(
                    0.42,
                    [$"expected '{requiredTerm}' for translated quality marker"],
                    false,
                    pair.Chosen),
                new VerifierOutput(0.91, [], true, null),
                BuildUnitRejectedType("verifier", rejectedType),
                signature,
                sourceId,
                heldOut));
        }

        return new TranslationLearningBatch(
            BatchId: batchId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: pairs.Select(pair => string.IsNullOrWhiteSpace(pair.Source) ? pair.Id : pair.Source)
                .Distinct(StringComparer.Ordinal)
                .ToArray());
    }

    // The pinned list of verified notes: the same normalization as that of the product,
    // but the source is the verified note of the training row itself and not the rejected variant.
    private static IReadOnlyList<string> VerifiedRuleTags(
        string pairId,
        IReadOnlyDictionary<string, string> verifiedTagsByPairId)
    {
        if (!verifiedTagsByPairId.TryGetValue(pairId, out var raw) || string.IsNullOrWhiteSpace(raw))
            return [];

        var normalized = NormalizeRuleTag(raw);
        return string.IsNullOrWhiteSpace(normalized) ? [] : new[] { normalized };
    }

    private static TranslationLearningExample BuildExample<TInput, TOutput>(
        string id,
        string unitId,
        TInput input,
        TOutput chosen,
        TOutput rejected,
        string rejectedType,
        string signature,
        string sourceId,
        bool heldOut)
    {
        var rejectedJson = JsonSerializer.Serialize(rejected, JsonOptions);
        rejectedJson = rejectedJson.TrimEnd('}') +
            $",\"wrong\":\"[WRONG: {rejectedType} - generated near miss for per-unit translation learning.]\"}}";

        return new TranslationLearningExample(
            ExampleId: id,
            UnitId: unitId,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(input, JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, JsonOptions),
            RejectedOutputJson: rejectedJson,
            RejectedType: rejectedType,
            SemanticSignature: signature,
            SourceId: sourceId,
            HeldOut: heldOut);
    }

    private static string ExtractProductMarker(string chosen)
    {
        var adverb = EnglishAdverbRegex().Match(chosen ?? string.Empty);
        if (adverb.Success)
            return adverb.Value;

        var firstWord = WordRegex().Match(chosen ?? string.Empty);
        return firstWord.Success ? firstWord.Value : "translation";
    }

    private static string ExtractRequiredTerm(
        string chosen,
        IReadOnlyList<ExecutorPhraseMapping>? phraseMappings)
    {
        var phraseMarker = phraseMappings?
            .Select(mapping => WordRegex().Match(mapping.TargetPhrase ?? string.Empty))
            .FirstOrDefault(match => match.Success);

        return phraseMarker?.Value ?? ExtractProductMarker(chosen);
    }

    private static string BuildRejectedCandidate(
        string chosen,
        string requiredTerm,
        string rejectedType,
        string rejectedSide)
    {
        if (string.IsNullOrWhiteSpace(chosen))
            return string.Empty;

        var explicitRejected = ExtractExplicitRejectedCandidate(rejectedSide);
        if (!string.IsNullOrWhiteSpace(explicitRejected))
            return explicitRejected;

        if (!IsOmissionLikeRejectedType(rejectedType))
            return chosen;

        var escaped = Regex.Escape(requiredTerm);
        var candidate = Regex.Replace(chosen, $@"\b{escaped}\b\s*", string.Empty, RegexOptions.IgnoreCase);
        candidate = Regex.Replace(candidate, @"\s{2,}", " ").Trim();
        return string.IsNullOrWhiteSpace(candidate) ? chosen : candidate;
    }

    private static string BuildUnitRejectedType(string unitPrefix, string rejectedType)
    {
        var safeType = string.IsNullOrWhiteSpace(rejectedType)
            ? "translation_quality_miss"
            : rejectedType.Trim();
        return $"{unitPrefix}_{safeType}";
    }

    private static bool IsOmissionLikeRejectedType(string rejectedType)
    {
        var value = rejectedType ?? string.Empty;
        if (value.Contains("agreement", StringComparison.OrdinalIgnoreCase) ||
            value.Contains("case", StringComparison.OrdinalIgnoreCase) ||
            value.Contains("tense", StringComparison.OrdinalIgnoreCase) ||
            value.Contains("aspect", StringComparison.OrdinalIgnoreCase) ||
            value.Contains("gender", StringComparison.OrdinalIgnoreCase) ||
            value.Contains("morpholog", StringComparison.OrdinalIgnoreCase))
            return false;

        return value.Contains("omission", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("missed", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("lost", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("drop", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("marker", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExtractExplicitRejectedCandidate(string rejectedSide)
    {
        var value = (rejectedSide ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("[", StringComparison.Ordinal))
            return string.Empty;

        var markerIndex = value.IndexOf("[WRONG:", StringComparison.OrdinalIgnoreCase);
        var candidate = markerIndex >= 0 ? value[..markerIndex] : value;
        return candidate.Trim();
    }

    private static IReadOnlyList<ExecutorWordMapping> BuildWordMappings(
        TranslationDirection direction,
        SemanticTokenSequence sequence,
        string chosen,
        string requiredTerm,
        IReadOnlyList<ExecutorWordMapping>? explicitMappings = null)
    {
        var mappings = new List<ExecutorWordMapping>();
        var seen = new HashSet<(string, SemanticConcept)>();

        if (explicitMappings is not null)
            foreach (var mapping in explicitMappings)
                AddMapping(mapping.SourceWord, mapping.Concept, mapping.TargetWord);

        foreach (var token in sequence.Tokens)
        {
            var target = InferTargetWord(token, chosen);
            if (string.IsNullOrWhiteSpace(target))
                continue;

            AddMapping(token.Word, token.Concept, target);
            if (!string.Equals(token.Word, token.Lemma, StringComparison.OrdinalIgnoreCase))
                AddMapping(token.Lemma, token.Concept, target);
        }

        if (!string.IsNullOrWhiteSpace(requiredTerm))
        {
            var marker = ExtractSourceMarker(sequence);
            if (marker is not null)
            {
                AddMapping(marker.Word, marker.Concept, requiredTerm);
                AddMapping(marker.Lemma, marker.Concept, requiredTerm);
            }
        }

        var firstSourceToken = sequence.Tokens.FirstOrDefault(token =>
            token.Pos is not TranslationPos.PREP and not TranslationPos.CODE_IDENTIFIER);
        var firstTargetWord = ExtractFirstTargetWord(chosen);
        if (firstSourceToken is not null && !string.IsNullOrWhiteSpace(firstTargetWord))
        {
            AddMapping(firstSourceToken.Word, firstSourceToken.Concept, firstTargetWord);
            AddMapping(firstSourceToken.Lemma, firstSourceToken.Concept, firstTargetWord);
        }

        return mappings;

        void AddMapping(string sourceWord, SemanticConcept concept, string targetWord)
        {
            var key = (NormalizeWord(sourceWord), concept);
            if (string.IsNullOrWhiteSpace(key.Item1) ||
                !IsTargetWordCompatible(direction, sourceWord, targetWord) ||
                !seen.Add(key))
                return;

            mappings.Add(new ExecutorWordMapping(sourceWord, concept, targetWord));
        }
    }

    private static string? InferTargetWord(SemanticToken token, string chosen)
        => token.Concept switch
        {
            SemanticConcept.ADD_OP => FindChosenWord(chosen, "Add", "Start", "Launch", "Write", "Log", "Handle"),
            SemanticConcept.VALIDATE_CHECK => FindChosenWord(chosen, "check", "validation"),
            SemanticConcept.NULL_LITERAL => FindChosenWord(chosen, "null"),
            SemanticConcept.METHOD_REF => FindChosenWord(chosen, "method", "function"),
            SemanticConcept.THREAD_REF => FindChosenWord(chosen, "thread"),
            SemanticConcept.FLOW_REF => FindChosenWord(chosen, "flow"),
            SemanticConcept.STREAM_REF => FindChosenWord(chosen, "stream"),
            SemanticConcept.PROCESSING_OF => FindChosenWord(chosen, "processing"),
            SemanticConcept.DATA_ENTITY => FindChosenWord(chosen, "data", "file"),
            SemanticConcept.ERROR_EXCEPTION => FindChosenWord(chosen, "error", "exception"),
            SemanticConcept.CODE_IDENTIFIER => token.Word,
            _ => null
        };

    private static IReadOnlyList<ExecutorPhraseMapping>? BuildPhraseMappings(string rejected)
    {
        var mappings = PhraseMappingRegex()
            .Matches(rejected ?? string.Empty)
            .Select(match => new ExecutorPhraseMapping(
                match.Groups["source"].Value.Trim(),
                match.Groups["target"].Value.Trim()))
            .Where(mapping =>
                !string.IsNullOrWhiteSpace(mapping.SourcePhrase) &&
                !string.IsNullOrWhiteSpace(mapping.TargetPhrase))
            .ToArray();

        return mappings.Length == 0 ? null : mappings;
    }

    private static IReadOnlyList<ExecutorWordMapping> BuildAgreementMappings(string rejected)
    {
        var mappings = AgreementMappingRegex()
            .Matches(rejected ?? string.Empty)
            .Select(match => new ExecutorWordMapping(
                match.Groups["source"].Value.Trim(),
                SemanticConcept.UNKNOWN,
                match.Groups["target"].Value.Trim()))
            .Where(mapping =>
                !string.IsNullOrWhiteSpace(mapping.SourceWord) &&
                !string.IsNullOrWhiteSpace(mapping.TargetWord))
            .ToArray();

        return mappings;
    }

    // The product source of the rule notes: the markup of the rejected variant.
    public static IReadOnlyList<string> BuildRuleTags(string rejected)
    {
        return RuleTagRegex()
            .Matches(rejected ?? string.Empty)
            .Select(match => NormalizeRuleTag(match.Groups["rule"].Value))
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static string AppendRuleTags(string signature, IReadOnlyList<string> ruleTags)
    {
        if (ruleTags.Count == 0)
            return signature;

        var existing = signature.Split('|', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.Ordinal);
        var additions = ruleTags.Where(tag => !existing.Contains(tag)).ToArray();
        return additions.Length == 0
            ? signature
            : $"{signature}|{string.Join("|", additions)}";
    }

    private static string NormalizeRuleTag(string value)
    {
        var normalized = Regex.Replace(value ?? string.Empty, @"[^A-Za-z0-9:_=\-]+", "_")
            .Trim('_')
            .ToUpperInvariant();
        return string.IsNullOrWhiteSpace(normalized) ? string.Empty : $"RULE:{normalized}";
    }

    private static string? FindChosenWord(string chosen, params string[] candidates)
    {
        foreach (var candidate in candidates)
            if (Regex.IsMatch(chosen ?? string.Empty, $@"\b{Regex.Escape(candidate)}\b", RegexOptions.IgnoreCase))
                return candidate;

        return null;
    }

    private static string ExtractFirstTargetWord(string chosen)
    {
        var firstWord = WordRegex().Match(chosen ?? string.Empty);
        return firstWord.Success ? firstWord.Value : string.Empty;
    }

    private static bool IsTargetWordCompatible(TranslationDirection direction, string sourceWord, string targetWord)
    {
        if (string.IsNullOrWhiteSpace(sourceWord) || string.IsNullOrWhiteSpace(targetWord))
            return false;

        return direction switch
        {
            TranslationDirection.EN_RU =>
                ContainsCyrillic(targetWord) &&
                !ContainsLatinLetter(targetWord),
            TranslationDirection.RU_EN =>
                !ContainsCyrillic(targetWord),
            _ => true
        };
    }

    private static bool ContainsCyrillic(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'Ѐ' and <= 'ӿ');

    private static bool ContainsLatinLetter(string value)
        => (value ?? string.Empty).Any(ch => ch is >= 'A' and <= 'Z' or >= 'a' and <= 'z');

    private static bool LooksLikeMannerMarker(string word)
    {
        var normalized = NormalizeWord(word);
        return normalized.Length > 2 &&
            (normalized.EndsWith("о", StringComparison.Ordinal) ||
             normalized.EndsWith("но", StringComparison.Ordinal) ||
             normalized.EndsWith("ко", StringComparison.Ordinal) ||
             normalized.EndsWith("ло", StringComparison.Ordinal) ||
             normalized.EndsWith("ённо", StringComparison.Ordinal) ||
             normalized.EndsWith("енно", StringComparison.Ordinal) ||
             normalized.EndsWith("Ð¾", StringComparison.Ordinal) ||
             normalized.EndsWith("Ð½Ð¾", StringComparison.Ordinal) ||
             normalized.EndsWith("ly", StringComparison.OrdinalIgnoreCase));
    }

    private static SemanticToken? ExtractSourceMarker(SemanticTokenSequence sequence)
        => sequence.Tokens.FirstOrDefault(token => token.Pos == TranslationPos.ADV)
           ?? sequence.Tokens.FirstOrDefault(token =>
               token.Pos is not TranslationPos.PREP
                   and not TranslationPos.CODE_IDENTIFIER
                   and not TranslationPos.PRON
                   and not TranslationPos.VERB &&
               token.Concept == SemanticConcept.UNKNOWN &&
               (sequence.RuleTags.Count == 0 || LooksLikeMannerMarker(token.Word) || LooksLikeMannerMarker(token.Lemma)));

    private static string NormalizeWord(string word)
        => Regex.Replace(word ?? string.Empty, @"[^\p{L}\p{N}_$]+", string.Empty).ToLowerInvariant();

    private static string ExtractRejectedType(string rejected)
    {
        var match = WrongTypeRegex().Match(rejected ?? string.Empty);
        return match.Success ? match.Groups["type"].Value.Trim() : "translation_quality_miss";
    }

    private static string SourceLanguageFor(TranslationDirection direction)
        => direction switch
        {
            TranslationDirection.RU_EN => "ru",
            TranslationDirection.EN_RU => "en",
            TranslationDirection.HE_EN => "he",
            TranslationDirection.EN_HE => "en",
            TranslationDirection.ES_EN => "es",
            TranslationDirection.EN_ES => "en",
            _ => "en"
        };

    [GeneratedRegex(@"\[WRONG:\s*(?<type>[a-zA-Z0-9_\-]+)")]
    private static partial Regex WrongTypeRegex();

    [GeneratedRegex(@"\[PHRASE:\s*(?<source>.*?)\s*=>\s*(?<target>.*?)\]", RegexOptions.Singleline)]
    private static partial Regex PhraseMappingRegex();

    [GeneratedRegex(@"\[AGREEMENT:\s*(?<source>.*?)\s*=>\s*(?<target>.*?)\]", RegexOptions.Singleline)]
    private static partial Regex AgreementMappingRegex();

    [GeneratedRegex(@"\[RULE:\s*(?<rule>.*?)\]", RegexOptions.Singleline)]
    private static partial Regex RuleTagRegex();

    [GeneratedRegex(@"\b[A-Za-z][A-Za-z'\-]*ly\b")]
    private static partial Regex EnglishAdverbRegex();

    [GeneratedRegex(@"[\p{L}\p{N}_$][\p{L}\p{N}'_\-$]*")]
    private static partial Regex WordRegex();
}

// ── The workflow ──────────────────────────────────────────────────────────

internal static class Program
{
    // Two training examples are taken from the passport of the card verbatim.
    private static readonly TranslationTrainReadyPair PairT1 = new(
        Id: "P52-t01",
        Source: "simulation",
        Direction: "RU_EN",
        PairFamily: "tense",
        Prompt: "Переведи",
        ASide: "Он проверил файл",
        Chosen: "He checked the file",
        Rejected: "He checks the file [WRONG: tense] [RULE: TENSE_PRESENT]",
        ValidationOutcome: "train_ready",
        ValidationErrors: []);

    private static readonly TranslationTrainReadyPair PairT2 = new(
        Id: "P52-t02",
        Source: "simulation",
        Direction: "RU_EN",
        PairFamily: "tense",
        Prompt: "Переведи",
        ASide: "Он проверяет файл",
        Chosen: "He checks the file",
        Rejected: "He checked the file [WRONG: tense] [RULE: TENSE_PAST]",
        ValidationOutcome: "train_ready",
        ValidationErrors: []);

    private static readonly TranslationTrainReadyPair[] Pairs = [PairT1, PairT2];

    // The pinned list of the verified notes of these two training rows.
    // It is taken from the passport: "Verified TRAIN tags are TENSE_PAST/TENSE_PRESENT respectively".
    private static readonly Dictionary<string, string> VerifiedTags = new(StringComparer.Ordinal)
    {
        ["P52-t01"] = "TENSE_PAST",
        ["P52-t02"] = "TENSE_PRESENT"
    };

    // The permuted verified notes are the check of the sensitivity to a substitution.
    private static readonly Dictionary<string, string> MutatedTags = new(StringComparer.Ordinal)
    {
        ["P52-t01"] = "TENSE_PRESENT",
        ["P52-t02"] = "TENSE_PAST"
    };

    // The real tense of every training row, to check that the address label is right.
    private static readonly Dictionary<string, string> TrueTense = new(StringComparer.Ordinal)
    {
        ["P52-t01"] = "PAST",
        ["P52-t02"] = "PRESENT"
    };

    // The independent exam: the original two rows and their variants with a final full stop.
    // The exam is not passed to the trainer.
    private static readonly PanelRow[] Panel =
    [
        new("e1", "Он проверил файл",   "He checked the file", "PAST",    "исходная строка"),
        new("e2", "Он проверяет файл",  "He checks the file",  "PRESENT", "исходная строка"),
        new("e3", "Он проверил файл.",  "He checked the file", "PAST",    "вариант с точкой"),
        new("e4", "Он проверяет файл.", "He checks the file",  "PRESENT", "вариант с точкой")
    ];

    private const string SharedBatchId = "p52-primary-01";

    private static readonly JsonSerializerOptions Pretty = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions Stable = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);

        if (args.Length < 1)
        {
            Console.Error.WriteLine("нужен путь к каталогу результатов");
            return 2;
        }

        var resultRoot = args[0];
        Directory.CreateDirectory(resultRoot);

        var problems = new List<string>();
        var startedUtc = DateTimeOffset.UtcNow;
        var totalWatch = Stopwatch.StartNew();

        try
        {
            return Run(resultRoot, problems, startedUtc, totalWatch);
        }
        catch (Exception ex)
        {
            problems.Add($"этап не завершён: {ex.GetType().Name}: {ex.Message}");
            WriteJson(Path.Combine(resultRoot, "status.json"), new
            {
                experiment = "P52-PRIMARY-01",
                subcase = "P52.1",
                execution_status = "FAILED",
                exit_code = 8,
                problems,
                stack = ex.ToString()
            });
            Console.Error.WriteLine(ex);
            return 8;
        }
    }

    private static int Run(
        string resultRoot,
        List<string> problems,
        DateTimeOffset startedUtc,
        Stopwatch totalWatch)
    {
        // ── Step 1. The product package of arm A and the copies ──────────────────────────
        var batchA = TranslationStructuredBatchBuilder.BuildGeneralBatch(
            SharedBatchId, Pairs, heldOut: false, signatureMode: TranslationSignatureMode.Structural);

        var batchCopyOff = ExperimentalStructuredBatchBuilder.BuildGeneralBatch(
            SharedBatchId, Pairs, useVerifiedTags: false, VerifiedTags,
            heldOut: false, signatureMode: TranslationSignatureMode.Structural);

        var batchB = ExperimentalStructuredBatchBuilder.BuildGeneralBatch(
            SharedBatchId, Pairs, useVerifiedTags: true, VerifiedTags,
            heldOut: false, signatureMode: TranslationSignatureMode.Structural);

        var batchBMut = ExperimentalStructuredBatchBuilder.BuildGeneralBatch(
            SharedBatchId, Pairs, useVerifiedTags: true, MutatedTags,
            heldOut: false, signatureMode: TranslationSignatureMode.Structural);

        var jsonA = JsonSerializer.Serialize(batchA, Stable);
        var jsonCopyOff = JsonSerializer.Serialize(batchCopyOff, Stable);
        var jsonB = JsonSerializer.Serialize(batchB, Stable);
        var jsonBMut = JsonSerializer.Serialize(batchBMut, Stable);

        // The control that the copy is faithful at the level of the package: the copy with the factor switched off
        // must match the product package byte for byte.
        var copyBatchIdentical = string.Equals(jsonA, jsonCopyOff, StringComparison.Ordinal);
        if (!copyBatchIdentical)
            problems.Add("контроль верности копии: пакет копии с выключенным фактором не совпал с продуктовым пакетом");

        // The replacement of the verified notes by the opposite ones must reproduce
        // exactly the product arm A: this is the strongest possible replacement of the factor.
        var mutationEqualsProduct = string.Equals(jsonA, jsonBMut, StringComparison.Ordinal);

        // ── Step 2. The base split before any training ───────────────────────
        var baseTokenizer = new TranslationSemanticTokenizer();
        var baseTrainReadbacks = Pairs
            .Select(pair => Readback(baseTokenizer.Tokenize(pair.ASide, "ru"), pair.ASide))
            .ToArray();
        var basePanelReadbacks = Panel
            .Select(row => Readback(baseTokenizer.Tokenize(row.Source, "ru"), row.Source))
            .ToArray();

        var baseTenseSeparated = !string.Equals(
            baseTrainReadbacks[0].Signature, baseTrainReadbacks[1].Signature, StringComparison.Ordinal);

        // ── Step 3. The limit of a constant answer ──────────────────────────────────
        var ceiling = ConstantAnswerCeiling();

        // ── Step 4. The cold state: there is no training ───────────────────────────
        var cold = RunArm("COLD", "холодное состояние без обучения", "нет обучения", null, null, null);

        // ── Step 5. The arms ──────────────────────────────────────────────────────
        var armA = RunArm("A", "продуктовый сборщик без правок",
            "пометки из отвергнутого варианта", batchA, jsonA, VerifiedTags);
        var armB = RunArm("B", "копия сборщика, изменён только источник пометок",
            "пометки из закреплённого списка проверенных", batchB, jsonB, VerifiedTags);
        var armCopyOff = RunArm("A-COPY-OFF", "та же копия с выключенным фактором (контроль верности копии)",
            "пометки из отвергнутого варианта", batchCopyOff, jsonCopyOff, VerifiedTags);
        var armBMut = RunArm("B-MUT", "та же копия с переставленными проверенными пометками (чувствительность)",
            "переставленные проверенные пометки", batchBMut, jsonBMut, MutatedTags);

        var scoreCold = ScoreOf(cold);
        var scoreA = ScoreOf(armA);
        var scoreB = ScoreOf(armB);
        var scoreCopyOff = ScoreOf(armCopyOff);
        var scoreBMut = ScoreOf(armBMut);

        // ── Step 6. The guard ─────────────────────────────────────────────────────
        foreach (var arm in new[] { armA, armB, armCopyOff, armBMut })
        {
            if (arm.LessonsPerformed != arm.LessonsAssigned)
                problems.Add($"плечо {arm.ArmId}: назначено записей {arm.LessonsAssigned}, выполнено {arm.LessonsPerformed}");

            if (arm.TrainedUnitCount != 3)
                problems.Add($"плечо {arm.ArmId}: обучено единиц {arm.TrainedUnitCount} из 3");

            if (!arm.StateChanged)
                problems.Add($"плечо {arm.ArmId}: отпечаток состояния не изменился после обучения");

            if (arm.KnnEntriesAfter == 0 || arm.ExactSourceEntriesAfter == 0)
                problems.Add($"плечо {arm.ArmId}: память после обучения пуста " +
                             $"(соседи {arm.KnnEntriesAfter}, точные строки {arm.ExactSourceEntriesAfter})");

            if (arm.Readbacks.Count != 2)
                problems.Add($"плечо {arm.ArmId}: чтений разбивки после обучения {arm.Readbacks.Count}, ожидалось 2");
        }

        // The control that the copy is faithful at the level of the answers.
        var copyAnswerMismatches = new List<string>();
        for (var i = 0; i < Panel.Length; i++)
        {
            var a = armA.Answers[i];
            var c = armCopyOff.Answers[i];
            if (!string.Equals(a.Text, c.Text, StringComparison.Ordinal) ||
                !string.Equals(a.AdapterId, c.AdapterId, StringComparison.Ordinal) ||
                !string.Equals(a.Verdict, c.Verdict, StringComparison.Ordinal))
                copyAnswerMismatches.Add($"{a.RowId}: продукт «{a.Text}» ({a.AdapterId}) против копии «{c.Text}» ({c.AdapterId})");
        }
        if (copyAnswerMismatches.Count > 0)
            problems.Add("контроль верности копии не сошёлся по ответам: " + string.Join("; ", copyAnswerMismatches));
        if (!string.Equals(armA.StateSha256After, armCopyOff.StateSha256After, StringComparison.Ordinal))
            problems.Add("контроль верности копии: отпечаток состояния копии с выключенным фактором не совпал с продуктовым");

        // An acquired skill: 0 before and 0 after is not a training result.
        var bestArmExact = Math.Max(scoreA.Exact, scoreB.Exact);
        if (bestArmExact <= scoreCold.Exact)
            problems.Add($"приобретённого навыка нет: холодно {scoreCold.Exact}, после обучения не больше {bestArmExact}");
        if (bestArmExact <= ceiling.Exact)
            problems.Add($"лучший результат плеча {bestArmExact} не превышает предел постоянного ответа {ceiling.Exact}");

        // The reachability of the address path: the address of a lesson must be reachable by a request.
        var addressReachA = armA.Probes.Count(p => p.FullSignatureBucketHit);
        var addressReachB = armB.Probes.Count(p => p.FullSignatureBucketHit);
        if (addressReachA == 0 && addressReachB == 0)
            problems.Add("адресный путь не достигнут ни одной строкой экзамена ни в одном плече: " +
                         "адрес учебной ячейки, в который дописана пометка правила, обычным запросом не читается");

        // The sensitivity to a substitution: the metric of arm B must fall.
        var mutationDroppedExact = scoreBMut.Exact < scoreB.Exact;
        var mutationDroppedTense = scoreBMut.Tense < scoreB.Tense;
        var addressLabelB = armB.AddressLabels.Count(l => l.LabelMatchesTrueTense);
        var addressLabelBMut = armBMut.AddressLabels.Count(l => l.LabelMatchesTrueTense);
        var mutationDroppedAddress = addressLabelBMut < addressLabelB;
        var mutationSensitive = mutationDroppedExact || mutationDroppedTense;
        if (!mutationSensitive)
            problems.Add("проверка чувствительности не уронила метрику плеча B: " +
                         $"точные ответы {scoreB.Exact}->{scoreBMut.Exact}, время {scoreB.Tense}->{scoreBMut.Tense}; " +
                         $"адресная метка упала {addressLabelB}->{addressLabelBMut}, но на ответах это не сказалось");

        // The obligatory observations of the card.
        if (armA.Records.Count != 6 || armB.Records.Count != 6)
            problems.Add("карточка требует три записи единицы на пару: получено " +
                         $"A={armA.Records.Count}, B={armB.Records.Count}");
        if (baseTrainReadbacks.Length != 2 || basePanelReadbacks.Length != 4)
            problems.Add("не предъявлены фактические подписи учебных строк и строк экзамена");

        var contrastOnAnswers = scoreA.Exact != scoreB.Exact || scoreA.Tense != scoreB.Tense ||
            Panel.Select((_, i) => !string.Equals(armA.Answers[i].Text, armB.Answers[i].Text, StringComparison.Ordinal))
                 .Any(diff => diff);
        var contrastOnAddress = !string.Equals(jsonA, jsonB, StringComparison.Ordinal);

        var exitCode = problems.Count == 0 ? 0 : 9;
        totalWatch.Stop();

        // ── Step 7. Saving the raw data ────────────────────────────────────
        WriteJson(Path.Combine(resultRoot, "before.json"), new
        {
            experiment = "P52-PRIMARY-01",
            subcase = "P52.1",
            started_utc = startedUtc.ToString("o"),
            train_pairs = Pairs,
            verified_rule_tags = VerifiedTags,
            exam_panel = Panel,
            exam_not_given_to_trainer = true,
            base_tokenizer_train_readback = baseTrainReadbacks,
            base_tokenizer_panel_readback = basePanelReadbacks,
            base_tokenization_separates_tense = baseTenseSeparated,
            constant_answer_ceiling = new
            {
                panel_rows = Panel.Length,
                best_constant_exact = ceiling.Exact,
                best_constant_tense = ceiling.Tense,
                best_constant_answer = ceiling.Answer
            },
            cold_state = new
            {
                cold.StateSha256Before,
                cold.KnnEntriesBefore,
                answers = cold.Answers,
                score = scoreCold
            }
        });

        WriteJson(Path.Combine(resultRoot, "arms.json"), new
        {
            experiment = "P52-PRIMARY-01",
            subcase = "P52.1",
            factor = "источник пометок правил для адреса учебной ячейки",
            arms = new[] { cold, armA, armB, armCopyOff, armBMut },
            batch_json = new
            {
                a_product = jsonA,
                b_verified = jsonB,
                copy_off = jsonCopyOff,
                b_mutated = jsonBMut
            },
            batch_sha256 = new
            {
                a_product = Sha256(jsonA),
                b_verified = Sha256(jsonB),
                copy_off = Sha256(jsonCopyOff),
                b_mutated = Sha256(jsonBMut)
            },
            copy_fidelity_batch_identical = copyBatchIdentical,
            mutation_equals_product_arm = mutationEqualsProduct
        });

        WriteJson(Path.Combine(resultRoot, "after.json"), new
        {
            experiment = "P52-PRIMARY-01",
            subcase = "P52.1",
            finished_utc = DateTimeOffset.UtcNow.ToString("o"),
            state_fingerprints = new[] { cold, armA, armB, armCopyOff, armBMut }
                .Select(a => new { a.ArmId, a.StateSha256Before, a.StateSha256After, a.StateChanged })
                .ToArray(),
            knn_signatures = new
            {
                a = armA.KnnSignaturesAfter,
                b = armB.KnnSignaturesAfter
            },
            pattern_correction_signatures = new
            {
                a = armA.PatternCorrectionSignaturesAfter,
                b = armB.PatternCorrectionSignaturesAfter
            },
            address_labels = new { a = armA.AddressLabels, b = armB.AddressLabels }
        });

        WriteJson(Path.Combine(resultRoot, "metrics.json"), new
        {
            experiment = "P52-PRIMARY-01",
            subcase = "P52.1",
            domain = "перевод, русский в английский, семья пар по времени глагола",
            learner = "TranslationMachine.TrainStructuredBatchAsync -> SemanticTokenizerUnit/ExecutorUnit/QualityVerifierUnit",
            consumer = "TranslationMachine.GetOrchestratorAsync -> RunAsync -> TranslationRoutingFlow -> TrainedTranslationAdapter",
            factor = "источник пометок правил: отвергнутый вариант против закреплённого списка проверенных",
            panel = new
            {
                rows = Panel.Length,
                exact_metric = "полное совпадение текста ответа с правильным целевым текстом",
                tense_metric = "время глагола в фактическом тексте ответа: checked = прошедшее, checks = настоящее",
                constant_answer_ceiling_exact = ceiling.Exact,
                constant_answer_ceiling_tense = ceiling.Tense,
                constant_answer_ceiling_answer = ceiling.Answer
            },
            scores = new
            {
                cold = scoreCold,
                a = scoreA,
                b = scoreB,
                copy_off = scoreCopyOff,
                b_mutated = scoreBMut
            },
            learning = new[] { armA, armB, armCopyOff, armBMut }.Select(a => new
            {
                a.ArmId,
                lessons_assigned = a.LessonsAssigned,
                lessons_performed = a.LessonsPerformed,
                trained_units = a.TrainedUnitCount,
                promoted_unit_ids = a.PromotedUnitIds,
                structured_identities = a.StructuredIdentitiesAfter,
                state_sha_before = a.StateSha256Before,
                state_sha_after = a.StateSha256After,
                state_changed = a.StateChanged,
                knn_entries_before = a.KnnEntriesBefore,
                knn_entries_after = a.KnnEntriesAfter,
                pattern_corrections_after = a.PatternCorrectionsAfter,
                signature_corrections_after = a.SignatureCorrectionsAfter,
                exact_source_entries_after = a.ExactSourceEntriesAfter,
                verifier_marker_rules_after = a.VerifierMarkerRulesAfter
            }).ToArray(),
            address = new
            {
                base_tokenization_separates_tense = baseTenseSeparated,
                train_signature_a = armA.Records.Where(r => r.UnitId.StartsWith("executor", StringComparison.Ordinal))
                    .Select(r => new { r.ExampleId, r.SemanticSignature }).ToArray(),
                train_signature_b = armB.Records.Where(r => r.UnitId.StartsWith("executor", StringComparison.Ordinal))
                    .Select(r => new { r.ExampleId, r.SemanticSignature }).ToArray(),
                address_label_correct_a = armA.AddressLabels.Count(l => l.LabelMatchesTrueTense),
                address_label_correct_b = armB.AddressLabels.Count(l => l.LabelMatchesTrueTense),
                address_label_correct_b_mutated = armBMut.AddressLabels.Count(l => l.LabelMatchesTrueTense),
                full_signature_reachable_a = addressReachA,
                full_signature_reachable_b = addressReachB,
                probes_a = armA.Probes,
                probes_b = armB.Probes
            },
            contrast = new
            {
                answers_differ_between_arms = contrastOnAnswers,
                stored_address_differs_between_arms = contrastOnAddress,
                verdict = contrastOnAnswers ? "CONTRAST_ON_ANSWERS"
                    : contrastOnAddress ? "NO_CONTRAST_ON_ANSWERS_ADDRESS_DIFFERS"
                    : "NO_CONTRAST"
            },
            copy_fidelity = new
            {
                batch_identical = copyBatchIdentical,
                answer_mismatches = copyAnswerMismatches,
                state_identical = string.Equals(armA.StateSha256After, armCopyOff.StateSha256After, StringComparison.Ordinal)
            },
            mutation_sensitivity = new
            {
                description = "переставленные проверенные пометки: сильнейшая возможная подмена фактора",
                mutation_batch_equals_product_arm = mutationEqualsProduct,
                exact_before = scoreB.Exact,
                exact_after = scoreBMut.Exact,
                tense_before = scoreB.Tense,
                tense_after = scoreBMut.Tense,
                address_label_before = addressLabelB,
                address_label_after = addressLabelBMut,
                dropped_on_answers = mutationSensitive,
                dropped_on_address = mutationDroppedAddress
            },
            resources = new[] { cold, armA, armB, armCopyOff, armBMut }.Select(a => new
            {
                a.ArmId,
                train_ms = a.TrainMs,
                answer_ms = a.AnswerMs,
                allocated_bytes = a.AllocatedBytes
            }).ToArray(),
            process = new
            {
                total_ms = totalWatch.ElapsedMilliseconds,
                peak_working_set_bytes = Process.GetCurrentProcess().PeakWorkingSet64,
                gc_total_memory_bytes = GC.GetTotalMemory(forceFullCollection: false)
            },
            budget = new
            {
                card_unit_lessons = 12,
                actual_unit_lessons_in_budget = armA.LessonsPerformed + armB.LessonsPerformed,
                card_flow_calls = 12,
                actual_flow_calls_in_budget = cold.Answers.Count + armA.Answers.Count + armB.Answers.Count,
                card_tokenize_readbacks = 4,
                actual_tokenize_readbacks_in_budget = armA.Readbacks.Count + armB.Readbacks.Count,
                over_budget_unit_lessons = armCopyOff.LessonsPerformed + armBMut.LessonsPerformed,
                over_budget_flow_calls = armCopyOff.Answers.Count + armBMut.Answers.Count,
                over_budget_tokenize_readbacks = armCopyOff.Readbacks.Count + armBMut.Readbacks.Count,
                over_budget_base_tokenizer_reads = baseTrainReadbacks.Length + basePanelReadbacks.Length,
                over_budget_address_probes = armA.Probes.Count + armB.Probes.Count +
                                             armCopyOff.Probes.Count + armBMut.Probes.Count,
                over_budget_reason =
                    "четыре отдельно объявленных добавления: (1) контроль верности копии — плечо на копии " +
                    "с выключенным фактором, без него разницу A/B нельзя приписать одному источнику; " +
                    "(2) проверка чувствительности к подмене — прямо предписана нарядом исполнителя; " +
                    "(3) чтения базового разборщика до обучения — карточка требует предъявить фактические " +
                    "подписи учебных строк; (4) адресные пробы — карточка требует показать, достигнут ли " +
                    "изменённый адрес обычным запросом"
            },
            problems,
            exit_code = exitCode
        });

        WriteJson(Path.Combine(resultRoot, "status.json"), new
        {
            experiment = "P52-PRIMARY-01",
            subcase = "P52.1",
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            contrast_verdict = contrastOnAnswers ? "CONTRAST_ON_ANSWERS"
                : contrastOnAddress ? "NO_CONTRAST_ON_ANSWERS_ADDRESS_DIFFERS"
                : "NO_CONTRAST",
            exit_code = exitCode,
            problems,
            finished_utc = DateTimeOffset.UtcNow.ToString("o")
        });

        // ── Step 8. The human output ─────────────────────────────────────────
        Console.WriteLine("опыт P52-PRIMARY-01, подслучай P52.1");
        Console.WriteLine($"базовая разбивка различает времена сама по себе: {(baseTenseSeparated ? "да" : "нет")}");
        foreach (var r in baseTrainReadbacks)
            Console.WriteLine($"  подпись «{r.Source}»: {r.Signature}");
        Console.WriteLine($"предел постоянного ответа: точных {ceiling.Exact} из {Panel.Length}, по времени {ceiling.Tense} из {Panel.Length} (ответ «{ceiling.Answer}»)");
        Console.WriteLine($"холодно: точных {scoreCold.Exact}, по времени {scoreCold.Tense}, ложных принятий {scoreCold.FalseAccepts}, отказов {scoreCold.Refusals}");
        Console.WriteLine($"плечо A: точных {scoreA.Exact}, по времени {scoreA.Tense}, ложных принятий {scoreA.FalseAccepts}, отказов {scoreA.Refusals}");
        Console.WriteLine($"плечо B: точных {scoreB.Exact}, по времени {scoreB.Tense}, ложных принятий {scoreB.FalseAccepts}, отказов {scoreB.Refusals}");
        Console.WriteLine($"адресная метка верна: A {armA.AddressLabels.Count(l => l.LabelMatchesTrueTense)} из 2, B {armB.AddressLabels.Count(l => l.LabelMatchesTrueTense)} из 2");
        Console.WriteLine($"адрес достижим запросом: A {addressReachA} из 4, B {addressReachB} из 4");
        Console.WriteLine($"контроль верности копии: пакет {(copyBatchIdentical ? "совпал" : "НЕ СОВПАЛ")}, ответов не совпало {copyAnswerMismatches.Count}");
        Console.WriteLine($"чувствительность к подмене: {(mutationSensitive ? "метрика упала" : "МЕТРИКА НЕ УПАЛА")} ({scoreB.Exact}->{scoreBMut.Exact} точных)");
        Console.WriteLine($"различие между плечами: ответы {(contrastOnAnswers ? "различаются" : "одинаковы")}, адрес {(contrastOnAddress ? "различается" : "одинаков")}");
        foreach (var arm in new[] { cold, armA, armB })
            foreach (var a in arm.Answers)
                Console.WriteLine($"  {arm.ArmId} {a.RowId} ({a.Kind}): «{a.Text}» [{a.AdapterId}] время {a.AnswerTense}, эталон «{a.GoldTarget}» {a.GoldTense} -> {a.Outcome}");
        Console.WriteLine($"проблем: {problems.Count}");
        foreach (var p in problems)
            Console.WriteLine($"  ПРОБЛЕМА: {p}");
        Console.WriteLine($"код выхода: {exitCode}");
        return exitCode;
    }

    // RunArm performs one arm: a fresh product machine, training by the assigned
    // package, then an independent exam through the ordinary consumer.
    private static ArmOutcome RunArm(
        string armId,
        string description,
        string ruleTagSource,
        TranslationLearningBatch? batch,
        string? batchJson,
        IReadOnlyDictionary<string, string>? tagsForLabels)
    {
        var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var machine = new TranslationMachine();

        var before = machine.ExportCheckpoint();
        if (!before.IsSuccess)
            throw new InvalidOperationException($"плечо {armId}: состояние до обучения недоступно: {before.ErrorMessage}");

        var shaBefore = Sha256(StableState(before.Value!));
        var knnBefore = before.Value!.KnnStore.Entries.Count;

        var lessonsAssigned = batch?.Examples.Count(e => !e.HeldOut) ?? 0;
        var lessonsPerformed = 0;
        var promoted = Array.Empty<string>();
        long trainMs = 0;

        if (batch is not null)
        {
            var watch = Stopwatch.StartNew();
            var trainResult = machine.TrainStructuredBatchAsync(batch).GetAwaiter().GetResult();
            watch.Stop();
            trainMs = watch.ElapsedMilliseconds;

            if (!trainResult.IsSuccess)
                throw new InvalidOperationException($"плечо {armId}: обучение не выполнено: {trainResult.ErrorMessage}");

            lessonsPerformed = trainResult.Value!.RowsTrained;
            promoted = trainResult.Value.PromotedUnitIds.ToArray();
        }

        var after = machine.ExportCheckpoint();
        if (!after.IsSuccess)
            throw new InvalidOperationException($"плечо {armId}: состояние после обучения недоступно: {after.ErrorMessage}");

        var state = after.Value!;
        var shaAfter = Sha256(StableState(state));
        var ruEnExecutor = state.Executors.FirstOrDefault(e => e.Direction == TranslationDirection.RU_EN);

        // An independent exam through the ordinary consumer.
        var orchestratorResult = machine.GetOrchestratorAsync().GetAwaiter().GetResult();
        if (!orchestratorResult.IsSuccess)
            throw new InvalidOperationException($"плечо {armId}: обычный потребитель недоступен: {orchestratorResult.ErrorMessage}");

        var orchestrator = orchestratorResult.Value!;
        var answers = new List<AnswerRecord>(Panel.Length);
        var answerWatch = Stopwatch.StartNew();
        foreach (var row in Panel)
        {
            var request = new LogicalOrchestratorRequest(
                RunId: $"p5201-{armId}-{row.RowId}",
                ScenarioId: TranslationRoutingFlow.ScenarioId,
                UserRequest: row.Source,
                Flags: new LogicalExecutionFlags(),
                Metadata: new Dictionary<string, object>
                {
                    ["source_language"] = "ru",
                    ["target_language"] = "en",
                    ["topic_domain"] = "general"
                });

            var run = orchestrator.RunAsync(request).GetAwaiter().GetResult();
            if (!run.IsSuccess)
                throw new InvalidOperationException($"плечо {armId}, строка {row.RowId}: {run.ErrorMessage}");

            var value = run.Value!;
            var text = value.FinalHumanResult ?? string.Empty;
            var metrics = value.FlowResult?.Metrics ?? new Dictionary<string, string>(StringComparer.Ordinal);
            var adapterId = metrics.TryGetValue("adapter_id", out var ad) ? ad : "не сообщено";
            var confidence = metrics.TryGetValue("confidence", out var cf) &&
                double.TryParse(cf, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 0.0;

            var answerTense = TenseOfAnswer(text);
            var exactCorrect = string.Equals(text.Trim(), row.GoldTarget, StringComparison.OrdinalIgnoreCase);
            var tenseCorrect = string.Equals(answerTense, row.GoldTense, StringComparison.Ordinal);
            var accepted = string.Equals(value.OverallVerdict, "TRANSLATED", StringComparison.Ordinal);
            var outcome = exactCorrect
                ? "верно"
                : accepted ? "ложное принятие" : "честный отказ";

            answers.Add(new AnswerRecord(
                row.RowId, row.Source, row.Kind, row.GoldTarget, row.GoldTense,
                text, adapterId, value.OverallVerdict, confidence,
                answerTense, exactCorrect, tenseCorrect, outcome));
        }
        answerWatch.Stop();

        // The reading of the split after training. The machine does not give out its parsing unit,
        // so a separate instance of the same product class is read,
        // trained by the same records through the same public method TrainOnExample.
        var readbacks = new List<TokenizeReadback>();
        var records = new List<RecordInfo>();
        var probes = new List<AddressProbe>();
        var labels = new List<AddressLabel>();

        if (batch is not null)
        {
            var mirror = new SemanticTokenizerUnit();
            foreach (var example in batch.Examples.Where(e =>
                string.Equals(e.UnitId, TranslationUnitIds.SemanticTokenizer, StringComparison.Ordinal)))
                mirror.TrainOnExample(example);

            foreach (var pair in Pairs)
                readbacks.Add(Readback(mirror.Tokenize(pair.ASide, "ru"), pair.ASide));

            foreach (var example in batch.Examples)
                records.Add(new RecordInfo(
                    example.ExampleId, example.UnitId, example.SemanticSignature,
                    example.RejectedType, example.InputJson, example.ChosenOutputJson,
                    example.RejectedOutputJson));

            var baseTokenizer = new TranslationSemanticTokenizer();
            foreach (var row in Panel)
            {
                var seq = baseTokenizer.Tokenize(row.Source, "ru");
                var full = state.KnnStore.Entries.Where(e =>
                    string.Equals(e.Signature, seq.Signature, StringComparison.Ordinal)).ToArray();
                var prefix = state.KnnStore.Entries.Where(e =>
                    string.Equals(e.Signature, seq.PrefixSignature, StringComparison.Ordinal)).ToArray();
                var structure = state.KnnStore.Entries.Where(e =>
                    string.Equals(e.Signature, seq.StructureSignature, StringComparison.Ordinal)).ToArray();
                var patternHit = state.SemanticTokenizer.PatternCorrections.Any(p =>
                    string.Equals(p.Signature, seq.Signature, StringComparison.Ordinal));

                probes.Add(new AddressProbe(
                    row.RowId, seq.Signature, seq.PrefixSignature, seq.StructureSignature,
                    full.Length > 0, full.Select(e => e.Target).ToArray(),
                    prefix.Length > 0, prefix.Select(e => e.Target).ToArray(),
                    structure.Length > 0, structure.Select(e => e.Target).ToArray(),
                    patternHit));
            }

            foreach (var pair in Pairs)
            {
                var executorRecord = batch.Examples.First(e =>
                    string.Equals(e.ExampleId, $"{pair.Id}:executor", StringComparison.Ordinal));
                var trueTense = TrueTense[pair.Id];
                var appended = executorRecord.SemanticSignature
                    .Split('|', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault(part => part.StartsWith("RULE:", StringComparison.Ordinal)) ?? "нет пометки";
                var matches = string.Equals(appended, $"RULE:TENSE_{trueTense}", StringComparison.Ordinal);
                labels.Add(new AddressLabel(pair.Id, trueTense, executorRecord.SemanticSignature, appended, matches));
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedStart;

        return new ArmOutcome(
            ArmId: armId,
            Description: description,
            RuleTagSource: ruleTagSource,
            BatchJson: batchJson,
            BatchSha256: batchJson is null ? null : Sha256(batchJson),
            Records: records,
            LessonsAssigned: lessonsAssigned,
            LessonsPerformed: lessonsPerformed,
            TrainedUnitCount: promoted.Length,
            PromotedUnitIds: promoted,
            StructuredIdentitiesAfter: state.StructuredTrainingIdentities.Count,
            StateSha256Before: shaBefore,
            StateSha256After: shaAfter,
            StateChanged: !string.Equals(shaBefore, shaAfter, StringComparison.Ordinal),
            KnnEntriesBefore: knnBefore,
            KnnEntriesAfter: state.KnnStore.Entries.Count,
            PatternCorrectionsAfter: state.SemanticTokenizer.PatternCorrections.Count,
            SignatureCorrectionsAfter: state.SemanticTokenizer.SignatureCorrections.Count,
            ExactSourceEntriesAfter: ruEnExecutor?.ExactSourceMap.Count ?? 0,
            VerifierMarkerRulesAfter: state.QualityVerifier.RequiredTermsBySourceMarker.Count,
            KnnSignaturesAfter: state.KnnStore.Entries.Select(e => e.Signature).Distinct(StringComparer.Ordinal).ToArray(),
            PatternCorrectionSignaturesAfter: state.SemanticTokenizer.PatternCorrections.Select(p => p.Signature).ToArray(),
            Answers: answers,
            Readbacks: readbacks,
            Probes: probes,
            AddressLabels: labels,
            TrainMs: trainMs,
            AnswerMs: answerWatch.ElapsedMilliseconds,
            AllocatedBytes: allocated);
    }

    private static TokenizeReadback Readback(SemanticTokenSequence seq, string source)
        => new(
            source,
            seq.Pattern.ToString(),
            seq.Signature,
            seq.PrefixSignature,
            seq.StructureSignature,
            seq.RuleTags.ToArray(),
            seq.Tokens.Select(t => $"{t.Word}/{t.Lemma}/{t.Pos}/{t.Role}/{t.Concept}").ToArray());

    // The tense of the verb is determined by the actual text of the answer and not by the reference.
    private static string TenseOfAnswer(string text)
    {
        var past = Regex.IsMatch(text ?? string.Empty, @"\bchecked\b", RegexOptions.IgnoreCase);
        var present = Regex.IsMatch(text ?? string.Empty, @"\bchecks\b", RegexOptions.IgnoreCase);
        if (past && !present) return "PAST";
        if (present && !past) return "PRESENT";
        if (past && present) return "BOTH";
        return "NONE";
    }

    private static Score ScoreOf(ArmOutcome arm)
        => new(
            arm.Answers.Count(a => a.ExactCorrect),
            arm.Answers.Count(a => a.TenseCorrect),
            arm.Answers.Count(a => a.Outcome == "ложное принятие"),
            arm.Answers.Count(a => a.Outcome == "честный отказ"),
            arm.Answers.Count);

    // The limit of a constant answer: the best result of the strategy "always answer one and the same thing".
    private static (int Exact, int Tense, string Answer) ConstantAnswerCeiling()
    {
        var candidates = Panel.Select(r => r.GoldTarget).Distinct(StringComparer.Ordinal).Append(string.Empty);
        var best = (Exact: -1, Tense: -1, Answer: string.Empty);
        foreach (var candidate in candidates)
        {
            var exact = Panel.Count(r => string.Equals(candidate.Trim(), r.GoldTarget, StringComparison.OrdinalIgnoreCase));
            var tense = Panel.Count(r => string.Equals(TenseOfAnswer(candidate), r.GoldTense, StringComparison.Ordinal));
            if (exact > best.Exact || (exact == best.Exact && tense > best.Tense))
                best = (exact, tense, candidate);
        }
        return best;
    }

    // A stable fingerprint of the learned state: the timestamp of the export and
    // the clock readings from the training history are excluded, otherwise the fingerprint would change
    // without a single new record in the memory.
    private static string StableState(TranslationMachineCheckpoint checkpoint)
        => JsonSerializer.Serialize(new
        {
            checkpoint.Version,
            checkpoint.AccuracyAfterLastBatch,
            checkpoint.HasStructuredTraining,
            checkpoint.KnnStore,
            checkpoint.SemanticTokenizer,
            checkpoint.Executors,
            checkpoint.QualityVerifier,
            checkpoint.StructuredTrainingIdentities
        }, Stable);

    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // All saved JSON files are written at once with Unix line feeds: the whitespace check
    // before a commit complains about Windows line feeds, which the serializer puts.
    private static void WriteJson(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, Pretty);
        var lf = json.Replace("\r\n", "\n").Replace("\r", "\n");
        if (!lf.EndsWith('\n')) lf += "\n";
        File.WriteAllText(path, lf, new UTF8Encoding(false));
    }
}
