// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("LlmFromScratch.Tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ProductHost")]

namespace AgentInfrastructure.Logical;

using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using DPO;
using DPO.Models;
using Embeddings;
using LoRA;
using SemanticCompilerAdapter;
using TensorCore.Core;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;
using VectorSearch;

// This record is one supervised example for a transformer-embedding KNN logical unit.
public sealed record TransformerKnnTrainingExample<TOutput>(
    string ExampleId,
    string Text,
    TOutput Output,
    string[] PredicateIds,
    string[] DomainTags);

// This record reports the concrete LLM ingredients connected to one logical unit.
public sealed record LlmIngredientManifest(
    string[] IngredientIds,
    int TrainingExampleCount,
    int VectorDimensions,
    int LoraAdapterCount,
    int DpoStepCount);

// This internal handle exposes only the exact restored inference objects to the trusted product host.
internal sealed class TransformerEmbeddingKnnRuntime
{
    internal TransformerEmbeddingKnnRuntime(LlmModel model, BpeTokenizer tokenizer)
    {
        Model = model;
        Tokenizer = tokenizer;
    }

    internal LlmModel Model { get; }
    internal BpeTokenizer Tokenizer { get; }
}

// This logical unit connects tokenizer, transformer embeddings, and HNSW retrieval to ExecuteAsync.
public sealed class TransformerEmbeddingKnnLogicalUnit<TOutput> : ILogicalUnit<string, TOutput>
{
    private readonly string _unitId;
    private readonly string _unitRole;
    private readonly string _domainTag;
    private readonly LlmModel _model;
    private readonly BpeTokenizer _tokenizer;
    private readonly EmbeddingModel _embeddingModel;
    private readonly HnswIndex _index;
    private readonly Dictionary<string, TransformerKnnTrainingExample<TOutput>> _examples;
    // Snapshot of this corpus's lexical statistics: average document length, document lengths,
    // stemmed words, and document frequency by word. Computed once during
    // training and only read afterward, so candidate scoring no longer recomputes
    // the entire corpus. The field is read-only, as is the example memory itself.
    private readonly LexicalCorpusStatistics _lexicalStatistics;
    // This field holds the opt-in candidate-ranking catalogue; null keeps the unchanged native behaviour.
    private readonly KnnCandidatePrincipleCatalog? _candidatePrinciples;
    // Answer-value ownership policy. The same instance is attached to the model
    // owner and applied twice: when accepting a lesson into memory and whenever an answer is
    // returned externally. Applying it on only one path would leave a hole in the other:
    // copying on input is useless if the memory itself is still handed out.
    private readonly IKnnAnswerSnapshot<TOutput> _answerSnapshot;

    private TransformerEmbeddingKnnLogicalUnit(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        EmbeddingModel embeddingModel,
        HnswIndex index,
        Dictionary<string, TransformerKnnTrainingExample<TOutput>> examples,
        // The answer-ownership policy arrives with the memory to which it was applied.
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        LexicalCorpusStatistics lexicalStatistics,
        LlmIngredientManifest manifest,
        KnnCandidatePrincipleCatalog? candidatePrinciples,
        string featureSchema)
    {
        _unitId = unitId;
        _unitRole = unitRole;
        _domainTag = domainTag;
        _model = model;
        _tokenizer = tokenizer;
        _embeddingModel = embeddingModel;
        _index = index;
        // Memory takes its OWN lesson dictionary, not the dictionary object passed in.
        // Previously, the dictionary was accepted by reference, allowing its owner to add,
        // remove, or replace a lesson after unit construction; answers would silently change
        // with it. Lesson rows within the dictionary were already taken into ownership above, so only
        // the dictionary itself is copied here, and identity comparison remains byte-for-byte.
        _examples = new Dictionary<string, TransformerKnnTrainingExample<TOutput>>(examples, StringComparer.Ordinal);
        // The answer-ownership policy lives as long as the memory itself.
        _answerSnapshot = answerSnapshot;
        // The snapshot arrives already built and verified, together with the memory it belongs to.
        _lexicalStatistics = lexicalStatistics;
        Manifest = manifest;
        // Keep the admitted catalogue, which was already validated before it reached this constructor.
        _candidatePrinciples = candidatePrinciples;
        // Representation belongs to the memory even when its catalogue is empty.
        FeatureSchema = featureSchema;
    }

    // The manifest identifies the transformer, embedding, index, and fixed retrieval ingredients.
    public LlmIngredientManifest Manifest { get; }

    // Flow and continuation use the same immutable input contract as the saved index.
    internal string FeatureSchema { get; }

    // This property reports how many ranking principles are actually configured in this module.
    // Zero disables ranking only; the input representation remains a separate saved contract.
    internal int CandidatePrincipleCount => _candidatePrinciples?.Count ?? 0;

    // Separate costs of the last normal candidate-scoring call.
    //
    // Why the product needs this. The lexical and structural parts of scoring have different costs and behave
    // differently as candidate count grows: the lexical part reads an immutable corpus snapshot,
    // so it does not depend on that count; the structural part parses each candidate's text,
    // so it does. Combining both costs concealed this distinction entirely, allowing
    // improvement in one half to hide degradation in the other.
    //
    // What this is NOT. It is a measuring instrument, not an improvement: this slice does not
    // reduce structural cost, only names it as a separate number. Nor is it a timing measurement: these
    // counts are reproducible, while time depends on the machine.
    //
    // Empty value before the first scoring call: zero counters and zero candidates.
    internal CandidateScoringCost LastCandidateScoringCost { get; private set; } = CandidateScoringCost.None;

    // Return a narrow immutable handle to the same model and tokenizer already used by this unit.
    internal TransformerEmbeddingKnnRuntime GetServingRuntime()
        => new(_model, _tokenizer);

    // The answer policy this unit was trained with. Correction must reuse it, not pick another.
    internal IKnnAnswerSnapshot<TOutput> AnswerOwnershipPolicy => _answerSnapshot;

    // Preserve the admitted object, including an empty catalogue, when continuing this owner.
    internal KnnCandidatePrincipleCatalog? AdmittedCandidatePrinciples => _candidatePrinciples;

    // Trusted composition compares the actual owner, rather than relabelling a foreign memory.
    internal string DomainProfile => _domainTag;

    // A new owned projection lets a verified factory compare the live corpus to its signed source.
    internal IReadOnlyList<GeneratedCapabilityKnnExample> CaptureServingCorpus()
        => _examples.Values.Select(row => new GeneratedCapabilityKnnExample(row.ExampleId,
            row.Text, (string)(object)row.Output!, [.. row.PredicateIds], [.. row.DomainTags])).ToArray();

    // A test may count a real retrieval-memory build. This is not a DPO or LoRA optimizer update.
    internal static Action? RetrievalMemoryTrainObserverForTesting { get; set; }

    // Capture the existing graph and admitted functions, without recomputing any embedding.
    internal OperationResult<TransformerKnnStoredState> CaptureStoredState()
    {
        // The string publication format supports only its native immutable answer policy.
        if (typeof(TOutput) != typeof(string) || KnnAnswerSnapshot.DescribeKind(_answerSnapshot) != "known-immutable")
            return OperationResult<TransformerKnnStoredState>.Fail("Answer policy has no registered persistent codec.",
                TransformerKnnStoredStateCodec.InvalidState);
        var catalog = _candidatePrinciples ?? KnnCandidatePrincipleCatalog.CreateEmpty(_domainTag).Value!;
        var configuration = catalog.CaptureConfiguration();
        if (!configuration.IsSuccess || configuration.Value is null)
            return configuration.MapError<TransformerKnnStoredState>();
        // Native serialization owns the exact learned vectors, IDs, graph, and search parameters.
        var json = _index.ExportJson();
        var state = new TransformerKnnStoredState(1, FeatureSchema,
            "known-immutable", Math.Min(64, _model.Config.ContextLen), _model.Config.HiddenDim,
            _tokenizer.VocabSize, configuration.Value, json, TransformerKnnStoredStateCodec.IndexDigest(json), string.Empty);
        return OperationResult<TransformerKnnStoredState>.Ok(state with { Sha256 = TransformerKnnStoredStateCodec.Digest(state) });
    }

    // Restore an owned string memory from native saved graph bytes; this path never calls Train.
    internal static OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>> RestoreStored(
        string unitId, string unitRole, string domainTag, LlmModel model, BpeTokenizer tokenizer,
        IReadOnlyList<TransformerKnnTrainingExample<TOutput>> examples, TransformerKnnStoredState state)
    {
        if (typeof(TOutput) != typeof(string) || model is null || tokenizer is null || state is null ||
            tokenizer.VocabSize != state.TokenizerVocabularySize || tokenizer.VocabSize > model.Config.VocabSize || examples is null ||
            examples.Count == 0 || examples.Any(row => row is null || string.IsNullOrWhiteSpace(row.ExampleId) ||
                string.IsNullOrWhiteSpace(row.Text) || row.PredicateIds is null || row.DomainTags is null) ||
            examples.Select(row => row.ExampleId).Distinct(StringComparer.Ordinal).Count() != examples.Count)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Stored examples are invalid.",
                TransformerKnnStoredStateCodec.InvalidState);
        var loaded = TransformerKnnStoredStateCodec.Load(state, domainTag, model.Config.HiddenDim,
            model.Config.ContextLen, examples.Select(row => row.ExampleId).ToArray());
        if (!loaded.IsSuccess)
            return loaded.MapError<TransformerEmbeddingKnnLogicalUnit<TOutput>>();
        // Immutable string outputs and copied metadata retain the same answer ownership contract.
        var snapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();
        if (!snapshot.IsSuccess)
            return snapshot.MapError<TransformerEmbeddingKnnLogicalUnit<TOutput>>();
        var owned = examples.ToDictionary(row => row.ExampleId,
            row => row with { PredicateIds = [.. row.PredicateIds], DomainTags = [.. row.DomainTags] }, StringComparer.Ordinal);
        var statistics = LexicalCorpusStatistics.Build([.. owned.Values.Select(row => new LexicalCorpusDocument(
            row.ExampleId, row.Text, LexicalCorpusStatistics.DescribeOutput(row.Output)))]);
        if (!statistics.IsSuccess)
            return statistics.MapError<TransformerEmbeddingKnnLogicalUnit<TOutput>>();
        // Lexical statistics are derived from saved examples; learned vectors and navigation are loaded untouched.
        return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Ok(new(
            unitId, unitRole, domainTag, model, tokenizer,
            new EmbeddingModel(model, tokenizer, maxLen: state.EmbeddingMaximumLength),
            loaded.Value.Index, owned, snapshot.Value!, statistics.Value!,
            new LlmIngredientManifest(BuildIngredientIds(loaded.Value.Catalogue, snapshot.Value!),
                examples.Count, state.VectorDimensions, 0, 0), loaded.Value.Catalogue, state.FeatureSchema));
    }

    // Train the unit by embedding examples with the real transformer-backed embedding model.
    // The caller supplied no answer-ownership policy, so select it by
    // answer type: memory takes a known immutable answer (string, number, enum)
    // without copying. There IS NO default policy for any other type, and
    // training refuses here, before embeddings, the nearest-vector index,
    // the lexical-statistics snapshot, or returning a trained unit. Shared-access
    // mode remains available, but the caller must name it through the explicit-policy
    // overload; it is never selected silently, because silent sharing
    // is externally indistinguishable from genuine ownership.
    public static OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        IReadOnlyList<TransformerKnnTrainingExample<TOutput>> examples,
        // This optional catalogue is the opt-in candidate ranking; omitting it keeps the previous behaviour.
        KnnCandidatePrincipleCatalog? candidatePrinciples = null)
    {
        // Policy selection occurs in one place for both nearest-neighbor blocks:
        // the default resolver returns either a policy for a supported
        // immutable type or a named refusal for any other answer type.
        var defaultSnapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();

        // Return resolver refusal immediately in the same envelope with its own
        // code. This is the earliest possible point: no lesson has been read, no embeddings
        // computed, no nearest-vector index exists, and previously trained memory is untouched.
        if (!defaultSnapshot.IsSuccess)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail(defaultSnapshot.ErrorMessage, defaultSnapshot.ErrorCode);

        // Training then proceeds exactly as if the policy had been supplied explicitly:
        // there is exactly one answer-admission and answer-return path, below.
        return Train(
            unitId,
            unitRole,
            domainTag,
            model,
            tokenizer,
            examples,
            defaultSnapshot.Value!,
            candidatePrinciples);
    }

    // Train the unit with an explicit answer-ownership policy.
    // This overload is needed for mutable answer types: the policy must create a new
    // top-level object AND copy nested collections; otherwise the answer recipient can
    // silently rewrite trained memory. The previous overload without a policy remains
    // and behaves as before for known immutable answers, so no
    // existing caller changes.
    public static OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        LlmModel model,
        BpeTokenizer tokenizer,
        IReadOnlyList<TransformerKnnTrainingExample<TOutput>> examples,
        // Reuse the answer-ownership contract from 21.AgentInfrastructure unchanged.
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        // This optional catalogue is the opt-in candidate ranking; omitting it keeps the previous behaviour.
        KnnCandidatePrincipleCatalog? candidatePrinciples = null)
        => TrainWithFeatureSchema(unitId, unitRole, domainTag, model, tokenizer, examples,
            answerSnapshot, candidatePrinciples, TransformerKnnStoredStateCodec.FeatureSchema);

    // One learner serves both input contracts; the caller supplies its admitted representation.
    internal static OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>> TrainWithFeatureSchema(
        string unitId, string unitRole, string domainTag, LlmModel model, BpeTokenizer tokenizer,
        IReadOnlyList<TransformerKnnTrainingExample<TOutput>> examples,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        KnnCandidatePrincipleCatalog? candidatePrinciples, string featureSchema)
    {
        // Reject unknown representation before the observer, embeddings or index can be reached.
        if (!TransformerKnnStoredStateCodec.IsKnownFeatureSchema(featureSchema))
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail(
                "Retrieval input representation is invalid.", TransformerKnnStoredStateCodec.InvalidState);

        // A catalogue of another profile must never rank the memory of this unit.
        if (candidatePrinciples is not null && !string.Equals(candidatePrinciples.Profile, domainTag, StringComparison.Ordinal))
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Principle catalogue profile does not match the unit domain tag.", "FOREIGN_PRINCIPLE_PROFILE");

        // Reject missing ingredients through the shared envelope.
        if (model is null)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Transformer model is required.", "TRANSFORMER_MODEL_REQUIRED");
        if (tokenizer is null)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Tokenizer is required.", "TOKENIZER_REQUIRED");
        if (examples is null || examples.Count == 0)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");
        // Without an answer-ownership policy, training cannot proceed: memory could neither take
        // ownership of an answer nor return it without sharing a reference with external code.
        if (answerSnapshot is null)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Answer snapshot policy is required.", "ANSWER_SNAPSHOT_REQUIRED");

        // Count this retrieval-memory build for the acceptance test. It is not a DPO or LoRA optimizer update.
        RetrievalMemoryTrainObserverForTesting?.Invoke();

        // Build the transformer-backed embedding model.
        var embeddingModel = new EmbeddingModel(model, tokenizer, maxLen: Math.Min(64, model.Config.ContextLen));

        // Build a small HNSW index over the produced embeddings.
        var index = new HnswIndex(m: 8, efConstruction: 32, efSearch: 16);
        var exampleMap = new Dictionary<string, TransformerKnnTrainingExample<TOutput>>(StringComparer.Ordinal);
        foreach (var example in examples)
        {
            // A missing row is rejected through the shared envelope instead of failing later.
            if (example is null)
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Training examples require id and text.", "INVALID_TRAINING_EXAMPLE");
            // Reject incomplete examples before indexing.
            if (string.IsNullOrWhiteSpace(example.ExampleId) || string.IsNullOrWhiteSpace(example.Text))
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Training examples require id and text.", "INVALID_TRAINING_EXAMPLE");
            // Both metadata carriers are mandatory, so a missing array is refused here
            // rather than stored as a hole that only surfaces on a later answer.
            if (example.PredicateIds is null || example.DomainTags is null)
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Training examples require predicate ids and domain tags.", "INVALID_TRAINING_EXAMPLE");
            if (exampleMap.ContainsKey(example.ExampleId))
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Training example ids must be unique.", "INVALID_TRAINING_EXAMPLE");

            // Memory takes ownership of the answer BEFORE expensive embedding preparation and insertion into
            // the nearest-vector index. A policy unable to own this answer
            // type stops training with a clear refusal rather than silently accepting an external
            // reference; previously trained memory remains untouched.
            var ownedOutput = answerSnapshot.ForStorage(example.Output);

            // Return policy refusal in the same envelope with its own code.
            if (!ownedOutput.IsSuccess)
                return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail(ownedOutput.ErrorMessage, ownedOutput.ErrorCode);

            // Embed and index the example.
            var vector = embeddingModel.Embed(example.Text);
            index.Add(vector, example.ExampleId, new Dictionary<string, string>
            {
                ["unit_id"] = unitId,
                ["domain_tag"] = domainTag
            });
            // The memory keeps its own copies of both metadata arrays. The caller still
            // holds its own arrays and may change them afterwards; those changes now stay
            // outside this unit instead of silently rewriting what it answers.
            exampleMap[example.ExampleId] = example with
            {
                // Store the value taken into ownership by the policy, not the caller's
                // reference; otherwise changing the original answer object after
                // training would rewrite the lesson without teaching this memory anything.
                Output = ownedOutput.Value!,
                PredicateIds = [.. example.PredicateIds],
                DomainTags = [.. example.DomainTags]
            };
        }

        // Build corpus lexical statistics ONCE, from the very memory just
        // indexed, in the same iteration order as the previous scoring
        // read it. The snapshot names the one-time preparation cost as separate
        // quantities instead of hiding it in a warm query.
        var lexicalStatistics = LexicalCorpusStatistics.Build(
            [.. exampleMap.Values.Select(stored => new LexicalCorpusDocument(
                stored.ExampleId,
                stored.Text,
                LexicalCorpusStatistics.DescribeOutput(stored.Output)))]);
        // Return construction refusal through the shared envelope: do not return a partially constructed unit.
        if (!lexicalStatistics.IsSuccess)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail(lexicalStatistics.ErrorMessage, lexicalStatistics.ErrorCode);

        // Build the manifest with every concrete ingredient used by this path.
        var manifest = new LlmIngredientManifest(
            BuildIngredientIds(candidatePrinciples, answerSnapshot),
            examples.Count,
            model.Config.HiddenDim,
            LoraAdapterCount: 0,
            DpoStepCount: 0);

        // Return the executable retrieval unit.
        return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Ok(new TransformerEmbeddingKnnLogicalUnit<TOutput>(
            unitId,
            unitRole,
            domainTag,
            model,
            tokenizer,
            embeddingModel,
            index,
            exampleMap,
            // The same policy passes to the model owner: admission and return must judge
            // the same ownership in the same way.
            answerSnapshot,
            lexicalStatistics.Value!,
            manifest,
            candidatePrinciples,
            featureSchema));
    }

    // Attach an opt-in ranking catalogue to an already trained unit without re-embedding anything.
    public OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>> WithCandidatePrinciples(
        KnnCandidatePrincipleCatalog candidatePrinciples)
    {
        // A missing catalogue is a caller mistake; an empty catalogue is built through CreateEmpty.
        if (candidatePrinciples is null)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Principle catalogue is required.", "PRINCIPLE_CATALOG_REQUIRED");
        // The catalogue must serve exactly the profile this unit was trained for.
        if (!string.Equals(candidatePrinciples.Profile, _domainTag, StringComparison.Ordinal))
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail("Principle catalogue profile does not match the unit domain tag.", "FOREIGN_PRINCIPLE_PROFILE");

        // Reuse the statistics snapshot with the same memory, first
        // proving that it belongs to that memory: recompute the content
        // fingerprint from actual documents. This check accesses
        // neither the model nor the nearest-vector index.
        var statisticsLineage = _lexicalStatistics.RequireBelongsTo(DescribeCorpus());
        // Reject a foreign or stale snapshot through the shared envelope rather than silently reusing it.
        if (!statisticsLineage.IsSuccess)
            return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Fail(statisticsLineage.ErrorMessage, statisticsLineage.ErrorCode);

        // Reuse the very same model, tokenizer, embedding model, index and memory; only the ranking policy differs.
        return OperationResult<TransformerEmbeddingKnnLogicalUnit<TOutput>>.Ok(new TransformerEmbeddingKnnLogicalUnit<TOutput>(
            _unitId,
            _unitRole,
            _domainTag,
            _model,
            _tokenizer,
            _embeddingModel,
            _index,
            _examples,
            // The answer-ownership policy stays the same: only candidate processing order changes,
            // so the ownership promise must not silently change with it.
            _answerSnapshot,
            statisticsLineage.Value!,
            new LlmIngredientManifest(
                BuildIngredientIds(candidatePrinciples, _answerSnapshot),
                Manifest.TrainingExampleCount,
                Manifest.VectorDimensions,
                Manifest.LoraAdapterCount,
                Manifest.DpoStepCount),
            candidatePrinciples,
            FeatureSchema));
    }

    // List the concrete ingredients of this path, adding the ranking marker only when ranking is actually configured.
    // Answer-ownership status is also named here: a reader of the trained-model manifest
    // should not have to inspect code to learn whether this memory owns its answers.
    private static string[] BuildIngredientIds(
        KnnCandidatePrincipleCatalog? candidatePrinciples,
        IKnnAnswerSnapshot<TOutput> answerSnapshot)
    {
        // Start from the fixed ingredient list that every unit of this kind uses.
        var ingredients = new List<string>
        {
            "01.Tokenizer:BpeTokenizer",
            "03.TransformerModel:LlmModel",
            "05.Embeddings:EmbeddingModel",
            "06.VectorSearch:HnswIndex",
            "E15:SEMANTIC_ROOT_TOKENIZATION",
            "E25:PATTERN_CLASSIFIER",
            "E25:PATTERN_CLASSIFIER_FUSION",
            "E34V2:BM25_KNN_FUSION",
            // The trained-model manifest shows answer-ownership status:
            // "known-immutable": memory owns the answer without copying,
            // "custom": ownership follows the supplied typed policy,
            // "declared-shared": ownership is NOT claimed; sharing is declared.
            $"knn-answer-snapshot:{KnnAnswerSnapshot.DescribeKind(answerSnapshot)}"
        };

        // An absent or empty catalogue leaves the ingredient list byte-identical to the previous behaviour.
        if (candidatePrinciples is { Count: > 0 })
            ingredients.Add("KDP01:CANDIDATE_PRINCIPLE_RANKING");

        // Hand back the ingredient list for the manifest.
        return [.. ingredients];
    }

    // Execute one inference pass through transformer embedding and HNSW nearest-neighbour selection.
    public Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
        LogicalUnitRequest<string> request,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation through the shared envelope.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Cancelled.", "CANCELLED"));

        // Reject missing input.
        if (string.IsNullOrWhiteSpace(request.Input))
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Unit input cannot be empty.", "EMPTY_UNIT_INPUT"));

        // Both the ordinary answer and learned profile routing read the same native scorer.
        var native = ReadNativeScores(request.Input);
        if (!native.IsSuccess)
            return Task.FromResult(native.MapError<LogicalUnitResult<TOutput>>());
        var scored = native.Value!;

        // Without an opt-in catalogue the native fusion order decides, exactly as before this transfer.
        var selectedId = scored[0].ExampleId;
        // Carry the fused score of that same winner, so the confidence is computed from one source.
        var selectedScore = scored[0].FusedScore;
        // This evidence list records the native fusion and, only when it ran, the opt-in ranking.
        var evidence = new List<string> { selectedId, "E34V2:BM25_KNN_FUSION" };

        // With an admitted non-empty catalogue the already found candidates are reordered inside a fixed budget.
        if (_candidatePrinciples is { Count: > 0 })
        {
            // Hand the ranker the same candidates and the same native scores the native fusion produced.
            var nativeCandidates = scored
                .Select(candidate => new KnnNativeCandidate(candidate.ExampleId, _examples[candidate.ExampleId].Text, candidate.FusedScore))
                .ToArray();
            // Run the admitted principles over those candidates; the principles never add a candidate.
            var ranked = KnnCandidatePrincipleRanker.Rank(
                _candidatePrinciples,
                new KnnPrincipleQuery(_domainTag, request.Input),
                nativeCandidates);
            // A refused ranking is reported through the shared envelope instead of silently falling back.
            if (!ranked.IsSuccess)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ranked.ErrorMessage, ranked.ErrorCode));

            // Take the winner of the adjusted order and its adjusted score.
            selectedId = ranked.Value![0].ExampleId;
            selectedScore = ranked.Value![0].FinalScore;
            // Record that the opt-in ranking took part in this decision.
            evidence[0] = selectedId;
            evidence.Add("KDP01:CANDIDATE_PRINCIPLE_RANKING");
        }

        // Read the stored example that won the decision.
        var example = _examples[selectedId];

        // Return the value supplied by the ownership policy, not the stored
        // reference itself. Otherwise the recipient could modify the object locally and thereby
        // rewrite trained memory: a second identical question would return the corrupted
        // answer despite no training between those reads.
        var ownedAnswer = _answerSnapshot.ForRead(example.Output);

        // Return policy refusal on answer return in the same envelope with its own code.
        if (!ownedAnswer.IsSuccess)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ownedAnswer.ErrorMessage, ownedAnswer.ErrorCode));

        // Convert the selected score into the logical confidence range.
        var confidence = Math.Round(Math.Clamp(0.50 + (selectedScore * 0.49), 0.0, 0.99), 2);

        // Return the selected stored example output verbatim.
        var result = new LogicalUnitResult<TOutput>(
            _unitId,
            _unitRole,
            _domainTag,
            // Return the answer through the ownership policy, not directly from memory.
            ownedAnswer.Value!,
            confidence,
            // Each answer carries fresh copies of both metadata arrays. Whoever receives
            // this result may change them freely; the stored memory keeps its own values,
            // so the native order and the opt-in ranked order answer from one unchanged source.
            [.. example.PredicateIds],
            [.. example.DomainTags],
            [.. evidence],
            []);

        return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Ok(result));
    }

    // Return raw scores and owned learned outputs, before catalogue adjustment or confidence rounding.
    internal OperationResult<IReadOnlyList<TransformerKnnNativeCandidate<TOutput>>> ReadNativeCandidates(string input)
    {
        var scores = ReadNativeScores(input);
        if (!scores.IsSuccess)
            return scores.MapError<IReadOnlyList<TransformerKnnNativeCandidate<TOutput>>>();
        var snapshot = new List<TransformerKnnNativeCandidate<TOutput>>();
        foreach (var score in scores.Value!)
        {
            var output = _answerSnapshot.ForRead(_examples[score.ExampleId].Output);
            if (!output.IsSuccess)
                return output.MapError<IReadOnlyList<TransformerKnnNativeCandidate<TOutput>>>();
            snapshot.Add(new(score.ExampleId, output.Value!, score.FusedScore));
        }
        return OperationResult<IReadOnlyList<TransformerKnnNativeCandidate<TOutput>>>.Ok(snapshot.AsReadOnly());
    }

    // Candidate retrieval and the fusion formula have one native owner for every consumer.
    private OperationResult<ScoredTransformerCandidate[]> ReadNativeScores(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return OperationResult<ScoredTransformerCandidate[]>.Fail("Unit input cannot be empty.", "EMPTY_UNIT_INPUT");
        var vector = _embeddingModel.Embed(input);
        var candidates = _index.Search(vector, topK: Math.Max(1, _examples.Count))
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.id) && _examples.ContainsKey(candidate.id)).ToArray();
        return candidates.Length == 0
            ? OperationResult<ScoredTransformerCandidate[]>.Fail("No nearest example was found.", "NO_NEAREST_EXAMPLE")
            : OperationResult<ScoredTransformerCandidate[]>.Ok(ScoreCandidates(input, candidates));
    }

    // This is the existing native formula, shared with boundary assertions without another learner.
    internal static double FuseNativeScore(double vector, double normalizedBm25, double pattern)
        => (vector * 0.45) + (normalizedBm25 * 0.35) + (pattern * 0.20);

    private static readonly Lazy<SemanticCompiler29.PatternClassifier> PatternClassifier = new(
        () => new SemanticCompiler29.PatternClassifier(new InMemoryCompilerStorage(), new NoopCompilerEventLogger()));

    // Score HNSW candidates with vector, lexical BM25-like, and structural pattern evidence.
    private ScoredTransformerCandidate[] ScoreCandidates(string query, IReadOnlyList<(string id, float score)> candidates)
    {
        // Counters for the SEPARATE costs of one normal scoring call. Measure actual
        // work rather than inferring it from input size: an input-derived field could one day claim
        // work that never occurred.
        var lexicalNormalizationCalls = 0;      // Text stemming calls in the lexical part.
        long lexicalCharactersNormalized = 0;    // Characters processed by lexical normalization.
        var lexicalCorpusNormalizationCalls = 0; // CORPUS DOCUMENT normalization calls during scoring.
        var structuralClassificationCalls = 0;   // Calls to the pattern classifier.
        long structuralCharactersClassified = 0; // Characters processed by structural classification.

        // Stem the query itself using the same sole rule owner as the snapshot
        // documents: statistics and queries must be parsed under the same rules.
        var queryTokens = LexicalCorpusStatistics.Tokenize(query);
        // Lexical query normalization occurred exactly once for the entire call.
        lexicalNormalizationCalls++;
        lexicalCharactersNormalized += (query ?? string.Empty).Length;

        var queryPattern = ClassifyPattern(query);
        // Structural query classification occurred exactly once for the entire call.
        structuralClassificationCalls++;
        structuralCharactersClassified += (query ?? string.Empty).Length;

        var rawScores = new List<(string id, double vectorScore, double lexicalScore, double patternScore)>();
        foreach (var candidate in candidates)
        {
            var example = _examples[candidate.id];
            var vectorScore = Math.Clamp((candidate.score + 1.0) / 2.0, 0.0, 1.0);
            // Lexical scoring receives the document IDENTITY, not its text: it no longer has a way
            // to read the corpus, so cannot recompute it for every candidate.
            // This is why the corpus-normalization counter remains zero during scoring.
            var lexicalScore = ComputeBm25LikeScore(queryTokens, candidate.id);
            // The structural part parses EVERY candidate's text, and this cost grows with their
            // count. The slice measures it separately rather than claiming to reduce it.
            var patternScore = string.Equals(queryPattern, ClassifyPattern(example.Text), StringComparison.Ordinal)
                ? 1.0
                : 0.0;
            structuralClassificationCalls++;
            structuralCharactersClassified += (example.Text ?? string.Empty).Length;
            rawScores.Add((candidate.id, vectorScore, lexicalScore, patternScore));
        }

        // Publish this call's separate costs as one immutable value, showing that
        // the lexical part does not depend on candidate count while the structural part does.
        LastCandidateScoringCost = new CandidateScoringCost(
            lexicalNormalizationCalls,       // Text stemming calls in the lexical part.
            lexicalCharactersNormalized,     // Characters processed by lexical normalization.
            lexicalCorpusNormalizationCalls, // Corpus-document normalization calls during scoring.
            structuralClassificationCalls,   // Calls to the pattern classifier.
            structuralCharactersClassified,  // Characters processed by structural classification.
            candidates.Count);               // Number of candidates scored.

        var maxLexical = rawScores.Count == 0 ? 1.0 : Math.Max(1.0e-9, rawScores.Max(score => score.lexicalScore));
        return rawScores
            .Select(score =>
            {
                var normalizedLexical = Math.Clamp(score.lexicalScore / maxLexical, 0.0, 1.0);
                var fused = FuseNativeScore(score.vectorScore, normalizedLexical, score.patternScore);
                return new ScoredTransformerCandidate(score.id, fused);
            })
            .OrderByDescending(score => score.FusedScore)
            .ThenBy(score => score.ExampleId, StringComparer.Ordinal)
            .ToArray();
    }

    // Compute a tiny BM25-style lexical score without adding a new project dependency.
    // Read corpus statistics from the immutable corpus-version snapshot rather than
    // recomputing them. Previously, scoring stemmed the entire corpus again twice:
    // for average document length and document frequency for EVERY query word, all
    // within each candidate's scoring. Formulas, rounding, and summand order
    // remain unchanged, so the score matches the previous one.
    private double ComputeBm25LikeScore(IReadOnlyDictionary<string, int> queryTokens, string documentId)
    {
        // An empty query yields a zero lexical score, as before.
        if (queryTokens.Count == 0)
            return 0.0;

        // The document was already stemmed once when the snapshot was built. Unknown documents
        // and documents without words yield zero, exactly as the old text-based recomputation did.
        if (!_lexicalStatistics.TryGetDocument(documentId, out var document) || document.Tokens.Count == 0)
            return 0.0;

        // Document length comes from the snapshot and reproduces the previous lower bound of one.
        var documentLength = document.Length;
        // Average document length also comes from the snapshot; previously it was computed here over the whole corpus.
        var averageLength = _lexicalStatistics.AverageLength;
        var score = 0.0;
        const double k1 = 1.2;
        const double b = 0.75;
        foreach (var token in queryTokens.Keys)
        {
            // A query word absent from the document does not contribute to its score.
            if (!document.Tokens.TryGetValue(token, out var frequency))
                continue;

            // Read document frequency from the snapshot: previously it was recomputed over the entire
            // corpus for each query word.
            var documentFrequency = _lexicalStatistics.GetDocumentFrequency(token);
            var idf = Math.Log(1.0 + ((_lexicalStatistics.DocumentCount - documentFrequency + 0.5) / (documentFrequency + 0.5)));
            var numerator = frequency * (k1 + 1.0);
            var denominator = frequency + (k1 * (1.0 - b + (b * documentLength / averageLength)));
            score += idf * numerator / Math.Max(1.0e-9, denominator);
        }

        return score;
    }

    // Description of current memory as seen by the snapshot-provenance check:
    // iteration order matches snapshot construction, and each answer contributes its textual form.
    private LexicalCorpusDocument[] DescribeCorpus()
        => [.. _examples.Values.Select(stored => new LexicalCorpusDocument(
            stored.ExampleId,
            stored.Text,
            LexicalCorpusStatistics.DescribeOutput(stored.Output)))];

    private static string ClassifyPattern(string text)
    {
        var tokens = TrainingVectorBuilder.NormalizeRoots(text).ToArray();
        return tokens.Length == 0
            ? "UNKNOWN"
            : PatternClassifier.Value.Classify(tokens);
    }

    private sealed record ScoredTransformerCandidate(string ExampleId, double FusedScore);

    // Separate costs of one normal candidate-scoring call: the lexical and
    // structural parts have their own counts and are not summed together.
    //
    // Why this division. The lexical part stems ONLY the query itself and
    // reads document statistics from an immutable corpus-version snapshot; it therefore performs zero
    // corpus-document normalizations during scoring. This count is the main indication that
    // the previous per-candidate corpus recomputation no longer occurs. The structural part
    // classifies the query pattern once and EVERY candidate's pattern, so its count grows
    // with the candidate count.
    internal sealed record CandidateScoringCost(
        int LexicalNormalizationCalls,        // Text stemming calls in the lexical part.
        long LexicalCharactersNormalized,     // Characters processed by lexical normalization.
        int LexicalCorpusNormalizationCalls,  // CORPUS-document normalization calls during scoring.
        int StructuralClassificationCalls,    // Calls to the pattern classifier.
        long StructuralCharactersClassified,  // Characters processed by structural classification.
        int CandidatesScored)                 // Number of candidates scored by this call.
    {
        // Empty cost before the first scoring call: all counters are zero.
        internal static CandidateScoringCost None { get; } = new(0, 0, 0, 0, 0, 0);
    }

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

// This record is one preference example for DPO teaching.
public sealed record LogicalDpoPreferenceExample(
    string Prompt,
    string Chosen,
    string Rejected,
    float[]? TeachingVector = null)
{
    // Side authorship is stored alongside the raw strings: the DPO batch receives
    // the passport without guesses based on domain or call position.
    public DpoPairSideAuthorKind? ChosenAuthorKind { get; init; }

    // Rejected-side authorship is separately required because the paid-model prohibition
    // at the future trainer entry must examine both sides of the pair.
    public DpoPairSideAuthorKind? RejectedAuthorKind { get; init; }

    // Current rows carry the opaque deep-snapshot source attestation. Durable
    // replay rows instead carry the mutually exclusive server replay fields.
    public LogicalTrainingContentProvenance? TrainingContentProvenance
    {
        get;
        init;
    }

    public LogicalCapabilityTrainingReplayDescriptor? ReplayDescriptor
    {
        get;
        init;
    }

    public LogicalCapabilityTrainingReplayAttestation? ReplayAttestation
    {
        get;
        init;
    }
}

/// <summary>
/// One immutable, already-tokenized optimizer input. The teaching vector and
/// tensor batch are captured exactly once before legal-teacher admission; the
/// logical unit later passes the same internal <see cref="DpoVectorBatch"/>
/// instance to <see cref="DpoTrainer.StepVector"/>.
/// </summary>
public sealed class LogicalDpoPreparedOptimizerInput
{
    private readonly System.Collections.ObjectModel.ReadOnlyCollection<float>
        _teachingVector;

    internal LogicalDpoPreparedOptimizerInput(
        string prompt,
        string chosen,
        string rejected,
        DpoVectorBatch batch)
    {
        Prompt = prompt;
        Chosen = chosen;
        Rejected = rejected;
        Batch = batch;
        _teachingVector = Array.AsReadOnly(batch.TeachingVector);
    }

    public string Prompt { get; }
    public string Chosen { get; }
    public string Rejected { get; }
    public IReadOnlyList<float> TeachingVector => _teachingVector;
    internal DpoVectorBatch Batch { get; }
}

/// <summary>
/// Trusted prepared DPO execution. Raw request rows are never tokenized or
/// copied after admission.
/// </summary>
public sealed class LogicalDpoPreparedExecution
{
    private readonly System.Collections.ObjectModel.ReadOnlyCollection<
        LogicalDpoPreparedOptimizerInput> _optimizerInputs;

    internal LogicalDpoPreparedExecution(
        LogicalDpoPreparedOptimizerInput[] optimizerInputs,
        string materialVersion = DpoExactPairMaterial.LegacyVersion)
    {
        _optimizerInputs = Array.AsReadOnly(optimizerInputs);
        MaterialVersion = materialVersion;
    }

    public string MaterialVersion { get; }
    public IReadOnlyList<LogicalDpoPreparedOptimizerInput> OptimizerInputs =>
        _optimizerInputs;
}

// This immutable contract binds a continued DPO session to exact parent runtime semantics and artifacts.
public sealed class LogicalDpoParentProvenance
{
    private readonly string[] _parentLoraTargetModules;

    public LogicalDpoParentProvenance(
        ModelConfig parentConfig,
        LoraConfig parentLoraConfig,
        string parentTokenizerPath,
        string tokenizerSha256,
        string policyCheckpointSha256,
        string runtimeProvenanceSha256)
    {
        ParentConfig = parentConfig;
        ParentLoraRank = parentLoraConfig.Rank;
        ParentLoraAlpha = parentLoraConfig.Alpha;
        ParentLoraDropout = parentLoraConfig.Dropout;
        _parentLoraTargetModules = parentLoraConfig.TargetModules?.ToArray() ?? [];
        ParentTokenizerPath = parentTokenizerPath;
        TokenizerSha256 = tokenizerSha256;
        PolicyCheckpointSha256 = policyCheckpointSha256;
        RuntimeProvenanceSha256 = runtimeProvenanceSha256;
    }

    public ModelConfig ParentConfig { get; }
    public int ParentLoraRank { get; }
    public float ParentLoraAlpha { get; }
    public float ParentLoraDropout { get; }
    public IReadOnlyList<string> ParentLoraTargetModules => Array.AsReadOnly(_parentLoraTargetModules);
    public LoraConfig ParentLoraConfig => new()
    {
        Rank = ParentLoraRank,
        Alpha = ParentLoraAlpha,
        Dropout = ParentLoraDropout,
        TargetModules = _parentLoraTargetModules.ToArray()
    };
    public string ParentTokenizerPath { get; }
    public string TokenizerSha256 { get; }
    public string PolicyCheckpointSha256 { get; }
    public string RuntimeProvenanceSha256 { get; }
}

public sealed record LogicalDpoAdapterSeedAuthority(
    ulong RootInitializationSeed,
    string PolicyDropoutStreamDomain,
    string ReferenceDropoutStreamDomain);

// This record carries one DPO teaching request through ILogicalUnit.
public sealed record LogicalDpoTrainingRequest(
    LlmModel PolicyModel,
    LlmModel ReferenceModel,
    BpeTokenizer Tokenizer,
    string CheckpointDirectory,
    LogicalDpoPreferenceExample[] Preferences,
    LoraConfig? LoraConfig,
    string? ParentPolicyCheckpointPath = null,
    int MaxStepCount = 1,
    float ConvergenceThreshold = 0.002f,
    int ConvergenceWindowSteps = 25,
    LogicalDpoParentProvenance? ParentProvenance = null,
    LogicalCapabilityTrainingAdmissionCapabilities? AdmissionCapabilities = null,
    Func<DpoTrainerArtifactOwnershipProof, bool>?
        TryAcceptArtifactOwnership = null,
    LogicalDpoMutationAdmissionCapability? MutationAdmission = null,
    AdamWPortableState? OptimizerStateToRestore = null,
    Action<DpoTrainingPublicationBundle>? PersistPublicationBundle = null,
    Action<DpoTrainingPublicationBundle>? BeforePolicyFinalMove = null,
    Action? PublicationFailed = null)
{
    public LogicalDpoPreparedExecution? PreparedExecution { get; init; }
    public string MaterialVersion { get; init; } = DpoExactPairMaterial.LegacyVersion;
    public DpoContinuationProof? ContinuationProof { get; init; }
    public LogicalDpoAdapterSeedAuthority? AdapterSeedAuthority { get; init; }
    public bool SeededTopologyPreparedByRepositoryStart { get; init; }
    public LlmModelRandomStateSnapshot? RandomStateToRestore { get; init; }
    public DpoRandomStateColdStartAuthorization?
        RandomStateColdStartAuthorization { get; init; }
}

public sealed record LogicalDpoTrainingOptimizerStateIdentity(
    int FormatVersion,
    int Step,
    string Sha256,
    long ByteLength);

// This record reports one DPO teaching run.
public sealed record LogicalDpoTrainingResult(
    int PreferenceCount,
    int DpoStepCount,
    int LoraAdapterCount,
    // FIX-REPORT-READER-01: last-step loss and accuracy are OPTIONAL, and
    // absence here means "value not measured," not "value equals
    // zero." These are different facts, which the previous required `float` could not distinguish:
    // without a step receipt, the report received zero, read as
    // a measured result. For loss, that zero lies in a FLATTERING direction:
    // zero loss is the best possible training outcome; for accuracy, in the
    // OPPOSITE direction, zero accuracy reads as complete failure. Both values are false when
    // absent, so the cases are distinguished together in one decision.
    // The optional field itself indicates presence: a separate flag
    // beside a required number would express the same thing with two fields instead of one
    // and leave a number that still needs some value. The neighboring
    // training artifact needs a separate presence indicator for a different reason:
    // its field is a file path, and a string has no "not measured" value
    // distinct from an empty string. The numeric field has such a value, already used in this
    // code by the step receipt's unscaled-loss field,
    // which is omitted entirely when absent.
    float? LastLoss,
    float? LastAccuracy,
    long TrainingTimeMs,
    string[] MetricFilePaths,
    string[] IngredientIds,
    AdamWPortableState? PostStepOptimizerState = null,
    LogicalDpoTrainingOptimizerStateIdentity?
        PostStepOptimizerStateIdentity = null,
    DpoTrainingOptimizerSettings? OptimizerSettings = null,
    LlmModelRandomStateSnapshot? PostStepRandomState = null);

internal interface ILogicalDpoPolicyLeaseObserver
{
    void OnWaitStarted(LlmModel policy);
    void OnWaitBlocked(LlmModel policy);
    Task OnLeaseAcquiredAsync(LlmModel policy, CancellationToken cancellationToken);
}

internal interface ILogicalDpoParentArtifactObserver
{
    void OnParentArtifactsVerified();
    void OnParentCallerIdentityRevalidated();
}

internal static class LogicalDpoExceptionBoundary
{
    internal static bool ShouldNormalize(Exception exception)
        => SnapshotExceptionGraphClassifier.IsNonFatal(exception);

    internal static bool TryGetContinuationRestoreFailureCode(
        Exception exception,
        out string? errorCode)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var pending = new Stack<Exception>();
        var visited = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        pending.Push(exception);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current))
                continue;

            if (current.Message.StartsWith(
                    DpoTrainer.ContinuationRestoreRollbackFailedErrorCode,
                    StringComparison.Ordinal))
            {
                errorCode = DpoTrainer.ContinuationRestoreRollbackFailedErrorCode;
                return true;
            }

            if (current.Message.StartsWith(
                    DpoTrainer.ContinuationRestoreOptimizerRollbackFailedErrorCode,
                    StringComparison.Ordinal))
            {
                errorCode = DpoTrainer.ContinuationRestoreOptimizerRollbackFailedErrorCode;
                return true;
            }

            if (current.Message.StartsWith(
                    DpoTrainer.ContinuationRestoreRandomRollbackFailedErrorCode,
                    StringComparison.Ordinal))
            {
                errorCode = DpoTrainer.ContinuationRestoreRandomRollbackFailedErrorCode;
                return true;
            }

            if (current is AggregateException aggregate)
            {
                for (var index = aggregate.InnerExceptions.Count - 1; index >= 0; index--)
                    pending.Push(aggregate.InnerExceptions[index]);
            }
            else if (current.InnerException is not null)
            {
                pending.Push(current.InnerException);
            }
        }

        errorCode = null;
        return false;
    }
}

// This teaching unit connects LoRA and DPO training to the logical-unit interface.
public sealed class LogicalDpoTrainingUnit : ILogicalUnit<LogicalDpoTrainingRequest, LogicalDpoTrainingResult>
{
    public const int MinimumSupportedMaxStepCount = 1;
    // Reuse the established production teaching budget as the logical-unit safety ceiling.
    public const int MaximumSupportedMaxStepCount = 5;
    public const string MaxStepCountOutOfRangeErrorCode = "DPO_MAX_STEP_COUNT_OUT_OF_RANGE";
    public const int MaximumPreferenceCount =
        LogicalCapabilityTrainingAdmissionBatch.MaximumRowCount;
    public const int MaximumPreferenceTextUtf8Bytes = 1_048_576;
    public const long MaximumAggregatePreferenceTextUtf8Bytes = 4 * 1_048_576;
    public const int MaximumTeachingVectorLength = 65_536;
    public const long MaximumAggregateTeachingVectorLength = 262_144;
    public const string PreferenceBoundsInvalidErrorCode =
        "DPO_PREFERENCE_BOUNDS_INVALID";

    private static readonly ConditionalWeakTable<LlmModel, SemaphoreSlim> PolicyTrainingLeases = new();
    private readonly ILogicalDpoPolicyLeaseObserver? _leaseObserver;
    private readonly ILogicalDpoParentArtifactObserver? _parentArtifactObserver;
    private static readonly AsyncLocal<Func<bool>?>
        ForceReferenceValidationFailure = new();
    private static readonly AsyncLocal<Action<
        IReadOnlyList<LogicalDpoPreparedOptimizerInput>,
        IReadOnlyList<DpoVectorBatch>>?> OptimizerMutationSinkObserver = new();
    private static readonly AsyncLocal<Action<LogicalDpoPreferenceExample>?>
        BatchTokenizationObserver = new();

    internal static Func<bool>?
        ForceReferenceValidationFailureForTesting
    {
        get => ForceReferenceValidationFailure.Value;
        set => ForceReferenceValidationFailure.Value = value;
    }

    internal static Action<
        IReadOnlyList<LogicalDpoPreparedOptimizerInput>,
        IReadOnlyList<DpoVectorBatch>>?
        OptimizerMutationSinkObserverForTesting
    {
        get => OptimizerMutationSinkObserver.Value;
        set => OptimizerMutationSinkObserver.Value = value;
    }

    internal static Action<LogicalDpoPreferenceExample>?
        BatchTokenizationObserverForTesting
    {
        get => BatchTokenizationObserver.Value;
        set => BatchTokenizationObserver.Value = value;
    }

    public LogicalDpoTrainingUnit()
    {
    }

    internal LogicalDpoTrainingUnit(ILogicalDpoPolicyLeaseObserver leaseObserver)
    {
        _leaseObserver = leaseObserver ?? throw new ArgumentNullException(nameof(leaseObserver));
    }

    internal LogicalDpoTrainingUnit(ILogicalDpoParentArtifactObserver parentArtifactObserver)
    {
        _parentArtifactObserver = parentArtifactObserver
            ?? throw new ArgumentNullException(nameof(parentArtifactObserver));
    }

    // This id identifies the first DPO teaching logical unit.
    public const string Id = "unit-logical-dpo-training-v1";

    // This role names the model-teaching responsibility.
    public const string Role = "logical-dpo-training";

    // This domain tag scopes the unit to model teaching.
    public const string DomainTag = "logical-learning";

    public static OperationResult<int> ValidateMaxStepCount(int maxStepCount)
    {
        if (maxStepCount is < MinimumSupportedMaxStepCount or > MaximumSupportedMaxStepCount)
        {
            return OperationResult<int>.Fail(
                "DPO max step count is outside the supported logical unit range.",
                MaxStepCountOutOfRangeErrorCode);
        }

        return OperationResult<int>.Ok(maxStepCount);
    }

    // Reports whether this configuration can shorten the run through convergence at all.
    // The monitor first says "time to stop" only on its third
    // observation, and the training loop below queries it once every
    // `convergenceWindowSteps` optimizer steps, so the earliest
    // possible exit is step 3 * interval. When the step budget is no greater than three
    // observation intervals, that exit either coincides with the last step or
    // is never reached, and the loop consumes the full budget anyway.
    // The flag is computed solely from configuration and deliberately does NOT inspect whether
    // a monitor object was created; otherwise it would silently disappear with the monitor at a zero
    // threshold, creating another silence ourselves.
    // The situation is stronger here than for the neighboring consumer of the same mechanism: this unit's
    // step budget is hard-limited by `MaximumSupportedMaxStepCount` (5),
    // so at observation intervals of 2 or greater, convergence detection is inactive
    // for every allowed budget, not just an edge configuration.
    // Threshold 0 intentionally disables detection and does not count as unreachable:
    // it has its own separate flag below; an interval below 1 is already rejected
    // by convergence-configuration validation in ExecuteAsync.
    internal static bool ConvergenceDetectionIsUnreachable(
        int maxStepCount,
        int convergenceWindowSteps,
        float convergenceThreshold)
        => convergenceThreshold != 0f &&
           convergenceWindowSteps >= 1 &&
           maxStepCount <= 3L * convergenceWindowSteps;

    // Reports whether a zero threshold disables convergence detection. This is a separate
    // problem, not a special case of unreachability: "change less than
    // zero" is false for every pair of observations, including equal losses, because
    // 0 < 0 does not hold. A zero threshold therefore makes stopping arithmetically
    // impossible, regardless of step budget and observation interval.
    internal static bool ConvergenceDetectionIsDisabledByZeroThreshold(
        float convergenceThreshold)
        => convergenceThreshold == 0f;

    // Emits exactly one human-readable trace for a configuration that appears
    // set up for early stopping but cannot stop, and stays silent for
    // a working configuration. Do not reject the configuration: known short
    // and deliberately disabled configurations must continue working as
    // before, but no longer silently.
    // Order matters and is a separate requirement: at a zero threshold,
    // only the zero flag speaks, because reporting unreachability when
    // convergence is disabled entirely would create noise about two different things for one
    // configuration.
    internal static void TraceConvergenceDetectionDiagnostics(
        int maxStepCount,
        int convergenceWindowSteps,
        float convergenceThreshold)
    {
        // Zero threshold: only this flag speaks, and processing stops here.
        if (ConvergenceDetectionIsDisabledByZeroThreshold(convergenceThreshold))
        {
            // One trace with the step budget shows that this run never
            // asks about convergence, specifically because of the zero threshold.
            System.Diagnostics.Trace.TraceWarning(
                "CapabilityTraining DPO convergence detection is disabled by a " +
                "zero threshold for this run: the comparison \"loss change below " +
                "zero\" is never satisfied, so no convergence monitor is created, " +
                "the convergence question is never asked, and the loop always " +
                "runs the full step budget of {0} steps. Zero is an accepted " +
                "setting: it either means \"do not check convergence\" on purpose " +
                "or it is a mistake.",
                maxStepCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return;
        }

        // Reachable detection needs no signal.
        if (!ConvergenceDetectionIsUnreachable(
                maxStepCount,
                convergenceWindowSteps,
                convergenceThreshold))
        {
            return;
        }

        // One trace with both configuration numbers and the hard budget ceiling
        // shows why early stopping is impossible in this run and
        // why an interval of 2 or greater is always inactive here.
        System.Diagnostics.Trace.TraceWarning(
            "CapabilityTraining DPO convergence detection is unreachable for this " +
            "run: step budget {0} does not exceed three observation intervals of " +
            "{1} steps (threshold {2}); the loop always runs the full step budget. " +
            "The step budget of this unit is capped at {3} steps, so every " +
            "observation interval of 2 or more steps leaves convergence detection " +
            "dead for every allowed budget.",
            maxStepCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            convergenceWindowSteps.ToString(System.Globalization.CultureInfo.InvariantCulture),
            convergenceThreshold.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture),
            MaximumSupportedMaxStepCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    // Execute one DPO teaching pass.
    public async Task<OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>> ExecuteAsync(
        LogicalUnitRequest<LogicalDpoTrainingRequest> request,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Cancelled.", "CANCELLED");
        if (request?.Input is null)
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("DPO training request is required.", "DPO_TRAINING_REQUEST_REQUIRED");
        if (request.Input.PolicyModel is null || request.Input.ReferenceModel is null)
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Policy and reference models are required.", "DPO_MODELS_REQUIRED");
        if (request.Input.AdmissionCapabilities is null)
        {
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "A server-issued logical capability training admission bundle is required.",
                LogicalCapabilityTrainingAdmissionCapabilities.RequiredErrorCode);
        }

        var preparedExecution = request.Input.PreparedExecution;
        if (preparedExecution is null ||
            preparedExecution.OptimizerInputs.Count == 0)
        {
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "An exact prepared DPO optimizer execution is required.",
                "DPO_PREPARED_EXECUTION_REQUIRED");
        }

        if (!float.IsFinite(request.Input.ConvergenceThreshold) ||
            request.Input.ConvergenceThreshold < 0f ||
            request.Input.ConvergenceWindowSteps < 1)
        {
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "DPO convergence settings are invalid.",
                "DPO_CONVERGENCE_SETTINGS_INVALID");
        }

        var maxStepCountResult = ValidateMaxStepCount(request.Input.MaxStepCount);
        if (!maxStepCountResult.IsSuccess)
        {
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                maxStepCountResult.ErrorMessage,
                maxStepCountResult.ErrorCode);
        }

        var policyLease = PolicyTrainingLeases.GetValue(
            request.Input.PolicyModel,
            static _ => new SemaphoreSlim(1, 1));
        _leaseObserver?.OnWaitStarted(request.Input.PolicyModel);
        try
        {
            var waitTask = policyLease.WaitAsync(cancellationToken);
            if (!waitTask.IsCompleted)
                _leaseObserver?.OnWaitBlocked(request.Input.PolicyModel);
            await waitTask;
        }
        catch (OperationCanceledException)
        {
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Cancelled.", "CANCELLED");
        }

        try
        {
            if (_leaseObserver is not null)
                await _leaseObserver.OnLeaseAcquiredAsync(request.Input.PolicyModel, cancellationToken);
            return await ExecuteWithExclusivePolicyLeaseAsync(
                request,
                preparedExecution,
                maxStepCountResult.Value,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Cancelled.", "CANCELLED");
        }
        finally
        {
            policyLease.Release();
        }
    }

    private async Task<OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>> ExecuteWithExclusivePolicyLeaseAsync(
        LogicalUnitRequest<LogicalDpoTrainingRequest> request,
        LogicalDpoPreparedExecution preparedExecution,
        int validatedMaxStepCount,
        CancellationToken cancellationToken)
    {
        PreparedContinuationTransaction? preparation = null;
        try
        {
            var result = await ExecuteCore();
            var failures = preparation?.Rollback();
            return failures is { Count: > 0 }
                ? PreparationRollbackFailure($"{result.ErrorCode}: {result.ErrorMessage}", failures)
                : result;
        }
        catch (Exception exception)
        {
            // Cleanup applies to every armed exception graph, not only graphs
            // eligible for normalization. Wrapped cancellation/fatal causes must
            // still propagate with their identity/semantics intact.
            var failures = preparation?.Rollback();
            if (failures is { Count: > 0 })
            {
                // A direct cancellation may use the failure envelope, but must
                // not hide a fatal or otherwise non-normalizable inner graph.
                if ((exception is OperationCanceledException
                        ? exception.InnerException is null || LogicalDpoExceptionBoundary.ShouldNormalize(exception.InnerException)
                        : LogicalDpoExceptionBoundary.ShouldNormalize(exception)) &&
                    failures.All(LogicalDpoExceptionBoundary.ShouldNormalize))
                    return PreparationRollbackFailure(exception.ToString(), failures);
                throw new AggregateException("DPO_PREPARATION_ROLLBACK_FAILED",
                    new[] { exception }.Concat(failures));
            }
            throw;
        }

        Task<OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>> ExecuteCore()
        {
        // Return cancellation through the shared envelope.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Cancelled.", "CANCELLED"));

        // Validate request shape.
        if (request.Input is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("DPO training request is required.", "DPO_TRAINING_REQUEST_REQUIRED"));
        if (request.Input.PolicyModel is null || request.Input.ReferenceModel is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Policy and reference models are required.", "DPO_MODELS_REQUIRED"));
        if (request.Input.Tokenizer is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail("Tokenizer is required.", "TOKENIZER_REQUIRED"));

        // Capture and validate exact material before LoRA preparation permission,
        // RNG restore, forward or files. Later callbacks cannot rewrite targets.
        DpoVectorBatch[] executionBatches;
        try
        {
            if (preparedExecution.MaterialVersion != request.Input.MaterialVersion ||
                request.Input.MaterialVersion is not (DpoExactPairMaterial.LegacyVersion or DpoExactPairMaterial.Version))
                throw new DpoMutationAdmissionException("DPO material profile does not match prepared execution.", DpoExactPairMaterial.InvalidErrorCode);
            var tokenizerSha256 = request.Input.MaterialVersion == DpoExactPairMaterial.Version
                ? request.Input.Tokenizer.ComputeStateSha256() : null;
            executionBatches = preparedExecution.OptimizerInputs.Select(input =>
                request.Input.MaterialVersion == DpoExactPairMaterial.Version
                    ? new DpoVectorBatch(DpoExactPairMaterial.CaptureAndValidate(input.Batch.Batch,
                        Math.Min(request.Input.PolicyModel.Config.VocabSize, request.Input.ReferenceModel.Config.VocabSize),
                        Math.Min(request.Input.PolicyModel.Config.ContextLen, request.Input.ReferenceModel.Config.ContextLen),
                        tokenizerSha256, request.Input.MaterialVersion), input.Batch.TeachingVector.ToArray(), input.Batch.Weight)
                    : input.Batch).ToArray();
            if (request.Input.MaterialVersion == DpoExactPairMaterial.Version)
            {
                if (request.Input.OptimizerStateToRestore is not null)
                {
                    if (request.Input.ContinuationProof is null) DpoExecutionProfile.Mismatch();
                    request.Input.ContinuationProof!.RequireMatches(request.Input.OptimizerStateToRestore, request.Input.RandomStateToRestore);
                }
                else if (request.Input.ContinuationProof is not null) DpoExecutionProfile.Mismatch();
                DpoProjectLoraRecipient.RequirePreparedPolicy(request.Input.PolicyModel, request.Input.LoraConfig ?? new LoraConfig());
            }
        }
        catch (DpoMutationAdmissionException exception)
        {
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(exception.Message, exception.ErrorCode));
        }

        var seedAuthority = request.Input.AdapterSeedAuthority;
        LoraConfig? seededCanonicalLoraConfig = null;
        var seededExpectedPolicyAdapterCount = 0;
        var seededExpectedReferenceAdapterCount = 0;
        if (seedAuthority is not null)
        {
            if (!request.Input.SeededTopologyPreparedByRepositoryStart &&
                (!string.IsNullOrWhiteSpace(request.Input.ParentPolicyCheckpointPath) ||
                 request.Input.ParentProvenance is not null))
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "A direct-fresh seeded DPO request cannot also carry a parent.",
                    "DPO_SEEDED_CONTINUATION_UNSUPPORTED"));
            }
            if (string.IsNullOrWhiteSpace(request.Input.CheckpointDirectory))
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "DPO checkpoint directory is required.",
                    "DPO_CHECKPOINT_DIRECTORY_REQUIRED"));
            }

            try
            {
                seededCanonicalLoraConfig = LoraApplicator.ValidateAndCanonicalize(
                    request.Input.LoraConfig ?? new LoraConfig());
                if (seededCanonicalLoraConfig.TargetModules.Length == 0)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "DPO model topology could not be prepared.",
                        "DPO_LORA_APPLICATION_FAILED"));
                }

                _ = LoraAdapterRandomSeedDerivation.Derive(
                    seedAuthority.RootInitializationSeed,
                    blockIndex: 0,
                    canonicalProjection: "q_proj",
                    dropoutStreamDomain:
                        seedAuthority.PolicyDropoutStreamDomain);
                _ = LoraAdapterRandomSeedDerivation.Derive(
                    seedAuthority.RootInitializationSeed,
                    blockIndex: 0,
                    canonicalProjection: "q_proj",
                    dropoutStreamDomain:
                        seedAuthority.ReferenceDropoutStreamDomain);
                seededExpectedPolicyAdapterCount = checked(
                    request.Input.PolicyModel.Blocks.Count *
                    seededCanonicalLoraConfig.TargetModules.Length);
                seededExpectedReferenceAdapterCount = checked(
                    request.Input.ReferenceModel.Blocks.Count *
                    seededCanonicalLoraConfig.TargetModules.Length);
                if (seededExpectedPolicyAdapterCount == 0 ||
                    seededExpectedReferenceAdapterCount == 0)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "DPO model topology could not be prepared.",
                        "DPO_LORA_APPLICATION_FAILED"));
                }
            }
            catch (Exception exception)
                when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "DPO model topology could not be prepared.",
                    "DPO_LORA_APPLICATION_FAILED"));
            }
        }

        var effectiveLoraConfig = seededCanonicalLoraConfig
            ?? request.Input.LoraConfig
            ?? new LoraConfig();
        var randomStateRequired = seedAuthority is not null &&
            effectiveLoraConfig.Dropout > 0f &&
            effectiveLoraConfig.TargetModules.Length > 0;
        LlmModelRandomStateIdentity? expectedRandomStateIdentity = null;
        if (randomStateRequired && seedAuthority is not null)
        {
            var authority = new LoraPairRandomSeedAuthority(
                seedAuthority.RootInitializationSeed,
                seedAuthority.PolicyDropoutStreamDomain,
                seedAuthority.ReferenceDropoutStreamDomain);
            expectedRandomStateIdentity = new(
                LoraRandomStateIdentity.ComputeTopologySha256(
                    request.Input.PolicyModel.Config,
                    effectiveLoraConfig,
                    authority),
                LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
                    effectiveLoraConfig,
                    authority));
        }
        var hasParent = !string.IsNullOrWhiteSpace(
                request.Input.ParentPolicyCheckpointPath) ||
            request.Input.ParentProvenance is not null ||
            request.Input.SeededTopologyPreparedByRepositoryStart;
        if (randomStateRequired)
        {
            if (request.Input.RandomStateToRestore is null)
            {
                // The exact server-owned initial route can already have its
                // seeded topology installed by START. Its explicit cold grant
                // does not authorize a warm optimizer or parent-provenance reset.
                var initialExactStart = request.Input.MaterialVersion == DpoExactPairMaterial.Version &&
                    request.Input.OptimizerStateToRestore is null && request.Input.ContinuationProof is null &&
                    string.IsNullOrWhiteSpace(request.Input.ParentPolicyCheckpointPath) && request.Input.ParentProvenance is null &&
                    request.Input.RandomStateColdStartAuthorization is { IsWellFormed: true } cold &&
                    cold.RootSeed == seedAuthority!.RootInitializationSeed;
                if ((hasParent || request.Input.SeededTopologyPreparedByRepositoryStart) && !initialExactStart)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "A dropout-enabled continuation requires its persisted RNG state.",
                        "DPO_RANDOM_STATE_REQUIRED_FOR_CONTINUATION"));
                }
                var coldStart = request.Input.RandomStateColdStartAuthorization;
                if (coldStart is null || !coldStart.IsWellFormed ||
                    coldStart.RootSeed != seedAuthority!.RootInitializationSeed)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "A deterministic RNG cold-start authorization is required.",
                        "DPO_RANDOM_STATE_COLD_START_AUTHORIZATION_REQUIRED"));
                }
            }
            else if (request.Input.RandomStateColdStartAuthorization is not null)
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "RNG cold-start authorization is forbidden for continuation.",
                    "DPO_RANDOM_STATE_COLD_START_AUTHORIZATION_INVALID"));
            }
        }
        else if (request.Input.RandomStateToRestore is not null ||
                 request.Input.RandomStateColdStartAuthorization is not null)
        {
            return Task.FromResult(OperationResult<
                LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "RNG state was supplied for a topology that does not require it.",
                "DPO_RANDOM_STATE_UNEXPECTED"));
        }
        if (seedAuthority is null &&
            effectiveLoraConfig.Dropout > 0f &&
            effectiveLoraConfig.TargetModules.Length > 0)
        {
            return Task.FromResult(OperationResult<
                LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "Dropout-enabled DPO requires deterministic adapter authority.",
                    "DPO_RANDOM_STATE_NONDETERMINISTIC_ADAPTER"));
        }

        if (request.Input.RandomStateToRestore is not null)
        {
            try
            {
                var randomState = request.Input.RandomStateToRestore;
                if (expectedRandomStateIdentity is null ||
                    randomState.FormatVersion !=
                        LlmModelRandomStateSnapshot.CurrentFormatVersion ||
                    !StringComparer.Ordinal.Equals(
                        randomState.Algorithm,
                        LlmModelRandomStateSnapshot.CurrentAlgorithm) ||
                    randomState.RandomStateStep <= 0 ||
                    !StringComparer.Ordinal.Equals(
                        randomState.TopologySha256,
                        expectedRandomStateIdentity.TopologySha256) ||
                    !StringComparer.Ordinal.Equals(
                        randomState.LoraConfigurationSha256,
                        expectedRandomStateIdentity.LoraConfigurationSha256) ||
                    request.Input.OptimizerStateToRestore is null ||
                    randomState.RandomStateStep !=
                        request.Input.OptimizerStateToRestore.Step)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "The supplied DPO random state does not match the admitted optimizer step, topology, or LoRA configuration.",
                        "DPO_RANDOM_STATE_IDENTITY_MISMATCH"));
                }
            }
            catch (Exception exception)
                when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "The supplied DPO random state identity is malformed.",
                    "DPO_RANDOM_STATE_IDENTITY_MISMATCH"));
            }
        }

        var parentProvenanceValidation = OpenAndValidateParentArtifacts(request.Input);
        if (!parentProvenanceValidation.IsSuccess)
        {
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                parentProvenanceValidation.ErrorMessage,
                parentProvenanceValidation.ErrorCode));
        }
        using var parentArtifacts = parentProvenanceValidation.Value;

        if (parentArtifacts is not null)
        {
            try
            {
                _parentArtifactObserver?.OnParentArtifactsVerified();
                if (!parentArtifacts.PolicyCheckpoint.StillMatches()
                    || !parentArtifacts.Tokenizer.StillMatches()
                    || !parentArtifacts.MatchesCurrentCallerIdentity(
                        request.Input.LoraConfig ?? new LoraConfig(),
                        request.Input.Tokenizer))
                {
                    return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "Parent DPO provenance is invalid or does not match the supplied artifacts.",
                        "DPO_PARENT_PROVENANCE_INVALID"));
                }

                // This internal seam is intentionally after caller-identity
                // revalidation. Continued execution below must remain isolated
                // from any subsequent caller-owned object mutation.
                _parentArtifactObserver?.OnParentCallerIdentityRevalidated();
            }
            catch (Exception exception)
                when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
            {
                return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "Parent DPO provenance is invalid or does not match the supplied artifacts.",
                    "DPO_PARENT_PROVENANCE_INVALID"));
            }
        }

        // A continued session executes only from the retained, validated identity.
        // First-generation training has no parent provenance and keeps its existing
        // caller-owned configuration behavior.
        var loraConfig = seededCanonicalLoraConfig
                         ?? parentArtifacts?.CanonicalLoraConfig
                         ?? request.Input.LoraConfig
                         ?? new LoraConfig();
        IReadOnlyList<LoraLinear> adapters;
        OperationResult<FrozenReferenceSnapshot> referenceCapture;
        DpoTrainer trainer;
        {
            var preparationPermit = AcquireMutationPermit(request.Input);
            if (!preparationPermit.IsSuccess || preparationPermit.Value is null)
            {
                return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    preparationPermit.ErrorMessage,
                    preparationPermit.ErrorCode));
            }

            using var permit = preparationPermit.Value;
            if (seedAuthority is not null)
            {
                if (File.Exists(request.Input.CheckpointDirectory))
                {
                    return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "DPO trainer could not be initialized.", "DPO_TRAINER_INITIALIZATION_FAILED"));
                }
                var compatibility = ValidateSeededPolicyReferenceCompatibility(
                    request.Input.PolicyModel,
                    request.Input.ReferenceModel,
                    request.Input.SeededTopologyPreparedByRepositoryStart);
                if (!compatibility.IsSuccess)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        compatibility.ErrorMessage,
                        compatibility.ErrorCode));
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "Cancelled.",
                        "CANCELLED"));
                }

                FrozenReferenceSnapshot? lockedReferenceSnapshot = null;
                try
                {
                    IReadOnlyList<LoraLinear> pairPolicyAdapters;
                    IReadOnlyList<LoraLinear> pairReferenceAdapters;
                    if (request.Input.SeededTopologyPreparedByRepositoryStart)
                    {
                        var resolver = new Func<int, string, LoraAdapterRandomSeeds>(
                            (blockIndex, projection) =>
                                LoraAdapterRandomSeedDerivation.Derive(
                                    seedAuthority.RootInitializationSeed,
                                    blockIndex,
                                    projection,
                                    seedAuthority.PolicyDropoutStreamDomain));
                        pairPolicyAdapters = LoraApplicator.ValidateSeededApplicationProvenance(
                            request.Input.PolicyModel,
                            loraConfig,
                            resolver);
                        pairReferenceAdapters = LoraApplicator.ValidateSeededApplicationProvenance(
                            request.Input.ReferenceModel,
                            loraConfig,
                            (blockIndex, projection) =>
                                LoraAdapterRandomSeedDerivation.Derive(
                                    seedAuthority.RootInitializationSeed,
                                    blockIndex,
                                    projection,
                                    seedAuthority.ReferenceDropoutStreamDomain));
                        if (!FullStatesMatch(request.Input.PolicyModel, request.Input.ReferenceModel))
                            throw new SeededDpoPreparationException(
                                "The prepared DPO reference does not match the full step-zero policy.",
                                "DPO_REFERENCE_PROVENANCE_MISMATCH");
                        // Capture the actual live pair, not the incoming continuation cursor.
                        // This transaction owns only preparation, never an applied step.
                        preparation = new PreparedContinuationTransaction(
                            request.Input, loraConfig, seedAuthority,
                            pairPolicyAdapters, pairReferenceAdapters);
                        var preparedCapture = CaptureFrozenReferenceState(
                            request.Input.PolicyModel,
                            request.Input.ReferenceModel,
                            copyPolicyState: false);
                        if (!preparedCapture.IsSuccess || preparedCapture.Value is null)
                            throw new SeededDpoPreparationException(
                                preparedCapture.ErrorMessage,
                                preparedCapture.ErrorCode);
                        lockedReferenceSnapshot = preparedCapture.Value;
                    }
                    else
                    {
                        var pairApplication = LoraApplicator.ApplyFreshSeededPair(
                            request.Input.PolicyModel,
                            request.Input.ReferenceModel,
                            loraConfig,
                            seedAuthority.RootInitializationSeed,
                            seedAuthority.PolicyDropoutStreamDomain,
                            seedAuthority.ReferenceDropoutStreamDomain,
                            beforeMutationUnderPairLock: () =>
                            {
                                var lockedCompatibility =
                                    ValidateSeededPolicyReferenceCompatibility(
                                        request.Input.PolicyModel,
                                        request.Input.ReferenceModel);
                                if (!lockedCompatibility.IsSuccess)
                                {
                                    throw new SeededDpoPreparationException(
                                        lockedCompatibility.ErrorMessage,
                                        lockedCompatibility.ErrorCode);
                                }
                            },
                            afterCommitUnderPairLock: _ =>
                            {
                                var lockedCapture = CaptureFrozenReferenceState(
                                    request.Input.PolicyModel,
                                    request.Input.ReferenceModel,
                                    copyPolicyState: true);
                                if (!lockedCapture.IsSuccess)
                                {
                                    throw new SeededDpoPreparationException(
                                        lockedCapture.ErrorMessage,
                                        lockedCapture.ErrorCode);
                                }
                                if (lockedCapture.Value is null)
                                {
                                    throw new SeededDpoPreparationException(
                                        "The frozen DPO reference could not be verified against the full step-zero policy.",
                                        "DPO_REFERENCE_PROVENANCE_MISMATCH");
                                }

                                lockedReferenceSnapshot = lockedCapture.Value;
                            });
                        pairPolicyAdapters = pairApplication.FirstModelAdapters;
                        pairReferenceAdapters = pairApplication.SecondModelAdapters;
                    }
                    if (pairPolicyAdapters.Count !=
                            seededExpectedPolicyAdapterCount ||
                        pairReferenceAdapters.Count !=
                            seededExpectedReferenceAdapterCount ||
                        pairPolicyAdapters.Count == 0 ||
                        pairReferenceAdapters.Count == 0)
                    {
                        return Task.FromResult(OperationResult<
                            LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                            "DPO model topology could not be prepared.",
                            "DPO_LORA_APPLICATION_FAILED"));
                    }
                    if (lockedReferenceSnapshot is null)
                    {
                        throw new SeededDpoPreparationException(
                            "The frozen DPO reference could not be verified against the full step-zero policy.",
                            "DPO_REFERENCE_PROVENANCE_MISMATCH");
                    }

                    adapters = pairPolicyAdapters;
                    referenceCapture = OperationResult<FrozenReferenceSnapshot>.Ok(
                        lockedReferenceSnapshot);
                }
                catch (SeededDpoPreparationException exception)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        exception.Message,
                        exception.ErrorCode));
                }
                catch (Exception exception)
                    when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
                {
                    return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "DPO model topology could not be prepared.",
                        "DPO_LORA_APPLICATION_FAILED"));
                }
            }
            else
            {
                try
                {
                    // The policy and reference must expose the same full
                    // base-plus-adapter topology before parent loading or capture.
                    adapters = LoraApplicator.Apply(
                        request.Input.PolicyModel,
                        loraConfig);
                    _ = LoraApplicator.Apply(
                        request.Input.ReferenceModel,
                        loraConfig);
                }
                catch (Exception exception)
                    when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
                {
                    return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "DPO model topology could not be prepared.",
                        "DPO_LORA_APPLICATION_FAILED"));
                }

                var hasParentCheckpoint = !string.IsNullOrWhiteSpace(
                    request.Input.ParentPolicyCheckpointPath);
                if (hasParentCheckpoint)
                {
                    try
                    {
                        parentArtifacts!.PolicyCheckpoint.Reset();
                        request.Input.PolicyModel.LoadCheckpoint(parentArtifacts.PolicyCheckpoint.Stream);
                        parentArtifacts.PolicyCheckpoint.Reset();
                        request.Input.ReferenceModel.LoadCheckpoint(parentArtifacts.PolicyCheckpoint.Stream);
                    }
                    catch (Exception exception)
                        when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
                    {
                        return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                            "Parent policy checkpoint could not be loaded into the DPO models.",
                            "PARENT_POLICY_CHECKPOINT_LOAD_FAILED"));
                    }
                }

                referenceCapture = CaptureFrozenReferenceState(
                    request.Input.PolicyModel,
                    request.Input.ReferenceModel,
                    copyPolicyState: !hasParentCheckpoint);
                if (!referenceCapture.IsSuccess)
                {
                    return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        referenceCapture.ErrorMessage,
                        referenceCapture.ErrorCode));
                }

            }
        }

        LlmModelRandomStateSnapshot? postStepRandomState = null;
        var trainerResult = CreateDpoTrainer(
            request.Input,
            loraConfig,
            seedAuthority,
            randomStateRequired,
            bundle => postStepRandomState = bundle.RandomState,
            adapters, executionBatches[0].Batch);
        if (!trainerResult.IsSuccess || trainerResult.Value is null)
        {
            return Task.FromResult(OperationResult<
                LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                trainerResult.ErrorMessage,
                trainerResult.ErrorCode));
        }
        trainer = trainerResult.Value;
        preparation?.AttachTrainer(trainer);

        try
        {
            if (!trainer.TryRestoreContinuationState(
                    request.Input.RandomStateToRestore,
                    request.Input.OptimizerStateToRestore))
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "The supplied DPO optimizer state is incompatible with the policy model.",
                    "DPO_OPTIMIZER_STATE_RESTORE_FAILED"));
            }
        }
        catch (Exception exception)
            when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
        {
            if (LogicalDpoExceptionBoundary.TryGetContinuationRestoreFailureCode(
                    exception,
                    out var rollbackFailureCode))
            {
                return Task.FromResult(OperationResult<
                    LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    "DPO continuation state rollback failed after restore failure.",
                    rollbackFailureCode!));
            }

            return Task.FromResult(OperationResult<
                LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "The supplied DPO random state is incompatible with the policy model.",
                "DPO_RANDOM_STATE_RESTORE_FAILED"));
        }

        // Execute one batched DPO optimizer update. Each preference stays short, while
        // gradients are averaged and applied once for the whole same-domain row.
        var started = DateTimeOffset.UtcNow;
        var preparedInputs = preparedExecution.OptimizerInputs;
        var batches = executionBatches;
        DPO.Models.DpoMetrics? lastMetrics = null;
        var windowSteps = Math.Max(1, request.Input.ConvergenceWindowSteps);
        // A zero threshold disables convergence detection: "change
        // less than zero" is false for every observation pair, so at zero the monitor
        // cannot answer "yes" even once. Do not create it at all, exactly
        // as the neighboring consumer of this mechanism does in
        // DesignConversionDpoPolicyCheckpointBridge.ExecuteDpoStepLoop, so
        // both consumers of one monitor say the same thing about zero.
        // This change is observably neutral: the reported step count comes from
        // the local `stepsTaken` below; the monitor's own accounting
        // (`ConvergenceMonitor.StepsTaken`) is never read in this file,
        // so removing known inactive calls changes no
        // reported number, checkpoint, or metrics
        // file.
        var monitor = request.Input.ConvergenceThreshold == 0f
            ? null
            : new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(
                request.Input.ConvergenceThreshold,
                windowSteps);
        // Silently disabled or unreachable convergence detection is the worst
        // outcome: the run looks configured for early stopping but actually
        // always exhausts the step budget. Emit exactly one
        // human-readable trace before the first step. Both flags
        // are computed from configuration and do not depend on whether the monitor
        // object above was created.
        TraceConvergenceDetectionDiagnostics(
            validatedMaxStepCount,
            windowSteps,
            request.Input.ConvergenceThreshold);
        var stepsTaken = 0;
        // FIX-MEASURER-03: flag recording that skipped convergence detection due to
        // missing unscaled loss has already been reported. One trace per
        // run, not one per observation point; otherwise a truthful
        // message would become noise.
        var unscaledLossUnavailableReported = false;
        for (var step = 1; step <= validatedMaxStepCount; step++)
        {
            var stepPermit = AcquireMutationPermit(request.Input);
            if (!stepPermit.IsSuccess || stepPermit.Value is null)
            {
                return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                    stepPermit.ErrorMessage,
                    stepPermit.ErrorCode));
            }

            using (stepPermit.Value)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                        "Cancelled.",
                        "CANCELLED"));
                }

                try
                {
                    OptimizerMutationSinkObserver.Value?.Invoke(
                        preparedInputs,
                        batches);
                    cancellationToken.ThrowIfCancellationRequested();
                    preparation?.Disarm();
                    lastMetrics = trainer.StepVector(batches, step);
                }
                catch (DpoMutationAdmissionException exception)
                {
                    return Task.FromResult(OperationResult<
                        LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                            "A live DPO mutation admission is required.",
                            exception.ErrorCode));
                }
                stepsTaken = step;
                // Check order is preserved: first whether it is an observation
                // point, then whether the monitor exists, and only then
                // the convergence question itself. At a zero threshold there is no monitor,
                // so no question is asked; at any other threshold the monitor exists, and
                // the condition has exactly the same meaning as before.
                if (step % windowSteps == 0 && monitor is not null)
                {
                    // FIX-MEASURER-03: the guard compares only unscaled loss
                    // against a FIXED threshold. The ordinary `Loss` field in the
                    // vector path is multiplied by training-vector density
                    // on the exact-pair branch, while rewards, margin, and accuracy are not.
                    // The threshold therefore previously depended on vector density, a
                    // data property rather than training progress. The new field
                    // is accumulated row by row before individual scaling, identically on
                    // both branches, so the threshold no longer depends on
                    // density. The previous field is no longer read here at all and
                    // has not been changed.
                    var comparableLoss = lastMetrics.UnscaledLoss;
                    if (comparableLoss is null)
                    {
                        // An empty field means "not computed," NOT zero: an earlier
                        // code version could have written such a receipt. Stopping
                        // on an incomparable number is worse than consuming the declared
                        // step budget, so the decision is stated once per
                        // run and training continues. There is no silent zero here,
                        // nor must there be one.
                        if (!unscaledLossUnavailableReported)
                        {
                            unscaledLossUnavailableReported = true;
                            System.Diagnostics.Trace.TraceWarning(
                                "CapabilityTraining DPO convergence check is skipped for this run: " +
                                "the step receipt carries no unscaled loss, so there is no value " +
                                "comparable to the fixed threshold. An absent value is not zero, " +
                                "and stopping on an incomparable number would be worse than " +
                                "running the declared budget, so the loop runs the full step " +
                                "budget of {0} steps instead.",
                                validatedMaxStepCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        }
                    }
                    else if (monitor.ShouldStop(comparableLoss.Value))
                    {
                        break;
                    }
                }
            }
        }

        var postStepOptimizerState = trainer.ExportOptimizerState();
        if (postStepOptimizerState.Step <= 0)
        {
            return Task.FromResult(OperationResult<
                LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "The DPO trainer did not expose a post-step optimizer state.",
                "DPO_OPTIMIZER_STATE_EXPORT_FAILED"));
        }
        var postStepOptimizerStateIdentity =
            CreateOptimizerStateIdentity(postStepOptimizerState);

        if (ForceReferenceValidationFailure.Value?.Invoke() == true ||
            !FullStateMatchesSnapshot(
                request.Input.ReferenceModel,
                referenceCapture.Value!))
        {
            return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
                "The frozen DPO reference changed during optimization.",
                "DPO_REFERENCE_MUTATED"));
        }

        // Collect generated metric files.
        var metricFiles = Directory.Exists(request.Input.CheckpointDirectory)
            ? Directory.GetFiles(request.Input.CheckpointDirectory, "dpo_step_*.json").OrderBy(path => path, StringComparer.Ordinal).ToArray()
            : [];

        // Build the teaching result.
        var trainingTimeMs = (long)(DateTimeOffset.UtcNow - started).TotalMilliseconds;
        var output = new LogicalDpoTrainingResult(
            preparedInputs.Count,
            DpoStepCount: stepsTaken,
            adapters.Count,
            // FIX-REPORT-READER-01: absence is no longer converted to zero
            // here. If there is no last-step receipt, the report receives
            // absence rather than zero; the field is optional precisely for this.
            // Previously, both absent numbers became zero, and the report
            // claimed a measured fact that nobody had measured.
            // Reachability of this state has been measured and is explicitly stated: step count
            // is validated in the one-to-five range before entering the loop; the loop
            // always executes at least one step, and a step either assigns
            // a receipt or returns refusal without reaching here. Thus absence is currently
            // UNREACHABLE on the production path, which does not invalidate this change:
            // it removes a falsehood that a future reader would inherit,
            // not a currently observed number; for example, a reader
            // allowing a zero-step budget or assembling a report from partially
            // read receipts. The contract must be truthful before such a
            // reader appears, not afterward.
            lastMetrics?.Loss,
            lastMetrics?.Accuracy,
            trainingTimeMs,
            metricFiles,
            [
                "01.Tokenizer:BpeTokenizer",
                "03.TransformerModel:LlmModel",
                "10.LoRA:LoraApplicator",
                "11.DPO:DpoTrainer",
                "11.DPO:DpoTrainer.StepVector",
                "23.SemanticCompilerAdapter:TrainingVectorBuilder"
            ],
            postStepOptimizerState,
            postStepOptimizerStateIdentity,
            trainer.OptimizerSettings,
            postStepRandomState);

        // Wrap the teaching result in the logical-unit envelope.
        var result = new LogicalUnitResult<LogicalDpoTrainingResult>(
            request.UnitId,
            request.UnitRole,
            request.DomainTag,
            output,
            0.90,
            ["LEARNING", "DPO"],
            [DomainTag],
            metricFiles,
            []);

        return Task.FromResult(OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Ok(result));
        }
    }

    private static OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>> PreparationRollbackFailure(
        string primaryCause, IReadOnlyList<Exception> failures)
    {
        if (!failures.All(LogicalDpoExceptionBoundary.ShouldNormalize))
            throw new AggregateException("DPO_PREPARATION_ROLLBACK_FAILED",
                new[] { new InvalidOperationException(primaryCause) }.Concat(failures));
        return OperationResult<LogicalUnitResult<LogicalDpoTrainingResult>>.Fail(
            $"Primary preparation failure: {primaryCause}; rollback failures: " +
            string.Join(" | ", failures.Select(static failure => failure.ToString())),
            "DPO_PREPARATION_ROLLBACK_FAILED");
    }

    // Private and lease-scoped: no directory creation, topology reconstruction or
    // ownership cleanup is permitted here. Saved gradient buffers need their own
    // content copies because callers can retain them after reference.Grad is cleared.
    private sealed class PreparedContinuationTransaction
    {
        private readonly PreparedModelSnapshot _policy;
        private readonly PreparedModelSnapshot _reference;
        private DpoTrainer? _trainer;
        private AdamWPortableState? _optimizer;
        private bool _armed = true;

        internal PreparedContinuationTransaction(
            LogicalDpoTrainingRequest input, LoraConfig config,
            LogicalDpoAdapterSeedAuthority authority,
            IReadOnlyList<LoraLinear> policyAdapters,
            IReadOnlyList<LoraLinear> referenceAdapters)
        {
            var identityAuthority = new LoraPairRandomSeedAuthority(
                authority.RootInitializationSeed, authority.PolicyDropoutStreamDomain,
                authority.ReferenceDropoutStreamDomain);
            var identity = new LlmModelRandomStateIdentity(
                LoraRandomStateIdentity.ComputeTopologySha256(input.PolicyModel.Config, config, identityAuthority),
                LoraRandomStateIdentity.ComputeLoraConfigurationSha256(config, identityAuthority));
            _policy = Capture(input.PolicyModel, policyAdapters, authority.PolicyDropoutStreamDomain);
            _reference = Capture(input.ReferenceModel, referenceAdapters, authority.ReferenceDropoutStreamDomain);

            PreparedModelSnapshot Capture(LlmModel model, IReadOnlyList<LoraLinear> adapters, string role)
                => new(model, identity, adapters, () => LoraApplicator.ValidateSeededApplicationProvenance(
                    model, config, (block, projection) => LoraAdapterRandomSeedDerivation.Derive(
                        authority.RootInitializationSeed, block, projection, role)));
        }

        internal void AttachTrainer(DpoTrainer trainer)
        {
            var optimizer = trainer.ExportOptimizerState();
            _trainer = trainer;
            _optimizer = optimizer;
        }

        internal void Disarm() => _armed = false;

        internal IReadOnlyList<Exception> Rollback()
        {
            var failures = new List<Exception>();
            if (!_armed)
                return failures;
            _armed = false;
            // Each owner is attempted even if an earlier owner cannot be restored.
            Attempt(() =>
            {
                if (_trainer is not null && !_trainer.TryRestorePreparationOptimizerState(_optimizer))
                    throw new InvalidOperationException("DPO_PREPARATION_OPTIMIZER_ROLLBACK_FAILED");
            });
            Attempt(_policy.RestoreValuesAndTopology);
            Attempt(_reference.RestoreValuesAndTopology);
            Attempt(_policy.RestoreRandomState);
            Attempt(_reference.RestoreRandomState);
            _trainer = null;
            return failures;

            void Attempt(Action restore)
            {
                try { restore(); }
                // Collected, not swallowed: the boundary preserves the primary
                // cause and refuses normalization of cancellation/fatal graphs.
                catch (Exception exception)
                { failures.Add(exception); }
            }
        }
    }

    private sealed class PreparedModelSnapshot
    {
        private readonly LlmModel _model;
        private readonly LlmModelRandomStateIdentity _identity;
        private readonly LlmModelRandomStateSnapshot _random;
        private readonly LoraLinear[] _adapters;
        private readonly Func<IReadOnlyList<LoraLinear>> _validateAdapters;
        private readonly PreparedParameterSnapshot[] _parameters;

        internal PreparedModelSnapshot(LlmModel model, LlmModelRandomStateIdentity identity,
            IReadOnlyList<LoraLinear> adapters, Func<IReadOnlyList<LoraLinear>> validateAdapters)
        {
            _model = model;
            _identity = identity;
            _adapters = adapters.ToArray();
            _validateAdapters = validateAdapters;
            _parameters = model.GetCheckpointParameterEntries().Select(static entry =>
                new PreparedParameterSnapshot(entry)).ToArray();
            _random = model.CaptureRandomState(identity.TopologySha256, identity.LoraConfigurationSha256, 0);
        }

        internal void RestoreValuesAndTopology()
        {
            // Restore the saved objects even if topology verification will report
            // an invariant violation; never rebind parameters/adapters to hide it.
            foreach (var parameter in _parameters)
                parameter.Restore();
            var current = _model.GetCheckpointParameterEntries();
            if (current.Count != _parameters.Length || current.Where((entry, index) =>
                    !_parameters[index].Matches(entry)).Any() ||
                !_validateAdapters().SequenceEqual(_adapters, ReferenceEqualityComparer.Instance))
                throw new InvalidOperationException("DPO_PREPARATION_TOPOLOGY_ROLLBACK_FAILED");
        }

        internal void RestoreRandomState() => _model.RestoreRandomState(_random, _identity);
    }

    private sealed class PreparedParameterSnapshot
    {
        private readonly LlmCheckpointParameterEntry _entry;
        private readonly Tensor _value;
        private readonly TensorStorage _storage;
        private readonly float[] _data;
        private readonly float[] _contents;
        private readonly int[] _shape;
        private readonly bool _requiresGrad;
        private readonly Tensor? _gradient;
        private readonly TensorStorage? _gradientStorage;
        private readonly float[]? _gradientData;
        private readonly float[]? _gradientContents;

        internal PreparedParameterSnapshot(LlmCheckpointParameterEntry entry)
        {
            _entry = entry;
            _value = entry.Parameter.Value;
            _storage = _value.Storage;
            _data = _value.Data;
            _contents = _data.ToArray();
            _shape = _value.Shape.Dimensions.ToArray();
            _requiresGrad = _value.RequiresGrad;
            _gradient = _value.Grad;
            _gradientStorage = _gradient?.Storage;
            _gradientData = _gradient?.Data;
            _gradientContents = _gradientData?.ToArray();
        }

        internal void Restore()
        {
            Array.Copy(_contents, _data, _contents.Length);
            if (_gradientData is not null)
                Array.Copy(_gradientContents!, _gradientData, _gradientData.Length);
            _value.RequiresGrad = _requiresGrad;
            _value.Grad = _gradient;
        }

        internal bool Matches(LlmCheckpointParameterEntry entry)
            => entry.Key == _entry.Key && ReferenceEquals(entry.Parameter, _entry.Parameter) &&
                ReferenceEquals(entry.Parameter.Value, _value) && ReferenceEquals(_value.Storage, _storage) &&
                ReferenceEquals(_value.Data, _data) && _value.Shape.Dimensions.SequenceEqual(_shape) &&
                ReferenceEquals(_gradient?.Storage, _gradientStorage) &&
                ReferenceEquals(_gradient?.Data, _gradientData);
    }

    private static OperationResult<IDisposable> AcquireMutationPermit(
        LogicalDpoTrainingRequest input)
    {
        try { ValidateExactPreparation(input); }
        catch (DpoMutationAdmissionException exception)
        { return OperationResult<IDisposable>.Fail(exception.Message, exception.ErrorCode); }
        if (input.AdmissionCapabilities is null)
        {
            return OperationResult<IDisposable>.Fail(
                "A server-issued logical capability training admission bundle is required.",
                LogicalCapabilityTrainingAdmissionCapabilities.RequiredErrorCode);
        }

        var permit = input.AdmissionCapabilities.AcquireMutationPermit();
        if (!permit.IsSuccess)
            return permit;
        if (permit.Value is null)
        {
            return OperationResult<IDisposable>.Fail(
                "The DPO mutation permit was not issued.",
                "DPO_MUTATION_PERMIT_REQUIRED");
        }

        try { ValidateExactPreparation(input); }
        catch (DpoMutationAdmissionException exception)
        {
            permit.Value.Dispose();
            return OperationResult<IDisposable>.Fail(exception.Message, exception.ErrorCode);
        }
        return permit;
    }

    private static void ValidateExactPreparation(LogicalDpoTrainingRequest input)
    {
        if (input.MaterialVersion != DpoExactPairMaterial.Version) return;
        DpoProjectLoraRecipient.RequirePreparedPolicy(input.PolicyModel, input.LoraConfig ?? new LoraConfig());
        if (input.OptimizerStateToRestore is not null)
        {
            if (input.ContinuationProof is null) DpoExecutionProfile.Mismatch();
            input.ContinuationProof!.RequireMatches(input.OptimizerStateToRestore, input.RandomStateToRestore);
        }
    }

    public static OperationResult<LogicalDpoPreparedExecution>
        PrepareExecution(
            LogicalDpoPreferenceExample[]? preferences,
            BpeTokenizer? tokenizer,
            string materialVersion = DpoExactPairMaterial.LegacyVersion)
    {
        if (preferences is null || tokenizer is null ||
            preferences.Length is 0 or > MaximumPreferenceCount ||
            materialVersion is not (DpoExactPairMaterial.LegacyVersion or DpoExactPairMaterial.Version))
        {
            return InvalidPreparedExecution();
        }

        try
        {
            var prepared = new LogicalDpoPreparedOptimizerInput[
                preferences.Length];
            long aggregateTextBytes = 0;
            long aggregateVectorLength = 0;
            // The snapshot reference lives only in this call. Declaring it does not copy the tokenizer.
            DpoExactPairMaterial.FrozenTokenizerSnapshot? invocationSnapshot = null;
            for (var index = 0; index < preferences.Length; index++)
            {
                var preference = preferences[index];
                if (preference is null ||
                    !TryAccumulateBoundedUtf8Bytes(
                        preference.Prompt,
                        ref aggregateTextBytes) ||
                    !TryAccumulateBoundedUtf8Bytes(
                        preference.Chosen,
                        ref aggregateTextBytes) ||
                    !TryAccumulateBoundedUtf8Bytes(
                        preference.Rejected,
                        ref aggregateTextBytes))
                {
                    return InvalidPreparedExecution();
                }

                if (!TryGetDefinedPairAuthors(
                        preference,
                        out _,
                        out _))
                {
                    return InvalidPreparedExecution();
                }

                var sourceVector = preference.TeachingVector;
                if (sourceVector is null)
                    sourceVector = TrainingVectorBuilder.Build(preference.Prompt);
                if (sourceVector is null ||
                    sourceVector.Length is 0 or > MaximumTeachingVectorLength ||
                    aggregateVectorLength + sourceVector.Length >
                        MaximumAggregateTeachingVectorLength)
                {
                    return InvalidPreparedExecution();
                }

                var vector = new float[sourceVector.Length];
                for (var vectorIndex = 0;
                     vectorIndex < sourceVector.Length;
                     vectorIndex++)
                {
                    var value = sourceVector[vectorIndex];
                    if (!float.IsFinite(value))
                        return InvalidPreparedExecution();
                    vector[vectorIndex] = value;
                }
                aggregateVectorLength += vector.Length;

                var ownedPreference = preference with
                {
                    TeachingVector = vector
                };
                prepared[index] = new LogicalDpoPreparedOptimizerInput(
                    ownedPreference.Prompt,
                    ownedPreference.Chosen,
                    ownedPreference.Rejected,
                    new DpoVectorBatch(
                        BuildBatch(tokenizer, ownedPreference, materialVersion, ref invocationSnapshot),
                        vector,
                        1f));
            }

            return OperationResult<LogicalDpoPreparedExecution>.Ok(
                new LogicalDpoPreparedExecution(prepared, materialVersion));
        }
        catch (DpoMutationAdmissionException exception)
        {
            return OperationResult<LogicalDpoPreparedExecution>.Fail(exception.Message, exception.ErrorCode);
        }
        catch (Exception exception)
            when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
        {
            return InvalidPreparedExecution();
        }
    }

    private static bool TryAccumulateBoundedUtf8Bytes(
        string? text,
        ref long aggregateTextBytes)
    {
        if (text is null)
            return false;

        var byteCount = Encoding.UTF8.GetByteCount(text);
        if (byteCount > MaximumPreferenceTextUtf8Bytes ||
            aggregateTextBytes + byteCount >
                MaximumAggregatePreferenceTextUtf8Bytes)
        {
            return false;
        }

        aggregateTextBytes += byteCount;
        return true;
    }

    private static bool TryGetDefinedPairAuthors(
        LogicalDpoPreferenceExample preference,
        out DpoPairSideAuthorKind chosenAuthor,
        out DpoPairSideAuthorKind rejectedAuthor)
    {
        chosenAuthor = default;
        rejectedAuthor = default;
        if (!preference.ChosenAuthorKind.HasValue ||
            !preference.RejectedAuthorKind.HasValue)
        {
            return false;
        }

        chosenAuthor = preference.ChosenAuthorKind.Value;
        rejectedAuthor = preference.RejectedAuthorKind.Value;
        return Enum.IsDefined(typeof(DpoPairSideAuthorKind), chosenAuthor) &&
               Enum.IsDefined(typeof(DpoPairSideAuthorKind), rejectedAuthor);
    }

    private static OperationResult<LogicalDpoPreparedExecution>
        InvalidPreparedExecution()
        => OperationResult<LogicalDpoPreparedExecution>.Fail(
            "DPO preference rows, UTF-8 text, or teaching vectors are invalid or exceed the supported bounds.",
            PreferenceBoundsInvalidErrorCode);

    private static OperationResult<ValidatedParentArtifacts?> OpenAndValidateParentArtifacts(
        LogicalDpoTrainingRequest input)
    {
        var hasParentCheckpoint = !string.IsNullOrWhiteSpace(input.ParentPolicyCheckpointPath);
        if (!hasParentCheckpoint)
        {
            return input.ParentProvenance is null
                ? OperationResult<ValidatedParentArtifacts?>.Ok(null)
                : OperationResult<ValidatedParentArtifacts?>.Fail(
                    "Parent DPO provenance is invalid or does not match the supplied artifacts.",
                    "DPO_PARENT_PROVENANCE_INVALID");
        }

        var provenance = input.ParentProvenance;
        if (provenance is null)
        {
            return OperationResult<ValidatedParentArtifacts?>.Fail(
                "Parent DPO provenance is required for continued training.",
                "DPO_PARENT_PROVENANCE_REQUIRED");
        }

        var provenanceLora = RuntimeProvenance.CanonicalizeLora(provenance.ParentLoraConfig);
        var requestLora = RuntimeProvenance.CanonicalizeLora(input.LoraConfig ?? new LoraConfig());
        if (!RuntimeProvenance.IsValidModelConfig(provenance.ParentConfig)
            || provenance.ParentConfig != input.PolicyModel.Config
            || provenance.ParentConfig != input.ReferenceModel.Config
            || input.Tokenizer.VocabSize != provenance.ParentConfig.VocabSize
            || string.IsNullOrWhiteSpace(provenance.ParentTokenizerPath)
            || !RuntimeProvenance.IsSha256Hex(provenance.TokenizerSha256)
            || !RuntimeProvenance.IsSha256Hex(provenance.PolicyCheckpointSha256)
            || !RuntimeProvenance.IsSha256Hex(provenance.RuntimeProvenanceSha256)
            || !provenanceLora.IsSuccess
            || !requestLora.IsSuccess
            || !RuntimeProvenance.LoraEquals(provenanceLora.Value!, requestLora.Value!))
        {
            return OperationResult<ValidatedParentArtifacts?>.Fail(
                "Parent DPO provenance is invalid or does not match the supplied artifacts.",
                "DPO_PARENT_PROVENANCE_INVALID");
        }

        HeldRuntimeArtifact? checkpointArtifact = null;
        HeldRuntimeArtifact? tokenizerArtifact = null;
        try
        {
            checkpointArtifact = HeldRuntimeArtifact.Open(input.ParentPolicyCheckpointPath!);
            tokenizerArtifact = HeldRuntimeArtifact.Open(provenance.ParentTokenizerPath);
            tokenizerArtifact.Reset();
            var durableTokenizer = BpeTokenizer.Load(tokenizerArtifact.Stream);
            var liveTokenizerSha256 = input.Tokenizer.ComputeStateSha256();
            var durableTokenizerSha256 = durableTokenizer.ComputeStateSha256();
            var runtimeProvenance = RuntimeProvenance.ComputeSha256(
                provenance.ParentConfig,
                provenanceLora.Value!,
                tokenizerArtifact.Sha256,
                checkpointArtifact.Sha256);
            if (!runtimeProvenance.IsSuccess
                || !RuntimeProvenance.FixedTimeSha256Equals(
                    provenance.PolicyCheckpointSha256,
                    checkpointArtifact.Sha256)
                || !RuntimeProvenance.FixedTimeSha256Equals(
                    provenance.TokenizerSha256,
                    tokenizerArtifact.Sha256)
                || !RuntimeProvenance.FixedTimeSha256Equals(
                    provenance.TokenizerSha256,
                    liveTokenizerSha256)
                || !RuntimeProvenance.FixedTimeSha256Equals(
                    provenance.TokenizerSha256,
                    durableTokenizerSha256)
                || !RuntimeProvenance.FixedTimeSha256Equals(
                    provenance.RuntimeProvenanceSha256,
                    runtimeProvenance.Value!))
            {
                checkpointArtifact.Dispose();
                tokenizerArtifact.Dispose();
                return OperationResult<ValidatedParentArtifacts?>.Fail(
                    "Parent DPO provenance is invalid or does not match the supplied artifacts.",
                    "DPO_PARENT_PROVENANCE_INVALID");
            }

            return OperationResult<ValidatedParentArtifacts?>.Ok(
                new ValidatedParentArtifacts(
                    checkpointArtifact,
                    tokenizerArtifact,
                    provenanceLora.Value!,
                    durableTokenizer,
                    provenance.TokenizerSha256));
        }
        catch (Exception exception)
            when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
        {
            checkpointArtifact?.Dispose();
            tokenizerArtifact?.Dispose();
            return OperationResult<ValidatedParentArtifacts?>.Fail(
                "Parent DPO provenance is invalid or does not match the supplied artifacts.",
                "DPO_PARENT_PROVENANCE_INVALID");
        }
    }

    private sealed class ValidatedParentArtifacts : IDisposable
    {
        internal ValidatedParentArtifacts(
            HeldRuntimeArtifact policyCheckpoint,
            HeldRuntimeArtifact tokenizer,
            LoraConfig canonicalLoraConfig,
            BpeTokenizer durableTokenizer,
            string tokenizerSha256)
        {
            PolicyCheckpoint = policyCheckpoint;
            Tokenizer = tokenizer;
            CanonicalLoraConfig = new LoraConfig
            {
                Rank = canonicalLoraConfig.Rank,
                Alpha = canonicalLoraConfig.Alpha,
                Dropout = canonicalLoraConfig.Dropout,
                TargetModules = canonicalLoraConfig.TargetModules.ToArray()
            };
            DurableTokenizer = durableTokenizer;
            TokenizerSha256 = tokenizerSha256;
        }

        internal HeldRuntimeArtifact PolicyCheckpoint { get; }
        internal HeldRuntimeArtifact Tokenizer { get; }
        internal LoraConfig CanonicalLoraConfig { get; }
        internal BpeTokenizer DurableTokenizer { get; }
        private string TokenizerSha256 { get; }

        internal bool MatchesCurrentCallerIdentity(
            LoraConfig currentLoraConfig,
            BpeTokenizer currentTokenizer)
        {
            var canonicalCurrentLora = RuntimeProvenance.CanonicalizeLora(currentLoraConfig);
            return canonicalCurrentLora.IsSuccess
                   && RuntimeProvenance.LoraEquals(
                       CanonicalLoraConfig,
                       canonicalCurrentLora.Value!)
                   && RuntimeProvenance.FixedTimeSha256Equals(
                       TokenizerSha256,
                       currentTokenizer.ComputeStateSha256());
        }

        public void Dispose()
        {
            Tokenizer.Dispose();
            PolicyCheckpoint.Dispose();
        }
    }

    private static OperationResult<DpoTrainer> CreateDpoTrainer(
        LogicalDpoTrainingRequest input,
        LoraConfig loraConfig,
        LogicalDpoAdapterSeedAuthority? seedAuthority,
        bool randomStateRequired,
        Action<DpoTrainingPublicationBundle>? publicationBundleObserver,
        IReadOnlyList<LoraLinear> adapters,
        DpoBatch actualBatch)
    {
        try
        {
            Func<int, LlmModelRandomStateSnapshot>? captureRandomState = null;
            Action<LlmModelRandomStateSnapshot>? restoreRandomState = null;
            if (randomStateRequired && seedAuthority is not null)
            {
                var authority = new LoraPairRandomSeedAuthority(
                    seedAuthority.RootInitializationSeed,
                    seedAuthority.PolicyDropoutStreamDomain,
                    seedAuthority.ReferenceDropoutStreamDomain);
                var topologyHash = LoraRandomStateIdentity.ComputeTopologySha256(
                    input.PolicyModel.Config,
                    loraConfig,
                    authority);
                var loraConfigurationHash =
                    LoraRandomStateIdentity.ComputeLoraConfigurationSha256(
                        loraConfig,
                        authority);
                captureRandomState = step => input.PolicyModel.CaptureRandomState(
                    topologyHash,
                    loraConfigurationHash,
                    step);
                var expectedIdentity = new LlmModelRandomStateIdentity(
                    topologyHash,
                    loraConfigurationHash);
                restoreRandomState = state => input.PolicyModel.RestoreRandomState(
                    state,
                    expectedIdentity);
            }
            var publicationObserver = input.TryAcceptArtifactOwnership is null &&
                                      input.PersistPublicationBundle is null &&
                                      input.BeforePolicyFinalMove is null &&
                                      input.PublicationFailed is null
                ? null
                : new DpoTrainerPublicationObserver
                {
                    TryAcceptArtifactOwnership = input.TryAcceptArtifactOwnership,
                    // The repository-owned executor owns the in-flight policy and
                    // metrics artifacts until the whole step commits. Enabling
                    // custody tracking here lets DpoTrainer remove only the
                    // artifacts created by this publication when state
                    // readback or a later final move fails.
                    ArtifactOwnershipProven = input.TryAcceptArtifactOwnership is null
                        ? _ => { }
                        : null,
                    BeforePolicyFinalMove = bundle =>
                    {
                        input.PersistPublicationBundle?.Invoke(bundle);
                        input.BeforePolicyFinalMove?.Invoke(bundle);
                        publicationBundleObserver?.Invoke(bundle);
                    },
                    PublicationFailed = input.PublicationFailed
                };
            if (input.MaterialVersion == DpoExactPairMaterial.Version)
            {
                var recipient = DpoProjectLoraRecipient.Capture(input.PolicyModel, input.ReferenceModel, adapters, loraConfig);
                var profile = DpoExecutionProfile.Capture(actualBatch, recipient.Bindings);
                return OperationResult<DpoTrainer>.Ok(DpoTrainer.CreateForProjectLora(input.PolicyModel, input.ReferenceModel,
                    input.CheckpointDirectory, input.AdmissionCapabilities!.DpoTrainerMutationAdmissionCapability,
                    recipient, profile, input.ContinuationProof, publicationObserver, captureRandomState, restoreRandomState));
            }
            // Project recipient for the two branches that previously trained without an address.
            //
            // What was broken. Both branches below hold a weight-mutation capability WITH a declared
            // owner but supplied no training recipient. There was therefore nothing against which to compare
            // the declared owner, and the updater stepped over ALL parameters
            // of the supplied model: the lesson reached whichever model was passed in, not the project
            // that requested it.
            //
            // What changed. Capture the recipient in exactly the same way as for exact
            // material above: from the trainable model, frozen reference, adapter set, and
            // adapter configuration. This does not change the parameter set: applying adapters
            // removes gradients from all base parameters, so "all parameters requiring gradients" and
            // "recipient bindings" are the same set. Only one thing changes: the
            // set now has a verifiable address.
            //
            // The prepared-continuation branch does NOT receive a recipient and is untouched here,
            // yet it still has an address.
            //
            // Why there is no recipient. Recipient capture checks the live trainable-model
            // and frozen-reference objects against its full set of conditions; for this branch's models,
            // it refuses with the named "recipient invalid" code. Inventing a recipient
            // is forbidden, as is weakening the trainer's refusal, so the branch remains exactly
            // as it was: gradient shape, directory creation time, and continuation
            // proof are unchanged here.
            //
            // Why it still has an address. The trainer fingerprints the weight set actually
            // being modified in two ways; without a recipient, it uses the live identities
            // of the trainable model's very parameters that require gradients. This branch therefore
            // passes for its own project and refuses a different project's model with the named owner-accounting
            // code; address checking exists without needing a recipient.
            if (input.SeededTopologyPreparedByRepositoryStart)
                return OperationResult<DpoTrainer>.Ok(DpoTrainer.CreateForPreparedContinuation(
                    input.PolicyModel, input.ReferenceModel, input.CheckpointDirectory,
                    input.AdmissionCapabilities!.DpoTrainerMutationAdmissionCapability,
                    DpoTrainer.DefaultLearningRate, publicationObserver, captureRandomState, restoreRandomState));

            // An empty adapter set is a valid case, and no recipient is invented here.
            // Adapter application returns an empty set when the target-submodule list is empty
            // (`10.LoRA/LoraApplicator.cs`), and no recipient exists for an empty set. In that case,
            // the whole model is trained and the branch remains unchanged. It is not left without
            // an address: the trainer uses live identities of parameters requiring gradients, here
            // the entire model, and checks the declared owner against them.
            if (adapters.Count != 0)
            {
                // Capture the recipient in exactly the same way as for exact material:
                // from the trainable model, frozen reference, adapter set, and adapter configuration.
                var ownedRecipient = DpoProjectLoraRecipient.Capture(
                    input.PolicyModel, input.ReferenceModel, adapters, loraConfig);

                // The ordinary branch with a named recipient uses the same internal factory as
                // exact material. No execution profile is invented here: this branch has never had
                // a profile, so pass null; execution identity
                // remains the same full input. Reference-answer caching is disabled: this branch did not
                // use it, and adding an address must not itself change training.
                return OperationResult<DpoTrainer>.Ok(DpoTrainer.CreateForProjectLora(
                    input.PolicyModel, input.ReferenceModel, input.CheckpointDirectory,
                    input.AdmissionCapabilities!.DpoTrainerMutationAdmissionCapability,
                    ownedRecipient, profile: null, input.ContinuationProof, publicationObserver,
                    captureRandomState, restoreRandomState, referenceScoreCacheCapacity: 0,
                    // The input version is unchanged: full input, as this branch used before.
                    inputVersion: DpoExecutionProfile.FullSequenceInputVersion,
                    // Create the results directory IMMEDIATELY during construction, exactly when
                    // the admitted public constructor previously used by this branch
                    // created it. Giving the lesson an address does not change when the
                    // directory appears on disk.
                    deferCheckpointDirectory: false));
            }

            // Empty adapter set: no recipient, the branch remains exactly as before, and
            // the trainer computes the lesson address from parameters requiring gradients.
            return OperationResult<DpoTrainer>.Ok(new DpoTrainer(
                input.PolicyModel,
                input.ReferenceModel,
                input.CheckpointDirectory,
                input.AdmissionCapabilities!.DpoTrainerMutationAdmissionCapability,
                learningRate: DpoTrainer.DefaultLearningRate,
                publicationObserver: publicationObserver,
                captureRandomState: captureRandomState,
                restoreRandomState: restoreRandomState));
        }
        catch (DpoMutationAdmissionException exception)
        {
            return OperationResult<DpoTrainer>.Fail(
                "A live DPO mutation admission is required.",
                exception.ErrorCode);
        }
        catch (Exception exception)
            when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
        {
            return OperationResult<DpoTrainer>.Fail(
                "DPO trainer could not be initialized.",
                "DPO_TRAINER_INITIALIZATION_FAILED");
        }
    }

    private static LogicalDpoTrainingOptimizerStateIdentity
        CreateOptimizerStateIdentity(AdamWPortableState state)
    {
        var bytes = state.ToBytes();
        return new LogicalDpoTrainingOptimizerStateIdentity(
            state.FormatVersion,
            state.Step,
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            bytes.LongLength);
    }

    private static OperationResult<bool> ValidateSeededPolicyReferenceCompatibility(
        LlmModel policy,
        LlmModel reference,
        bool topologyPreparedByRepositoryStart = false)
    {
        if (ReferenceEquals(policy, reference))
        {
            return OperationResult<bool>.Fail(
                "Policy and reference must be distinct model instances.",
                "DPO_REFERENCE_STORAGE_SHARED");
        }

        if (policy.Config != reference.Config)
        {
            return OperationResult<bool>.Fail(
                "Policy and reference model configurations must match exactly.",
                "DPO_REFERENCE_CONFIG_MISMATCH");
        }

        try
        {
            var policyEntries = policy.GetCheckpointParameterEntries();
            var referenceEntries = reference.GetCheckpointParameterEntries();
            if (policyEntries.Count != policy.Parameters().Count() ||
                referenceEntries.Count != reference.Parameters().Count() ||
                // Fresh attachment requires adapter-free models. A repository
                // continuation already contains adapters; its exact seeded
                // topology is verified below before any update. In both routes
                // compare the complete pair and each key/shape/storage owner.
                (!topologyPreparedByRepositoryStart &&
                    (policyEntries.Count != policy.BaseParameters.Count ||
                     referenceEntries.Count != reference.BaseParameters.Count)) ||
                policy.BaseParameters.Count != reference.BaseParameters.Count ||
                policyEntries.Count != referenceEntries.Count)
            {
                return OperationResult<bool>.Fail(
                    "Policy and reference full parameter counts do not match.",
                    "DPO_REFERENCE_PROVENANCE_MISMATCH");
            }

            // Independence is across the complete models, not only matching keys.
            var policyStorage = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (var entry in policyEntries)
            {
                policyStorage.Add(entry.Parameter);
                policyStorage.Add(entry.Parameter.Value);
                policyStorage.Add(entry.Parameter.Value.Storage);
                policyStorage.Add(entry.Parameter.Value.Data);
            }

            var uniqueKeys = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < policyEntries.Count; index++)
            {
                var sourceEntry = policyEntries[index];
                var destinationEntry = referenceEntries[index];
                if (!uniqueKeys.Add(sourceEntry.Key) ||
                    !string.Equals(
                        sourceEntry.Key,
                        destinationEntry.Key,
                        StringComparison.Ordinal))
                {
                    return OperationResult<bool>.Fail(
                        "Policy and reference parameter keys or ordering do not match.",
                        "DPO_REFERENCE_PROVENANCE_MISMATCH");
                }

                var source = sourceEntry.Parameter;
                var destination = destinationEntry.Parameter;
                if (policyStorage.Contains(destination) ||
                    policyStorage.Contains(destination.Value) ||
                    policyStorage.Contains(destination.Value.Storage) ||
                    policyStorage.Contains(destination.Value.Data))
                {
                    return OperationResult<bool>.Fail(
                        "Policy and reference parameter storage must be independent.",
                        "DPO_REFERENCE_STORAGE_SHARED");
                }

                if (!source.Value.Shape.Dimensions.SequenceEqual(
                        destination.Value.Shape.Dimensions) ||
                    source.Value.Data.Length != destination.Value.Data.Length)
                {
                    return OperationResult<bool>.Fail(
                        "Policy and reference full parameter shapes do not match.",
                        "DPO_REFERENCE_PROVENANCE_MISMATCH");
                }
            }

            return OperationResult<bool>.Ok(true);
        }
        catch (Exception exception)
            when (LogicalDpoExceptionBoundary.ShouldNormalize(exception))
        {
            return OperationResult<bool>.Fail(
                "Policy and reference full parameter counts do not match.",
                "DPO_REFERENCE_PROVENANCE_MISMATCH");
        }
    }

    private static OperationResult<FrozenReferenceSnapshot> CaptureFrozenReferenceState(
        LlmModel policy,
        LlmModel reference,
        bool copyPolicyState)
    {
        if (ReferenceEquals(policy, reference))
        {
            return OperationResult<FrozenReferenceSnapshot>.Fail(
                "Policy and reference must be distinct model instances.",
                "DPO_REFERENCE_STORAGE_SHARED");
        }

        if (policy.Config != reference.Config)
        {
            return OperationResult<FrozenReferenceSnapshot>.Fail(
                "Policy and reference model configurations must match exactly.",
                "DPO_REFERENCE_CONFIG_MISMATCH");
        }

        var policyEntries = policy.GetCheckpointParameterEntries();
        var referenceEntries = reference.GetCheckpointParameterEntries();
        if (policyEntries.Count != policy.Parameters().Count()
            || referenceEntries.Count != reference.Parameters().Count()
            || policyEntries.Count != referenceEntries.Count)
        {
            return OperationResult<FrozenReferenceSnapshot>.Fail(
                "Policy and reference full parameter counts do not match.",
                "DPO_REFERENCE_PROVENANCE_MISMATCH");
        }

        // Prepared continuations must already share the same numeric baseline.
        // Reject before freezing or clearing any gradient on either model.
        if (!copyPolicyState && !FullStatesMatch(policy, reference))
        {
            return OperationResult<FrozenReferenceSnapshot>.Fail(
                "The prepared DPO reference does not match the full step-zero policy.",
                "DPO_REFERENCE_PROVENANCE_MISMATCH");
        }

        var uniqueKeys = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < policyEntries.Count; index++)
        {
            var sourceEntry = policyEntries[index];
            var destinationEntry = referenceEntries[index];
            if (!uniqueKeys.Add(sourceEntry.Key)
                || !string.Equals(sourceEntry.Key, destinationEntry.Key, StringComparison.Ordinal))
            {
                return OperationResult<FrozenReferenceSnapshot>.Fail(
                    "Policy and reference parameter keys or ordering do not match.",
                    "DPO_REFERENCE_PROVENANCE_MISMATCH");
            }

            var source = sourceEntry.Parameter;
            var destination = destinationEntry.Parameter;
            if (ReferenceEquals(source, destination)
                || ReferenceEquals(source.Value, destination.Value)
                || ReferenceEquals(source.Value.Storage, destination.Value.Storage)
                || ReferenceEquals(source.Value.Data, destination.Value.Data))
            {
                return OperationResult<FrozenReferenceSnapshot>.Fail(
                    "Policy and reference parameter storage must be independent.",
                    "DPO_REFERENCE_STORAGE_SHARED");
            }

            if (!source.Value.Shape.Dimensions.SequenceEqual(destination.Value.Shape.Dimensions)
                || source.Value.Data.Length != destination.Value.Data.Length)
            {
                return OperationResult<FrozenReferenceSnapshot>.Fail(
                    "Policy and reference full parameter shapes do not match.",
                    "DPO_REFERENCE_PROVENANCE_MISMATCH");
            }

            if (copyPolicyState)
                Array.Copy(source.Value.Data, destination.Value.Data, source.Value.Data.Length);
            destination.Value.RequiresGrad = false;
            destination.Value.Grad = null;
        }

        if (!FullStatesMatch(policy, reference))
        {
            return OperationResult<FrozenReferenceSnapshot>.Fail(
                "The frozen DPO reference could not be verified against the full step-zero policy.",
                "DPO_REFERENCE_PROVENANCE_MISMATCH");
        }

        return OperationResult<FrozenReferenceSnapshot>.Ok(SnapshotFullState(reference));
    }

    private static bool FullStatesMatch(
        LlmModel expected,
        LlmModel actual)
    {
        var expectedEntries = expected.GetCheckpointParameterEntries();
        var actualEntries = actual.GetCheckpointParameterEntries();
        if (expectedEntries.Count != actualEntries.Count)
            return false;

        for (var parameterIndex = 0; parameterIndex < expectedEntries.Count; parameterIndex++)
        {
            if (!string.Equals(
                    expectedEntries[parameterIndex].Key,
                    actualEntries[parameterIndex].Key,
                    StringComparison.Ordinal))
            {
                return false;
            }

            var expectedData = expectedEntries[parameterIndex].Parameter.Value.Data;
            var actualData = actualEntries[parameterIndex].Parameter.Value.Data;
            if (expectedData.Length != actualData.Length)
                return false;

            for (var valueIndex = 0; valueIndex < expectedData.Length; valueIndex++)
            {
                if (BitConverter.SingleToInt32Bits(expectedData[valueIndex])
                    != BitConverter.SingleToInt32Bits(actualData[valueIndex]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static FrozenReferenceSnapshot SnapshotFullState(LlmModel model)
    {
        var entries = model.GetCheckpointParameterEntries();
        return new FrozenReferenceSnapshot(
            entries.Select(entry => entry.Key).ToArray(),
            entries.Select(entry => entry.Parameter.Value.Data
                .Select(BitConverter.SingleToInt32Bits)
                .ToArray())
                .ToArray());
    }

    private static bool FullStateMatchesSnapshot(
        LlmModel model,
        FrozenReferenceSnapshot snapshot)
    {
        var entries = model.GetCheckpointParameterEntries();
        if (entries.Count != snapshot.Keys.Length
            || entries.Count != snapshot.ParameterBits.Length)
        {
            return false;
        }

        for (var parameterIndex = 0; parameterIndex < entries.Count; parameterIndex++)
        {
            if (!string.Equals(
                    entries[parameterIndex].Key,
                    snapshot.Keys[parameterIndex],
                    StringComparison.Ordinal))
            {
                return false;
            }

            var data = entries[parameterIndex].Parameter.Value.Data;
            var expectedBits = snapshot.ParameterBits[parameterIndex];
            if (data.Length != expectedBits.Length)
                return false;

            for (var valueIndex = 0; valueIndex < data.Length; valueIndex++)
            {
                if (BitConverter.SingleToInt32Bits(data[valueIndex]) != expectedBits[valueIndex])
                    return false;
            }
        }

        return true;
    }

    private sealed record FrozenReferenceSnapshot(
        string[] Keys,
        int[][] ParameterBits);

    private sealed class SeededDpoPreparationException : Exception
    {
        internal SeededDpoPreparationException(
            string message,
            string errorCode)
            : base(message)
            => ErrorCode = errorCode;

        internal string ErrorCode { get; }
    }

    // Convert one preference example into the tensor shape expected by DpoTrainer.
    // The snapshot reference is the one owned by this PrepareExecution call.
    private static DpoBatch BuildBatch(BpeTokenizer tokenizer, LogicalDpoPreferenceExample preference,
        string materialVersion, ref DpoExactPairMaterial.FrozenTokenizerSnapshot? invocationSnapshot)
    {
        if (!TryGetDefinedPairAuthors(
                preference,
                out var chosenAuthor,
                out var rejectedAuthor))
        {
            throw new InvalidOperationException(
                "DPO pair side authors must be defined before tokenization.");
        }

        // Compute the passport from raw Prompt/Chosen/Rejected before Compact: the legal
        // fingerprint must bind to original bytes, not a shortened
        // form created only for stable tokenization.
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            preference.Prompt,
            preference.Chosen,
            preference.Rejected,
            chosenAuthor,
            rejectedAuthor,
            nameof(LogicalDpoTrainingUnit));

        // The test seam sits immediately before Encode: the negative author path must
        // stop at the pair passport before any tokenizer-derived state.
        var tokenizationObserver = BatchTokenizationObserver.Value;
        tokenizationObserver?.Invoke(preference);

        if (materialVersion == DpoExactPairMaterial.Version)
        {
            // An active observer may change the tokenizer, so this pair must not reuse an older copy.
            if (tokenizationObserver is not null)
            {
                // Drop the preparation copy. The next quiet pair will capture the tokenizer as it is then.
                invocationSnapshot = null;
                // The observer path keeps the original one-pair Save and Load.
                return DpoExactPairMaterial.CreateBatch(tokenizer, preference.Prompt,
                    preference.Chosen, preference.Rejected, admitted.Admission);
            }

            // Ordinary exact pairs share the one copy taken for this preparation.
            return DpoExactPairMaterial.CreateBatch(tokenizer, preference.Prompt,
                preference.Chosen, preference.Rejected, admitted.Admission, ref invocationSnapshot);
        }

        // Concatenate prompt and answer so the preference is conditioned on the same A side.
        var chosenIds = tokenizer.Encode($"{Compact(preference.Prompt)} {Compact(preference.Chosen)}");
        var rejectedIds = tokenizer.Encode($"{Compact(preference.Prompt)} {Compact(preference.Rejected)}");

        // Ensure both sequences are non-empty and equal length.
        if (chosenIds.Count == 0)
            chosenIds.Add(0);
        if (rejectedIds.Count == 0)
            rejectedIds.Add(0);

        var length = Math.Max(chosenIds.Count, rejectedIds.Count);
        return new DpoBatch
        {
            ChosenIds = ToTensor(chosenIds, length),
            ChosenMask = ToMask(chosenIds.Count, length),
            RejectedIds = ToTensor(rejectedIds, length),
            RejectedMask = ToMask(rejectedIds.Count, length),
            Admission = admitted.Admission
        };
    }

    // Convert token ids into [1, T] tensor shape.
    private static Tensor ToTensor(IReadOnlyList<int> ids, int length)
    {
        var data = new float[length];
        for (var index = 0; index < length; index++)
            data[index] = index < ids.Count ? ids[index] : 0;

        return new Tensor(data, new TensorShape(1, length));
    }

    // Convert sequence length into an attention mask.
    private static Tensor ToMask(int count, int length)
    {
        var data = new float[length];
        for (var index = 0; index < length; index++)
            data[index] = index < count ? 1f : 0f;

        return new Tensor(data, new TensorShape(1, length));
    }

    // Keep merged batch rows bounded so broad orchestration prompts do not create huge token sequences.
    private static string Compact(string text)
    {
        var compact = string.Join(" ", (text ?? string.Empty)
            .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return compact.Length <= 480 ? compact : compact[..480];
    }
}
