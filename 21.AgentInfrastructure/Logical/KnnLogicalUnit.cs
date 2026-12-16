// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace AgentInfrastructure.Logical;

using AgentInfrastructure;
using System.Diagnostics;
using Tokenizer;
using VectorSearch;

// This record is one supervised example used to teach a KNN-backed logical unit.
public sealed record LogicalKnnTrainingExample<TInput, TOutput>(
    string ExampleId,
    TInput Input,
    TOutput Output,
    string[] PredicateIds,
    string[] DomainTags,
    string[] EvidenceIds);

// This record describes the local learned model created for one logical unit.
public sealed record LogicalKnnModelManifest(
    string UnitId,
    string UnitRole,
    string DomainTag,
    int TrainingExampleCount,
    int VectorDimensions,
    int K,
    double LessonRequestConfidenceThreshold,
    double TrainingTimeMs,
    long ManagedAllocationBytes,
    string TokenizerKind,
    string VectorIndexKind,
    string[] IngredientIds);

// This logical unit is the first learned-unit bridge: BPE tokenisation + predicate features + HNSW KNN inference.
public sealed class KnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>
{
    // The minimum vector width keeps token and predicate tiers separate.
    private const int MinimumVectorDimensions = 16;

    // The stable unit identity returned in LogicalUnitResult.
    private readonly string _unitId;

    // The role slot this learned unit fills.
    private readonly string _unitRole;

    // The domain scope this learned unit serves.
    private readonly string _domainTag;

    // The trained BPE tokenizer from project 01.
    private readonly BpeTokenizer _tokenizer;

    // The HNSW index from project 06.
    private readonly HnswIndex _index;

    // The source examples keyed by example id.
    private readonly Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>> _examples;

    // The text selector converts runtime input into the same learning text used during training.
    private readonly Func<TInput, string> _textSelector;

    // The vector dimensions used by the learned model.
    private readonly int _vectorDimensions;

    // The number of nearest neighbours to inspect.
    private readonly int _k;

    // The confidence floor used when the caller enables confidence gating.
    private readonly double _lessonRequestConfidenceThreshold;

    // Answer-value ownership policy. The same instance is attached to the model
    // owner and applied both when admitting a lesson into memory and whenever
    // an answer is returned externally; otherwise one of the two paths would remain a hole.
    private readonly IKnnAnswerSnapshot<TOutput> _answerSnapshot;

    // Channel-scale policy. One named policy belongs to one trained unit and is
    // applied by BOTH the writer, when a lesson is added to the index, and the
    // reader, when a question is turned into a query. A unit whose two sides used
    // different scales would search a geometry it was never trained in, so the
    // policy is held here once instead of being passed in per call.
    private readonly KnnVectorizationPolicy _vectorizationPolicy;

    // The model manifest exposes the training and ingredient metadata.
    public LogicalKnnModelManifest Manifest { get; }

    private KnnLogicalUnit(
        string unitId,
        string unitRole,
        string domainTag,
        BpeTokenizer tokenizer,
        HnswIndex index,
        Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        KnnVectorizationPolicy vectorizationPolicy,
        int vectorDimensions,
        int k,
        double lessonRequestConfidenceThreshold,
        LogicalKnnModelManifest manifest)
    {
        _unitId = unitId;
        _unitRole = unitRole;
        _domainTag = domainTag;
        _tokenizer = tokenizer;
        _index = index;
        _examples = examples;
        _textSelector = textSelector;
        // The answer-ownership policy lives as long as memory itself.
        _answerSnapshot = answerSnapshot;
        // The channel-scale policy lives as long as memory itself for the same
        // reason: the query of a trained unit must be built on the same geometry
        // its lessons were stored in.
        _vectorizationPolicy = vectorizationPolicy;
        _vectorDimensions = vectorDimensions;
        _k = k;
        _lessonRequestConfidenceThreshold = lessonRequestConfidenceThreshold;
        Manifest = manifest;
    }

    // Train one learned logical unit from labelled examples.
    // The caller supplied no answer-ownership policy, so it is
    // selected by answer type: memory takes a known immutable answer (string, number,
    // enum) without copying. For any other type,
    // NO default policy EXISTS, and training refuses right here,
    // before lesson-set validation, the subword vocabulary, the neighbor
    // index, or returning a trained block externally. Shared-access mode
    // remains available, but the caller must name it through the overload with
    // an explicit policy; it is no longer selected silently, because silent
    // sharing is externally indistinguishable from genuine ownership.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        int vectorDimensions = 64,
        int k = 3,
        double lessonRequestConfidenceThreshold = 0.70)
    {
        // Policy selection occurs in one place: the default resolver returns
        // either a policy for a supported immutable type or
        // a named refusal for any other answer type.
        var defaultSnapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();

        // Return resolver refusal immediately in the same envelope with its
        // own code. This is the earliest possible point: no dataset row
        // has been read, no vocabulary or neighbor index created,
        // no trained block returned externally, and previously trained memory is untouched.
        if (!defaultSnapshot.IsSuccess)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(defaultSnapshot.ErrorMessage, defaultSnapshot.ErrorCode);

        // Training then proceeds exactly as if the policy had
        // been supplied explicitly: there is exactly one answer-admission and answer-return path.
        return Train(
            unitId,
            unitRole,
            domainTag,
            examples,
            textSelector,
            defaultSnapshot.Value!,
            vectorDimensions,
            k,
            lessonRequestConfidenceThreshold);
    }

    // Train one learned logical unit with an explicit answer-ownership policy.
    // This overload is needed for mutable answer types: the policy must create
    // a new top-level object and copy nested collections; otherwise the answer
    // recipient could silently rewrite trained memory.
    //
    // This overload's behavior is unchanged: it still builds the neighbor
    // index with the same three configuration numbers, and all training remains in
    // the single shared body below. The only difference is that the index-creation
    // point is now a separate argument to that shared body.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> Train(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        int vectorDimensions = 64,
        int k = 3,
        double lessonRequestConfidenceThreshold = 0.70)
    {
        // The public path itself specifies how the neighbor index is created: exactly the
        // same neighbors per layer, construction width, and search width as before
        // this change. Nothing changes for product callers.
        //
        // The channel scale is named out loud here as the historical joint norm.
        // Every caller that existed before the policy type keeps exactly the
        // numbers it had: the two channels still share one norm, so the share of
        // similarity a channel wins still follows how many times it fired. The
        // balanced scale is reachable only through the separate entry below.
        return TrainCore(
            unitId,
            unitRole,
            domainTag,
            examples,
            textSelector,
            answerSnapshot,
            vectorDimensions,
            k,
            lessonRequestConfidenceThreshold,
            CreateProductIndex,
            KnnVectorizationPolicy.JointL2V1);
    }

    // Train one learned logical unit on an explicitly named channel-scale policy.
    //
    // Why this is a separate entry and NOT an extra optional argument of Train.
    // An optional argument would let the meaning of the two channels change
    // silently for every existing caller the day somebody edited its default. The
    // policy here is a required argument in the middle of the signature, so a
    // balanced unit can only ever be built by a caller that asked for one by name
    // and accepted its price: the owner card measured the short-string predicate
    // share falling by 9.48 per cent next to the long-string gain.
    //
    // Everything else is the ordinary default training path: the same answer
    // ownership resolver, the same index configuration, the same single training
    // body. Only the channel scale differs, and the chosen policy is then used by
    // both the writer and the reader of this one unit.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> TrainWithVectorizationPolicy(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        KnnVectorizationPolicy vectorizationPolicy,
        int vectorDimensions = 64,
        int k = 3,
        double lessonRequestConfidenceThreshold = 0.70)
    {
        // A caller that reached the named entry without naming a policy contradicts
        // itself, so this is refused instead of quietly falling back to the legacy
        // scale: a silent fallback here is exactly the confusion this entry exists
        // to prevent.
        if (vectorizationPolicy is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(
                "Vectorization policy is required on the named-policy training entry.",
                "VECTORIZATION_POLICY_REQUIRED");

        // Answer ownership is resolved exactly as on the ordinary default path: the
        // channel scale is a separate question from who owns the answer value.
        var defaultSnapshot = KnnAnswerSnapshot.ResolveDefault<TOutput>();

        // A refusal of the ownership resolver returns first, before any dataset row
        // is read and before a vocabulary or an index exists.
        if (!defaultSnapshot.IsSuccess)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(defaultSnapshot.ErrorMessage, defaultSnapshot.ErrorCode);

        // The single training body then runs with the named policy.
        return TrainCore(
            unitId,
            unitRole,
            domainTag,
            examples,
            textSelector,
            defaultSnapshot.Value!,
            vectorDimensions,
            k,
            lessonRequestConfidenceThreshold,
            CreateProductIndex,
            vectorizationPolicy);
    }

    // Train one learned logical unit on an explicitly named channel-scale policy AND an explicitly
    // supplied answer-ownership policy, both at once.
    //
    // Why this entry is needed and why neither neighbour covers it. The entry above names the
    // channel scale but resolves answer ownership by the default resolver, so it cannot serve a
    // mutable answer type. The answer-ownership entry further above takes an explicit snapshot but
    // hard-codes the historical joint norm. A caller that holds BOTH an explicit snapshot and a
    // balanced unit therefore had no public way in, and the one place that needs exactly that is
    // the rebuild of an owner after a correction: it already knows the owner's snapshot and must
    // also keep the owner's channel scale. Without this entry such a rebuild silently returned the
    // owner to the historical geometry, where a long question leaves the predicate channel about a
    // thousandth of the energy and the nearest neighbour is chosen by text length, not by meaning.
    //
    // Nothing else changes. The same answer-ownership contract, the same index configuration, the
    // same single training body, and the chosen scale is then used by both the writer and the
    // reader of this one unit.
    public static OperationResult<KnnLogicalUnit<TInput, TOutput>> TrainWithVectorizationPolicy(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        KnnVectorizationPolicy vectorizationPolicy,
        int vectorDimensions = 64,
        int k = 3,
        double lessonRequestConfidenceThreshold = 0.70)
    {
        // A caller that reached a named-policy entry without naming a policy contradicts itself, so
        // this is refused with the SAME code the neighbouring named entry already uses instead of
        // quietly falling back to the legacy scale.
        if (vectorizationPolicy is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(
                "Vectorization policy is required on the named-policy training entry.",
                "VECTORIZATION_POLICY_REQUIRED");

        // A missing answer-ownership policy is NOT re-checked here on purpose: the single training
        // body below already refuses it by name, and a second copy of that check would be a second
        // place able to drift away from the first.
        return TrainCore(
            unitId,
            unitRole,
            domainTag,
            examples,
            textSelector,
            answerSnapshot,
            vectorDimensions,
            k,
            lessonRequestConfidenceThreshold,
            CreateProductIndex,
            vectorizationPolicy);
    }

    // The single place in the project specifying the neighbor index's three configuration
    // numbers: neighbors per layer, beam width when adding a lesson, and beam
    // width when reading. Previously, they appeared directly in the public training path, while
    // the transfer check repeated them as its own constants. Independent
    // verification measured the problem: changing the public path's numbers passed
    // both checks unnoticed because the check built its index from
    // its own copy of the numbers. That copy is now gone: product and check obtain the index
    // here, so there is no longer a source of divergence. The values are unchanged.
    internal static HnswIndex CreateProductIndex() =>
        new(m: 8, efConstruction: 64, efSearch: 32);

    // Train a unit with an externally supplied neighbor-index creation point.
    //
    // Why this entry exists. The check must save and reopen
    // THE VERY SAME index trained by public logic, not a reconstruction:
    // otherwise it would check different memory from the one answering in the product. The factory gives
    // this index to the caller before training, after which
    // normal training populates it. Search, cosine, and training semantics are not replaced; no second
    // training body or competing entry appears. This entry is exposed
    // only to the test assembly, in the same way as the trained-memory
    // carrier comparison below in this file is already exposed.
    internal static OperationResult<KnnLogicalUnit<TInput, TOutput>> TrainWithIndexFactory(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        int vectorDimensions,
        int k,
        double lessonRequestConfidenceThreshold,
        Func<HnswIndex> indexFactory)
    {
        // Check for a missing factory BEFORE training: without an index-creation
        // point, training has nothing to use. This violates the call contract rather than being a training
        // outcome. Refusal uses the same shared envelope as other refusals.
        if (indexFactory is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Index factory is required.", "INDEX_FACTORY_REQUIRED");

        // Training then proceeds exactly as on the public path: the same body and
        // the same historical channel scale. This entry exists to save and reopen
        // the very same index, so it must not quietly change the geometry either.
        return TrainCore(
            unitId,
            unitRole,
            domainTag,
            examples,
            textSelector,
            answerSnapshot,
            vectorDimensions,
            k,
            lessonRequestConfidenceThreshold,
            indexFactory,
            KnnVectorizationPolicy.JointL2V1);
    }

    // The single training body. Both entries above call it, so the
    // product and check share identical training logic, not two similar implementations.
    private static OperationResult<KnnLogicalUnit<TInput, TOutput>> TrainCore(
        string unitId,
        string unitRole,
        string domainTag,
        IReadOnlyList<LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
        int vectorDimensions,
        int k,
        double lessonRequestConfidenceThreshold,
        Func<HnswIndex> indexFactory,
        KnnVectorizationPolicy? vectorizationPolicy)
    {
        // Validate identity fields first.
        if (string.IsNullOrWhiteSpace(unitId))
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Unit id is required.", "UNIT_ID_REQUIRED");
        if (string.IsNullOrWhiteSpace(unitRole))
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Unit role is required.", "UNIT_ROLE_REQUIRED");
        if (string.IsNullOrWhiteSpace(domainTag))
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Domain tag is required.", "DOMAIN_TAG_REQUIRED");
        if (examples is null || examples.Count == 0)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");
        if (textSelector is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Text selector is required.", "TEXT_SELECTOR_REQUIRED");
        // Without an answer-ownership policy, training cannot proceed: memory could neither
        // take ownership of an answer nor return it externally without sharing a reference.
        if (answerSnapshot is null)
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Answer snapshot policy is required.", "ANSWER_SNAPSHOT_REQUIRED");

        // Resolve the channel scale ONCE, here, before a single vector exists. The
        // resolved value is then the only scale this training run and the trained
        // unit it returns will ever use, which is what makes the writer and the
        // reader of one unit share one geometry by construction. An unset policy
        // means the historical joint norm, never the balanced one.
        var scale = KnnVectorizationPolicy.ResolveOrLegacy(vectorizationPolicy);

        // Normalize model parameters.
        var dimensions = Math.Max(MinimumVectorDimensions, vectorDimensions);
        var safeK = Math.Max(1, Math.Min(k, examples.Count));
        var safeLessonRequestConfidenceThreshold = Math.Clamp(lessonRequestConfidenceThreshold, 0.0, 1.0);

        try
        {
            // One lesson must own exactly one name, so every normalized id seen so far is
            // collected here while the rows are still only being checked.
            var normalizedIds = new HashSet<string>(StringComparer.Ordinal);

            // Collect owned answer values here in the same order
            // as incoming rows: below, they enter memory instead of the caller's original
            // references. Order matters, so this is a list, not a set.
            var ownedOutputs = new List<TOutput>(examples.Count);

            // Check every row before the expensive preparation starts: an incomplete row
            // must not cost a tokenizer run and an index build before it is refused.
            foreach (var example in examples)
            {
                // Reject examples without stable identity.
                if (string.IsNullOrWhiteSpace(example.ExampleId))
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example id is required.", "TRAINING_EXAMPLE_ID_REQUIRED");

                // All three metadata carriers are mandatory, so a missing array is refused
                // here rather than stored as a hole that only surfaces on a later answer.
                if (example.PredicateIds is null || example.DomainTags is null || example.EvidenceIds is null)
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Training example predicate ids, domain tags and evidence ids are required.", "TRAINING_EXAMPLE_METADATA_REQUIRED");

                // Normalize the id exactly the way the storage loop below normalizes it:
                // trim the edges, then compare the remaining characters byte for byte.
                var normalizedId = example.ExampleId.Trim();

                // A repeated normalized id means two different lessons claim one memory key.
                // The example dictionary would keep only the last of them while the vector
                // index would keep both vectors, so an exact hit on the first lesson's vector
                // would answer with the second lesson's output. The whole batch is refused
                // here, before the tokenizer and the index exist, which leaves any memory
                // trained earlier untouched.
                if (!normalizedIds.Add(normalizedId))
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(
                        $"Training example id '{normalizedId}' is used by more than one row after trimming.",
                        "TRAINING_EXAMPLE_ID_DUPLICATE");

                // Memory takes ownership of the answer here, before the tokenizer and neighbor
                // index. A policy unable to own this answer type
                // stops training with a clear refusal rather than silently accepting
                // an external reference; previously trained memory remains untouched.
                var ownedOutput = answerSnapshot.ForStorage(example.Output);

                // Return policy refusal in the same envelope with its own code.
                if (!ownedOutput.IsSuccess)
                    return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(ownedOutput.ErrorMessage, ownedOutput.ErrorCode);

                // Store the value taken into ownership at its position in row order.
                ownedOutputs.Add(ownedOutput.Value!);
            }

            // Measure training work for evidence.
            var allocationBefore = GC.GetAllocatedBytesForCurrentThread();
            var stopwatch = Stopwatch.StartNew();

            // Train BPE over the same text corpus the unit will classify.
            var tokenizer = new BpeTokenizer();
            var trainingText = string.Join(Environment.NewLine, examples.Select(example => textSelector(example.Input)));
            tokenizer.Train(trainingText, vocabSize: 320);

            // Build the HNSW vector index.
            // The supplied creation point creates the index. The public path
            // supplies the same three configuration numbers that were previously here,
            // so trained memory is unchanged; the check gains
            // the ability to save and reopen this exact index.
            var index = indexFactory();

            // A null index reference would stop training with an unnamed
            // failure during the first lesson insertion, so name it here.
            // Be precise about this check's location: the subword vocabulary has already
            // been trained and the timer started, so some work has
            // already occurred. Moving it earlier would change training order,
            // which is not worth changing just to relocate the refusal.
            if (index is null)
                return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail("Index factory returned no index.", "INDEX_FACTORY_RETURNED_NULL");
            var exampleMap = new Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>>(StringComparer.Ordinal);
            // Iterate by row index because, alongside each row,
            // its owned answer value must be retrieved from the list above.
            for (var exampleIndex = 0; exampleIndex < examples.Count; exampleIndex++)
            {
                // Current dataset row and its owned answer.
                var example = examples[exampleIndex];
                // Store the example and add its vector.
                var trimmedId = example.ExampleId.Trim();
                // The memory keeps its own copies of all three metadata arrays. A record copy
                // alone shares the nested arrays with the caller, so changing them after
                // training would silently rewrite what this unit answers. The caller still
                // holds its own arrays and may change them freely; those changes now stay
                // outside this unit.
                exampleMap[trimmedId] = example with
                {
                    ExampleId = trimmedId,
                    // Store the value taken into ownership by the policy, not the caller's
                    // reference; otherwise changing the original object
                    // after training would rewrite the answer without any training.
                    Output = ownedOutputs[exampleIndex],
                    PredicateIds = [.. example.PredicateIds],
                    DomainTags = [.. example.DomainTags],
                    EvidenceIds = [.. example.EvidenceIds]
                };
                // The lesson is stored on the resolved channel scale. The reader
                // below uses the very same resolved value, so a question is never
                // searched in a geometry its lessons were not written in.
                index.Add(Vectorize(tokenizer, textSelector(example.Input), NormalizePredicates(example.PredicateIds), dimensions, scale), trimmedId);
            }

            // Stop training measurement.
            stopwatch.Stop();
            var allocationAfter = GC.GetAllocatedBytesForCurrentThread();

            // Build the ingredient manifest.
            var manifest = new LogicalKnnModelManifest(
                unitId.Trim(),
                unitRole.Trim(),
                domainTag.Trim(),
                exampleMap.Count,
                dimensions,
                safeK,
                safeLessonRequestConfidenceThreshold,
                stopwatch.Elapsed.TotalMilliseconds,
                Math.Max(0, allocationAfter - allocationBefore),
                "01.Tokenizer:BpeTokenizer",
                "06.VectorSearch:HnswIndex",
                [
                    "01.Tokenizer:BpeTokenizer",
                    "06.VectorSearch:HnswIndex",
                    "logical-predicate-vector-tier",
                    "knn-nearest-neighbour-selection",
                    // The trained-model manifest shows answer-ownership status:
                    // "known-immutable": memory owns the answer without copying,
                    // "custom": ownership follows the supplied typed policy,
                    // "declared-shared": ownership is NOT claimed; sharing is declared.
                    $"knn-answer-snapshot:{KnnAnswerSnapshot.DescribeKind(answerSnapshot)}",
                    // The trained-model manifest also shows which named channel
                    // scale this memory was built on:
                    // "joint-l2-v1": both channels share one norm, the historical
                    // scale, where a long text crowds the predicate channel out,
                    // "balanced-halves-v1": each live channel is brought to its
                    // own scale first, so two live channels get one half each.
                    // Without this line a balanced index and a legacy index would
                    // be indistinguishable from the outside at the same width.
                    $"knn-vectorization-policy:{scale.PolicyId}"
                ]);

            // Four carriers now describe the same batch, so they are compared before the
            // unit is handed out: a disagreement means one lesson became reachable under
            // another lesson's name, and such a unit must not be published as trained.
            var memoryConsistency = VerifyTrainedMemoryConsistency(
                examples.Count,
                exampleMap.Count,
                index.Count,
                manifest.TrainingExampleCount);

            // A mismatch is reported through the same envelope instead of a silent success.
            if (!memoryConsistency.IsSuccess)
                return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(memoryConsistency.ErrorMessage, memoryConsistency.ErrorCode);

            // Return the trained logical unit.
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Ok(new KnnLogicalUnit<TInput, TOutput>(
                unitId.Trim(),
                unitRole.Trim(),
                domainTag.Trim(),
                tokenizer,
                index,
                exampleMap,
                textSelector,
                // The same policy passes to the model owner: admission and return
                // must judge the same ownership in the same way.
                answerSnapshot,
                // The same resolved channel scale passes to the model owner for
                // the same reason: the lessons above and every later query must be
                // built by one and the same scale.
                scale,
                dimensions,
                safeK,
                safeLessonRequestConfidenceThreshold,
                manifest));
        }
        catch (Exception ex)
        {
            // Keep training failures inside the shared operation envelope.
            return OperationResult<KnnLogicalUnit<TInput, TOutput>>.Fail(ex.Message, "KNN_LOGICAL_UNIT_TRAINING_FAILED");
        }
    }

    // Execute one learned KNN inference pass.
    public Task<OperationResult<LogicalUnitResult<TOutput>>> ExecuteAsync(
        LogicalUnitRequest<TInput> request,
        CancellationToken cancellationToken = default)
    {
        // Return cancellation through the shared operation envelope.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Cancelled.", "CANCELLED"));

        // Reject missing input.
        if (request.Input is null)
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("Input is required.", "INPUT_REQUIRED"));

        try
        {
            // Query predicates start as an empty set: a missing key and
            // a null value mean valid absence of predicates, as before.
            var queryPredicates = new HashSet<string>(StringComparer.Ordinal);

            // The key exists and its value is not null: the carrier must now be usable.
            if (request.Metadata.TryGetValue("predicate_ids", out var predicateObject) && predicateObject is not null)
            {
                // Previously, exactly one carrier was accepted, a string array; every other
                // silently became an empty set, leaving predicate loss unnoticed.
                // Now any sequence of strings is accepted: an array, a list,
                // or a read-only collection.
                if (predicateObject is not IEnumerable<string> predicateSequence)
                    return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(
                        $"Metadata key 'predicate_ids' carries '{predicateObject.GetType().FullName}', which is not a sequence of strings. Pass string[], List<string>, ReadOnlyCollection<string> or another IEnumerable<string>.",
                        "PREDICATE_IDS_CARRIER_UNSUPPORTED"));

                // Enumerate the sequence EXACTLY ONCE into an array owned by this
                // call: a one-shot source remains usable, and later caller
                // changes to the collection no longer affect this query.
                var ownedPredicates = predicateSequence.ToArray();

                // A null element previously either crashed reading with an unnamed inference failure
                // or disappeared along with all predicates, yielding a successful answer.
                // Neither outcome tells the caller exactly what is unusable.
                for (var predicateIndex = 0; predicateIndex < ownedPredicates.Length; predicateIndex++)
                {
                    // Refusal names both the carrier and the invalid element's exact position.
                    if (ownedPredicates[predicateIndex] is null)
                        return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(
                            $"Metadata key 'predicate_ids' carried by '{predicateObject.GetType().FullName}' has a null element at index {predicateIndex}.",
                            "PREDICATE_IDS_NULL_ELEMENT"));
                }

                // The validated owned copy goes through THE SAME normalization as the
                // lesson writer uses: trim, uppercase, discard empty strings.
                queryPredicates = NormalizePredicates(ownedPredicates);
            }

            // Search nearest training examples. The query is built on the channel
            // scale this unit was trained with, taken from the unit itself and not
            // from the request: a caller must not be able to ask for a different
            // geometry than the one the lessons are stored in.
            var query = Vectorize(_tokenizer, _textSelector(request.Input), queryPredicates, _vectorDimensions, _vectorizationPolicy);
            var hits = _index.Search(query, _k);
            if (hits.Count == 0)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("No learned neighbours were found.", "NO_KNN_NEIGHBOURS"));

            // Use the nearest neighbour output as the learned prediction.
            var best = hits[0];
            var confidence = Math.Round(Math.Clamp(best.score, 0.0f, 1.0f), 4);
            var bestExample = _examples[best.id];

            // Return the value supplied by the ownership policy, not the stored
            // reference itself. Otherwise the answer recipient could modify
            // the object locally and thereby rewrite trained memory, causing a second
            // identical question to return the corrupted answer.
            var ownedAnswer = _answerSnapshot.ForRead(bestExample.Output);

            // Return policy refusal on answer return in the same envelope with its code.
            if (!ownedAnswer.IsSuccess)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ownedAnswer.ErrorMessage, ownedAnswer.ErrorCode));

            // Low-confidence results remain visible in warnings instead of being invented as a clean pass.
            var warnings = request.Flags.UseLowConfidenceLessonSignal && confidence < _lessonRequestConfidenceThreshold
                ? new[] { "knowledge_edge: learned-unit confidence below floor" }
                : [];

            // Include neighbour evidence ids for traceability.
            var evidenceIds = hits
                .Select(hit => hit.id)
                .Concat(bestExample.EvidenceIds)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            // Return the learned result through the normal logical-unit envelope.
            var result = new LogicalUnitResult<TOutput>(
                _unitId,
                _unitRole,
                _domainTag,
                // Return the answer through the ownership policy, not directly from memory.
                ownedAnswer.Value!,
                confidence,
                // Each answer carries fresh copies of both metadata arrays. Whoever receives
                // this result may change them freely; the stored memory keeps its own values,
                // so the next answer for the same neighbour is unchanged without re-training.
                [.. bestExample.PredicateIds],
                bestExample.DomainTags.Length == 0 ? [_domainTag] : [.. bestExample.DomainTags],
                // The neighbour evidence ids are already rebuilt into a new array above.
                evidenceIds,
                warnings);

            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Ok(result));
        }
        catch (Exception ex)
        {
            // Keep inference failures inside the shared operation envelope.
            return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ex.Message, "KNN_LOGICAL_UNIT_INFERENCE_FAILED"));
        }
    }

    // Compare the four carriers that must describe one and the same trained batch.
    // Accepted rows, stored examples, vector index entries and the manifest count are
    // filled by different code paths, so agreement between them is what proves that no
    // lesson was silently replaced by another lesson under a shared name. The method is
    // visible to the test assembly so a deliberately wrong count can be fed to it.
    internal static OperationResult<int> VerifyTrainedMemoryConsistency(
        int acceptedRowCount,
        int uniqueNormalizedIdCount,
        int vectorIndexEntryCount,
        int manifestTrainingExampleCount)
    {
        // All four carriers agree, so the agreed lesson count is the result of the check.
        if (acceptedRowCount == uniqueNormalizedIdCount
            && uniqueNormalizedIdCount == vectorIndexEntryCount
            && vectorIndexEntryCount == manifestTrainingExampleCount)
            return OperationResult<int>.Ok(acceptedRowCount);

        // Name every carrier and its own count, so the disagreement is readable from the
        // message alone and the caller does not have to reproduce the batch to see it.
        return OperationResult<int>.Fail(
            $"Trained memory counts disagree: accepted rows {acceptedRowCount}, unique normalized ids {uniqueNormalizedIdCount}, vector index entries {vectorIndexEntryCount}, manifest training example count {manifestTrainingExampleCount}.",
            "TRAINED_MEMORY_COUNT_MISMATCH");
    }

    // Convert text and predicates into a two-tier vector: BPE token tier + predicate tier.
    //
    // The composition of the vector does not depend on the policy: the same two
    // halves, the same slots, the same weight of one for a token and two for a
    // predicate. Only the SCALE of the two halves does. The method is visible to
    // the test assembly, in the same way as the trained-memory carrier comparison
    // above, so a check can measure the energy of each channel directly instead of
    // guessing it from an answer.
    internal static float[] Vectorize(
        BpeTokenizer tokenizer,
        string text,
        HashSet<string> predicates,
        int dimensions,
        KnnVectorizationPolicy? vectorizationPolicy)
    {
        // An unset policy is the historical joint norm, exactly as before this type
        // existed. Resolving here as well keeps the two internal call sites and any
        // check on one single rule.
        var scale = KnnVectorizationPolicy.ResolveOrLegacy(vectorizationPolicy);

        // Split the vector into token and predicate halves.
        var vector = new float[dimensions];
        var tokenTierWidth = Math.Max(1, dimensions / 2);
        var predicateTierOffset = tokenTierWidth;
        var predicateTierWidth = dimensions - predicateTierOffset;

        // Add BPE token counts to the token tier.
        foreach (var token in tokenizer.Encode(text ?? string.Empty))
        {
            var slot = Math.Abs(token) % tokenTierWidth;
            vector[slot] += 1.0f;
        }

        // Add predicate counts to the predicate tier.
        if (predicateTierWidth > 0)
        {
            foreach (var predicate in predicates)
            {
                var slot = predicateTierOffset + (StableHash(predicate) % predicateTierWidth);
                vector[slot] += 2.0f;
            }
        }

        // Bring each channel to its own scale FIRST, when the named policy asks for
        // it. This is the whole repair of this work: without it the share of
        // similarity a channel can win is decided by how many times it fired, so a
        // question of eighty words leaves the predicate channel about one
        // thousandth of the energy and the nearest neighbour is chosen by text
        // length rather than by meaning.
        //
        // Each live channel is taken to length one over the square root of two. The
        // unchanged joint step below then divides by the length of the whole
        // vector, which produces exactly the declared contract: two live channels
        // end with one half of the energy each, a single live channel ends with the
        // whole length of one, and an input with no channel at all stays zero.
        if (scale.NormalisesChannelsSeparately)
        {
            // One over the square root of two, so that two such channels together
            // have length one and neither of them has to be rescaled afterwards.
            var halfEnergyLength = 1.0f / MathF.Sqrt(2.0f);

            // The token channel occupies the first half of the vector.
            ScaleChannelToLength(vector, 0, tokenTierWidth, halfEnergyLength);

            // The predicate channel occupies the rest of it.
            ScaleChannelToLength(vector, predicateTierOffset, predicateTierWidth, halfEnergyLength);
        }

        // Normalize the final vector so cosine similarity is meaningful.
        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f)
            return vector;

        for (var i = 0; i < vector.Length; i++)
            vector[i] /= norm;

        return vector;
    }

    // Bring ONE channel of the vector to the requested length, leaving every
    // coordinate of the other channel untouched.
    //
    // An empty channel is deliberately left as zeros rather than filled with
    // anything: that is what lets the joint step above give a single live channel
    // the whole length, and it is also what keeps an input with no channel at all
    // at zero. Filling an empty channel would invent a direction the input never
    // carried, and forcing the two channels to be equal even when one is absent
    // would be a different contract from the declared one.
    private static void ScaleChannelToLength(float[] vector, int offset, int width, float targetLength)
    {
        // A channel of no width cannot be scaled; this happens only at degenerate
        // dimensions and must not throw.
        if (width <= 0)
            return;

        // The channel's OWN sum of squares, over its own coordinates only. Using
        // the whole vector here would reproduce the very defect being repaired.
        var squared = 0.0f;
        for (var index = offset; index < offset + width; index++)
            squared += vector[index] * vector[index];

        // The channel's own length.
        var norm = MathF.Sqrt(squared);

        // Below the same guard the joint step uses, the channel carries no
        // direction to preserve, so it is left exactly as it is: zeros stay zeros.
        if (norm <= 1e-6f)
            return;

        // The single factor that takes this channel to the requested length.
        var factor = targetLength / norm;

        // Apply it to this channel's coordinates and to nothing else.
        for (var index = offset; index < offset + width; index++)
            vector[index] *= factor;
    }

    // Normalize predicate ids to stable uppercase tokens.
    private static HashSet<string> NormalizePredicates(string[]? predicates)
    {
        return (predicates ?? [])
            .Select(predicate => predicate.Trim())
            .Where(predicate => !string.IsNullOrWhiteSpace(predicate))
            .Select(predicate => predicate.ToUpperInvariant())
            .ToHashSet(StringComparer.Ordinal);
    }

    // Stable non-cryptographic hash for predicate slots.
    private static int StableHash(string value)
    {
        unchecked
        {
            var hash = 23;
            foreach (var ch in value)
                hash = (hash * 31) + ch;
            return Math.Abs(hash);
        }
    }
}
