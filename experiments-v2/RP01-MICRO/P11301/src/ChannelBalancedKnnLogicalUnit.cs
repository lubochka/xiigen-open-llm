namespace P11301;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using System.Diagnostics;
using Tokenizer;
using VectorSearch;

// ARM B. This is a narrow copy of the product mechanism
// 21.AgentInfrastructure/Logical/KnnLogicalUnit.cs permitted by contract 34
// ("a narrow copy of the native method being changed in H when the contrast requires
// differences of A/B"). The product file is not changed by a single character at that: its
// bytes are compiled next to it and work in arm A.
//
// THE ONLY SUBSTANTIVE DIFFERENCE FROM THE PRODUCT CLASS is the section of the normalization
// inside Vectorize marked below by the label "DIFFERENCE OF ARM B". Everything else,
// the order of the checks, the taking of an answer into ownership, the training of the word-piece
// vocabulary, the building of the neighbour index, the inventory of the model, the comparison of the counters of the memory and
// the giving out of an answer, repeats the product code. Only the name of the class
// and the namespace are renamed: otherwise two identical types could not exist in
// one assembly.
public sealed class ChannelBalancedKnnLogicalUnit<TInput, TOutput> : ILogicalUnit<TInput, TOutput>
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

    // The policy of owning the value of an answer.
    private readonly IKnnAnswerSnapshot<TOutput> _answerSnapshot;

    // The model manifest exposes the training and ingredient metadata.
    public LogicalKnnModelManifest Manifest { get; }

    // The trained word-piece vocabulary of this arm. Needed only by the evidence
    // of the experiment: the recomputation of a receipt of the channels must go by THE SAME trained
    // state and not by a second vocabulary trained anew. Reading the state
    // is not training and does not change the behaviour of the unit. In arm A the same
    // state is read by reflection, so the arms stay comparable.
    public BpeTokenizer TrainedTokenizer => _tokenizer;

    private ChannelBalancedKnnLogicalUnit(
        string unitId,
        string unitRole,
        string domainTag,
        BpeTokenizer tokenizer,
        HnswIndex index,
        Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>> examples,
        Func<TInput, string> textSelector,
        IKnnAnswerSnapshot<TOutput> answerSnapshot,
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
        _answerSnapshot = answerSnapshot;
        _vectorDimensions = vectorDimensions;
        _k = k;
        _lessonRequestConfidenceThreshold = lessonRequestConfidenceThreshold;
        Manifest = manifest;
    }

    // Train one learned logical unit with an explicit answer-ownership policy.
    public static OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>> Train(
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
        // Validate identity fields first.
        if (string.IsNullOrWhiteSpace(unitId))
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Unit id is required.", "UNIT_ID_REQUIRED");
        if (string.IsNullOrWhiteSpace(unitRole))
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Unit role is required.", "UNIT_ROLE_REQUIRED");
        if (string.IsNullOrWhiteSpace(domainTag))
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Domain tag is required.", "DOMAIN_TAG_REQUIRED");
        if (examples is null || examples.Count == 0)
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("At least one training example is required.", "TRAINING_EXAMPLES_REQUIRED");
        if (textSelector is null)
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Text selector is required.", "TEXT_SELECTOR_REQUIRED");
        if (answerSnapshot is null)
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Answer snapshot policy is required.", "ANSWER_SNAPSHOT_REQUIRED");

        // Normalize model parameters.
        var dimensions = Math.Max(MinimumVectorDimensions, vectorDimensions);
        var safeK = Math.Max(1, Math.Min(k, examples.Count));
        var safeLessonRequestConfidenceThreshold = Math.Clamp(lessonRequestConfidenceThreshold, 0.0, 1.0);

        try
        {
            // One lesson must own exactly one name.
            var normalizedIds = new HashSet<string>(StringComparer.Ordinal);

            // The own values of the answers are put in the same order of rows.
            var ownedOutputs = new List<TOutput>(examples.Count);

            // Check every row before the expensive preparation starts.
            foreach (var example in examples)
            {
                // Reject examples without stable identity.
                if (string.IsNullOrWhiteSpace(example.ExampleId))
                    return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Training example id is required.", "TRAINING_EXAMPLE_ID_REQUIRED");

                // All three metadata carriers are mandatory.
                if (example.PredicateIds is null || example.DomainTags is null || example.EvidenceIds is null)
                    return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail("Training example predicate ids, domain tags and evidence ids are required.", "TRAINING_EXAMPLE_METADATA_REQUIRED");

                // Normalize the id exactly the way the storage loop below normalizes it.
                var normalizedId = example.ExampleId.Trim();

                // A repeated normalized id means two different lessons claim one memory key.
                if (!normalizedIds.Add(normalizedId))
                    return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail(
                        $"Training example id '{normalizedId}' is used by more than one row after trimming.",
                        "TRAINING_EXAMPLE_ID_DUPLICATE");

                // The memory takes the answer to itself already here, before the tokenizer and the neighbour index.
                var ownedOutput = answerSnapshot.ForStorage(example.Output);

                // A refusal of the policy is returned by the same envelope with its own code.
                if (!ownedOutput.IsSuccess)
                    return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail(ownedOutput.ErrorMessage, ownedOutput.ErrorCode);

                // The value taken into ownership is remembered at its place.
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
            var index = new HnswIndex(m: 8, efConstruction: 64, efSearch: 32);
            var exampleMap = new Dictionary<string, LogicalKnnTrainingExample<TInput, TOutput>>(StringComparer.Ordinal);

            // The traversal goes by the number of the row because next to it one has to take
            // the value of the answer taken into ownership from the list above.
            for (var exampleIndex = 0; exampleIndex < examples.Count; exampleIndex++)
            {
                // The current row of the set and its answer taken into ownership.
                var example = examples[exampleIndex];

                // Store the example and add its vector.
                var trimmedId = example.ExampleId.Trim();

                // The memory keeps its own copies of all three metadata arrays.
                exampleMap[trimmedId] = example with
                {
                    ExampleId = trimmedId,
                    Output = ownedOutputs[exampleIndex],
                    PredicateIds = [.. example.PredicateIds],
                    DomainTags = [.. example.DomainTags],
                    EvidenceIds = [.. example.EvidenceIds]
                };
                index.Add(Vectorize(tokenizer, textSelector(example.Input), NormalizePredicates(example.PredicateIds), dimensions), trimmedId);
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
                    // The difference of arm B is visible in the inventory of the trained model.
                    "logical-predicate-vector-tier:per-tier-l2",
                    "knn-nearest-neighbour-selection",
                    $"knn-answer-snapshot:{KnnAnswerSnapshot.DescribeKind(answerSnapshot)}"
                ]);

            // Four carriers now describe the same batch, so they are compared
            // before the unit is handed out.
            var memoryConsistency = VerifyTrainedMemoryConsistency(
                examples.Count,
                exampleMap.Count,
                index.Count,
                manifest.TrainingExampleCount);

            // A mismatch is reported through the same envelope.
            if (!memoryConsistency.IsSuccess)
                return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail(memoryConsistency.ErrorMessage, memoryConsistency.ErrorCode);

            // Return the trained logical unit.
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Ok(new ChannelBalancedKnnLogicalUnit<TInput, TOutput>(
                unitId.Trim(),
                unitRole.Trim(),
                domainTag.Trim(),
                tokenizer,
                index,
                exampleMap,
                textSelector,
                answerSnapshot,
                dimensions,
                safeK,
                safeLessonRequestConfidenceThreshold,
                manifest));
        }
        catch (Exception ex)
        {
            // Keep training failures inside the shared operation envelope.
            return OperationResult<ChannelBalancedKnnLogicalUnit<TInput, TOutput>>.Fail(ex.Message, "KNN_LOGICAL_UNIT_TRAINING_FAILED");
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
            // Build query predicates from metadata when present.
            var queryPredicates = request.Metadata.TryGetValue("predicate_ids", out var predicateObject) && predicateObject is string[] predicateArray
                ? NormalizePredicates(predicateArray)
                : new HashSet<string>(StringComparer.Ordinal);

            // Search nearest training examples.
            var query = Vectorize(_tokenizer, _textSelector(request.Input), queryPredicates, _vectorDimensions);
            var hits = _index.Search(query, _k);
            if (hits.Count == 0)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail("No learned neighbours were found.", "NO_KNN_NEIGHBOURS"));

            // Use the nearest neighbour output as the learned prediction.
            var best = hits[0];
            var confidence = Math.Round(Math.Clamp(best.score, 0.0f, 1.0f), 4);
            var bestExample = _examples[best.id];

            // The value given out by the ownership policy goes out.
            var ownedAnswer = _answerSnapshot.ForRead(bestExample.Output);

            // A refusal of the policy at giving out is returned by the same envelope.
            if (!ownedAnswer.IsSuccess)
                return Task.FromResult(OperationResult<LogicalUnitResult<TOutput>>.Fail(ownedAnswer.ErrorMessage, ownedAnswer.ErrorCode));

            // Low-confidence results remain visible in warnings.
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
                ownedAnswer.Value!,
                confidence,
                [.. bestExample.PredicateIds],
                bestExample.DomainTags.Length == 0 ? [_domainTag] : [.. bestExample.DomainTags],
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
    internal static OperationResult<int> VerifyTrainedMemoryConsistency(
        int acceptedRowCount,
        int uniqueNormalizedIdCount,
        int vectorIndexEntryCount,
        int manifestTrainingExampleCount)
    {
        // All four carriers agree, so the agreed lesson count is the result.
        if (acceptedRowCount == uniqueNormalizedIdCount
            && uniqueNormalizedIdCount == vectorIndexEntryCount
            && vectorIndexEntryCount == manifestTrainingExampleCount)
            return OperationResult<int>.Ok(acceptedRowCount);

        // Name every carrier and its own count.
        return OperationResult<int>.Fail(
            $"Trained memory counts disagree: accepted rows {acceptedRowCount}, unique normalized ids {uniqueNormalizedIdCount}, vector index entries {vectorIndexEntryCount}, manifest training example count {manifestTrainingExampleCount}.",
            "TRAINED_MEMORY_COUNT_MISMATCH");
    }

    // Convert text and predicates into a two-tier vector: BPE token tier + predicate tier.
    private static float[] Vectorize(BpeTokenizer tokenizer, string text, HashSet<string> predicates, int dimensions)
    {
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

        // --- DIFFERENCE OF ARM B: BEGINNING ------------------------------
        // The product arm A here at once normalizes the whole vector, and
        // therefore a long neutral text that gathered a large energy in
        // the first half presses the second half (the features of the task) almost
        // to zero. Arm B first brings EVERY NON-EMPTY half to one
        // separately, then multiplies both by 1/√2: the contribution of every channel
        // stops depending on the length of the text. An empty half stays
        // zero, and then the weight of the only non-empty half equals one:
        // this is provided by the common normalization below, the same as in arm A.
        for (var tier = 0; tier < 2; tier++)
        {
            // The boundaries of the current half of the vector.
            var tierStart = tier == 0 ? 0 : predicateTierOffset;
            var tierEnd = tier == 0 ? tokenTierWidth : dimensions;

            // The length of this half before the normalization.
            var tierNorm = 0.0f;
            for (var i = tierStart; i < tierEnd; i++)
                tierNorm += vector[i] * vector[i];
            tierNorm = MathF.Sqrt(tierNorm);

            // An empty half stays zero: one must not divide by zero, and
            // one must not invent energy for it either.
            if (tierNorm <= 1e-6f)
                continue;

            // The half is brought to one and receives the weight 1/√2.
            var tierScale = (1.0f / MathF.Sqrt(2.0f)) / tierNorm;
            for (var i = tierStart; i < tierEnd; i++)
                vector[i] *= tierScale;
        }
        // --- DIFFERENCE OF ARM B: END ------------------------------------

        // Normalize the final vector so cosine similarity is meaningful.
        var norm = MathF.Sqrt(vector.Sum(value => value * value));
        if (norm <= 1e-6f)
            return vector;

        for (var i = 0; i < vector.Length; i++)
            vector[i] /= norm;

        return vector;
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
