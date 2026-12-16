// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace TranslationDomain;

using System.Text.RegularExpressions;

// This file defines all per-unit contracts for the structured translation training pipeline.
// Governed by: PARALLEL-DOMAIN-TRAINING-ROADMAP-v1.md Direction 1, decisions A-LM-02, A-LM-04.
// Architecture:
//   TranslationMachine
//     └── TrainStructuredBatchAsync(TranslationLearningBatch)
//           └── routes by UnitId to ITranslationUnitTrainer
//   TranslationRoutingFlow (inference)
//     ├── SemanticTokenizerUnit
//     ├── StructureKnnRetrieverUnit (via TranslationKnnStore)
//     ├── ExecutorUnit<direction>
//     └── QualityVerifierUnit

// SentencePattern names the eight sentence structure patterns from E25 experiment
// (POS bi-gram K-NN classification). Determines word-order rewriting in ExecutorUnit.
public enum SentencePattern
{
    // SVO: subject-verb-object — neutral Russian ("Ya dobavlyayu proverku") and default English.
    SVO,
    // SOV: subject-object-verb — Russian topicalization ("Ya proverku dobavlyayu").
    SOV,
    // VSO: verb-subject-object — Hebrew action sentences.
    VSO,
    // IMPERATIVE_V: verb+object only, no explicit subject — the dominant form for technical prompts.
    IMPERATIVE_V,
    // IMPERATIVE_VS: verb+subject+object — Hebrew emphatic imperative.
    IMPERATIVE_VS,
    // SVO_INF: starts with infinitive verb, followed by object — Russian goal statements ("zapustit' potok").
    SVO_INF,
    // UNKNOWN: could not classify with available POS tags.
    UNKNOWN
}

// TranslationPos are the coarse POS (Part-Of-Speech) tags used by the semantic tokenizer.
// Derived from E25/E26 experiments — deliberately coarse to keep the vocabulary small.
public enum TranslationPos
{
    VERB,
    NOUN,
    NOUN_GEN,       // Russian genitive noun: "обработки" (of processing), "данных" (of data)
    PREP,
    PRON,
    ADJ,
    ADV,
    TECH_TERM,      // language-independent keyword: null, true, false, 404
    CODE_IDENTIFIER // PascalCase or camelCase identifier: ValidateToken, IService
}

// SemanticConcept names the domain concept carried by a token.
// These are the building blocks of the structural signature used for KNN (K-Nearest Neighbour) retrieval.
public enum SemanticConcept
{
    ADD_OP,
    VALIDATE_CHECK,
    NULL_LITERAL,
    METHOD_REF,
    CODE_IDENTIFIER,
    LOG_OP,
    WRITE_OP,
    THREAD_REF,
    FLOW_REF,
    STREAM_REF,
    ERROR_EXCEPTION,
    PROCESSING_OF,
    DATA_ENTITY,
    LAUNCH_OP,
    RETURN_OP,
    HANDLE_OP,
    UNKNOWN
}

// SemanticToken is one tokenized word with its full structural metadata.
public sealed record SemanticToken(
    // Word is the original word from the source text.
    string Word,
    // Lemma is the normalised base form used for concept lookup and E26 disambiguation.
    string Lemma,
    // Pos is the coarse part-of-speech tag.
    TranslationPos Pos,
    // Role is the syntactic role in the sentence: IMPERATIVE, DIRECT_OBJ, CODE_NAME, etc.
    string Role,
    // Concept is the semantic domain concept — UNKNOWN when not recognisable.
    SemanticConcept Concept);

// SemanticTokenSequence is the full structural analysis of one source sentence.
// Signature is used as the KNN lookup key: "IMPERATIVE_V|ADD_OP|VALIDATE_CHECK|NULL_LITERAL|METHOD_REF".
public sealed record SemanticTokenSequence(
    // Pattern is the sentence structure (SVO, IMPERATIVE_V, etc.).
    SentencePattern Pattern,
    // Tokens is the ordered list of semantic tokens.
    IReadOnlyList<SemanticToken> Tokens,
    // PosBigrams is the ordered list of consecutive POS tag pairs — used for E25 KNN matching.
    IReadOnlyList<(TranslationPos A, TranslationPos B)> PosBigrams,
    // Signature is the pipe-delimited structural key: "{Pattern}|{concept1}|{concept2}|...".
    string Signature,
    // PrefixSignature is the pattern plus the first few non-empty concepts.
    string PrefixSignature,
    // StructureSignature is the pattern plus POS roles without specific concepts.
    string StructureSignature,
    // RuleTags are language-structure features used by KNN: tense, case, agreement,
    // exception class, and other grammar signals. They are structural addresses,
    // not translation decisions.
    IReadOnlyList<string> RuleTags);

public static class TranslationUnitIds
{
    public const string SemanticTokenizer = "semantic-tokenizer";
    public const string ExecutorRuEn = "executor-ru_en";
    public const string ExecutorEnRu = "executor-en_ru";
    public const string ExecutorHeEn = "executor-he_en";
    public const string ExecutorEnHe = "executor-en_he";
    public const string QualityVerifier = "quality-verifier";

    public static string ExecutorFor(TranslationDirection direction)
        => $"executor-{direction.ToString().ToLowerInvariant()}";
}

// TranslationLearningExample is the per-unit structured training example.
// It replaces the flat LearningTrainingItem for the translation structured training path.
// Each unit gets its own examples with typed input/output JSON specific to that unit's contract.
public sealed record TranslationLearningExample(
    // ExampleId is the stable identifier for this example row.
    string ExampleId,
    // UnitId is the routing key — matches ITranslationUnitTrainer.UnitId.
    string UnitId,
    // FlowId is the flow this example belongs to.
    string FlowId,
    // InputJson is the unit-specific input object serialised to JSON.
    string InputJson,
    // ChosenOutputJson is the preferred (correct) unit output, serialised to JSON.
    string ChosenOutputJson,
    // RejectedOutputJson is the non-preferred output with a [WRONG: weakness - gap - consequence] annotation.
    string RejectedOutputJson,
    // RejectedType is a short label for the rejection category (e.g. "wrong_pos_compound").
    string RejectedType,
    // SemanticSignature is the structural signature used for KNN indexing.
    string SemanticSignature,
    // SourceId names the corpus source that produced this example.
    string SourceId,
    // HeldOut = true means this row is used only for accuracy measurement, not for training.
    bool HeldOut,
    // PairId holds the PROVENANCE of the lesson — the id of the training pair it came from.
    // The provenance was moved here out of the working key: the key must depend only on the meaning
    // and structure of the text, and a pair id is not the meaning of the text. The field is optional
    // and empty by default, so every existing positional call keeps working without edits.
    string? PairId = null,
    // KeySchemaVersion names the shape of the SemanticSignature value of THIS row: version 1 —
    // the key could carry a provenance segment inside itself, version 2 — the key is canonical.
    //
    // An empty value means "not named", and that is an allowed case: the earlier writers of this
    // field do not know it, and their contract must not be broken. For such a row the key shape IS
    // DERIVED from the data itself, not assumed.
    //
    // Why not "the current version by default". Previously the current version stood here as the
    // default value, and that was a lie about the data: a row with an old key that carries a
    // provenance segment was silently marked canonical. A declared value must either be derived
    // from the data or be cross-checked against it; a named version that contradicts the key fails
    // with both values named.
    int? KeySchemaVersion = null);

// TranslationLearningBatch carries one batch of structured per-unit examples.
// Passed to TranslationMachine.TrainStructuredBatchAsync.
public sealed record TranslationLearningBatch(
    // BatchId uniquely identifies this batch within the domain training history.
    string BatchId,
    // DomainTag is the string name of the domain ("TranslationDomain").
    string DomainTag,
    // Examples holds all per-unit structured training examples for this batch.
    IReadOnlyList<TranslationLearningExample> Examples,
    // SourceIds lists the corpus sources that contributed examples to this batch.
    IReadOnlyList<string> SourceIds);

// ITranslationUnitTrainer is implemented by each trainable unit in the translation flow.
// Design rule A-LM-02: Train* methods exist only on ILearningMachine and on the unit trainers
// it delegates to — never directly on ILogicalUnit or ILogicalFlow.
public interface ITranslationUnitTrainer
{
    // UnitId is the stable routing key — must match TranslationLearningExample.UnitId.
    string UnitId { get; }

    // TrainOnExample processes one DPO (Direct Preference Optimisation) training example
    // and updates the unit's internal weights or lookup tables.
    void TrainOnExample(TranslationLearningExample example);

    // MeasureAccuracy evaluates the held-out examples and returns accuracy in [0.0, 1.0].
    // Called after all train examples in a batch have been processed.
    double MeasureAccuracy(IReadOnlyList<TranslationLearningExample> heldOut);
}

// TranslationKnnStore is the shared bridge between training and inference for ExecutorUnit.
// Training writes (signature → translation) pairs here; inference reads them.
// Shared state is the only mechanism that connects TrainBatchAsync with GetOrchestratorAsync.
public sealed class TranslationKnnStore
{
    // SourceAwareBroadSignatureSimilarity is the minimum source-token overlap for broad fallback buckets.
    private const double SourceAwareBroadSignatureSimilarity = 0.35;

    // SourceAwarePrefixSimilarity is the lower overlap accepted for more specific prefix buckets.
    private const double SourceAwarePrefixSimilarity = 0.25;

    // SourceTokenRegex extracts language tokens from source text for source-aware KNN guard comparisons.
    private static readonly Regex SourceTokenRegex = new(@"[\p{L}\p{N}_$]+", RegexOptions.Compiled);

    // LowInformationSourceWords are ignored when comparing two source sentences.
    private static readonly HashSet<string> LowInformationSourceWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "to", "of", "in", "on", "at", "by", "for", "with", "from",
        "is", "are", "was", "were", "be", "been", "being", "not", "no", "do", "does", "did",
        "i", "you", "he", "she", "it", "we", "they", "this", "that", "these", "those"
    };

    // _store maps structural signature to the list of stored translation pairs.
    //
    // THE LESSON IDENTITY lives in the write itself, as its third member. Previously a cell held only
    // the source and the target, and so two different lessons with the same source text were
    // indistinguishable in this memory: the only way to name them outside was an address derived from
    // their own source text, and that address is one and the same for both.
    //
    // Empty means "this write has no identity", and that is a lawful case: that is how a write is read
    // from an earlier saved state where the identity field did not exist at all. A missing identity is NOT
    // turned into an invented identity and is not derived from the source text, the signature or the target —
    // otherwise two different lessons with the same source would be glued together again.
    private readonly Dictionary<string, List<(string Source, string Target, string? LessonId)>> _store
        = new(StringComparer.Ordinal);

    // AddPair stores one learned translation pair under its structural signature.
    //
    // THE BOUNDARY OF RESPONSIBILITY that must not be erased. This entry point appends the pair to the
    // cell UNCONDITIONALLY, and that is how it must be: presenting the same lesson again must add its
    // own write, and restoring a saved memory must return exactly the writes that were lying in it.
    // A check "is there such a pair already" would here mean merging repeated lessons and silently
    // cleaning up old saved states.
    //
    // So the duplicate addresses of ONE lesson are removed by whoever writes that lesson:
    // ExecutorUnit.TrainOnExample gathers the three addresses of the lesson, keeps the distinct ones
    // and calls this entry point once for each of them.
    // lessonId — THE LESSON IDENTITY this pair belongs to. The argument is optional and comes
    // LAST: every existing caller passes three arguments by position — lesson writing and snapshot
    // restoration in the product, the memory-law comparison tool and dozens of checks.
    // An unfilled argument means exactly the previous behaviour: a write with no identity.
    //
    // The identity is NOT computed here from the signature, nor from the source, nor from the target. It
    // is given by whoever writes the lesson, and that writer takes it from the training example itself.
    // Deriving the identity from the text would bring back the original defect: two different lessons with the same source would get one and the same name.
    public void AddPair(string signature, string sourceText, string targetText, string? lessonId = null)
    {
        // Ensure the bucket for this signature exists.
        if (!_store.TryGetValue(signature, out var bucket))
        {
            bucket = new List<(string, string, string?)>();
            _store[signature] = bucket;
        }
        // Append the new pair to the bucket — later pairs have higher DPO preference signal.
        // The identity is laid down next to the pair and changes nothing in it: neither source nor target.
        bucket.Add((sourceText, targetText, lessonId));
    }

    // FindNearest returns up to k translation pairs with signatures closest to the query.
    // Exact match is tried first; partial component overlap is the fallback.
    // The public return shape of this entry point did NOT change: only the source and the target still
    // go outside. The lesson identity lives in the cell next to the pair and is simply dropped here, so
    // not a single existing consumer of this entry point changes.
    public IReadOnlyList<(string Source, string Target)> FindNearest(string signature, int k = 3)
    {
        // Exact match: return the bucket directly when the signature is known.
        if (_store.TryGetValue(signature, out var exact))
            return exact.Take(k).Select(pair => (pair.Source, pair.Target)).ToList();

        // Partial match: score each stored signature by component overlap with the query.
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
            .Select(pair => (pair.Source, pair.Target))
            .ToList();
    }

    // FindNearestCascade — the EXISTING public cascade entry point, left without a single change in its
    // argument shape and in its return shape. It delegates to the twin entry point below and drops the
    // lesson identity.
    //
    // Why a twin and not a new field in this return: this entry point has many consumers, and each of
    // them destructures the returned write by shape. Adding a third member to its tuple would mean
    // rewriting all of them, including the memory-law comparison tool and dozens of checks, and exactly
    // where they have nothing whatever to do with the lesson identity. So the shape of this return is
    // untouched, and the identity is handed out by a separate entry point called by whoever needs it.
    public IReadOnlyList<(string Source, string Target)> FindNearestCascade(
        string fullSignature,
        string prefixSignature,
        string structureSignature,
        int k = 3,
        string? querySourceText = null,
        bool enableEnglishPolarityField = false,
        Func<string, string, bool>? candidatePredicate = null)
        // The search is exactly the same one — the same cascade, the same admission, the same order of
        // levels; only the identity, which does not belong to this entry point, is stripped here.
        => FindNearestCascadeWithLessonIds(
                fullSignature,
                prefixSignature,
                structureSignature,
                k,
                querySourceText,
                enableEnglishPolarityField,
                candidatePredicate)
            .Select(entry => (entry.Source, entry.Target))
            .ToList();

    // FindNearestCascadeWithLessonIds — the twin entry point: the same search, but every found write
    // arrives TOGETHER with the identity of its lesson. An empty identity means "this write has none"
    // — that is how a write from an earlier saved state reads, and it is not an error.
    //
    // FindNearestCascade searches by decreasing structural specificity:
    // full signature, then prefix signature, then exact POS-structure signature.
    // It deliberately avoids loose component overlap in the cascade, because a
    // broad "SVO" overlap can pull an unrelated trained sentence into runtime.
    // It decides how to search, not what translation means; stored targets come only from training data.
    // enableEnglishPolarityField is a trailing opt-in flag. It defaults to false, so every
    // existing caller keeps the original admission default; only a caller that explicitly
    // opts in gets the English source polarity check in front of the legacy rule.
    // candidatePredicate is a second trailing opt-in. The caller's admission check comes BEFORE
    // the neighbour-count limit: a level first keeps only the eligible writes and only then takes the
    // first k of them. A level left empty after such filtering falls through to the next, more general
    // one instead of ending the search. When the check is not passed, the behaviour is the previous one
    // for all the other consumers of this memory.
    public IReadOnlyList<(string Source, string Target, string? LessonId)> FindNearestCascadeWithLessonIds(
        string fullSignature,
        string prefixSignature,
        string structureSignature,
        int k = 3,
        string? querySourceText = null,
        bool enableEnglishPolarityField = false,
        // candidatePredicate is a second trailing opt-in, added after the polarity flag so every
        // existing positional caller keeps working unchanged. It answers one question about one
        // already-ranked candidate: may this stored pair be handed to the caller at all? A caller
        // that passes nothing keeps exactly the previous behaviour.
        //
        // The caller's check still asks about ONLY the source and the target: the lesson identity
        // is not part of the admission and does not affect the selection of writes in any way.
        Func<string, string, bool>? candidatePredicate = null)
    {
        // The source guard now covers the most precise tier as well. A full structural
        // signature only says that two sentences have the same shape, not that they are about
        // the same thing, so the previous floor of zero for a detailed signature let this tier
        // hand back the first stored pair in the bucket whatever its words were: a question
        // about one subject was answered with another subject's learned translation, and a
        // subject with nothing learned about it received that same answer instead of a refusal.
        //
        // The floor is the one the broader tiers already use, so the most precise tier can no
        // longer be more permissive than the tiers below it. That also removes the need for the
        // shape-only check that used to pick between two different floors here, because there
        // is only one floor now.
        //
        // Only this floor changed. The prefix floor, the structure floor, the way source
        // overlap is measured, how many neighbours come back, the order of the tiers and the
        // opt-in English polarity field are all untouched.
        //
        // A caller that supplies no query source text now receives nothing from this tier,
        // because there is nothing to compare it against; a run without source text therefore
        // proves nothing about this guard. Every caller in this repository passes the query
        // text today.
        var fullThreshold = SourceAwareBroadSignatureSimilarity;
        // The full admission — the source law, the source similarity threshold and the caller's
        // check — comes BEFORE the neighbour-count limit and BEFORE the decision to stop at a level.
        // Previously the caller's check came after the limit, and the limit managed to throw away a
        // suitable write that stood behind unsuitable ones: the caller received "nothing has been
        // learned" where a suitable answer was present in the memory.
        var full = FindExactWithSourceGuard(
            fullSignature, k, querySourceText, fullThreshold, enableEnglishPolarityField, candidatePredicate);
        // The decision to stop at this level is taken from the result of the already full admission,
        // not from a truncated set: an empty level means "there are no eligible writes here".
        if (full.Count > 0) return full;

        // The shortened address passes the same full admission before its own limit.
        var prefix = FindExactWithSourceGuard(
            prefixSignature, k, querySourceText, SourceAwarePrefixSimilarity, enableEnglishPolarityField, candidatePredicate);
        // Stopping at the shortened level is also taken from the result of the full admission.
        if (prefix.Count > 0) return prefix;

        // The part-of-speech address is the last one, and its admission is just as full.
        var structure = FindExactWithSourceGuard(
            structureSignature, k, querySourceText, SourceAwareBroadSignatureSimilarity, enableEnglishPolarityField, candidatePredicate);
        // The last stop: there are no more general levels beyond this one.
        if (structure.Count > 0) return structure;

        return [];
    }

    // The return shape of this level is source, target and lesson identity: the level hands out the
    // cell write whole, and the identity is stripped later by the existing public cascade entry point.
    // Not one admission condition below reads the identity, so the set of selected writes is unchanged.
    private IReadOnlyList<(string Source, string Target, string? LessonId)> FindExactWithSourceGuard(
        string signature,
        int k,
        string? querySourceText,
        double minimumSourceSimilarity,
        // The same opt-in flag is carried down to the law without changing any threshold.
        bool enableEnglishPolarityField,
        // The eligibility check from the caller comes inside the level, because only here does it
        // manage to stand before the neighbour-count limit. Outside, after the limit, it could no
        // longer bring back a write that the limit had thrown away.
        Func<string, string, bool>? candidatePredicate)
    {
        if (!_store.TryGetValue(signature, out var exact))
            return [];

        // Apply candidate-conditioned laws before the cap at every cascade level, including full signatures.
        // An unknown analysis remains eligible for the existing similarity and final-verifier checks.
        // Both arguments are SOURCE-language texts; the stored target is never classified.
        var admissible = exact.Where(pair => TranslationMemorySourceLaw.Compare(
                querySourceText, pair.Source, enableEnglishPolarityField)
            != TranslationMemorySourceLaw.SourceCompatibility.Contradiction);

        // The source similarity threshold is the second part of the admission. The threshold value itself
        // did not change: it still arrives as a parameter from the cascade, only the order changes here.
        if (minimumSourceSimilarity > 0.0)
        {
            // Without meaningful words in the request there is nothing to compare with, and the level
            // does not answer: the previous behaviour is preserved at exactly this same point.
            var queryTokens = SourceTokens(querySourceText);
            if (queryTokens.Count == 0)
                return [];

            // The filter by the share of shared meaningful words stays where it was — before the limit.
            admissible = admissible.Where(pair =>
                SourceSimilarity(queryTokens, SourceTokens(pair.Source)) >= minimumSourceSimilarity);
        }

        // The caller's check is the last part of the filtering and also comes BEFORE the limit. The order
        // inside the filtering does not affect the resulting set: all the conditions are joined by "and".
        // The delegate is thereby called only on the pairs the memory itself has already admitted.
        if (candidatePredicate is not null)
            admissible = admissible.Where(pair => candidatePredicate(pair.Source, pair.Target));

        // The neighbour-count limit comes LAST: the first k are taken from writes that are already
        // eligible, so a suitable write that stood in the cell behind unsuitable ones is now reachable.
        return admissible.Take(k).ToList();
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

    // Count returns the total number of stored translation pairs across all signatures.
    public int Count => _store.Values.Sum(b => b.Count);

    // ExportCheckpoint builds a TranslationKnnStoreCheckpoint from all current in-memory pairs.
    // Entries are sorted deterministically: signature ascending, then source ascending.
    // The export does not write to disk — the caller is responsible for persistence.
    internal TranslationKnnStoreCheckpoint ExportCheckpoint()
    {
        // Flatten all buckets into a sorted list of stored records.
        //
        // The write shape IS DERIVED from the data itself and is not declared in advance: a write with a
        // lesson identity is called the new shape, a write without an identity the previous one. A declared
        // value that is neither derived from the data nor cross-checked against it would be a lie about the
        // state: that is exactly how an old key with a provenance segment used to be marked canonical silently.
        var entries = _store
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .SelectMany(kv => kv.Value
                .Select(pair => new TranslationKnnStoreEntryCheckpoint(
                    kv.Key,
                    pair.Source,
                    pair.Target,
                    // The lesson identity is preserved as it is, including its absence.
                    pair.LessonId,
                    // The write shape is named from whether THIS write actually carries an identity.
                    pair.LessonId is null
                        ? TranslationKnnStoreEntryVersions.Legacy
                        : TranslationKnnStoreEntryVersions.WithLessonIdentity)))
            .ToList();
        // Wrap in the checkpoint record and return.
        return new TranslationKnnStoreCheckpoint(entries);
    }

    // ImportCheckpoint clears all current pairs and rebuilds the store from checkpoint entries.
    // After import the store is identical to the state it was in when ExportCheckpoint was called.
    internal void ImportCheckpoint(TranslationKnnStoreCheckpoint checkpoint)
    {
        // Remove all previously learned pairs before restoring from checkpoint.
        _store.Clear();
        // Every write is restored by the same method that training used to lay it down, but under the
        // CANONICAL key. This is a migration of old saved memory: a cell written with the previous key
        // shape that carries a provenance segment lands on load at the address where reading looks for
        // it. The contents of the cells — source and translation — do not change, and two writes that
        // converge on one key simply lie next to each other in one cell, exactly as training does it.
        //
        // The lesson identity is restored FROM THE DATA of the write and not from the declared shape: a
        // write of the previous shape carries no identity, and after loading it stays empty. An empty
        // identity here is not an error and not a reason to invent a lesson name; it is an honest "this write has none".
        foreach (var entry in checkpoint.Entries)
            AddPair(
                TranslationSemanticKey.Canonicalize(entry.Signature),
                entry.Source,
                entry.Target,
                entry.LessonId);
    }
}
