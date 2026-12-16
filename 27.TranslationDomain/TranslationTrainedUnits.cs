// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using System.Text.Json;
using System.Text.Json.Serialization;

// This file defines the three trainable units of the translation pipeline:
//   SemanticTokenizerUnit  — corrects pattern classification via DPO feedback
//   ExecutorUnit           — assembles translations via KNN + E26 word-choice + E27 reorder
//   QualityVerifierUnit    — verifies translations against learned concept requirements
//
// Each unit implements ITranslationUnitTrainer.
// The bridge between training and inference is TranslationKnnStore (shared by reference).
// Governed by: PARALLEL-DOMAIN-TRAINING-ROADMAP-v1.md Direction 1, decisions A-LM-02, A-LM-04.

// ── JSON transfer objects (shared by all three units) ──────────────────────────

// TokenizerInput is the JSON-serialised input for SemanticTokenizerUnit training examples.
public sealed record TokenizerInput(string RawText, string SourceLang);

// TokenizerOutput is the JSON-serialised chosen output for SemanticTokenizerUnit training examples.
//
// RuleTags and AnnotationVersion are deliberately added as the last fields: a training row of the
// former shape reads as version 0 with no tag set, that is, it stays exactly what it was.
public sealed record TokenizerOutput(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] SentencePattern Pattern,
    string Signature,
    // RuleTags — the consistent set of training tags of THIS row. It describes the same
    // corrected answer as the sentence pattern with its signature does, rather than the former shape of the row.
    IReadOnlyList<string>? RuleTags = null,
    // AnnotationVersion names the shape of the annotation row: 0 — the former row, which has no tag
    // set and by which key consistency cannot be restored at all; 1 — a row with its own
    // consistent set. Version 0 does not acquire the corrected status by itself.
    int AnnotationVersion = 0);

// TranslationTokenizerAnnotationVersions names the shapes of the training annotation row in words,
// so that the version number does not stand in the code as a bare number.
public static class TranslationTokenizerAnnotationVersions
{
    // Legacy — the former row: the sentence pattern and the signature only.
    public const int Legacy = 0;

    // ConsistentTagSet — a row with its own consistent set of tags.
    public const int ConsistentTagSet = 1;
}

// ExecutorInput is the JSON-serialised input for ExecutorUnit training examples.
public sealed record ExecutorInput(string SourceText, string SourceLang, string TopicDomain);

// ExecutorWordMapping is one learned word-to-word mapping with its associated concept.
public sealed record ExecutorWordMapping(
    string SourceWord,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] SemanticConcept Concept,
    string TargetWord);

public sealed record ExecutorPhraseMapping(
    string SourcePhrase,
    string TargetPhrase);

// ExecutorOutput is the JSON-serialised chosen output for ExecutorUnit training examples.
public sealed record ExecutorOutput(
    string Text,
    double Confidence,
    IReadOnlyList<ExecutorWordMapping>? WordMappings,
    IReadOnlyList<ExecutorPhraseMapping>? PhraseMappings = null);

// VerifierInput is the JSON-serialised input for QualityVerifierUnit training examples.
public sealed record VerifierInput(string SourceText, string CandidateText);

// VerifierOutput is the JSON-serialised chosen output for QualityVerifierUnit training examples.
public sealed record VerifierOutput(
    double Score,
    IReadOnlyList<string>? Issues,
    bool Pass,
    string? CorrectionHint);

public sealed record VerificationResult(
    double Score,
    IReadOnlyList<string> Issues,
    bool Pass,
    string? CorrectionHint);

// ── SemanticTokenizerUnit ──────────────────────────────────────────────────────

// SemanticTokenizerUnit wraps TranslationSemanticTokenizer and applies DPO-trained corrections.
// Training: reads chosen pattern from example, stores it as a correction for the example's signature.
// Inference: runs rule-based tokenizer then overlays trained pattern corrections.
// UnitId: "semantic-tokenizer"
public sealed class SemanticTokenizerUnit : ITranslationUnitTrainer
{
    // UnitId is the routing key used in TranslationLearningExample.UnitId.
    public string UnitId => "semantic-tokenizer";

    // _tokenizer is the rule-based semantic tokenizer used as the Bootstrap fallback.
    private readonly TranslationSemanticTokenizer _tokenizer = new();

    // _patternCorrections stores trained overrides: input_signature → corrected_pattern.
    // Populated when TrainOnExample receives an example that disagrees with the rule-based result.
    private readonly Dictionary<string, SentencePattern> _patternCorrections
        = new(StringComparer.Ordinal);

    private readonly Dictionary<string, TokenizerOutput> _signatureCorrections
        = new(StringComparer.OrdinalIgnoreCase);

    // Tokenize runs the base tokenizer and applies any trained pattern correction for this input.
    public SemanticTokenSequence Tokenize(string rawText, string sourceLang)
    {
        // Run the base rule-based tokenizer to get the initial sequence.
        var seq = _tokenizer.Tokenize(rawText, sourceLang);

        if (_signatureCorrections.TryGetValue(Normalize(rawText), out var exactCorrection))
        {
            // A version 1 row carries ITS OWN consistent set of training tags. Formerly the correction
            // changed the sentence pattern and the signature, while it left the tags from the former, mistaken
            // shape of the row: the corrected answer wore the tags of its own past, the prefix and
            // structure keys were assembled with no tags at all, and the reading address diverged from the
            // address under which training had put the translation.
            if (exactCorrection.AnnotationVersion >= TranslationTokenizerAnnotationVersions.ConsistentTagSet)
            {
                // A defensive copy: no reference to the stored set is handed outwards, otherwise a reader
                // could silently change the trained state.
                var correctedTags = (exactCorrection.RuleTags ?? []).ToArray();

                // All the keys are assembled by ONE shared calculator out of the corrected pattern, the tokens
                // and exactly this set of tags. This branch no longer has any other formula.
                var correctedKeys = TranslationSemanticTokenizer.ComposeSignatures(
                    exactCorrection.Pattern, seq.Tokens, correctedTags);

                return seq with
                {
                    Pattern = exactCorrection.Pattern,
                    // The full key is handed out AS STORED: the lesson lies in the memory under it, and it carries
                    // the separate verified tags of the training row in addition. Its consistency with
                    // the set was secured by the batch builder, which assembled it with the same calculator.
                    Signature = exactCorrection.Signature,
                    PrefixSignature = correctedKeys.PrefixSignature,
                    StructureSignature = correctedKeys.StructureSignature,
                    RuleTags = correctedTags
                };
            }

            // A row of the former shape: it has no tag set, there is nothing to make consistent, therefore its
            // behaviour stays exactly as it was. Version 0 does not acquire the corrected status
            // by itself.
            return seq with
            {
                Pattern = exactCorrection.Pattern,
                Signature = exactCorrection.Signature,
                PrefixSignature = BuildLegacyPrefixSignature(exactCorrection.Pattern, seq.Tokens),
                StructureSignature = BuildLegacyStructureSignature(exactCorrection.Pattern, seq.Tokens)
            };
        }

        // The correction is looked up by the CANONICAL key — exactly the one under which training itself
        // put it. A rule-based parse carries no provenance segment, therefore canonicalisation changes
        // nothing in the value here; it stands explicitly so that the write key and the read key are computed
        // the same way in one place and can no longer diverge.
        if (_patternCorrections.TryGetValue(TranslationSemanticKey.Canonicalize(seq.Signature), out var corrected)
            && corrected != seq.Pattern)
        {
            // A correction of the sentence PATTERN says nothing about tags, therefore the consistent
            // set of this branch is the tags of the parse itself. Formerly the signature was rebuilt here
            // by substituting the start of the string, while the prefix and structure keys were rebuilt by another
            // formula with no tags; the result was the same mixture of a new pattern with old keys.
            var correctedSignatures = TranslationSemanticTokenizer.ComposeSignatures(
                corrected, seq.Tokens, seq.RuleTags);

            return seq with
            {
                Pattern = corrected,
                Signature = correctedSignatures.Signature,
                PrefixSignature = correctedSignatures.PrefixSignature,
                StructureSignature = correctedSignatures.StructureSignature
            };
        }

        return seq;
    }

    // TrainOnExample reads the chosen (correct) tokenizer output and stores any pattern correction.
    public void TrainOnExample(TranslationLearningExample example)
    {
        // Held-out examples are for evaluation only — do not train on them.
        if (example.HeldOut) return;

        // Deserialise the chosen output to extract the correct pattern.
        var chosen = JsonSerializer.Deserialize<TokenizerOutput>(example.ChosenOutputJson,
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } });
        if (chosen is null) return;

        // The correction is put under the CANONICAL lesson key. Formerly the training-row key stood here
        // as it is, and in exact-pair mode it carries the provenance segment; the reader below looks up by
        // the parse of the text, where there is no provenance, therefore such a correction was never found.
        _patternCorrections[TranslationSemanticKey.Canonicalize(example.SemanticSignature)] = chosen.Pattern;

        var input = JsonSerializer.Deserialize<TokenizerInput>(example.InputJson,
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } });
        if (input is null) return;

        // The shape of the training tag set is checked BEFORE the write into the trained state. A set
        // that names two tenses at once or carries an empty tag describes not one answer
        // but a mixture; such a row must not be accepted, and the previously accepted state stays whole.
        var annotation = TranslationVerifiedRuleTags.ValidateTrainedAnnotation(chosen.RuleTags);
        if (!annotation.IsSuccess) return;

        // The set is copied: a training row from outside can no longer change the trained state.
        // The stored lesson signature is canonicalised: it is exactly its own exact reading path that returns
        // it outwards as the runtime signature, and provenance has no place there.
        _signatureCorrections[Normalize(input.RawText)] = chosen with
        {
            Signature = TranslationSemanticKey.Canonicalize(chosen.Signature),
            RuleTags = annotation.Value!.Count == 0 && chosen.RuleTags is null
                ? null
                : annotation.Value!.ToArray()
        };
    }

    private static string Normalize(string text)
    {
        return string.Join(" ", (text ?? "").Trim().Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries));
    }

    // BuildLegacyPrefixSignature — the FORMER shape of the prefix key of a late correction: the sentence
    // pattern and the first concepts, with no training tags.
    //
    // It is kept exactly for a version 0 row, which has no tag set: by such a row there is nothing
    // to make the keys consistent with, and inventing tags for it is forbidden. For a version 1 row the keys
    // are assembled by the shared parse calculator, and that shape is not applied there.
    private static string BuildLegacyPrefixSignature(SentencePattern pattern, IReadOnlyList<SemanticToken> tokens)
    {
        var prefix = string.Join("|",
            tokens.Where(t => t.Concept != SemanticConcept.UNKNOWN)
                  .Take(2)
                  .Select(t => t.Concept.ToString()));
        return string.IsNullOrEmpty(prefix) ? pattern.ToString() : $"{pattern}|{prefix}";
    }

    // BuildLegacyStructureSignature — the former shape of the structure key of a late correction: the sentence
    // pattern and the parts of speech, with no training tags. It is applied only to a version 0 row.
    private static string BuildLegacyStructureSignature(SentencePattern pattern, IReadOnlyList<SemanticToken> tokens)
        => $"{pattern}|{string.Join("|", tokens.Select(t => t.Pos.ToString()))}";

    // MeasureAccuracy evaluates held-out tokenizer examples and returns the fraction
    // where the tokenizer produces the correct sentence pattern.
    public double MeasureAccuracy(IReadOnlyList<TranslationLearningExample> heldOut)
    {
        // Filter to held-out examples for this unit only.
        var relevant = heldOut.Where(e => e.HeldOut && e.UnitId == UnitId).ToList();
        if (relevant.Count == 0) return 0.0;

        var correct = 0;
        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        foreach (var ex in relevant)
        {
            // Deserialise the input and expected output.
            var input    = JsonSerializer.Deserialize<TokenizerInput>(ex.InputJson, opts);
            var expected = JsonSerializer.Deserialize<TokenizerOutput>(ex.ChosenOutputJson, opts);
            if (input is null || expected is null) continue;

            // Run the tokenizer and compare the resulting pattern to the expected pattern.
            var result = Tokenize(input.RawText, input.SourceLang);
            if (result.Pattern == expected.Pattern) correct++;
        }

        return (double)correct / relevant.Count;
    }

    // ExportCheckpoint builds a SemanticTokenizerUnitCheckpoint from all current trained corrections.
    // Pattern corrections are sorted by signature; signature corrections are sorted by normalized key.
    internal SemanticTokenizerUnitCheckpoint ExportCheckpoint()
    {
        // Serialize _patternCorrections as a sorted list of (signature, pattern) entries.
        var patternCorrections = _patternCorrections
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new SemanticTokenizerPatternCorrectionCheckpoint(kv.Key, kv.Value))
            .ToList();
        // Serialize _signatureCorrections as a sorted list of (normalizedRawText, pattern, signature) entries.
        // The training tag set and the row shape number are stored together with the key: without them a fresh
        // load could restore neither the correct tags nor the agreement of the keys, and
        // the restored unit would return the guess of a raw parse.
        var signatureCorrections = _signatureCorrections
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new SemanticTokenizerSignatureCorrectionCheckpoint(
                kv.Key,
                kv.Value.Pattern,
                kv.Value.Signature,
                // A copy of the set: the snapshot must not reference the live trained state.
                kv.Value.RuleTags?.ToArray(),
                kv.Value.AnnotationVersion))
            .ToList();
        // Return the combined checkpoint record.
        return new SemanticTokenizerUnitCheckpoint(patternCorrections, signatureCorrections);
    }

    // ImportCheckpoint clears all trained corrections and restores them from the checkpoint.
    // Does not re-run the tokenizer — restores keys and values exactly as serialized.
    internal void ImportCheckpoint(SemanticTokenizerUnitCheckpoint checkpoint)
    {
        // Clear both correction dictionaries before restoring to avoid stale entries.
        _patternCorrections.Clear();
        _signatureCorrections.Clear();
        // Pattern corrections are restored under the CANONICAL key. This is exactly the migration
        // of old stored memory: a key written by the former shape with a provenance segment
        // is brought at load time to the shape by which the reader looks up. The checkpoint
        // file itself does not change in the process — it is only read, and the former row stays
        // reproducible.
        foreach (var entry in checkpoint.PatternCorrections)
            _patternCorrections[TranslationSemanticKey.Canonicalize(entry.Signature)] = entry.Pattern;
        // Exact corrections are restored at the former address — the normalised training
        // text — while the stored signature is brought to the canonical shape for the same reason.
        // The training tag set and the row shape number are restored together with the signature, otherwise
        // the restored unit would hand out a corrected pattern with old tags.
        foreach (var entry in checkpoint.SignatureCorrections)
            _signatureCorrections[entry.NormalizedRawText] = new TokenizerOutput(
                entry.Pattern,
                TranslationSemanticKey.Canonicalize(entry.TokenizerSignature),
                // A copy of the set: the live state must not reference the snapshot that was read.
                entry.RuleTags?.ToArray(),
                entry.AnnotationVersion);
    }
}

// ── ExecutorUnit ───────────────────────────────────────────────────────────────

// ExecutorUnit assembles the final English translation using:
//   1. KNN (K-Nearest Neighbour) retrieval from TranslationKnnStore (trained pairs)
//   2. E26 contextual word-choice dictionary (concept-aware word mapping)
//   3. E27 minimal word-order correction (TECH_TERM + VALIDATE_CHECK → "null check" not "check null")
//
// The shared TranslationKnnStore is the bridge between training (AddPair) and inference (FindNearest).
// UnitId: "executor-{direction}" e.g. "executor-ru_en"
public sealed class ExecutorUnit : ITranslationUnitTrainer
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

    // Observation of the candidates actually found, before the last recheck inside the selection loop.
    // The meaning of the field changed together with the order of admission: formerly these were rows that the source
    // similarity threshold had NOT yet seen, now — rows that already passed the full admission inside
    // the cascade, including that threshold. A read-only copy does not let the check change the memory
    // or the result of the cascade.
    internal Action<IReadOnlyList<(string Source, string Target)>, double>? BeforeKnnSourceFloor { get; set; }

    // ExecutorUnit requires a shared KNN store so training and inference use the same data.
    public ExecutorUnit(TranslationDirection direction, TranslationKnnStore knnStore)
    {
        // Store the direction for UnitId generation and inference routing.
        _direction = direction;
        // Share the KNN store — this is the sole bridge between TrainBatchAsync and inference.
        _knnStore = knnStore;
    }

    // Execute assembles a translation for the given semantic token sequence.
    // Path: KNN lookup → exact match → return; fallback → E26 word map + E27 reorder.
    public TranslationCandidate Execute(SemanticTokenSequence tokens, string topicDomain)
    {
        // The observation of the neighbour search work starts from the state "unknown". This
        // is an expressible state rather than an absence of value: while no branch of the cascade has run,
        // the executor has reported nothing yet, and by itself this will never become "no".
        var searchAttempt = TranslationNeighbourSearchAttempt.UNKNOWN;

        // The number of candidates received from the memory. Empty means "not measured", rather than zero.
        int? candidateCount = null;

        // The number of admitted candidates among those inspected. Empty means "not measured", rather than zero.
        int? eligibleCount = null;

        // The address of the selected memory row. Empty means "no neighbour was selected".
        string? selectedRecordAddress = null;

        // The real id of the selected lesson. Empty means "there is no id", and what caused that is told by
        // the kind of identity below; the empty value by itself does not pretend to be an answer.
        string? selectedLessonId = null;

        // The kind of identity of the selected lesson starts from "unknown" for the same reason for which
        // the search-attempt flag starts from "unknown": while the executor has reported nothing,
        // this state has no right to be read as a definite answer.
        var selectedLessonIdentity = TranslationSelectedLessonIdentityKind.UNKNOWN;

        // WithReceipt attaches the observation to an answer that is already assembled and does not change the answer itself:
        // the text, the confidence and the branch identity stay exactly what the cascade assembled them as.
        TranslationCandidate WithReceipt(TranslationCandidate answer, string? abstentionReason) =>
            answer with
            {
                SearchReceipt = new TranslationNeighbourSearchReceipt(
                    searchAttempt,
                    candidateCount,
                    eligibleCount,
                    selectedRecordAddress,
                    // The final source is taken from the finished answer; the reverse inference is forbidden.
                    answer.AdapterId,
                    abstentionReason,
                    // The lesson id and its kind are carried over exactly as the search produced them.
                    // They are not recomputed here and are not inferred from the name of the branch.
                    selectedLessonId,
                    selectedLessonIdentity)
            };

        // The request topic is no longer ignored: it is one half of the address of the cell.
        // Both halves are produced by the single shared builder that training also calls, so a
        // lesson can never be stored under an address this reader cannot reproduce.
        var exactKey = TranslationExactSourceKey.Create(
            string.Join(" ", tokens.Tokens.Select(token => token.Word)), topicDomain);
        // Read the cell of this exact topic only; another topic's lesson stays in its own cell.
        if (_exactTopicSourceMap.TryGetValue(exactKey, out var exactTranslation))
        {
            // An early exact answer: the neighbour search was not started, and the reason is named directly.
            searchAttempt = TranslationNeighbourSearchAttempt.NOT_ATTEMPTED;
            return WithReceipt(
                new TranslationCandidate(exactTranslation, 0.93, UnitId + "-exact-source"),
                TranslationNeighbourSearchReceipt.AbstentionEarlyExactAnswer);
        }

        if (TryComposeFromPhraseMappings(tokens, out var phraseTranslation))
        {
            // The phrase composition answered — the cascade again did not reach the neighbour search.
            searchAttempt = TranslationNeighbourSearchAttempt.NOT_ATTEMPTED;
            return WithReceipt(
                new TranslationCandidate(phraseTranslation, 0.86, UnitId + "-phrase-map"),
                TranslationNeighbourSearchReceipt.AbstentionEarlyPhraseAnswer);
        }

        if (TryComposeFromWordMappings(tokens, out var wordMappedTranslation))
        {
            // The word composition answered — the neighbour search was not started either.
            searchAttempt = TranslationNeighbourSearchAttempt.NOT_ATTEMPTED;
            return WithReceipt(
                new TranslationCandidate(
                    wordMappedTranslation,
                    0.50,
                    UnitId + (tokens.RuleTags.Count > 0 ? "-rule-wordmap" : "-wordmap")),
                TranslationNeighbourSearchReceipt.AbstentionEarlyWordAnswer);
        }

        // The only support for a search without a threshold — a real known semantic concept in
        // the parse. Formerly a second condition stood beside it: "the working key carries a provenance
        // segment". That was exactly the hole: a foreign training-pair id in the key by itself led
        // an ordinary row into the branch with a floor of zero, that is, provenance in effect cancelled the
        // direction confidence threshold. Provenance now lives in a separate field and has no influence
        // whatsoever on the choice of branch.
        var hasSemanticConcept = tokens.Tokens.Any(token => token.Concept != SemanticConcept.UNKNOWN);
        if (hasSemanticConcept)
        {
            // The search is started — and the executor itself reports that, here, at the point of the start.
            // The flag is set BEFORE the outcome of the search, therefore a failed search stays "attempted".
            searchAttempt = TranslationNeighbourSearchAttempt.ATTEMPTED;
            var semanticSelected = TrySelectKnnCandidate(
                tokens,
                minimumSourceSimilarity: 0.0,
                out var semanticKnnCandidate,
                out var semanticObservation);

            // The observation is carried into the receipt regardless of whether a neighbour was selected or not.
            candidateCount = semanticObservation.CandidateCount;
            eligibleCount = semanticObservation.EligibleCount;
            selectedRecordAddress = semanticObservation.SelectedRecordAddress;
            // The lesson id and the kind of its identity are carried over the same way and in the same place.
            selectedLessonId = semanticObservation.SelectedLessonId;
            selectedLessonIdentity = semanticObservation.SelectedLessonIdentity;

            // A lawful neighbour was selected: there was no abstention, therefore the reason is empty.
            if (semanticSelected)
                return WithReceipt(semanticKnnCandidate, null);
        }
        else if (_direction == TranslationDirection.EN_RU)
        {
            // The ordinary English-to-Russian branch: the search with the source similarity threshold is started as well,
            // and the attempt is marked before the outcome. The direction condition is separated from the search call,
            // so that "the direction does not search" and "we searched but selected nobody" stop merging into one.
            searchAttempt = TranslationNeighbourSearchAttempt.ATTEMPTED;
            var ordinarySelected = TrySelectKnnCandidate(
                tokens,
                EnRuOrdinaryKnnMinimumSourceSimilarity,
                out var ordinaryKnnCandidate,
                out var ordinaryObservation);

            // The observation is carried into the receipt the same way as in the semantic branch.
            candidateCount = ordinaryObservation.CandidateCount;
            eligibleCount = ordinaryObservation.EligibleCount;
            selectedRecordAddress = ordinaryObservation.SelectedRecordAddress;
            // The lesson id and the kind of its identity are carried over the same way and in the same place.
            selectedLessonId = ordinaryObservation.SelectedLessonId;
            selectedLessonIdentity = ordinaryObservation.SelectedLessonIdentity;

            if (ordinarySelected)
                return WithReceipt(
                    ordinaryKnnCandidate with
                    {
                        Confidence = 0.84,
                        AdapterId = UnitId + "-ordinary-source-knn"
                    },
                    null);
        }
        else
        {
            // There are no known semantic concepts in the parse, and for this direction an ordinary search
            // with the source similarity threshold is not provided at all: the search was not started.
            searchAttempt = TranslationNeighbourSearchAttempt.NOT_ATTEMPTED;
        }

        // The reason for abstention at the tail of the cascade is read from what the executor reported, rather than
        // from the name of the branch that assembled the answer in the end.
        var tailAbstentionReason = searchAttempt == TranslationNeighbourSearchAttempt.ATTEMPTED
            ? TranslationNeighbourSearchReceipt.AbstentionNoEligibleNeighbour
            : TranslationNeighbourSearchReceipt.AbstentionDirectionHasNoOrdinarySearch;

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
                // The dictionary assembled the answer, but the receipt keeps what the search reported: if the search
                // happened and selected nobody, "attempted" stands here together with a dictionary source.
                return WithReceipt(
                    new TranslationCandidate(
                        mappedTranslation,
                        0.50,
                        UnitId + "-wordmap"),
                    tailAbstentionReason);
        }

        // The last return of the cascade: the source of the answer is the dictionary, while the search observation stays
        // the one the executor produced, and it is not recomputed from the name of this branch.
        return WithReceipt(
            new TranslationCandidate(
                string.Join(" ", parts),
                0.49,
                UnitId + "-fallback"),
            tailAbstentionReason);
    }

    private bool TrySelectKnnCandidate(
        SemanticTokenSequence tokens,
        double minimumSourceSimilarity,
        out TranslationCandidate candidate,
        // The observation about the real work of this search: how many candidates arrived, how many passed
        // admission and which row was selected. It is produced here, at the place of the work, rather than at the caller.
        out TranslationNeighbourSearchObservation observation)
    {
        candidate = new TranslationCandidate(string.Empty, 0.0, UnitId);
        // Before the memory is addressed there is nothing to observe yet: not a single candidate has been received.
        observation = new TranslationNeighbourSearchObservation(0, 0, null);
        var sourceText = string.Join(" ", tokens.Tokens.Select(token => token.Word));
        // The twin entry point of the memory is called: the same cascade, the same admission, the same order of levels, but
        // every row arrives together with the identity of its own lesson. The former open entry point of the cascade
        // discards the identity, and there was nowhere in it to take the lesson id from.
        var nearest = _knnStore.FindNearestCascadeWithLessonIds(
            TranslationSemanticKey.Canonicalize(tokens.Signature),
            TranslationSemanticKey.Canonicalize(tokens.PrefixSignature),
            TranslationSemanticKey.Canonicalize(tokens.StructureSignature),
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
            // The FULL admission of this unit is passed in here, rather than only the half about the target. The lower
            // source similarity threshold formerly stayed after the cascade, and because of that the very
            // same illness came back on another condition: a level arrived non-empty, the threshold rejected
            // every row on it, while descending to a more general level was no longer possible. The value of the threshold
            // did NOT change — only the place where it is asked changes.
            candidatePredicate: (candidateSource, target) =>
                // The first half of the admission: the target is non-empty and fit for this direction.
                !string.IsNullOrWhiteSpace(target)
                && IsTargetCompatibleForDirection(tokens, target)
                // The second half: with a zero floor the threshold is not asked at all, therefore the lawful
                // semantic branch keeps its own floor of zero exactly unchanged.
                && (minimumSourceSimilarity <= 0.0
                    || SourceTokenSimilarity(sourceText, candidateSource) >= minimumSourceSimilarity));

        // The composition of this observation hook has not changed: only the source and the
        // target still go outwards. The lesson identity is dropped here, because the hook observes admission rather than identity.
        BeforeKnnSourceFloor?.Invoke(
            Array.AsReadOnly(nearest.Select(entry => (entry.Source, entry.Target)).ToArray()),
            minimumSourceSimilarity);

        // The number of candidates that the memory actually returned to this call.
        var candidateCount = nearest.Count;

        // The number of admitted candidates among the INSPECTED ones. The loop stops at the first
        // admitted neighbour, and no extra comparisons are made for the sake of the counter: the cost does not change.
        var eligibleCount = 0;

        foreach (var neighbor in nearest)
        {
            // The same three conditions stay here as the last recheck of rows that are already admitted.
            // They have stopped being the first and only point of application: the decision "is the row
            // fit" is now taken inside the cascade, before the number of neighbours is limited.
            if (string.IsNullOrWhiteSpace(neighbor.Target))
                continue;

            if (!IsTargetCompatibleForDirection(tokens, neighbor.Target))
                continue;

            if (minimumSourceSimilarity > 0.0 &&
                SourceTokenSimilarity(sourceText, neighbor.Source) < minimumSourceSimilarity)
                continue;

            // The row passed the whole admission in full, therefore it counts as admitted.
            eligibleCount++;

            candidate = new TranslationCandidate(neighbor.Target, 0.88, UnitId + "-knn");

            // The address of the selected row is derived from its own stored source by the same
            // product normaliser by which the exact memory is addressed. This is still the address of the
            // ROW, and it does not prove the uniqueness of the lesson — it is left as it is.
            //
            // The real LESSON ID is taken from the selected row itself. Now the row has one: writing the
            // lesson puts it into the cell beside the pair, while the twin entry point of the memory hands it out together with
            // the row. It is not computed from the source text, therefore two different lessons with
            // one and the same source are distinguishable by exactly this field.
            //
            // The kind of identity is named BY THE FACT that this row has an id. A row from the former
            // stored memory carries no id, and the receipt honestly says "the record address only"
            // instead of calling that address a lesson id: the unknown is not turned into a
            // definite answer.
            observation = new TranslationNeighbourSearchObservation(
                candidateCount,
                eligibleCount,
                NormalizeMapKey(neighbor.Source),
                neighbor.LessonId,
                neighbor.LessonId is null
                    ? TranslationSelectedLessonIdentityKind.RECORD_ADDRESS_ONLY
                    : TranslationSelectedLessonIdentityKind.LESSON_ID);
            return true;
        }

        // The search took place, but not a single neighbour passed admission. The zero here is a measured zero,
        // rather than "unknown": the loop inspected the whole received list to the end.
        observation = new TranslationNeighbourSearchObservation(candidateCount, eligibleCount, null);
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

    // The shared holder of the lesson parsing options of this unit. Formerly the options
    // were created anew for EVERY lesson, and together with them the internal
    // type-based parsing directory was built anew — it was exactly this repeated building that
    // was the main cost, rather than the options object itself. One shared instance
    // removes the repeated building; the values of the options stay the same.
    private static class TrainingJsonPolicy
    {
        // The single instance, read-only: after it is created it does not change,
        // and not one place in this file assigns a new value to its properties.
        internal static readonly JsonSerializerOptions Options = new()
        {
            // The same single enumeration converter that stood here before:
            // the behaviour of the parse does not change by a single character.
            Converters = { new JsonStringEnumConverter() }
        };

        // An explicit static constructor sets a lazy first preparation: the parsing
        // directory is built at the first access to this type, rather than at assembly load.
        static TrainingJsonPolicy() { }
    }

    // TrainOnExample reads the chosen translation and stores it in the KNN store and E26 word map.
    public void TrainOnExample(TranslationLearningExample example)
    {
        if (example.HeldOut) return;

        // The options are taken from the shared holder instead of creating new ones for every lesson.
        var opts = TrainingJsonPolicy.Options;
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
        //
        // The source is parsed BEFORE the write, because all three addresses of this lesson are needed
        // at once: they can be compared with one another only when they are assembled together. The parse itself
        // writes nothing and depends on nothing, therefore moving it several lines
        // up changes not one address.
        var sourceTokens = new TranslationSemanticTokenizer().Tokenize(input.SourceText, input.SourceLang);

        // The three addresses of ONE lesson in the same order in which the former write wrote them:
        // the canonical lesson key, then the prefix, then the shape of the phrase.
        var lessonAddresses = new[]
        {
            TranslationSemanticKey.Canonicalize(example.SemanticSignature),
            sourceTokens.PrefixSignature,
            sourceTokens.StructureSignature
        };

        // Equal addresses of this lesson stay in the list once. The comparison is character by character and
        // case sensitive — exactly the one by which the nearest-neighbour memory tells its cells apart;
        // otherwise the removal of a duplicate and the addressing of cells would diverge. The first address in order stays
        // in its place: the distinct selection keeps the first occurrence.
        //
        // Formerly three writes went one after another here, they were not compared with one another, while the write entry point
        // appends the pair to the end of the cell unconditionally. Therefore when two addresses coincided, one and
        // the same lesson occupied two places in one cell: training counted its weight as twice
        // the real one, while in the nearest-neighbour output the extra place was taken away from another lesson.
        //
        // Only equal addresses INSIDE one presentation of a lesson are removed. A repeated
        // presentation of the same lesson — a separate call of this method with its own list, and its
        // writes are still added: this fix has no right to merge repeated lessons.
        // THE IDENTITY OF THIS LESSON is taken from the training example itself: its training-row
        // identity field is exactly the stable lesson id. It is not invented and is not derived from the text of the
        // source, the signature or the target — derivation from the text is exactly what the defect was: two different lessons with
        // one and the same source received one name and became indistinguishable.
        //
        // Why a ready identity is taken rather than an ordinal number of the presentation being assigned: this very
        // value already serves as the identity of the training row in the snapshot of trained personalities, it arrives
        // together with the lesson, survives saving and loading and makes the checks repeatable.
        //
        // An empty or whitespace identity honestly turns into "there is no identity": an empty string
        // would look like the name of a lesson that was in fact never named.
        var lessonId = string.IsNullOrWhiteSpace(example.ExampleId) ? null : example.ExampleId;

        // The id is one and the same for all addresses of ONE presentation: three addresses are three entries to
        // one lesson, rather than three different lessons. The removal of equal addresses inside a presentation
        // stayed as it was, and the boundary of unconditional appending inside the memory itself is untouched.
        foreach (var lessonAddress in lessonAddresses.Distinct(StringComparer.Ordinal))
            _knnStore.AddPair(lessonAddress, input.SourceText, chosen.Text, lessonId);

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
    internal ExecutorUnitCheckpoint ExportCheckpoint()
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
    internal void ImportCheckpoint(ExecutorUnitCheckpoint checkpoint)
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
            // The ACTIVE admission rule of this branch is passed to the planner as a search
            // constraint, rather than only the words and the learned phrases. Formerly it chose the cut by its own
            // rule ("more covered words, and on a tie fewer phrases"), while admission was asked
            // only afterwards — and rejected the chosen cut, although a fit cut existed and had been discarded
            // inside the search. The second selection rule is directly opposite to the second admission path:
            // the search reduced the number of phrases exactly when admission needs to have two of them.
            //
            // The numbers of the threshold are not copied here: the predicate below calls the same single method
            // of the admission rule that is applied to the finished answer of this branch as well.
            var plan = TranslationPhraseCompositionPlanner.PlanAdmissible(
                sourceTokens,
                phraseEntries
                    .Select(entry => new TranslationPhraseEdge(
                        entry.SourceKey, entry.SourceTokens, entry.Target))
                    .ToArray(),
                // Inside this area not a single word has an accepted single-word translation,
                // therefore the covered words and the words covered by phrases are one and the same number, and it
                // is passed into the rule twice for exactly that reason.
                candidate => IsPhraseCompositionAdmissible(
                    candidate.CoveredSourceTokens,
                    candidate.CoveredSourceTokens,
                    candidate.PhraseSpanCount,
                    sourceTokens.Length,
                    candidate.Parts.Count));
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

        // The admission rule of this branch is asked by exactly one method — the same one that the planner above
        // receives as a search constraint. Formerly the formula stood here as a single
        // expression; now it has one owner, and two places cannot diverge in their numbers.
        if (!IsPhraseCompositionAdmissible(
                matchedTokens, matchedPhraseTokens, matchedPhraseSpans, sourceTokens.Length, parts.Count))
            return false;

        translation = NormalizeComposedTranslation(string.Join(" ", parts));
        if (!IsPhraseMapTargetCompatibleForDirection(tokens, translation))
            return false;

        return !string.IsNullOrWhiteSpace(translation);
    }

    // IsPhraseCompositionAdmissible — the ONLY owner of the admission rule of the phrase composition.
    //
    // The rule has not changed by a single character: an answer is fit if no less than 85 per cent of the source words
    // are covered, OR the answer is assembled from no less than two phrases and no less than 50 per cent
    // is covered by phrases; an answer with no phrases or no parts is never fit. Formerly this expression stood
    // as the single condition inside the composition, and there was nowhere else to ask it.
    //
    // Why it became a separate method. The planner now receives this rule as a search
    // constraint, otherwise it discards a fit cut earlier than the rule can see it. If the rule
    // had to be repeated at the call site, the numbers of the threshold would end up in two places and would
    // diverge over time. Now both places — the search predicate and the check of the finished answer — call this
    // method, and the threshold lives in it alone.
    //
    // Why there are TWO numbers of covered words. Outside the planner area the former assembler can add
    // a single-word translation: such a word increases the total coverage, but not the phrase coverage. Inside
    // the planner area there are no single-word translations by the definition of the area itself, and both numbers
    // are equal. The rule reads exactly the two numbers it read before.
    private static bool IsPhraseCompositionAdmissible(
        int matchedTokens,
        int matchedPhraseTokens,
        int matchedPhraseSpans,
        int sourceTokenCount,
        int partsCount)
    {
        // Without the source words the shares are undefined, and there can be no fit answer.
        if (sourceTokenCount <= 0)
            return false;

        // An answer in which there is not a single learned phrase is not a phrase composition.
        if (matchedPhraseSpans == 0)
            return false;

        // An empty set of parts means that there is nothing to say.
        if (partsCount == 0)
            return false;

        // The share of covered source words — the same expression that stood in the former condition.
        var coverage = matchedTokens / (double)sourceTokenCount;
        // The second admission path: no less than two phrases and no less than half of the words covered by phrases.
        var repeatedPhraseCoverage = matchedPhraseSpans >= 2 &&
            matchedPhraseTokens / (double)sourceTokenCount >= 0.50;

        // Fit by either of the two paths: a repeated phrase with half, or coverage from 85 per cent.
        return repeatedPhraseCoverage || coverage >= 0.85;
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

// ── QualityVerifierUnit ────────────────────────────────────────────────────────

// QualityVerifierUnit checks whether a candidate translation satisfies learned concept requirements.
// Training: extracts concept-to-required-word rules from FAIL examples (chosen output).
// Inference: checks candidate text for required words given the source's semantic concepts.
// UnitId: "quality-verifier"
public sealed class QualityVerifierUnit : ITranslationUnitTrainer
{
    // UnitId is the routing key.
    public string UnitId => "quality-verifier";

    // _conceptRules maps (source_concept, context_concept) → required word in the target.
    // A rule "THREAD_REF in LAUNCH_OP context → 'thread'" means any candidate that lacks
    // the word "thread" when the source contains THREAD_REF + LAUNCH_OP is marked as failing.
    private readonly Dictionary<(SemanticConcept Src, SemanticConcept Ctx), string> _conceptRules = new();
    private readonly Dictionary<string, List<string>> _requiredTermsBySignature
        = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _requiredTermsBySourceMarker
        = new(StringComparer.OrdinalIgnoreCase);

    // Verify checks the candidate translation against the source's semantic token sequence.
    public VerificationResult Verify(string candidateText, SemanticTokenSequence sourceTokens)
    {
        var issues = new List<string>();

        // The requirement is looked up by the CANONICAL parse key — exactly the one under which training
        // itself wrote it. Formerly the write key carried a provenance segment, while the read key did not,
        // therefore the requirement was never found and a bad translation passed the check.
        var runtimeKey = TranslationSemanticKey.Canonicalize(sourceTokens.Signature);
        if (_requiredTermsBySignature.TryGetValue(runtimeKey, out var requiredTerms))
            foreach (var required in requiredTerms)
                // The learned term must be present as whole words. The previous bare substring
                // test let the candidate "already" stand in for the required word "ready", so a
                // wrong translation was reported as passing verification.
                if (!ContainsRequiredTermAsWholeWords(candidateText, required))
                    // The claim names the same canonical key by which the lookup went.
                    issues.Add($"expected '{required}' for signature {runtimeKey}");

        var sourceMarker = ExtractSourceMarker(sourceTokens);
        if (!string.IsNullOrWhiteSpace(sourceMarker) &&
            _requiredTermsBySourceMarker.TryGetValue(sourceMarker, out var markerRequiredTerms))
        {
            // Every allowed word is looked for as a WHOLE word by the same ready comparison by which
            // the requirement under the canonical parse key is checked above. The former substring
            // check accepted "uncalmly" as proof of the learned word "calmly", and
            // a wrong translation passed the quality check. The meaning of the list has not changed: it is the same
            // "any one of the allowed words is enough", only the way of comparing
            // a single word has been replaced in it.
            var hasAnyAcceptableMarker = markerRequiredTerms.Any(required =>
                ContainsRequiredTermAsWholeWords(candidateText, required));
            if (!hasAnyAcceptableMarker)
                issues.Add($"expected one of '{string.Join("|", markerRequiredTerms.Distinct(StringComparer.OrdinalIgnoreCase))}' for source marker {sourceMarker}");
        }

        // Check each learned concept rule against the candidate text.
        foreach (var ((src, ctx), required) in _conceptRules)
        {
            // If the source contains a token with this concept...
            if (!sourceTokens.Tokens.Any(t => t.Concept == src)) continue;

            // ...and the SECOND concept of the pair must stand in the source tokens as well. Formerly it was not
            // checked at all: a learned pair worked as a single source concept and demanded
            // the word in any context, although its own condition had not been fulfilled.
            if (!sourceTokens.Tokens.Any(t => t.Concept == ctx)) continue;

            // ...and the candidate text does NOT carry the required target word as WHOLE words.
            // The required word is asked by the ready whole-word comparison — the same one by which
            // the two other branches of this check ask for it. The former substring accepted the letters
            // of the required word inside a longer word: "the methodology" passed for proof of
            // the learned word "method", and a wrong translation passed the quality check.
            if (!ContainsRequiredTermAsWholeWords(candidateText, required))
                // Record the issue with a structured format parseable by future training.
                issues.Add($"expected '{required}' for concept {src} in context {ctx}");
        }

        // Score = 1.0 minus 0.15 per issue; minimum 0.0.
        var score = Math.Max(0.0, 1.0 - issues.Count * 0.15);
        return new VerificationResult(
            Score: score,
            Issues: issues,
            Pass: issues.Count == 0,
            CorrectionHint: issues.Count > 0
                ? $"Review: {string.Join("; ", issues)}"
                : null);
    }

    // TrainOnExample reads a FAIL verification example and extracts concept-to-word rules.
    public void TrainOnExample(TranslationLearningExample example)
    {
        if (example.HeldOut) return;

        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var input  = JsonSerializer.Deserialize<VerifierInput>(example.InputJson, opts);
        var chosen = JsonSerializer.Deserialize<VerifierOutput>(example.ChosenOutputJson, opts);
        if (input is null || chosen is null) return;

        // The write key of the requirements — the CANONICAL lesson key, computed once per row.
        // This is the same value by which the reading above goes, therefore the write address and the lookup address
        // can no longer diverge.
        var lessonKey = TranslationSemanticKey.Canonicalize(example.SemanticSignature);

        // FAIL examples carry explicit issues that name the concept and required word.
        if (!chosen.Pass && chosen.Issues is not null)
            foreach (var issue in chosen.Issues)
                if (TryParseIssue(issue, out var src, out var ctx, out var req))
                {
                    if (!_requiredTermsBySignature.TryGetValue(lessonKey, out var requiredTerms))
                    {
                        requiredTerms = [];
                        _requiredTermsBySignature[lessonKey] = requiredTerms;
                    }

                    requiredTerms.Add(req);

                    if (ctx != SemanticConcept.UNKNOWN && src != SemanticConcept.CODE_IDENTIFIER)
                        _conceptRules[(src, ctx)] = req;
                }
                else if (TryParseRequiredTerm(issue, out req))
                {
                    var qualityMarkerIssue = issue.Contains("translated quality marker", StringComparison.OrdinalIgnoreCase);
                    // The presence of a known semantic concept is checked by the canonical key:
                    // a provenance segment is not a concept and takes no part in this decision.
                    if (!qualityMarkerIssue && SignatureHasSpecificConcept(lessonKey))
                    {
                        if (!_requiredTermsBySignature.TryGetValue(lessonKey, out var requiredTerms))
                        {
                            requiredTerms = [];
                            _requiredTermsBySignature[lessonKey] = requiredTerms;
                        }

                        requiredTerms.Add(req);
                    }

                    var marker = ExtractSourceMarker(input.SourceText);
                    if (!string.IsNullOrWhiteSpace(marker))
                    {
                        if (!_requiredTermsBySourceMarker.TryGetValue(marker, out var markerRequiredTerms))
                        {
                            markerRequiredTerms = [];
                            _requiredTermsBySourceMarker[marker] = markerRequiredTerms;
                        }

                        markerRequiredTerms.Add(req);
                    }
                }
    }

    // MeasureAccuracy evaluates held-out verifier examples and returns the fraction
    // where the produced Pass/Fail verdict matches the expected verdict.
    public double MeasureAccuracy(IReadOnlyList<TranslationLearningExample> heldOut)
    {
        var relevant = heldOut.Where(e => e.HeldOut && e.UnitId == UnitId).ToList();
        if (relevant.Count == 0) return 0.0;

        var opts = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var tokenizer = new TranslationSemanticTokenizer();
        var correct = 0;
        foreach (var ex in relevant)
        {
            var input    = JsonSerializer.Deserialize<VerifierInput>(ex.InputJson, opts);
            var expected = JsonSerializer.Deserialize<VerifierOutput>(ex.ChosenOutputJson, opts);
            if (input is null || expected is null) continue;

            // Re-tokenize the source and run Verify against the candidate.
            var seq    = tokenizer.Tokenize(input.SourceText, "ru");
            var result = Verify(input.CandidateText, seq);
            if (result.Pass == expected.Pass) correct++;
        }

        return (double)correct / relevant.Count;
    }

    // ExportCheckpoint builds a QualityVerifierUnitCheckpoint from all current trained rules.
    // All three dictionaries are exported in deterministic sorted order.
    internal QualityVerifierUnitCheckpoint ExportCheckpoint()
    {
        // Export _conceptRules: key is a (Src, Ctx) concept tuple; sorted by concept name strings.
        var conceptRules = _conceptRules
            .OrderBy(kv => kv.Key.Src.ToString(), StringComparer.Ordinal)
            .ThenBy(kv => kv.Key.Ctx.ToString(), StringComparer.Ordinal)
            .Select(kv => new QualityVerifierConceptRuleCheckpoint(kv.Key.Src, kv.Key.Ctx, kv.Value))
            .ToList();
        // Export _requiredTermsBySignature: one entry per structural signature with its term list.
        var requiredBySignature = _requiredTermsBySignature
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new QualityVerifierStringListCheckpoint(kv.Key, kv.Value.ToList()))
            .ToList();
        // Export _requiredTermsBySourceMarker: one entry per source marker with its term list.
        var requiredByMarker = _requiredTermsBySourceMarker
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv => new QualityVerifierStringListCheckpoint(kv.Key, kv.Value.ToList()))
            .ToList();
        // Wrap all three rule sets in the unit checkpoint record.
        return new QualityVerifierUnitCheckpoint(conceptRules, requiredBySignature, requiredByMarker);
    }

    // ImportCheckpoint clears all three rule dictionaries and restores them from the checkpoint.
    // Lists are restored exactly; no deduplication is applied because training pairs are authoritative.
    internal void ImportCheckpoint(QualityVerifierUnitCheckpoint checkpoint)
    {
        // Clear all three rule dictionaries before restoring to avoid stale rules.
        _conceptRules.Clear();
        _requiredTermsBySignature.Clear();
        _requiredTermsBySourceMarker.Clear();
        // Restore concept-pair rules by rebuilding (Src, Ctx) tuple keys.
        foreach (var rule in checkpoint.ConceptRules)
            _conceptRules[(rule.SourceConcept, rule.ContextConcept)] = rule.Required;
        // The requirements under a key are restored under the CANONICAL key: this is the migration of the old
        // stored memory of the verifier to the shape of key by which the lookup goes. The requirement
        // lists of two rows that converged on one key are merged, rather than overwriting one another:
        // a requirement is an additional condition, and one of them must not be lost.
        foreach (var entry in checkpoint.RequiredTermsBySignature)
        {
            // A key of the former shape is brought to the canonical shape once per row.
            var restoredKey = TranslationSemanticKey.Canonicalize(entry.Key);
            // If a list already exists under this key, the new requirements are appended to its end.
            if (_requiredTermsBySignature.TryGetValue(restoredKey, out var existingTerms))
                existingTerms.AddRange(entry.Values);
            else
                _requiredTermsBySignature[restoredKey] = entry.Values.ToList();
        }
        // Restore per-source-marker required-term lists.
        foreach (var entry in checkpoint.RequiredTermsBySourceMarker)
            _requiredTermsBySourceMarker[entry.Key] = entry.Values.ToList();
    }

    // ContainsRequiredTermAsWholeWords answers whether the candidate translation carries the
    // learned required term as a run of whole words instead of as a bare substring.
    // A substring test cannot tell "ready" from "already", "unready", or "readyState", so it
    // reported a wrong candidate as satisfying the learned requirement. It also accepted an
    // empty required term, because an empty substring is contained in every string. Both sides
    // are cut into maximal runs of letters and digits, which also makes the underscore a word
    // boundary, and the required run has to appear as adjacent whole words.
    //
    // THREE branches of the check above ask for this comparison: the branch of the requirement under the canonical parse
    // key; the branch of the source translated-quality marker, where a learned list of allowed words
    // counts as fulfilled when any one of them is present; and the branch of the concept rule
    // (`_conceptRules`). The move of the marker branch was done as a separate factor of the fix: the substring
    // accepted "uncalmly" instead of the learned "calmly". The concept-rule branch was moved last,
    // by its own assigned move: there the substring accepted "the methodology" instead of the learned
    // "method". No substring comparison of the required word is left in this file any more.
    private static bool ContainsRequiredTermAsWholeWords(string candidateText, string required)
    {
        // Cut the learned requirement into the whole words it is actually made of.
        var requiredWords = SplitIntoWholeWords(required);
        // An empty requirement carries no evidence, so it can never be reported as satisfied.
        if (requiredWords.Count == 0) return false;

        // Cut the candidate translation into whole words by the same rule.
        var candidateWords = SplitIntoWholeWords(candidateText);
        // A candidate with fewer words than the requirement cannot contain the whole run.
        if (candidateWords.Count < requiredWords.Count) return false;

        // Slide the required run across the candidate words looking for an adjacent match.
        for (var start = 0; start + requiredWords.Count <= candidateWords.Count; start++)
        {
            // Treat this offset as matching until one word position disagrees.
            var matches = true;
            // Compare every required word against the candidate word at the same offset.
            for (var offset = 0; offset < requiredWords.Count; offset++)
                // Letter case is ignored so an upper-case "READY" still satisfies "ready".
                if (!string.Equals(
                        candidateWords[start + offset],
                        requiredWords[offset],
                        StringComparison.OrdinalIgnoreCase))
                {
                    // This offset is not a match: stop comparing it and try the next one.
                    matches = false;
                    break;
                }

            // An offset where every required word lined up proves the requirement is present.
            if (matches) return true;
        }

        // No offset carried the whole required run, so the requirement is not satisfied.
        return false;
    }

    // SplitIntoWholeWords cuts a string into maximal runs of letters and digits, so every other
    // character — space, punctuation, or underscore — ends the word that was being read.
    private static List<string> SplitIntoWholeWords(string value)
    {
        // Collect the finished words of this string in their original order.
        var words = new List<string>();
        // Accumulate the letters and digits of the word currently being read.
        var current = new System.Text.StringBuilder();
        // Walk the string one character at a time so word boundaries are found exactly.
        foreach (var ch in value ?? string.Empty)
        {
            // A letter or digit belongs to the word being accumulated.
            if (char.IsLetterOrDigit(ch)) { current.Append(ch); continue; }

            // Any other character closes the current word when one was being accumulated.
            if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }

        // A string that ends inside a word still has that final word to add.
        if (current.Length > 0) words.Add(current.ToString());
        // Return the whole-word sequence so adjacency can be compared position by position.
        return words;
    }

    // TryParseIssue parses "expected '{word}' for concept {src} in context {ctx}".
    //
    // The roles are read BY THE TEXT of the claim: the source — the concept name right after the anchor word
    // "concept", the context — the name right after the anchor word "context". Formerly an enumeration over
    // `Enum.GetNames<SemanticConcept>()` went here, that is, the order of the DECLARATION of the enumeration: the first
    // name met in the remainder became the source, the second — the context. Therefore a claim in
    // which the concepts stand in the order reverse to the declaration was remembered with REVERSED roles, and
    // the learned rule demanded the word not in the context in which it had been taught.
    //
    // The same enumeration also pulled concept names out of the claim under the canonical key
    // ("expected '…' for signature SVO|VALIDATE_CHECK|DATA_ENTITY|…"): the names standing inside the key
    // itself became the roles, and a concept rule arose with no lesson about concepts at all. Binding
    // to the anchor words stops that: such a claim stops looking like a claim about concepts
    // and goes to the former fallback parse of the required word, which has not changed.
    //
    // The requirement itself is pulled out BY THE FRAME of this claim, rather than by a split on the apostrophe. Formerly
    // only a split on the apostrophe with the taking of the second piece stood here, and an apostrophe INSIDE the
    // requirement itself — the possessive form "brother's" — worked for the split as the same separator as
    // the quotes of the claim writer. The second piece came out as the stump "brother", and the third — the remainder
    // "s", in which there are no role anchor words at all any more; therefore such a claim not only lost
    // the end of the requirement, but also stopped being a claim about concepts and went into a foreign branch of the parse
    // of the required word. The lesson recorded a requirement that nobody had named to the verifier.
    private static bool TryParseIssue(
        string issue,
        out SemanticConcept src,
        out SemanticConcept ctx,
        out string required)
    {
        src = SemanticConcept.UNKNOWN;
        ctx = SemanticConcept.UNKNOWN;
        required = string.Empty;

        // The start of the frame with which the claim writer opens the named requirement.
        const string conceptPrefix = "expected '";
        // The end of the requirement frame: right after it the claim moves on to naming the roles.
        const string conceptTermSuffix = "' for ";
        // The source anchor word. It is exactly this word that tells a claim about concepts and circumstances apart from
        // all the other shapes, therefore it enters the frame comparison whole.
        const string conceptRoleAnchor = "concept ";
        // The full end of the frame — the end of the requirement together with the role anchor word. A claim under
        // the canonical parse key ("' for signature …") does not have this frame and does not get into
        // this branch: it is parsed by the former split branch, just as before the fix.
        const string conceptSuffix = conceptTermSuffix + conceptRoleAnchor;

        // The length is compared FIRST, even before the frame itself is compared: a claim shorter than the sum of the lengths of the two
        // halves of the frame cannot carry a trainable requirement. Separately about the boundary of this protection: in
        // THIS shape of claim the end of the frame stands in the MIDDLE of the string, therefore what protects against the two
        // halves of the frame meeting on one and the same quote is not the length, but the comparison of the PLACE of the frame end
        // below. The length comparison here is a cheap precondition; its separate breakage is exactly what showed that.
        if (issue.Length >= conceptPrefix.Length + conceptSuffix.Length &&
            // The start of the frame must stand at the very start of the claim.
            issue.StartsWith(conceptPrefix, StringComparison.Ordinal))
        {
            // The end of the frame is matched character by character and without case folding: this claim
            // is built by the verifier itself, its characters and case are known exactly. The first end of the frame
            // that is found is the one that ends the requirement, however many apostrophes stand inside the requirement.
            var suffixAt = issue.IndexOf(conceptSuffix, StringComparison.Ordinal);

            // The end of the frame must stand AFTER its start, rather than on the same closing quote. Otherwise
            // the two halves of the frame meet on one quote, there is no requirement between them at all, while
            // taking this requirement as a substring would get a negative length and would crash. This same
            // condition also cuts off the case "there is no frame end in the claim at all": then what we have in front of us is not
            // a claim about concepts and circumstances, and the former branch is the one obliged to parse it.
            if (suffixAt >= conceptPrefix.Length)
            {
                // The requirement is EVERYTHING that stands between the start of the frame and its end. It goes outwards as
                // it is: neither the case nor the characters inside it are brought to a common shape.
                var framedTerm = issue.Substring(
                    conceptPrefix.Length,
                    suffixAt - conceptPrefix.Length);

                // An empty or whitespace place inside the frame carries no requirement, therefore such a
                // claim goes by the former split branch and receives the former answer there.
                if (!string.IsNullOrWhiteSpace(framedTerm))
                {
                    // The whole requirement comes outwards: an inner apostrophe no longer cuts it short.
                    required = framedTerm;

                    // The remainder is taken FROM the role anchor word, rather than after it: the roles are read by
                    // the former anchor-word parse, and it needs the anchor "concept" whole.
                    var framedRestWords = issue
                        .Substring(suffixAt + conceptTermSuffix.Length)
                        .Split(
                            (char[]?)null,
                            StringSplitOptions.RemoveEmptyEntries);

                    // The source — the word right after its own anchor "concept", as before.
                    src = ConceptNamedAfterAnchor(framedRestWords, "concept");
                    // The context — the word right after its own anchor "context", and it is read separately.
                    ctx = ConceptNamedAfterAnchor(framedRestWords, "context");

                    // The condition of the answer has not changed: the source is named and the requirement is non-empty.
                    return src != SemanticConcept.UNKNOWN && !string.IsNullOrEmpty(required);
                }
            }
        }

        // The former branch of the split on the apostrophe. It has not changed: all the other shapes of claims,
        // including the claim under the canonical parse key, are parsed exactly as before
        // this fix.
        // Split on single-quote to extract the required word.
        var parts = issue.Split('\'');
        if (parts.Length < 3) return false;
        required = parts[1];

        // The remainder of the claim is cut into words: the roles stand in it as separate words, therefore both
        // the anchor and the named concept are compared as a whole word, rather than by a substring search.
        var restWords = parts[2].Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries);

        // The source — the word right after its own anchor "concept"; nothing else defines it.
        src = ConceptNamedAfterAnchor(restWords, "concept");
        // The context — the word right after its own anchor "context", and it is read separately.
        ctx = ConceptNamedAfterAnchor(restWords, "context");

        return src != SemanticConcept.UNKNOWN && !string.IsNullOrEmpty(required);
    }

    // ConceptNamedAfterAnchor returns the concept NAMED right after the anchor word, and the concept
    // "unknown" when there is no anchor in the claim, when nothing stands after it or when what stands there is not a concept
    // name. The anchor is compared as a whole word, therefore "concept" is not found inside
    // "context", while the declaration order of the enumeration has no influence whatsoever on the result.
    private static SemanticConcept ConceptNamedAfterAnchor(string[] words, string anchor)
    {
        // The last word cannot be an anchor: a concept named after it does not exist.
        for (var i = 0; i + 1 < words.Length; i++)
        {
            // The anchor is looked for by whole-word equality, and the case does not matter in doing so.
            if (!string.Equals(words[i], anchor, StringComparison.OrdinalIgnoreCase)) continue;

            // The word right after the anchor is exactly the named role: it is parsed as the NAME of a concept.
            if (!Enum.TryParse<SemanticConcept>(words[i + 1], ignoreCase: true, out var named))
                return SemanticConcept.UNKNOWN;

            // Only a DECLARED concept, named by its own name, comes outwards. Two parses by number are
            // enough here so that a role appears silently, and each is closed by its own condition.
            // "3" parses into the declared concept of a method, but its name is not equal to the text "3", —
            // hence the name comparison. "99" parses into a NOT declared value, and bringing such
            // a value to text gives the same "99", that is, the name comparison on it succeeds, — hence
            // the declaredness check. A non-existent concept in the trained state does not change the
            // decision (a token cannot carry it), but it litters the state and the export, while it leads the claim
            // into the main branch instead of the fallback.
            return Enum.IsDefined(named)
                && string.Equals(named.ToString(), words[i + 1], StringComparison.OrdinalIgnoreCase)
                ? named
                : SemanticConcept.UNKNOWN;
        }

        // There is no anchor in the claim — the role is not named.
        return SemanticConcept.UNKNOWN;
    }

    // TryParseRequiredTerm parses "expected '{term}' for translated quality marker".
    //
    // The requirement is pulled out BY THE FRAME of the training-note writer, rather than by a split on the apostrophe.
    // Formerly only a split on the apostrophe with the taking of the second piece stood here, and an apostrophe INSIDE
    // the requirement itself — the possessive form "brother's" — worked for the split as the same
    // separator as the quotes of the writer: the second piece came out as the stump "brother". The verifier
    // was trained not on the requirement that had been named to it, and the cut was one-sided: there are MORE texts
    // containing "brother" than texts containing "brother's", therefore a cut requirement
    // silently let a wrong translation through.
    //
    // The frame is matched character by character and without case folding: this claim is built by the
    // training-note writer itself, its case and characters are known exactly. The requirement itself goes
    // outwards as it is — neither the case nor the characters inside it are brought to a common shape. Any other
    // claim, including a claim about concepts and circumstances and a claim about the canonical
    // parse key, is parsed by the former split branch, which has not changed.
    private static bool TryParseRequiredTerm(string issue, out string required)
    {
        required = string.Empty;

        // The start of the frame with which the training-note writer opens the trainable requirement.
        const string markerPrefix = "expected '";
        // The end of the frame: the same character separates the requirement from the name of the translated-quality mark.
        const string markerSuffix = "' for translated quality marker";

        // The length is compared FIRST and separately from the frame itself: without that the start and the end of the frame can
        // meet on one and the same quote. The claim "expected ' for translated quality marker"
        // begins with the start of the frame and ends with its end, there is no requirement inside it at all, while
        // taking this requirement as a substring would get a negative length and would crash.
        if (issue.Length >= markerPrefix.Length + markerSuffix.Length &&
            // The start of the frame must stand at the very start of the claim.
            issue.StartsWith(markerPrefix, StringComparison.Ordinal) &&
            // The end of the frame must stand at the very end: only it shows where the requirement ended.
            issue.EndsWith(markerSuffix, StringComparison.Ordinal))
        {
            // The requirement is EVERYTHING that stands between the start and the end of the frame, however many apostrophes
            // stand inside it.
            var framedTerm = issue.Substring(
                markerPrefix.Length,
                issue.Length - markerPrefix.Length - markerSuffix.Length);

            // An empty or whitespace place inside the frame carries no requirement, therefore such a
            // claim goes by the former split branch and receives the former refusal there.
            if (!string.IsNullOrWhiteSpace(framedTerm))
            {
                // The whole requirement comes outwards: an inner apostrophe no longer cuts it short.
                required = framedTerm;
                return true;
            }
        }

        // The former branch of the split on the apostrophe. It has not changed: all the other shapes of claims
        // are parsed exactly as before this fix.
        var parts = issue.Split('\'');
        // Fewer than three pieces — there is no closing quote, and the claim names no requirement.
        if (parts.Length < 3) return false;

        // The requirement is taken as the second piece, as before.
        required = parts[1];
        // An empty or whitespace requirement is not proof and does not come outwards.
        return !string.IsNullOrWhiteSpace(required);
    }

    private static bool SignatureHasSpecificConcept(string signature)
        => (signature ?? string.Empty).Split('|')
            .Skip(1)
            .Any(component => Enum.GetNames<SemanticConcept>()
                .Any(name => string.Equals(component, name, StringComparison.Ordinal)));

    private static string ExtractSourceMarker(string sourceText)
        => ExtractSourceMarker(new TranslationSemanticTokenizer().Tokenize(sourceText, "ru"));

    private static string ExtractSourceMarker(SemanticTokenSequence sourceTokens)
    {
        var token = sourceTokens.Tokens.FirstOrDefault(t => t.Pos == TranslationPos.ADV)
            ?? sourceTokens.Tokens.FirstOrDefault(t =>
                t.Pos is not TranslationPos.PREP
                    and not TranslationPos.PRON
                    and not TranslationPos.CODE_IDENTIFIER
                    and not TranslationPos.VERB &&
                t.Concept == SemanticConcept.UNKNOWN &&
                (sourceTokens.RuleTags.Count == 0 || LooksLikeMannerMarker(t.Word) || LooksLikeMannerMarker(t.Lemma)));

        return NormalizeMarker(token?.Lemma ?? token?.Word ?? string.Empty);
    }

    private static string NormalizeMarker(string value)
        => string.Concat((value ?? string.Empty)
            .Trim()
            .Trim('\'', '"', '`', '.', ',', '!', '?', ';', ':', '«', '»', '“', '”', '(', ')', '[', ']')
            .ToLowerInvariant()
            .Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '$'));

    private static bool LooksLikeMannerMarker(string value)
    {
        var marker = NormalizeMarker(value);
        return marker.Length > 2 &&
            (marker.EndsWith("Ð¾", StringComparison.Ordinal) ||
             marker.EndsWith("Ð½Ð¾", StringComparison.Ordinal) ||
             marker.EndsWith("ÐºÐ¾", StringComparison.Ordinal) ||
             marker.EndsWith("Ð»Ð¾", StringComparison.Ordinal) ||
             marker.EndsWith("ÃÂ¾", StringComparison.Ordinal) ||
             marker.EndsWith("ÃÂ½ÃÂ¾", StringComparison.Ordinal) ||
             marker.EndsWith("ly", StringComparison.OrdinalIgnoreCase));
    }
}

// TranslationNeighbourSearchAttempt answers the question "was there an attempt at a neighbour search".
// The flag is NOT binary, and that is the main thing about it. Formerly "the search was never reached" and "the search happened, but not one
// neighbour passed admission" gave one and the same thing outwards, and it is exactly out of that binariness that the
// guess was born: the owner of the experiment began to infer the visiting of the search from the final name of the answer branch.
// Therefore there are three states, and "unknown" is an expressible state rather than an absence of value.
public enum TranslationNeighbourSearchAttempt
{
    // UNKNOWN — nothing has been reported about the search attempt. This is the default value deliberately:
    // an unfilled receipt must read as "unknown", and never as "no".
    UNKNOWN = 0,

    // NOT_ATTEMPTED — the neighbour search was not started, and it is known why; the reason lies beside it.
    NOT_ATTEMPTED = 1,

    // ATTEMPTED — the neighbour search really was started, regardless of its outcome.
    ATTEMPTED = 2
}

// TranslationSelectedLessonIdentityKind answers the question "what the identity of the selected
// lesson in this receipt is". The flag is NOT binary for the same reason for which the search-attempt
// flag above is not binary: formerly "the real lesson id" and "the record address derived from the row's own source
// text" went outwards through one and the same field, and the reader could not tell them apart. The record address
// does not prove the uniqueness of a lesson — two different lessons with one and the same source text give one and
// the same address — therefore it must not be passed off as a lesson id.
//
// The third state "unknown" — an expressible state rather than an absence of value: an unfilled
// receipt must read as "unknown", and never as "the real lesson id".
public enum TranslationSelectedLessonIdentityKind
{
    // UNKNOWN — nothing has been reported about the identity of the selected lesson. The default value is deliberate:
    // this is how both a receipt that nobody filled in and the case where no neighbour was selected at all are read.
    UNKNOWN = 0,

    // RECORD_ADDRESS_ONLY — the selected row has NO real lesson id, only the record address is
    // available. This is how a row from the former stored memory, which had no identity field, is read.
    // Two lessons with one and the same source text CANNOT be told apart by this value, and the receipt
    // says so directly, instead of silently calling the address a lesson id.
    RECORD_ADDRESS_ONLY = 1,

    // LESSON_ID — the selected row has its own lesson identity, and it lies in the receipt.
    // This is the real lesson id: it came from the training example itself and is not derived from the text.
    LESSON_ID = 2
}

// TranslationNeighbourSearchReceipt — the receipt about the real work of the nearest-neighbour search.
// It is produced by the executor itself at the moment of the work; it is not inferred from the finished answer.
// The receipt only observes: no branch of the cascade is chosen by it, no value of the
// answer depends on it. This is an internal detail of the trainable unit, rather than a new mechanism.
public sealed record TranslationNeighbourSearchReceipt(
    // SearchAttempted — the three-valued flag of the search attempt: unknown, no, yes.
    TranslationNeighbourSearchAttempt SearchAttempted,
    // CandidateCount — how many candidates the memory returned to the executor.
    // Empty means "not measured" and never means zero: a measured zero is written as a zero.
    int? CandidateCount,
    // EligibleCount — how many candidates passed admission among those INSPECTED by the executor.
    // The search stops at the first admitted neighbour, therefore after a successful selection this number
    // means "no less than one", rather than the full number of fit rows in the memory. When nobody
    // is selected, the loop inspects the whole list, and the zero here is a real measured zero.
    // Empty means "not measured".
    int? EligibleCount,
    // SelectedRecordAddress — the address of the SELECTED memory ROW, derived from its own
    // stored source by the product normaliser at the moment of selection.
    //
    // This is NOT a lesson id, and it does not prove the uniqueness of a lesson: two different lessons with one and the same
    // source text will give one and the same address. The field is left exactly as it was, and
    // it stays useful for a human: by it one can see which row exactly answered. The real lesson
    // id lies separately, in the two fields at the tail of this receipt, and one must not be substituted for the other.
    //
    // Empty means "no neighbour was selected".
    string? SelectedRecordAddress,
    // FinalSource — the final source of the answer, that is, the identity of the branch that assembled the answer.
    // There is only one direction of inference here: from the finished answer to this field. The reverse inference —
    // determining the search attempt by this field — is forbidden, and it is exactly what the former guess was.
    string? FinalSource,
    // AbstentionReason — the reason for abstention: why no neighbour was selected or the search was not started.
    // Empty means that there was no abstention, that is, a lawful neighbour was selected.
    string? AbstentionReason,
    // SelectedLessonId — the REAL LESSON ID of the selected row, that is, the identity of the selected
    // lesson that the card itself requires. It comes from the training example itself and is not derived from the text of the
    // source, the signature or the target, therefore two different lessons with one and the same source
    // are DISTINGUISHABLE by this field.
    //
    // Empty means "there is no real lesson id here", and what exactly caused that is told by the field
    // below: either no neighbour was selected at all or the selected row has no identity. The empty value by
    // itself does not pretend to be an answer.
    string? SelectedLessonId = null,
    // SelectedLessonIdentity — the three-valued kind of identity of the selected lesson: unknown, the record
    // address only, the real lesson id. It is exactly the honest explanation that formerly did not
    // exist: the reader sees not only the value, but also what that value is.
    //
    // The two fields are added LAST and with default values: the former constructions of this receipt
    // by position, including the check of the invariant "unknown is not equal to no", stay unchanged.
    TranslationSelectedLessonIdentityKind SelectedLessonIdentity
        = TranslationSelectedLessonIdentityKind.UNKNOWN)
{
    // AbstentionEarlyExactAnswer — before the search the exact memory on the "topic and source" pair answered.
    public const string AbstentionEarlyExactAnswer = "EARLY_EXACT_SOURCE_ANSWER";

    // AbstentionEarlyPhraseAnswer — before the search the composition from learned phrases answered.
    public const string AbstentionEarlyPhraseAnswer = "EARLY_PHRASE_MAP_ANSWER";

    // AbstentionEarlyWordAnswer — before the search the composition from learned words answered.
    public const string AbstentionEarlyWordAnswer = "EARLY_WORD_MAP_ANSWER";

    // AbstentionDirectionHasNoOrdinarySearch — there are no known semantic concepts in the parse, while for
    // this direction an ordinary search with the source similarity threshold is not provided at all.
    public const string AbstentionDirectionHasNoOrdinarySearch =
        "DIRECTION_HAS_NO_ORDINARY_SOURCE_FLOOR_SEARCH";

    // AbstentionNoEligibleNeighbour — the search took place, but not a single neighbour passed admission.
    public const string AbstentionNoEligibleNeighbour = "NO_ELIGIBLE_NEIGHBOUR";
}

// TranslationNeighbourSearchObservation — what the neighbour search reports about its own work to the calling
// cascade. This is an internal handover of an observation between two methods of one unit, not a contract.
internal readonly record struct TranslationNeighbourSearchObservation(
    // CandidateCount — the number of candidates that the memory returned to this call.
    int CandidateCount,
    // EligibleCount — the number of admitted candidates among those inspected.
    int EligibleCount,
    // SelectedRecordAddress — the address of the selected row, or empty when nobody is selected.
    string? SelectedRecordAddress,
    // SelectedLessonId — the real lesson id of the selected row, or empty when there is none.
    // The default value leaves the former constructions of the observation unchanged.
    string? SelectedLessonId = null,
    // SelectedLessonIdentity — the kind of this identity, produced HERE, at the place of selection, where
    // the row itself is visible. It is not recomputed in the cascade: otherwise one and the same decision would be
    // taken in two places and over time they could diverge.
    TranslationSelectedLessonIdentityKind SelectedLessonIdentity
        = TranslationSelectedLessonIdentityKind.UNKNOWN);

// TranslationCandidate is the output of ExecutorUnit: a translated text with confidence.
public sealed record TranslationCandidate(
    // Text is the assembled translation.
    string Text,
    // Confidence is the executor's estimated quality score [0.0–1.0].
    double Confidence,
    // AdapterId identifies which path produced this candidate.
    string AdapterId)
{
    // SearchReceipt — the receipt about the work of the neighbour search, attached to the answer.
    // It is added as an optional property BESIDE the positional fields, rather than as a new positional
    // parameter: all the former constructions of the record by position stay unchanged. Empty means
    // that nobody produced the receipt, and that reads as "unknown", rather than as "there was no search".
    public TranslationNeighbourSearchReceipt? SearchReceipt { get; init; }
}
